using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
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
    private Action? _darkDialogPrimaryAction;

    public MainWindow()
    {
        InitializeComponent();

        try { Icon = TrayIconBuilder.CreateWindowIcon(); } catch { }

        LoadSavedConfiguration();
        SetupSystemTray();
        ApplyLanguageStrings();
        PopulateDevicesAndStartEngine();

        _uiTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _uiTimer.Tick += UiTimer_Tick;
        _uiTimer.Start();
    }

    private void LoadSavedConfiguration()
    {
        var saved = AppStorage.Load();
        _settings = saved.Settings;
        _enrollment = saved.Enrollment;

        // Refresh active preset parameters to ensure latest natural TSE tuning is applied
        if (_settings.ActivePreset != FilterPreset.Custom)
        {
            _settings.ApplyPreset(_settings.ActivePreset);
        }

        Loc.SetLanguage(_settings.Language);
        _settings.Language = Loc.CurrentCode;

        _audioEngine.Processor.SetEnrollment(_enrollment);
        _audioEngine.Processor.UpdateSettings(_settings);

        SyncUiFromSettings();
        RefreshEnrollmentSummary();
    }

    private void SaveConfiguration()
    {
        AppStorage.Save(_settings, _enrollment);
    }

    private void LangSwitchBtn_Click(object sender, RoutedEventArgs e)
    {
        string next = Loc.IsEn ? "ru" : "en";
        Loc.SetLanguage(next);
        _settings.Language = Loc.CurrentCode;
        ApplyLanguageStrings();
        PopulateDevicesAndStartEngine();
        SaveConfiguration();
    }

    private void ApplyLanguageStrings()
    {
        LangSwitchText.Text = Loc.IsEn ? "EN" : "RU";
        Title = Loc.Pick("SoloVoice AI — Изоляция голоса", "SoloVoice AI — Voice Isolation");
        HeaderSubtitleText.Text = Loc.Pick("ИИ-изоляция голоса в реальном времени", "Real-Time AI Voice Isolation");
        TrayBtnText.Text = Loc.Pick("▾ В трей", "▾ Tray");
        ExitBtnText.Text = Loc.Pick("⏻ Выход", "⏻ Exit");

        LblMeterInput.Text = Loc.Pick("Входной сигнал микрофона", "Microphone Input");
        LblMeterSuppressed.Text = Loc.Pick("Подавляемый фоновый шум и речь", "Suppressed Background & Speech");
        LblMeterOutput.Text = Loc.Pick("Выходной сигнал (очищенный голос)", "Processed Output (Clean Voice)");

        TabIsolationRadio.Content = Loc.Pick("🧠 Изоляция голоса", "🧠 Voice Isolation");
        TabVoiceChangerRadio.Content = Loc.Pick("🎭 Модулятор голоса", "🎭 Voice Changer");

        LblCardDevices.Text = Loc.Pick("Аудиоустройства", "Audio Devices");
        RefreshDevicesBtn.Content = Loc.Pick("↻ Обновить", "↻ Refresh");
        LblInputMic.Text = Loc.Pick("Входное устройство (микрофон):", "Input Device (Microphone):");
        LblOutputCable.Text = Loc.Pick("Виртуальный аудиовыход:", "Virtual Audio Output:");

        LblCardProfile.Text = Loc.Pick("Голосовой профиль", "Voice Profile");
        ResetProfileBtn.Content = Loc.Pick("Сбросить", "Reset");

        LblCardTest.Text = Loc.Pick("Проверка микрофона (10 сек)", "Microphone Test (10s)");
        LblTestDesc.Text = Loc.Pick(
            "Запишите 10 секунд речи, чтобы сравнить необработанный звук («Оригинал») и очищенный («С обработкой») или послушать себя в реальном времени.",
            "Record 10 seconds of speech to compare raw ('Original') vs. isolated ('Processed') audio, or monitor your voice live.");
        RecordAbBtn.Content = Loc.Pick("🔴 Записать тест (10 сек)", "🔴 Record Test (10s)");
        PlayRawBtn.Content = Loc.Pick("▶ Оригинал", "▶ Original");
        PlayCleanBtn.Content = Loc.Pick("▶ С обработкой", "▶ Processed");

        LblRightHeader.Text = Loc.Pick("Параметры обработки голоса", "Voice Processing Settings");
        LblPresetMaxTitle.Text = Loc.Pick("Максимум", "Maximum");
        LblPresetMaxSub.Text = Loc.Pick("Шумное окружение", "Noisy environment");
        PresetMaxRadio.ToolTip = Loc.Pick(
            "Максимальное отделение вашего голоса от громких разговоров рядом, телевизора и бытового шума.",
            "Maximum separation of your voice from nearby conversations, TV audio, and loud room noise.");

        LblPresetBalTitle.Text = Loc.Pick("Сбалансированный", "Balanced");
        LblPresetBalSub.Text = Loc.Pick("Повседневное общение", "Everyday calls");
        PresetBalancedRadio.ToolTip = Loc.Pick(
            "Универсальный баланс между подавлением фоновых звуков и естественностью тембра для Discord, игр и звонков.",
            "Balanced suppression of background noise and natural vocal warmth for Discord, gaming, and calls.");

        LblPresetSoftTitle.Text = Loc.Pick("Мягкий", "Gentle");
        LblPresetSoftSub.Text = Loc.Pick("Тихое помещение", "Quiet room");
        PresetSoftRadio.ToolTip = Loc.Pick(
            "Деликатная очистка лёгкого гула ПК и комнаты с сохранением максимума живых обертонов.",
            "Gentle cleanup of light PC fan and room hum while preserving maximum natural room air.");

        LblSliderTse.Text = Loc.Pick("Изоляция целевого голоса (AI TSE)", "Target Voice Isolation (AI TSE)");
        LblSliderTseDesc.Text = Loc.Pick(
            "Отделяет именно ваш голос (по записанному образцу) от чужих разговоров и фонового шума. Чем выше %, тем сильнее глушатся посторонние голоса и громкий фон; на меньших значениях остаётся больше естественной акустики комнаты.",
            "Separates your enrolled voice from other people talking and room noise. Higher % suppresses background chatter and loud noise more strongly; lower % keeps more natural room acoustics.");

        LblSliderAgc.Text = Loc.Pick("Выравнивание громкости (Auto Gain)", "Volume Leveling (Auto Gain)");
        LblSliderAgcDesc.Text = Loc.Pick(
            "Автоматически удерживает речь на ровной комфортной громкости: плавно подтягивает тихие фразы (если вы отодвинулись от микрофона) и мягко сдерживает резкие вскрики без перегруза. В паузах усиление замораживается и не вытягивает шум.",
            "Automatically keeps your speech at a steady comfortable volume: gently boosts quiet speech (when leaning back) and tames sudden loud shouts without clipping. Freezes gain during silence so background noise is never boosted.");

        StudioToneCheck.Content = Loc.Pick(
            "Выравнивание голоса и тембра (Студийный EQ и де-эссер)",
            "Voice & Tone Leveling (Studio EQ & Soft De-Esser)");
        LblStudioToneDesc.Text = Loc.Pick(
            "Выравнивает звучание и частотный баланс самого голоса: добавляет естественную плотность и чёткость дикции, сглаживает перепады между слогами и мягко убирает резкие свистящие звуки («с», «ц», «ш»).",
            "Balances the tonal quality and dynamics of your voice: adds natural chest warmth and speech clarity, evens out syllable transitions, and gently tames harsh sibilants ('s', 'sh', 'ch').");

        LblSliderSilence.Text = Loc.Pick("Приглушение пауз", "Idle Silence Cleanup");
        LblSliderSilenceDesc.Text = Loc.Pick(
            "Плавно убирает остаточный шорох, дыхание и тихий гул комнаты, когда вы молчите, не обрезая начала и окончания слов.",
            "Smoothly attenuates residual room hum, keyboard clicks, and breathing while you are silent without chopping word edges.");

        LblSliderGain.Text = Loc.Pick("Усиление (Gain)", "Output Gain");
        LblSliderGainDesc.Text = Loc.Pick(
            "Ручная подстройка итоговой громкости микрофона (в дБ), уходящей в Discord, игры и звонки после всей обработки.",
            "Manual adjustment of final microphone output volume (in dB) sent to Discord, games, and calls after processing.");

        CloseToTrayCheck.Content = Loc.Pick(
            "Сворачивать в область уведомлений при закрытии окна",
            "Minimize to system tray when closing the window");
        LblAutoSwitchNote.Text = Loc.Pick(
            "При закрытии на крестик программа продолжает работать в трее у часов. Виртуальный микрофон включается в Windows автоматически при запуске и возвращается на обычный при выходе.",
            "Closing the window keeps SoloVoice AI running in the system tray. Virtual microphone is set automatically while running and restored to your physical mic on exit.");

        // Voice Changer Tab
        LblVcPresetsHeader.Text = Loc.Pick("Выберите эффект модуляции:", "Select a voice effect:");
        VcTitle1.Text = Loc.Pick("🧔 Низкий баритон", "🧔 Deep Baritone");
        VcSub1.Text = Loc.Pick("Плотное низкое звучание", "Warm lower vocal register");
        VcTitle2.Text = Loc.Pick("👹 Тёмный бас", "👹 Dark Sub-Bass");
        VcSub2.Text = Loc.Pick("Сверхнизкий тон с суб-октавой", "Ultra-deep pitch with sub-octave");
        VcTitle3.Text = Loc.Pick("🐿 Гелий", "🐿 Helium");
        VcSub3.Text = Loc.Pick("Высокий тон (+7 полутонов)", "Shifted high register (+7 st)");
        VcTitle4.Text = Loc.Pick("🤖 Робот", "🤖 Robot");
        VcSub4.Text = Loc.Pick("Синтетическая модуляция", "Synthetic ring modulation");
        VcTitle5.Text = Loc.Pick("📻 Рация", "📻 Walkie-Talkie");
        VcSub5.Text = Loc.Pick("Полоса радиосвязи с перегрузом", "Narrowband radio transceiver");
        VcTitle6.Text = Loc.Pick("📢 Мегафон", "📢 Megaphone");
        VcSub6.Text = Loc.Pick("Громкоговоритель с откликом", "PA horn speaker with slapback");
        VcTitle7.Text = Loc.Pick("🗿 Большой зал", "🗿 Cavern Echo");
        VcSub7.Text = Loc.Pick("Низкий тембр и объёмное эхо", "Deep voice with spatial reverb");
        VcTitle8.Text = Loc.Pick("👽 Космос", "👽 Sci-Fi Modulator");
        VcSub8.Text = Loc.Pick("Частотное вибрато и задержка", "Pitch vibrato and space delay");

        LblVcCustomHeader.Text = Loc.Pick("Ручная настройка эффекта", "Custom Effect Controls");
        LblVcCustomSub.Text = Loc.Pick("Тонкая регулировка параметров выбранного пресета:", "Fine-tune the active voice effect parameters:");
        LblVcPitch.Text = Loc.Pick("Высота тона (Pitch)", "Pitch Shift");
        LblVcPitchDesc.Text = Loc.Pick(
            "Сдвигает тон голоса вниз в глубокий бас (влево) или вверх в высокий голос (вправо) в полутонах.",
            "Shifts your voice pitch down into a deep bass register (left) or higher (right) in semitones.");
        LblVcBass.Text = Loc.Pick("Низкие частоты (Bass)", "Low-End Resonance");
        LblVcBassDesc.Text = Loc.Pick(
            "Усиливает грудные басовые частоты и суб-октаву для плотного, массивного звучания.",
            "Boosts warm chest frequencies and sub-octave bass resonance for a heavier vocal tone.");
        LblVcDrive.Text = Loc.Pick("Насыщенность / Модуляция", "Drive & Modulation");
        LblVcDriveDesc.Text = Loc.Pick(
            "Регулирует силу спецэффекта пресета: перегруз рации, синтетический тембр робота или вибрато.",
            "Controls effect character intensity: walkie-talkie grit, synthetic robot ring-mod, or vibrato.");
        LblVcEcho.Text = Loc.Pick("Пространство и эхо", "Echo & Space");
        LblVcEchoDesc.Text = Loc.Pick(
            "Добавляет объёмную реверберацию и акустическое эхо большого зала или пещеры.",
            "Adds spatial reverb and acoustic echo depth like a large hall or cavern.");
        ResetVcBtn.Content = Loc.Pick("↺ Отключить модуляцию", "↺ Disable Voice Changer");

        // Enrollment Modal (Clean, natural human conversational prompt!)
        EnrollModalTitle.Text = Loc.Pick("🎙 Создание голосового профиля (12 сек)", "🎙 Create Voice Profile (12 seconds)");
        EnrollModalInstruction.Text = Loc.Pick(
            "Говорите в микрофон своим обычным голосом в тихой обстановке. Вы можете свободно рассказать о своих делах своими словами или прочитать текст ниже:",
            "Speak naturally into your microphone in a quiet room. You can talk freely in your own words or read the sample text below:");
        EnrollSamplePassage.Text = Loc.Pick(
            "«Всем привет, проверяю качество звука и работу микрофона. Сегодня отличная погода, планирую закончить текущие дела, созвониться с друзьями и немного отдохнуть вечером. Надеюсь, меня слышно чётко, ровно и без постороннего шума на фоне.»",
            "“Hello everyone, I am testing my microphone audio quality right now. Everything seems to be working smoothly today, and I am looking forward to catching up on calls and relaxing later this evening. Hopefully my voice comes through clear and balanced without any background noise.”");
        EnrollProgressStatus.Text = Loc.Pick("Идёт запись образца голоса...", "Recording voice sample...");
        CancelEnrollBtn.Content = Loc.Pick("Отмена", "Cancel");

        // Setup Guide Modal
        CableModalHeader.Text = Loc.Pick("Настройка виртуального аудиокабеля", "Virtual Audio Cable Setup");
        AutoInstallVbBtn.Content = Loc.Pick("Установить VB-Cable", "Install VB-Cable");
        ApplyWinDefBtn.Content = Loc.Pick("Настроить звук Windows", "Configure Windows Audio");
        OpenSoundCplBtn.Content = Loc.Pick("Параметры звука", "Sound Settings");
        RestoreMicBtn.Content = Loc.Pick("Вернуть обычный микрофон", "Restore Default Mic");
        CableGuideStep2Title.Text = Loc.Pick("2. Использование в приложениях связи и играх", "2. Using with Communication Apps & Games");
        CableGuideStep2Body.Text = Loc.Pick(
            "1. В настройках звука (Discord, Zoom, Teams или игр) оставьте устройство ввода «По умолчанию» (Default) или выберите «CABLE Output».\n2. Для наиболее естественного звучания рекомендуется отключить встроенное шумоподавление мессенджера (например, Krisp в Discord) и автоопределение порога чувствительности, так как обработку уже выполняет SoloVoice AI.",
            "1. In your communication app or game audio settings (Discord, Zoom, Teams, Steam), leave Input Device set to 'Default' or select 'CABLE Output'.\n2. For the cleanest voice quality, disable built-in noise suppression (such as Krisp in Discord) and automatic input sensitivity gating, since SoloVoice AI already isolates and levels your voice.");
        OpenVbSiteBtn.Content = Loc.Pick("Официальный сайт vb-audio.com", "Official Website (vb-audio.com)");
        CloseGuideBtn.Content = Loc.Pick("Закрыть", "Close");

        // Tray Menu
        if (_trayOpenItem != null) _trayOpenItem.Text = Loc.Pick("Открыть SoloVoice AI", "Open SoloVoice AI");
        if (_trayToggleItem != null) _trayToggleItem.Text = Loc.Pick("Вкл / Выкл изоляцию голоса", "Toggle Voice Isolation");
        if (_trayVcItem != null) _trayVcItem.Text = Loc.Pick("Вкл / Выкл модулятор голоса", "Toggle Voice Changer");
        if (_trayExitItem != null) _trayExitItem.Text = Loc.Pick("Выход", "Exit");

        RefreshEnrollmentSummary();
        SyncMonitorButtonsVisual();
        UpdateSliderLabels();
        UpdatePresetExplanation();
        UpdateVcSliderLabels();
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
        _trayToggleItem.Click += (_, _) => Dispatcher.Invoke(ToggleMasterFilter);

        _trayVcItem = new Forms.ToolStripMenuItem("Toggle Voice Changer") { ForeColor = System.Drawing.Color.White, Padding = new Forms.Padding(8, 4, 8, 4) };
        _trayVcItem.Click += (_, _) => Dispatcher.Invoke(ToggleVoiceChangerMaster);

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
                Name = Loc.Pick("— Режим тестирования (без виртуального кабеля) —", "— Test Mode Only (no virtual cable selected) —"),
                IsVirtualCable = false
            };
            var outputOptions = new List<AudioDeviceInfo> { noneOption };
            outputOptions.AddRange(_renderDevices.Where(d => d.IsVirtualCable));
            outputOptions.AddRange(_renderDevices.Where(d => !d.IsVirtualCable).Select(d => new AudioDeviceInfo
            {
                Id = d.Id,
                Name = $"{d.Name} [{Loc.Pick("Динамики/Наушники", "Speakers/Headphones")}]",
                IsDefault = false,
                IsVirtualCable = false
            }));

            OutputCableCombo.ItemsSource = outputOptions;
            var bestCable = AudioDeviceManager.SelectBestVirtualCableOutput(_renderDevices, _settings.PreferredOutputDeviceId);
            OutputCableCombo.SelectedItem = bestCable != null
                ? outputOptions.FirstOrDefault(o => o.Id == bestCable.Id) ?? noneOption
                : noneOption;

            UpdateCableBannerState(bestCable);
            RestartAudioStream();

            if (_settings.AutoSwitchWindowsMic && bestCable != null)
            {
                ActivateVirtualMicInWindows();
            }
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private void UpdateCableBannerState(AudioDeviceInfo? selectedOut)
    {
        bool hasAnyVirtual = _renderDevices.Any(d => d.IsVirtualCable);
        if (selectedOut is { IsVirtualCable: true } && !string.IsNullOrEmpty(selectedOut.Id))
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#0F2922"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#10B981"));
            CableStatusText.Text = Loc.Pick(
                "Виртуальный кабель подключён. В приложениях используйте микрофон «По умолчанию» или «CABLE Output».",
                "Virtual cable active. Set your app microphone to 'Default' or 'CABLE Output'.");
            OpenCableWizardBtn.Content = Loc.Pick("Инструкция", "Guide");
        }
        else if (!string.IsNullOrEmpty(selectedOut?.Id) && selectedOut is { IsVirtualCable: false })
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2B1620"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F43F5E"));
            CableStatusText.Text = Loc.Pick(
                "Выбрано обычное устройство вывода. Для передачи звука в чаты выберите «CABLE Input».",
                "Standard speakers selected. Please select 'CABLE Input' for voice chat routing.");
            OpenCableWizardBtn.Content = Loc.Pick("Настроить", "Setup");
        }
        else if (hasAnyVirtual)
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#292112"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F59E0B"));
            CableStatusText.Text = Loc.Pick(
                "Выберите «CABLE Input» в списке выше для активации виртуального микрофона.",
                "Select 'CABLE Input' above to enable virtual microphone routing.");
            OpenCableWizardBtn.Content = Loc.Pick("Помощь", "Help");
        }
        else
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#1A1D36"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#6366F1"));
            CableStatusText.Text = Loc.Pick(
                "Виртуальный аудиокабель не обнаружен. Нажмите «Настроить» для автоматической установки.",
                "Virtual audio cable not found. Click 'Setup' for automatic installation.");
            OpenCableWizardBtn.Content = Loc.Pick("Настроить", "Setup");
        }
    }

    private void RestartAudioStream()
    {
        var mic = InputMicCombo.SelectedItem as AudioDeviceInfo;
        var outDev = OutputCableCombo.SelectedItem as AudioDeviceInfo;

        _settings.PreferredInputDeviceId = mic?.Id;
        string? outId = outDev?.Id;
        _settings.PreferredOutputDeviceId = outDev is { IsVirtualCable: true } ? outDev.Id : null;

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

            PresetMaxRadio.IsChecked = _settings.ActivePreset == FilterPreset.MaxIsolation;
            PresetBalancedRadio.IsChecked = _settings.ActivePreset == FilterPreset.Balanced;
            PresetSoftRadio.IsChecked = _settings.ActivePreset == FilterPreset.SoftStudio;

            SliderVcPitch.Value = Math.Round(_settings.VcPitchSemitones, 1);
            SliderVcBass.Value = Math.Round(_settings.VcBassBoost * 100f);
            SliderVcDrive.Value = Math.Round(_settings.VcRobotDrive * 100f);
            SliderVcEcho.Value = Math.Round(_settings.VcEchoSpace * 100f);

            VcPresetToughRadio.IsChecked = _settings.VoicePreset == VoiceChangerPreset.DeepToughGuy;
            VcPresetDemonRadio.IsChecked = _settings.VoicePreset == VoiceChangerPreset.DemonBoss;
            VcPresetChipmunkRadio.IsChecked = _settings.VoicePreset == VoiceChangerPreset.Chipmunk;
            VcPresetRobotRadio.IsChecked = _settings.VoicePreset == VoiceChangerPreset.CyborgRobot;
            VcPresetRadioSwat.IsChecked = _settings.VoicePreset == VoiceChangerPreset.SwatRadio;
            VcPresetMegaphoneRadio.IsChecked = _settings.VoicePreset == VoiceChangerPreset.Megaphone;
            VcPresetGiantRadio.IsChecked = _settings.VoicePreset == VoiceChangerPreset.CaveGiant;
            VcPresetAlienRadio.IsChecked = _settings.VoicePreset == VoiceChangerPreset.AlienUfo;

            UpdateSliderLabels();
            UpdatePresetExplanation();
            UpdateVcSliderLabels();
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
            FilterPreset.MaxIsolation => Loc.Pick(
                "Режим «Максимум»: усиленное отсечение громких чужих разговоров, телевизора и сильного шума в комнате.",
                "Maximum Mode: strongest isolation against nearby conversations, TV audio, and loud room noise."),
            FilterPreset.Balanced => Loc.Pick(
                "Режим «Сбалансированный»: оптимальное сочетание чистого подавления фона и живого голоса для игр и звонков.",
                "Balanced Mode: optimal blend of clean background suppression and natural voice warmth for calls and gaming."),
            FilterPreset.SoftStudio => Loc.Pick(
                "Режим «Мягкий»: деликатная очистка лёгкого гула ПК для тихой комнаты с максимумом естественного тембра.",
                "Gentle Mode: light ambient hum cleanup for quiet rooms while preserving maximum natural acoustics."),
            _ => Loc.Pick(
                "Ручной режим: активны ваши индивидуальные настройки параметров обработки ниже.",
                "Custom Mode: using your manually adjusted processing settings below.")
        };
    }

    private void UpdateSliderLabels()
    {
        ValNeuralIsoText.Text = $"{SliderNeuralIso.Value:F0}%";
        ValSmoothingText.Text = $"{SliderSmoothing.Value:F0}%";
        ValSilenceText.Text = $"{SliderSilence.Value:F0}%";
        double g = SliderGain.Value;
        ValGainText.Text = g >= 0 ? $"+{g:F1} dB" : $"{g:F1} dB";
    }

    private void UpdateVcSliderLabels()
    {
        double p = SliderVcPitch.Value;
        string unit = Loc.Pick("пт", "st");
        ValVcPitchText.Text = p > 0 ? $"+{p:F1} {unit}" : $"{p:F1} {unit}";
        ValVcBassText.Text = $"{SliderVcBass.Value:F0}%";
        ValVcDriveText.Text = $"{SliderVcDrive.Value:F0}%";
        ValVcEchoText.Text = $"{SliderVcEcho.Value:F0}%";
    }

    private void RefreshEnrollmentSummary()
    {
        EnrollmentStatusText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
        if (!_audioEngine.Processor.TseEngine.IsModelLoaded)
        {
            EnrollmentStatusText.Text = $"⚠️ {_audioEngine.Processor.TseEngine.ModelDiagnostics}";
        }
        else if (_enrollment.IsEnrolled)
        {
            EnrollmentStatusText.Text = Loc.Pick(
                "✅ Голосовой профиль активен. Нейросеть выделяет ваш голос и отсекает постороннюю речь на фоне.",
                "✅ Voice profile active. Isolating your voice from background speech and ambient noise.");
            EnrollVoiceBtn.Content = Loc.Pick("🎙 Обновить образец голоса (12 сек)", "🎙 Update Voice Sample (12s)");
        }
        else
        {
            EnrollmentStatusText.Text = Loc.Pick(
                "Запишите короткий образец своего голоса (12 секунд), чтобы нейросеть выделяла именно ваш тембр среди окружающих разговоров и шума.",
                "Record a 12-second sample of your voice so the AI model can isolate your vocal profile from surrounding speech and noise.");
            EnrollVoiceBtn.Content = Loc.Pick("🎙 Записать образец голоса (12 сек)", "🎙 Record Voice Sample (12s)");
        }
    }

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
                bd.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(15, 46, 38));
                bd.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            }
            if (dot != null) dot.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            if (title != null) title.Text = Loc.Pick("ИЗОЛЯЦИЯ ГОЛОСА АКТИВНА", "VOICE ISOLATION ACTIVE");
            if (sub != null)
            {
                sub.Text = _enrollment.IsEnrolled
                    ? Loc.Pick("Активно выделение целевого голоса", "Target speaker isolation enabled")
                    : Loc.Pick("Создайте голосовой профиль слева", "Create a voice profile on the left");
                sub.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
            }
            if (_trayIcon != null && _iconActive != null) _trayIcon.Icon = _iconActive;
        }
        else
        {
            if (bd != null)
            {
                bd.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(26, 32, 46));
                bd.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(71, 85, 105));
            }
            if (dot != null) dot.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(71, 85, 105));
            if (title != null) title.Text = Loc.Pick("ОБРАБОТКА ПРИОСТАНОВЛЕНА", "PROCESSING PAUSED");
            if (sub != null)
            {
                sub.Text = Loc.Pick("Сигнал микрофона передаётся напрямую", "Microphone audio passes through unfiltered");
                sub.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
            }
            if (_trayIcon != null && _iconPaused != null) _trayIcon.Icon = _iconPaused;
        }
    }

    private void UpdateVoiceChangerVisuals()
    {
        VcMasterToggleBtn.ApplyTemplate();
        var bd = VcMasterToggleBtn.Template.FindName("VcPowerBd", VcMasterToggleBtn) as Border;
        var title = VcMasterToggleBtn.Template.FindName("VcMasterTitle", VcMasterToggleBtn) as TextBlock;
        var sub = VcMasterToggleBtn.Template.FindName("VcMasterSub", VcMasterToggleBtn) as TextBlock;

        TabVoiceChangerRadio.ApplyTemplate();
        var pill = TabVoiceChangerRadio.Template.FindName("VcActivePill", TabVoiceChangerRadio) as Border;
        var pillTxt = TabVoiceChangerRadio.Template.FindName("VcActivePillText", TabVoiceChangerRadio) as TextBlock;
        if (pillTxt != null) pillTxt.Text = Loc.Pick("ВКЛ", "ON");
        if (pill != null)
            pill.Visibility = _settings.VoiceChangerEnabled ? Visibility.Visible : Visibility.Collapsed;

        if (_settings.VoiceChangerEnabled)
        {
            if (bd != null)
            {
                bd.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(42, 24, 78));
                bd.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(139, 92, 246));
            }
            if (title != null) title.Text = Loc.Pick("МОДУЛЯТОР ГОЛОСА: ВКЛЮЧЁН", "VOICE CHANGER: ENABLED");
            if (sub != null) sub.Text = Loc.Pick("Эффект применяется в реальном времени", "Real-time voice effect active");
        }
        else
        {
            if (bd != null)
            {
                bd.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(29, 36, 54));
                bd.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(71, 85, 105));
            }
            if (title != null) title.Text = Loc.Pick("МОДУЛЯТОР ГОЛОСА: ВЫКЛЮЧЕН", "VOICE CHANGER: DISABLED");
            if (sub != null) sub.Text = Loc.Pick("Нажмите или выберите эффект ниже", "Click here or select a preset below");
        }
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized || !IsVisible)
            return;

        UpdateMasterPowerVisuals();
        UpdateVoiceChangerVisuals();

        var tel = _audioEngine.Processor.Telemetry;
        PerfBadgeText.Text = Loc.IsEn
            ? $"CPU: {tel.CpuUsagePercent:F1}%  •  Latency: ~{tel.LatencyMs:F0} ms"
            : $"ЦП: {tel.CpuUsagePercent:F1}%  •  Задержка: ~{tel.LatencyMs:F0} мс";

        static double DbToFraction(float db) => Math.Clamp((db + 65.0) / 65.0, 0.0, 1.0);

        double inW = InputMeterTrack.ActualWidth;
        if (inW > 10)
            InputMeterFill.Width = inW * DbToFraction(tel.InputDb);

        double supW = SuppressedMeterTrack.ActualWidth;
        if (supW > 10)
        {
            SuppressedMeterFill.Width = supW * DbToFraction(tel.SuppressedOtherDb);
            SuppressedPeakMarker.Margin = new Thickness(Math.Clamp(supW * DbToFraction(tel.SuppressedPeakDb) - 1.0, 0, supW - 3), 0, 0, 0);
        }

        double outW = OutputMeterTrack.ActualWidth;
        if (outW > 10)
            OutputMeterFill.Width = outW * DbToFraction(tel.OutputDb);

        InputDbText.Text = $"{tel.InputDb:F0} dB";
        OutputDbText.Text = tel.OutputDb <= -64f ? "-∞" : $"{tel.OutputDb:F0} dB";

        string engineLabel = tel.IsNeuralTseActive
            ? "AI TSE: ON"
            : (_enrollment.IsEnrolled ? Loc.Pick("ИИ: Пауза", "AI: Paused") : Loc.Pick("Профиль не создан", "No Voice Profile"));
        string sign = tel.AgcGainDb >= 0 ? "+" : "";
        AiAgcBadgeText.Text = $"{engineLabel}  •  AGC: {sign}{tel.AgcGainDb:F1} dB";

        SuppressedStatusText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
        if (tel.IsOtherVoiceSuppressed)
        {
            SuppressedStatusText.Text = Loc.Pick(
                $"Подавлено: -{tel.SuppressionReductionDb:F0} дБ (фон {tel.SuppressedOtherDb:F0} дБ)",
                $"Suppressed: -{tel.SuppressionReductionDb:F0} dB (floor {tel.SuppressedOtherDb:F0} dB)");
        }
        else
        {
            SuppressedStatusText.Text = tel.SuppressedOtherDb > -52f
                ? Loc.Pick($"Фон: {tel.SuppressedOtherDb:F0} дБ", $"Ambient: {tel.SuppressedOtherDb:F0} dB")
                : Loc.Pick("Фоновый шум отсутствует", "Low ambient floor");
        }

        if (!string.IsNullOrEmpty(_audioEngine.ActiveError))
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(244, 63, 94));
            LiveStateText.Text = _audioEngine.ActiveError;
        }
        else if (!_settings.FilterEnabled)
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184));
            LiveStateText.Text = Loc.Pick("Фильтрация приостановлена", "Filtering paused");
        }
        else if (!_enrollment.IsEnrolled)
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 158, 11));
            LiveStateText.Text = Loc.Pick("Запишите образец голоса для запуска ИИ-изоляции", "Record a voice sample to enable AI isolation");
        }
        else if (tel.IsUserSpeaking)
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            LiveStateText.Text = Loc.Pick("Передача вашего голоса", "Voice detected — transmitting cleanly");
        }
        else if (tel.IsOtherVoiceSuppressed)
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(56, 189, 248));
            LiveStateText.Text = Loc.Pick("Фоновая речь и шум подавлены", "Background speech & noise suppressed");
        }
        else
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139));
            LiveStateText.Text = Loc.Pick("Ожидание речи", "Standby — clean audio stream");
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
            RecordAbBtn.Content = Loc.Pick($"⏺ Запись... {remSec} сек ({ab:F0}%)", $"⏺ Recording... {remSec}s ({ab:F0}%)");
            AbStatusText.Text = Loc.Pick("Говорите в микрофон...", "Speak into your microphone...");
        }
        else if (RecordAbBtn.Content is string rs && rs.StartsWith("⏺"))
        {
            RecordAbBtn.Content = Loc.Pick("🔴 Записать тест (10 сек)", "🔴 Record Test (10s)");
            var (raw, clean) = _audioEngine.Processor.GetAbTestBuffers();
            bool has = raw != null && clean != null;
            PlayRawBtn.IsEnabled = has;
            PlayCleanBtn.IsEnabled = has;
            AbStatusText.Text = Loc.Pick("Тест записан (10 сек)", "10s sample ready");
        }
    }

    // --- Window & System Tray Lifecycle ---

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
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
        RestoreRealMicInWindowsSafe();
        base.OnClosing(e);
    }

    private void ActivateVirtualMicInWindows()
    {
        try
        {
            if (_defaultHeadphones is { IsVirtualCable: false })
                AudioDeviceManager.SetWindowsDefaultDevice(_defaultHeadphones.Id);

            var cableOutMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(_captureDevices);
            if (cableOutMic != null)
            {
                AudioDeviceManager.SetWindowsDefaultDevice(cableOutMic.Id);
                _windowsMicRestoredOnExit = false;
            }
        }
        catch { }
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

            var realHeadphones = AudioDeviceManager.GetDefaultHeadphones(freshRenders) ?? _defaultHeadphones;
            if (realHeadphones is { IsVirtualCable: false })
                AudioDeviceManager.SetWindowsDefaultDevice(realHeadphones.Id);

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
        Hide();
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        _uiTimer.Start();
    }

    private void ExitApplication()
    {
        _forceExit = true;
        _uiTimer.Stop();
        SaveConfiguration();
        _audioEngine.Dispose();
        RestoreRealMicInWindowsSafe();

        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _iconActive?.Dispose();
        _iconPaused?.Dispose();
        System.Windows.Application.Current.Shutdown();
    }

    // --- Controls & Sliders ---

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
        RestartAudioStream();
        SaveConfiguration();
    }

    private void OutputCableCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents) return;
        UpdateCableBannerState(OutputCableCombo.SelectedItem as AudioDeviceInfo);
        RestartAudioStream();
        SaveConfiguration();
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

    private void AnySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || !IsLoaded) return;

        _settings.ActivePreset = FilterPreset.Custom;
        _settings.NeuralVoiceIsolation = (float)(SliderNeuralIso.Value / 100.0);
        _settings.VoiceSmoothingAgc = (float)(SliderSmoothing.Value / 100.0);
        _settings.SilenceCleanup = (float)(SliderSilence.Value / 100.0);
        _settings.OutputGainDb = (float)SliderGain.Value;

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
        if (_suppressUiEvents || !IsLoaded) return;

        _settings.StudioTonePolish = StudioToneCheck.IsChecked == true;

        UpdateSliderLabels();
        UpdatePresetExplanation();
        _audioEngine.Processor.UpdateSettings(_settings);
        SaveConfiguration();
    }

    private void CloseToTrayCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded) return;
        _settings.MinimizeToTrayOnClose = CloseToTrayCheck.IsChecked == true;
        SaveConfiguration();
    }

    // --- Neural Voice Enrollment ---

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
            ok ? Loc.Pick("Голосовой профиль создан", "Voice Profile Created") : Loc.Pick("Повторите запись", "Recording Incomplete"),
            msg,
            "OK");
    }

    private void ResetEnrollmentBtn_Click(object sender, RoutedEventArgs e)
    {
        ShowDarkDialog(
            Loc.Pick("Сброс голосового профиля", "Reset Voice Profile"),
            Loc.Pick(
                "Удалить сохранённый голосовой профиль, чтобы записать образец заново?",
                "Delete your saved voice profile so you can record a fresh voice sample?"),
            Loc.Pick("Удалить", "Delete"),
            onPrimary: () =>
            {
                _audioEngine.Processor.ResetEnrollment();
                _enrollment = new NeuralVoiceEnrollment();
                AppStorage.DeleteSavedFiles();
                SaveConfiguration();

                RefreshEnrollmentSummary();
                UpdateMasterPowerVisuals();
            },
            secondaryText: Loc.Pick("Отмена", "Cancel"));
    }

    // --- Self-Monitoring & A/B Test ---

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
            string onTxt = Loc.Pick("🎧 Прослушивание: ВКЛ", "🎧 Listen: ON");
            MonitorToggleBtn.Content = onTxt;
            MonitorToggleBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            VcMonitorBtn.Content = onTxt;
            VcMonitorBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            AbStatusText.Text = Loc.Pick("Мониторинг активен", "Sidetone active");
        }
        else
        {
            string offTxt = Loc.Pick("🎧 Прослушивание: ВЫКЛ", "🎧 Listen: OFF");
            MonitorToggleBtn.Content = offTxt;
            MonitorToggleBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(35, 45, 66));
            VcMonitorBtn.Content = offTxt;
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
        RecordAbBtn.Content = Loc.Pick("⏺ Запись... 10 сек (0%)", "⏺ Recording... 10s (0%)");
    }

    private void PlayRawBtn_Click(object sender, RoutedEventArgs e)
    {
        var (raw, _) = _audioEngine.Processor.GetAbTestBuffers();
        if (raw == null) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        AbStatusText.Text = Loc.Pick("▶ Оригинал", "▶ Playing Original");
        _audioEngine.PlayClipToMonitor(raw);
    }

    private void PlayCleanBtn_Click(object sender, RoutedEventArgs e)
    {
        var (_, clean) = _audioEngine.Processor.GetAbTestBuffers();
        if (clean == null) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        AbStatusText.Text = Loc.Pick("▶ С обработкой", "▶ Playing Processed");
        _audioEngine.PlayClipToMonitor(clean);
    }

    // --- Tabs & Voice Changer ---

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

    private void AnyVcSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || !IsLoaded) return;
        _settings.VoiceChangerEnabled = true;
        _settings.VcPitchSemitones = (float)SliderVcPitch.Value;
        _settings.VcBassBoost = (float)(SliderVcBass.Value / 100.0);
        _settings.VcRobotDrive = (float)(SliderVcDrive.Value / 100.0);
        _settings.VcEchoSpace = (float)(SliderVcEcho.Value / 100.0);
        UpdateVcSliderLabels();
        UpdateVoiceChangerVisuals();
        _audioEngine.Processor.UpdateSettings(_settings);
        SaveConfiguration();
    }

    private void ResetVoiceChangerBtn_Click(object sender, RoutedEventArgs e)
    {
        _settings.VoiceChangerEnabled = false;
        _audioEngine.Processor.UpdateSettings(_settings);
        SyncUiFromSettings();
        SaveConfiguration();
    }

    // --- VB-Cable Auto-Installer & Guide ---

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        bool hasVirtualCable = _renderDevices.Any(d => d.IsVirtualCable);
        if (!hasVirtualCable)
        {
            OpenCableModalAndRefreshStatus();
            await StartAutomaticVbCableInstallationAsync();
        }
        else if (!_settings.HasCompletedSetupGuide)
        {
            OpenCableModalAndRefreshStatus();
        }
    }

    private void OpenCableWizardBtn_Click(object sender, RoutedEventArgs e) => OpenCableModalAndRefreshStatus();

    private void OpenCableModalAndRefreshStatus()
    {
        bool hasCable = _renderDevices.Any(d => d.IsVirtualCable);
        VbInstallBox.BorderBrush = new SolidColorBrush(hasCable
            ? System.Windows.Media.Color.FromRgb(16, 185, 129)
            : System.Windows.Media.Color.FromRgb(79, 70, 229));
        VbStepHeaderText.Text = hasCable
            ? Loc.Pick("1. Виртуальный аудиокабель подключён", "1. Virtual Audio Cable Connected")
            : Loc.Pick("1. Установка виртуального аудиокабеля VB-Cable", "1. Install VB-Audio Virtual Cable");
        VbInstallStatusText.Text = hasCable
            ? Loc.Pick("Обработанный звук автоматически передаётся в виртуальный микрофон.", "Processed voice audio is routed to the virtual microphone automatically.")
            : Loc.Pick("Выполняется автоматическая загрузка и установка драйвера...", "Automatically downloading and installing the virtual audio driver...");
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
        PopulateDevicesAndStartEngine();
        ActivateVirtualMicInWindows();
        VbInstallStatusText.Text = Loc.Pick(
            "Настройки звука Windows обновлены: активен виртуальный микрофон.",
            "Windows audio configured: virtual microphone is now set as default input.");
    }

    private void RestoreRealMicDefaultBtn_Click(object sender, RoutedEventArgs e)
    {
        _windowsMicRestoredOnExit = false;
        RestoreRealMicInWindowsSafe();
        _windowsMicRestoredOnExit = false;
        VbInstallStatusText.Text = Loc.Pick(
            "В качестве устройства ввода Windows восстановлен ваш основной микрофон.",
            "Your physical microphone has been restored as the Windows default input.");
    }

    private void OpenWinSoundBtn_Click(object sender, RoutedEventArgs e) => VbCableInstaller.OpenWindowsSoundSettings();
    private void OpenVbWebsiteBtn_Click(object sender, RoutedEventArgs e) => VbCableInstaller.OpenOfficialWebsite();
}
