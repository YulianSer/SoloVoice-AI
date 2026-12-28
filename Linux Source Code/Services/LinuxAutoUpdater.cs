using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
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
/// GitHub Releases updater for Linux (`.deb` for Ubuntu/Debian/Mint, `.rpm` for Fedora/openSUSE,
/// `.AppImage` for Arch/Manjaro/SteamOS/Universal) with strict HTTPS host &amp; SHA-256 verification.
/// </summary>
public static class GitHubAutoUpdater
{
    public const string RepoOwner = "YulianSer";
    public const string RepoName = "SoloVoice-AI";
    public const string LatestReleaseApiUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";

    private static readonly string[] AllowedHosts = ["github.com", "githubusercontent.com"];
    private static readonly HttpClient SharedHttp = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"SoloVoiceAI-Linux/{CurrentDisplayVersion}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static Version CurrentNormalizedVersion
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 17, 0);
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
        new(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build), Math.Max(0, v.Revision));

    public static bool IsTrustedHttpsUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
            return false;
        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return false;
        return AllowedHosts.Any(h => string.Equals(uri.Host, h, StringComparison.OrdinalIgnoreCase)
                                     || uri.Host.EndsWith("." + h, StringComparison.OrdinalIgnoreCase));
    }

    public static bool TryNormalizeSha256Hex(string? raw, out string normalized)
    {
        normalized = "";
        if (string.IsNullOrWhiteSpace(raw)) return false;
        string s = raw.Trim();
        if (s.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            s = s[7..].Trim();
        if (s.Length != 64 || !s.All(Uri.IsHexDigit))
            return false;
        normalized = s.ToLowerInvariant();
        return true;
    }

    public static bool TryParseTagVersion(string? rawTag, out Version normalized, out string displayVer)
    {
        normalized = new Version(0, 0, 0, 0);
        displayVer = "";
        if (string.IsNullOrWhiteSpace(rawTag)) return false;

        var m = Regex.Match(rawTag.Trim(), @"(\d+)\.(\d+)(?:\.(\d+))?(?:\.(\d+))?");
        if (!m.Success) return false;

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
        if (string.IsNullOrWhiteSpace(text)) return null;

        if (!string.IsNullOrWhiteSpace(assetName))
        {
            string esc = Regex.Escape(assetName);
            var m = Regex.Match(text, @"(?im)(?:([0-9a-fA-F]{64})\s+\*?" + esc + @"|" + esc + @"[^\r\n0-9a-fA-F]*([0-9a-fA-F]{64}))");
            if (m.Success)
            {
                string raw = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                if (TryNormalizeSha256Hex(raw, out string norm))
                    return norm;
            }
        }

        var single = Regex.Match(text.Trim(), @"^([0-9a-fA-F]{64})(?:\s+.*)?$");
        if (single.Success && TryNormalizeSha256Hex(single.Groups[1].Value, out string normSingle))
            return normSingle;

        return null;
    }

    public static string GetPreferredAssetExtension()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APPIMAGE")))
            return ".AppImage";

        return LinuxDependencyChecker.DetectPackageManager() switch
        {
            LinuxPackageManager.Apt => ".deb",
            LinuxPackageManager.Dnf or LinuxPackageManager.Zypper => ".rpm",
            _ => ".AppImage"
        };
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
            if (!resp.IsSuccessStatusCode) return null;

            string json = await resp.Content.ReadAsStringAsync(checkCts.Token);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("draft", out var dProp) && dProp.ValueKind == JsonValueKind.True) return null;
            if (root.TryGetProperty("prerelease", out var pProp) && pProp.ValueKind == JsonValueKind.True) return null;

            string? tagName = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() : null;
            if (!TryParseTagVersion(tagName, out var remoteVer, out string remoteDisplay) || remoteVer <= CurrentNormalizedVersion)
                return null;

            if (!root.TryGetProperty("assets", out var assetsProp) || assetsProp.ValueKind != JsonValueKind.Array)
                return null;

            string preferredExt = GetPreferredAssetExtension();
            (string Name, string Url, long Size, string? Sha)? bestMatch = null;
            (string Name, string Url, long Size, string? Sha)? appImageFallback = null;
            var shaAssets = new List<(string Name, string Url)>();

            foreach (var asset in assetsProp.EnumerateArray())
            {
                string? name = asset.TryGetProperty("name", out var nP) ? nP.GetString() : null;
                string? url = asset.TryGetProperty("browser_download_url", out var uP) ? uP.GetString() : null;
                long size = asset.TryGetProperty("size", out var sP) && sP.TryGetInt64(out long sz) ? sz : 0;
                string? digest = asset.TryGetProperty("digest", out var digP) && digP.ValueKind == JsonValueKind.String ? digP.GetString() : null;

                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(url) || !IsTrustedHttpsUrl(url))
                    continue;

                if (name.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase) || name.Contains("SHA256", StringComparison.OrdinalIgnoreCase))
                {
                    if (size <= 65536) shaAssets.Add((name, url));
                    continue;
                }

                string? normSha = TryNormalizeSha256Hex(digest, out string ns) ? ns : null;
                if (name.EndsWith(preferredExt, StringComparison.OrdinalIgnoreCase))
                    bestMatch = (name, url, size, normSha);
                else if (name.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase))
                    appImageFallback = (name, url, size, normSha);
            }

            var picked = bestMatch ?? appImageFallback;
            if (picked == null)
                return null;

            string releaseBody = root.TryGetProperty("body", out var bProp) && bProp.ValueKind == JsonValueKind.String
                ? (bProp.GetString() ?? "").Trim()
                : "";

            string? expectedSha = picked.Value.Sha;
            if (string.IsNullOrEmpty(expectedSha) && shaAssets.Count > 0)
            {
                var bestShaFile = shaAssets
                    .OrderByDescending(c => c.Name.StartsWith(picked.Value.Name, StringComparison.OrdinalIgnoreCase))
                    .First();
                try
                {
                    string txt = await SharedHttp.GetStringAsync(bestShaFile.Url, checkCts.Token);
                    expectedSha = TryExtractSha256ForAsset(txt, picked.Value.Name);
                }
                catch { }
            }
            expectedSha ??= TryExtractSha256ForAsset(releaseBody, picked.Value.Name);

            return new GitHubUpdateInfo(
                tagName ?? $"v{remoteDisplay}",
                remoteDisplay,
                remoteVer,
                picked.Value.Name,
                picked.Value.Url,
                picked.Value.Size,
                releaseBody,
                expectedSha);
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
        if (!IsTrustedHttpsUrl(info.DownloadUrl))
            return null;

        string dir = GetTempUpdateDirectory();
        Directory.CreateDirectory(dir);

        string safeFile = Path.GetFileName(info.AssetName);
        string finalPath = Path.Combine(dir, safeFile);
        string partPath = finalPath + ".part";

        if (File.Exists(finalPath) && VerifyPackageIntegrity(finalPath, info.ExpectedSizeBytes, info.ExpectedSha256))
        {
            double mb = new FileInfo(finalPath).Length / 1048576.0;
            progress?.Report((100, mb, mb));
            return finalPath;
        }

        try { if (File.Exists(partPath)) File.Delete(partPath); } catch { }

        using var resp = await SharedHttp.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        long totalBytes = resp.Content.Headers.ContentLength ?? info.ExpectedSizeBytes;
        double totalMb = totalBytes > 0 ? totalBytes / 1048576.0 : 65.0;

        await using (var net = await resp.Content.ReadAsStreamAsync(ct))
        await using (var fs = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true))
        {
            byte[] buf = new byte[65536];
            long totalRead = 0;
            int lastPct = -1;
            while (true)
            {
                int read = await net.ReadAsync(buf, ct);
                if (read <= 0) break;
                await fs.WriteAsync(buf.AsMemory(0, read), ct);
                totalRead += read;
                int pct = totalBytes > 0 ? (int)Math.Clamp(totalRead * 100L / totalBytes, 0, 99) : 50;
                if (pct != lastPct)
                {
                    lastPct = pct;
                    progress?.Report((pct, totalRead / 1048576.0, totalMb));
                }
            }
            await fs.FlushAsync(ct);
        }

        if (!VerifyPackageIntegrity(partPath, info.ExpectedSizeBytes, info.ExpectedSha256))
        {
            try { File.Delete(partPath); } catch { }
            return null;
        }

        File.Move(partPath, finalPath, overwrite: true);
        double doneMb = new FileInfo(finalPath).Length / 1048576.0;
        progress?.Report((100, doneMb, doneMb));
        return finalPath;
    }

    private static bool VerifyPackageIntegrity(string path, long expectedSize, string? expectedSha256)
    {
        try
        {
            if (!File.Exists(path)) return false;
            long len = new FileInfo(path).Length;
            if (len < 65536 || (expectedSize > 0 && len != expectedSize))
                return false;

            if (!TryNormalizeSha256Hex(expectedSha256, out string normSha))
                return false; // Always require verified SHA-256 on Linux network updates!

            using var fs = File.OpenRead(path);
            string actual = Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
            return string.Equals(actual, normSha, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool LaunchSilentUpdater(string packagePath, bool relaunchInTray = false)
    {
        if (!File.Exists(packagePath))
            return false;

        string relaunchFlag = relaunchInTray ? "--autostart" : "";
        try
        {
            string? currentAppImage = Environment.GetEnvironmentVariable("APPIMAGE");
            if (packagePath.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(currentAppImage))
            {
                File.Copy(packagePath, currentAppImage, overwrite: true);
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(currentAppImage,
                        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                        UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                        UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = currentAppImage,
                    Arguments = relaunchFlag,
                    UseShellExecute = false
                });
                return true;
            }

            if (packagePath.EndsWith(".deb", StringComparison.OrdinalIgnoreCase))
            {
                string script = $"apt-get install -y \"{packagePath}\" && su - \"$SUDO_USER\" -c \"nohup /usr/bin/solovoice-ai {relaunchFlag} >/dev/null 2>&1 &\" || true";
                var psi = new ProcessStartInfo { FileName = "pkexec", UseShellExecute = false };
                psi.ArgumentList.Add("sh");
                psi.ArgumentList.Add("-c");
                psi.ArgumentList.Add(script);
                return Process.Start(psi) != null;
            }

            if (packagePath.EndsWith(".rpm", StringComparison.OrdinalIgnoreCase))
            {
                string installCmd = LinuxDependencyChecker.CommandExists("dnf")
                    ? $"dnf install -y \"{packagePath}\""
                    : $"zypper --non-interactive install --allow-unsigned-rpm \"{packagePath}\"";
                var psi = new ProcessStartInfo { FileName = "pkexec", UseShellExecute = false };
                psi.ArgumentList.Add("sh");
                psi.ArgumentList.Add("-c");
                psi.ArgumentList.Add(installCmd);
                return Process.Start(psi) != null;
            }
        }
        catch { }

        return false;
    }

    public static string FormatReleaseNotesForUi(string? rawMarkdown, string? langCode)
    {
        if (string.IsNullOrWhiteSpace(rawMarkdown))
            return "";

        string text = rawMarkdown.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        string[] blocks = Regex.Split(text, @"\n\s*---+\s*\n");
        if (blocks.Length >= 2)
        {
            bool preferRu = langCode is "ru" or "uk" or "bg";
            string? ruBlock = blocks.FirstOrDefault(b => Regex.IsMatch(b, @"\(RU\)|Что нового", RegexOptions.IgnoreCase));
            string? enBlock = blocks.FirstOrDefault(b => Regex.IsMatch(b, @"\(EN\)|What's New", RegexOptions.IgnoreCase));

            if (preferRu && !string.IsNullOrWhiteSpace(ruBlock)) text = ruBlock.Trim();
            else if (!preferRu && !string.IsNullOrWhiteSpace(enBlock)) text = enBlock.Trim();
        }

        var outLines = new List<string>();
        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.TrimEnd();
            string trimmed = line.Trim();

            if (string.IsNullOrWhiteSpace(trimmed))
            {
                if (outLines.Count > 0 && outLines[^1] != "") outLines.Add("");
                continue;
            }
            if (Regex.IsMatch(trimmed, @"^---+$") || trimmed.StartsWith("## "))
                continue;

            if (trimmed.StartsWith("### "))
            {
                if (outLines.Count > 0 && outLines[^1] != "") outLines.Add("");
                outLines.Add($"▸ {CleanInline(trimmed[4..])}");
                continue;
            }

            var bullet = Regex.Match(trimmed, @"^[\*\-]\s+(.*)$");
            outLines.Add(bullet.Success ? $"• {CleanInline(bullet.Groups[1].Value)}" : CleanInline(trimmed));
        }

        while (outLines.Count > 0 && outLines[^1] == "")
            outLines.RemoveAt(outLines.Count - 1);

        return string.Join("\n", outLines);
    }

    private static string CleanInline(string s)
    {
        s = Regex.Replace(s, @"\[([^\]]+)\]\([^\)]+\)", "$1");
        s = s.Replace("**", "").Replace("__", "").Replace("`", "");
        s = Regex.Replace(s, @"(?<!\w)\*([^\*\n]+)\*(?!\w)", "$1");
        return s.Trim();
    }
}
