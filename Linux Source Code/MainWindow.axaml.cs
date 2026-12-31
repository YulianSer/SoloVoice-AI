using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SoloVoice.Audio;
using SoloVoice.Dsp;
using SoloVoice.Services;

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

    private bool _forceExit;
    private bool _suppressUiEvents;
    private bool _isInstallingLinuxDeps;
    private bool _linuxMicRestoredOnExit;
    private bool _manualRealMicOverride;
    private bool _userSelectedNonCableOutput;
    private bool _hasStartedInitialUpdateCheck;
    private bool _isCleanedUp;
    private Action? _darkDialogPrimaryAction;

    // 24/7 PipeWire / PulseAudio Virtual Mic & Per-App Watchdog
    private readonly AppMicrophoneRouter _appMicRouter = new();
    private readonly CancellationTokenSource _lifecycleCts = new();
    private readonly Dictionary<string, long> _notifiedDirectBypassAppTicks = new(StringComparer.OrdinalIgnoreCase);
    private AppMicRoutingSnapshot _latestAppRouting = AppMicRoutingSnapshot.Empty;
    private int _watchdogBusyFlag;

    // GitHub Automatic Update state
    private GitHubUpdateInfo? _pendingUpdateInfo;
    private string? _downloadedUpdatePkgPath;
    private bool _userPostponedAutoUpdate;
    private bool _isDownloadingUpdate;
    private bool _isApplyingUpdate;

    // Global Hotkeys & Bottom HUD Overlay
    private readonly GlobalHotkeyManager _hotkeyManager = new();
    private OsdOverlayWindow? _osdWindow;
    private HotkeyAction? _recordingHotkeyTarget;

    private static readonly SolidColorBrush BrushEmerald = new(Color.FromRgb(16, 185, 129));
    private static readonly SolidColorBrush BrushRose = new(Color.FromRgb(244, 63, 94));
    private static readonly SolidColorBrush BrushAmber = new(Color.FromRgb(245, 158, 11));
    private static readonly SolidColorBrush BrushSky = new(Color.FromRgb(56, 189, 248));
    private static readonly SolidColorBrush BrushSlate = new(Color.FromRgb(148, 163, 184));
    private static readonly SolidColorBrush BrushStandby = new(Color.FromRgb(100, 116, 139));
    private static readonly SolidColorBrush BrushSlateBorder = new(Color.FromRgb(71, 85, 105));
    private static readonly SolidColorBrush BrushPowerOnBg = new(Color.FromRgb(15, 46, 38));
    private static readonly SolidColorBrush BrushPowerOffBg = new(Color.FromRgb(26, 32, 46));
    private static readonly SolidColorBrush BrushVcOnBg = new(Color.FromRgb(42, 24, 78));
    private static readonly SolidColorBrush BrushVcOnBorder = new(Color.FromRgb(139, 92, 246));
    private static readonly SolidColorBrush BrushVcOffBg = new(Color.FromRgb(24, 31, 46));

    public bool IsIsolationActive => _settings.FilterEnabled;

    public MainWindow() : this(false)
    {
    }

    public MainWindow(bool startInTray)
    {
        InitializeComponent();

        try { Icon = LinuxIconGenerator.CreateWindowIcon(128, active: true); } catch { }

        KeyDown += OnWindowKeyDown;
        Opened += OnWindowOpened;
        PropertyChanged += OnWindowPropertyChanged;

        _suppressUiEvents = true;
        SettingsLangCombo.ItemsSource = Loc.SupportedLanguages;
        _suppressUiEvents = false;

        LoadSavedConfiguration();
        ApplyLanguageStrings();

        // Automatically create PipeWire / PulseAudio virtual microphone on startup if audio server is healthy
        var health = LinuxDependencyChecker.CheckSystemHealth();
        if (health.AllCoreAudioReady)
        {
            AudioDeviceManager.EnsureVirtualMicrophoneCreated(out _);
        }

        PopulateDevicesAndStartEngine();

        _hotkeyManager.HotkeyPressed += OnGlobalHotkeyPressed;
        ApplyConfiguredHotkeys();

        _uiTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _uiTimer.Tick += UiTimer_Tick;
        if (!startInTray)
            _uiTimer.Start();
        else
            ShowInTaskbar = false;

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
            _settings.ApplyPreset(_settings.ActivePreset);

        if (_settings.VoicePreset != VoiceChangerPreset.None)
            _settings.ApplyVoiceChangerPreset(_settings.VoicePreset);

        LinuxStartupManager.SetEnabled(_settings.StartWithWindows);

        Loc.SetLanguage(_settings.Language);
        _settings.Language = Loc.CurrentCode;

        _audioEngine.Processor.SetEnrollment(_enrollment);
        _audioEngine.Processor.UpdateSettings(_settings);

        SyncUiFromSettings();
        RefreshEnrollmentSummary();
    }

    private void SaveConfiguration() => AppStorage.Save(_settings, _enrollment);

    public bool IsPermanentlyClosed => _isCleanedUp;

    public void BringToFrontFromExternalLaunch()
    {
        if (_isCleanedUp)
            return;

        try
        {
            ShowInTaskbar = true;
            if (!IsVisible)
                Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
            if (!_uiTimer.IsEnabled)
                _uiTimer.Start();
        }
        catch { }
    }

    public void HideToTrayFromIpc() => HideToSystemTray();

    public void ToggleIsolationFromTray()
    {
        ToggleMasterFilter();
        ShowIsolationToggleOsd();
    }

    public void ToggleVoiceChangerFromTray()
    {
        ToggleVoiceChangerMaster();
        ShowVoiceChangerToggleOsd();
    }

    public void ExitFromExternalInstaller() => ExitApplication();

    public void TriggerHotkeyFromIpc(HotkeyAction action) =>
        _hotkeyManager.DispatchExternalOrLocalAction(action);

    private async void OnWindowOpened(object? sender, EventArgs e)
    {
        UpdateMasterPowerVisuals();
        UpdateVoiceChangerVisuals();
        GitHubAutoUpdater.CleanupOldTempDownloads();

        if (!_hasStartedInitialUpdateCheck)
        {
            _hasStartedInitialUpdateCheck = true;
            _ = CheckGitHubUpdateOnStartupAsync();
        }

        // Check if any Linux packages or virtual microphone setup are missing on first launch!
        var health = LinuxDependencyChecker.CheckSystemHealth();
        bool hasVirtMic = _renderDevices.Any(d => d.IsVirtualCable);
        if (!health.AllCoreAudioReady || health.HasMissingPackages || !hasVirtMic)
        {
            OpenCableModalAndRefreshStatus();
            if (!health.AllCoreAudioReady || !hasVirtMic)
            {
                await StartAutomaticLinuxDepsInstallationAsync();
            }
        }
    }

    // --- Settings & 26-Language Switching ---

    private void OpenSettingsBtn_Click(object? sender, RoutedEventArgs e)
    {
        _recordingHotkeyTarget = null;
        _suppressUiEvents = true;
        SettingsLangCombo.SelectedItem = Loc.SupportedLanguages.FirstOrDefault(l => l.Code == Loc.CurrentCode) ?? Loc.SupportedLanguages[0];
        SettingsAutostartCheck.IsChecked = _settings.StartWithWindows;
        SettingsAutoSwitchMicCheck.IsChecked = _settings.AutoSwitchWindowsMic;
        SettingsSuppressSpeakerEchoCheck.IsChecked = _settings.SuppressSystemSpeakerAudio;
        SettingsAutoUpdateCheck.IsChecked = _settings.AutoUpdateEnabled;
        SettingsOsdOverlayCheck.IsChecked = _settings.ShowHotkeyOsdOverlay;
        _suppressUiEvents = false;

        RefreshHotkeyButtonsUi();
        SettingsUpdateStatusText.Text = _pendingUpdateInfo != null
            ? Loc.Fmt("set_upd_avail", _pendingUpdateInfo.DisplayVersion)
            : Loc.Fmt("set_upd_cur", GitHubAutoUpdater.CurrentDisplayVersion);

        SettingsModal.IsVisible = true;
    }

    private void CloseSettingsModalBtn_Click(object? sender, RoutedEventArgs e)
    {
        if (_recordingHotkeyTarget != null)
        {
            _recordingHotkeyTarget = null;
            ApplyConfiguredHotkeys();
            RefreshHotkeyButtonsUi();
        }
        SettingsModal.IsVisible = false;
    }

    private void SettingsLangCombo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents || SettingsLangCombo.SelectedItem is not LanguageItem selected || selected.Code == Loc.CurrentCode)
            return;

        Loc.SetLanguage(selected.Code);
        _settings.Language = Loc.CurrentCode;
        ApplyLanguageStrings();
        PopulateDevicesAndStartEngine();
        SaveConfiguration();
    }

    private void SettingsAutostartCheck_Click(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        bool val = SettingsAutostartCheck.IsChecked == true;
        _settings.StartWithWindows = val;
        LinuxStartupManager.SetEnabled(val);
        SaveConfiguration();
    }

    private void SettingsAutoSwitchMicCheck_Changed(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.AutoSwitchWindowsMic = SettingsAutoSwitchMicCheck.IsChecked == true;
        if (_settings.AutoSwitchWindowsMic)
        {
            _manualRealMicOverride = false;
            ActivateVirtualMicInLinux();
        }
        else
        {
            var realMic = AudioDeviceManager.SelectBestInputMicrophone(_captureDevices, _settings.LastRealMicDeviceId ?? _settings.PreferredInputDeviceId);
            if (realMic != null)
            {
                AudioDeviceManager.SetDefaultSource(realMic.Id);
                _appMicRouter.RestoreAllStreamsToRealMic(realMic.Id);
            }
        }
        SaveConfiguration();
    }

    private void SettingsSuppressSpeakerEchoCheck_Changed(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.SuppressSystemSpeakerAudio = SettingsSuppressSpeakerEchoCheck.IsChecked == true;
        _audioEngine.Processor.UpdateSettings(_settings);
        SaveConfiguration();
    }

    private void SettingsAutoUpdateCheck_Changed(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.AutoUpdateEnabled = SettingsAutoUpdateCheck.IsChecked == true;
        SaveConfiguration();
    }

    // --- Global Hotkeys & OSD ---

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

    private static void StyleHotkeyButton(Button btn, bool isRecording, string? boundSpec, string noneTxt, string pressTxt)
    {
        if (isRecording)
        {
            btn.Content = pressTxt;
            btn.Background = new SolidColorBrush(Color.FromRgb(55, 48, 163));
            btn.BorderBrush = new SolidColorBrush(Color.FromRgb(129, 140, 248));
            return;
        }

        bool hasBinding = GlobalHotkeyManager.TryParseCombo(boundSpec, out _, out _, out string pretty);
        btn.Content = hasBinding ? pretty : noneTxt;
        btn.Background = new SolidColorBrush(hasBinding ? Color.FromRgb(23, 35, 58) : Color.FromRgb(27, 35, 52));
        btn.BorderBrush = new SolidColorBrush(hasBinding ? Color.FromRgb(99, 102, 241) : Color.FromRgb(35, 45, 66));
    }

    private void HotkeyRecordBtn_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tagStr || !Enum.TryParse<HotkeyAction>(tagStr, out var action))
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

    private void HotkeyClearBtn_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tagStr || !Enum.TryParse<HotkeyAction>(tagStr, out var action))
            return;

        _recordingHotkeyTarget = null;
        SetHotkeySlotValue(action, "");
        ApplyConfiguredHotkeys();
        RefreshHotkeyButtonsUi();
        SaveConfiguration();
    }

    private void SettingsOsdOverlayCheck_Click(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.ShowHotkeyOsdOverlay = SettingsOsdOverlayCheck.IsChecked == true;
        SaveConfiguration();
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (_recordingHotkeyTarget == null || !SettingsModal.IsVisible)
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
        Dispatcher.UIThread.Post(() =>
        {
            if (_recordingHotkeyTarget != null || _forceExit || _isCleanedUp) return;
            switch (action)
            {
                case HotkeyAction.ToggleIsolation:
                    ToggleMasterFilter();
                    ShowIsolationToggleOsd();
                    break;
                case HotkeyAction.PresetMax:
                    ApplyPresetViaHotkey(FilterPreset.MaxIsolation, "⚡", Loc.Get("pre_max"), Color.FromRgb(245, 158, 11));
                    break;
                case HotkeyAction.PresetBalanced:
                    ApplyPresetViaHotkey(FilterPreset.Balanced, "🎙", Loc.Get("pre_bal"), Color.FromRgb(99, 102, 241));
                    break;
                case HotkeyAction.PresetSoft:
                    ApplyPresetViaHotkey(FilterPreset.SoftStudio, "🍃", Loc.Get("pre_soft"), Color.FromRgb(56, 189, 248));
                    break;
            }
        }, DispatcherPriority.Send);
    }

    private void ShowIsolationToggleOsd()
    {
        ShowHotkeyOsdIfEnabled(
            _settings.FilterEnabled ? "🎙" : "⏸",
            _settings.FilterEnabled ? Loc.Get("osd_iso_on") : Loc.Get("osd_iso_off"),
            _settings.FilterEnabled ? Color.FromRgb(16, 185, 129) : Color.FromRgb(244, 63, 94));
    }

    private void ShowVoiceChangerToggleOsd()
    {
        if (_settings.VoiceChangerEnabled)
            ShowHotkeyOsdIfEnabled("🎭", Loc.Fmt("osd_vc_on_fmt", GetActiveVoicePresetDisplayName()), Color.FromRgb(139, 92, 246));
        else
            ShowHotkeyOsdIfEnabled("🎭", Loc.Get("osd_vc_off"), Color.FromRgb(148, 163, 184));
    }

    private void ApplyPresetViaHotkey(FilterPreset preset, string icon, string modeLabel, Color accent)
    {
        _settings.FilterEnabled = true;
        _settings.ApplyPreset(preset);
        _audioEngine.Processor.UpdateSettings(_settings);
        SyncUiFromSettings();
        SaveConfiguration();
        ShowHotkeyOsdIfEnabled(icon, Loc.Fmt("osd_mode_fmt", modeLabel), accent);
    }

    private OsdOverlayWindow GetOrCreateOsdWindow()
    {
        if (_osdWindow == null || !_osdWindow.IsReusable)
        {
            _osdWindow?.DisposeClose();
            _osdWindow = new OsdOverlayWindow();
        }
        return _osdWindow;
    }

    private void ShowHotkeyOsdIfEnabled(string icon, string statusText, Color accentColor)
    {
        if (!_settings.ShowHotkeyOsdOverlay || _forceExit || _isCleanedUp) return;
        GetOrCreateOsdWindow().ShowToast(icon, statusText, accentColor, OsdOverlayWindow.DefaultHoldDurationMs);
    }

    private void ShowCableWarningOsd(string warningText, Color accentColor)
    {
        if (_forceExit || _isCleanedUp || _isInstallingLinuxDeps) return;
        GetOrCreateOsdWindow().ShowToast("⚠️", warningText, accentColor, OsdOverlayWindow.WarningHoldDurationMs);
    }

    // --- 26-Language UI Localization ---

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

        LblSettingsSysHeader.Text = Loc.Get("set_sys_hdr");
        SettingsAutostartCheck.Content = LinuxLocText.GetAutostartCheck();
        SettingsAutoSwitchMicCheck.Content = LinuxLocText.GetAutoSwitchMicCheck();
        SettingsSuppressSpeakerEchoCheck.Content = Loc.Get("set_aec_chk");

        LblSettingsUpdateHeader.Text = Loc.Get("set_upd_hdr");
        CheckUpdatesNowBtn.Content = Loc.Get("set_upd_btn");
        LblSettingsAutoUpdateTitle.Text = Loc.Get("set_autoupd_chk");
        LblSettingsAutoUpdateDesc.Text = Loc.Get("set_autoupd_desc");
        SettingsUpdateStatusText.Text = _pendingUpdateInfo != null
            ? Loc.Fmt("set_upd_avail", _pendingUpdateInfo.DisplayVersion)
            : Loc.Fmt("set_upd_cur", GitHubAutoUpdater.CurrentDisplayVersion);
        CloseSettingsBtn.Content = Loc.Get("btn_done");

        LblMeterInput.Text = Loc.Get("m_in");
        LblMeterSuppressed.Text = Loc.Get("m_sup");
        LblMeterOutput.Text = Loc.Get("m_out");

        TabIsoTitleText.Text = StripLeadingIcon(Loc.Get("tab_iso"));
        TabVcTitleText.Text = StripLeadingIcon(Loc.Get("tab_vc"));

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

        LblRightHeader.Text = Loc.Get("proc_title");
        LblPresetMaxTitle.Text = Loc.Get("pre_max");
        LblPresetMaxSub.Text = Loc.Get("pre_max_sub");
        LblPresetBalTitle.Text = Loc.Get("pre_bal");
        LblPresetBalSub.Text = Loc.Get("pre_bal_sub");
        LblPresetSoftTitle.Text = Loc.Get("pre_soft");
        LblPresetSoftSub.Text = Loc.Get("pre_soft_sub");

        LblMicTypeHeader.Text = Loc.Get("mic_hdr");
        LblMicHeadset.Text = StripLeadingIcon(Loc.Get("mic_headset"));
        LblMicCondenser.Text = StripLeadingIcon(Loc.Get("mic_condenser"));
        LblMicDynamic.Text = StripLeadingIcon(Loc.Get("mic_dynamic"));
        LblMicLaptop.Text = StripLeadingIcon(Loc.Get("mic_laptop"));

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
        LblAutoSwitchNote.Text = LinuxLocText.GetAutoSwitchFooter();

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

        EnrollModalTitle.Text = StripLeadingIcon(Loc.Get("enr_modal_title"));
        EnrollModalInstruction.Text = Loc.Get("enr_modal_inst");
        EnrollSamplePassage.Text = Loc.Get("enr_sample_text");
        EnrollProgressStatus.Text = Loc.Get("enr_recording");
        CancelEnrollBtn.Content = Loc.Get("btn_cancel");

        CableModalHeader.Text = LinuxLocText.GetModalHeader();
        AutoInstallVbBtn.Content = Loc.Pick("Проверить и доустановить компоненты", "Check & Install Components");
        ApplyWinDefBtn.Content = LinuxLocText.GetConfigureAudioBtn();
        OpenSoundCplBtn.Content = Loc.Get("btn_snd_cpl");
        RestoreMicBtn.Content = Loc.Get("btn_rest_mic");
        CableGuideStep2Title.Text = Loc.Get("cbl_step2_t");
        CableGuideStep2Body.Text = LinuxLocText.GetGuideStep2Body();
        CloseGuideBtn.Content = Loc.Get("btn_close");

        RefreshEnrollmentSummary();
        SyncMonitorButtonsVisual();
        UpdateSliderLabels();
        UpdatePresetExplanation();
        UpdateMicTypeExplanation();
        UpdateMasterPowerVisuals();
        UpdateVoiceChangerVisuals();
        (Application.Current as App)?.RefreshTrayState(_settings.FilterEnabled);
    }

    // --- Audio Routing & Linux Virtual Microphone ---

    private void PopulateDevicesAndStartEngine()
    {
        _suppressUiEvents = true;
        try
        {
            _captureDevices = AudioDeviceManager.GetCaptureDevices();
            _renderDevices = AudioDeviceManager.GetRenderDevices();
            _defaultHeadphones = AudioDeviceManager.GetDefaultHeadphones(_renderDevices);

            var realMics = _captureDevices.Where(d => !d.IsVirtualCable && !d.IsMonitorSource).ToList();
            InputMicCombo.ItemsSource = realMics;
            var selectedMic = AudioDeviceManager.SelectBestInputMicrophone(_captureDevices, _settings.PreferredInputDeviceId ?? _settings.LastRealMicDeviceId);
            InputMicCombo.SelectedItem = selectedMic != null ? realMics.FirstOrDefault(m => m.Id == selectedMic.Id) : null;
            if (selectedMic != null)
                _settings.LastRealMicDeviceId = selectedMic.Id;

            var noneOption = new AudioDeviceInfo { Id = "", Name = LinuxLocText.GetTestModeOption(), IsVirtualCable = false };
            string spkTag = Loc.Get("spk_tag");
            var outputOptions = new List<AudioDeviceInfo> { noneOption };
            outputOptions.AddRange(_renderDevices.Where(d => d.IsVirtualCable));
            outputOptions.AddRange(_renderDevices.Where(d => !d.IsVirtualCable).Select(d => new AudioDeviceInfo
            {
                Id = d.Id,
                Name = $"{d.Name} [{spkTag}]",
                IsVirtualCable = false
            }));

            OutputCableCombo.ItemsSource = outputOptions;
            var bestVirtual = AudioDeviceManager.SelectBestVirtualCableOutput(_renderDevices, _settings.PreferredOutputDeviceId);
            OutputCableCombo.SelectedItem = bestVirtual != null
                ? outputOptions.FirstOrDefault(o => o.Id == bestVirtual.Id) ?? noneOption
                : noneOption;

            RestartAudioStream(persistUserChoice: false);
            UpdateCableBannerState(OutputCableCombo.SelectedItem as AudioDeviceInfo);

            if (_settings.AutoSwitchWindowsMic && !_manualRealMicOverride && bestVirtual != null)
            {
                ActivateVirtualMicInLinux();
            }
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private void RestartAudioStream(bool persistUserChoice)
    {
        var mic = InputMicCombo.SelectedItem as AudioDeviceInfo;
        var outDev = OutputCableCombo.SelectedItem as AudioDeviceInfo;

        if (persistUserChoice)
        {
            _settings.PreferredInputDeviceId = mic?.Id;
            _settings.PreferredOutputDeviceId = outDev is { IsVirtualCable: true } ? outDev.Id : null;
        }

        _audioEngine.Start(mic?.Id, outDev?.Id, _defaultHeadphones?.Id);
    }

    private void ActivateVirtualMicInLinux()
    {
        try
        {
            var virtMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(_captureDevices);
            if (virtMic != null)
            {
                AudioDeviceManager.SetDefaultSource(virtMic.Id);
                _linuxMicRestoredOnExit = false;
                var capsSnapshot = _captureDevices.ToList();
                _ = Task.Run(() =>
                {
                    try { _appMicRouter.EnforceVirtualMicrophoneForAllApps(capsSnapshot, autoRouteStreams: true); } catch { }
                });
            }
        }
        catch { }
    }

    public void RestoreRealMicInLinuxSafe()
    {
        if (_linuxMicRestoredOnExit)
            return;
        _linuxMicRestoredOnExit = true;

        try
        {
            string? preferredReal = _settings.LastRealMicDeviceId ?? _settings.PreferredInputDeviceId;
            var captures = AudioDeviceManager.GetCaptureDevices();
            var realMic = AudioDeviceManager.SelectBestInputMicrophone(captures, preferredReal);
            if (realMic != null)
                _appMicRouter.RestoreAllStreamsToRealMic(realMic.Id);

            AudioDeviceManager.TeardownVirtualMicrophone(preferredReal);
        }
        catch { }
    }

    private async Task RunContinuousAudioRoutingWatchdogAsync(CancellationToken ct)
    {
        int tickIndex = 0;
        while (!ct.IsCancellationRequested && !_forceExit && !_isCleanedUp)
        {
            int delayMs = tickIndex++ < 2 ? 1500 : 2800;
            try { await Task.Delay(delayMs, ct); }
            catch (OperationCanceledException) { return; }

            if (ct.IsCancellationRequested || _forceExit || _isCleanedUp || _isInstallingLinuxDeps)
                continue;

            if (Interlocked.CompareExchange(ref _watchdogBusyFlag, 1, 0) != 0)
                continue;

            try
            {
                bool autoSwitch = _settings.AutoSwitchWindowsMic && !_manualRealMicOverride && !_linuxMicRestoredOnExit;
                bool nonCable = _userSelectedNonCableOutput;
                string? prefIn = _settings.PreferredInputDeviceId ?? _settings.LastRealMicDeviceId;

                await Task.Run(async () =>
                {
                    var caps = AudioDeviceManager.GetCaptureDevices();
                    var rends = AudioDeviceManager.GetRenderDevices();

                    if (!nonCable && !rends.Any(d => d.IsVirtualCable) && AudioDeviceManager.IsPactlAvailable())
                    {
                        AudioDeviceManager.EnsureVirtualMicrophoneCreated(out _);
                        caps = AudioDeviceManager.GetCaptureDevices();
                        rends = AudioDeviceManager.GetRenderDevices();
                    }

                    var desiredMic = AudioDeviceManager.SelectBestInputMicrophone(caps, prefIn);
                    var desiredVirt = AudioDeviceManager.SelectBestVirtualCableOutput(rends, null);
                    bool healthy = _audioEngine.IsStreamHealthyAndDelivering(!nonCable && desiredVirt != null);
                    bool inChanged = desiredMic != null && desiredMic.Id != _audioEngine.CurrentInputDeviceId;

                    if ((!healthy && desiredMic != null) || inChanged)
                    {
                        await Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            if (!_forceExit && !_isCleanedUp)
                                PopulateDevicesAndStartEngine();
                        });
                    }

                    var virtMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(caps);
                    if (autoSwitch && !nonCable && virtMic != null)
                    {
                        if (!string.Equals(AudioDeviceManager.GetDefaultSourceName(), virtMic.Id, StringComparison.OrdinalIgnoreCase))
                            AudioDeviceManager.SetDefaultSource(virtMic.Id);

                        var report = _appMicRouter.EnforceVirtualMicrophoneForAllApps(caps, autoRouteStreams: true);
                        await Dispatcher.UIThread.InvokeAsync(() => ApplyAppRoutingReportOnUi(report));
                    }
                    else if (!nonCable && virtMic != null)
                    {
                        var report = _appMicRouter.EnforceVirtualMicrophoneForAllApps(caps, autoRouteStreams: false);
                        await Dispatcher.UIThread.InvokeAsync(() => ApplyAppRoutingReportOnUi(report));
                    }
                });
            }
            catch { }
            finally
            {
                Volatile.Write(ref _watchdogBusyFlag, 0);
            }
        }
    }

    private void ApplyAppRoutingReportOnUi(AppMicRoutingSnapshot report)
    {
        if (_settings.FilterEnabled && report.DirectRawBypassAppNames.Count > 0)
        {
            long now = Environment.TickCount64;
            var due = new List<string>();
            foreach (string app in report.DirectRawBypassAppNames)
            {
                if (!_notifiedDirectBypassAppTicks.TryGetValue(app, out long last) || now - last >= 45_000)
                {
                    _notifiedDirectBypassAppTicks[app] = now;
                    due.Add(app);
                }
            }
            if (due.Count > 0)
            {
                ShowCableWarningOsd(
                    LinuxLocText.GetDirectBypassWarn(string.Join(", ", due)),
                    Color.FromRgb(245, 158, 11));
            }
        }

        _latestAppRouting = report;
        UpdateCableBannerState(OutputCableCombo.SelectedItem as AudioDeviceInfo);
    }

    private void UpdateCableBannerState(AudioDeviceInfo? selectedOut)
    {
        bool hasAnyVirtual = _renderDevices.Any(d => d.IsVirtualCable);
        if (selectedOut is { IsVirtualCable: true } && !string.IsNullOrEmpty(selectedOut.Id))
        {
            if (_latestAppRouting.DirectRawBypassAppNames.Count > 0)
            {
                CableStatusCard.Background = new SolidColorBrush(Color.Parse("#292112"));
                CableStatusCard.BorderBrush = new SolidColorBrush(Color.Parse("#F59E0B"));
                CableStatusText.Text = LinuxLocText.GetDirectBypassWarn(string.Join(", ", _latestAppRouting.DirectRawBypassAppNames));
                OpenCableWizardBtn.Content = Loc.Get("cbl_guide");
            }
            else
            {
                CableStatusCard.Background = new SolidColorBrush(Color.Parse("#0F2922"));
                CableStatusCard.BorderBrush = new SolidColorBrush(Color.Parse("#10B981"));
                string okText = LinuxLocText.GetVirtualMicActive();
                CableStatusText.Text = _latestAppRouting.ActiveFilteredAppNames.Count > 0
                    ? Loc.Fmt("cbl_apps_ok", okText, string.Join(", ", _latestAppRouting.ActiveFilteredAppNames))
                    : okText;
                OpenCableWizardBtn.Content = Loc.Get("cbl_guide");
            }
        }
        else if (!string.IsNullOrEmpty(selectedOut?.Id) && selectedOut is { IsVirtualCable: false })
        {
            CableStatusCard.Background = new SolidColorBrush(Color.Parse("#2B1620"));
            CableStatusCard.BorderBrush = new SolidColorBrush(Color.Parse("#F43F5E"));
            CableStatusText.Text = LinuxLocText.GetSpeakerSelectedWarn();
            OpenCableWizardBtn.Content = Loc.Get("cbl_setup");
        }
        else if (hasAnyVirtual)
        {
            CableStatusCard.Background = new SolidColorBrush(Color.Parse("#292112"));
            CableStatusCard.BorderBrush = new SolidColorBrush(Color.Parse("#F59E0B"));
            CableStatusText.Text = LinuxLocText.GetPickVirtualMicWarn();
            OpenCableWizardBtn.Content = Loc.Get("cbl_help");
        }
        else
        {
            CableStatusCard.Background = new SolidColorBrush(Color.Parse("#1A1D36"));
            CableStatusCard.BorderBrush = new SolidColorBrush(Color.Parse("#6366F1"));
            CableStatusText.Text = LinuxLocText.GetVirtualMicMissing();
            OpenCableWizardBtn.Content = Loc.Get("cbl_setup");
        }
    }

    // --- UI Sync & 30-FPS Live Meters ---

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

    private void UpdateMasterPowerVisuals()
    {
        if (_settings.FilterEnabled)
        {
            PowerBd.Background = BrushPowerOnBg;
            PowerBd.BorderBrush = BrushEmerald;
            PowerDotWrap.Background = BrushEmerald;
            MasterTitleText.Text = Loc.Get("pwr_on_title");
            MasterSubText.Text = _enrollment.IsEnrolled ? Loc.Get("pwr_on_sub") : Loc.Get("pwr_need_prof");
        }
        else
        {
            PowerBd.Background = BrushPowerOffBg;
            PowerBd.BorderBrush = BrushSlateBorder;
            PowerDotWrap.Background = BrushSlateBorder;
            MasterTitleText.Text = Loc.Get("pwr_off_title");
            MasterSubText.Text = Loc.Get("pwr_off_sub");
        }
        (Application.Current as App)?.RefreshTrayState(_settings.FilterEnabled);
    }

    private string GetActiveVoicePresetDisplayName() => _settings.VoicePreset switch
    {
        VoiceChangerPreset.DeepToughGuy => VcTitle1.Text ?? "",
        VoiceChangerPreset.RadioHost => VcTitle2.Text ?? "",
        VoiceChangerPreset.DemonBoss => VcTitle3.Text ?? "",
        VoiceChangerPreset.Chipmunk => VcTitle4.Text ?? "",
        VoiceChangerPreset.HighAnime => VcTitle5.Text ?? "",
        VoiceChangerPreset.CyborgRobot => VcTitle6.Text ?? "",
        VoiceChangerPreset.SwatRadio => VcTitle7.Text ?? "",
        VoiceChangerPreset.VintagePhone => VcTitle8.Text ?? "",
        VoiceChangerPreset.Megaphone => VcTitle9.Text ?? "",
        VoiceChangerPreset.CaveGiant => VcTitle10.Text ?? "",
        VoiceChangerPreset.AlienUfo => VcTitle11.Text ?? "",
        VoiceChangerPreset.GhostHorror => VcTitle12.Text ?? "",
        _ => ""
    };

    private void UpdateVoiceChangerVisuals()
    {
        VcActivePillText.Text = Loc.Get("pill_on");
        VcActivePill.IsVisible = _settings.VoiceChangerEnabled;

        if (_settings.VoiceChangerEnabled)
        {
            VcPowerBd.Background = BrushVcOnBg;
            VcPowerBd.BorderBrush = BrushVcOnBorder;
            VcMasterTitle.Text = Loc.Fmt("vc_on_title", GetActiveVoicePresetDisplayName());
            VcMasterSub.Text = Loc.Get("vc_on_sub");
        }
        else
        {
            VcPowerBd.Background = BrushVcOffBg;
            VcPowerBd.BorderBrush = BrushSlateBorder;
            VcMasterTitle.Text = Loc.Get("vc_off_title");
            VcMasterSub.Text = Loc.Get("vc_off_sub");
        }
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized || !IsVisible)
            return;

        var tel = _audioEngine.Processor.Telemetry;
        PerfBadgeText.Text = $"{Loc.Get("cpu_lbl")}: {tel.CpuUsagePercent:F1}%  •  {Loc.Get("lat_lbl")}: ~{tel.LatencyMs:F0} {Loc.Get("ms_lbl")}";

        static double DbToFraction(float db) => Math.Clamp((db + 65.0) / 65.0, 0.0, 1.0);

        double inW = InputMeterTrack.Bounds.Width;
        if (inW > 10) InputMeterFill.Width = inW * DbToFraction(tel.InputDb);

        double supW = SuppressedMeterTrack.Bounds.Width;
        if (supW > 10)
        {
            SuppressedMeterFill.Width = supW * DbToFraction(tel.SuppressedOtherDb);
            double peakLeft = Math.Clamp(supW * DbToFraction(tel.SuppressedPeakDb) - 1.0, 0, supW - 3);
            SuppressedPeakMarker.Margin = new Thickness(peakLeft, 0, 0, 0);
        }

        double outW = OutputMeterTrack.Bounds.Width;
        if (outW > 10) OutputMeterFill.Width = outW * DbToFraction(tel.OutputDb);

        InputDbText.Text = $"{(int)MathF.Round(tel.InputDb)} dB";
        OutputDbText.Text = tel.OutputDb <= -64f ? "-∞" : $"{(int)MathF.Round(tel.OutputDb)} dB";

        string engineLabel = tel.IsNeuralTseActive
            ? (tel.IsRnNoiseActive ? "AI TSE + RNNoise" : "AI TSE: ON")
            : (_enrollment.IsEnrolled ? Loc.Get("ai_paused") : Loc.Get("no_profile"));
        string sign = tel.AgcGainDb >= 0 ? "+" : "";
        AiAgcBadgeText.Text = $"{engineLabel}  •  AGC: {sign}{tel.AgcGainDb:F1} dB";

        SuppressedStatusText.Text = tel.IsOtherVoiceSuppressed
            ? Loc.Fmt("sup_active", tel.SuppressionReductionDb, tel.SuppressedOtherDb)
            : (tel.SuppressedOtherDb > -52f ? Loc.Fmt("sup_amb", tel.SuppressedOtherDb) : Loc.Get("sup_clean"));

        if (!string.IsNullOrEmpty(_audioEngine.ActiveError))
        {
            LiveStateDot.Fill = BrushRose;
            LiveStateText.Text = _audioEngine.ActiveError;
        }
        else if (!_settings.FilterEnabled)
        {
            LiveStateDot.Fill = BrushSlate;
            LiveStateText.Text = Loc.Get("st_paused");
        }
        else if (!_enrollment.IsEnrolled)
        {
            LiveStateDot.Fill = BrushAmber;
            LiveStateText.Text = Loc.Get("st_need_enr");
        }
        else if (tel.IsUserSpeaking)
        {
            LiveStateDot.Fill = BrushEmerald;
            LiveStateText.Text = Loc.Get("st_speaking");
        }
        else if (tel.IsOtherVoiceSuppressed)
        {
            LiveStateDot.Fill = BrushSky;
            LiveStateText.Text = Loc.Get("st_suppressed");
        }
        else
        {
            LiveStateDot.Fill = BrushStandby;
            LiveStateText.Text = Loc.Get("st_standby");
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
            int remSec = Math.Max(1, (int)Math.Ceiling((1f - progress) * 10f));
            RecordAbBtnText.Text = StripLeadingIcon(Loc.Fmt("rec_progress", remSec, progress * 100f));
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

    // --- Window Lifecycle & Custom Borderless Window Chrome ---

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == WindowStateProperty)
        {
            bool isMax = WindowState == WindowState.Maximized;
            RootWindowBorder.BorderThickness = isMax
                ? new Thickness(0)
                : new Thickness(1.2);
            MaxRestoreBox.Width = isMax ? 9 : 10;
            MaxRestoreBox.Height = isMax ? 9 : 10;
        }
    }

    private void HeaderCaptionBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        if (e.Source is Visual v)
        {
            Visual? cur = v;
            while (cur != null && cur != HeaderCaptionBar)
            {
                if (cur is Button)
                    return;
                cur = cur.GetVisualParent();
            }
        }

        if (e.ClickCount == 2)
        {
            MaxRestoreButton_Click(sender, e);
            return;
        }

        BeginMoveDrag(e);
    }

    private void ResizeGrip_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (WindowState != WindowState.Normal || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        if (sender is Control { Tag: string edgeName } && Enum.TryParse<WindowEdge>(edgeName, out var edge))
        {
            BeginResizeDrag(edge, e);
        }
    }

    private void MinimizeButton_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaxRestoreButton_Click(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseButton_Click(object? sender, RoutedEventArgs e)
    {
        if (_settings.MinimizeToTrayOnClose)
            HideToSystemTray();
        else
            ExitApplication();
    }

    private void HideToTrayButton_Click(object? sender, RoutedEventArgs e) => HideToSystemTray();
    private void FullExitButton_Click(object? sender, RoutedEventArgs e) => ExitApplication();

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!_forceExit && _settings.MinimizeToTrayOnClose)
        {
            e.Cancel = true;
            HideToSystemTray();
            return;
        }
        CleanupResourcesBeforeExit();
        base.OnClosing(e);
        Dispatcher.UIThread.Post(() =>
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                desktop.Shutdown(0);
        });
    }

    private void HideToSystemTray()
    {
        _uiTimer.Stop();
        ShowInTaskbar = false;
        Hide();
    }

    private void CleanupResourcesBeforeExit()
    {
        if (_isCleanedUp) return;
        _isCleanedUp = true;

        _uiTimer.Stop();
        try { _lifecycleCts.Cancel(); } catch { }
        SaveConfiguration();
        _hotkeyManager.Dispose();
        _osdWindow?.DisposeClose();
        _audioEngine.Dispose();
        RestoreRealMicInLinuxSafe();
        (Application.Current as App)?.DisposeTray();
    }

    private void ExitApplication()
    {
        _forceExit = true;
        CleanupResourcesBeforeExit();
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown(0);
        else
            Environment.Exit(0);
    }

    // --- Interactive Controls ---

    private void MasterToggleButton_Click(object? sender, RoutedEventArgs e) => ToggleMasterFilter();

    private void ToggleMasterFilter()
    {
        _settings.FilterEnabled = !_settings.FilterEnabled;
        _audioEngine.Processor.UpdateSettings(_settings);
        UpdateMasterPowerVisuals();
        SaveConfiguration();
    }

    private void RefreshDevicesButton_Click(object? sender, RoutedEventArgs e)
    {
        AudioDeviceManager.EnsureVirtualMicrophoneCreated(out _);
        PopulateDevicesAndStartEngine();
    }

    private void InputMicCombo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (InputMicCombo.SelectedItem is AudioDeviceInfo { IsVirtualCable: false } mic)
            _settings.LastRealMicDeviceId = mic.Id;
        RestartAudioStream(persistUserChoice: true);
        SaveConfiguration();
    }

    private void OutputCableCombo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents) return;
        var selected = OutputCableCombo.SelectedItem as AudioDeviceInfo;
        _userSelectedNonCableOutput = selected is { IsVirtualCable: false };
        UpdateCableBannerState(selected);
        RestartAudioStream(persistUserChoice: true);
        SaveConfiguration();

        if (_userSelectedNonCableOutput && _settings.FilterEnabled)
        {
            ShowCableWarningOsd(LinuxLocText.GetNoVirtualMicOsdWarning(), Color.FromRgb(245, 158, 11));
        }
    }

    private void PresetRadio_Click(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (PresetMaxRadio.IsChecked == true) _settings.ApplyPreset(FilterPreset.MaxIsolation);
        else if (PresetBalancedRadio.IsChecked == true) _settings.ApplyPreset(FilterPreset.Balanced);
        else if (PresetSoftRadio.IsChecked == true) _settings.ApplyPreset(FilterPreset.SoftStudio);

        _audioEngine.Processor.UpdateSettings(_settings);
        SyncUiFromSettings();
        SaveConfiguration();
    }

    private void MicTypeRadio_Click(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || sender is not RadioButton rb || rb.Tag is not string tagStr) return;
        if (Enum.TryParse<MicrophoneType>(tagStr, out var micType))
        {
            _settings.MicType = micType;
            _audioEngine.Processor.UpdateSettings(_settings);
            UpdateMicTypeExplanation();
            SaveConfiguration();
        }
    }

    private void AnySlider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (_suppressUiEvents) return;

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

    private void AnyToggle_Changed(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.StudioTonePolish = StudioToneCheck.IsChecked == true;
        _audioEngine.Processor.UpdateSettings(_settings);
        SaveConfiguration();
    }

    private void CloseToTrayCheck_Click(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.MinimizeToTrayOnClose = CloseToTrayCheck.IsChecked == true;
        SaveConfiguration();
    }

    private void TabIsoBtn_Click(object? sender, RoutedEventArgs e)
    {
        IsolationTabGrid.IsVisible = true;
        VoiceChangerTabGrid.IsVisible = false;
        TabIsolationRadio.IsChecked = true;
        TabVoiceChangerRadio.IsChecked = false;
    }

    private void TabVcBtn_Click(object? sender, RoutedEventArgs e)
    {
        IsolationTabGrid.IsVisible = false;
        VoiceChangerTabGrid.IsVisible = true;
        TabIsolationRadio.IsChecked = false;
        TabVoiceChangerRadio.IsChecked = true;
    }

    private void VcMasterToggleBtn_Click(object? sender, RoutedEventArgs e) => ToggleVoiceChangerMaster();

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

    private void VcPresetRadio_Click(object? sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || sender is not RadioButton rb || rb.Tag is not string tagStr) return;
        if (Enum.TryParse<VoiceChangerPreset>(tagStr, out var preset))
        {
            _settings.VoiceChangerEnabled = true;
            _settings.ApplyVoiceChangerPreset(preset);
            _audioEngine.Processor.UpdateSettings(_settings);
            SyncUiFromSettings();
            SaveConfiguration();
        }
    }

    private void ResetVoiceChangerBtn_Click(object? sender, RoutedEventArgs e)
    {
        _settings.VoiceChangerEnabled = false;
        _audioEngine.Processor.UpdateSettings(_settings);
        SyncUiFromSettings();
        SaveConfiguration();
    }

    // --- Enrollment, A/B Test & Modals ---

    private void ShowDarkDialog(string title, string body, string primaryText, Action? onPrimary = null, string? secondaryText = null)
    {
        DarkDialogTitle.Text = title;
        DarkDialogBody.Text = body;
        DarkDialogPrimaryBtn.Content = primaryText;
        _darkDialogPrimaryAction = onPrimary;

        if (!string.IsNullOrEmpty(secondaryText))
        {
            DarkDialogSecondaryBtn.Content = secondaryText;
            DarkDialogSecondaryBtn.IsVisible = true;
        }
        else
        {
            DarkDialogSecondaryBtn.IsVisible = false;
        }
        DarkDialogModal.IsVisible = true;
    }

    private void DarkDialogPrimaryBtn_Click(object? sender, RoutedEventArgs e)
    {
        DarkDialogModal.IsVisible = false;
        var act = _darkDialogPrimaryAction;
        _darkDialogPrimaryAction = null;
        act?.Invoke();
    }

    private void DarkDialogSecondaryBtn_Click(object? sender, RoutedEventArgs e)
    {
        DarkDialogModal.IsVisible = false;
        _darkDialogPrimaryAction = null;
    }

    private void StartVoiceEnrollmentBtn_Click(object? sender, RoutedEventArgs e)
    {
        EnrollProgressBar.Value = 0;
        EnrollPercentLabel.Text = "0%";
        EnrollmentModal.IsVisible = true;
        _audioEngine.Processor.StartVoiceEnrollmentRecording(12f);
    }

    private void CancelEnrollmentBtn_Click(object? sender, RoutedEventArgs e)
    {
        _audioEngine.Processor.CancelEnrollmentRecording();
        EnrollmentModal.IsVisible = false;
    }

    private void CompleteVoiceEnrollment()
    {
        var (ok, msg, updatedEnrollment) = _audioEngine.Processor.FinishVoiceEnrollment();
        EnrollmentModal.IsVisible = false;
        if (ok)
        {
            _enrollment = updatedEnrollment;
            RefreshEnrollmentSummary();
            UpdateMasterPowerVisuals();
            SaveConfiguration();
        }
        ShowDarkDialog(ok ? Loc.Get("dlg_prof_created") : Loc.Get("dlg_rec_incomplete"), msg, "OK");
    }

    private void ResetEnrollmentBtn_Click(object? sender, RoutedEventArgs e)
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

    private void MonitorToggleBtn_Click(object? sender, RoutedEventArgs e)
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
            MonitorToggleBtn.BorderBrush = BrushEmerald;
            VcMonitorBtnText.Text = onTxt;
            VcMonitorBtn.BorderBrush = BrushEmerald;
            AbStatusText.Text = Loc.Get("mon_active");
        }
        else
        {
            string offTxt = StripLeadingIcon(Loc.Get("mon_off"));
            MonitorToggleBtnText.Text = offTxt;
            MonitorToggleBtn.BorderBrush = BrushSlateBorder;
            VcMonitorBtnText.Text = offTxt;
            VcMonitorBtn.BorderBrush = BrushSlateBorder;
            AbStatusText.Text = "";
        }
    }

    private void RecordAbBtn_Click(object? sender, RoutedEventArgs e)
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

    private void PlayRawBtn_Click(object? sender, RoutedEventArgs e)
    {
        var (raw, _) = _audioEngine.Processor.GetAbTestBuffers();
        if (raw == null) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        AbStatusText.Text = PlayRawBtnText.Text ?? "";
        _audioEngine.PlayClipToMonitor(raw);
    }

    private void PlayCleanBtn_Click(object? sender, RoutedEventArgs e)
    {
        var (_, clean) = _audioEngine.Processor.GetAbTestBuffers();
        if (clean == null) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        AbStatusText.Text = PlayCleanBtnText.Text ?? "";
        _audioEngine.PlayClipToMonitor(clean);
    }

    // --- Linux Dependency Checker & Virtual Microphone Wizard ---

    private void OpenCableWizardBtn_Click(object? sender, RoutedEventArgs e) => OpenCableModalAndRefreshStatus();

    private void OpenCableModalAndRefreshStatus()
    {
        var health = LinuxDependencyChecker.CheckSystemHealth();
        bool hasVirt = _renderDevices.Any(d => d.IsVirtualCable);
        bool allGood = health.AllCoreAudioReady && !health.HasMissingPackages && hasVirt;

        VbInstallBox.BorderBrush = allGood ? BrushEmerald : new SolidColorBrush(Color.FromRgb(79, 70, 229));
        VbStepHeaderText.Text = $"{health.DistroPrettyName} — PipeWire / PulseAudio";

        if (allGood)
        {
            VbInstallStatusText.Text = Loc.Pick(
                "✓ Все системные компоненты Linux установлены, виртуальный микрофон «SoloVoice AI Microphone» активен.",
                "✓ All Linux system components are installed and 'SoloVoice AI Microphone' is active.");
        }
        else if (health.HasMissingPackages)
        {
            string pkgs = string.Join(", ", health.MissingOfficialPackages);
            VbInstallStatusText.Text = Loc.Pick(
                $"⚠ Отсутствуют системные компоненты ({pkgs}). Нажмите кнопку ниже, чтобы автоматически скачать и установить их из официального репозитория.",
                $"⚠ Missing Linux components ({pkgs}). Click below to automatically download and install them from official repositories.");
        }
        else
        {
            VbInstallStatusText.Text = Loc.Pick(
                "Нажмите кнопку ниже для создания и активации виртуального микрофона «SoloVoice AI Microphone».",
                "Click below to create and activate the 'SoloVoice AI Microphone' virtual device.");
        }

        CableModal.IsVisible = true;
    }

    private void CloseCableModalBtn_Click(object? sender, RoutedEventArgs e)
    {
        if (_renderDevices.Any(d => d.IsVirtualCable))
        {
            _settings.HasCompletedSetupGuide = true;
            SaveConfiguration();
        }
        CableModal.IsVisible = false;
    }

    private async void AutoInstallLinuxDepsBtn_Click(object? sender, RoutedEventArgs e) =>
        await StartAutomaticLinuxDepsInstallationAsync();

    private async Task StartAutomaticLinuxDepsInstallationAsync()
    {
        if (_isInstallingLinuxDeps) return;
        _isInstallingLinuxDeps = true;
        AutoInstallVbBtn.IsEnabled = false;
        VbInstallProgressBar.IsVisible = true;
        try
        {
            var progress = new Progress<string>(msg => VbInstallStatusText.Text = msg);
            var (_, resultMsg) = await LinuxDependencyChecker.InstallMissingAndConfigureVirtualMicAsync(progress);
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
            VbInstallProgressBar.IsVisible = false;
            AutoInstallVbBtn.IsEnabled = true;
            _isInstallingLinuxDeps = false;
        }
    }

    private void ApplyLinuxDefaultsBtn_Click(object? sender, RoutedEventArgs e)
    {
        _manualRealMicOverride = false;
        AudioDeviceManager.EnsureVirtualMicrophoneCreated(out _);
        PopulateDevicesAndStartEngine();
        ActivateVirtualMicInLinux();
        VbInstallStatusText.Text = LinuxLocText.GetAudioConfiguredOk();
    }

    private void RestoreRealMicDefaultBtn_Click(object? sender, RoutedEventArgs e)
    {
        _manualRealMicOverride = true;
        var realMic = AudioDeviceManager.SelectBestInputMicrophone(_captureDevices, _settings.LastRealMicDeviceId ?? _settings.PreferredInputDeviceId);
        if (realMic != null)
        {
            AudioDeviceManager.SetDefaultSource(realMic.Id);
            _appMicRouter.RestoreAllStreamsToRealMic(realMic.Id);
        }
        VbInstallStatusText.Text = LinuxLocText.GetRealMicRestoredOk();
    }

    private void OpenLinuxSoundBtn_Click(object? sender, RoutedEventArgs e) => LinuxDependencyChecker.OpenLinuxSoundSettings();

    // --- GitHub Auto-Updater ---

    private async void CheckUpdatesNowBtn_Click(object? sender, RoutedEventArgs e)
    {
        CheckUpdatesNowBtn.IsEnabled = false;
        SettingsUpdateStatusText.Text = Loc.Get("set_upd_checking");

        var upd = await GitHubAutoUpdater.CheckForUpdateAsync();
        CheckUpdatesNowBtn.IsEnabled = true;

        if (upd != null)
        {
            SettingsModal.IsVisible = false;
            _pendingUpdateInfo = upd;
            _userPostponedAutoUpdate = false;
            await HandleDiscoveredUpdateAsync(upd);
        }
        else
        {
            SettingsUpdateStatusText.Text = Loc.Fmt("set_upd_latest", GitHubAutoUpdater.CurrentDisplayVersion);
        }
    }

    private async Task CheckGitHubUpdateOnStartupAsync()
    {
        var upd = await GitHubAutoUpdater.CheckForUpdateAsync();
        if (upd != null)
        {
            _pendingUpdateInfo = upd;
            await HandleDiscoveredUpdateAsync(upd);
        }
    }

    private void PopulateUpdateChangelogUi(GitHubUpdateInfo update)
    {
        string notes = GitHubAutoUpdater.FormatReleaseNotesForUi(update.RawReleaseNotes, Loc.CurrentCode);
        if (!string.IsNullOrWhiteSpace(notes))
        {
            AutoUpdateChangelogHeader.Text = StripLeadingIcon(Loc.Fmt("upd_notes_hdr", update.DisplayVersion));
            AutoUpdateChangelogText.Text = notes;
            AutoUpdateChangelogBox.IsVisible = true;
        }
        else
        {
            AutoUpdateChangelogText.Text = "";
            AutoUpdateChangelogBox.IsVisible = false;
        }
    }

    private async Task HandleDiscoveredUpdateAsync(GitHubUpdateInfo update)
    {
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
            AutoUpdateProgressPanel.IsVisible = false;
            UpdateNowBtn.IsVisible = true;

            if (IsVisible && !CableModal.IsVisible)
            {
                AutoUpdateModal.IsVisible = true;
            }
            else
            {
                _userPostponedAutoUpdate = true;
                HeaderUpdateBtnText.Text = StripLeadingIcon(Loc.Fmt("hdr_btn_upd", update.DisplayVersion));
                HeaderUpdateBtn.IsVisible = true;
            }
        }
    }

    private async void UpdateNowBtn_Click(object? sender, RoutedEventArgs e)
    {
        if (_pendingUpdateInfo == null) return;
        if (!string.IsNullOrEmpty(_downloadedUpdatePkgPath))
        {
            await ApplyDownloadedUpdateAndExitAsync(_downloadedUpdatePkgPath);
            return;
        }
        await StartUpdateDownloadAndInstallAsync(_pendingUpdateInfo);
    }

    private async Task StartUpdateDownloadAndInstallAsync(GitHubUpdateInfo update)
    {
        if (_isDownloadingUpdate) return;
        _isDownloadingUpdate = true;
        _userPostponedAutoUpdate = false;

        AutoUpdateTitle.Text = StripLeadingIcon(Loc.Fmt("upd_dl_title", update.DisplayVersion));
        AutoUpdateDesc.Text = Loc.Get("upd_dl_desc");
        PopulateUpdateChangelogUi(update);

        UpdateNowBtn.IsVisible = false;
        AutoUpdateProgressPanel.IsVisible = true;
        AutoUpdateStatusText.Text = Loc.Get("upd_conn");
        AutoUpdatePercentText.Text = "0%";
        AutoUpdateProgressBar.Value = 0;

        if (IsVisible && !CableModal.IsVisible)
            AutoUpdateModal.IsVisible = true;
        else
            HeaderUpdateBtn.IsVisible = true;

        var progress = new Progress<(int Percent, double DownloadedMb, double TotalMb)>(p =>
        {
            AutoUpdateProgressBar.Value = p.Percent;
            AutoUpdatePercentText.Text = $"{p.Percent}%";
            AutoUpdateStatusText.Text = Loc.Fmt("upd_dl_prog", p.DownloadedMb, p.TotalMb);
        });

        try
        {
            string? pkg = await GitHubAutoUpdater.DownloadInstallerAsync(update, progress);
            if (string.IsNullOrEmpty(pkg))
            {
                AutoUpdateModal.IsVisible = false;
                HeaderUpdateBtn.IsVisible = false;
                return;
            }

            _downloadedUpdatePkgPath = pkg;
            if (_userPostponedAutoUpdate)
            {
                HeaderUpdateBtnText.Text = StripLeadingIcon(Loc.Fmt("hdr_btn_inst", update.DisplayVersion));
                HeaderUpdateBtn.IsVisible = true;
                return;
            }

            AutoUpdateStatusText.Text = Loc.Get("upd_done_inst");
            AutoUpdatePercentText.Text = "100%";
            AutoUpdateProgressBar.Value = 100;
            PostponeAutoUpdateBtn.IsEnabled = false;
            await Task.Delay(350);
            await ApplyDownloadedUpdateAndExitAsync(pkg);
        }
        catch
        {
            AutoUpdateModal.IsVisible = false;
        }
        finally
        {
            _isDownloadingUpdate = false;
        }
    }

    private void PostponeAutoUpdateBtn_Click(object? sender, RoutedEventArgs e)
    {
        _userPostponedAutoUpdate = true;
        AutoUpdateModal.IsVisible = false;
        if (_pendingUpdateInfo != null)
        {
            HeaderUpdateBtnText.Text = StripLeadingIcon(_downloadedUpdatePkgPath != null
                ? Loc.Fmt("hdr_btn_inst", _pendingUpdateInfo.DisplayVersion)
                : Loc.Fmt("hdr_btn_upd", _pendingUpdateInfo.DisplayVersion));
            HeaderUpdateBtn.IsVisible = true;
        }
    }

    private async void HeaderUpdateBtn_Click(object? sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_downloadedUpdatePkgPath))
        {
            await ApplyDownloadedUpdateAndExitAsync(_downloadedUpdatePkgPath);
        }
        else if (_pendingUpdateInfo != null)
        {
            _userPostponedAutoUpdate = false;
            if (_isDownloadingUpdate)
                AutoUpdateModal.IsVisible = true;
            else
                await StartUpdateDownloadAndInstallAsync(_pendingUpdateInfo);
        }
    }

    private async Task ApplyDownloadedUpdateAndExitAsync(string pkgPath)
    {
        if (_isApplyingUpdate)
            return;

        _isApplyingUpdate = true;
        bool relaunchInTray = !IsVisible;

        try
        {
            if (IsVisible && !CableModal.IsVisible)
            {
                UpdateNowBtn.IsVisible = false;
                AutoUpdateProgressPanel.IsVisible = true;
                AutoUpdateStatusText.Text = Loc.Get("upd_done_inst");
                AutoUpdatePercentText.Text = "100%";
                AutoUpdateProgressBar.Value = 100;
                PostponeAutoUpdateBtn.IsEnabled = false;
                AutoUpdateModal.IsVisible = true;
            }

            // Stay alive while Polkit (`pkexec`) shows the Ubuntu/Linux password dialog and installs the package!
            // Exiting before `pkexec` completes would trigger Polkit's dead-parent SIGTERM and close the password prompt.
            var (installed, _, relaunchExe) = await GitHubAutoUpdater.InstallPackageInPlaceAsync(pkgPath);
            if (installed)
            {
                try { if (File.Exists(pkgPath)) File.Delete(pkgPath); } catch { }

                // Release audio/hotkeys/tray AND single-instance Unix socket BEFORE spawning the updated v1.0.19 process
                CleanupResourcesBeforeExit();
                Program.ReleaseIpcSocketForRelaunch();
                GitHubAutoUpdater.RelaunchUpdatedApplication(relaunchExe, relaunchInTray);
                ExitApplication();
                return;
            }

            // User cancelled password dialog or install failed — keep SoloVoice AI running with 1-click retry button in header
            AutoUpdateModal.IsVisible = false;
            PostponeAutoUpdateBtn.IsEnabled = true;
            _userPostponedAutoUpdate = true;
            if (_pendingUpdateInfo != null)
            {
                HeaderUpdateBtnText.Text = StripLeadingIcon(Loc.Fmt("hdr_btn_inst", _pendingUpdateInfo.DisplayVersion));
                HeaderUpdateBtn.IsVisible = true;
            }
        }
        finally
        {
            _isApplyingUpdate = false;
        }
    }
}
