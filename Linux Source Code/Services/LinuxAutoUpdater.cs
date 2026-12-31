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
            var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 19, 0);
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
        TrySetUnixPermissions(dir, isDirectory: true, executable: true);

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
        TrySetUnixPermissions(finalPath, isDirectory: false, executable: false);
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

    /// <summary>
    /// Installs the verified downloaded update package (`.deb`, `.rpm`, or `.AppImage`) **while SoloVoice AI stays alive**.
    ///
    /// Why we MUST await `pkexec` before exiting SoloVoice AI:
    /// Polkit (`pkexec`) sets `PR_SET_PDEATHSIG(SIGTERM)` and verifies its parent process (`getppid()`) remains alive
    /// ("Refusing to render service to dead parents"). Exiting SoloVoice AI immediately after `Process.Start("pkexec")`
    /// caused the kernel/Polkit to kill the password prompt after a few milliseconds. On Linux POSIX filesystems,
    /// `dpkg`/`apt-get`/`dnf`/`rpm` and atomic `rename(2)` safely replace `/opt/solovoice-ai/*` and `.AppImage` on disk
    /// while the current process is still running in memory; once installation finishes (`exitCode == 0`), the caller
    /// releases its single-instance IPC socket, spawns the newly installed binary in the user's desktop session, and exits.
    /// </summary>
    public static async Task<(bool Success, bool Cancelled, string RelaunchExecutable)> InstallPackageInPlaceAsync(string packagePath)
    {
        if (!File.Exists(packagePath))
            return (false, false, "");

        try
        {
            string? currentAppImage = Environment.GetEnvironmentVariable("APPIMAGE");
            if (packagePath.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(currentAppImage))
            {
                // Atomic same-directory stage + rename(2) avoids ETXTBSY ("Text file busy") on a running AppImage
                string stagedAppImage = currentAppImage + ".solovoice_upd_tmp";
                File.Copy(packagePath, stagedAppImage, overwrite: true);
                TrySetUnixPermissions(stagedAppImage, isDirectory: false, executable: true);
                File.Move(stagedAppImage, currentAppImage, overwrite: true);
                return (true, false, currentAppImage);
            }

            TrySetUnixPermissions(packagePath, isDirectory: false, executable: false);

            if (packagePath.EndsWith(".deb", StringComparison.OrdinalIgnoreCase))
            {
                const string debScript =
                    "chmod 0644 \"$1\" 2>/dev/null || true; " +
                    "DEBIAN_FRONTEND=noninteractive apt-get install -y --allow-downgrades \"$1\" || " +
                    "(dpkg -i \"$1\" && DEBIAN_FRONTEND=noninteractive apt-get install -f -y)";

                int code = await RunPrivilegedInstallScriptAsync(debScript, packagePath);
                if (code == 0)
                    return (true, false, ResolveInstalledSystemLauncher());
                return (false, code is 126 or 127, "");
            }

            if (packagePath.EndsWith(".rpm", StringComparison.OrdinalIgnoreCase))
            {
                const string rpmScript =
                    "chmod 0644 \"$1\" 2>/dev/null || true; " +
                    "if command -v dnf >/dev/null 2>&1; then " +
                        "dnf install -y \"$1\" || rpm -Uvh --replacepkgs --force \"$1\"; " +
                    "elif command -v zypper >/dev/null 2>&1; then " +
                        "zypper --non-interactive install --allow-unsigned-rpm \"$1\" || rpm -Uvh --replacepkgs --force \"$1\"; " +
                    "else " +
                        "rpm -Uvh --replacepkgs --force \"$1\"; " +
                    "fi";

                int code = await RunPrivilegedInstallScriptAsync(rpmScript, packagePath);
                if (code == 0)
                    return (true, false, ResolveInstalledSystemLauncher());
                return (false, code is 126 or 127, "");
            }
        }
        catch { }

        return (false, false, "");
    }

    public static bool RelaunchUpdatedApplication(string executablePath, bool relaunchInTray)
    {
        try
        {
            string target = string.IsNullOrWhiteSpace(executablePath)
                ? ResolveInstalledSystemLauncher()
                : executablePath;

            if (!File.Exists(target))
                return false;

            ProcessStartInfo psi;
            if (LinuxDependencyChecker.CommandExists("setsid"))
            {
                psi = new ProcessStartInfo
                {
                    FileName = "setsid",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add(target);
            }
            else
            {
                psi = new ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
            }

            if (relaunchInTray)
                psi.ArgumentList.Add("--autostart");

            return Process.Start(psi) != null;
        }
        catch
        {
            return false;
        }
    }

    private static string ResolveInstalledSystemLauncher()
    {
        if (File.Exists("/usr/bin/solovoice-ai"))
            return "/usr/bin/solovoice-ai";
        if (File.Exists("/opt/solovoice-ai/SoloVoice"))
            return "/opt/solovoice-ai/SoloVoice";
        return Environment.ProcessPath ?? "/usr/bin/solovoice-ai";
    }

    private static async Task<int> RunPrivilegedInstallScriptAsync(string shScript, string packagePath)
    {
        // Primary path: standard Freedesktop Polkit (`pkexec`) used by Ubuntu GNOME, KDE Plasma, Mint, Pop!_OS, Fedora
        if (LinuxDependencyChecker.CommandExists("pkexec"))
        {
            var psi = new ProcessStartInfo
            {
                FileName = "pkexec",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("sh");
            psi.ArgumentList.Add("-c");
            psi.ArgumentList.Add(shScript);
            psi.ArgumentList.Add("solovoice-updater");
            psi.ArgumentList.Add(packagePath);

            using var proc = Process.Start(psi);
            if (proc != null)
            {
                await proc.WaitForExitAsync();
                return proc.ExitCode;
            }
        }

        // Fallback for minimal window managers without `pkexec`: graphical askpass (`zenity` / `kdialog`) + `sudo -A`
        if (LinuxDependencyChecker.CommandExists("sudo") &&
            (LinuxDependencyChecker.CommandExists("zenity") || LinuxDependencyChecker.CommandExists("kdialog")))
        {
            string askPassScript = Path.Combine(GetTempUpdateDirectory(), $"sv_askpass_{Guid.NewGuid():N}.sh");
            try
            {
                string promptBody = LinuxDependencyChecker.CommandExists("zenity")
                    ? "#!/bin/sh\nexec zenity --password --title=\"SoloVoice AI Update\"\n"
                    : "#!/bin/sh\nexec kdialog --title \"SoloVoice AI Update\" --password \"Administrator password required to install SoloVoice AI update:\"\n";

                await File.WriteAllTextAsync(askPassScript, promptBody);
                TrySetUnixPermissions(askPassScript, isDirectory: false, executable: true);

                var psi = new ProcessStartInfo
                {
                    FileName = "sudo",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.Environment["SUDO_ASKPASS"] = askPassScript;
                psi.ArgumentList.Add("-A");
                psi.ArgumentList.Add("sh");
                psi.ArgumentList.Add("-c");
                psi.ArgumentList.Add(shScript);
                psi.ArgumentList.Add("solovoice-updater");
                psi.ArgumentList.Add(packagePath);

                using var proc = Process.Start(psi);
                if (proc != null)
                {
                    await proc.WaitForExitAsync();
                    return proc.ExitCode == 0 ? 0 : 126;
                }
            }
            catch { }
            finally
            {
                try { if (File.Exists(askPassScript)) File.Delete(askPassScript); } catch { }
            }
        }

        return -1;
    }

    private static void TrySetUnixPermissions(string path, bool isDirectory, bool executable)
    {
        if (OperatingSystem.IsWindows())
            return;

        try
        {
            UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite |
                                UnixFileMode.GroupRead | UnixFileMode.OtherRead;
            if (isDirectory || executable)
            {
                mode |= UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
            }
            File.SetUnixFileMode(path, mode);
        }
        catch { }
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
