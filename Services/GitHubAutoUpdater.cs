using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SoloVoice.Services;

public sealed record GitHubUpdateInfo(
    string VersionTag,
    string DisplayVersion,
    Version NormalizedVersion,
    string AssetName,
    string DownloadUrl,
    long ExpectedSizeBytes,
    string RawReleaseNotes = "",
    string? ExpectedSha256 = null);

/// <summary>
/// Checks GitHub Releases (YulianSer/SoloVoice-AI) on startup, automatically downloads new SoloVoice_AI_Setup.exe
/// builds with progress reporting, verifies SHA-256 &amp; Authenticode digital signature integrity, and triggers
/// seamless in-place silent updating while preserving voice profile &amp; settings.
/// </summary>
public static class GitHubAutoUpdater
{
    public const string RepoOwner = "YulianSer";
    public const string RepoName = "SoloVoice-AI";
    public const string LatestReleaseApiUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";

    private static readonly string[] AllowedDownloadHosts =
    [
        "github.com",
        "githubusercontent.com"
    ];

    private static readonly HttpClient SharedHttp = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"SoloVoiceAI/{CurrentDisplayVersion}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static Version CurrentNormalizedVersion
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 16, 0);
            return NormalizeVersion(v);
        }
    }

    public static string CurrentDisplayVersion
    {
        get
        {
            var v = CurrentNormalizedVersion;
            return v.Revision > 0
                ? $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}"
                : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    public static Version NormalizeVersion(Version v) =>
        new(
            Math.Max(0, v.Major),
            Math.Max(0, v.Minor),
            Math.Max(0, v.Build),
            Math.Max(0, v.Revision));

    public static bool TryParseTagVersion(string? rawTag, out Version normalized, out string displayVer)
    {
        normalized = new Version(0, 0, 0, 0);
        displayVer = "";
        if (string.IsNullOrWhiteSpace(rawTag))
            return false;

        var m = Regex.Match(rawTag.Trim(), @"(\d+)\.(\d+)(?:\.(\d+))?(?:\.(\d+))?");
        if (!m.Success)
            return false;

        int major = int.Parse(m.Groups[1].Value);
        int minor = int.Parse(m.Groups[2].Value);
        int build = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
        int rev = m.Groups[4].Success ? int.Parse(m.Groups[4].Value) : 0;

        normalized = new Version(major, minor, build, rev);
        displayVer = rev > 0 ? $"{major}.{minor}.{build}.{rev}" : $"{major}.{minor}.{build}";
        return true;
    }

    public static string? TryExtractSha256ForAsset(string? text, string? assetName)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        if (!string.IsNullOrWhiteSpace(assetName))
        {
            string escapedName = Regex.Escape(assetName);
            var targeted = Regex.Match(
                text,
                @"(?im)(?:([0-9a-fA-F]{64})\s+\*?" + escapedName + @"|" + escapedName + @"[^\r\n0-9a-fA-F]*([0-9a-fA-F]{64}))");
            if (targeted.Success)
            {
                string raw = targeted.Groups[1].Success ? targeted.Groups[1].Value : targeted.Groups[2].Value;
                if (AuthenticodeVerifier.TryNormalizeSha256Hex(raw, out string norm))
                    return norm;
            }
        }

        var labeled = Regex.Match(text, @"(?i)sha-?256\s*[:=]\s*([0-9a-fA-F]{64})");
        if (labeled.Success && AuthenticodeVerifier.TryNormalizeSha256Hex(labeled.Groups[1].Value, out string normLabeled))
            return normLabeled;

        var standalone = Regex.Match(text.Trim(), @"^([0-9a-fA-F]{64})(?:\s+.*)?$");
        if (standalone.Success && AuthenticodeVerifier.TryNormalizeSha256Hex(standalone.Groups[1].Value, out string normSingle))
            return normSingle;

        return null;
    }

    public static string GetTempUpdateDirectory() =>
        Path.Combine(Path.GetTempPath(), "SoloVoice_AutoUpdate");

    public static void CleanupOldTempDownloads()
    {
        try
        {
            string dir = GetTempUpdateDirectory();
            if (Directory.Exists(dir))
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    try { File.Delete(f); } catch { }
                }
            }
        }
        catch { }
    }

    public static async Task<GitHubUpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        try
        {
            using var checkCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            checkCts.CancelAfter(TimeSpan.FromSeconds(10));

            using var resp = await SharedHttp.GetAsync(LatestReleaseApiUrl, HttpCompletionOption.ResponseContentRead, checkCts.Token);
            if (!resp.IsSuccessStatusCode)
                return null;

            string json = await resp.Content.ReadAsStringAsync(checkCts.Token);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("draft", out var draftProp) && draftProp.ValueKind == JsonValueKind.True)
                return null;
            if (root.TryGetProperty("prerelease", out var preProp) && preProp.ValueKind == JsonValueKind.True)
                return null;

            string? tagName = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() : null;
            if (!TryParseTagVersion(tagName, out var remoteVer, out string remoteDisplay))
                return null;

            if (remoteVer <= CurrentNormalizedVersion)
                return null;

            if (!root.TryGetProperty("assets", out var assetsProp) || assetsProp.ValueKind != JsonValueKind.Array)
                return null;

            string? bestUrl = null;
            string? bestName = null;
            string? bestDigestSha256 = null;
            long bestSize = 0;
            var checksumAssetUrls = new List<(string Name, string Url)>();

            foreach (var asset in assetsProp.EnumerateArray())
            {
                string? name = asset.TryGetProperty("name", out var nProp) ? nProp.GetString() : null;
                string? url = asset.TryGetProperty("browser_download_url", out var uProp) ? uProp.GetString() : null;
                long size = asset.TryGetProperty("size", out var sProp) && sProp.TryGetInt64(out long sz) ? sz : 0;
                string? digest = asset.TryGetProperty("digest", out var dProp) && dProp.ValueKind == JsonValueKind.String
                    ? dProp.GetString()
                    : null;

                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(url))
                    continue;

                if (!AuthenticodeVerifier.IsTrustedHttpsUrl(url, AllowedDownloadHosts))
                    continue;

                if (name.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("SHA256", StringComparison.OrdinalIgnoreCase))
                {
                    if (size <= 65536)
                        checksumAssetUrls.Add((name, url));
                    continue;
                }

                if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (bestUrl == null || name.Contains("Setup", StringComparison.OrdinalIgnoreCase))
                {
                    bestName = name;
                    bestUrl = url;
                    bestSize = size;
                    bestDigestSha256 = AuthenticodeVerifier.TryNormalizeSha256Hex(digest, out string normDig)
                        ? normDig
                        : null;
                    if (name.Contains("Setup", StringComparison.OrdinalIgnoreCase))
                        break;
                }
            }

            if (string.IsNullOrWhiteSpace(bestUrl) || string.IsNullOrWhiteSpace(bestName))
                return null;

            string releaseBody = root.TryGetProperty("body", out var bodyProp) && bodyProp.ValueKind == JsonValueKind.String
                ? (bodyProp.GetString() ?? "").Trim()
                : "";

            string? expectedSha256 = bestDigestSha256;

            // Fallback 1: check companion .sha256 asset if GitHub API digest wasn't populated
            if (string.IsNullOrEmpty(expectedSha256) && checksumAssetUrls.Count > 0)
            {
                var preferredChecksum = checksumAssetUrls
                    .OrderByDescending(c => c.Name.StartsWith(bestName, StringComparison.OrdinalIgnoreCase))
                    .First();
                try
                {
                    string shaText = await SharedHttp.GetStringAsync(preferredChecksum.Url, checkCts.Token);
                    expectedSha256 = TryExtractSha256ForAsset(shaText, bestName);
                }
                catch { }
            }

            // Fallback 2: check SHA-256 line in release notes body
            if (string.IsNullOrEmpty(expectedSha256))
            {
                expectedSha256 = TryExtractSha256ForAsset(releaseBody, bestName);
            }

            return new GitHubUpdateInfo(
                tagName ?? $"v{remoteDisplay}",
                remoteDisplay,
                remoteVer,
                bestName,
                bestUrl,
                bestSize,
                releaseBody,
                expectedSha256);
        }
        catch
        {
            return null;
        }
    }

    public static async Task<string?> DownloadInstallerAsync(
        GitHubUpdateInfo info,
        IProgress<(int Percent, double DownloadedMb, double TotalMb)>? progress = null,
        CancellationToken ct = default)
    {
        if (!AuthenticodeVerifier.IsTrustedHttpsUrl(info.DownloadUrl, AllowedDownloadHosts))
            return null;

        string dir = GetTempUpdateDirectory();
        Directory.CreateDirectory(dir);

        string safeVer = Regex.Replace(info.DisplayVersion, @"[^0-9A-Za-z\._-]", "_");
        string finalPath = Path.Combine(dir, $"SoloVoice_AI_Setup_v{safeVer}.exe");
        string partPath = finalPath + ".part";
        string shaMarkerPath = finalPath + ".verified.sha256";

        if (File.Exists(finalPath))
        {
            if (AuthenticodeVerifier.VerifyDownloadedExecutable(
                    finalPath,
                    info.ExpectedSizeBytes,
                    info.ExpectedSha256,
                    requireSignatureWhenHashMissing: true,
                    out _))
            {
                long existingLen = new FileInfo(finalPath).Length;
                double mb = existingLen / 1048576.0;
                WriteVerifiedShaMarker(finalPath, shaMarkerPath);
                progress?.Report((100, mb, mb));
                return finalPath;
            }
            try { File.Delete(finalPath); } catch { }
            try { File.Delete(shaMarkerPath); } catch { }
        }

        if (File.Exists(partPath))
        {
            try { File.Delete(partPath); } catch { }
        }

        using var resp = await SharedHttp.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        long totalBytes = resp.Content.Headers.ContentLength ?? info.ExpectedSizeBytes;
        double totalMb = totalBytes > 0 ? totalBytes / 1048576.0 : 28.0;

        await using (var netStream = await resp.Content.ReadAsStreamAsync(ct))
        await using (var fileStream = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true))
        {
            byte[] buffer = new byte[65536];
            long totalRead = 0;
            int lastReportedPct = -1;

            while (true)
            {
                int read = await netStream.ReadAsync(buffer, ct);
                if (read <= 0)
                    break;

                await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
                totalRead += read;

                int pct = totalBytes > 0
                    ? (int)Math.Clamp(totalRead * 100L / totalBytes, 0, 99)
                    : Math.Min(95, (int)(totalRead * 100L / 29_000_000L));

                if (pct != lastReportedPct)
                {
                    lastReportedPct = pct;
                    progress?.Report((pct, totalRead / 1048576.0, totalMb));
                }
            }
            await fileStream.FlushAsync(ct);
        }

        if (!AuthenticodeVerifier.VerifyDownloadedExecutable(
                partPath,
                info.ExpectedSizeBytes,
                info.ExpectedSha256,
                requireSignatureWhenHashMissing: true,
                out _))
        {
            try { File.Delete(partPath); } catch { }
            return null;
        }

        long downloadedBytes = new FileInfo(partPath).Length;
        File.Move(partPath, finalPath, overwrite: true);
        WriteVerifiedShaMarker(finalPath, shaMarkerPath);
        progress?.Report((100, downloadedBytes / 1048576.0, downloadedBytes / 1048576.0));
        return finalPath;
    }

    private static void WriteVerifiedShaMarker(string exePath, string markerPath)
    {
        try
        {
            string sha = AuthenticodeVerifier.ComputeFileSha256Hex(exePath);
            File.WriteAllText(markerPath, sha);
        }
        catch { }
    }

    public static bool LaunchSilentUpdater(string downloadedSetupExePath, bool relaunchInTray = false)
    {
        if (!File.Exists(downloadedSetupExePath))
            return false;

        // Re-verify SHA-256 marker & Authenticode right before spawning elevated process (TOCTOU defense)
        string markerPath = downloadedSetupExePath + ".verified.sha256";
        string? recordedSha = null;
        try
        {
            if (File.Exists(markerPath))
                recordedSha = File.ReadAllText(markerPath).Trim();
        }
        catch { }

        if (!AuthenticodeVerifier.VerifyDownloadedExecutable(
                downloadedSetupExePath,
                expectedSizeBytes: 0,
                expectedSha256Hex: recordedSha,
                requireSignatureWhenHashMissing: true,
                out _))
        {
            try { File.Delete(downloadedSetupExePath); } catch { }
            try { File.Delete(markerPath); } catch { }
            return false;
        }

        string appDir = AppContext.BaseDirectory.TrimEnd('\\', '/');
        bool needsAdmin = !IsDirectoryWritable(appDir);
        int myPid = Environment.ProcessId;

        string relaunchArg = relaunchInTray ? "--relaunch-tray" : "--relaunch";
        string args = $"--silent-update \"{appDir}\" --wait-pid {myPid} {relaunchArg}";
        var psi = new ProcessStartInfo
        {
            FileName = downloadedSetupExePath,
            Arguments = args,
            UseShellExecute = true
        };
        if (needsAdmin)
        {
            psi.Verb = "runas";
        }

        try
        {
            var proc = Process.Start(psi);
            return proc != null;
        }
        catch
        {
            return false;
        }
    }

    public static string FormatReleaseNotesForUi(string? rawMarkdown, string? langCode)
    {
        if (string.IsNullOrWhiteSpace(rawMarkdown))
            return "";

        string text = rawMarkdown.Replace("\r\n", "\n").Replace('\r', '\n').Trim();

        // If release notes contain bilingual sections separated by '---' (e.g. "## What's New ... (EN)" and "## Что нового ... (RU)"),
        // automatically pick the matching language section so it stays concise and readable!
        string[] blocks = Regex.Split(text, @"\n\s*---+\s*\n");
        if (blocks.Length >= 2)
        {
            bool preferRu = langCode is "ru" or "uk" or "bg";
            string? ruBlock = blocks.FirstOrDefault(b =>
                Regex.IsMatch(b, @"\(RU\)|Что нового", RegexOptions.IgnoreCase));
            string? enBlock = blocks.FirstOrDefault(b =>
                Regex.IsMatch(b, @"\(EN\)|What's New", RegexOptions.IgnoreCase));

            if (preferRu && !string.IsNullOrWhiteSpace(ruBlock))
                text = ruBlock.Trim();
            else if (!preferRu && !string.IsNullOrWhiteSpace(enBlock))
                text = enBlock.Trim();
        }

        var outLines = new List<string>();
        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.TrimEnd();
            string trimmed = line.Trim();

            if (string.IsNullOrWhiteSpace(trimmed))
            {
                if (outLines.Count > 0 && outLines[^1] != "")
                    outLines.Add("");
                continue;
            }

            if (Regex.IsMatch(trimmed, @"^---+$"))
                continue;

            // Skip top-level release version heading (already shown in AutoUpdateChangelogHeader)
            if (trimmed.StartsWith("## "))
                continue;

            if (trimmed.StartsWith("### "))
            {
                string sec = CleanInlineMarkdown(trimmed[4..].Trim());
                if (outLines.Count > 0 && outLines[^1] != "")
                    outLines.Add("");
                outLines.Add($"▸ {sec}");
                continue;
            }

            if (trimmed.StartsWith("# "))
            {
                string sec = CleanInlineMarkdown(trimmed[2..].Trim());
                outLines.Add($"▸ {sec}");
                continue;
            }

            var subBullet = Regex.Match(line, @"^\s{2,}[\*\-]\s+(.*)$");
            if (subBullet.Success)
            {
                outLines.Add($"    – {CleanInlineMarkdown(subBullet.Groups[1].Value)}");
                continue;
            }

            var mainBullet = Regex.Match(trimmed, @"^[\*\-]\s+(.*)$");
            if (mainBullet.Success)
            {
                outLines.Add($"• {CleanInlineMarkdown(mainBullet.Groups[1].Value)}");
                continue;
            }

            outLines.Add(CleanInlineMarkdown(trimmed));
        }

        while (outLines.Count > 0 && outLines[^1] == "")
            outLines.RemoveAt(outLines.Count - 1);

        return string.Join("\n", outLines);
    }

    private static string CleanInlineMarkdown(string s)
    {
        // Links [label](url) -> label
        s = Regex.Replace(s, @"\[([^\]]+)\]\([^\)]+\)", "$1");
        // Bold/italic markers & inline code backticks
        s = s.Replace("**", "").Replace("__", "").Replace("`", "");
        s = Regex.Replace(s, @"(?<!\w)\*([^\*\n]+)\*(?!\w)", "$1");
        return s.Trim();
    }

    private static bool IsDirectoryWritable(string dirPath)
    {
        try
        {
            string probe = Path.Combine(dirPath, $".upd_probe_{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
