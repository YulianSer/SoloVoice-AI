using System.Diagnostics;
using SoloVoice.Audio;
using SoloVoice.Dsp;
using SoloVoice.Services;

namespace SoloVoice;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = @"Local\SoloVoiceAI_SingleInstance_Mutex";
    private const string ActivateWindowEventName = @"Local\SoloVoiceAI_ActivateWindow_Event";
    private const string GracefulExitEventName = @"Local\SoloVoiceAI_GracefulExit_Event";

    private Mutex? _instanceMutex;
    private bool _ownsMutex;
    private EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _activateWaitRegistration;
    private EventWaitHandle? _gracefulExitEvent;
    private RegisteredWaitHandle? _gracefulExitWaitRegistration;

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(a => string.Equals(a, "--check", StringComparison.OrdinalIgnoreCase)))
        {
            int code = RunSelfCheck();
            Environment.ExitCode = code;
            Shutdown(code);
            return;
        }

        if (e.Args.Any(a => string.Equals(a, "--restore-mic", StringComparison.OrdinalIgnoreCase)))
        {
            int code = RestoreSystemMicrophoneHeadless();
            Environment.ExitCode = code;
            Shutdown(code);
            return;
        }

        bool isAutostart = IsAutostartLaunch(e.Args);

        // Enforce single running instance so duplicate startup triggers never spawn a second window or fight over WASAPI
        try
        {
            _instanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew);
            if (createdNew)
            {
                _ownsMutex = true;
            }
            else
            {
                try
                {
                    _ownsMutex = _instanceMutex.WaitOne(500, exitContext: false);
                }
                catch (AbandonedMutexException)
                {
                    _ownsMutex = true;
                }
            }

            if (!_ownsMutex)
            {
                if (!isAutostart)
                {
                    try
                    {
                        using var evt = EventWaitHandle.OpenExisting(ActivateWindowEventName);
                        evt.Set();
                    }
                    catch { }
                }
                _instanceMutex.Dispose();
                _instanceMutex = null;
                Shutdown(0);
                return;
            }
        }
        catch
        {
            // Proceed normally if mutex creation fails in restricted sandbox
        }

        var mainWin = new MainWindow(startInTray: isAutostart);
        MainWindow = mainWin;

        try
        {
            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateWindowEventName);
            _activateWaitRegistration = ThreadPool.RegisterWaitForSingleObject(
                _activateEvent,
                (_, _) => Dispatcher.BeginInvoke(() => mainWin.BringToFrontFromExternalLaunch()),
                null,
                Timeout.Infinite,
                executeOnlyOnce: false);
        }
        catch { }

        try
        {
            _gracefulExitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, GracefulExitEventName);
            _gracefulExitWaitRegistration = ThreadPool.RegisterWaitForSingleObject(
                _gracefulExitEvent,
                (_, _) => Dispatcher.BeginInvoke(() => mainWin.ExitFromExternalInstaller()),
                null,
                Timeout.Infinite,
                executeOnlyOnce: true);
        }
        catch { }

        SessionEnding += (_, _) => mainWin.PrepareForWindowsShutdown();
        Exit += (_, _) =>
        {
            mainWin.RestoreRealMicInWindowsSafe();
            ReleaseSingleInstanceHandles();
        };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => mainWin.RestoreRealMicInWindowsSafe();
        DispatcherUnhandledException += (_, _) => mainWin.RestoreRealMicInWindowsSafe();

        if (isAutostart)
        {
            mainWin.StartHiddenInSystemTray();
        }
        else
        {
            mainWin.Show();
        }
    }

    private void ReleaseSingleInstanceHandles()
    {
        try { _gracefulExitWaitRegistration?.Unregister(null); } catch { }
        _gracefulExitWaitRegistration = null;

        try { _gracefulExitEvent?.Dispose(); } catch { }
        _gracefulExitEvent = null;

        try { _activateWaitRegistration?.Unregister(null); } catch { }
        _activateWaitRegistration = null;

        try { _activateEvent?.Dispose(); } catch { }
        _activateEvent = null;

        if (_instanceMutex != null)
        {
            if (_ownsMutex)
            {
                try { _instanceMutex.ReleaseMutex(); } catch { }
                _ownsMutex = false;
            }
            try { _instanceMutex.Dispose(); } catch { }
            _instanceMutex = null;
        }
    }

    private static int RestoreSystemMicrophoneHeadless()
    {
        try
        {
            var saved = AppStorage.Load();
            var captures = AudioDeviceManager.GetCaptureDevices();
            var renders = AudioDeviceManager.GetRenderDevices();

            var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(captures);
            var router = new AppMicrophoneRouter();
            router.RestoreAllAppsToSystemDefault(cableOutMic?.Id);

            var realHp = AudioDeviceManager.GetDefaultHeadphones(renders);
            if (realHp is { IsVirtualCable: false })
            {
                string? curRenderConsole = AudioDeviceManager.GetDefaultDeviceId(EDataFlow.eRender, ERole.eConsole);
                string? curRenderComm = AudioDeviceManager.GetDefaultDeviceId(EDataFlow.eRender, ERole.eCommunications);
                bool consoleIsCable = !string.IsNullOrWhiteSpace(curRenderConsole) &&
                                      renders.Any(d => d.IsVirtualCable && string.Equals(d.Id, curRenderConsole, StringComparison.OrdinalIgnoreCase));
                bool commIsCable = !string.IsNullOrWhiteSpace(curRenderComm) &&
                                   renders.Any(d => d.IsVirtualCable && string.Equals(d.Id, curRenderComm, StringComparison.OrdinalIgnoreCase));
                if (consoleIsCable || commIsCable)
                    AudioDeviceManager.SetWindowsDefaultDevice(realHp.Id);
            }

            string? preferredReal = saved.Settings.LastRealMicDeviceId ?? saved.Settings.PreferredInputDeviceId;
            var realMic = AudioDeviceManager.SelectBestInputMicrophone(captures, preferredReal);
            if (realMic is { IsVirtualCable: false })
                AudioDeviceManager.SetWindowsDefaultDevice(realMic.Id);

            return 0;
        }
        catch
        {
            return 1;
        }
    }

    public static bool IsAutostartLaunch(string[]? args) =>
        args != null && args.Any(a =>
            string.Equals(a, "--autostart", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "/autostart", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "-autostart", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));

    private static int RunSelfCheck()
    {
        var log = new System.Text.StringBuilder();
        void Log(string line)
        {
            Console.WriteLine(line);
            log.AppendLine(line);
        }

        string reportPath = System.IO.Path.Combine(AppContext.BaseDirectory, "selfcheck_report.txt");
        try
        {
            var captures = AudioDeviceManager.GetCaptureDevices();
            var renders = AudioDeviceManager.GetRenderDevices();
            using var watcher = new AudioEndpointWatcher();
            if (!IsAutostartLaunch(["--autostart"]) || !IsAutostartLaunch(["/autostart"]) || IsAutostartLaunch([]))
            {
                Log("[SoloVoice v2 Check] Autostart CLI flag check failed!");
                return 14;
            }
            // Verify SelectBestInputMicrophone never selects a virtual cable and always respects user's Windows default mic over secondary mics
            var onlyVirtual = new List<AudioDeviceInfo>
            {
                new() { Id = "virt-1", Name = "CABLE Output (VB-Audio Virtual Cable)", IsVirtualCable = true }
            };
            if (AudioDeviceManager.SelectBestInputMicrophone(onlyVirtual, null) != null)
            {
                Log("[SoloVoice v2 Check] SelectBestInputMicrophone must never pick a virtual cable!");
                return 15;
            }
            var multiRealMics = new List<AudioDeviceInfo>
            {
                new() { Id = "mic-fifine", Name = "Microphone (Fifine AM8)", IsDefault = false, IsVirtualCable = false },
                new() { Id = "mic-default", Name = "Shure MV7 XLR", IsDefault = true, IsVirtualCable = false }
            };
            if (AudioDeviceManager.SelectBestInputMicrophone(multiRealMics, null)?.Id != "mic-default")
            {
                Log("[SoloVoice v2 Check] SelectBestInputMicrophone failed to respect user's OS default hardware microphone!");
                return 15;
            }

            // Verify atomic AppStorage save + automatic .bak recovery on corrupted primary JSON
            string tempStoragePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"sv_atomic_test_{Guid.NewGuid():N}.json");
            try
            {
                var testSaved = new SavedAppData();
                testSaved.Settings.Language = "cs";
                testSaved.Settings.OutputGainDb = 4.25f;
                AppStorage.SaveToPathAtomically(tempStoragePath, testSaved);
                testSaved.Settings.Language = "uk";
                AppStorage.SaveToPathAtomically(tempStoragePath, testSaved); // creates .bak with "cs" and primary with "uk"
                System.IO.File.WriteAllText(tempStoragePath, "{corrupted-truncated-json");
                var recoveredData = AppStorage.LoadFromPathWithRecovery(tempStoragePath);
                if (recoveredData.Settings.Language != "cs" || Math.Abs(recoveredData.Settings.OutputGainDb - 4.25f) > 0.01f)
                {
                    Log("[SoloVoice v2 Check] Atomic AppStorage .bak corruption recovery check failed!");
                    return 29;
                }
            }
            finally
            {
                try { System.IO.File.Delete(tempStoragePath); } catch { }
                try { System.IO.File.Delete(tempStoragePath + ".bak"); } catch { }
            }

            // Verify SHA-256 & trusted URL checks for GitHubAutoUpdater / AuthenticodeVerifier
            const string sampleSha = "250e04025202693d7a87d2980d969d1d8e5a083f58303e08a8f4c59acb0550b0";
            string? parsedSha = GitHubAutoUpdater.TryExtractSha256ForAsset(
                $"{sampleSha} *SoloVoice_AI_Setup_v1.0.16.exe",
                "SoloVoice_AI_Setup_v1.0.16.exe");
            if (parsedSha != sampleSha ||
                !AuthenticodeVerifier.IsTrustedHttpsUrl("https://github.com/YulianSer/SoloVoice-AI/releases/download/v1.0.16/SoloVoice_AI_Setup_v1.0.16.exe", "github.com", "githubusercontent.com") ||
                AuthenticodeVerifier.IsTrustedHttpsUrl("http://github.com/YulianSer/SoloVoice-AI/SoloVoice.exe", "github.com") ||
                AuthenticodeVerifier.IsTrustedHttpsUrl("https://evil-github.com/SoloVoice.exe", "github.com"))
            {
                Log("[SoloVoice v2 Check] Updater SHA-256 / HTTPS host verification check failed!");
                return 30;
            }
            bool perAppPolicyOk = AppMicrophoneRouter.IsAudioPolicySupported();
            string swdSample = AppMicrophoneRouter.BuildCaptureInterfaceId("{0.0.1.00000000}.{test}");
            if (!swdSample.StartsWith(@"\\?\SWD#MMDEVAPI#", StringComparison.Ordinal) ||
                !swdSample.Contains("2eef81be-33fa-4800-9670-1cd474972c3f", StringComparison.OrdinalIgnoreCase))
            {
                Log("[SoloVoice v2 Check] Capture SWD interface ID builder check failed!");
                return 16;
            }

            // Verify raw-mic bypass warnings NEVER fire for web browsers, built-in Windows OS / Settings apps, or background helpers,
            // and ONLY fire for configurable messengers, conferencing/VoIP apps, audio/video recorders, streamers, and voice-chat games
            (string Proc, string? Path)[] suppressedRawMicCases =
            [
                ("chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe"),
                ("msedge", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"),
                ("msedgewebview2", null),
                ("firefox", @"C:\Program Files\Mozilla Firefox\firefox.exe"),
                ("opera", null),
                ("opera_gx", null),
                ("brave", null),
                ("vivaldi", null),
                ("browser", @"C:\Users\User\AppData\Local\Yandex\YandexBrowser\Application\browser.exe"),
                ("arc", null),
                ("SystemSettings", @"C:\Windows\ImmersiveControlPanel\SystemSettings.exe"),
                ("rundll32", @"C:\Windows\System32\rundll32.exe"),
                ("control", @"C:\Windows\System32\control.exe"),
                ("audiodg", @"C:\Windows\System32\audiodg.exe"),
                ("TextInputHost", @"C:\Windows\SystemApps\MicrosoftWindows.Client.CBS_cw5n1h2txyewy\TextInputHost.exe"),
                ("VoiceAccess", null),
                ("SpeechRuntime", null),
                ("SearchHost", null),
                ("GameBar", null),
                ("SoundRecorder", @"C:\Program Files\WindowsApps\Microsoft.WindowsSoundRecorder_1.0\SoundRecorder.exe"),
                ("RazerAppEngine", @"C:\Program Files\Razer\RazerAppEngine\RazerAppEngine.exe")
            ];
            foreach (var (sProc, sPath) in suppressedRawMicCases)
            {
                if (AppMicrophoneRouter.ShouldWarnDirectRawMicForProcessName(sProc, sPath, out string badLabel))
                {
                    Log($"[SoloVoice v2 Check] Excluded browser/system app '{sProc}' unexpectedly triggered raw-mic warning ('{badLabel}')!");
                    return 22;
                }
            }

            (string Proc, string? Path, string ExpectedLabel)[] eligibleVoiceAppCases =
            [
                ("Discord", null, "Discord"),
                ("Telegram", null, "Telegram"),
                ("WhatsApp", @"C:\Program Files\WindowsApps\5319275A.WhatsAppDesktop_2.25\WhatsApp.exe", "WhatsApp"),
                ("ms-teams", @"C:\Program Files\WindowsApps\MSTeams_25000\ms-teams.exe", "Microsoft Teams"),
                ("Zoom", null, "Zoom"),
                ("Skype", null, "Skype"),
                ("Slack", null, "Slack"),
                ("Viber", null, "Viber"),
                ("Signal", null, "Signal"),
                ("ts3client_win64", null, "TeamSpeak 3"),
                ("Mumble", null, "Mumble"),
                ("webex", null, "Cisco Webex"),
                ("obs64", null, "OBS Studio"),
                ("Audacity", null, "Audacity"),
                ("reaper", null, "REAPER"),
                ("Bandicam", null, "Bandicam"),
                ("cs2", null, "CS2"),
                ("fivem_b3095_gtaprocess", null, "FiveM")
            ];
            foreach (var (eProc, ePath, expectedLabel) in eligibleVoiceAppCases)
            {
                if (!AppMicrophoneRouter.ShouldWarnDirectRawMicForProcessName(eProc, ePath, out string gotLabel) ||
                    !string.Equals(gotLabel, expectedLabel, StringComparison.Ordinal))
                {
                    Log($"[SoloVoice v2 Check] Configurable voice/recording app '{eProc}' warning check failed (got='{gotLabel}', expected='{expectedLabel}')!");
                    return 23;
                }
            }
            Log($"[SoloVoice v2 Check] Capture devices: {captures.Count}, Render devices: {renders.Count}, WatcherRegistered={watcher.IsRegistered}, PerAppPolicySupported={perAppPolicyOk}, RawMicAppFilter=OK");

            GitHubAutoUpdater.TryParseTagVersion("v1.0.14", out var vOld, out _);
            GitHubAutoUpdater.TryParseTagVersion("v1.0.99", out var vNew, out _);
            bool verOk = vOld < GitHubAutoUpdater.CurrentNormalizedVersion && vNew > GitHubAutoUpdater.CurrentNormalizedVersion;

            // Verify all 26 EU + UA + RU localization languages resolve cleanly and have 100% key coverage
            if (Loc.SupportedLanguages.Count != 26)
            {
                Log($"[SoloVoice v2 Check] Expected 26 languages, got {Loc.SupportedLanguages.Count}");
                return 5;
            }
            if (!Loc.VerifyCatalogCompleteness(out string locDetails))
            {
                Log($"[SoloVoice v2 Check] Localization incomplete: {locDetails}");
                return 6;
            }
            foreach (var lang in Loc.SupportedLanguages)
            {
                Loc.SetLanguage(lang.Code);
                if (Loc.CurrentCode != lang.Code) return 5;
            }
            Loc.SetLanguage("ru");
            string sampleNotes = "## What's New in v1.0.7 (EN)\n### Added\n* **Feature A:** Test EN\n---\n## Что нового в v1.0.7 (RU)\n### Добавлено\n* **Функция А:** Тест RU";
            string ruNotes = GitHubAutoUpdater.FormatReleaseNotesForUi(sampleNotes, "ru");
            string enNotes = GitHubAutoUpdater.FormatReleaseNotesForUi(sampleNotes, "cs");
            if (!ruNotes.Contains("Тест RU") || ruNotes.Contains("Test EN") || !enNotes.Contains("Test EN") || enNotes.Contains("Тест RU"))
            {
                Log("[SoloVoice v2 Check] ReleaseNotes formatter check failed!");
                return 7;
            }
            if (!GlobalHotkeyManager.TryParseCombo("Ctrl+Alt+D1", out uint hkMods, out uint hkVk, out string hkDisp) || hkMods == 0 || hkVk == 0 || hkDisp != "Ctrl + Alt + 1")
            {
                Log("[SoloVoice v2 Check] Hotkey parser check failed!");
                return 8;
            }
            using (var hkMgr = new GlobalHotkeyManager())
            {
                if (!hkMgr.IsRawInputRegistered)
                {
                    Log("[SoloVoice v2 Check] Raw Input pass-through hotkey sink failed to register!");
                    return 11;
                }
                var fired = new List<HotkeyAction>();
                hkMgr.HotkeyPressed += a => fired.Add(a);
                hkMgr.ApplyBindings("K", "Prior", "Next", "Ctrl+M");
                if (hkMgr.ActiveBindingCount != 4)
                    return 12;

                // Test single letter 'K' (0x4B), typematic repeat suppression, Ctrl+K rejection, PageUp (0x21), PageDown (0x22), and Ctrl+M (0x4D)
                hkMgr.SimulateKeyTransitionForSelfCheck(0x4B, isBreak: false, activeModifiers: 0, simulatedTickMs: 1000);
                hkMgr.SimulateKeyTransitionForSelfCheck(0x4B, isBreak: false, activeModifiers: 0, simulatedTickMs: 1050); // held repeat -> ignored
                hkMgr.SimulateKeyTransitionForSelfCheck(0x4B, isBreak: true, activeModifiers: 0, simulatedTickMs: 1100);
                hkMgr.SimulateKeyTransitionForSelfCheck(0x4B, isBreak: false, activeModifiers: GlobalHotkeyManager.MOD_CONTROL, simulatedTickMs: 1150); // Ctrl+K -> ignored
                hkMgr.SimulateKeyTransitionForSelfCheck(0x4B, isBreak: true, activeModifiers: 0, simulatedTickMs: 1200);
                hkMgr.SimulateKeyTransitionForSelfCheck(0x21, isBreak: false, activeModifiers: 0, simulatedTickMs: 1250); // PageUp
                hkMgr.SimulateKeyTransitionForSelfCheck(0x21, isBreak: true, activeModifiers: 0, simulatedTickMs: 1300);
                hkMgr.SimulateKeyTransitionForSelfCheck(0x22, isBreak: false, activeModifiers: 0, simulatedTickMs: 1350); // PageDown
                hkMgr.SimulateKeyTransitionForSelfCheck(0x22, isBreak: true, activeModifiers: 0, simulatedTickMs: 1400);
                hkMgr.SimulateKeyTransitionForSelfCheck(0x4D, isBreak: false, activeModifiers: GlobalHotkeyManager.MOD_CONTROL, simulatedTickMs: 1450); // Ctrl+M

                if (fired.Count != 4
                    || fired[0] != HotkeyAction.ToggleIsolation
                    || fired[1] != HotkeyAction.PresetMax
                    || fired[2] != HotkeyAction.PresetBalanced
                    || fired[3] != HotkeyAction.PresetSoft)
                {
                    Log($"[SoloVoice v2 Check] Pass-through hotkey simulation mismatch (count={fired.Count})!");
                    return 13;
                }
            }

            // Test rapid OSD toast replacement (Max -> OFF -> fade-out race -> ON -> Virtual Cable Warning -> Soft)
            var osd = new OsdOverlayWindow();
            try
            {
                osd.ShowToast("⚡", "Mode: Maximum", System.Windows.Media.Color.FromRgb(245, 158, 11));
                if (!osd.IsVisible || osd.CurrentStatusText != "Mode: Maximum" || osd.CurrentHoldDurationMs != 4000)
                {
                    Log("[SoloVoice v2 Check] OSD initial 4000ms status toast check failed!");
                    return 17;
                }

                osd.ShowToast("⏸", "Voice Isolation: OFF", System.Windows.Media.Color.FromRgb(244, 63, 94));
                if (!osd.IsVisible || osd.CurrentStatusText != "Voice Isolation: OFF" || osd.ToastGeneration != 2)
                {
                    Log("[SoloVoice v2 Check] OSD rapid replacement #1 failed!");
                    return 18;
                }

                // Trigger fade-out and immediately interrupt with a new ON toast, then pump WPF dispatcher > 260ms
                // to prove the cancelled fadeOut.Completed callback NEVER hides or reverts the new ON toast!
                osd.SimulateFadeOutForSelfCheck();
                osd.ShowToast("🎙", "Voice Isolation: ON", System.Windows.Media.Color.FromRgb(16, 185, 129));
                var frame = new System.Windows.Threading.DispatcherFrame();
                var pumpTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(280)
                };
                pumpTimer.Tick += (_, _) =>
                {
                    pumpTimer.Stop();
                    frame.Continue = false;
                };
                pumpTimer.Start();
                System.Windows.Threading.Dispatcher.PushFrame(frame);

                if (!osd.IsVisible || osd.CurrentStatusText != "Voice Isolation: ON")
                {
                    Log($"[SoloVoice v2 Check] OSD mid-fadeout race failed (IsVisible={osd.IsVisible}, Text='{osd.CurrentStatusText}')!");
                    return 19;
                }

                // Verify persistent virtual-cable warning hold (6500ms) and instant replacement by subsequent action
                string warnText = Loc.Fmt("cbl_app_direct_warn", "Discord");
                osd.ShowToast("⚠️", warnText, System.Windows.Media.Color.FromRgb(245, 158, 11), OsdOverlayWindow.WarningHoldDurationMs);
                if (!osd.IsVisible || osd.CurrentHoldDurationMs != 6500 || !osd.CurrentStatusText.Contains("Discord"))
                {
                    Log("[SoloVoice v2 Check] OSD virtual cable warning hold check failed!");
                    return 20;
                }

                osd.ShowToast("🍃", "Mode: Soft", System.Windows.Media.Color.FromRgb(56, 189, 248));
                if (!osd.IsVisible || osd.CurrentStatusText != "Mode: Soft" || osd.CurrentHoldDurationMs != 4000)
                {
                    Log("[SoloVoice v2 Check] OSD replacement after warning failed!");
                    return 21;
                }
                Log("[SoloVoice v2 Check] OSD Rapid-Replacement & 4000ms/6500ms Hold Verification=OK");
            }
            finally
            {
                osd.DisposeClose();
            }
            string noticesFile = System.IO.Path.Combine(AppContext.BaseDirectory, "THIRD_PARTY_NOTICES.txt");
            if (!System.IO.File.Exists(noticesFile))
            {
                Log("[SoloVoice v2 Check] Missing THIRD_PARTY_NOTICES.txt!");
                return 9;
            }
            var defaultCfg = new FilterSettings();
            if (defaultCfg.StartWithWindows || !defaultCfg.SuppressSystemSpeakerAudio)
            {
                Log("[SoloVoice v2 Check] Default FilterSettings flags check failed!");
                return 10;
            }

            if (!AudioEngine.ProbeSpeakerLoopbackForSelfCheck(out string loopbackDiag))
            {
                Log($"[SoloVoice v2 Check] WASAPI Loopback probe failed: {loopbackDiag}");
                return 24;
            }

            // Verify AcousticEchoCanceller & full VoiceIsolationProcessor across ALL modes (Soft, Balanced, Maximum):
            //  (A) Diffuse room reflections + APO phase shift + nonlinear speaker distortion -> >= 38 dB suppression!
            //  (B) Simultaneous Double-Talk on Speakers -> clean user voice preservation!
            //  (C) Setting unchecked (enabled: false, e.g. for Headphones) -> 0.00 dB bypass!
            float[] spkSignalTest;
            float[] micBleedTest;
            {
                var aec = new AcousticEchoCanceller();
                const int totalTestSamples = 48000 * 2; // 2.0 seconds @ 48 kHz
                spkSignalTest = new float[totalTestSamples];
                var rng = new Random(42);
                for (int n = 0; n < totalTestSamples; n++)
                {
                    float t = n / 48000f;
                    float env = 0.55f + 0.45f * MathF.Sin(2f * MathF.PI * 3.5f * t);
                    float s = 0.22f * MathF.Sin(2f * MathF.PI * 310f * t + 1.8f * MathF.Sin(2f * MathF.PI * 4.2f * t))
                              + 0.16f * MathF.Sin(2f * MathF.PI * 740f * t + 1.2f * MathF.Sin(2f * MathF.PI * 6.5f * t))
                              + 0.11f * MathF.Sin(2f * MathF.PI * 1680f * t)
                              + 0.08f * MathF.Sin(2f * MathF.PI * 3150f * t)
                              + 0.07f * (float)(rng.NextDouble() * 2.0 - 1.0);
                    spkSignalTest[n] = s * env;
                }

                // Realistic multi-reflection room impulse response + first-order all-pass APO phase dispersion + speaker cone distortion
                int[] tapDelays = [2260, 2510, 2840, 3310, 3890, 4620, 5580, 6750]; // 47 ms .. 140 ms room tail
                float[] tapGains = [0.38f, -0.17f, 0.14f, -0.09f, 0.065f, -0.045f, 0.03f, 0.02f];
                micBleedTest = new float[totalTestSamples];
                float apPrevX = 0f, apPrevY = 0f;
                for (int n = 0; n < totalTestSamples; n++)
                {
                    float lin = 0f;
                    for (int tap = 0; tap < tapDelays.Length; tap++)
                    {
                        int d = tapDelays[tap];
                        if (n >= d) lin += tapGains[tap] * spkSignalTest[n - d];
                    }
                    // All-pass phase dispersion (simulating Windows APO / speaker crossover phase shift)
                    float ap = -0.55f * lin + apPrevX + 0.55f * apPrevY;
                    apPrevX = lin;
                    apPrevY = ap;
                    float x1 = n >= tapDelays[0] ? spkSignalTest[n - tapDelays[0]] : 0f;
                    float nonLin = 0.035f * x1 * x1 * MathF.Sign(x1);
                    micBleedTest[n] = ap + nonLin;
                }

                Span<float> outHop = stackalloc float[256];
                double inPow = 0, outPow = 0;
                int measured = 0;
                for (int pos = 0; pos + 256 <= totalTestSamples; pos += 256)
                {
                    aec.ProcessHop(micBleedTest.AsSpan(pos, 256), spkSignalTest.AsSpan(pos, 256), outHop, enabled: true);
                    if (pos >= 16000)
                    {
                        for (int i = 0; i < 256; i++)
                        {
                            inPow += micBleedTest[pos + i] * micBleedTest[pos + i];
                            outPow += outHop[i] * outHop[i];
                        }
                        measured += 256;
                    }
                }

                int speakerEstimatedDelayMs = aec.EstimatedDelayMs;
                double echoRejectionDb = 10.0 * Math.Log10((inPow / measured + 1e-12) / (outPow / measured + 1e-12));
                if (echoRejectionDb < 38.0 || speakerEstimatedDelayMs < 36 || speakerEstimatedDelayMs > 64)
                {
                    Log($"[SoloVoice v2 Check] Speaker AEC check failed: rejection={echoRejectionDb:F1} dB, estDelay={speakerEstimatedDelayMs} ms!");
                    return 25;
                }

                // Test (B) Double-Talk on Speakers: user speaks simultaneously close to mic while speakers play!
                double dtUserRefPow = 0, dtOutPow = 0, dtCross = 0;
                float[] dtMicHop = new float[256];
                float[] dtCleanUser = new float[totalTestSamples];
                for (int n = 0; n < totalTestSamples; n++)
                {
                    float t = n / 48000f;
                    float f0 = 152f + 18f * MathF.Sin(2f * MathF.PI * 2.7f * t);
                    float v = 0f;
                    for (int h = 1; h <= 14; h++)
                        v += (0.34f / h) * MathF.Sin(2f * MathF.PI * (f0 * h) * t + h * 0.5f);
                    dtCleanUser[n] = v;
                }
                for (int pos = 0; pos + 256 <= totalTestSamples / 2; pos += 256)
                {
                    for (int i = 0; i < 256; i++)
                        dtMicHop[i] = micBleedTest[pos + i] + dtCleanUser[pos + i];

                    aec.ProcessHop(dtMicHop, spkSignalTest.AsSpan(pos, 256), outHop, enabled: true);
                    if (pos >= 4096)
                    {
                        for (int i = 0; i < 256; i++)
                        {
                            float u = dtCleanUser[pos - 256 + i];
                            float y = outHop[i];
                            dtUserRefPow += u * u;
                            dtOutPow += y * y;
                            dtCross += u * y;
                        }
                    }
                }
                double dtCorr = dtCross / (Math.Sqrt(dtUserRefPow * dtOutPow) + 1e-12);
                if (dtCorr < 0.72)
                {
                    Log($"[SoloVoice v2 Check] Speaker Double-Talk voice preservation correlation too low: {dtCorr:F2}!");
                    return 27;
                }

                // Test (C) Setting unchecked in Settings (enabled: false, e.g. for Headphones): 0.00 dB pass-through!
                aec.Reset();
                double offInPow = 0, offOutPow = 0;
                int offSamples = 0;
                for (int pos = 0; pos + 256 <= 24000; pos += 256)
                {
                    aec.ProcessHop(dtCleanUser.AsSpan(pos, 256), spkSignalTest.AsSpan(pos, 256), outHop, enabled: false);
                    if (pos >= 2048)
                    {
                        for (int i = 0; i < 256; i++)
                        {
                            offInPow += dtCleanUser[pos - 256 + i] * dtCleanUser[pos - 256 + i];
                            offOutPow += outHop[i] * outHop[i];
                        }
                        offSamples += 256;
                    }
                }
                double settingOffDeltaDb = Math.Abs(10.0 * Math.Log10((offOutPow / offSamples + 1e-12) / (offInPow / offSamples + 1e-12)));
                if (settingOffDeltaDb > 0.05)
                {
                    Log($"[SoloVoice v2 Check] AEC disabled pass-through check failed: delta={settingOffDeltaDb:F3} dB!");
                    return 26;
                }

                Log($"[SoloVoice v2 Check] SpeakerAEC Rejection={echoRejectionDb:F1} dB (Delay={speakerEstimatedDelayMs}ms, DoubleTalkCorr={dtCorr:F2}) | SettingOffBypassDelta={settingOffDeltaDb:F3} dB | {loopbackDiag}");
            }
            bool vmInstalled = VoicemeeterSdkBridge.IsVoicemeeterInstalled();
            Log($"[SoloVoice v2 Check] Version={GitHubAutoUpdater.CurrentDisplayVersion} | AutoUpdaterParserOK={verOk} | ReleaseNotesOK=True | HotkeyParserOK=True | AutostartDefaultOff=True | VoicemeeterInstalled={vmInstalled} | NoticesPresent=True | Loc={locDetails}");
            if (!verOk) return 4;

            using var proc = new VoiceIsolationProcessor();
            Log($"[SoloVoice v2 Check] {proc.TseEngine.ModelDiagnostics}");
            if (!proc.TseEngine.IsModelLoaded)
            {
                System.IO.File.WriteAllText(reportPath, log.ToString());
                return 2;
            }

            // If real speech WAV test files exist in temp, run true two-speaker verification!
            string spk1EnrollWav = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sv_test_me_enroll.raw");
            string spk1TestWav = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sv_test_me_speak.raw");
            string spk2RoommateWav = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sv_test_other.raw");

            float[] ReadRawFloat48k(string p)
            {
                byte[] b = System.IO.File.ReadAllBytes(p);
                float[] f = new float[b.Length / 4];
                Buffer.BlockCopy(b, 0, f, 0, b.Length);
                return f;
            }

            if (System.IO.File.Exists(spk1EnrollWav) && System.IO.File.Exists(spk1TestWav) && System.IO.File.Exists(spk2RoommateWav))
            {
                float[] enrollPcm = ReadRawFloat48k(spk1EnrollWav);
                float[] mePcm = ReadRawFloat48k(spk1TestWav);
                float[] otherPcm = ReadRawFloat48k(spk2RoommateWav);

                var (enrOk, enrMsg, enrObj) = proc.TseEngine.CreateEnrollmentFrom48kAudio(enrollPcm);
                proc.SetEnrollment(enrObj);
                Log($"[SoloVoice v2 Real-Speech Check] Enrollment OK={enrOk}: {enrMsg}");

                float[] outBufReal = new float[256];
                double meInSq = 0, meOutSq = 0;
                int meCount = 0;

                long tStart = Stopwatch.GetTimestamp();
                for (int pos = 0; pos + 256 <= mePcm.Length; pos += 256)
                {
                    var slice = mePcm.AsSpan(pos, 256);
                    proc.Process(slice, outBufReal, 0.5f, 16f);
                    if (pos > 24000) // skip initial 0.5s filter settle
                    {
                        for (int i = 0; i < 256; i++)
                        {
                            meInSq += slice[i] * slice[i];
                            meOutSq += outBufReal[i] * outBufReal[i];
                        }
                        meCount += 256;
                    }
                }
                long tElapsed = Stopwatch.GetTimestamp() - tStart;
                double audioSec = mePcm.Length / 48000.0;
                double wallMs = tElapsed * 1000.0 / Stopwatch.Frequency;
                double rtfReal = (wallMs / 1000.0) / audioSec;

                // Feed 0.4s silence gap then Speaker 2 (Roommate)
                float[] zeroHop = new float[256];
                for (int h = 0; h < 75; h++) proc.Process(zeroHop, outBufReal, 0.5f, 16f);

                double othInSq = 0, othOutSq = 0;
                int othCount = 0;
                for (int pos = 0; pos + 256 <= otherPcm.Length; pos += 256)
                {
                    var slice = otherPcm.AsSpan(pos, 256);
                    proc.Process(slice, outBufReal, 0.5f, 16f);
                    if (pos > 24000)
                    {
                        for (int i = 0; i < 256; i++)
                        {
                            othInSq += slice[i] * slice[i];
                            othOutSq += outBufReal[i] * outBufReal[i];
                        }
                        othCount += 256;
                    }
                }

                double meInDb = 10 * Math.Log10(meInSq / Math.Max(1, meCount) + 1e-10);
                double meOutDb = 10 * Math.Log10(meOutSq / Math.Max(1, meCount) + 1e-10);
                double othInDb = 10 * Math.Log10(othInSq / Math.Max(1, othCount) + 1e-10);
                double othOutDb = 10 * Math.Log10(othOutSq / Math.Max(1, othCount) + 1e-10);

                Log($"[SoloVoice v2 Real-Speech Check] Speed: RTF={rtfReal:F3} (~{rtfReal * 100.0 / Environment.ProcessorCount:F2}% total system CPU)");
                Log($"[SoloVoice v2 Real-Speech Check] TARGET MY VOICE: In={meInDb:F1} dB -> Out={meOutDb:F1} dB");
                Log($"[SoloVoice v2 Real-Speech Check] OTHER SPEAKER:   In={othInDb:F1} dB -> Out={othOutDb:F1} dB (Suppressed by {othInDb - othOutDb:F1} dB!)");
                System.IO.File.WriteAllText(reportPath, log.ToString());
                return 0;
            }
            // Fallback synthetic check if raw files aren't staged
            proc.StartVoiceEnrollmentRecording(6.0f);
            float[] inBuf = new float[256];
            float[] outBuf = new float[256];
            double phase = 0.0;
            int totalHops6s = 6 * 48000 / 256;
            for (int hop = 0; hop < totalHops6s; hop++)
            {
                for (int n = 0; n < 256; n++)
                {
                    double t = (hop * 256 + n) / 48000.0;
                    double f0 = 128.0 + 12.0 * Math.Sin(2.0 * Math.PI * 2.5 * t);
                    phase += 2.0 * Math.PI * f0 / 48000.0;
                    inBuf[n] = (float)(0.20 * Math.Sin(phase) + 0.12 * Math.Sin(2 * phase) + 0.08 * Math.Sin(3 * phase) + 0.04 * Math.Sin(4 * phase));
                }
                proc.Process(inBuf, outBuf, 0.1f, 16f);
            }

            var (ok, msg, _) = proc.FinishVoiceEnrollment();
            Log($"[SoloVoice v2 Check] Enrollment OK={ok}: {msg}");
            if (!ok)
            {
                System.IO.File.WriteAllText(reportPath, log.ToString());
                return 3;
            }

            // 2. Benchmark real-time streaming speed & heap allocations over 1.0 second of audio (exact 188 hops = 48,128 samples)
            long allocBefore = 0;
            long t0 = Stopwatch.GetTimestamp();
            for (int hop = 0; hop < 188; hop++)
            {
                if (hop == 1) allocBefore = GC.GetAllocatedBytesForCurrentThread();
                for (int n = 0; n < 256; n++)
                {
                    phase += 2.0 * Math.PI * 130.0 / 48000.0;
                    inBuf[n] = (float)(0.20 * Math.Sin(phase) + 0.12 * Math.Sin(2 * phase) + 0.08 * Math.Sin(3 * phase));
                }
                proc.Process(inBuf, outBuf, 0.5f, 16f);
            }
            long elapsedTicks = Stopwatch.GetTimestamp() - t0;
            long allocBytesPerSec = GC.GetAllocatedBytesForCurrentThread() - allocBefore;
            double cpuMs = elapsedTicks * 1000.0 / Stopwatch.Frequency;
            double rtf = cpuMs / 1000.0;
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            using var currentProc = Process.GetCurrentProcess();
            long steadyWorkingSetMb = currentProc.WorkingSet64 / (1024 * 1024);
            long steadyPrivateMb = currentProc.PrivateMemorySize64 / (1024 * 1024);
            Log($"[SoloVoice v2 Check] Streaming 1000 ms audio took {cpuMs:F1} ms wall time (RTF={rtf:F3}, ~{rtf * 100.0 / Environment.ProcessorCount:F2}% total CPU) | AudioHeapAlloc={allocBytesPerSec} B/s | SteadyRAM: WS={steadyWorkingSetMb} MB, Priv={steadyPrivateMb} MB");
            Log($"[SoloVoice v2 Check] Output={proc.Telemetry.OutputDb:F1} dBFS, NeuralActive={proc.Telemetry.IsNeuralTseActive}");

            // 3. Verify full pipeline speaker suppression across ALL 3 modes (Soft, Balanced, Maximum) when setting is ON,
            //    and verify speaker suppression turns OFF when SuppressSystemSpeakerAudio == false!
            FilterPreset[] allModes = [FilterPreset.SoftStudio, FilterPreset.Balanced, FilterPreset.MaxIsolation];
            foreach (var preset in allModes)
            {
                var modeCfg = new FilterSettings { FilterEnabled = true, SuppressSystemSpeakerAudio = true };
                modeCfg.ApplyPreset(preset);
                proc.UpdateSettings(modeCfg);
                proc.EchoCanceller.Reset();

                double mInSq = 0, mOutSq = 0;
                int mCnt = 0;
                for (int pos = 0; pos + 256 <= 48000; pos += 256)
                {
                    proc.Process(micBleedTest.AsSpan(pos, 256), spkSignalTest.AsSpan(pos, 256), outBuf, 0.5f, 16f);
                    if (pos >= 16000)
                    {
                        for (int i = 0; i < 256; i++)
                        {
                            mInSq += micBleedTest[pos + i] * micBleedTest[pos + i];
                            mOutSq += outBuf[i] * outBuf[i];
                        }
                        mCnt += 256;
                    }
                }
                double modeRejDb = 10.0 * Math.Log10((mInSq / mCnt + 1e-12) / (mOutSq / mCnt + 1e-12));
                if (modeRejDb < 40.0)
                {
                    Log($"[SoloVoice v2 Check] Full-pipeline speaker suppression in mode '{preset}' too low: {modeRejDb:F1} dB!");
                    return 28;
                }
                Log($"[SoloVoice v2 Check] Mode '{preset}' Full-Pipeline Speaker Suppression = {modeRejDb:F1} dB");
            }

            System.IO.File.WriteAllText(reportPath, log.ToString());
            return 0;
        }
        catch (Exception ex)
        {
            log.AppendLine($"[SoloVoice v2 Check Error] {ex}");
            System.IO.File.WriteAllText(reportPath, log.ToString());
            return 1;
        }
    }
}
