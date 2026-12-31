using System.Diagnostics;
using System.Runtime.InteropServices;
using SoloVoice.Audio;

namespace SoloVoice.Services;

public enum LinuxPackageManager
{
    Unknown = 0,
    Apt = 1,    // Ubuntu, Debian, Linux Mint, Pop!_OS, Zorin, Elementary, Kali
    Dnf = 2,    // Fedora, RHEL, Nobara, AlmaLinux, Rocky
    Pacman = 3, // Arch, Manjaro, EndeavourOS, CachyOS, SteamOS
    Zypper = 4, // openSUSE Leap / Tumbleweed
    Apk = 5     // Alpine
}

public sealed record LinuxHealthReport(
    string DistroPrettyName,
    LinuxPackageManager PackageManager,
    bool IsPulseLibraryPresent,
    bool IsPactlPresent,
    bool IsAudioServerRunning,
    bool IsXInput2Present,
    bool IsRnNoisePresent,
    IReadOnlyList<string> MissingComponentDescriptions,
    IReadOnlyList<string> MissingOfficialPackages)
{
    public bool AllCoreAudioReady => IsPulseLibraryPresent && IsPactlPresent && IsAudioServerRunning;
    public bool HasMissingPackages => MissingOfficialPackages.Count > 0;
}

/// <summary>
/// Inspects the host Linux distribution for required audio/input libraries (`libpulse`, `pactl`,
/// `PipeWire / PulseAudio`, `libXi` for global hotkeys, `librnnoise.so`), reports any missing
/// components clearly in the UI, and automatically downloads &amp; installs them from the distribution's
/// official repositories using standard graphical Polkit (`pkexec`) without requiring terminal commands.
/// </summary>
public static class LinuxDependencyChecker
{
    public static LinuxPackageManager DetectPackageManager()
    {
        if (CommandExists("apt-get")) return LinuxPackageManager.Apt;
        if (CommandExists("dnf")) return LinuxPackageManager.Dnf;
        if (CommandExists("pacman")) return LinuxPackageManager.Pacman;
        if (CommandExists("zypper")) return LinuxPackageManager.Zypper;
        if (CommandExists("apk")) return LinuxPackageManager.Apk;
        return LinuxPackageManager.Unknown;
    }

    public static string ReadDistroPrettyName()
    {
        try
        {
            const string osRel = "/etc/os-release";
            if (File.Exists(osRel))
            {
                foreach (string line in File.ReadAllLines(osRel))
                {
                    if (line.StartsWith("PRETTY_NAME=", StringComparison.OrdinalIgnoreCase))
                        return line["PRETTY_NAME=".Length..].Trim().Trim('"', '\'');
                }
            }
        }
        catch { }
        return "Linux";
    }

    public static LinuxHealthReport CheckSystemHealth()
    {
        string distro = ReadDistroPrettyName();
        LinuxPackageManager pm = DetectPackageManager();

        PulseAudioSimpleInterop.ResetAvailabilityCache();
        bool hasPulseLib = PulseAudioSimpleInterop.IsPulseSimpleLibraryLoaded();
        bool hasPactl = AudioDeviceManager.IsPactlAvailable();
        bool serverRunning = false;
        if (hasPactl)
        {
            var (infoOk, _) = AudioDeviceManager.RunPactl(["info"], timeoutMs: 2500);
            serverRunning = infoOk;
        }

        bool hasXi = CanLoadAnyLibrary("libXi.so.6", "libXi.so", "/usr/lib/x86_64-linux-gnu/libXi.so.6", "/usr/lib64/libXi.so.6");
        bool hasRnNoise = File.Exists(Path.Combine(AppContext.BaseDirectory, "librnnoise.so"))
                          || CanLoadAnyLibrary("librnnoise.so.0", "librnnoise.so");

        var missingDescriptions = new List<string>();
        var packages = new HashSet<string>(StringComparer.Ordinal);

        if (!hasPulseLib)
        {
            missingDescriptions.Add("PipeWire / PulseAudio Client Library (libpulse-simple.so.0)");
            AddPackageFor(pm, packages, apt: "libpulse0", dnf: "pulseaudio-libs", pacman: "libpulse", zypper: "libpulse0", apk: "pulseaudio-libs");
        }

        if (!hasPactl)
        {
            missingDescriptions.Add("Virtual Microphone Routing Utility (pactl)");
            AddPackageFor(pm, packages, apt: "pulseaudio-utils", dnf: "pulseaudio-utils", pacman: "libpulse", zypper: "pulseaudio-utils", apk: "pulseaudio-utils");
        }

        if (!serverRunning && hasPactl)
        {
            // Try starting user-session pipewire-pulse automatically first
            TryStartUserAudioDaemon();
            var (retryOk, _) = AudioDeviceManager.RunPactl(["info"], timeoutMs: 2000);
            serverRunning = retryOk;
        }

        if (!serverRunning && !hasPactl)
        {
            AddPackageFor(pm, packages, apt: "pipewire-pulse", dnf: "pipewire-pulseaudio", pacman: "pipewire-pulse", zypper: "pipewire-pulseaudio", apk: "pipewire-pulse");
        }

        if (!hasXi)
        {
            missingDescriptions.Add("Global Hotkey Input Extension (libXi.so.6)");
            AddPackageFor(pm, packages, apt: "libxi6", dnf: "libXi", pacman: "libxi", zypper: "libXi6", apk: "libxi");
        }

        return new LinuxHealthReport(
            distro,
            pm,
            hasPulseLib,
            hasPactl,
            serverRunning,
            hasXi,
            hasRnNoise,
            missingDescriptions,
            packages.ToList());
    }

    private static void AddPackageFor(
        LinuxPackageManager pm,
        HashSet<string> target,
        string apt,
        string dnf,
        string pacman,
        string zypper,
        string apk)
    {
        string pkg = pm switch
        {
            LinuxPackageManager.Apt => apt,
            LinuxPackageManager.Dnf => dnf,
            LinuxPackageManager.Pacman => pacman,
            LinuxPackageManager.Zypper => zypper,
            LinuxPackageManager.Apk => apk,
            _ => ""
        };
        if (!string.IsNullOrWhiteSpace(pkg))
            target.Add(pkg);
    }

    /// <summary>
    /// Installs missing Linux packages from the distribution's official repositories via graphical Polkit (`pkexec`),
    /// starts the user PipeWire/PulseAudio daemon if needed, and creates the SoloVoice AI Virtual Microphone.
    /// </summary>
    public static async Task<(bool Success, string Message)> InstallMissingAndConfigureVirtualMicAsync(IProgress<string>? status)
    {
        var report = CheckSystemHealth();

        if (report.HasMissingPackages)
        {
            if (report.PackageManager == LinuxPackageManager.Unknown || !CommandExists("pkexec"))
            {
                return (false, BuildManualFallbackHint(report));
            }

            string pkgJoined = string.Join(" ", report.MissingOfficialPackages);
            status?.Report(Loc.Pick(
                $"Доустановка системных компонентов ({pkgJoined}) из официального репозитория {report.DistroPrettyName}...",
                $"Installing missing system packages ({pkgJoined}) from official {report.DistroPrettyName} repositories..."));

            string shellCmd = report.PackageManager switch
            {
                LinuxPackageManager.Apt => $"apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y {pkgJoined}",
                LinuxPackageManager.Dnf => $"dnf install -y {pkgJoined}",
                LinuxPackageManager.Pacman => $"pacman -Sy --noconfirm --needed {pkgJoined}",
                LinuxPackageManager.Zypper => $"zypper --non-interactive install {pkgJoined}",
                LinuxPackageManager.Apk => $"apk add --no-cache {pkgJoined}",
                _ => ""
            };

            if (!string.IsNullOrEmpty(shellCmd))
            {
                int exitCode = await RunProcessAsync("pkexec", ["sh", "-c", shellCmd]);
                if (exitCode == 126 || exitCode == 127)
                {
                    return (false, Loc.Get("vb_cancelled"));
                }
                if (exitCode != 0)
                {
                    return (false, BuildManualFallbackHint(report));
                }
            }
        }

        TryStartUserAudioDaemon();
        await Task.Delay(400);

        var postReport = CheckSystemHealth();
        if (!postReport.AllCoreAudioReady)
        {
            return (false, BuildManualFallbackHint(postReport));
        }

        status?.Report(Loc.Pick(
            "Создание виртуального микрофона SoloVoice AI Microphone (PipeWire / PulseAudio)...",
            "Creating SoloVoice AI Microphone virtual audio source (PipeWire / PulseAudio)..."));

        bool created = AudioDeviceManager.EnsureVirtualMicrophoneCreated(out string diag);
        if (!created)
        {
            return (false, diag);
        }

        var captures = AudioDeviceManager.GetCaptureDevices();
        var virtMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(captures);
        if (virtMic != null)
        {
            AudioDeviceManager.SetDefaultSource(virtMic.Id);
        }

        return (true, Loc.Pick(
            "✓ Все компоненты Linux проверены, виртуальный микрофон «SoloVoice AI Microphone» активен!",
            "✓ All Linux audio components verified — 'SoloVoice AI Microphone' is active!"));
    }

    public static void TryStartUserAudioDaemon()
    {
        try
        {
            if (CommandExists("systemctl"))
            {
                RunDetached("systemctl", ["--user", "start", "pipewire", "pipewire-pulse", "wireplumber"]);
            }
            if (CommandExists("pulseaudio"))
            {
                RunDetached("pulseaudio", ["--start"]);
            }
        }
        catch { }
    }

    public static void OpenLinuxSoundSettings()
    {
        (string Cmd, string[] Args)[] candidates =
        [
            ("pavucontrol", []),
            ("pwvucontrol", []),
            ("gnome-control-center", ["sound"]),
            ("systemsettings", ["kcm_pulseaudio"]),
            ("systemsettings5", ["kcm_pulseaudio"]),
            ("cinnamon-settings", ["sound"]),
            ("mate-volume-control", []),
            ("xfce4-settings-manager", [])
        ];

        foreach (var (cmd, args) in candidates)
        {
            if (CommandExists(cmd))
            {
                RunDetached(cmd, args);
                return;
            }
        }
    }

    private static string BuildManualFallbackHint(LinuxHealthReport report)
    {
        string pkgs = report.MissingOfficialPackages.Count > 0
            ? string.Join(" ", report.MissingOfficialPackages)
            : "libpulse0 pulseaudio-utils";

        return Loc.Pick(
            $"Не хватает системных аудиокомпонентов ({pkgs}). Подключите интернет и нажмите кнопку установки ещё раз.",
            $"Missing system audio components ({pkgs}). Please check your internet connection and click Install again.");
    }

    private static bool CanLoadAnyLibrary(params string[] names)
    {
        foreach (string name in names)
        {
            if (NativeLibrary.TryLoad(name, out IntPtr h) && h != IntPtr.Zero)
                return true;
        }
        return false;
    }

    public static bool CommandExists(string commandName)
    {
        if (string.IsNullOrWhiteSpace(commandName))
            return false;

        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathEnv))
            pathEnv = "/usr/local/bin:/usr/bin:/bin";

        foreach (string dir in pathEnv.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                string full = Path.Combine(dir, commandName);
                if (File.Exists(full))
                    return true;
            }
            catch { }
        }
        return false;
    }

    private static void RunDetached(string fileName, IReadOnlyList<string> args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (string a in args) psi.ArgumentList.Add(a);
            Process.Start(psi);
        }
        catch { }
    }

    private static async Task<int> RunProcessAsync(string fileName, IReadOnlyList<string> args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (string a in args) psi.ArgumentList.Add(a);

            using var proc = Process.Start(psi);
            if (proc == null) return -1;
            await proc.WaitForExitAsync();
            return proc.ExitCode;
        }
        catch
        {
            return -1;
        }
    }
}
