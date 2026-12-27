using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.RegularExpressions;
using SoloVoice.Audio;

namespace SoloVoice.Services;

public static class VbCableInstaller
{
    // Official direct links (Pack46 is latest as of 2026, plus future/fallback versions + live page scrape)
    private static readonly string[] CandidateUrls =
    [
        "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip",
        "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack47.zip",
        "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack45.zip",
        "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack43.zip"
    ];

    public const string OfficialWebsiteUrl = "https://vb-audio.com/Cable/";

    public static void OpenOfficialWebsite()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = OfficialWebsiteUrl,
                UseShellExecute = true
            });
        }
        catch { }
    }

    public static void OpenWindowsSoundSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "ms-settings:sound",
                UseShellExecute = true
            });
        }
        catch { }
    }

    public static void OpenClassicSoundControlPanel()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "control.exe",
                Arguments = "mmsys.cpl,,1",
                UseShellExecute = true
            });
        }
        catch { }
    }

    public static async Task<(bool Success, string Message)> DownloadAndInstallAsync(IProgress<string>? status)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "SoloVoice_VBCable_" + Guid.NewGuid().ToString("N")[..8]);
        string zipPath = Path.Combine(tempDir, "VBCABLE_Driver_Pack.zip");

        try
        {
            Directory.CreateDirectory(tempDir);

            // Remember user's real headphones BEFORE installing VB-Cable (because Windows tries to switch output to CABLE Input!)
            var preRenders = AudioDeviceManager.GetRenderDevices();
            var realHeadphones = AudioDeviceManager.GetDefaultHeadphones(preRenders);

            byte[]? bytes = null;

            // 1. Check if bundled locally next to exe
            string localZip = Path.Combine(AppContext.BaseDirectory, "Drivers", "VBCABLE_Driver_Pack.zip");
            if (File.Exists(localZip))
            {
                bytes = await File.ReadAllBytesAsync(localZip);
            }

            // 2. Download official package from vb-audio.com over HTTPS only
            if (bytes == null || bytes.Length < 100_000)
            {
                status?.Report(Loc.Get("vb_dl_msg"));

                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (Windows NT 10.0; Win64; x64) SoloVoice/{GitHubAutoUpdater.CurrentDisplayVersion}");

                var urlsToTry = new List<string>(CandidateUrls);

                // Also scrape vb-audio.com/Cable/ in case a newer PackXX.zip was published
                try
                {
                    string html = await http.GetStringAsync(OfficialWebsiteUrl);
                    var match = Regex.Match(html, @"https://[^""'\s>]*VBCABLE_Driver_Pack\d*\.zip", RegexOptions.IgnoreCase);
                    if (match.Success && AuthenticodeVerifier.IsTrustedHttpsUrl(match.Value, "vb-audio.com"))
                    {
                        urlsToTry.Insert(0, match.Value);
                    }
                    else
                    {
                        var relMatch = Regex.Match(html, @"href=[""']([^""']*VBCABLE_Driver_Pack\d*\.zip)[""']", RegexOptions.IgnoreCase);
                        if (relMatch.Success)
                        {
                            string link = relMatch.Groups[1].Value;
                            if (!link.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                                link = "https://download.vb-audio.com/Download_CABLE/" + Path.GetFileName(link);
                            if (AuthenticodeVerifier.IsTrustedHttpsUrl(link, "vb-audio.com"))
                                urlsToTry.Insert(0, link);
                        }
                    }
                }
                catch { }

                foreach (string url in urlsToTry.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!AuthenticodeVerifier.IsTrustedHttpsUrl(url, "vb-audio.com"))
                        continue;

                    try
                    {
                        using var resp = await http.GetAsync(url);
                        if (resp.IsSuccessStatusCode)
                        {
                            byte[] candidate = await resp.Content.ReadAsByteArrayAsync();
                            // Verify PK zip magic header
                            if (candidate.Length > 100_000 && candidate[0] == 'P' && candidate[1] == 'K')
                            {
                                bytes = candidate;
                                break;
                            }
                        }
                    }
                    catch { }
                }
            }

            if (bytes == null || bytes.Length < 100_000)
            {
                return (false, Loc.Get("vb_dl_err"));
            }

            await File.WriteAllBytesAsync(zipPath, bytes);
            status?.Report(Loc.Get("vb_ext_msg"));

            string normalizedTemp = Path.GetFullPath(tempDir);
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in archive.Entries)
                {
                    string fullDest = Path.GetFullPath(Path.Combine(tempDir, entry.FullName));
                    if (!fullDest.StartsWith(normalizedTemp, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(fullDest);
                        continue;
                    }
                    string? parent = Path.GetDirectoryName(fullDest);
                    if (!string.IsNullOrEmpty(parent))
                        Directory.CreateDirectory(parent);
                    entry.ExtractToFile(fullDest, overwrite: true);
                }
            }

            string setupExe = Environment.Is64BitOperatingSystem
                ? Path.Combine(tempDir, "VBCABLE_Setup_x64.exe")
                : Path.Combine(tempDir, "VBCABLE_Setup.exe");

            if (!File.Exists(setupExe))
            {
                string? found = Directory.GetFiles(tempDir, "*Setup*x64*.exe", SearchOption.AllDirectories).FirstOrDefault()
                                ?? Directory.GetFiles(tempDir, "*Setup*.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (found == null)
                    return (false, Loc.Get("vb_err_no_exe"));
                setupExe = found;
            }

            // Strictly verify PE header & valid Authenticode signature before elevating with Verb = "runas"!
            if (!AuthenticodeVerifier.HasValidPeHeader(setupExe) ||
                AuthenticodeVerifier.VerifyExecutableSignature(setupExe) != AuthenticodeStatus.ValidTrusted)
            {
                return (false, Loc.Get("vb_err_sig"));
            }

            status?.Report(Loc.Get("vb_adm_msg"));
            await RunInstallerProcessAsync(setupExe, "-i -h");
            await Task.Delay(2000);

            bool installed = AudioDeviceManager.GetRenderDevices().Any(d => d.IsVirtualCable);

            if (!installed)
            {
                status?.Report(Loc.Get("vb_manual_prompt"));
                await RunInstallerProcessAsync(setupExe, "");
                await Task.Delay(2000);
                installed = AudioDeviceManager.GetRenderDevices().Any(d => d.IsVirtualCable);
            }

            if (installed)
            {
                if (realHeadphones != null)
                {
                    AudioDeviceManager.SetWindowsDefaultDevice(realHeadphones.Id);
                }

                var postCaptures = AudioDeviceManager.GetCaptureDevices();
                var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(postCaptures);
                if (cableOutMic != null)
                {
                    AudioDeviceManager.SetWindowsDefaultDevice(cableOutMic.Id);
                }

                return (true, Loc.Get("vb_done_ok"));
            }

            return (true, Loc.Get("vb_done_reboot"));
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return (false, Loc.Get("vb_cancelled"));
        }
        catch (Exception ex)
        {
            return (false, Loc.Fmt("vb_err_fmt", ex.Message));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    private static async Task RunInstallerProcessAsync(string exePath, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = arguments,
            WorkingDirectory = Path.GetDirectoryName(exePath)!,
            UseShellExecute = true,
            Verb = "runas"
        };

        using var proc = Process.Start(psi);
        if (proc != null)
        {
            await proc.WaitForExitAsync();
        }
    }
}
