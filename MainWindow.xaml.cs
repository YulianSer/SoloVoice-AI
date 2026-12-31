using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using SoloVoice.Audio;
using SoloVoice.Dsp;
using SoloVoice.Services;
using Forms = System.Windows.Forms;

namespace SoloVoice;

public partial class MainWindow : Window
{
    private readonly AudioEngine _audioEngine = new();
    private readonly DispatcherTimer _uiTimer;

    private FilterSettings _settings = new();
    private NeuralVoiceEnrollment _enrollment = new();

    private List<AudioDeviceInfo> _captureDevices = [];
    private List<AudioDeviceInfo> _renderDevices = [];
    private AudioDeviceInfo? _defaultHeadphones;

    private Forms.NotifyIcon? _trayIcon;
    private Forms.ToolStripMenuItem? _trayOpenItem;
    private Forms.ToolStripMenuItem? _trayToggleItem;
    private Forms.ToolStripMenuItem? _trayVcItem;
    private Forms.ToolStripMenuItem? _trayExitItem;
    private System.Drawing.Icon? _iconActive;
    private System.Drawing.Icon? _iconPaused;
    private bool _forceExit;
    private bool _suppressUiEvents;
    private bool _isInstallingVbCable;
    private bool _windowsMicRestoredOnExit;
    private bool _manualRealMicOverride;
    private bool _userSelectedNonCableOutput;
    private bool _hasStartedInitialUpdateCheck;
    private bool _isCleanedUp;
    private Action? _darkDialogPrimaryAction;

    // Autostart, 24/7 Per-App Virtual Cable Router & WASAPI Endpoint Watchdog
    private readonly bool _launchedInTray;
    private readonly AudioEndpointWatcher _endpointWatcher = new();
    private readonly AppMicrophoneRouter _appMicRouter = new();
    private readonly CancellationTokenSource _lifecycleCts = new();
    private readonly Dictionary<string, long> _notifiedDirectBypassAppTicks = new(StringComparer.OrdinalIgnoreCase);
    private AppMicRoutingSnapshot _latestAppRouting = AppMicRoutingSnapshot.Empty;
    private long _lastNoVirtualCableWarningTick;
    private bool _wasUsingVirtualCableOutput;
    private int _watchdogBusyFlag;
    private int _deviceSyncGeneration;
    private int _defaultCapGuardCount;
    private long _defaultCapGuardWindowTick;

    // GitHub Automatic Update state
    private GitHubUpdateInfo? _pendingUpdateInfo;
    private string? _downloadedUpdateExePath;
    private bool _userPostponedAutoUpdate;
    private bool _isDownloadingUpdate;

    // Global Hotkeys & Gaming-Laptop Bottom HUD Overlay
    private readonly GlobalHotkeyManager _hotkeyManager = new();
    private OsdOverlayWindow? _osdWindow;
    private HotkeyAction? _recordingHotkeyTarget;

    public MainWindow(bool startInTray = false)
    {
        _launchedInTray = startInTray;

        InitializeComponent();

        if (startInTray)
        {
            ShowInTaskbar = false;
            Visibility = Visibility.Hidden;
        }

        double workW = SystemParameters.WorkArea.Width;
        double workH = SystemParameters.WorkArea.Height;
        if (workW < 1210 || workH < 960)
        {
            MinWidth = Math.Min(1180, Math.Max(980, workW - 16));
            MinHeight = Math.Min(940, Math.Max(720, workH - 16));
            Width = Math.Min(1200, workW - 12);
            Height = Math.Min(950, workH - 12);
        }

        try { Icon = TrayIconBuilder.CreateWindowIcon(); } catch { }

        _suppressUiEvents = true;
        SettingsLangCombo.ItemsSource = Loc.SupportedLanguages;
        SettingsVmStripCombo.ItemsSource = new[]
        {
            "Strip #1 (Input 1)",
            "Strip #2 (Input 2)",
            "Strip #3 (Banana / Potato)",
            "Strip #4 (Potato)",
            "Strip #5 (Potato)"
        };
        _suppressUiEvents = false;

        LoadSavedConfiguration();
        SetupSystemTray();
        ApplyLanguageStrings();
        PopulateDevicesAndStartEngine();

        _hotkeyManager.HotkeyPressed += OnGlobalHotkeyPressed;
        ApplyConfiguredHotkeys();

        _endpointWatcher.DevicesChanged += OnSystemAudioDevicesChanged;
        _endpointWatcher.DefaultCaptureDeviceChanged += OnSystemDefaultCaptureDeviceChanged;
        _endpointWatcher.DefaultRenderDeviceChanged += OnSystemDefaultRenderDeviceChanged;
        SystemEvents.PowerModeChanged += OnSystemPowerModeChanged;

        _uiTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _uiTimer.Tick += UiTimer_Tick;
        if (!startInTray)
        {
            _uiTimer.Start();
        }

        _ = RunContinuousAudioRoutingWatchdogAsync(_lifecycleCts.Token);

        if (startInTray)
        {
            GitHubAutoUpdater.CleanupOldTempDownloads();
            _hasStartedInitialUpdateCheck = true;
            _ = CheckGitHubUpdateOnStartupAsync();
        }
    }

    private void LoadSavedConfiguration()
    {
        var saved = AppStorage.Load();
        _settings = saved.Settings;
        _enrollment = saved.Enrollment;

        if (_settings.ActivePreset != FilterPreset.Custom)
        {
            _settings.ApplyPreset(_settings.ActivePreset);
        }

        if (_settings.VoicePreset != VoiceChangerPreset.None)
        {
            _settings.ApplyVoiceChangerPreset(_settings.VoicePreset);
        }

        if (_settings.StartWithWindows)
        {
            // Keep HKCU\...\Run pointing to current exe with --autostart flag
            WindowsStartupManager.SetEnabled(true);
        }
        else
        {
            WindowsStartupManager.SyncWindowsRestartPolicy(false);
        }

        Loc.SetLanguage(_settings.Language);
        _settings.Language = Loc.CurrentCode;

        _audioEngine.Processor.SetEnrollment(_enrollment);
        _audioEngine.Processor.UpdateSettings(_settings);

        SyncUiFromSettings();
        RefreshEnrollmentSummary();
    }

    public void StartHiddenInSystemTray()
    {
        _uiTimer.Stop();
        ShowInTaskbar = false;
        Hide();
    }

    public void BringToFrontFromExternalLaunch() => RestoreFromTray();

    public void ExitFromExternalInstaller() => ExitApplication();

    public void PrepareForWindowsShutdown()
    {
        _forceExit = true;
        RestoreRealMicInWindowsSafe();
    }

    private void SaveConfiguration()
    {
        AppStorage.Save(_settings, _enrollment);
    }

    // --- Settings Modal & 26-Language Switching ---

    private void OpenSettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        _recordingHotkeyTarget = null;
        _suppressUiEvents = true;
        SettingsLangCombo.SelectedItem = Loc.SupportedLanguages.FirstOrDefault(l => l.Code == Loc.CurrentCode) ?? Loc.SupportedLanguages[0];
        SettingsAutostartCheck.IsChecked = _settings.StartWithWindows;
        SettingsAutoSwitchMicCheck.IsChecked = _settings.AutoSwitchWindowsMic;
        SettingsSuppressSpeakerEchoCheck.IsChecked = _settings.SuppressSystemSpeakerAudio;
        SettingsAutoUpdateCheck.IsChecked = _settings.AutoUpdateEnabled;
        SettingsOsdOverlayCheck.IsChecked = _settings.ShowHotkeyOsdOverlay;
        SettingsVmEnableCheck.IsChecked = _settings.UseVoicemeeterSdk;
        SettingsVmStripCombo.SelectedIndex = Math.Clamp(_settings.VoicemeeterStripNumber - 1, 0, 4);
        _suppressUiEvents = false;

        RefreshHotkeyButtonsUi();
        RefreshVoicemeeterSettingsUi();

        SettingsUpdateStatusText.Text = _pendingUpdateInfo != null
            ? Loc.Fmt("set_upd_avail", _pendingUpdateInfo.DisplayVersion)
            : Loc.Fmt("set_upd_cur", GitHubAutoUpdater.CurrentDisplayVersion);

        SettingsModal.Visibility = Visibility.Visible;
    }

    private void CloseSettingsModalBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_recordingHotkeyTarget != null)
        {
            _recordingHotkeyTarget = null;
            ApplyConfiguredHotkeys();
            RefreshHotkeyButtonsUi();
        }
        SettingsModal.Visibility = Visibility.Collapsed;
    }

    // --- Global Hotkey Recording, Registration & Bottom OSD Toast ---

    private void ApplyConfiguredHotkeys()
    {
        _hotkeyManager.ApplyBindings(
            _settings.HotkeyToggleIsolation,
            _settings.HotkeyPresetMax,
            _settings.HotkeyPresetBalanced,
            _settings.HotkeyPresetSoft);
    }

    private void RefreshHotkeyButtonsUi()
    {
        string noneTxt = Loc.Get("hk_none");
        string pressTxt = Loc.Get("hk_press");

        StyleHotkeyButton(HkToggleBtn, _recordingHotkeyTarget == HotkeyAction.ToggleIsolation, _settings.HotkeyToggleIsolation, noneTxt, pressTxt);
        StyleHotkeyButton(HkMaxBtn, _recordingHotkeyTarget == HotkeyAction.PresetMax, _settings.HotkeyPresetMax, noneTxt, pressTxt);
        StyleHotkeyButton(HkBalBtn, _recordingHotkeyTarget == HotkeyAction.PresetBalanced, _settings.HotkeyPresetBalanced, noneTxt, pressTxt);
        StyleHotkeyButton(HkSoftBtn, _recordingHotkeyTarget == HotkeyAction.PresetSoft, _settings.HotkeyPresetSoft, noneTxt, pressTxt);
    }

    private static void StyleHotkeyButton(System.Windows.Controls.Button btn, bool isRecording, string? boundSpec, string noneTxt, string pressTxt)
    {
        if (isRecording)
        {
            btn.Content = pressTxt;
            btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(55, 48, 163));
            btn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(129, 140, 248));
            return;
        }

        bool hasBinding = GlobalHotkeyManager.TryParseCombo(boundSpec, out _, out _, out string pretty);
        btn.Content = hasBinding ? pretty : noneTxt;
        btn.Background = new SolidColorBrush(hasBinding
            ? System.Windows.Media.Color.FromRgb(23, 35, 58)
            : System.Windows.Media.Color.FromRgb(27, 35, 52));
        btn.BorderBrush = new SolidColorBrush(hasBinding
            ? System.Windows.Media.Color.FromRgb(99, 102, 241)
            : System.Windows.Media.Color.FromRgb(35, 45, 66));
    }

    private void HotkeyRecordBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string tagStr || !Enum.TryParse<HotkeyAction>(tagStr, out var action))
            return;

        if (_recordingHotkeyTarget == action)
        {
            _recordingHotkeyTarget = null;
            ApplyConfiguredHotkeys();
            RefreshHotkeyButtonsUi();
            return;
        }

        _recordingHotkeyTarget = action;
        _hotkeyManager.UnregisterAll();
        RefreshHotkeyButtonsUi();
    }

    private void HotkeyClearBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string tagStr || !Enum.TryParse<HotkeyAction>(tagStr, out var action))
            return;

        _recordingHotkeyTarget = null;
        SetHotkeySlotValue(action, "");
        ApplyConfiguredHotkeys();
        RefreshHotkeyButtonsUi();
        SaveConfiguration();
    }

    private void SettingsOsdOverlayCheck_Click(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.ShowHotkeyOsdOverlay = SettingsOsdOverlayCheck.IsChecked == true;
        SaveConfiguration();
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (_recordingHotkeyTarget == null || SettingsModal.Visibility != Visibility.Visible)
            return;

        e.Handled = true;
        if (!GlobalHotkeyManager.TryCaptureFromKeyEvent(e, out bool shouldClear, out string? combo))
            return;

        var target = _recordingHotkeyTarget.Value;
        _recordingHotkeyTarget = null;

        if (shouldClear || string.IsNullOrWhiteSpace(combo))
        {
            SetHotkeySlotValue(target, "");
        }
        else
        {
            // Prevent duplicate keybindings across the 4 actions
            if (string.Equals(_settings.HotkeyToggleIsolation, combo, StringComparison.OrdinalIgnoreCase)) _settings.HotkeyToggleIsolation = "";
            if (string.Equals(_settings.HotkeyPresetMax, combo, StringComparison.OrdinalIgnoreCase)) _settings.HotkeyPresetMax = "";
            if (string.Equals(_settings.HotkeyPresetBalanced, combo, StringComparison.OrdinalIgnoreCase)) _settings.HotkeyPresetBalanced = "";
            if (string.Equals(_settings.HotkeyPresetSoft, combo, StringComparison.OrdinalIgnoreCase)) _settings.HotkeyPresetSoft = "";

            SetHotkeySlotValue(target, combo);
        }

        ApplyConfiguredHotkeys();
        RefreshHotkeyButtonsUi();
        SaveConfiguration();
    }

    private void SetHotkeySlotValue(HotkeyAction action, string val)
    {
        switch (action)
        {
            case HotkeyAction.ToggleIsolation: _settings.HotkeyToggleIsolation = val; break;
            case HotkeyAction.PresetMax: _settings.HotkeyPresetMax = val; break;
            case HotkeyAction.PresetBalanced: _settings.HotkeyPresetBalanced = val; break;
            case HotkeyAction.PresetSoft: _settings.HotkeyPresetSoft = val; break;
        }
    }

    private void OnGlobalHotkeyPressed(HotkeyAction action)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Send, () =>
        {
            if (_recordingHotkeyTarget != null)
                return;

            switch (action)
            {
                case HotkeyAction.ToggleIsolation:
                    ToggleMasterFilter();
                    ShowIsolationToggleOsd();
                    break;

                case HotkeyAction.PresetMax:
                    ApplyPresetViaHotkey(FilterPreset.MaxIsolation, "⚡", Loc.Get("pre_max"), System.Windows.Media.Color.FromRgb(245, 158, 11));
                    break;

                case HotkeyAction.PresetBalanced:
                    ApplyPresetViaHotkey(FilterPreset.Balanced, "🎙", Loc.Get("pre_bal"), System.Windows.Media.Color.FromRgb(99, 102, 241));
                    break;

                case HotkeyAction.PresetSoft:
                    ApplyPresetViaHotkey(FilterPreset.SoftStudio, "🍃", Loc.Get("pre_soft"), System.Windows.Media.Color.FromRgb(56, 189, 248));
                    break;
            }
        });
    }

    private void ShowIsolationToggleOsd()
    {
        ShowHotkeyOsdIfEnabled(
            _settings.FilterEnabled ? "🎙" : "⏸",
            _settings.FilterEnabled ? Loc.Get("osd_iso_on") : Loc.Get("osd_iso_off"),
            _settings.FilterEnabled
                ? System.Windows.Media.Color.FromRgb(16, 185, 129)
                : System.Windows.Media.Color.FromRgb(244, 63, 94));
    }

    private void ShowVoiceChangerToggleOsd()
    {
        if (_settings.VoiceChangerEnabled)
        {
            string presetName = GetActiveVoicePresetDisplayName();
            ShowHotkeyOsdIfEnabled("🎭", Loc.Fmt("osd_vc_on_fmt", presetName), System.Windows.Media.Color.FromRgb(139, 92, 246));
        }
        else
        {
            ShowHotkeyOsdIfEnabled("🎭", Loc.Get("osd_vc_off"), System.Windows.Media.Color.FromRgb(148, 163, 184));
        }
    }

    private void ApplyPresetViaHotkey(FilterPreset preset, string icon, string modeLabel, System.Windows.Media.Color accent)
    {
        _settings.FilterEnabled = true;
        _settings.ApplyPreset(preset);
        _audioEngine.Processor.UpdateSettings(_settings);
        SyncUiFromSettings();
        SaveConfiguration();
        ShowHotkeyOsdIfEnabled(icon, Loc.Fmt("osd_mode_fmt", modeLabel), accent);
    }

    private void ShowHotkeyOsdIfEnabled(string icon, string statusText, System.Windows.Media.Color accentColor)
    {
        if (!_settings.ShowHotkeyOsdOverlay || _forceExit || _isCleanedUp)
            return;

        _osdWindow ??= new OsdOverlayWindow();
        _osdWindow.ShowToast(icon, statusText, accentColor, OsdOverlayWindow.DefaultHoldDurationMs);
    }

    private void ShowCableWarningOsd(string warningText, System.Windows.Media.Color accentColor)
    {
        if (_forceExit || _isCleanedUp || _isInstallingVbCable)
            return;

        _osdWindow ??= new OsdOverlayWindow();
        _osdWindow.ShowToast("⚠️", warningText, accentColor, OsdOverlayWindow.WarningHoldDurationMs);
    }

    private void SettingsLangCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents || SettingsLangCombo.SelectedItem is not LanguageItem selected)
            return;

        if (selected.Code == Loc.CurrentCode)
            return;

        Loc.SetLanguage(selected.Code);
        _settings.Language = Loc.CurrentCode;
        ApplyLanguageStrings();
        PopulateDevicesAndStartEngine();
        SaveConfiguration();
    }

    private void SettingsAutostartCheck_Click(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        bool val = SettingsAutostartCheck.IsChecked == true;
        _settings.StartWithWindows = val;
        WindowsStartupManager.SetEnabled(val);
        SaveConfiguration();
    }

    private void RefreshVoicemeeterSettingsUi()
    {
        bool vmInstalled = VoicemeeterSdkBridge.IsVoicemeeterInstalled();
        SettingsVmStripCombo.IsEnabled = vmInstalled;

        if (_audioEngine.IsVoicemeeterModeActive)
        {
            string ed = string.IsNullOrWhiteSpace(_audioEngine.VoicemeeterBridge.ConnectedEditionName)
                ? "Voicemeeter"
                : _audioEngine.VoicemeeterBridge.ConnectedEditionName;
            LblVmStatus.Text = "✓ " + StripLeadingIcon(Loc.Fmt("vm_stat_active", ed, _settings.VoicemeeterStripNumber));
        }
        else if (!string.IsNullOrWhiteSpace(_audioEngine.VoicemeeterBridge.LastError) && _settings.UseVoicemeeterSdk)
        {
            LblVmStatus.Text = $"⚠️ {_audioEngine.VoicemeeterBridge.LastError}";
        }
        else
        {
            LblVmStatus.Text = vmInstalled ? Loc.Get("vm_stat_ready") : Loc.Get("vm_stat_none");
        }
    }

    private void SettingsVmEnableCheck_Click(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;

        bool wantVm = SettingsVmEnableCheck.IsChecked == true;
        if (wantVm && !VoicemeeterSdkBridge.IsVoicemeeterInstalled())
        {
            _suppressUiEvents = true;
            SettingsVmEnableCheck.IsChecked = false;
            _suppressUiEvents = false;
            _settings.UseVoicemeeterSdk = false;
            RefreshVoicemeeterSettingsUi();
            ShowDarkDialog("Voicemeeter SDK", Loc.Get("vm_err_not_installed"), "OK");
            return;
        }

        _settings.UseVoicemeeterSdk = wantVm;
        if (wantVm)
        {
            _ = RestoreRealMicInWindowsAsync();
        }

        PopulateDevicesAndStartEngine();
        RefreshVoicemeeterSettingsUi();
        SaveConfiguration();
    }

    private void SettingsVmStripCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents || SettingsVmStripCombo.SelectedIndex < 0)
            return;

        _settings.VoicemeeterStripNumber = SettingsVmStripCombo.SelectedIndex + 1;
        if (_settings.UseVoicemeeterSdk)
        {
            PopulateDevicesAndStartEngine();
            RefreshVoicemeeterSettingsUi();
        }
        SaveConfiguration();
    }

    private void SettingsAutoSwitchMicCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.AutoSwitchWindowsMic = SettingsAutoSwitchMicCheck.IsChecked == true;
        if (_settings.AutoSwitchWindowsMic)
        {
            _manualRealMicOverride = false;
            ActivateVirtualMicInWindows();
        }
        else
        {
            _ = RestoreRealMicInWindowsAsync();
        }
        SaveConfiguration();
    }

    private void SettingsAutoUpdateCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.AutoUpdateEnabled = SettingsAutoUpdateCheck.IsChecked == true;
        SaveConfiguration();
    }

    private void SettingsSuppressSpeakerEchoCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.SuppressSystemSpeakerAudio = SettingsSuppressSpeakerEchoCheck.IsChecked == true;
        _audioEngine.Processor.UpdateSettings(_settings);
        SaveConfiguration();
    }

    private async void CheckUpdatesNowBtn_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdatesNowBtn.IsEnabled = false;
        SettingsUpdateStatusText.Text = Loc.Get("set_upd_checking");

        var upd = await GitHubAutoUpdater.CheckForUpdateAsync();
        CheckUpdatesNowBtn.IsEnabled = true;

        if (upd != null)
        {
            SettingsModal.Visibility = Visibility.Collapsed;
            _pendingUpdateInfo = upd;
            _userPostponedAutoUpdate = false;
            await HandleDiscoveredUpdateAsync(upd);
        }
        else
        {
            SettingsUpdateStatusText.Text = Loc.Fmt("set_upd_latest", GitHubAutoUpdater.CurrentDisplayVersion);
        }
    }

    private static string StripLeadingIcon(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        int i = 0;
        while (i < text.Length)
        {
            char ch = text[i];
            if (char.IsLetterOrDigit(ch) || ch == '—' || ch == '-' || ch == '(' || ch == '«' || ch == '„' || ch == '"')
                break;
            i++;
        }
        return i > 0 && i < text.Length ? text[i..].TrimStart() : text;
    }

    private void ApplyLanguageStrings()
    {
        HeaderVersionText.Text = $"v{GitHubAutoUpdater.CurrentDisplayVersion}";

        Title = Loc.Get("win_title");
        HeaderSubtitleText.Text = Loc.Get("hdr_sub");
        SettingsBtnText.Text = StripLeadingIcon(Loc.Get("btn_settings"));
        TrayBtnText.Text = StripLeadingIcon(Loc.Get("btn_tray"));
        ExitBtnText.Text = StripLeadingIcon(Loc.Get("btn_exit"));

        // Settings Modal
        SettingsModalTitle.Text = StripLeadingIcon(Loc.Get("set_title"));
        LblSettingsLangHeader.Text = StripLeadingIcon(Loc.Get("set_lang_hdr"));
        LblSettingsLangDesc.Text = Loc.Get("set_lang_desc");

        LblHotkeysHeader.Text = StripLeadingIcon(Loc.Get("hk_hdr"));
        LblHotkeysDesc.Text = Loc.Get("hk_desc");
        LblHkToggle.Text = Loc.Get("hk_toggle");
        LblHkMax.Text = Loc.Get("hk_max");
        LblHkBal.Text = Loc.Get("hk_bal");
        LblHkSoft.Text = Loc.Get("hk_soft");
        SettingsOsdOverlayCheck.Content = Loc.Get("hk_osd_chk");
        RefreshHotkeyButtonsUi();

        LblVmHeader.Text = StripLeadingIcon(Loc.Get("vm_hdr"));
        LblVmDesc.Text = Loc.Get("vm_desc");
        SettingsVmEnableCheck.Content = Loc.Get("vm_enable_chk");
        LblVmStrip.Text = Loc.Get("vm_strip_lbl");
        RefreshVoicemeeterSettingsUi();

        LblSettingsSysHeader.Text = Loc.Get("set_sys_hdr");
        SettingsAutostartCheck.Content = Loc.Get("set_autostart_chk");
        SettingsAutoSwitchMicCheck.Content = Loc.Get("set_automic_chk");
        SettingsSuppressSpeakerEchoCheck.Content = Loc.Get("set_aec_chk");

        LblSettingsUpdateHeader.Text = Loc.Get("set_upd_hdr");
        CheckUpdatesNowBtn.Content = Loc.Get("set_upd_btn");
        LblSettingsAutoUpdateTitle.Text = Loc.Get("set_autoupd_chk");
        LblSettingsAutoUpdateDesc.Text = Loc.Get("set_autoupd_desc");
        SettingsUpdateStatusText.Text = _pendingUpdateInfo != null
            ? Loc.Fmt("set_upd_avail", _pendingUpdateInfo.DisplayVersion)
            : Loc.Fmt("set_upd_cur", GitHubAutoUpdater.CurrentDisplayVersion);
        CloseSettingsBtn.Content = Loc.Get("btn_done");

        // Meters
        LblMeterInput.Text = Loc.Get("m_in");
        LblMeterSuppressed.Text = Loc.Get("m_sup");
        LblMeterOutput.Text = Loc.Get("m_out");

        // Tabs
        TabIsolationRadio.ApplyTemplate();
        if (TabIsolationRadio.Template.FindName("TabIsoTitleText", TabIsolationRadio) is TextBlock tabIsoTxt)
            tabIsoTxt.Text = StripLeadingIcon(Loc.Get("tab_iso"));

        TabVoiceChangerRadio.ApplyTemplate();
        if (TabVoiceChangerRadio.Template.FindName("TabVcTitleText", TabVoiceChangerRadio) is TextBlock tabVcTxt)
            tabVcTxt.Text = StripLeadingIcon(Loc.Get("tab_vc"));

        // Left Column Cards
        LblCardDevices.Text = Loc.Get("dev_title");
        RefreshDevicesBtnText.Text = StripLeadingIcon(Loc.Get("btn_refresh"));
        LblInputMic.Text = Loc.Get("dev_in");
        LblOutputCable.Text = Loc.Get("dev_out");

        LblCardProfile.Text = Loc.Get("prof_title");
        ResetProfileBtn.Content = Loc.Get("btn_reset");

        LblCardTest.Text = Loc.Get("test_title");
        LblTestDesc.Text = Loc.Get("test_desc");
        if (!_audioEngine.Processor.IsRecordingAbTest)
            RecordAbBtnText.Text = StripLeadingIcon(Loc.Get("btn_rec_test"));
        PlayRawBtnText.Text = StripLeadingIcon(Loc.Get("btn_play_raw"));
        PlayCleanBtnText.Text = StripLeadingIcon(Loc.Get("btn_play_clean"));

        // Right Column: Presets & Mic Types
        LblRightHeader.Text = Loc.Get("proc_title");

        LblPresetMaxTitle.Text = Loc.Get("pre_max");
        LblPresetMaxSub.Text = Loc.Get("pre_max_sub");
        PresetMaxRadio.ToolTip = Loc.Get("pre_max_exp");

        LblPresetBalTitle.Text = Loc.Get("pre_bal");
        LblPresetBalSub.Text = Loc.Get("pre_bal_sub");
        PresetBalancedRadio.ToolTip = Loc.Get("pre_bal_exp");

        LblPresetSoftTitle.Text = Loc.Get("pre_soft");
        LblPresetSoftSub.Text = Loc.Get("pre_soft_sub");
        PresetSoftRadio.ToolTip = Loc.Get("pre_soft_exp");

        LblMicTypeHeader.Text = Loc.Get("mic_hdr");
        LblMicHeadset.Text = StripLeadingIcon(Loc.Get("mic_headset"));
        LblMicCondenser.Text = StripLeadingIcon(Loc.Get("mic_condenser"));
        LblMicDynamic.Text = StripLeadingIcon(Loc.Get("mic_dynamic"));
        LblMicLaptop.Text = StripLeadingIcon(Loc.Get("mic_laptop"));

        // Detailed Setting Descriptions
        LblSliderTse.Text = Loc.Get("sl_tse");
        LblSliderTseDesc.Text = Loc.Get("sl_tse_desc");

        LblSliderAgc.Text = Loc.Get("sl_agc");
        LblSliderAgcDesc.Text = Loc.Get("sl_agc_desc");

        LblStudioToneTitle.Text = Loc.Get("chk_tone");
        LblStudioToneDesc.Text = Loc.Get("chk_tone_desc");

        LblSliderSilence.Text = Loc.Get("sl_sil");
        LblSliderSilenceDesc.Text = Loc.Get("sl_sil_desc");

        LblSliderGain.Text = Loc.Get("sl_gain");
        LblSliderGainDesc.Text = Loc.Get("sl_gain_desc");

        LblCloseToTrayTitle.Text = Loc.Get("chk_tray");
        LblAutoSwitchNote.Text = Loc.Get("lbl_autoswitch");

        // Voice Changer Tab (12 Tuned Default Presets)
        LblVcPresetsHeader.Text = Loc.Get("vc_hdr");
        ResetVcBtnText.Text = StripLeadingIcon(Loc.Get("btn_vc_reset"));

        VcTitle1.Text = StripLeadingIcon(Loc.Get("vc1_t")); VcSub1.Text = Loc.Get("vc1_s");
        VcTitle2.Text = StripLeadingIcon(Loc.Get("vc2_t")); VcSub2.Text = Loc.Get("vc2_s");
        VcTitle3.Text = StripLeadingIcon(Loc.Get("vc3_t")); VcSub3.Text = Loc.Get("vc3_s");
        VcTitle4.Text = StripLeadingIcon(Loc.Get("vc4_t")); VcSub4.Text = Loc.Get("vc4_s");
        VcTitle5.Text = StripLeadingIcon(Loc.Get("vc5_t")); VcSub5.Text = Loc.Get("vc5_s");
        VcTitle6.Text = StripLeadingIcon(Loc.Get("vc6_t")); VcSub6.Text = Loc.Get("vc6_s");
        VcTitle7.Text = StripLeadingIcon(Loc.Get("vc7_t")); VcSub7.Text = Loc.Get("vc7_s");
        VcTitle8.Text = StripLeadingIcon(Loc.Get("vc8_t")); VcSub8.Text = Loc.Get("vc8_s");
        VcTitle9.Text = StripLeadingIcon(Loc.Get("vc9_t")); VcSub9.Text = Loc.Get("vc9_s");
        VcTitle10.Text = StripLeadingIcon(Loc.Get("vc10_t")); VcSub10.Text = Loc.Get("vc10_s");
        VcTitle11.Text = StripLeadingIcon(Loc.Get("vc11_t")); VcSub11.Text = Loc.Get("vc11_s");
        VcTitle12.Text = StripLeadingIcon(Loc.Get("vc12_t")); VcSub12.Text = Loc.Get("vc12_s");

        // Enrollment Modal
        EnrollModalTitle.Text = StripLeadingIcon(Loc.Get("enr_modal_title"));
        EnrollModalInstruction.Text = Loc.Get("enr_modal_inst");
        EnrollSamplePassage.Text = Loc.Get("enr_sample_text");
        EnrollProgressStatus.Text = Loc.Get("enr_recording");
        CancelEnrollBtn.Content = Loc.Get("btn_cancel");

        // Setup Guide Modal
        CableModalHeader.Text = Loc.Get("cbl_mod_hdr");
        AutoInstallVbBtn.Content = Loc.Get("btn_inst_vb");
        ApplyWinDefBtn.Content = Loc.Get("btn_cfg_win");
        OpenSoundCplBtn.Content = Loc.Get("btn_snd_cpl");
        RestoreMicBtn.Content = Loc.Get("btn_rest_mic");
        CableGuideStep2Title.Text = Loc.Get("cbl_step2_t");
        CableGuideStep2Body.Text = Loc.Get("cbl_step2_b");
        OpenVbSiteBtn.Content = Loc.Get("btn_vb_site");
        CloseGuideBtn.Content = Loc.Get("btn_close");

        // Tray Menu
        if (_trayOpenItem != null) _trayOpenItem.Text = Loc.Get("tray_open");
        if (_trayToggleItem != null) _trayToggleItem.Text = Loc.Get("tray_iso");
        if (_trayVcItem != null) _trayVcItem.Text = Loc.Get("tray_vc");
        if (_trayExitItem != null) _trayExitItem.Text = Loc.Get("tray_exit");

        if (_pendingUpdateInfo != null)
        {
            HeaderUpdateBtnText.Text = StripLeadingIcon(_downloadedUpdateExePath != null
                ? Loc.Fmt("hdr_btn_inst", _pendingUpdateInfo.DisplayVersion)
                : Loc.Fmt("hdr_btn_upd", _pendingUpdateInfo.DisplayVersion));
            PostponeAutoUpdateBtn.Content = Loc.Get("btn_upd_later");
            UpdateNowBtn.Content = Loc.Get("btn_upd_now");
            PopulateUpdateChangelogUi(_pendingUpdateInfo);
        }

        RefreshEnrollmentSummary();
        SyncMonitorButtonsVisual();
        UpdateSliderLabels();
        UpdatePresetExplanation();
        UpdateMicTypeExplanation();
        UpdateMasterPowerVisuals();
        UpdateVoiceChangerVisuals();
    }

    private sealed class DarkTrayColorTable : Forms.ProfessionalColorTable
    {
        public override System.Drawing.Color ToolStripDropDownBackground => System.Drawing.Color.FromArgb(17, 22, 34);
        public override System.Drawing.Color MenuBorder => System.Drawing.Color.FromArgb(42, 55, 82);
        public override System.Drawing.Color MenuItemSelected => System.Drawing.Color.FromArgb(37, 49, 77);
        public override System.Drawing.Color MenuItemSelectedGradientBegin => System.Drawing.Color.FromArgb(37, 49, 77);
        public override System.Drawing.Color MenuItemSelectedGradientEnd => System.Drawing.Color.FromArgb(37, 49, 77);
        public override System.Drawing.Color MenuItemBorder => System.Drawing.Color.FromArgb(79, 70, 229);
        public override System.Drawing.Color ImageMarginGradientBegin => System.Drawing.Color.FromArgb(17, 22, 34);
        public override System.Drawing.Color ImageMarginGradientMiddle => System.Drawing.Color.FromArgb(17, 22, 34);
        public override System.Drawing.Color ImageMarginGradientEnd => System.Drawing.Color.FromArgb(17, 22, 34);
        public override System.Drawing.Color SeparatorDark => System.Drawing.Color.FromArgb(38, 50, 74);
        public override System.Drawing.Color SeparatorLight => System.Drawing.Color.FromArgb(38, 50, 74);
    }

    private sealed class DarkTrayMenuRenderer : Forms.ToolStripProfessionalRenderer
    {
        public DarkTrayMenuRenderer() : base(new DarkTrayColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = System.Drawing.Color.White;
            base.OnRenderItemText(e);
        }
    }

    private void SetupSystemTray()
    {
        _iconActive = TrayIconBuilder.CreateTrayIcon(active: true);
        _iconPaused = TrayIconBuilder.CreateTrayIcon(active: false);

        var menu = new Forms.ContextMenuStrip
        {
            ShowImageMargin = false,
            BackColor = System.Drawing.Color.FromArgb(17, 22, 34),
            ForeColor = System.Drawing.Color.White,
            Font = new System.Drawing.Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Regular),
            Renderer = new DarkTrayMenuRenderer(),
            Padding = new Forms.Padding(4)
        };
        _trayOpenItem = new Forms.ToolStripMenuItem("Open SoloVoice AI") { ForeColor = System.Drawing.Color.White, Padding = new Forms.Padding(8, 4, 8, 4) };
        _trayOpenItem.Click += (_, _) => Dispatcher.Invoke(RestoreFromTray);

        _trayToggleItem = new Forms.ToolStripMenuItem("Toggle Voice Isolation") { ForeColor = System.Drawing.Color.White, Padding = new Forms.Padding(8, 4, 8, 4) };
        _trayToggleItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            ToggleMasterFilter();
            ShowIsolationToggleOsd();
        });

        _trayVcItem = new Forms.ToolStripMenuItem("Toggle Voice Changer") { ForeColor = System.Drawing.Color.White, Padding = new Forms.Padding(8, 4, 8, 4) };
        _trayVcItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            ToggleVoiceChangerMaster();
            ShowVoiceChangerToggleOsd();
        });

        _trayExitItem = new Forms.ToolStripMenuItem("Exit") { ForeColor = System.Drawing.Color.White, Padding = new Forms.Padding(8, 4, 8, 4) };
        _trayExitItem.Click += (_, _) => Dispatcher.Invoke(ExitApplication);

        menu.Items.Add(_trayOpenItem);
        menu.Items.Add(_trayToggleItem);
        menu.Items.Add(_trayVcItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_trayExitItem);

        _trayIcon = new Forms.NotifyIcon
        {
            Icon = _settings.FilterEnabled ? _iconActive : _iconPaused,
            Text = "SoloVoice AI",
            Visible = true,
            ContextMenuStrip = menu
        };
        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(RestoreFromTray);
    }

    private void PopulateDevicesAndStartEngine()
    {
        _suppressUiEvents = true;
        try
        {
            _captureDevices = AudioDeviceManager.GetCaptureDevices();
            _renderDevices = AudioDeviceManager.GetRenderDevices();
            _defaultHeadphones = AudioDeviceManager.GetDefaultHeadphones(_renderDevices);

            InputMicCombo.ItemsSource = _captureDevices.Where(d => !d.IsVirtualCable).ToList();
            var selectedMic = AudioDeviceManager.SelectBestInputMicrophone(_captureDevices, _settings.PreferredInputDeviceId ?? _settings.LastRealMicDeviceId);
            InputMicCombo.SelectedItem = selectedMic;
            if (selectedMic is { IsVirtualCable: false })
                _settings.LastRealMicDeviceId = selectedMic.Id;

            var noneOption = new AudioDeviceInfo
            {
                Id = "",
                Name = Loc.Get("test_mode_opt"),
                IsVirtualCable = false
            };
            string spkTag = Loc.Get("spk_tag");

            var outputOptions = new List<AudioDeviceInfo> { noneOption };
            outputOptions.AddRange(_renderDevices.Where(d => d.IsVirtualCable));
            outputOptions.AddRange(_renderDevices.Where(d => !d.IsVirtualCable).Select(d => new AudioDeviceInfo
            {
                Id = d.Id,
                Name = $"{d.Name} [{spkTag}]",
                IsDefault = false,
                IsVirtualCable = false
            }));

            OutputCableCombo.ItemsSource = outputOptions;
            var bestCable = AudioDeviceManager.SelectBestVirtualCableOutput(_renderDevices, _settings.PreferredOutputDeviceId);
            OutputCableCombo.SelectedItem = bestCable != null
                ? outputOptions.FirstOrDefault(o => o.Id == bestCable.Id) ?? noneOption
                : noneOption;

            RestartAudioStream(persistUserChoice: false);
            UpdateCableBannerState(OutputCableCombo.SelectedItem as AudioDeviceInfo);

            if (!_audioEngine.IsVoicemeeterModeActive && _settings.AutoSwitchWindowsMic && !_manualRealMicOverride && bestCable != null)
            {
                ActivateVirtualMicInWindows();
            }
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private async Task RunContinuousAudioRoutingWatchdogAsync(CancellationToken ct)
    {
        int tickIndex = 0;
        while (!ct.IsCancellationRequested && !_forceExit && !_isCleanedUp)
        {
            int delayMs = tickIndex switch
            {
                0 => 1000,
                1 => 1800,
                _ => 2800
            };
            tickIndex++;

            try
            {
                await Task.Delay(delayMs, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (ct.IsCancellationRequested || _forceExit || _isCleanedUp)
                return;

            await RunSingleWatchdogCheckAsync(allowOwnCableWarning: tickIndex >= 2);
        }
    }

    private async Task RunSingleWatchdogCheckAsync(bool allowOwnCableWarning)
    {
        if (_forceExit || _isCleanedUp || _isInstallingVbCable)
            return;
        if (Interlocked.CompareExchange(ref _watchdogBusyFlag, 1, 0) != 0)
            return;

        try
        {
            bool useVm = _settings.UseVoicemeeterSdk;
            bool autoSwitch = _settings.AutoSwitchWindowsMic && !_manualRealMicOverride && !_windowsMicRestoredOnExit;
            bool nonCableManual = _userSelectedNonCableOutput;
            string? prefIn = _settings.PreferredInputDeviceId ?? _settings.LastRealMicDeviceId;
            string? prefOut = _settings.PreferredOutputDeviceId;

            await Task.Run(async () =>
            {
                if (_forceExit || _isCleanedUp || _isInstallingVbCable)
                    return;

                var freshCaptures = AudioDeviceManager.GetCaptureDevices();
                var freshRenders = AudioDeviceManager.GetRenderDevices();

                bool needSync;
                if (useVm)
                {
                    needSync = !_audioEngine.IsVoicemeeterModeActive && VoicemeeterSdkBridge.IsVoicemeeterInstalled();
                }
                else
                {
                    var desiredMic = AudioDeviceManager.SelectBestInputMicrophone(freshCaptures, prefIn);
                    var desiredCable = AudioDeviceManager.SelectBestVirtualCableOutput(freshRenders, prefOut);
                    bool requireVirtualCableOutput = !nonCableManual && desiredCable != null;
                    bool streamHealthy = _audioEngine.IsStreamHealthyAndDelivering(requireVirtualCableOutput);
                    bool inputMismatch = desiredMic != null && !string.Equals(desiredMic.Id, _audioEngine.CurrentInputDeviceId, StringComparison.OrdinalIgnoreCase);
                    bool outputMismatch = !nonCableManual && desiredCable != null && !string.Equals(desiredCable.Id, _audioEngine.CurrentOutputCableDeviceId, StringComparison.OrdinalIgnoreCase);
                    needSync = (!streamHealthy && desiredMic != null) || inputMismatch || outputMismatch;
                }

                if (needSync)
                {
                    await Dispatcher.InvokeAsync(() =>
                    {
                        if (!_forceExit && !_isCleanedUp)
                            SyncAudioRoutingAndVirtualMic(enforceVirtualMicDefault: true);
                    });
                }

                if (!useVm && !_audioEngine.IsVoicemeeterModeActive && !_forceExit && !_isCleanedUp)
                {
                    var cableIn = AudioDeviceManager.SelectBestVirtualCableOutput(freshRenders, prefOut);
                    var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(freshCaptures);

                    if (autoSwitch && !nonCableManual && cableIn != null && cableOutMic != null)
                    {
                        if (!AudioDeviceManager.IsDeviceDefaultForAllRoles(EDataFlow.eCapture, cableOutMic.Id))
                        {
                            AudioDeviceManager.SetWindowsDefaultDevice(cableOutMic.Id);
                        }

                        var realHp = AudioDeviceManager.GetDefaultHeadphones(freshRenders);
                        if (realHp is { IsVirtualCable: false })
                        {
                            RescueWindowsRenderDefaultIfVirtualCable(freshRenders, realHp.Id);
                        }

                        var report = _appMicRouter.EnforceVirtualCableForAllApps(cableOutMic.Id);
                        await Dispatcher.InvokeAsync(() =>
                        {
                            if (!_forceExit && !_isCleanedUp)
                            {
                                ApplyAppRoutingReportOnUi(report);
                                if (allowOwnCableWarning)
                                    EvaluateOwnVirtualCableWarningOnUi(forceImmediate: false);
                            }
                        });
                    }
                    else if (!nonCableManual && cableIn != null && cableOutMic != null)
                    {
                        var report = _appMicRouter.InspectCaptureSessionsOnly(cableOutMic.Id);
                        await Dispatcher.InvokeAsync(() =>
                        {
                            if (!_forceExit && !_isCleanedUp)
                            {
                                ApplyAppRoutingReportOnUi(report);
                                if (allowOwnCableWarning)
                                    EvaluateOwnVirtualCableWarningOnUi(forceImmediate: false);
                            }
                        });
                    }
                    else if (allowOwnCableWarning)
                    {
                        await Dispatcher.InvokeAsync(() =>
                        {
                            if (!_forceExit && !_isCleanedUp)
                                EvaluateOwnVirtualCableWarningOnUi(forceImmediate: false);
                        });
                    }
                }
            });
        }
        catch
        {
        }
        finally
        {
            Volatile.Write(ref _watchdogBusyFlag, 0);
        }
    }

    private void ApplyAppRoutingReportOnUi(AppMicRoutingSnapshot report)
    {
        foreach (string tracked in _notifiedDirectBypassAppTicks.Keys
                     .Where(app => !report.DirectRawBypassAppNames.Contains(app, StringComparer.OrdinalIgnoreCase))
                     .ToList())
        {
            _notifiedDirectBypassAppTicks.Remove(tracked);
        }

        if (_settings.FilterEnabled && report.DirectRawBypassAppNames.Count > 0)
        {
            long now = Environment.TickCount64;
            var dueApps = new List<string>();
            foreach (string appName in report.DirectRawBypassAppNames)
            {
                if (!_notifiedDirectBypassAppTicks.TryGetValue(appName, out long lastTick) ||
                    now - lastTick >= 45_000)
                {
                    _notifiedDirectBypassAppTicks[appName] = now;
                    dueApps.Add(appName);
                }
            }

            if (dueApps.Count > 0)
            {
                string joinedApps = string.Join(", ", dueApps);
                ShowCableWarningOsd(
                    Loc.Fmt("cbl_app_direct_warn", joinedApps),
                    System.Windows.Media.Color.FromRgb(245, 158, 11));
            }
        }

        bool changed = !report.ActiveFilteredAppNames.SequenceEqual(_latestAppRouting.ActiveFilteredAppNames, StringComparer.OrdinalIgnoreCase)
                       || !report.DirectRawBypassAppNames.SequenceEqual(_latestAppRouting.DirectRawBypassAppNames, StringComparer.OrdinalIgnoreCase);
        _latestAppRouting = report;
        if (changed)
        {
            UpdateCableBannerState(OutputCableCombo.SelectedItem as AudioDeviceInfo);
        }
    }

    private void EvaluateOwnVirtualCableWarningOnUi(bool forceImmediate)
    {
        if (_forceExit || _isCleanedUp || _isInstallingVbCable)
            return;

        if (_settings.UseVoicemeeterSdk || _audioEngine.IsVoicemeeterModeActive || !_settings.FilterEnabled)
            return;

        if (CableModal.Visibility == Visibility.Visible)
            return;

        var selectedOut = OutputCableCombo.SelectedItem as AudioDeviceInfo;
        bool usingVirtualCable = selectedOut is { IsVirtualCable: true }
                                 && !string.IsNullOrEmpty(selectedOut.Id)
                                 && _audioEngine.IsCableEndpointConnected;

        if (usingVirtualCable)
        {
            _wasUsingVirtualCableOutput = true;
            _lastNoVirtualCableWarningTick = 0;
            return;
        }

        bool transitionedOffCable = _wasUsingVirtualCableOutput;
        _wasUsingVirtualCableOutput = false;

        long now = Environment.TickCount64;
        if (forceImmediate || transitionedOffCable || _lastNoVirtualCableWarningTick == 0 || (now - _lastNoVirtualCableWarningTick >= 60_000))
        {
            _lastNoVirtualCableWarningTick = now;

            if (!string.IsNullOrEmpty(selectedOut?.Id) && selectedOut is { IsVirtualCable: false })
            {
                ShowCableWarningOsd(
                    $"⚠️ {Loc.Get("cbl_spk_warn")}",
                    System.Windows.Media.Color.FromRgb(244, 63, 94));
            }
            else
            {
                ShowCableWarningOsd(
                    Loc.Get("osd_warn_no_cable"),
                    System.Windows.Media.Color.FromRgb(245, 158, 11));
            }
        }
    }

    private void OnSystemPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume || _forceExit || _isCleanedUp)
            return;

        ScheduleDebouncedDeviceSync(1500, alsoFollowUpLatePnP: true);
    }

    private void OnSystemAudioDevicesChanged()
    {
        if (_forceExit || _isCleanedUp)
            return;

        ScheduleDebouncedDeviceSync(450, alsoFollowUpLatePnP: true);
    }

    private void OnSystemDefaultCaptureDeviceChanged(string? newDefaultDeviceId)
    {
        if (_forceExit || _isCleanedUp || _windowsMicRestoredOnExit || _isInstallingVbCable)
            return;

        _ = Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                await Task.Delay(260, _lifecycleCts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (_forceExit || _isCleanedUp || _windowsMicRestoredOnExit || _isInstallingVbCable)
                return;
            if (!_settings.AutoSwitchWindowsMic || _manualRealMicOverride || _settings.UseVoicemeeterSdk || _audioEngine.IsVoicemeeterModeActive)
                return;

            long now = Environment.TickCount64;
            if (now - _defaultCapGuardWindowTick > 4000)
            {
                _defaultCapGuardWindowTick = now;
                _defaultCapGuardCount = 0;
            }
            if (_defaultCapGuardCount >= 4)
                return;

            var captures = AudioDeviceManager.GetCaptureDevices();
            var renders = AudioDeviceManager.GetRenderDevices();
            var cableIn = AudioDeviceManager.SelectBestVirtualCableOutput(renders, _settings.PreferredOutputDeviceId);
            var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(captures);

            if (cableIn != null && cableOutMic != null && !AudioDeviceManager.IsDeviceDefaultForAllRoles(EDataFlow.eCapture, cableOutMic.Id))
            {
                _defaultCapGuardCount++;
                _captureDevices = captures;
                _renderDevices = renders;
                ActivateVirtualMicInWindows();
            }
        });
    }

    private void OnSystemDefaultRenderDeviceChanged(string? newDefaultRenderId)
    {
        if (_forceExit || _isCleanedUp || _isInstallingVbCable)
            return;

        _ = Dispatcher.InvokeAsync(() =>
        {
            if (_forceExit || _isCleanedUp) return;
            var renders = AudioDeviceManager.GetRenderDevices();
            _renderDevices = renders;
            _defaultHeadphones = AudioDeviceManager.GetDefaultHeadphones(renders);
            _audioEngine.UpdateMonitorDevice(_defaultHeadphones?.Id);

            // Rescue user's audio output if Windows PnP accidentally set CABLE Input as default playback device
            if (_settings.AutoSwitchWindowsMic && !_manualRealMicOverride && _defaultHeadphones is { IsVirtualCable: false })
            {
                RescueWindowsRenderDefaultIfVirtualCable(renders, _defaultHeadphones.Id);
            }
        });
    }

    private void ScheduleDebouncedDeviceSync(int delayMs, bool alsoFollowUpLatePnP)
    {
        int gen = Interlocked.Increment(ref _deviceSyncGeneration);
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delayMs, _lifecycleCts.Token);
                if (gen != Volatile.Read(ref _deviceSyncGeneration))
                    return;

                await Dispatcher.InvokeAsync(() =>
                {
                    if (!_forceExit && !_isCleanedUp)
                        SyncAudioRoutingAndVirtualMic(enforceVirtualMicDefault: true);
                });

                if (alsoFollowUpLatePnP)
                {
                    await Task.Delay(1800, _lifecycleCts.Token);
                    if (gen != Volatile.Read(ref _deviceSyncGeneration))
                        return;

                    await Dispatcher.InvokeAsync(() =>
                    {
                        if (!_forceExit && !_isCleanedUp)
                            SyncAudioRoutingAndVirtualMic(enforceVirtualMicDefault: true);
                    });
                }
            }
            catch (OperationCanceledException) { }
            catch { }
        });
    }

    private void SyncAudioRoutingAndVirtualMic(bool enforceVirtualMicDefault)
    {
        if (_forceExit || _isCleanedUp || _isInstallingVbCable)
            return;

        var freshCaptures = AudioDeviceManager.GetCaptureDevices();
        var freshRenders = AudioDeviceManager.GetRenderDevices();
        var freshHeadphones = AudioDeviceManager.GetDefaultHeadphones(freshRenders);

        _captureDevices = freshCaptures;
        _renderDevices = freshRenders;
        _defaultHeadphones = freshHeadphones;
        _audioEngine.UpdateMonitorDevice(freshHeadphones?.Id);

        if (_settings.UseVoicemeeterSdk)
        {
            if (!_audioEngine.IsVoicemeeterModeActive && VoicemeeterSdkBridge.IsVoicemeeterInstalled())
            {
                PopulateDevicesAndStartEngine();
                RefreshVoicemeeterSettingsUi();
            }
            return;
        }

        var desiredMic = AudioDeviceManager.SelectBestInputMicrophone(freshCaptures, _settings.PreferredInputDeviceId ?? _settings.LastRealMicDeviceId);
        var desiredCable = AudioDeviceManager.SelectBestVirtualCableOutput(freshRenders, _settings.PreferredOutputDeviceId);

        if (desiredMic is { IsVirtualCable: false } && string.IsNullOrWhiteSpace(_settings.LastRealMicDeviceId))
        {
            _settings.LastRealMicDeviceId = desiredMic.Id;
        }

        string desiredInId = desiredMic?.Id ?? "";
        string desiredOutId = _userSelectedNonCableOutput
            ? (_audioEngine.CurrentOutputCableDeviceId ?? "")
            : (desiredCable?.Id ?? "");

        string currentInId = _audioEngine.CurrentInputDeviceId ?? "";
        string currentOutId = _audioEngine.CurrentOutputCableDeviceId ?? "";

        bool requireVirtualCableOutput = !_userSelectedNonCableOutput && desiredCable != null;
        bool engineUnhealthy = !_audioEngine.IsStreamHealthyAndDelivering(requireVirtualCableOutput);
        bool inputNeedsSwitch = !string.IsNullOrEmpty(desiredInId) && !string.Equals(desiredInId, currentInId, StringComparison.OrdinalIgnoreCase);
        bool outputNeedsSwitch = !_userSelectedNonCableOutput && !string.IsNullOrEmpty(desiredOutId) && !string.Equals(desiredOutId, currentOutId, StringComparison.OrdinalIgnoreCase);

        if ((engineUnhealthy && !string.IsNullOrEmpty(desiredInId)) || inputNeedsSwitch || outputNeedsSwitch)
        {
            PopulateDevicesAndStartEngine();
            return;
        }

        RefreshDeviceDropdownsSilently(desiredMic, desiredCable);

        // Stream is already healthy on the target devices — enforce Windows default virtual mic without interrupting audio!
        if (enforceVirtualMicDefault && _settings.AutoSwitchWindowsMic && !_manualRealMicOverride && !_windowsMicRestoredOnExit && desiredCable != null)
        {
            var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(freshCaptures);
            if (cableOutMic != null && !AudioDeviceManager.IsDeviceDefaultForAllRoles(EDataFlow.eCapture, cableOutMic.Id))
            {
                ActivateVirtualMicInWindows();
            }
            else if (freshHeadphones is { IsVirtualCable: false })
            {
                RescueWindowsRenderDefaultIfVirtualCable(freshRenders, freshHeadphones.Id);
            }
        }
    }

    private static void RescueWindowsRenderDefaultIfVirtualCable(IReadOnlyList<AudioDeviceInfo> renders, string realHeadphonesId)
    {
        string? curRenderConsole = AudioDeviceManager.GetDefaultDeviceId(EDataFlow.eRender, ERole.eConsole);
        string? curRenderComm = AudioDeviceManager.GetDefaultDeviceId(EDataFlow.eRender, ERole.eCommunications);

        bool consoleIsCable = !string.IsNullOrWhiteSpace(curRenderConsole) &&
                              renders.Any(d => d.IsVirtualCable && string.Equals(d.Id, curRenderConsole, StringComparison.OrdinalIgnoreCase));
        bool commIsCable = !string.IsNullOrWhiteSpace(curRenderComm) &&
                           renders.Any(d => d.IsVirtualCable && string.Equals(d.Id, curRenderComm, StringComparison.OrdinalIgnoreCase));

        if (consoleIsCable || commIsCable)
        {
            AudioDeviceManager.SetWindowsDefaultDevice(realHeadphonesId);
        }
    }

    private void RefreshDeviceDropdownsSilently(AudioDeviceInfo? desiredMic, AudioDeviceInfo? desiredCable)
    {
        _suppressUiEvents = true;
        try
        {
            var realMics = _captureDevices.Where(d => !d.IsVirtualCable).ToList();
            InputMicCombo.ItemsSource = realMics;
            InputMicCombo.SelectedItem = desiredMic != null
                ? realMics.FirstOrDefault(d => d.Id == desiredMic.Id)
                : null;

            var noneOption = new AudioDeviceInfo
            {
                Id = "",
                Name = Loc.Get("test_mode_opt"),
                IsVirtualCable = false
            };
            string spkTag = Loc.Get("spk_tag");
            var outputOptions = new List<AudioDeviceInfo> { noneOption };
            outputOptions.AddRange(_renderDevices.Where(d => d.IsVirtualCable));
            outputOptions.AddRange(_renderDevices.Where(d => !d.IsVirtualCable).Select(d => new AudioDeviceInfo
            {
                Id = d.Id,
                Name = $"{d.Name} [{spkTag}]",
                IsDefault = false,
                IsVirtualCable = false
            }));

            string curOutId = _audioEngine.CurrentOutputCableDeviceId ?? "";
            OutputCableCombo.ItemsSource = outputOptions;
            OutputCableCombo.SelectedItem = !string.IsNullOrEmpty(curOutId)
                ? outputOptions.FirstOrDefault(o => o.Id == curOutId) ?? noneOption
                : (desiredCable != null && !_userSelectedNonCableOutput
                    ? outputOptions.FirstOrDefault(o => o.Id == desiredCable.Id) ?? noneOption
                    : noneOption);

            UpdateCableBannerState(OutputCableCombo.SelectedItem as AudioDeviceInfo);
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private void UpdateCableBannerState(AudioDeviceInfo? selectedOut)
    {
        if (_audioEngine.IsVoicemeeterModeActive)
        {
            string ed = string.IsNullOrWhiteSpace(_audioEngine.VoicemeeterBridge.ConnectedEditionName)
                ? "Voicemeeter"
                : _audioEngine.VoicemeeterBridge.ConnectedEditionName;
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#0F2922"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#10B981"));
            CableStatusText.Text = StripLeadingIcon(Loc.Fmt("vm_cbl_banner", ed, _settings.VoicemeeterStripNumber));
            OpenCableWizardBtn.Content = "SDK";
            return;
        }

        bool hasAnyVirtual = _renderDevices.Any(d => d.IsVirtualCable);
        if (selectedOut is { IsVirtualCable: true } && !string.IsNullOrEmpty(selectedOut.Id))
        {
            if (_latestAppRouting.DirectRawBypassAppNames.Count > 0)
            {
                CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#292112"));
                CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F59E0B"));
                CableStatusText.Text = Loc.Fmt("cbl_app_direct_warn", string.Join(", ", _latestAppRouting.DirectRawBypassAppNames));
                OpenCableWizardBtn.Content = Loc.Get("cbl_guide");
            }
            else
            {
                CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#0F2922"));
                CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#10B981"));
                CableStatusText.Text = _latestAppRouting.ActiveFilteredAppNames.Count > 0
                    ? Loc.Fmt("cbl_apps_ok", Loc.Get("cbl_ok"), string.Join(", ", _latestAppRouting.ActiveFilteredAppNames))
                    : Loc.Get("cbl_ok");
                OpenCableWizardBtn.Content = Loc.Get("cbl_guide");
            }
        }
        else if (!string.IsNullOrEmpty(selectedOut?.Id) && selectedOut is { IsVirtualCable: false })
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2B1620"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F43F5E"));
            CableStatusText.Text = Loc.Get("cbl_spk_warn");
            OpenCableWizardBtn.Content = Loc.Get("cbl_setup");
        }
        else if (hasAnyVirtual)
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#292112"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F59E0B"));
            CableStatusText.Text = Loc.Get("cbl_pick_warn");
            OpenCableWizardBtn.Content = Loc.Get("cbl_help");
        }
        else
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#1A1D36"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#6366F1"));
            CableStatusText.Text = Loc.Get("cbl_missing");
            OpenCableWizardBtn.Content = Loc.Get("cbl_setup");
        }
    }

    private void RestartAudioStream(bool persistUserChoice = false)
    {
        var mic = InputMicCombo.SelectedItem as AudioDeviceInfo;
        var outDev = OutputCableCombo.SelectedItem as AudioDeviceInfo;
        string? outId = outDev?.Id;

        if (persistUserChoice)
        {
            _settings.PreferredInputDeviceId = mic?.Id;
            _settings.PreferredOutputDeviceId = outDev is { IsVirtualCable: true } ? outDev.Id : null;
        }
        else
        {
            // Never wipe saved user device preferences if USB mic or VB-Cable is still initializing during Windows boot
            if (string.IsNullOrWhiteSpace(_settings.PreferredInputDeviceId) && mic is { IsVirtualCable: false })
                _settings.PreferredInputDeviceId = mic.Id;
            if (string.IsNullOrWhiteSpace(_settings.PreferredOutputDeviceId) && outDev is { IsVirtualCable: true })
                _settings.PreferredOutputDeviceId = outDev.Id;
        }

        if (_settings.UseVoicemeeterSdk && VoicemeeterSdkBridge.IsVoicemeeterInstalled())
        {
            if (_audioEngine.StartVoicemeeterSdk(_settings.VoicemeeterStripNumber, _defaultHeadphones?.Id))
            {
                InputMicCombo.IsEnabled = false;
                OutputCableCombo.IsEnabled = false;
                return;
            }
        }

        InputMicCombo.IsEnabled = true;
        OutputCableCombo.IsEnabled = true;
        _audioEngine.Start(mic?.Id, outId, _defaultHeadphones?.Id);
    }

    private void SyncUiFromSettings()
    {
        _suppressUiEvents = true;
        try
        {
            SliderNeuralIso.Value = Math.Round(_settings.NeuralVoiceIsolation * 100f);
            SliderSmoothing.Value = Math.Round(_settings.VoiceSmoothingAgc * 100f);
            SliderSilence.Value = Math.Round(_settings.SilenceCleanup * 100f);
            SliderGain.Value = Math.Round(_settings.OutputGainDb, 1);
            StudioToneCheck.IsChecked = _settings.StudioTonePolish;
            CloseToTrayCheck.IsChecked = _settings.MinimizeToTrayOnClose;
            SettingsAutostartCheck.IsChecked = _settings.StartWithWindows;
            SettingsAutoSwitchMicCheck.IsChecked = _settings.AutoSwitchWindowsMic;
            SettingsSuppressSpeakerEchoCheck.IsChecked = _settings.SuppressSystemSpeakerAudio;
            SettingsAutoUpdateCheck.IsChecked = _settings.AutoUpdateEnabled;
            SettingsOsdOverlayCheck.IsChecked = _settings.ShowHotkeyOsdOverlay;
            SettingsVmEnableCheck.IsChecked = _settings.UseVoicemeeterSdk;
            SettingsVmStripCombo.SelectedIndex = Math.Clamp(_settings.VoicemeeterStripNumber - 1, 0, 4);
            SettingsLangCombo.SelectedItem = Loc.SupportedLanguages.FirstOrDefault(l => l.Code == Loc.CurrentCode) ?? Loc.SupportedLanguages[0];

            PresetMaxRadio.IsChecked = _settings.ActivePreset == FilterPreset.MaxIsolation;
            PresetBalancedRadio.IsChecked = _settings.ActivePreset == FilterPreset.Balanced;
            PresetSoftRadio.IsChecked = _settings.ActivePreset == FilterPreset.SoftStudio;

            MicHeadsetRadio.IsChecked = _settings.MicType == MicrophoneType.Headset;
            MicCondenserRadio.IsChecked = _settings.MicType == MicrophoneType.Condenser;
            MicDynamicRadio.IsChecked = _settings.MicType == MicrophoneType.Dynamic;
            MicLaptopRadio.IsChecked = _settings.MicType == MicrophoneType.LaptopWebcam;

            bool vcOn = _settings.VoiceChangerEnabled;
            VcPresetToughRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.DeepToughGuy;
            VcPresetRadioHost.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.RadioHost;
            VcPresetDemonRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.DemonBoss;
            VcPresetChipmunkRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.Chipmunk;
            VcPresetAnimeRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.HighAnime;
            VcPresetRobotRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.CyborgRobot;
            VcPresetRadioSwat.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.SwatRadio;
            VcPresetPhoneRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.VintagePhone;
            VcPresetMegaphoneRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.Megaphone;
            VcPresetGiantRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.CaveGiant;
            VcPresetAlienRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.AlienUfo;
            VcPresetGhostRadio.IsChecked = vcOn && _settings.VoicePreset == VoiceChangerPreset.GhostHorror;

            UpdateSliderLabels();
            UpdatePresetExplanation();
            UpdateMicTypeExplanation();
            UpdateMasterPowerVisuals();
            UpdateVoiceChangerVisuals();
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private void UpdatePresetExplanation()
    {
        LblPresetExplain.Text = _settings.ActivePreset switch
        {
            FilterPreset.MaxIsolation => Loc.Get("pre_max_exp"),
            FilterPreset.Balanced => Loc.Get("pre_bal_exp"),
            FilterPreset.SoftStudio => Loc.Get("pre_soft_exp"),
            _ => _settings.AiRnNoiseEnabled ? Loc.Get("pre_cust_dual") : Loc.Get("pre_cust_single")
        };
    }

    private void UpdateMicTypeExplanation()
    {
        LblMicTypeExplain.Text = StripLeadingIcon(_settings.MicType switch
        {
            MicrophoneType.Headset => Loc.Get("mic_exp_headset"),
            MicrophoneType.Dynamic => Loc.Get("mic_exp_dynamic"),
            MicrophoneType.LaptopWebcam => Loc.Get("mic_exp_laptop"),
            _ => Loc.Get("mic_exp_condenser")
        });
    }

    private void UpdateSliderLabels()
    {
        ValNeuralIsoText.Text = $"{SliderNeuralIso.Value:F0}%";
        ValSmoothingText.Text = $"{SliderSmoothing.Value:F0}%";
        ValSilenceText.Text = $"{SliderSilence.Value:F0}%";
        double g = SliderGain.Value;
        ValGainText.Text = g >= 0 ? $"+{g:F1} dB" : $"{g:F1} dB";
    }

    private void RefreshEnrollmentSummary()
    {
        EnrollmentStatusText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
        if (!_audioEngine.Processor.TseEngine.IsModelLoaded)
        {
            EnrollmentStatusText.Text = $"⚠ {_audioEngine.Processor.TseEngine.ModelDiagnostics}";
        }
        else if (_enrollment.IsEnrolled)
        {
            EnrollmentStatusText.Text = "✓ " + StripLeadingIcon(Loc.Get("prof_active"));
            EnrollVoiceBtnText.Text = StripLeadingIcon(Loc.Get("btn_upd_sample"));
        }
        else
        {
            EnrollmentStatusText.Text = Loc.Get("prof_empty");
            EnrollVoiceBtnText.Text = StripLeadingIcon(Loc.Get("btn_rec_sample"));
        }
    }

    // Pre-frozen brushes for zero-allocation 30-FPS UI rendering (avoids WPF Freezable & DirectX render churn on mobile APUs)
    private static readonly SolidColorBrush BrushWhite = CreateFrozenBrush(255, 255, 255);
    private static readonly SolidColorBrush BrushEmerald = CreateFrozenBrush(16, 185, 129);
    private static readonly SolidColorBrush BrushRose = CreateFrozenBrush(244, 63, 94);
    private static readonly SolidColorBrush BrushAmber = CreateFrozenBrush(245, 158, 11);
    private static readonly SolidColorBrush BrushSky = CreateFrozenBrush(56, 189, 248);
    private static readonly SolidColorBrush BrushSlate = CreateFrozenBrush(148, 163, 184);
    private static readonly SolidColorBrush BrushStandby = CreateFrozenBrush(100, 116, 139);
    private static readonly SolidColorBrush BrushSlateBorder = CreateFrozenBrush(71, 85, 105);
    private static readonly SolidColorBrush BrushPowerOnBg = CreateFrozenBrush(15, 46, 38);
    private static readonly SolidColorBrush BrushPowerOffBg = CreateFrozenBrush(26, 32, 46);
    private static readonly SolidColorBrush BrushVcOnBg = CreateFrozenBrush(42, 24, 78);
    private static readonly SolidColorBrush BrushVcOnBorder = CreateFrozenBrush(139, 92, 246);
    private static readonly SolidColorBrush BrushVcOffBg = CreateFrozenBrush(24, 31, 46);

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private double _lastInMeterWidth = -1;
    private double _lastSupMeterWidth = -1;
    private double _lastSupPeakLeft = -1;
    private double _lastOutMeterWidth = -1;
    private int _lastInDbRounded = int.MinValue;
    private int _lastOutDbRounded = int.MinValue;
    private string _lastPerfBadge = "";
    private string _lastAiAgcBadge = "";
    private string _lastSupStatusText = "";
    private string _lastLiveStateText = "";
    private SolidColorBrush? _lastLiveDotBrush;

    private void UpdateMasterPowerVisuals()
    {
        MasterToggleButton.ApplyTemplate();
        var bd = MasterToggleButton.Template.FindName("PowerBd", MasterToggleButton) as Border;
        var dot = MasterToggleButton.Template.FindName("PowerDotWrap", MasterToggleButton) as Border;
        var title = MasterToggleButton.Template.FindName("MasterTitleText", MasterToggleButton) as TextBlock;
        var sub = MasterToggleButton.Template.FindName("MasterSubText", MasterToggleButton) as TextBlock;

        if (_settings.FilterEnabled)
        {
            if (bd != null)
            {
                bd.Background = BrushPowerOnBg;
                bd.BorderBrush = BrushEmerald;
            }
            if (dot != null) dot.Background = BrushEmerald;
            if (title != null) title.Text = Loc.Get("pwr_on_title");
            if (sub != null)
            {
                sub.Text = _enrollment.IsEnrolled ? Loc.Get("pwr_on_sub") : Loc.Get("pwr_need_prof");
                sub.Foreground = BrushWhite;
            }
            if (_trayIcon != null && _iconActive != null && !ReferenceEquals(_trayIcon.Icon, _iconActive))
                _trayIcon.Icon = _iconActive;
        }
        else
        {
            if (bd != null)
            {
                bd.Background = BrushPowerOffBg;
                bd.BorderBrush = BrushSlateBorder;
            }
            if (dot != null) dot.Background = BrushSlateBorder;
            if (title != null) title.Text = Loc.Get("pwr_off_title");
            if (sub != null)
            {
                sub.Text = Loc.Get("pwr_off_sub");
                sub.Foreground = BrushWhite;
            }
            if (_trayIcon != null && _iconPaused != null && !ReferenceEquals(_trayIcon.Icon, _iconPaused))
                _trayIcon.Icon = _iconPaused;
        }
    }

    private string GetActiveVoicePresetDisplayName() => _settings.VoicePreset switch
    {
        VoiceChangerPreset.DeepToughGuy => VcTitle1.Text,
        VoiceChangerPreset.RadioHost => VcTitle2.Text,
        VoiceChangerPreset.DemonBoss => VcTitle3.Text,
        VoiceChangerPreset.Chipmunk => VcTitle4.Text,
        VoiceChangerPreset.HighAnime => VcTitle5.Text,
        VoiceChangerPreset.CyborgRobot => VcTitle6.Text,
        VoiceChangerPreset.SwatRadio => VcTitle7.Text,
        VoiceChangerPreset.VintagePhone => VcTitle8.Text,
        VoiceChangerPreset.Megaphone => VcTitle9.Text,
        VoiceChangerPreset.CaveGiant => VcTitle10.Text,
        VoiceChangerPreset.AlienUfo => VcTitle11.Text,
        VoiceChangerPreset.GhostHorror => VcTitle12.Text,
        _ => ""
    };

    private void UpdateVoiceChangerVisuals()
    {
        VcMasterToggleBtn.ApplyTemplate();
        var bd = VcMasterToggleBtn.Template.FindName("VcPowerBd", VcMasterToggleBtn) as Border;
        var title = VcMasterToggleBtn.Template.FindName("VcMasterTitle", VcMasterToggleBtn) as TextBlock;
        var sub = VcMasterToggleBtn.Template.FindName("VcMasterSub", VcMasterToggleBtn) as TextBlock;

        TabVoiceChangerRadio.ApplyTemplate();
        var pill = TabVoiceChangerRadio.Template.FindName("VcActivePill", TabVoiceChangerRadio) as Border;
        var pillTxt = TabVoiceChangerRadio.Template.FindName("VcActivePillText", TabVoiceChangerRadio) as TextBlock;
        if (pillTxt != null) pillTxt.Text = Loc.Get("pill_on");
        if (pill != null)
            pill.Visibility = _settings.VoiceChangerEnabled ? Visibility.Visible : Visibility.Collapsed;

        if (_settings.VoiceChangerEnabled)
        {
            if (bd != null)
            {
                bd.Background = BrushVcOnBg;
                bd.BorderBrush = BrushVcOnBorder;
            }
            string activeName = GetActiveVoicePresetDisplayName();
            if (title != null) title.Text = Loc.Fmt("vc_on_title", activeName);
            if (sub != null) sub.Text = Loc.Get("vc_on_sub");
        }
        else
        {
            if (bd != null)
            {
                bd.Background = BrushVcOffBg;
                bd.BorderBrush = BrushSlateBorder;
            }
            if (title != null) title.Text = Loc.Get("vc_off_title");
            if (sub != null) sub.Text = Loc.Get("vc_off_sub");
        }
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized || !IsVisible)
            return;

        var tel = _audioEngine.Processor.Telemetry;
        string perfText = $"{Loc.Get("cpu_lbl")}: {tel.CpuUsagePercent:F1}%  •  {Loc.Get("lat_lbl")}: ~{tel.LatencyMs:F0} {Loc.Get("ms_lbl")}";
        if (perfText != _lastPerfBadge)
        {
            _lastPerfBadge = perfText;
            PerfBadgeText.Text = perfText;
        }

        static double DbToFraction(float db) => Math.Clamp((db + 65.0) / 65.0, 0.0, 1.0);

        double inW = InputMeterTrack.ActualWidth;
        if (inW > 10)
        {
            double newInW = inW * DbToFraction(tel.InputDb);
            if (Math.Abs(newInW - _lastInMeterWidth) >= 0.25)
            {
                _lastInMeterWidth = newInW;
                InputMeterFill.Width = newInW;
            }
        }

        double supW = SuppressedMeterTrack.ActualWidth;
        if (supW > 10)
        {
            double newSupW = supW * DbToFraction(tel.SuppressedOtherDb);
            if (Math.Abs(newSupW - _lastSupMeterWidth) >= 0.25)
            {
                _lastSupMeterWidth = newSupW;
                SuppressedMeterFill.Width = newSupW;
            }
            double peakLeft = Math.Clamp(supW * DbToFraction(tel.SuppressedPeakDb) - 1.0, 0, supW - 3);
            if (Math.Abs(peakLeft - _lastSupPeakLeft) >= 0.25)
            {
                _lastSupPeakLeft = peakLeft;
                SuppressedPeakMarker.Margin = new Thickness(peakLeft, 0, 0, 0);
            }
        }

        double outW = OutputMeterTrack.ActualWidth;
        if (outW > 10)
        {
            double newOutW = outW * DbToFraction(tel.OutputDb);
            if (Math.Abs(newOutW - _lastOutMeterWidth) >= 0.25)
            {
                _lastOutMeterWidth = newOutW;
                OutputMeterFill.Width = newOutW;
            }
        }

        int inDbInt = (int)MathF.Round(tel.InputDb);
        if (inDbInt != _lastInDbRounded)
        {
            _lastInDbRounded = inDbInt;
            InputDbText.Text = $"{inDbInt} dB";
        }

        int outDbInt = tel.OutputDb <= -64f ? -999 : (int)MathF.Round(tel.OutputDb);
        if (outDbInt != _lastOutDbRounded)
        {
            _lastOutDbRounded = outDbInt;
            OutputDbText.Text = outDbInt == -999 ? "-∞" : $"{outDbInt} dB";
        }

        string engineLabel = tel.IsNeuralTseActive
            ? (tel.IsRnNoiseActive ? "AI TSE + RNNoise" : "AI TSE: ON")
            : (_enrollment.IsEnrolled ? Loc.Get("ai_paused") : Loc.Get("no_profile"));
        string sign = tel.AgcGainDb >= 0 ? "+" : "";
        string aiBadge = $"{engineLabel}  •  AGC: {sign}{tel.AgcGainDb:F1} dB";
        if (aiBadge != _lastAiAgcBadge)
        {
            _lastAiAgcBadge = aiBadge;
            AiAgcBadgeText.Text = aiBadge;
        }

        if (!ReferenceEquals(SuppressedStatusText.Foreground, BrushWhite))
            SuppressedStatusText.Foreground = BrushWhite;

        string supText = tel.IsOtherVoiceSuppressed
            ? Loc.Fmt("sup_active", tel.SuppressionReductionDb, tel.SuppressedOtherDb)
            : (tel.SuppressedOtherDb > -52f ? Loc.Fmt("sup_amb", tel.SuppressedOtherDb) : Loc.Get("sup_clean"));
        if (supText != _lastSupStatusText)
        {
            _lastSupStatusText = supText;
            SuppressedStatusText.Text = supText;
        }

        SolidColorBrush dotBrush;
        string stateText;
        if (!string.IsNullOrEmpty(_audioEngine.ActiveError))
        {
            dotBrush = BrushRose;
            stateText = _audioEngine.ActiveError;
        }
        else if (!_settings.FilterEnabled)
        {
            dotBrush = BrushSlate;
            stateText = Loc.Get("st_paused");
        }
        else if (!_enrollment.IsEnrolled)
        {
            dotBrush = BrushAmber;
            stateText = Loc.Get("st_need_enr");
        }
        else if (tel.IsUserSpeaking)
        {
            dotBrush = BrushEmerald;
            stateText = Loc.Get("st_speaking");
        }
        else if (tel.IsOtherVoiceSuppressed)
        {
            dotBrush = BrushSky;
            stateText = Loc.Get("st_suppressed");
        }
        else
        {
            dotBrush = BrushStandby;
            stateText = Loc.Get("st_standby");
        }

        if (!ReferenceEquals(dotBrush, _lastLiveDotBrush))
        {
            _lastLiveDotBrush = dotBrush;
            LiveStateDot.Fill = dotBrush;
        }
        if (stateText != _lastLiveStateText)
        {
            _lastLiveStateText = stateText;
            LiveStateText.Text = stateText;
        }

        if (_audioEngine.Processor.IsRecordingEnrollment)
        {
            float p = _audioEngine.Processor.EnrollmentProgress * 100f;
            EnrollProgressBar.Value = p;
            EnrollPercentLabel.Text = $"{p:F0}%";
            if (p >= 100f)
                CompleteVoiceEnrollment();
        }

        if (_audioEngine.Processor.IsRecordingAbTest)
        {
            float progress = _audioEngine.Processor.AbTestProgress;
            float ab = progress * 100f;
            int remSec = Math.Max(1, (int)Math.Ceiling((1f - progress) * 10f));
            RecordAbBtnText.Text = StripLeadingIcon(Loc.Fmt("rec_progress", remSec, ab));
            AbStatusText.Text = Loc.Get("rec_speak");
            _wasAbRecordingOnUi = true;
        }
        else if (_wasAbRecordingOnUi)
        {
            _wasAbRecordingOnUi = false;
            RecordAbBtnText.Text = StripLeadingIcon(Loc.Get("btn_rec_test"));
            var (raw, clean) = _audioEngine.Processor.GetAbTestBuffers();
            bool has = raw != null && clean != null;
            PlayRawBtn.IsEnabled = has;
            PlayCleanBtn.IsEnabled = has;
            AbStatusText.Text = Loc.Get("rec_ready");
        }
    }

    private bool _wasAbRecordingOnUi;

    // --- Window & System Tray Lifecycle ---

    private void Window_StateChanged(object sender, EventArgs e)
    {
        bool isMax = WindowState == WindowState.Maximized;
        RootWindowBorder.Margin = isMax ? new Thickness(7) : new Thickness(0);
        RootWindowBorder.BorderThickness = isMax ? new Thickness(0) : new Thickness(1.2);
        MaxRestoreBox.Width = isMax ? 9 : 10;
        MaxRestoreBox.Height = isMax ? 9 : 10;

        var chrome = System.Windows.Shell.WindowChrome.GetWindowChrome(this);
        if (chrome != null)
        {
            chrome.ResizeBorderThickness = isMax ? new Thickness(0) : new Thickness(6);
            chrome.CaptionHeight = isMax ? 57 : 44;
            chrome.CornerRadius = isMax ? new CornerRadius(0) : new CornerRadius(14);
        }

        if (WindowState == WindowState.Minimized)
        {
            _uiTimer.Stop();
        }
        else if (IsVisible && !_uiTimer.IsEnabled)
        {
            _uiTimer.Start();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaxRestoreButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void HideToTrayButton_Click(object sender, RoutedEventArgs e) => HideToSystemTray();
    private void FullExitButton_Click(object sender, RoutedEventArgs e) => ExitApplication();

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.MinimizeToTrayOnClose)
            HideToSystemTray();
        else
            ExitApplication();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_forceExit && _settings.MinimizeToTrayOnClose)
        {
            e.Cancel = true;
            HideToSystemTray();
            return;
        }
        CleanupResourcesBeforeExit();
        base.OnClosing(e);
    }

    private void ActivateVirtualMicInWindows()
    {
        try
        {
            string? curDefCaptureId = AudioDeviceManager.GetDefaultDeviceId(EDataFlow.eCapture, ERole.eConsole);
            if (!string.IsNullOrWhiteSpace(curDefCaptureId))
            {
                var curCapDev = _captureDevices.FirstOrDefault(d => string.Equals(d.Id, curDefCaptureId, StringComparison.OrdinalIgnoreCase));
                if (curCapDev is { IsVirtualCable: false } && string.IsNullOrWhiteSpace(_settings.LastRealMicDeviceId))
                {
                    _settings.LastRealMicDeviceId = curCapDev.Id;
                }
            }

            if (_defaultHeadphones is { IsVirtualCable: false })
            {
                RescueWindowsRenderDefaultIfVirtualCable(_renderDevices, _defaultHeadphones.Id);
            }

            var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(_captureDevices);
            if (cableOutMic != null)
            {
                AudioDeviceManager.SetWindowsDefaultDevice(cableOutMic.Id);
                _windowsMicRestoredOnExit = false;
                string cableOutId = cableOutMic.Id;
                _ = Task.Run(() =>
                {
                    try { _appMicRouter.EnforceVirtualCableForAllApps(cableOutId); } catch { }
                });
            }
        }
        catch { }
    }

    private async Task RestoreRealMicInWindowsAsync()
    {
        _latestAppRouting = AppMicRoutingSnapshot.Empty;
        _notifiedDirectBypassAppTicks.Clear();

        string? preferredRealId = _settings.LastRealMicDeviceId ?? _settings.PreferredInputDeviceId;
        var fallbackHp = _defaultHeadphones;

        await Task.Run(() =>
        {
            try
            {
                var freshCaptures = AudioDeviceManager.GetCaptureDevices();
                var freshRenders = AudioDeviceManager.GetRenderDevices();
                var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(freshCaptures);
                _appMicRouter.RestoreAllAppsToSystemDefault(cableOutMic?.Id);

                var realHeadphones = AudioDeviceManager.GetDefaultHeadphones(freshRenders) ?? fallbackHp;
                if (realHeadphones is { IsVirtualCable: false })
                {
                    RescueWindowsRenderDefaultIfVirtualCable(freshRenders, realHeadphones.Id);
                }

                var realMic = AudioDeviceManager.SelectBestInputMicrophone(freshCaptures, preferredRealId);
                if (realMic is { IsVirtualCable: false })
                    AudioDeviceManager.SetWindowsDefaultDevice(realMic.Id);
            }
            catch { }
        });
    }

    public void RestoreRealMicInWindowsSafe()
    {
        if (_windowsMicRestoredOnExit)
            return;
        _windowsMicRestoredOnExit = true;
        try
        {
            var freshCaptures = AudioDeviceManager.GetCaptureDevices();
            var freshRenders = AudioDeviceManager.GetRenderDevices();
            var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(freshCaptures);
            _appMicRouter.RestoreAllAppsToSystemDefault(cableOutMic?.Id);
            _latestAppRouting = AppMicRoutingSnapshot.Empty;
            _notifiedDirectBypassAppTicks.Clear();

            var realHeadphones = AudioDeviceManager.GetDefaultHeadphones(freshRenders) ?? _defaultHeadphones;
            if (realHeadphones is { IsVirtualCable: false })
            {
                RescueWindowsRenderDefaultIfVirtualCable(freshRenders, realHeadphones.Id);
            }

            string? preferredRealId = _settings.LastRealMicDeviceId ?? _settings.PreferredInputDeviceId;
            var realMic = AudioDeviceManager.SelectBestInputMicrophone(freshCaptures, preferredRealId);
            if (realMic is { IsVirtualCable: false })
                AudioDeviceManager.SetWindowsDefaultDevice(realMic.Id);
        }
        catch { }
    }

    private void HideToSystemTray()
    {
        _uiTimer.Stop();
        ShowInTaskbar = false;
        Hide();
        GC.Collect(2, GCCollectionMode.Optimized, blocking: false);
    }

    private void RestoreFromTray()
    {
        ShowInTaskbar = true;
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        UpdateMasterPowerVisuals();
        UpdateVoiceChangerVisuals();
        Activate();
        _uiTimer.Start();
    }

    private void CleanupResourcesBeforeExit()
    {
        if (_isCleanedUp)
            return;
        _isCleanedUp = true;

        _uiTimer.Stop();
        try { _lifecycleCts.Cancel(); } catch { }
        SystemEvents.PowerModeChanged -= OnSystemPowerModeChanged;
        _endpointWatcher.Dispose();

        SaveConfiguration();
        _hotkeyManager.Dispose();
        _osdWindow?.DisposeClose();
        _audioEngine.Dispose();
        RestoreRealMicInWindowsSafe();

        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }
        _iconActive?.Dispose();
        _iconPaused?.Dispose();
        try { _lifecycleCts.Dispose(); } catch { }
    }

    private void ExitApplication()
    {
        _forceExit = true;
        CleanupResourcesBeforeExit();
        System.Windows.Application.Current.Shutdown();
    }

    // --- Controls, Presets, Mic Types & Sliders ---

    private void MasterToggleButton_Click(object sender, RoutedEventArgs e) => ToggleMasterFilter();

    private void ToggleMasterFilter()
    {
        _settings.FilterEnabled = !_settings.FilterEnabled;
        _audioEngine.Processor.UpdateSettings(_settings);
        UpdateMasterPowerVisuals();
        SaveConfiguration();
    }

    private void RefreshDevicesButton_Click(object sender, RoutedEventArgs e) => PopulateDevicesAndStartEngine();

    private void InputMicCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (InputMicCombo.SelectedItem is AudioDeviceInfo { IsVirtualCable: false } mic)
            _settings.LastRealMicDeviceId = mic.Id;
        RestartAudioStream(persistUserChoice: true);
        SaveConfiguration();
    }

    private void OutputCableCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents) return;
        var selected = OutputCableCombo.SelectedItem as AudioDeviceInfo;
        _userSelectedNonCableOutput = selected is { IsVirtualCable: false };
        UpdateCableBannerState(selected);
        RestartAudioStream(persistUserChoice: true);
        SaveConfiguration();

        if (_userSelectedNonCableOutput)
        {
            EvaluateOwnVirtualCableWarningOnUi(forceImmediate: true);
        }
        else
        {
            _wasUsingVirtualCableOutput = true;
            _lastNoVirtualCableWarningTick = 0;
        }
    }

    private void PresetRadio_Click(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (PresetMaxRadio.IsChecked == true)
            _settings.ApplyPreset(FilterPreset.MaxIsolation);
        else if (PresetBalancedRadio.IsChecked == true)
            _settings.ApplyPreset(FilterPreset.Balanced);
        else if (PresetSoftRadio.IsChecked == true)
            _settings.ApplyPreset(FilterPreset.SoftStudio);

        _audioEngine.Processor.UpdateSettings(_settings);
        SyncUiFromSettings();
        SaveConfiguration();
    }

    private void MicTypeRadio_Click(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || sender is not System.Windows.Controls.RadioButton rb || rb.Tag is not string tagStr)
            return;
        if (Enum.TryParse<MicrophoneType>(tagStr, out var micType))
        {
            _settings.MicType = micType;
            _audioEngine.Processor.UpdateSettings(_settings);
            UpdateMicTypeExplanation();
            SaveConfiguration();
        }
    }

    private void AnySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || !IsLoaded) return;

        _settings.ActivePreset = FilterPreset.Custom;
        _settings.NeuralVoiceIsolation = (float)(SliderNeuralIso.Value / 100.0);
        _settings.VoiceSmoothingAgc = (float)(SliderSmoothing.Value / 100.0);
        _settings.SilenceCleanup = (float)(SliderSilence.Value / 100.0);
        _settings.OutputGainDb = (float)SliderGain.Value;

        if (_settings.NeuralVoiceIsolation < 0.96f)
        {
            _settings.AiRnNoiseEnabled = false;
            _settings.AiRnNoiseStrength = 0f;
            _settings.UseHardMaxMask = false;
        }

        _suppressUiEvents = true;
        PresetMaxRadio.IsChecked = false;
        PresetBalancedRadio.IsChecked = false;
        PresetSoftRadio.IsChecked = false;
        _suppressUiEvents = false;

        UpdateSliderLabels();
        UpdatePresetExplanation();
        _audioEngine.Processor.UpdateSettings(_settings);
        SaveConfiguration();
    }

    private void AnyToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;

        _settings.StudioTonePolish = StudioToneCheck.IsChecked == true;

        UpdateSliderLabels();
        _audioEngine.Processor.UpdateSettings(_settings);
        SaveConfiguration();
    }

    private void CloseToTrayCheck_Click(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.MinimizeToTrayOnClose = CloseToTrayCheck.IsChecked == true;
        SaveConfiguration();
    }

    // --- Neural Voice Enrollment & Dark Dialogs ---

    private void ShowDarkDialog(string title, string body, string primaryText, Action? onPrimary = null, string? secondaryText = null)
    {
        DarkDialogTitle.Text = title;
        DarkDialogBody.Text = body;
        DarkDialogPrimaryBtn.Content = primaryText;
        _darkDialogPrimaryAction = onPrimary;

        if (!string.IsNullOrEmpty(secondaryText))
        {
            DarkDialogSecondaryBtn.Content = secondaryText;
            DarkDialogSecondaryBtn.Visibility = Visibility.Visible;
        }
        else
        {
            DarkDialogSecondaryBtn.Visibility = Visibility.Collapsed;
        }

        DarkDialogModal.Visibility = Visibility.Visible;
    }

    private void DarkDialogPrimaryBtn_Click(object sender, RoutedEventArgs e)
    {
        DarkDialogModal.Visibility = Visibility.Collapsed;
        var act = _darkDialogPrimaryAction;
        _darkDialogPrimaryAction = null;
        act?.Invoke();
    }

    private void DarkDialogSecondaryBtn_Click(object sender, RoutedEventArgs e)
    {
        DarkDialogModal.Visibility = Visibility.Collapsed;
        _darkDialogPrimaryAction = null;
    }

    private void StartVoiceEnrollmentBtn_Click(object sender, RoutedEventArgs e)
    {
        EnrollProgressBar.Value = 0;
        EnrollPercentLabel.Text = "0%";
        EnrollmentModal.Visibility = Visibility.Visible;
        _audioEngine.Processor.StartVoiceEnrollmentRecording(12f);
    }

    private void CancelEnrollmentBtn_Click(object sender, RoutedEventArgs e)
    {
        _audioEngine.Processor.CancelEnrollmentRecording();
        EnrollmentModal.Visibility = Visibility.Collapsed;
    }

    private void CompleteVoiceEnrollment()
    {
        var (ok, msg, updatedEnrollment) = _audioEngine.Processor.FinishVoiceEnrollment();
        EnrollmentModal.Visibility = Visibility.Collapsed;

        if (ok)
        {
            _enrollment = updatedEnrollment;
            RefreshEnrollmentSummary();
            UpdateMasterPowerVisuals();
            SaveConfiguration();
        }

        ShowDarkDialog(
            ok ? Loc.Get("dlg_prof_created") : Loc.Get("dlg_rec_incomplete"),
            msg,
            "OK");
    }

    private void ResetEnrollmentBtn_Click(object sender, RoutedEventArgs e)
    {
        ShowDarkDialog(
            Loc.Get("dlg_reset_title"),
            Loc.Get("dlg_reset_body"),
            Loc.Get("btn_delete"),
            onPrimary: () =>
            {
                _audioEngine.Processor.ResetEnrollment();
                _enrollment = new NeuralVoiceEnrollment();
                AppStorage.DeleteSavedFiles();
                SaveConfiguration();

                RefreshEnrollmentSummary();
                UpdateMasterPowerVisuals();
            },
            secondaryText: Loc.Get("btn_cancel"));
    }

    // --- Self-Monitoring & 10-Second A/B Test ---

    private void MonitorToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        _audioEngine.StopClipPlayback();
        _audioEngine.MonitorEnabled = !_audioEngine.MonitorEnabled;
        SyncMonitorButtonsVisual();
    }

    private void SyncMonitorButtonsVisual()
    {
        if (_audioEngine.MonitorEnabled)
        {
            string onTxt = StripLeadingIcon(Loc.Get("mon_on"));
            MonitorToggleBtnText.Text = onTxt;
            MonitorToggleBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            VcMonitorBtnText.Text = onTxt;
            VcMonitorBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            AbStatusText.Text = Loc.Get("mon_active");
        }
        else
        {
            string offTxt = StripLeadingIcon(Loc.Get("mon_off"));
            MonitorToggleBtnText.Text = offTxt;
            MonitorToggleBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(35, 45, 66));
            VcMonitorBtnText.Text = offTxt;
            VcMonitorBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(35, 45, 66));
            AbStatusText.Text = "";
        }
    }

    private void RecordAbBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_audioEngine.Processor.IsRecordingAbTest) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        _audioEngine.StopClipPlayback();
        PlayRawBtn.IsEnabled = false;
        PlayCleanBtn.IsEnabled = false;

        _audioEngine.Processor.StartAbTestRecording(10f);
        RecordAbBtnText.Text = StripLeadingIcon(Loc.Fmt("rec_progress", 10, 0f));
        _wasAbRecordingOnUi = true;
    }

    private void PlayRawBtn_Click(object sender, RoutedEventArgs e)
    {
        var (raw, _) = _audioEngine.Processor.GetAbTestBuffers();
        if (raw == null) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        AbStatusText.Text = PlayRawBtnText.Text;
        _audioEngine.PlayClipToMonitor(raw);
    }

    private void PlayCleanBtn_Click(object sender, RoutedEventArgs e)
    {
        var (_, clean) = _audioEngine.Processor.GetAbTestBuffers();
        if (clean == null) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        AbStatusText.Text = PlayCleanBtnText.Text;
        _audioEngine.PlayClipToMonitor(clean);
    }

    // --- Tabs & Preset-Only Voice Changer ---

    private void MainTabRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        bool showVc = TabVoiceChangerRadio.IsChecked == true;
        IsolationTabGrid.Visibility = showVc ? Visibility.Collapsed : Visibility.Visible;
        VoiceChangerTabGrid.Visibility = showVc ? Visibility.Visible : Visibility.Collapsed;
    }

    private void VcMasterToggleBtn_Click(object sender, RoutedEventArgs e) => ToggleVoiceChangerMaster();

    private void ToggleVoiceChangerMaster()
    {
        _settings.VoiceChangerEnabled = !_settings.VoiceChangerEnabled;
        if (_settings.VoiceChangerEnabled && _settings.VoicePreset == VoiceChangerPreset.None)
            _settings.ApplyVoiceChangerPreset(VoiceChangerPreset.DeepToughGuy);
        else if (_settings.VoiceChangerEnabled)
            _settings.ApplyVoiceChangerPreset(_settings.VoicePreset);

        _audioEngine.Processor.UpdateSettings(_settings);
        SyncUiFromSettings();
        SaveConfiguration();
    }

    private void VcPresetRadio_Click(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || sender is not System.Windows.Controls.RadioButton rb || rb.Tag is not string tagStr)
            return;
        if (Enum.TryParse<VoiceChangerPreset>(tagStr, out var preset))
        {
            _settings.VoiceChangerEnabled = true;
            _settings.ApplyVoiceChangerPreset(preset);
            _audioEngine.Processor.UpdateSettings(_settings);
            SyncUiFromSettings();
            SaveConfiguration();
        }
    }

    private void ResetVoiceChangerBtn_Click(object sender, RoutedEventArgs e)
    {
        _settings.VoiceChangerEnabled = false;
        _audioEngine.Processor.UpdateSettings(_settings);
        SyncUiFromSettings();
        SaveConfiguration();
    }

    // --- GitHub Auto-Updater & VB-Cable Auto-Installer ---

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateMasterPowerVisuals();
        UpdateVoiceChangerVisuals();
        GitHubAutoUpdater.CleanupOldTempDownloads();

        if (!_hasStartedInitialUpdateCheck)
        {
            _hasStartedInitialUpdateCheck = true;
            _ = CheckGitHubUpdateOnStartupAsync();
        }

        if (_audioEngine.IsVoicemeeterModeActive)
            return;

        bool hasVirtualCable = _renderDevices.Any(d => d.IsVirtualCable);
        if (!hasVirtualCable && !VoicemeeterSdkBridge.IsVoicemeeterInstalled())
        {
            OpenCableModalAndRefreshStatus();
            await StartAutomaticVbCableInstallationAsync();
        }
        else if (!_settings.HasCompletedSetupGuide && hasVirtualCable)
        {
            OpenCableModalAndRefreshStatus();
        }
    }

    private async Task CheckGitHubUpdateOnStartupAsync()
    {
        var update = await GitHubAutoUpdater.CheckForUpdateAsync();
        if (update == null)
            return;

        _pendingUpdateInfo = update;
        await HandleDiscoveredUpdateAsync(update);
    }

    private void PopulateUpdateChangelogUi(GitHubUpdateInfo update)
    {
        string notes = GitHubAutoUpdater.FormatReleaseNotesForUi(update.RawReleaseNotes, Loc.CurrentCode);
        if (!string.IsNullOrWhiteSpace(notes))
        {
            AutoUpdateChangelogHeader.Text = StripLeadingIcon(Loc.Fmt("upd_notes_hdr", update.DisplayVersion));
            AutoUpdateChangelogText.Text = notes;
            AutoUpdateChangelogBox.Visibility = Visibility.Visible;
        }
        else
        {
            AutoUpdateChangelogText.Text = "";
            AutoUpdateChangelogBox.Visibility = Visibility.Collapsed;
        }
    }

    private async Task HandleDiscoveredUpdateAsync(GitHubUpdateInfo update)
    {
        _pendingUpdateInfo = update;
        _userPostponedAutoUpdate = false;

        PostponeAutoUpdateBtn.IsEnabled = true;
        PostponeAutoUpdateBtn.Content = Loc.Get("btn_upd_later");
        UpdateNowBtn.Content = Loc.Get("btn_upd_now");
        PopulateUpdateChangelogUi(update);

        if (_settings.AutoUpdateEnabled)
        {
            await StartUpdateDownloadAndInstallAsync(update);
        }
        else
        {
            AutoUpdateTitle.Text = StripLeadingIcon(Loc.Fmt("upd_prompt_title", update.DisplayVersion));
            AutoUpdateDesc.Text = Loc.Fmt("upd_prompt_desc", update.DisplayVersion);

            AutoUpdateProgressPanel.Visibility = Visibility.Collapsed;
            UpdateNowBtn.Visibility = Visibility.Visible;

            if (IsVisible && CableModal.Visibility != Visibility.Visible)
            {
                AutoUpdateModal.Visibility = Visibility.Visible;
            }
            else
            {
                _userPostponedAutoUpdate = true;
                HeaderUpdateBtnText.Text = StripLeadingIcon(Loc.Fmt("hdr_btn_upd", update.DisplayVersion));
                HeaderUpdateBtn.Visibility = Visibility.Visible;
            }
        }
    }

    private async void UpdateNowBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingUpdateInfo == null)
            return;

        if (!string.IsNullOrEmpty(_downloadedUpdateExePath))
        {
            ApplyDownloadedUpdateAndExit(_downloadedUpdateExePath);
            return;
        }

        await StartUpdateDownloadAndInstallAsync(_pendingUpdateInfo);
    }

    private async Task StartUpdateDownloadAndInstallAsync(GitHubUpdateInfo update)
    {
        if (_isDownloadingUpdate)
            return;

        _isDownloadingUpdate = true;
        _userPostponedAutoUpdate = false;

        AutoUpdateTitle.Text = StripLeadingIcon(Loc.Fmt("upd_dl_title", update.DisplayVersion));
        AutoUpdateDesc.Text = Loc.Get("upd_dl_desc");
        PopulateUpdateChangelogUi(update);

        UpdateNowBtn.Visibility = Visibility.Collapsed;
        AutoUpdateProgressPanel.Visibility = Visibility.Visible;
        AutoUpdateStatusText.Text = Loc.Get("upd_conn");
        AutoUpdatePercentText.Text = "0%";
        AutoUpdateProgressBar.Value = 0;

        if (IsVisible && CableModal.Visibility != Visibility.Visible)
        {
            AutoUpdateModal.Visibility = Visibility.Visible;
        }
        else if (!IsVisible)
        {
            // Running silently in system tray (--autostart): do not show modal, update quietly in tray!
            HeaderUpdateBtn.Visibility = Visibility.Visible;
        }
        else
        {
            _userPostponedAutoUpdate = true;
            HeaderUpdateBtn.Visibility = Visibility.Visible;
        }

        var progress = new Progress<(int Percent, double DownloadedMb, double TotalMb)>(p =>
        {
            AutoUpdateProgressBar.Value = p.Percent;
            AutoUpdatePercentText.Text = $"{p.Percent}%";
            AutoUpdateStatusText.Text = Loc.Fmt("upd_dl_prog", p.DownloadedMb, p.TotalMb);

            if (_userPostponedAutoUpdate && _downloadedUpdateExePath == null)
            {
                HeaderUpdateBtnText.Text = $"v{update.DisplayVersion} ({p.Percent}%)";
            }
        });

        try
        {
            string? downloadedExe = await GitHubAutoUpdater.DownloadInstallerAsync(update, progress);
            if (string.IsNullOrEmpty(downloadedExe))
            {
                AutoUpdateModal.Visibility = Visibility.Collapsed;
                HeaderUpdateBtn.Visibility = Visibility.Collapsed;
                return;
            }

            _downloadedUpdateExePath = downloadedExe;

            if (_userPostponedAutoUpdate)
            {
                HeaderUpdateBtnText.Text = StripLeadingIcon(Loc.Fmt("hdr_btn_inst", update.DisplayVersion));
                HeaderUpdateBtn.Visibility = Visibility.Visible;
                return;
            }

            AutoUpdateStatusText.Text = Loc.Get("upd_done_inst");
            AutoUpdatePercentText.Text = "100%";
            AutoUpdateProgressBar.Value = 100;
            PostponeAutoUpdateBtn.IsEnabled = false;

            await Task.Delay(400);
            ApplyDownloadedUpdateAndExit(downloadedExe);
        }
        catch
        {
            AutoUpdateModal.Visibility = Visibility.Collapsed;
        }
        finally
        {
            _isDownloadingUpdate = false;
        }
    }

    private void PostponeAutoUpdateBtn_Click(object sender, RoutedEventArgs e)
    {
        _userPostponedAutoUpdate = true;
        AutoUpdateModal.Visibility = Visibility.Collapsed;
        if (_pendingUpdateInfo != null)
        {
            HeaderUpdateBtnText.Text = StripLeadingIcon(_downloadedUpdateExePath != null
                ? Loc.Fmt("hdr_btn_inst", _pendingUpdateInfo.DisplayVersion)
                : Loc.Fmt("hdr_btn_upd", _pendingUpdateInfo.DisplayVersion));
            HeaderUpdateBtn.Visibility = Visibility.Visible;
        }
    }

    private async void HeaderUpdateBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_downloadedUpdateExePath))
        {
            ApplyDownloadedUpdateAndExit(_downloadedUpdateExePath);
        }
        else if (_pendingUpdateInfo != null)
        {
            _userPostponedAutoUpdate = false;
            if (_isDownloadingUpdate)
            {
                AutoUpdateModal.Visibility = Visibility.Visible;
            }
            else
            {
                await StartUpdateDownloadAndInstallAsync(_pendingUpdateInfo);
            }
        }
    }

    private void ApplyDownloadedUpdateAndExit(string installerExePath)
    {
        bool relaunchInTray = !IsVisible;
        RestoreRealMicInWindowsSafe();
        if (GitHubAutoUpdater.LaunchSilentUpdater(installerExePath, relaunchInTray))
        {
            ExitApplication();
        }
        else
        {
            AutoUpdateModal.Visibility = Visibility.Collapsed;
            PostponeAutoUpdateBtn.IsEnabled = true;
        }
    }

    private void OpenCableWizardBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_audioEngine.IsVoicemeeterModeActive)
        {
            OpenSettingsBtn_Click(sender, e);
            return;
        }
        OpenCableModalAndRefreshStatus();
    }

    private void OpenCableModalAndRefreshStatus()
    {
        bool hasCable = _renderDevices.Any(d => d.IsVirtualCable);
        VbInstallBox.BorderBrush = new SolidColorBrush(hasCable
            ? System.Windows.Media.Color.FromRgb(16, 185, 129)
            : System.Windows.Media.Color.FromRgb(79, 70, 229));
        VbStepHeaderText.Text = hasCable ? Loc.Get("vb_step1_ok") : Loc.Get("vb_step1_inst");
        VbInstallStatusText.Text = hasCable ? Loc.Get("vb_stat_ok") : Loc.Get("vb_stat_dl");
        CableModal.Visibility = Visibility.Visible;
    }

    private void CloseCableModalBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_renderDevices.Any(d => d.IsVirtualCable))
        {
            _settings.HasCompletedSetupGuide = true;
            SaveConfiguration();
        }
        CableModal.Visibility = Visibility.Collapsed;
    }

    private async void AutoInstallVbBtn_Click(object sender, RoutedEventArgs e) => await StartAutomaticVbCableInstallationAsync();

    private async Task StartAutomaticVbCableInstallationAsync()
    {
        if (_isInstallingVbCable) return;
        _isInstallingVbCable = true;
        AutoInstallVbBtn.IsEnabled = false;
        VbInstallProgressBar.Visibility = Visibility.Visible;
        try
        {
            var progress = new Progress<string>(msg => VbInstallStatusText.Text = msg);
            var (_, resultMsg) = await VbCableInstaller.DownloadAndInstallAsync(progress);
            VbInstallStatusText.Text = resultMsg;
            PopulateDevicesAndStartEngine();
            if (_renderDevices.Any(d => d.IsVirtualCable))
            {
                _settings.HasCompletedSetupGuide = true;
                SaveConfiguration();
            }
        }
        finally
        {
            VbInstallProgressBar.Visibility = Visibility.Collapsed;
            AutoInstallVbBtn.IsEnabled = true;
            _isInstallingVbCable = false;
        }
    }

    private void ApplyWindowsDefaultsBtn_Click(object sender, RoutedEventArgs e)
    {
        _manualRealMicOverride = false;
        PopulateDevicesAndStartEngine();
        ActivateVirtualMicInWindows();
        VbInstallStatusText.Text = Loc.Get("vb_win_ok");
    }

    private async void RestoreRealMicDefaultBtn_Click(object sender, RoutedEventArgs e)
    {
        _manualRealMicOverride = true;
        await RestoreRealMicInWindowsAsync();
        VbInstallStatusText.Text = Loc.Get("vb_rest_ok");
    }

    private void OpenWinSoundBtn_Click(object sender, RoutedEventArgs e) => VbCableInstaller.OpenWindowsSoundSettings();
    private void OpenVbWebsiteBtn_Click(object sender, RoutedEventArgs e) => VbCableInstaller.OpenOfficialWebsite();
}
