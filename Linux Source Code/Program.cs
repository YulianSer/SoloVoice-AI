using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using SoloVoice.Audio;
using SoloVoice.Dsp;
using SoloVoice.Services;

namespace SoloVoice;

internal static class Program
{
    public static bool LaunchHiddenInTray { get; private set; }
    private static Socket? _ipcServerSocket;
    private static string _ipcSocketPath = "";
    public static event Action? ExternalActivateRequested;
    public static event Action? ExternalHideToTrayRequested;
    public static event Action? ExternalGracefulExitRequested;
    public static event Action<HotkeyAction>? ExternalHotkeyRequested;

    [STAThread]
    public static int Main(string[] args)
    {
        PulseAudioSimpleInterop.EnsureResolverRegistered();

        if (args.Any(a => string.Equals(a, "--check", StringComparison.OrdinalIgnoreCase)))
        {
            return RunHeadlessSelfCheck();
        }

        if (args.Any(a => string.Equals(a, "--restore-mic", StringComparison.OrdinalIgnoreCase)))
        {
            SignalExistingInstance("EXIT");
            Thread.Sleep(400);
            GlobalHotkeyManager.CleanupDesktopCompositorShortcutsStatic();
            var saved = AppStorage.Load();
            AudioDeviceManager.TeardownVirtualMicrophone(saved.Settings.LastRealMicDeviceId ?? saved.Settings.PreferredInputDeviceId);
            return 0;
        }

        if (args.Any(a => string.Equals(a, "--hide-tray", StringComparison.OrdinalIgnoreCase)))
        {
            SignalExistingInstance("HIDE");
            return 0;
        }

        int hkIdx = Array.FindIndex(args, a => string.Equals(a, "--hotkey", StringComparison.OrdinalIgnoreCase));
        if (hkIdx >= 0 && hkIdx + 1 < args.Length)
        {
            string rawAct = args[hkIdx + 1].Trim().ToLowerInvariant();
            string? actionName = rawAct switch
            {
                "toggle" or "toggleisolation" => nameof(HotkeyAction.ToggleIsolation),
                "max" or "presetmax" => nameof(HotkeyAction.PresetMax),
                "balanced" or "presetbalanced" => nameof(HotkeyAction.PresetBalanced),
                "soft" or "presetsoft" => nameof(HotkeyAction.PresetSoft),
                _ => null
            };
            if (actionName != null)
                SignalExistingInstance($"HOTKEY:{actionName}");
            return 0;
        }

        int exportIdx = Array.FindIndex(args, a => string.Equals(a, "--export-icons", StringComparison.OrdinalIgnoreCase));
        if (exportIdx >= 0 && exportIdx + 1 < args.Length)
        {
            string outDir = args[exportIdx + 1];
            Directory.CreateDirectory(outDir);
            File.WriteAllBytes(Path.Combine(outDir, "solovoice-64.png"), LinuxIconGenerator.RenderIconPngBytes(64, true));
            File.WriteAllBytes(Path.Combine(outDir, "solovoice-128.png"), LinuxIconGenerator.RenderIconPngBytes(128, true));
            File.WriteAllBytes(Path.Combine(outDir, "solovoice-256.png"), LinuxIconGenerator.RenderIconPngBytes(256, true));
            return 0;
        }

        LaunchHiddenInTray = IsAutostartLaunch(args);

        // Enforce single running instance via Unix Domain Socket IPC
        _ipcSocketPath = GetUserIpcSocketPath();
        if (TrySignalRunningInstance(LaunchHiddenInTray ? "PING" : "ACTIVATE"))
        {
            return 0;
        }

        StartIpcListener(_ipcSocketPath);

        try
        {
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            StopIpcListener();
        }
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .With(new FontManagerOptions
            {
                FontFallbacks =
                [
                    new FontFallback { FontFamily = new FontFamily("avares://SoloVoice/Assets/Fonts#Noto Sans Symbols 2") },
                    new FontFallback { FontFamily = new FontFamily("avares://SoloVoice/Assets/Fonts#Noto Emoji") }
                ]
            })
            .LogToTrace();

    public static bool IsAutostartLaunch(string[]? args) =>
        args != null && args.Any(a =>
            string.Equals(a, "--autostart", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));

    private static string GetUserIpcSocketPath()
    {
        string? runtimeDir = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        if (!string.IsNullOrWhiteSpace(runtimeDir) && Directory.Exists(runtimeDir))
            return Path.Combine(runtimeDir, "solovoice_ai_ipc.sock");

        string user = Environment.UserName;
        if (string.IsNullOrWhiteSpace(user)) user = "default";
        return Path.Combine(Path.GetTempPath(), $"solovoice_ai_ipc_{user}.sock");
    }

    private static bool SignalExistingInstance(string command) => TrySignalRunningInstance(command);

    private static bool TrySignalRunningInstance(string command)
    {
        string sockPath = string.IsNullOrEmpty(_ipcSocketPath) ? GetUserIpcSocketPath() : _ipcSocketPath;
        if (!File.Exists(sockPath))
            return false;

        try
        {
            using var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            client.SendTimeout = 600;
            client.ReceiveTimeout = 600;
            client.Connect(new UnixDomainSocketEndPoint(sockPath));
            byte[] payload = Encoding.UTF8.GetBytes(command);
            client.Send(payload);
            return true;
        }
        catch
        {
            try { File.Delete(sockPath); } catch { }
            return false;
        }
    }

    private static void StartIpcListener(string sockPath)
    {
        try
        {
            if (File.Exists(sockPath))
                File.Delete(sockPath);

            var server = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            server.Bind(new UnixDomainSocketEndPoint(sockPath));
            server.Listen(4);
            _ipcServerSocket = server;

            var thread = new Thread(() =>
            {
                byte[] buf = new byte[64];
                while (_ipcServerSocket != null)
                {
                    try
                    {
                        using var conn = server.Accept();
                        int n = conn.Receive(buf);
                        if (n > 0)
                        {
                            string cmd = Encoding.UTF8.GetString(buf, 0, n).Trim();
                            if (cmd == "ACTIVATE")
                                ExternalActivateRequested?.Invoke();
                            else if (cmd == "HIDE")
                                ExternalHideToTrayRequested?.Invoke();
                            else if (cmd == "EXIT")
                                ExternalGracefulExitRequested?.Invoke();
                            else if (cmd.StartsWith("HOTKEY:", StringComparison.OrdinalIgnoreCase) &&
                                     Enum.TryParse<HotkeyAction>(cmd["HOTKEY:".Length..], ignoreCase: true, out var hkAct))
                                ExternalHotkeyRequested?.Invoke(hkAct);
                        }
                    }
                    catch
                    {
                        if (_ipcServerSocket == null)
                            break;
                    }
                }
            })
            {
                Name = "SoloVoice-Linux-IPC",
                IsBackground = true
            };
            thread.Start();
        }
        catch { }
    }

    internal static void ReleaseIpcSocketForRelaunch() => StopIpcListener();

    private static void StopIpcListener()
    {
        var s = Interlocked.Exchange(ref _ipcServerSocket, null);
        if (s != null)
        {
            try { s.Close(); } catch { }
            try { s.Dispose(); } catch { }
        }
        if (!string.IsNullOrEmpty(_ipcSocketPath))
        {
            try { if (File.Exists(_ipcSocketPath)) File.Delete(_ipcSocketPath); } catch { }
        }
    }

    private static int RunHeadlessSelfCheck()
    {
        var log = new StringBuilder();
        void Log(string line)
        {
            Console.WriteLine(line);
            log.AppendLine(line);
        }

        try
        {
            if (!IsAutostartLaunch(["--autostart"]) || IsAutostartLaunch([]))
            {
                Log("[SoloVoice Linux Check] Autostart CLI flag check failed!");
                return 14;
            }

            // 1. Verify all 26 EU + UA + RU localization languages
            if (Loc.SupportedLanguages.Count != 26 || !Loc.VerifyCatalogCompleteness(out string locDetails))
            {
                Log($"[SoloVoice Linux Check] Localization check failed!");
                return 6;
            }

            // 2. Verify Linux process classifier excludes browsers & sound panels and flags voice apps
            if (AppMicrophoneRouter.ShouldWarnDirectRawMicForProcessName("firefox", "Firefox", out _) ||
                AppMicrophoneRouter.ShouldWarnDirectRawMicForProcessName("chrome", "Google Chrome", out _) ||
                AppMicrophoneRouter.ShouldWarnDirectRawMicForProcessName("pavucontrol", "Volume Control", out _))
            {
                Log("[SoloVoice Linux Check] Excluded browser/sound-panel unexpectedly triggered raw-mic warning!");
                return 22;
            }
            if (!AppMicrophoneRouter.ShouldWarnDirectRawMicForProcessName("discord", "Discord", out string dName) || dName != "Discord" ||
                !AppMicrophoneRouter.ShouldWarnDirectRawMicForProcessName("obs", "OBS", out string oName) || oName != "OBS Studio")
            {
                Log("[SoloVoice Linux Check] Voice/recording app warning classification failed!");
                return 23;
            }

            // 3. Verify atomic AppStorage .bak corruption recovery
            string tempStorage = Path.Combine(Path.GetTempPath(), $"sv_linux_atomic_{Guid.NewGuid():N}.json");
            try
            {
                var d1 = new SavedAppData();
                d1.Settings.Language = "uk";
                AppStorage.SaveToPathAtomically(tempStorage, d1);
                d1.Settings.Language = "de";
                AppStorage.SaveToPathAtomically(tempStorage, d1);
                File.WriteAllText(tempStorage, "{corrupt");
                var recovered = AppStorage.LoadFromPathWithRecovery(tempStorage);
                if (recovered.Settings.Language != "uk")
                    return 29;
            }
            finally
            {
                try { File.Delete(tempStorage); } catch { }
                try { File.Delete(tempStorage + ".bak"); } catch { }
            }

            // 4. Verify SHA-256 updater parser & hotkey parser
            const string sampleSha = "9e56cacb7af8731e91634b71f20dce10810103d063adc0e579b41554c69df60d";
            if (GitHubAutoUpdater.TryExtractSha256ForAsset($"{sampleSha} *SoloVoice_AI_v1.0.17_amd64.deb", "SoloVoice_AI_v1.0.17_amd64.deb") != sampleSha)
                return 30;

            if (!GlobalHotkeyManager.TryParseCombo("Ctrl+Alt+M", out uint mods, out Key key, out _) ||
                mods == 0 || key != Key.M)
                return 8;

            // 5. Verify PNG icon generator produces valid PNG header
            byte[] png = LinuxIconGenerator.RenderIconPngBytes(64, active: true);
            if (png.Length < 200 || png[0] != 0x89 || png[1] != 0x50 || png[2] != 0x4E || png[3] != 0x47)
                return 31;

            // 6. Verify neural ONNX engine + RNNoise + AVX2/SIMD Speaker AEC
            var health = LinuxDependencyChecker.CheckSystemHealth();
            using var proc = new VoiceIsolationProcessor();
            Log($"[SoloVoice Linux Check] Version={GitHubAutoUpdater.CurrentDisplayVersion} | Distro='{health.DistroPrettyName}' | PM={health.PackageManager} | RNNoiseLoaded={proc.RnNoise.IsNativeLoaded} | {proc.TseEngine.ModelDiagnostics} | Loc={locDetails}");
            if (!proc.TseEngine.IsModelLoaded)
                return 2;

            proc.StartVoiceEnrollmentRecording(6.0f);
            float[] inBuf = new float[256];
            float[] outBuf = new float[256];
            double phase = 0.0;
            for (int hop = 0; hop < 6 * 48000 / 256; hop++)
            {
                for (int n = 0; n < 256; n++)
                {
                    double t = (hop * 256 + n) / 48000.0;
                    phase += 2.0 * Math.PI * (130.0 + 10.0 * Math.Sin(2.0 * Math.PI * 2.5 * t)) / 48000.0;
                    inBuf[n] = (float)(0.20 * Math.Sin(phase) + 0.12 * Math.Sin(2 * phase) + 0.07 * Math.Sin(3 * phase));
                }
                proc.Process(inBuf, outBuf, 0.2f, 16f);
            }
            var (enrOk, enrMsg, _) = proc.FinishVoiceEnrollment();
            Log($"[SoloVoice Linux Check] Enrollment OK={enrOk}: {enrMsg}");
            if (!enrOk)
                return 3;

            long t0 = Stopwatch.GetTimestamp();
            for (int hop = 0; hop < 188; hop++)
                proc.Process(inBuf, outBuf, 0.4f, 16f);
            double cpuMs = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
            Log($"[SoloVoice Linux Check] Streaming 1000 ms took {cpuMs:F1} ms (RTF={cpuMs / 1000.0:F3}) | ALL CHECKS PASSED!");
            return 0;
        }
        catch (Exception ex)
        {
            Log($"[SoloVoice Linux Check Error] {ex}");
            return 1;
        }
    }
}
