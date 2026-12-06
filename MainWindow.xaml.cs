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

    // GitHub Automatic Update state
    private GitHubUpdateInfo? _pendingUpdateInfo;
    private string? _downloadedUpdateExePath;
    private bool _userPostponedAutoUpdate;
    private bool _isDownloadingUpdate;

    public MainWindow()
    {
        InitializeComponent();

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
        _suppressUiEvents = false;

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

        if (_settings.ActivePreset != FilterPreset.Custom)
        {
            _settings.ApplyPreset(_settings.ActivePreset);
        }

        if (_settings.VoicePreset != VoiceChangerPreset.None)
        {
            _settings.ApplyVoiceChangerPreset(_settings.VoicePreset);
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

    // --- Settings Modal & Language Switching ---

    private void OpenSettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        _suppressUiEvents = true;
        SettingsLangCombo.SelectedItem = Loc.SupportedLanguages.FirstOrDefault(l => l.Code == Loc.CurrentCode) ?? Loc.SupportedLanguages[0];
        SettingsCloseToTrayCheck.IsChecked = _settings.MinimizeToTrayOnClose;
        SettingsAutoSwitchMicCheck.IsChecked = _settings.AutoSwitchWindowsMic;
        SettingsAutoUpdateCheck.IsChecked = _settings.AutoUpdateEnabled;
        _suppressUiEvents = false;

        SettingsUpdateStatusText.Text = _pendingUpdateInfo != null
            ? Loc.T(
                $"Доступна новая версия: v{_pendingUpdateInfo.DisplayVersion}",
                $"New version available: v{_pendingUpdateInfo.DisplayVersion}",
                $"Доступна нова версія: v{_pendingUpdateInfo.DisplayVersion}",
                $"Je k dispozici nová verze: v{_pendingUpdateInfo.DisplayVersion}",
                $"Dostępna nowa wersja: v{_pendingUpdateInfo.DisplayVersion}",
                $"Neue Version verfügbar: v{_pendingUpdateInfo.DisplayVersion}",
                $"Nueva versión disponible: v{_pendingUpdateInfo.DisplayVersion}",
                $"Nouvelle version disponible : v{_pendingUpdateInfo.DisplayVersion}")
            : Loc.T(
                $"Текущая версия: v{GitHubAutoUpdater.CurrentDisplayVersion}",
                $"Current version: v{GitHubAutoUpdater.CurrentDisplayVersion}",
                $"Поточна версія: v{GitHubAutoUpdater.CurrentDisplayVersion}",
                $"Aktuální verze: v{GitHubAutoUpdater.CurrentDisplayVersion}",
                $"Aktualna wersja: v{GitHubAutoUpdater.CurrentDisplayVersion}",
                $"Aktuelle Version: v{GitHubAutoUpdater.CurrentDisplayVersion}",
                $"Versión actual: v{GitHubAutoUpdater.CurrentDisplayVersion}",
                $"Version actuelle : v{GitHubAutoUpdater.CurrentDisplayVersion}");

        SettingsModal.Visibility = Visibility.Visible;
    }

    private void CloseSettingsModalBtn_Click(object sender, RoutedEventArgs e)
    {
        SettingsModal.Visibility = Visibility.Collapsed;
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

    private void SettingsCloseToTrayCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded) return;
        bool val = SettingsCloseToTrayCheck.IsChecked == true;
        _settings.MinimizeToTrayOnClose = val;
        _suppressUiEvents = true;
        CloseToTrayCheck.IsChecked = val;
        _suppressUiEvents = false;
        SaveConfiguration();
    }

    private void SettingsAutoSwitchMicCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded) return;
        _settings.AutoSwitchWindowsMic = SettingsAutoSwitchMicCheck.IsChecked == true;
        if (_settings.AutoSwitchWindowsMic)
        {
            ActivateVirtualMicInWindows();
        }
        else
        {
            _windowsMicRestoredOnExit = false;
            RestoreRealMicInWindowsSafe();
            _windowsMicRestoredOnExit = false;
        }
        SaveConfiguration();
    }

    private void SettingsAutoUpdateCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded) return;
        _settings.AutoUpdateEnabled = SettingsAutoUpdateCheck.IsChecked == true;
        SaveConfiguration();
    }

    private async void CheckUpdatesNowBtn_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdatesNowBtn.IsEnabled = false;
        SettingsUpdateStatusText.Text = Loc.T(
            "Проверка обновлений на GitHub...",
            "Checking GitHub for updates...",
            "Перевірка оновлень на GitHub...",
            "Kontrola aktualizací na GitHubu...",
            "Sprawdzanie aktualizacji na GitHubie...",
            "Suche nach Updates auf GitHub...",
            "Buscando actualizaciones en GitHub...",
            "Recherche de mises à jour sur GitHub...");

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
            SettingsUpdateStatusText.Text = Loc.T(
                $"У вас установлена последняя версия (v{GitHubAutoUpdater.CurrentDisplayVersion}).",
                $"You are running the latest version (v{GitHubAutoUpdater.CurrentDisplayVersion}).",
                $"У вас встановлено найновішу версію (v{GitHubAutoUpdater.CurrentDisplayVersion}).",
                $"Máte nainstalovanou nejnovější verzi (v{GitHubAutoUpdater.CurrentDisplayVersion}).",
                $"Masz zainstalowaną najnowszą wersję (v{GitHubAutoUpdater.CurrentDisplayVersion}).",
                $"Sie verwenden die neueste Version (v{GitHubAutoUpdater.CurrentDisplayVersion}).",
                $"Ya tienes la última versión (v{GitHubAutoUpdater.CurrentDisplayVersion}).",
                $"Vous utilisez la dernière version (v{GitHubAutoUpdater.CurrentDisplayVersion}).");
        }
    }

    private void ApplyLanguageStrings()
    {
        HeaderVersionText.Text = $"v{GitHubAutoUpdater.CurrentDisplayVersion}";

        Title = Loc.T(
            "SoloVoice AI — Изоляция голоса",
            "SoloVoice AI — Voice Isolation",
            "SoloVoice AI — Ізоляція голосу",
            "SoloVoice AI — Izolace hlasu",
            "SoloVoice AI — Izolacja głosu",
            "SoloVoice AI — Stimmisolierung",
            "SoloVoice AI — Aislamiento de voz",
            "SoloVoice AI — Isolation vocale");

        HeaderSubtitleText.Text = Loc.T(
            "ИИ-изоляция голоса в реальном времени",
            "Real-Time AI Voice Isolation",
            "ШІ-ізоляція голосу в реальному часі",
            "AI izolace hlasu v reálném čase",
            "Izolacja głosu AI w czasie rzeczywistym",
            "KI-Stimmisolierung in Echtzeit",
            "Aislamiento de voz con IA en tiempo real",
            "Isolation vocale IA en temps réel");

        SettingsBtnText.Text = Loc.T(
            "⚙ Настройки",
            "⚙ Settings",
            "⚙ Налаштування",
            "⚙ Nastavení",
            "⚙ Ustawienia",
            "⚙ Einstellungen",
            "⚙ Ajustes",
            "⚙ Paramètres");

        TrayBtnText.Text = Loc.T(
            "▾ В трей",
            "▾ Tray",
            "▾ У трей",
            "▾ Do lišty",
            "▾ Do zasobnika",
            "▾ Tray",
            "▾ Bandeja",
            "▾ Réduire");

        ExitBtnText.Text = Loc.T(
            "⏻ Выход",
            "⏻ Exit",
            "⏻ Вихід",
            "⏻ Ukončit",
            "⏻ Wyjdź",
            "⏻ Beenden",
            "⏻ Salir",
            "⏻ Quitter");

        // Settings Modal
        SettingsModalTitle.Text = Loc.T(
            "⚙ Настройки приложения",
            "⚙ Application Settings",
            "⚙ Налаштування програми",
            "⚙ Nastavení aplikace",
            "⚙ Ustawienia aplikacji",
            "⚙ Anwendungseinstellungen",
            "⚙ Ajustes de la aplicación",
            "⚙ Paramètres de l'application");

        LblSettingsLangHeader.Text = Loc.T(
            "🌐 Язык приложения",
            "🌐 Application Language",
            "🌐 Мова програми",
            "🌐 Jazyk aplikace",
            "🌐 Jazyk aplikacji",
            "🌐 Anwendungssprache",
            "🌐 Idioma de la aplicación",
            "🌐 Langue de l'application");
        if (Loc.CurrentCode == "pl") LblSettingsLangHeader.Text = "🌐 Język aplikacji";

        LblSettingsLangDesc.Text = Loc.T(
            "Выберите язык интерфейса — перевод применяется мгновенно без перезапуска:",
            "Choose your interface language — changes apply immediately without restarting:",
            "Оберіть мову інтерфейсу — переклад застосовується миттєво без перезапуску:",
            "Vyberte jazyk rozhraní — změna se projeví okamžitě bez nutnosti restartu:",
            "Wybierz język interfejsu — zmiana działa natychmiast bez restartu:",
            "Wählen Sie die Oberflächensprache — wird sofort ohne Neustart übernommen:",
            "Seleccione el idioma de la interfaz (se aplica al instante sin reiniciar):",
            "Choisissez la langue de l'interface (appliquée immédiatement sans redémarrer) :");

        LblSettingsSysHeader.Text = Loc.T(
            "Системные параметры",
            "System Preferences",
            "Системні параметри",
            "Systémové předvolby",
            "Ustawienia systemowe",
            "Systemverhalten",
            "Preferencias del sistema",
            "Préférences système");

        SettingsCloseToTrayCheck.Content = Loc.T(
            "Сворачивать в область уведомлений при нажатии на крестик (✕)",
            "Minimize to system tray when clicking Close (✕)",
            "Згортати в область сповіщень під час натискання на хрестик (✕)",
            "Při zavření křížkem (✕) minimalizovat do oznamovací oblasti",
            "Minimalizuj do zasobnika systemowego po kliknięciu Zamknij (✕)",
            "Beim Schließen (✕) in den Infobereich (Tray) minimieren",
            "Minimizar a la bandeja del sistema al cerrar la ventana (✕)",
            "Réduire dans la zone de notification lors de la fermeture (✕)");

        SettingsAutoSwitchMicCheck.Content = Loc.T(
            "Автоматически переключать микрофон Windows на виртуальный при запуске",
            "Automatically switch Windows default mic to Virtual Cable while running",
            "Автоматично перемикати мікрофон Windows на віртуальний під час запуску",
            "Automaticky přepnout mikrofon Windows na virtuální při spuštění",
            "Automatycznie przełączaj mikrofon Windows na wirtualny podczas działania",
            "Windows-Standardmikrofon beim Start automatisch auf virtuelles Mikrofon schalten",
            "Cambiar automáticamente el micrófono de Windows al cable virtual al iniciar",
            "Basculer automatiquement le micro Windows sur le câble virtuel au lancement");

        LblSettingsUpdateHeader.Text = Loc.T(
            "Обновления программы",
            "Software Updates",
            "Оновлення програми",
            "Aktualizace programu",
            "Aktualizacje programu",
            "Programm-Updates",
            "Actualizaciones",
            "Mises à jour");

        CheckUpdatesNowBtn.Content = Loc.T(
            "Проверить обновления",
            "Check for Updates",
            "Перевірити оновлення",
            "Zkontrolovat aktualizace",
            "Sprawdź aktualizacje",
            "Nach Updates suchen",
            "Buscar actualizaciones",
            "Vérifier les mises à jour");

        SettingsAutoUpdateCheck.Content = Loc.T(
            "Автоматическое обновление при запуске приложения",
            "Automatically update application on launch",
            "Автоматичне оновлення під час запуску програми",
            "Automaticky aktualizovat aplikaci při spuštění",
            "Automatycznie aktualizuj aplikację przy starcie",
            "Anwendung beim Start automatisch aktualisieren",
            "Actualizar automáticamente la aplicación al iniciar",
            "Mettre à jour automatiquement l'application au lancement");

        LblSettingsAutoUpdateDesc.Text = Loc.T(
            "Включено: при запуске программа сама скачает и установит обновление с GitHub. Выключено: при запуске программа спросит «Обновить сейчас» или «Обновить позже».",
            "Enabled: automatically downloads and installs new GitHub updates on startup. Disabled: asks 'Update Now' or 'Update Later' on startup.",
            "Увімкнено: під час запуску програма сама завантажить та встановить оновлення з GitHub. Вимкнено: програма запитає «Оновити зараз» чи «Оновити пізніше».",
            "Zapnuto: při spuštění automaticky stáhne a nainstaluje novou verzi z GitHubu. Vypnuto: při spuštění se zeptá „Aktualizovat nyní“ nebo „Aktualizovat později“.",
            "Włączone: przy starcie automatycznie pobiera i instaluje aktualizację z GitHuba. Wyłączone: pyta przy starcie „Aktualizuj teraz” lub „Aktualizuj później”.",
            "Aktiviert: lädt und installiert GitHub-Updates beim Start automatisch. Deaktiviert: fragt beim Start „Jetzt aktualisieren“ oder „Später aktualisieren“.",
            "Activado: descarga e instala automáticamente nuevas versiones al iniciar. Desactivado: pregunta «Actualizar ahora» o «Actualizar más tarde».",
            "Activé : télécharge et installe automatiquement les mises à jour au démarrage. Désactivé : demande « Mettre à jour maintenant » ou « Plus tard ».");

        SettingsUpdateStatusText.Text = Loc.T(
            $"Текущая версия: v{GitHubAutoUpdater.CurrentDisplayVersion}",
            $"Current version: v{GitHubAutoUpdater.CurrentDisplayVersion}",
            $"Поточна версія: v{GitHubAutoUpdater.CurrentDisplayVersion}",
            $"Aktuální verze: v{GitHubAutoUpdater.CurrentDisplayVersion}",
            $"Aktualna wersja: v{GitHubAutoUpdater.CurrentDisplayVersion}",
            $"Aktuelle Version: v{GitHubAutoUpdater.CurrentDisplayVersion}",
            $"Versión actual: v{GitHubAutoUpdater.CurrentDisplayVersion}",
            $"Version actuelle : v{GitHubAutoUpdater.CurrentDisplayVersion}");

        CloseSettingsBtn.Content = Loc.T(
            "Готово", "Done", "Готово", "Hotovo", "Gotowe", "Fertig", "Listo", "Terminé");

        // Meters
        LblMeterInput.Text = Loc.T(
            "Входной сигнал микрофона", "Microphone Input", "Вхідний сигнал мікрофона", "Vstupní signál mikrofonu",
            "Sygnał wejściowy mikrofonu", "Mikrofoneingang", "Entrada del micrófono", "Entrée microphone");
        LblMeterSuppressed.Text = Loc.T(
            "Подавляемый фоновый шум и речь", "Suppressed Background & Speech", "Подавлюваний фоновий шум і мовлення", "Potlačený okolní hluk a řeč",
            "Tłumiony hałas i rozmowy w tle", "Unterdrückte Hintergrundgeräusche & Sprache", "Ruido y voces de fondo suprimidos", "Bruit et voix de fond supprimés");
        LblMeterOutput.Text = Loc.T(
            "Выходной сигнал (очищенный голос)", "Processed Output (Clean Voice)", "Вихідний сигнал (очищений голос)", "Výstupní signál (vyčištěný hlas)",
            "Sygnał wyjściowy (oczyszczony głos)", "Ausgangssignal (klare Stimme)", "Salida procesada (voz limpia)", "Signal de sortie (voix isolée)");

        // Tabs
        TabIsolationRadio.Content = Loc.T(
            "🧠 Изоляция голоса", "🧠 Voice Isolation", "🧠 Ізоляція голосу", "🧠 Izolace hlasu",
            "🧠 Izolacja głosu", "🧠 Stimmisolierung", "🧠 Aislamiento de voz", "🧠 Isolation vocale");
        TabVoiceChangerRadio.Content = Loc.T(
            "🎭 Модулятор голоса", "🎭 Voice Changer", "🎭 Модулятор голосу", "🎭 Měnič hlasu",
            "🎭 Modulator głosu", "🎭 Stimmverzerrer", "🎭 Modulador de voz", "🎭 Modulateur de voix");

        // Left Column Cards
        LblCardDevices.Text = Loc.T(
            "Аудиоустройства", "Audio Devices", "Аудіопристрої", "Zvuková zařízení",
            "Urządzenia audio", "Audiogeräte", "Dispositivos de audio", "Périphériques audio");
        RefreshDevicesBtn.Content = Loc.T(
            "↻ Обновить", "↻ Refresh", "↻ Оновити", "↻ Obnovit",
            "↻ Odśwież", "↻ Aktualisieren", "↻ Actualizar", "↻ Actualiser");
        LblInputMic.Text = Loc.T(
            "Входное устройство (микрофон):", "Input Device (Microphone):", "Вхідний пристрій (мікрофон):", "Vstupní zařízení (mikrofon):",
            "Urządzenie wejściowe (mikrofon):", "Eingabegerät (Mikrofon):", "Dispositivo de entrada (micrófono):", "Périphérique d'entrée (micro) :");
        LblOutputCable.Text = Loc.T(
            "Виртуальный аудиовыход:", "Virtual Audio Output:", "Віртуальний аудіовихід:", "Virtuální zvukový výstup:",
            "Wirtualne wyjście audio:", "Virtueller Audioausgang:", "Salida de audio virtual:", "Sortie audio virtuelle :");

        LblCardProfile.Text = Loc.T(
            "Голосовой профиль", "Voice Profile", "Голосовий профіль", "Hlasový profil",
            "Profil głosowy", "Stimmprofil", "Perfil de voz", "Profil vocal");
        ResetProfileBtn.Content = Loc.T(
            "Сбросить", "Reset", "Скинути", "Obnovit",
            "Resetuj", "Zurücksetzen", "Restablecer", "Réinitialiser");

        LblCardTest.Text = Loc.T(
            "Проверка микрофона (10 сек)", "Microphone Test (10s)", "Перевірка мікрофона (10 сек)", "Test mikrofonu (10 s)",
            "Test mikrofonu (10 s)", "Mikrofontest (10 Sek.)", "Prueba de micrófono (10 s)", "Test du micro (10 s)");
        LblTestDesc.Text = Loc.T(
            "Запишите 10 секунд речи, чтобы сравнить необработанный звук («Оригинал») и очищенный («С обработкой») или послушать себя в реальном времени.",
            "Record 10 seconds of speech to compare raw ('Original') vs. isolated ('Processed') audio, or monitor your voice live.",
            "Запишіть 10 секунд мовлення, щоб порівняти сирий звук («Оригінал») та очищений («З обробкою») або послухати себе наживо.",
            "Nahrajte 10 sekund řeči pro porovnání původního („Originál“) a vyčištěného („Upravený“) zvuku, nebo si zapněte živý odposlech.",
            "Nagraj 10 sekund mowy, aby porównać dźwięk „Oryginał” oraz „Po obróbce” lub włącz odsłuch na żywo.",
            "Nehmen Sie 10 Sekunden Sprache auf, um „Original“ und „Bearbeitet“ zu vergleichen, oder hören Sie sich live.",
            "Grabe 10 segundos de voz para comparar el audio «Original» y «Procesado», o escúchese en tiempo real.",
            "Enregistrez 10 secondes de voix pour comparer l'audio « Original » et « Traité », ou écoutez-vous en direct.");
        RecordAbBtn.Content = Loc.T(
            "🔴 Записать тест (10 сек)", "🔴 Record Test (10s)", "🔴 Записати тест (10 сек)", "🔴 Nahrát test (10 s)",
            "🔴 Nagraj test (10 s)", "🔴 Test aufnehmen (10s)", "🔴 Grabar prueba (10s)", "🔴 Enregistrer (10 s)");
        PlayRawBtn.Content = Loc.T(
            "▶ Оригинал", "▶ Original", "▶ Оригінал", "▶ Originál",
            "▶ Oryginał", "▶ Original", "▶ Original", "▶ Original");
        PlayCleanBtn.Content = Loc.T(
            "▶ С обработкой", "▶ Processed", "▶ З обробкою", "▶ Upravený",
            "▶ Po obróbce", "▶ Bearbeitet", "▶ Procesado", "▶ Traité");

        // Right Column: Presets & Mic Types
        LblRightHeader.Text = Loc.T(
            "Параметры обработки голоса", "Voice Processing Settings", "Параметри обробки голосу", "Nastavení zpracování hlasu",
            "Parametry przetwarzania głosu", "Sprachverarbeitungseinstellungen", "Ajustes de procesamiento de voz", "Paramètres de traitement vocal");

        LblPresetMaxTitle.Text = Loc.T("Максимум", "Maximum", "Максимум", "Maximum", "Maksimum", "Maximum", "Máximo", "Maximum");
        LblPresetMaxSub.Text = Loc.T("Двойной ИИ (TSE + RNNoise)", "Dual AI (TSE + RNNoise)", "Подвійний ШІ (TSE + RNNoise)", "Duální AI (TSE + RNNoise)",
            "Podwójne AI (TSE + RNNoise)", "Dual-KI (TSE + RNNoise)", "Doble IA (TSE + RNNoise)", "Double IA (TSE + RNNoise)");
        PresetMaxRadio.ToolTip = Loc.T(
            "Включает обе нейросети одновременно (TSE + RNNoise): идеально глушит любые шумы вокруг, но голос может звучать чуть более механически.",
            "Enables both neural networks (TSE + RNNoise): crushes severe noise and chatter completely, though voice timbre may sound slightly synthetic.",
            "Вмикає обидві нейромережі одночасно (TSE + RNNoise): ідеально глушить сильні шуми навколо, але голос може звучати трохи механічно.",
            "Zapíná obě neuronové sítě současně (TSE + RNNoise): dokonale potlačí silný hluk okolí, hlas však může znít mírně synteticky.",
            "Włącza obie sieci neuronowe (TSE + RNNoise): maksymalnie tłumi silny hałas, lecz głos może brzmieć lekko syntetycznie.",
            "Aktiviert beide KI-Modelle (TSE + RNNoise): unterdrückt starken Lärm maximal, die Stimme kann leicht synthetisch klingen.",
            "Activa ambas redes neuronales (TSE + RNNoise): elimina el ruido intenso al máximo, aunque la voz puede sonar algo sintética.",
            "Active les deux réseaux neuronaux (TSE + RNNoise) : supprime les bruits intenses au maximum, avec un timbre légèrement synthétique.");

        LblPresetBalTitle.Text = Loc.T("Сбалансированный", "Balanced", "Збалансований", "Vyvážený", "Zbalansowany", "Ausgewogen", "Equilibrado", "Équilibré");
        LblPresetBalSub.Text = Loc.T("Живой голос (1 ИИ)", "Natural Voice (1 AI)", "Живий голос (1 ШІ)", "Přirozený hlas (1 AI)",
            "Naturalny głos (1 AI)", "Natürliche Stimme (1 KI)", "Voz natural (1 IA)", "Voix naturelle (1 IA)");
        PresetBalancedRadio.ToolTip = Loc.T(
            "Работает только основная ИИ-модель целевого голоса без второго шумодава — естественный живой голос и чистое отсечение фона.",
            "Uses only the primary Target-Speaker AI without the secondary denoiser — natural human voice with clean background isolation.",
            "Працює лише основна ШІ-модель цільового голосу без другого шумодава — природний живий голос та чисте відсікання фону.",
            "Běží pouze hlavní AI model cílového hlasu bez druhého filtru — přirozený lidský hlas a čisté oddělení pozadí.",
            "Działa tylko główny model AI bez drugiego odszumiacza — naturalny ludzki głos i czysta izolacja tła.",
            "Nutzt nur das primäre Zielsprecher-KI-Modell — natürlicher Stimmklang bei sauberer Hintergrundunterdrückung.",
            "Usa solo el modelo principal de IA sin filtro secundario — voz humana natural y aislamiento limpio.",
            "Utilise uniquement le modèle IA principal — voix naturelle et isolation propre de l'arrière-plan.");

        LblPresetSoftTitle.Text = Loc.T("Мягкий", "Gentle", "М'який", "Jemný", "Łagodny", "Sanft", "Suave", "Doux");
        LblPresetSoftSub.Text = Loc.T("Тихая комната (1 ИИ)", "Quiet Room (1 AI)", "Тиха кімната (1 ШІ)", "Tichá místnost (1 AI)",
            "Cichy pokój (1 AI)", "Ruhiger Raum (1 KI)", "Sala silenciosa (1 IA)", "Pièce calme (1 IA)");
        PresetSoftRadio.ToolTip = Loc.T(
            "Мягкая работа одной нейросети для тихого помещения с сохранением максимума живых обертонов.",
            "Gentle single-AI isolation for quiet rooms while preserving maximum natural room warmth.",
            "М'яка робота однієї нейромережі для тихого приміщення зі збереженням максимуму живих обертонів.",
            "Jemná izolace jednou AI sítí pro tiché místnosti se zachováním maximální přirozenosti hlasu.",
            "Delikatna izolacja jednym modelem AI dla cichych pomieszczeń z zachowaniem pełnej barwy głosu.",
            "Sanfte Einzel-KI-Isolierung für ruhige Räume mit maximaler Natürlichkeit.",
            "Aislamiento suave con una sola IA para habitaciones tranquilas conservando toda la calidez vocal.",
            "Isolation douce par simple IA pour les pièces calmes tout en préservant les harmoniques naturelles.");

        LblMicTypeHeader.Text = Loc.T(
            "Тип вашего микрофона (калибровка частот):",
            "Your Microphone Type (Acoustic Calibration):",
            "Тип вашого мікрофона (калібрування частот):",
            "Typ vašeho mikrofonu (akustická kalibrace):",
            "Typ Twojego mikrofonu (kalibracja akustyczna):",
            "Ihr Mikrofontyp (Akustische Kalibrierung):",
            "Tipo de micrófono (calibración acústica):",
            "Type de votre microphone (calibrage acoustique) :");

        LblMicHeadset.Text = Loc.T("🎧 Гарнитура", "🎧 Headset", "🎧 Гарнітура", "🎧 Sluchátka", "🎧 Słuchawki", "🎧 Headset", "🎧 Auriculares", "🎧 Casque");
        LblMicCondenser.Text = Loc.T("🎙 Конденсаторный", "🎙 Condenser", "🎙 Конденсаторний", "🎙 Kondenzátorový", "🎙 Pojemnościowy", "🎙 Kondensator", "🎙 Condensador", "🎙 Statique");
        LblMicDynamic.Text = Loc.T("🎤 Динамический", "🎤 Dynamic", "🎤 Динамічний", "🎤 Dynamický", "🎤 Dynamiczny", "🎤 Dynamisch", "🎤 Dinámico", "🎤 Dynamique");
        LblMicLaptop.Text = Loc.T("💻 Ноутбук / Вебка", "💻 Laptop / Webcam", "💻 Ноутбук / Вебка", "💻 Notebook / Kamera", "💻 Laptop / Kamera", "💻 Laptop / Webcam", "💻 Portátil / Webcam", "💻 PC portable / Webcam");

        // Detailed Setting Descriptions
        LblSliderTse.Text = Loc.T(
            "Изоляция целевого голоса (AI TSE)", "Target Voice Isolation (AI TSE)", "Ізоляція цільового голосу (AI TSE)", "Izolace cílového hlasu (AI TSE)",
            "Izolacja głosu docelowego (AI TSE)", "Zielstimmen-Isolierung (AI TSE)", "Aislamiento de voz objetivo (AI TSE)", "Isolation de la voix cible (AI TSE)");
        LblSliderTseDesc.Text = Loc.T(
            "Отделяет именно ваш голос (по записанному образцу) от чужих разговоров и шума. Чем выше %, тем сильнее глушатся посторонние голоса; на меньших значениях остаётся больше естественной акустики.",
            "Separates your enrolled voice from other people talking and room noise. Higher % suppresses background chatter more strongly; lower % keeps more natural room acoustics.",
            "Відділяє саме ваш голос (за записаним зразком) від чужих розмов та шуму. Що вищий %, то сильніше глушаться сторонні голоси; на менших значеннях залишається більше природної акустики.",
            "Odděluje váš hlas (podle nahraného vzorku) od cizích rozhovorů a hluku. Vyšší % silněji potlačuje okolní hlasy; nižší % ponechává více přirozené akustiky místnosti.",
            "Oddziela Twój głos (wg nagranego wzorca) od cudzych rozmów i hałasu. Wyższy % mocniej tłumi głosy w tle; niższy zachowuje więcej naturalnej akustyki pokoju.",
            "Trennt Ihre gespeicherte Stimme von fremden Gesprächen und Raumlärm. Höhere % dämpfen Hintergrundstimmen stärker; niedrigere % erhalten mehr Raumakustik.",
            "Separa su voz registrada de otras conversaciones y del ruido ambiental. Un % mayor suprime más las voces de fondo; un % menor conserva más acústica natural.",
            "Sépare votre voix enregistrée des conversations alentour et du bruit ambiant. Un % élevé atténue fortement les voix de fond ; un % bas garde plus d'acoustique naturelle.");

        LblSliderAgc.Text = Loc.T(
            "Выравнивание громкости (Auto Gain)", "Volume Leveling (Auto Gain)", "Вирівнювання гучності (Auto Gain)", "Vyrovnání hlasitosti (Auto Gain)",
            "Wyrównanie głośności (Auto Gain)", "Lautstärkeausgleich (Auto Gain)", "Nivelación de volumen (Auto Gain)", "Nivellement du volume (Auto Gain)");
        LblSliderAgcDesc.Text = Loc.T(
            "Автоматически держит речь на одной комфортной громкости: плавно усиливает тихие фразы (если вы отодвинулись от микрофона) и сдерживает резкие вскрики без перегруза, не поднимая шум в паузах.",
            "Automatically keeps your speech at a steady comfortable volume: gently boosts quiet phrases and tames sudden loud shouts without clipping, while freezing gain during silence.",
            "Автоматично тримає мовлення на комфортній гучності: плавно підсилює тихі фрази (якщо ви відсунулися від мікрофона) і стримує різкі вигуки без перевантаження, не піднімаючи шум у паузах.",
            "Automaticky udržuje řeč na vyrovnané hlasitosti: plynule zesiluje tiché fráze (když se oddálíte od mikrofonu) a tlumí náhlé výkřiky bez přebuzení, aniž by zesilovalo šum v pauzách.",
            "Automatycznie utrzymuje stałą głośność mowy: podbija ciche zdania i łagodzi nagłe krzyki bez przesterów, zamrażając wzmocnienie podczas ciszy.",
            "Hält Ihre Sprache automatisch auf konstanter Lautstärke: hebt leise Sätze sanft an und bremst laute Rufe ohne Übersteuerung, ohne Pausenrauschen anzuheben.",
            "Mantiene su voz a un volumen constante: sube suavemente las frases bajas y frena los gritos repentinos sin distorsión, sin amplificar el ruido en las pausas.",
            "Maintient automatiquement votre voix à un volume constant : amplifie les phrases douces et limite les cris soudains sans saturation, sans monter le bruit pendant les silences.");

        StudioToneCheck.Content = Loc.T(
            "Выравнивание голоса и тембра (Студийный EQ и де-эссер)",
            "Voice & Tone Leveling (Studio EQ & Soft De-Esser)",
            "Вирівнювання голосу та тембру (Студійний EQ і де-есер)",
            "Vyrovnání tónu a barvy hlasu (Studiové EQ a de-esser)",
            "Wyrównanie barwy głosu (Studyjne EQ i de-esser)",
            "Stimm- & Klangausgleich (Studio-EQ & sanfter De-Esser)",
            "Nivelación de tono vocal (EQ de estudio y de-esser)",
            "Équilibrage du timbre vocal (EQ studio et dé-esseur)");
        LblStudioToneDesc.Text = Loc.T(
            "Выравнивает частотный баланс самого голоса под выбранный тип микрофона: добавляет плотность и чёткость речи, сглаживает слоги по динамике и смягчает свистящие звуки («с», «ц», «ш»).",
            "Balances vocal frequencies for your selected microphone type: adds chest warmth and clarity, evens out syllable dynamics, and softens harsh sibilants ('s', 'sh', 'ch').",
            "Вирівнює частотний баланс самого голосу під обраний тип мікрофона: додає щільність і чіткість дикції, згладжує склади за динамікою та пом'якшує свистячі звуки («с», «ц», «ш»).",
            "Vyrovnává frekvenční rovnováhu hlasu podle zvoleného mikrofonu: dodává plnost a srozumitelnost řeči, vyrovnává dynamiku slabik a zjemňuje ostré sykavky („s“, „c“, „š“).",
            "Wyrównuje balans częstotliwości głosu pod wybrany mikrofon: dodaje głębi i wyrazistości dykcji oraz łagodzi ostre głoski syczące („s”, „c”, „sz”).",
            "Gleicht den Frequenzgang Ihrer Stimme passend zum Mikrofontyp aus: sorgt für Wärme, klare Verständlichkeit und sanfte Zischlaute („s“, „sch“).",
            "Equilibra las frecuencias de la voz según su micrófono: aporta cuerpo y claridad al habla, suaviza las sílabas y atenúa las sibilantes bruscas («s», «sh»).",
            "Équilibre les fréquences vocales selon votre micro : ajoute de la chaleur et de la clarté tout en adoucissant les sifflantes (« s », « ch »).");

        LblSliderSilence.Text = Loc.T(
            "Приглушение пауз", "Idle Silence Cleanup", "Приглушення пауз", "Ztlumení v pauzách",
            "Wyciszanie pauz", "Pausenabsenkung", "Atenuación de pausas", "Atténuation des silences");
        LblSliderSilenceDesc.Text = Loc.T(
            "Плавно убирает остаточный шорох, дыхание и тихий гул комнаты, когда вы молчите, не обрезая начала и окончания слов.",
            "Smoothly attenuates residual room hum, keyboard clicks, and breathing while you are silent without chopping word edges.",
            "Плавно прибирає залишковий шурхіт, дихання та тихий гул кімнати, коли ви мовчите, не обрізаючи початки й закінчення слів.",
            "Plynule ztišuje zbytkový šelest, dech a tiché hučení místnosti, když mlčíte, aniž by usekávalo začátky a konce slov.",
            "Płynnie wycisza resztkowy szum pokoju, oddech i klikanie klawiatury, gdy milczysz, bez ucinania początku i końca słów.",
            "Senkt sanft Restgeräusche, Atmen und leises Raumbrummen in Sprechpausen ab, ohne Wortanfänge oder -enden abzuschneiden.",
            "Atenúa suavemente el murmullo residual, el teclado y la respiración cuando guarda silencio, sin cortar las palabras.",
            "Atténue en douceur le souffle résiduel et le bruit de fond lorsque vous ne parlez pas, sans couper le début ou la fin des mots.");

        LblSliderGain.Text = Loc.T(
            "Усиление (Gain)", "Output Gain", "Підсилення (Gain)", "Výstupní zesílení (Gain)",
            "Wzmocnienie (Gain)", "Ausgangspegel (Gain)", "Ganancia de salida (Gain)", "Gain de sortie");
        LblSliderGainDesc.Text = Loc.T(
            "Ручная регулировка итоговой громкости микрофона (в дБ), уходящей в Discord, игры и звонки после всей обработки.",
            "Manual adjustment of final microphone output volume (in dB) sent to Discord, games, and calls after processing.",
            "Ручне регулювання підсумкової гучності мікрофона (у дБ), яка передається в Discord, ігри та дзвінки після обробки.",
            "Ruční doladění výsledné hlasitosti mikrofonu (v dB) odesílané do Discordu, her a hovorů po veškerém zpracování.",
            "Ręczna regulacja końcowej głośności mikrofonu (w dB) wysyłanej do Discorda, gier i rozmów po obróbce.",
            "Manuelle Anpassung der endgültigen Mikrofonlautstärke (in dB) für Discord, Spiele und Anrufe.",
            "Ajuste manual del volumen final del micrófono (en dB) enviado a Discord, juegos y llamadas.",
            "Réglage manuel du volume final du micro (en dB) envoyé vers Discord, les jeux et les appels.");

        CloseToTrayCheck.Content = Loc.T(
            "Сворачивать в область уведомлений при закрытии окна",
            "Minimize to system tray when closing the window",
            "Згортати в область сповіщень під час закриття вікна",
            "Při zavření okna minimalizovat do oznamovací oblasti",
            "Minimalizuj do zasobnika systemowego przy zamykaniu okna",
            "Beim Schließen des Fensters in den Infobereich minimieren",
            "Minimizar a la bandeja del sistema al cerrar la ventana",
            "Réduire dans la zone de notification à la fermeture");

        LblAutoSwitchNote.Text = Loc.T(
            "При закрытии на крестик программа продолжает работать в трее у часов. Виртуальный микрофон включается в Windows автоматически при запуске и возвращается на обычный при выходе.",
            "Closing the window keeps SoloVoice AI running in the system tray. Virtual microphone is set automatically while running and restored to your physical mic on exit.",
            "Під час закриття на хрестик програма продовжує працювати в треї біля годинника. Віртуальний мікрофон вмикається у Windows автоматично під час запуску й повертається на звичайний під час виходу.",
            "Po zavření křížkem běží program dál v liště u hodin. Virtuální mikrofon se ve Windows nastaví automaticky při spuštění a při ukončení se vrátí váš původní mikrofon.",
            "Po zamknięciu krzyżykiem program działa dalej w zasobniku obok zegara. Wirtualny mikrofon włącza się automatycznie przy starcie i przywraca fizyczny mikrofon przy wyjściu.",
            "Beim Schließen läuft SoloVoice AI im System-Tray weiter. Das virtuelle Mikrofon wird beim Start automatisch aktiviert und beim Beenden auf Ihr echtes Mikrofon zurückgesetzt.",
            "Al cerrar la ventana, el programa sigue activo en la bandeja del sistema. El micrófono virtual se activa automáticamente al iniciar y restaura su micrófono físico al salir.",
            "À la fermeture, l'application reste active dans la barre des tâches. Le micro virtuel est activé automatiquement au lancement et votre micro physique est restauré en quittant.");

        // Voice Changer Tab (12 Tuned Default Presets)
        LblVcPresetsHeader.Text = Loc.T(
            "Выберите готовый голосовой эффект (все эффекты уже настроены по умолчанию и работают в один клик):",
            "Select a ready-to-use voice effect (all presets are pre-tuned by default for instant one-click use):",
            "Оберіть готовий голосовий ефект (усі ефекти вже збалансовані за замовчуванням і вмикаються в один клік):",
            "Vyberte hotový hlasový efekt (všechny efekty jsou předem vyladěny pro okamžité zapnutí jedním kliknutím):",
            "Wybierz gotowy efekt głosowy (wszystkie efekty są fabrycznie dostrojone i działają jednym kliknięciem):",
            "Wählen Sie einen fertigen Stimmeffekt (alle Presets sind optimal voreingestellt und sofort per Klick aktiv):",
            "Seleccione un efecto de voz listo para usar (todos vienen ajustados por defecto con un solo clic):",
            "Choisissez un effet vocal prêt à l'emploi (tous les effets sont préréglés par défaut en un clic) :");

        ResetVcBtn.Content = Loc.T(
            "↺ Обычный голос", "↺ Normal Voice", "↺ Звичайний голос", "↺ Normální hlas",
            "↺ Normalny głos", "↺ Normale Stimme", "↺ Voz normal", "↺ Voix normale");

        VcTitle1.Text = Loc.T("🧔 Низкий баритон", "🧔 Deep Baritone", "🧔 Низький баритон", "🧔 Hluboký baryton", "🧔 Niski baryton", "🧔 Tiefer Bariton", "🧔 Barítono profundo", "🧔 Baryton grave");
        VcSub1.Text = Loc.T("Глубокий бархатный мужской тембр", "Warm deep masculine register", "Глибокий оксамитовий чоловічий тембр", "Hluboký sametový mužský hlas", "Głęboki, ciepły męski głos", "Warme, tiefe Männerstimme", "Timbre masculino cálido y grave", "Voix masculine grave et chaleureuse");

        VcTitle2.Text = Loc.T("🎙 Радиоведущий", "🎙 Radio Broadcaster", "🎙 Радіоведучий", "🎙 Rádiový moderátor", "🎙 Prezenter radiowy", "🎙 Radiomoderator", "🎙 Locutor de radio", "🎙 Animateur radio");
        VcSub2.Text = Loc.T("Плотный дикторский голос FM-студии", "Rich FM broadcast studio voice", "Щільний дикторський голос FM-студії", "Plný studiový hlas FM vysílání", "Gęsty głos lektora ze studia FM", "Volle FM-Studio-Sprecherstimme", "Voz cálida de estudio FM", "Voix riche de studio FM");

        VcTitle3.Text = Loc.T("👹 Повелитель тьмы", "👹 Dark Overlord", "👹 Володар темряви", "👹 Pán temnot", "👹 Władca ciemności", "👹 Dunkler Herrscher", "👹 Señor oscuro", "👹 Seigneur des ténèbres");
        VcSub3.Text = Loc.T("Демонический бас с суб-октавой", "Ultra-deep pitch with sub-octave", "Демонічний бас із суб-октавою", "Démonický bas se suboktávou", "Demoniczny bas z suboktawą", "Dämonischer Bass mit Suboktave", "Bajo demoníaco con suboctava", "Basse démoniaque avec sous-octave");

        VcTitle4.Text = Loc.T("🐿 Бурундук (Гелий)", "🐿 Chipmunk (Helium)", "🐿 Бурундук (Гелій)", "🐿 Chipmunk (Helium)", "🐿 Wiewiórka (Hel)", "🐿 Streifenhörnchen (Helium)", "🐿 Ardilla (Helio)", "🐿 Tamia (Hélium)");
        VcSub4.Text = Loc.T("Весёлый мультяшный высокий голос", "Playful high-pitched helium voice", "Веселий мультяшний високий голос", "Veselý kreslený vysoký hlas", "Wesoły, wysoki kreskówkowy głos", "Lustige hohe Helium-Stimme", "Voz aguda y divertida de dibujo animado", "Voix aiguë et amusante à l'hélium");

        VcTitle5.Text = Loc.T("🌸 Высокий голос", "🌸 High Voice", "🌸 Високий голос", "🌸 Vysoký hlas", "🌸 Wysoki głos", "🌸 Hohe Stimme", "🌸 Voz aguda", "🌸 Voix aiguë");
        VcSub5.Text = Loc.T("Мягкое повышение тона без писка", "Smoothly raised bright vocal tone", "М'яке підвищення тону без писку", "Jemně zvýšený jasný tón hlasu", "Łagodnie podwyższony, jasny ton", "Sanft angehobener heller Stimmklang", "Tono elevado suave y natural", "Ton vocal relevé en douceur");

        VcTitle6.Text = Loc.T("🤖 Киборг-робот", "🤖 Cyborg Robot", "🤖 Кіборг-робот", "🤖 Kyborg robot", "🤖 Cyborg-robot", "🤖 Cyborg-Roboter", "🤖 Robot cíborg", "🤖 Robot cyborg");
        VcSub6.Text = Loc.T("Синтетический металлический голос", "Synthetic metallic ring modulation", "Синтетичний металевий голос", "Syntetický kovový hlas robota", "Syntetyczny metaliczny głos", "Synthetische metallische Roboterstimme", "Voz metálica sintética", "Voix métallique synthétique");

        VcTitle7.Text = Loc.T("📻 Рация спецназа", "📻 Tactical Radio", "📻 Рація спецназу", "📻 Taktická vysílačka", "📻 Krótkofalówka", "📻 Funkgerät", "📻 Walkie-talkie táctico", "📻 Talkie-walkie tactique");
        VcSub7.Text = Loc.T("Тактическая радиосвязь с помехами", "Walkie-talkie band with radio static", "Тактичний радіозв'язок із перешкодами", "Vysílačka s jemným šumem přenosu", "Łączność radiowa z lekkim trzaskiem", "Funkspruch mit leichtem Rauschen", "Transmisión por radio con interferencia", "Liaison radio avec léger grésillement");

        VcTitle8.Text = Loc.T("☎️ Старый телефон", "☎️ Vintage Phone", "☎️ Старий телефон", "☎️ Starý telefon", "☎️ Stary telefon", "☎️ Altes Telefon", "☎️ Teléfono antiguo", "☎️ Vieux téléphone");
        VcSub8.Text = Loc.T("Звук ретро-трубки из 90-х", "Classic 90s landline telephone line", "Звук ретро-слухавки з 90-х", "Zvuk klasického sluchátka z 90. let", "Brzmienie słuchawki z lat 90.", "Klassischer Festnetz-Telefonklang", "Sonido clásico de línea telefónica", "Son rétro de combiné téléphonique");

        VcTitle9.Text = Loc.T("📢 Мегафон", "📢 Megaphone", "📢 Мегафон", "📢 Megafon", "📢 Megafon", "📢 Megafon", "📢 Megáfono", "📢 Mégaphone");
        VcSub9.Text = Loc.T("Уличный громкоговоритель с эхом", "PA horn speaker with outdoor echo", "Вуличний гучномовець із відлунням", "Pouliční tlampač s krátkou ozvěnou", "Uliczny głośnik z krótkim echem", "Lautsprecherdurchsage mit Echo", "Altavoz callejero con eco", "Haut-parleur extérieur avec écho");

        VcTitle10.Text = Loc.T("🗿 Великан в пещере", "🗿 Cave Giant", "🗿 Велетень у печері", "🗿 Obr v jeskyni", "🗿 Olbrzym w jaskini", "🗿 Höhlenriese", "🗿 Gigante de cueva", "🗿 Géant des cavernes");
        VcSub10.Text = Loc.T("Массивный бас и эхо подземелья", "Booming giant voice in a cavern", "Масивний бас і відлуння підземелля", "Mohutný bas a ozvěna podzemí", "Potężny bas i echo podziemi", "Mächtiger Bass mit Höhlenhall", "Voz grave resonando en una caverna", "Voix grave avec réverbération de grotte");

        VcTitle11.Text = Loc.T("👽 Пришелец", "👽 Alien UFO", "👽 Прибулець", "👽 Mimozemšťan", "👽 Kosmita", "👽 Außerirdischer", "👽 Alienígena", "👽 Extraterrestre");
        VcSub11.Text = Loc.T("Космическое частотное вибрато НЛО", "Sci-fi pitch vibrato and delay", "Космічне частотне вібрато НЛО", "Vesmírné frekvenční vibrato UFO", "Kosmiczne wibrato i modulacja UFO", "Sci-Fi-Vibrato und Weltraumecho", "Vibrato espacial de ciencia ficción", "Vibrato spatial de science-fiction");

        VcTitle12.Text = Loc.T("👻 Призрак", "👻 Haunting Ghost", "👻 Привид", "👻 Přízrak", "👻 Duch", "👻 Geist", "👻 Fantasma", "👻 Fantôme");
        VcSub12.Text = Loc.T("Потусторонний голос с холодным эхом", "Eerie spectral voice with long echo", "Потойбічний голос із холодним відлунням", "Nadpřirozený hlas s mrazivou ozvěnou", "Zaświatowy głos z chłodnym echem", "Unheimliche Geisterstimme mit Hall", "Voz espectral con eco frío", "Voix spectrale avec long écho glacé");

        // Enrollment Modal (Native reading passage in all 8 languages!)
        EnrollModalTitle.Text = Loc.T(
            "🎙 Создание голосового профиля (12 сек)", "🎙 Create Voice Profile (12 seconds)", "🎙 Створення голосового профілю (12 сек)", "🎙 Vytvoření hlasového profilu (12 s)",
            "🎙 Tworzenie profilu głosowego (12 s)", "🎙 Stimmprofil erstellen (12 Sekunden)", "🎙 Crear perfil de voz (12 segundos)", "🎙 Créer le profil vocal (12 secondes)");

        EnrollModalInstruction.Text = Loc.T(
            "Говорите в микрофон своим обычным голосом в тихой обстановке. Вы можете свободно рассказать о своих делах своими словами или прочитать текст ниже:",
            "Speak naturally into your microphone in a quiet room. You can talk freely in your own words or read the sample text below:",
            "Говоріть у мікрофон своїм звичайним голосом у тихій обстановці. Ви можете вільно розповісти про свої справи своїми словами або прочитати текст нижче:",
            "Mluvte do mikrofonu svým běžným hlasem v klidném prostředí. Můžete mluvit vlastními slovy nebo přečíst ukázkový text níže:",
            "Mów do mikrofonu swoim naturalnym głosem w cichym otoczeniu. Możesz mówić własnymi słowami lub przeczytać poniższy tekst:",
            "Sprechen Sie in einem ruhigen Raum ganz normal in Ihr Mikrofon. Erzählen Sie frei oder lesen Sie den Beispieltext unten vor:",
            "Hable con normalidad al micrófono en un lugar tranquilo. Puede hablar con sus propias palabras o leer el texto de ejemplo:",
            "Parlez naturellement dans votre micro dans un endroit calme. Vous pouvez improviser ou lire le texte ci-dessous :");

        EnrollSamplePassage.Text = Loc.T(
            "«Всем привет, проверяю качество звука и работу микрофона. Сегодня отличная погода, планирую закончить текущие дела, созвониться с друзьями и немного отдохнуть вечером. Надеюсь, меня слышно чётко, ровно и без постороннего шума на фоне.»",
            "“Hello everyone, I am testing my microphone audio quality right now. Everything seems to be working smoothly today, and I am looking forward to catching up on calls and relaxing later this evening. Hopefully my voice comes through clear and balanced without any background noise.”",
            "«Усім привіт, перевіряю якість звуку та роботу мікрофона. Сьогодні чудова погода, планую завершити поточні справи, зідзвонитися з друзями та трохи відпочити ввечері. Сподіваюся, мене чутно чітко, рівно і без стороннього шуму на фоні.»",
            "„Ahoj všichni, právě zkouším kvalitu zvuku a fungování svého mikrofonu. Dnes je venku hezké počasí, plánuji dokončit běžné úkoly, zavolat si s přáteli a večer si trochu odpočinout. Doufám, že je mě slyšet čistě, vyrovnaně a bez rušivého hluku v pozadí.“",
            "„Cześć wszystkim, testuję właśnie jakość dźwięku i działanie mojego mikrofonu. Dzisiaj wszystko działa bardzo sprawnie, planuję dokończyć bieżące sprawy, porozmawiać ze znajomymi i odpocząć wieczorem. Mam nadzieję, że słychać mnie czysto i wyraźnie bez hałasu w tle.”",
            "„Hallo zusammen, ich teste gerade die Tonqualität meines Mikrofons. Heute läuft alles wunderbar, ich möchte meine Aufgaben erledigen, später mit Freunden telefonieren und am Abend entspannen. Hoffentlich ist meine Stimme klar, ausgewogen und ohne Hintergrundgeräusche zu hören.“",
            "«Hola a todos, estoy probando la calidad de sonido de mi micrófono en este momento. Hoy todo funciona muy bien, planeo terminar mis tareas pendientes, hablar con amigos y descansar por la tarde. Espero que mi voz se escuche clara y sin ruido de fondo.»",
            "« Bonjour à tous, je teste actuellement la qualité sonore de mon microphone. Tout fonctionne très bien aujourd'hui, je prévois de terminer mes tâches, d'appeler des amis et de me détendre ce soir. J'espère que ma voix est claire, équilibrée et sans aucun bruit de fond. »");

        EnrollProgressStatus.Text = Loc.T(
            "Идёт запись образца голоса...", "Recording voice sample...", "Триває запис зразка голосу...", "Probíhá nahrávání vzorku hlasu...",
            "Trwa nagrywanie próbki głosu...", "Stimmprobe wird aufgenommen...", "Grabando muestra de voz...", "Enregistrement de l'échantillon vocal...");
        CancelEnrollBtn.Content = Loc.T(
            "Отмена", "Cancel", "Скасувати", "Zrušit", "Anuluj", "Abbrechen", "Cancelar", "Annuler");

        // Setup Guide Modal
        CableModalHeader.Text = Loc.T(
            "Настройка виртуального аудиокабеля", "Virtual Audio Cable Setup", "Налаштування віртуального аудіокабелю", "Nastavení virtuálního zvukového kabelu",
            "Konfiguracja wirtualnego kabla audio", "Einrichtung des virtuellen Audiokabels", "Configuración del cable de audio virtual", "Configuration du câble audio virtuel");
        AutoInstallVbBtn.Content = Loc.T(
            "Установить VB-Cable", "Install VB-Cable", "Встановити VB-Cable", "Nainstalovat VB-Cable",
            "Zainstaluj VB-Cable", "VB-Cable installieren", "Instalar VB-Cable", "Installer VB-Cable");
        ApplyWinDefBtn.Content = Loc.T(
            "Настроить звук Windows", "Configure Windows Audio", "Налаштувати звук Windows", "Nastavit zvuk Windows",
            "Skonfiguruj dźwięk Windows", "Windows-Audio einrichten", "Configurar audio de Windows", "Configurer l'audio Windows");
        OpenSoundCplBtn.Content = Loc.T(
            "Параметры звука", "Sound Settings", "Параметри звуку", "Nastavení zvuku",
            "Ustawienia dźwięku", "Sound-Einstellungen", "Ajustes de sonido", "Paramètres de son");
        RestoreMicBtn.Content = Loc.T(
            "Вернуть обычный микрофон", "Restore Default Mic", "Повернути звичайний мікрофон", "Vrátit původní mikrofon",
            "Przywróć zwykły mikrofon", "Standardmikrofon wiederherstellen", "Restaurar micrófono físico", "Restaurer le micro physique");
        CableGuideStep2Title.Text = Loc.T(
            "2. Использование в приложениях связи и играх", "2. Using with Communication Apps & Games", "2. Використання у програмах зв'язку та іграх", "2. Použití v komunikačních aplikacích a hrách",
            "2. Używanie w komunikatorach i grach", "2. Verwendung in Sprach-Chats & Spielen", "2. Uso en aplicaciones de voz y juegos", "2. Utilisation dans les jeux et appels vocaux");
        CableGuideStep2Body.Text = Loc.T(
            "1. В настройках звука (Discord, Zoom, Teams или игр) оставьте устройство ввода «По умолчанию» (Default) или выберите «CABLE Output».\n2. Для наиболее естественного звучания рекомендуется отключить встроенное шумоподавление мессенджера (например, Krisp в Discord) и автоопределение порога чувствительности, так как обработку уже выполняет SoloVoice AI.",
            "1. In your communication app or game audio settings (Discord, Zoom, Teams, Steam), leave Input Device set to 'Default' or select 'CABLE Output'.\n2. For the cleanest voice quality, disable built-in noise suppression (such as Krisp in Discord) and automatic input sensitivity gating, since SoloVoice AI already isolates and levels your voice.",
            "1. У налаштуваннях звуку (Discord, Zoom, Teams або ігор) залиште пристрій вводу «За замовчуванням» (Default) або оберіть «CABLE Output».\n2. Для максимально природного звучання рекомендується вимкнути вбудоване шумозаглушення месенджера (наприклад, Krisp у Discord) та автовизначення порогу чутливості, оскільки обробку вже виконує SoloVoice AI.",
            "1. V nastavení zvuku (Discord, Zoom, Teams nebo hry) ponechte vstupní zařízení na „Výchozí“ (Default) nebo vyberte „CABLE Output“.\n2. Pro nejčistší a nejpřirozenější hlas doporučujeme vypnout vestavěné potlačení šumu v aplikaci (např. Krisp v Discordu) a automatický práh citlivosti, protože filtraci již zajišťuje SoloVoice AI.",
            "1. W ustawieniach audio (Discord, Zoom, Teams, gry) pozostaw urządzenie wejściowe jako „Domyślne” lub wybierz „CABLE Output”.\n2. Dla najlepszej jakości głosu wyłącz wbudowane odszumianie (np. Krisp na Discordzie), ponieważ izolację wykonuje już SoloVoice AI.",
            "1. Lassen Sie in den Audioeinstellungen (Discord, Zoom, Teams, Spiele) das Eingabegerät auf „Standard“ oder wählen Sie „CABLE Output“.\n2. Deaktivieren Sie für den natürlichsten Klang die integrierte Rauschunterdrückung (z. B. Krisp in Discord), da SoloVoice AI die Filterung bereits übernimmt.",
            "1. En los ajustes de voz (Discord, Zoom, Teams o juegos), deje la entrada en «Predeterminado» o elija «CABLE Output».\n2. Para obtener la voz más natural, desactive la supresión de ruido integrada (como Krisp en Discord), ya que SoloVoice AI realiza el filtrado.",
            "1. Dans vos paramètres vocaux (Discord, Zoom, Teams, jeux), laissez le périphérique d'entrée sur « Par défaut » ou sélectionnez « CABLE Output ».\n2. Pour une voix plus naturelle, désactivez la réduction de bruit intégrée (comme Krisp sur Discord), car SoloVoice AI assure déjà le filtrage.");
        OpenVbSiteBtn.Content = Loc.T(
            "Официальный сайт vb-audio.com", "Official Website (vb-audio.com)", "Офіційний сайт vb-audio.com", "Oficiální web (vb-audio.com)",
            "Oficjalna strona (vb-audio.com)", "Offizielle Website (vb-audio.com)", "Sitio oficial (vb-audio.com)", "Site officiel (vb-audio.com)");
        CloseGuideBtn.Content = Loc.T(
            "Закрыть", "Close", "Закрити", "Zavřít", "Zamknij", "Schließen", "Cerrar", "Fermer");

        // Tray Menu
        if (_trayOpenItem != null) _trayOpenItem.Text = Loc.T(
            "Открыть SoloVoice AI", "Open SoloVoice AI", "Відкрити SoloVoice AI", "Otevřít SoloVoice AI",
            "Otwórz SoloVoice AI", "SoloVoice AI öffnen", "Abrir SoloVoice AI", "Ouvrir SoloVoice AI");
        if (_trayToggleItem != null) _trayToggleItem.Text = Loc.T(
            "Вкл / Выкл изоляцию голоса", "Toggle Voice Isolation", "Увімк / Вимк ізоляцію голосу", "Zap / Vyp izolaci hlasu",
            "Wł. / Wył. izolację głosu", "Stimmisolierung Ein / Aus", "Activar / Desactivar aislamiento", "Activer / Désactiver l'isolation");
        if (_trayVcItem != null) _trayVcItem.Text = Loc.T(
            "Вкл / Выкл модулятор голоса", "Toggle Voice Changer", "Увімк / Вимк модулятор голосу", "Zap / Vyp měnič hlasu",
            "Wł. / Wył. modulator głosu", "Stimmverzerrer Ein / Aus", "Activar / Desactivar modulador", "Activer / Désactiver le modulateur");
        if (_trayExitItem != null) _trayExitItem.Text = Loc.T(
            "Выход", "Exit", "Вихід", "Ukončit", "Wyjdź", "Beenden", "Salir", "Quitter");

        if (_pendingUpdateInfo != null)
        {
            HeaderUpdateBtn.Content = _downloadedUpdateExePath != null
                ? Loc.T(
                    $"⬇ Установить v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Install v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Встановити v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Nainstalovat v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Zainstaluj v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Installieren v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Instalar v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Installer v{_pendingUpdateInfo.DisplayVersion}")
                : Loc.T(
                    $"⬇ Обновить до v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Update to v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Оновити до v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Aktualizovat na v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Aktualizuj do v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Update auf v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Actualizar a v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Mettre à jour v{_pendingUpdateInfo.DisplayVersion}");
            PostponeAutoUpdateBtn.Content = Loc.T(
                "Обновить позже", "Update Later", "Оновити пізніше", "Aktualizovat později",
                "Aktualizuj później", "Später aktualisieren", "Actualizar más tarde", "Mettre à jour plus tard");
            UpdateNowBtn.Content = Loc.T(
                "Обновить сейчас", "Update Now", "Оновити зараз", "Aktualizovat nyní",
                "Aktualizuj teraz", "Jetzt aktualisieren", "Actualizar ahora", "Mettre à jour maintenant");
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
                Name = Loc.T(
                    "— Режим тестирования (без виртуального кабеля) —",
                    "— Test Mode Only (no virtual cable selected) —",
                    "— Режим тестування (без віртуального кабелю) —",
                    "— Pouze testovací režim (bez virtuálního kabelu) —",
                    "— Tryb testowy (bez wirtualnego kabla) —",
                    "— Nur Testmodus (kein virtuelles Kabel) —",
                    "— Solo modo de prueba (sin cable virtual) —",
                    "— Mode test uniquement (sans câble virtuel) —"),
                IsVirtualCable = false
            };
            string spkTag = Loc.T(
                "Динамики/Наушники", "Speakers/Headphones", "Динаміки/Навушники", "Reproduktory/Sluchátka",
                "Głośniki/Słuchawki", "Lautsprecher/Kopfhörer", "Altavoces/Auriculares", "Haut-parleurs/Casque");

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
            CableStatusText.Text = Loc.T(
                "Виртуальный кабель подключён. В приложениях используйте микрофон «По умолчанию» или «CABLE Output».",
                "Virtual cable active. Set your app microphone to 'Default' or 'CABLE Output'.",
                "Віртуальний кабель підключено. У програмах використовуйте мікрофон «За замовчуванням» або «CABLE Output».",
                "Virtuální kabel je připojen. V aplikacích nechte mikrofon „Výchozí“ nebo vyberte „CABLE Output“.",
                "Wirtualny kabel aktywny. W aplikacjach ustaw mikrofon „Domyślne” lub „CABLE Output”.",
                "Virtuelles Kabel aktiv. Stellen Sie in Apps das Mikrofon auf „Standard“ oder „CABLE Output“.",
                "Cable virtual activo. Use el micrófono «Predeterminado» o «CABLE Output» en sus apps.",
                "Câble virtuel actif. Utilisez le micro « Par défaut » ou « CABLE Output » dans vos applications.");
            OpenCableWizardBtn.Content = Loc.T(
                "Инструкция", "Guide", "Інструкція", "Návod", "Instrukcja", "Anleitung", "Guía", "Guide");
        }
        else if (!string.IsNullOrEmpty(selectedOut?.Id) && selectedOut is { IsVirtualCable: false })
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2B1620"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F43F5E"));
            CableStatusText.Text = Loc.T(
                "Выбрано обычное устройство вывода. Для передачи звука в чаты выберите «CABLE Input».",
                "Standard speakers selected. Please select 'CABLE Input' for voice chat routing.",
                "Обрано звичайний пристрій виводу. Для передачі звуку в чати оберіть «CABLE Input».",
                "Je vybrán běžný výstup. Pro přenos hlasu do chatu vyberte „CABLE Input“.",
                "Wybrano zwykłe głośniki. Wybierz „CABLE Input”, aby przesyłać głos do czatów.",
                "Standard-Lautsprecher gewählt. Bitte „CABLE Input“ für Sprach-Chats auswählen.",
                "Altavoces normales seleccionados. Elija «CABLE Input» para enviar voz al chat.",
                "Haut-parleurs sélectionnés. Choisissez « CABLE Input » pour les chats vocaux.");
            OpenCableWizardBtn.Content = Loc.T(
                "Настроить", "Setup", "Налаштувати", "Nastavit", "Konfiguruj", "Einrichten", "Configurar", "Configurer");
        }
        else if (hasAnyVirtual)
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#292112"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F59E0B"));
            CableStatusText.Text = Loc.T(
                "Выберите «CABLE Input» в списке выше для активации виртуального микрофона.",
                "Select 'CABLE Input' above to enable virtual microphone routing.",
                "Оберіть «CABLE Input» у списку вище для активації віртуального мікрофона.",
                "Vyberte výše „CABLE Input“ pro aktivaci virtuálního mikrofonu.",
                "Wybierz powyżej „CABLE Input”, aby włączyć wirtualny mikrofon.",
                "Wählen Sie oben „CABLE Input“, um das virtuelle Mikrofon zu aktivieren.",
                "Seleccione «CABLE Input» arriba para activar el micrófono virtual.",
                "Sélectionnez « CABLE Input » ci-dessus pour activer le micro virtuel.");
            OpenCableWizardBtn.Content = Loc.T(
                "Помощь", "Help", "Допомога", "Nápověda", "Pomoc", "Hilfe", "Ayuda", "Aide");
        }
        else
        {
            CableStatusCard.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#1A1D36"));
            CableStatusCard.BorderBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#6366F1"));
            CableStatusText.Text = Loc.T(
                "Виртуальный аудиокабель не обнаружен. Нажмите «Настроить» для автоматической установки.",
                "Virtual audio cable not found. Click 'Setup' for automatic installation.",
                "Віртуальний аудіокабель не знайдено. Натисніть «Налаштувати» для автоматичного встановлення.",
                "Virtuální zvukový kabel nebyl nalezen. Klikněte na „Nastavit“ pro automatickou instalaci.",
                "Nie wykryto wirtualnego kabla. Kliknij „Konfiguruj”, aby zainstalować automatycznie.",
                "Virtuelles Audiokabel nicht gefunden. Klicken Sie auf „Einrichten“ zur automatischen Installation.",
                "No se detectó el cable virtual. Pulse «Configurar» para instalarlo automáticamente.",
                "Câble virtuel introuvable. Cliquez sur « Configurer » pour l'installation automatique.");
            OpenCableWizardBtn.Content = Loc.T(
                "Настроить", "Setup", "Налаштувати", "Nastavit", "Konfiguruj", "Einrichten", "Configurar", "Configurer");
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
            SettingsCloseToTrayCheck.IsChecked = _settings.MinimizeToTrayOnClose;
            SettingsAutoSwitchMicCheck.IsChecked = _settings.AutoSwitchWindowsMic;
            SettingsAutoUpdateCheck.IsChecked = _settings.AutoUpdateEnabled;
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
            FilterPreset.MaxIsolation => Loc.T(
                "Режим «Максимум» (Двойной ИИ: TSE + RNNoise): максимально жёстко глушит любые шумы и чужую речь вокруг (голос может звучать немного зажато/роботизированно).",
                "Maximum Mode (Dual AI: TSE + RNNoise): crushes severe background noise and chatter completely (voice may sound slightly synthetic).",
                "Режим «Максимум» (Подвійний ШІ: TSE + RNNoise): максимально жорстко глушить будь-які шуми та чуже мовлення навколо (голос може звучати трохи роботизовано).",
                "Režim „Maximum“ (Duální AI: TSE + RNNoise): maximálně potlačí silný hluk a cizí hlasy v okolí (hlas může znít mírně synteticky).",
                "Tryb „Maksimum” (Podwójne AI: TSE + RNNoise): maksymalnie wycisza silny hałas i cudze rozmowy (głos może brzmieć lekko syntetycznie).",
                "Modus „Maximum“ (Dual-KI: TSE + RNNoise): unterdrückt starken Lärm und Gespräche maximal (Stimme kann leicht synthetisch klingen).",
                "Modo «Máximo» (Doble IA: TSE + RNNoise): elimina al máximo el ruido fuerte y voces cercanas (la voz puede sonar algo sintética).",
                "Mode « Maximum » (Double IA : TSE + RNNoise) : supprime au maximum les bruits forts et les voix proches (timbre légèrement synthétique)."),
            FilterPreset.Balanced => Loc.T(
                "Режим «Сбалансированный» (1 ИИ): второй шумодав отключён — чистая изоляция вашего голоса с сохранением живого естественного тембра.",
                "Balanced Mode (Single AI): secondary denoiser disabled — clean voice isolation with natural, organic vocal warmth.",
                "Режим «Збалансований» (1 ШІ): другий шумодав вимкнено — чиста ізоляція вашого голосу зі збереженням живого природного тембру.",
                "Režim „Vyvážený“ (1 AI): druhý filtr je vypnutý — čistá izolace vašeho hlasu se zachováním přirozené barvy hlasu.",
                "Tryb „Zbalansowany” (1 AI): drugi filtr wyłączony — czysta izolacja głosu przy zachowaniu naturalnego brzmienia.",
                "Modus „Ausgewogen“ (1 KI): Zweitfilter deaktiviert — saubere Stimmisolierung mit natürlicher Stimmwärme.",
                "Modo «Equilibrado» (1 IA): segundo filtro desactivado — aislamiento limpio conservando la calidez natural de la voz.",
                "Mode « Équilibré » (1 IA) : filtre secondaire désactivé — isolation nette avec un timbre vocal naturel."),
            FilterPreset.SoftStudio => Loc.T(
                "Режим «Мягкий» (1 ИИ): деликатная очистка лёгкого фонового гула для тихой комнаты без искажения голоса.",
                "Gentle Mode (Single AI): light ambient hum cleanup for quiet rooms with zero synthetic coloration.",
                "Режим «М'який» (1 ШІ): делікатне очищення легкого фонового гулу для тихої кімнати без спотворення голосу.",
                "Režim „Jemný“ (1 AI): citlivé odstranění lehkého šumu pro tiché místnosti bez zkreslení hlasu.",
                "Tryb „Łagodny” (1 AI): delikatne usuwanie lekkiego szumu tła dla cichego pokoju bez zniekształceń.",
                "Modus „Sanft“ (1 KI): dezente Entfernung leiser Hintergrundgeräusche für ruhige Räume ohne Verfärbung.",
                "Modo «Suave» (1 IA): limpieza delicada de ruido leve para salas tranquilas sin alterar la voz.",
                "Mode « Doux » (1 IA) : nettoyage léger du bruit ambiant pour les pièces calmes sans altération vocale."),
            _ => _settings.AiRnNoiseEnabled
                ? Loc.T(
                    "Ручной режим (на базе «Максимум» с двойным ИИ): активны ваши индивидуальные настройки ниже.",
                    "Custom Mode (Dual AI active): using your manually adjusted parameters below.",
                    "Ручний режим (на базі «Максимум» із подвійним ШІ): активні ваші індивідуальні налаштування нижче.",
                    "Vlastní režim (Duální AI aktivní): používají se vaše ručně upravené parametry níže.",
                    "Tryb własny (Podwójne AI aktywne): działają Twoje ręczne ustawienia poniżej.",
                    "Benutzerdefiniert (Dual-KI aktiv): Ihre manuellen Einstellungen unten sind aktiv.",
                    "Modo personalizado (Doble IA activa): usando sus ajustes manuales inferiores.",
                    "Mode personnalisé (Double IA active) : utilise vos réglages manuels ci-dessous.")
                : Loc.T(
                    "Ручной режим (1 ИИ, естественный тембр): активны ваши индивидуальные настройки ниже.",
                    "Custom Mode (Single AI, natural timbre): using your manually adjusted parameters below.",
                    "Ручний режим (1 ШІ, природний тембр): активні ваші індивідуальні налаштування нижче.",
                    "Vlastní režim (1 AI, přirozený tón): používají se vaše ručně upravené parametry níže.",
                    "Tryb własny (1 AI, naturalny głos): działają Twoje ręczne ustawienia poniżej.",
                    "Benutzerdefiniert (1 KI, natürlicher Klang): Ihre manuellen Einstellungen unten sind aktiv.",
                    "Modo personalizado (1 IA, voz natural): usando sus ajustes manuales inferiores.",
                    "Mode personnalisé (1 IA, timbre naturel) : utilise vos réglages manuels ci-dessous.")
        };
    }

    private void UpdateMicTypeExplanation()
    {
        LblMicTypeExplain.Text = _settings.MicType switch
        {
            MicrophoneType.Headset => Loc.T(
                "🎧 Гарнитура / Петличка: отсекает задувания от дыхания у рта (105 Гц), возвращает голосу тёплый низ и сглаживает резкую пластиковую середину.",
                "🎧 Headset / Lavalier: filters close-mic breath plosives (105 Hz), restores warm chest body, and smooths harsh midrange peaks.",
                "🎧 Гарнітура / Петличка: відсікає задування від дихання біля рота (105 Гц), повертає голосу теплий низ і згладжує різку пластикову середину.",
                "🎧 Sluchátka / Klopový mikrofon: odfiltruje nárazy dechu u úst (105 Hz), dodá hlasu teplé basy a zjemní ostré středy.",
                "🎧 Słuchawki / Krawatowy: usuwa podmuchy oddechu blisko ust (105 Hz), przywraca ciepły dół i wygładza ostre średnie tony.",
                "🎧 Headset / Ansteckmikrofon: filtert Atemgeräusche nah am Mund (105 Hz), gibt Brustwärme zurück und glättet scharfe Mitten.",
                "🎧 Auriculares / Solapa: filtra el soplo del aliento cercano (105 Hz), devuelve cuerpo grave y suaviza los medios ásperos.",
                "🎧 Casque / Cravate : filtre les souffles proches de la bouche (105 Hz), redonne du corps et adoucit les médiums durs."),
            MicrophoneType.Dynamic => Loc.T(
                "🎤 Динамический (Fifine AM8, Shure и др.): прибирает глухой бубнеж вблизи капсюля и раскрывает верхние частоты для чёткой дикции.",
                "🎤 Dynamic (Fifine AM8, Shure, etc.): controls close-talk proximity mud and opens up upper clarity for crisp articulation.",
                "🎤 Динамічний (Fifine AM8, Shure тощо): прибирає глухе бубоніння поблизу капсуля та розкриває верхні частоти для чіткої дикції.",
                "🎤 Dynamický (Fifine AM8, Shure aj.): potlačí dunění zblízka u kapsle a otevře výšky pro čistou výslovnost.",
                "🎤 Dynamiczny (Fifine AM8, Shure itp.): redukuje dudnienie z bliska i otwiera górne pasmo dla wyraźnej dykcji.",
                "🎤 Dynamisch (Fifine AM8, Shure usw.): reduziert Nahbesprechungs-Mulm und öffnet die Höhen für klare Artikulation.",
                "🎤 Dinámico (Fifine AM8, Shure, etc.): controla el retumbo por cercanía y abre los agudos para mayor nitidez.",
                "🎤 Dynamique (Fifine AM8, Shure, etc.) : réduit l'effet de proximité sourd et ouvre les aigus pour une diction nette."),
            MicrophoneType.LaptopWebcam => Loc.T(
                "💻 Ноутбук / Вебка: срезает низкий гул корпуса (105–120 Гц), убирает «эффект бочки» на расстоянии и усиливает разборчивость тихой речи.",
                "💻 Laptop / Webcam: cuts chassis fan hum (120 Hz), removes hollow room boxiness, and boosts distant speech clarity.",
                "💻 Ноутбук / Вебка: зрізає низький гул корпусу (120 Гц), прибирає «ефект бочки» на відстані та підсилює розбірливість тихого мовлення.",
                "💻 Notebook / Webkamera: ořízne hučení větráků šasi (120 Hz), odstraní „sudový“ zvuk z dálky a zvýrazní tichou řeč.",
                "💻 Laptop / Kamerka: odcina szum obudowy i wentylatorów (120 Hz), usuwa „pudełkowy” pogłos i wzmacnia cichą mowę.",
                "💻 Laptop / Webcam: filtert Lüfterbrummen (120 Hz), entfernt hohlen Raumklang und verstärkt leise Sprache auf Distanz.",
                "💻 Portátil / Webcam: corta el zumbido del ventilador (120 Hz), elimina el eco hueco y refuerza la claridad a distancia.",
                "💻 PC portable / Webcam : coupe le bourdonnement des ventilateurs (120 Hz), réduit la résonance creuse et clarifie la voix éloignée."),
            _ => Loc.T(
                "🎙 Конденсаторный (USB / студийный): убирает низкий гул стола и гулкость комнаты, а де-эссер мягко сдерживает яркие свистящие «с» и «ц».",
                "🎙 Condenser (USB / Studio): cleans low desk rumble and room boxiness while gently taming bright condenser sibilance ('s', 'sh').",
                "🎙 Конденсаторний (USB / студійний): прибирає низький гул столу та луну кімнати, а де-есер м'яко стримує яскраві свистячі «с» та «ц».",
                "🎙 Kondenzátorový (USB / studiový): čistí dunění stolu a ozvěnu místnosti, de-esser jemně krotí ostré sykavky „s“ a „c“.",
                "🎙 Pojemnościowy (USB / studyjny): usuwa drgania biurka i pogłos pokoju, a de-esser łagodzi jasne głoski syczące „s” i „c”.",
                "🎙 Kondensator (USB / Studio): bereinigt Tischrumpeln und Raumhall, während der De-Esser scharfe „s“-Laute sanft zähmt.",
                "🎙 Condensador (USB / estudio): limpia vibraciones de mesa y resonancia de sala mientras suaviza las «s» brillantes.",
                "🎙 Statique / USB : élimine les vibrations du bureau et la résonance de pièce tout en adoucissant les sifflantes brillantes.")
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

    private void RefreshEnrollmentSummary()
    {
        EnrollmentStatusText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
        if (!_audioEngine.Processor.TseEngine.IsModelLoaded)
        {
            EnrollmentStatusText.Text = $"⚠️ {_audioEngine.Processor.TseEngine.ModelDiagnostics}";
        }
        else if (_enrollment.IsEnrolled)
        {
            EnrollmentStatusText.Text = Loc.T(
                "✅ Голосовой профиль активен. Нейросеть выделяет ваш голос и отсекает постороннюю речь на фоне.",
                "✅ Voice profile active. Isolating your voice from background speech and ambient noise.",
                "✅ Голосовий профіль активний. Нейромережа виділяє ваш голос і відсікає стороннє мовлення на фоні.",
                "✅ Hlasový profil je aktivní. Neuronová síť izoluje váš hlas a potlačuje okolní řeč i hluk.",
                "✅ Profil głosowy aktywny. Sieć neuronowa izoluje Twój głos od rozmów i hałasu w tle.",
                "✅ Stimmprofil aktiv. Die KI isoliert Ihre Stimme von Hintergrundgesprächen und Lärm.",
                "✅ Perfil de voz activo. La IA aísla su voz de las conversaciones y el ruido de fondo.",
                "✅ Profil vocal actif. L'IA isole votre voix des conversations et du bruit ambiant.");
            EnrollVoiceBtn.Content = Loc.T(
                "🎙 Обновить образец голоса (12 сек)", "🎙 Update Voice Sample (12s)", "🎙 Оновити зразок голосу (12 сек)", "🎙 Aktualizovat vzorek hlasu (12 s)",
                "🎙 Zaktualizuj próbkę głosu (12 s)", "🎙 Stimmprobe erneuern (12 Sek.)", "🎙 Actualizar muestra de voz (12s)", "🎙 Mettre à jour l'échantillon (12 s)");
        }
        else
        {
            EnrollmentStatusText.Text = Loc.T(
                "Запишите короткий образец своего голоса (12 секунд), чтобы нейросеть выделяла именно ваш тембр среди окружающих разговоров и шума.",
                "Record a 12-second sample of your voice so the AI model can isolate your vocal profile from surrounding speech and noise.",
                "Запишіть короткий зразок свого голосу (12 секунд), щоб нейромережа виділяла саме ваш тембр серед навколишніх розмов і шуму.",
                "Nahrajte krátký vzorek svého hlasu (12 sekund), aby neuronová síť dokázala oddělit váš hlas od okolních rozhovorů a šumu.",
                "Nagraj 12-sekundową próbkę swojego głosu, aby model AI mógł oddzielić Twój głos od rozmów i szumu otoczenia.",
                "Nehmen Sie eine 12-sekündige Stimmprobe auf, damit das KI-Modell Ihre Stimme von Umgebungsgesprächen trennen kann.",
                "Grabe una muestra de 12 segundos de su voz para que la IA separe su timbre de las conversaciones y el ruido cercano.",
                "Enregistrez un échantillon de 12 secondes de votre voix pour que l'IA puisse isoler votre timbre du bruit ambiant.");
            EnrollVoiceBtn.Content = Loc.T(
                "🎙 Записать образец голоса (12 сек)", "🎙 Record Voice Sample (12s)", "🎙 Записати зразок голосу (12 сек)", "🎙 Nahrát vzorek hlasu (12 s)",
                "🎙 Nagraj próbkę głosu (12 s)", "🎙 Stimmprobe aufnehmen (12 Sek.)", "🎙 Grabar muestra de voz (12s)", "🎙 Enregistrer ma voix (12 s)");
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
            if (title != null) title.Text = Loc.T(
                "ИЗОЛЯЦИЯ ГОЛОСА АКТИВНА", "VOICE ISOLATION ACTIVE", "ІЗОЛЯЦІЯ ГОЛОСУ АКТИВНА", "IZOLACE HLASU AKTIVNÍ",
                "IZOLACJA GŁOSU AKTYWNA", "STIMMISOLIERUNG AKTIV", "AISLAMIENTO DE VOZ ACTIVO", "ISOLATION VOCALE ACTIVE");
            if (sub != null)
            {
                sub.Text = _enrollment.IsEnrolled
                    ? Loc.T(
                        "Активно выделение целевого голоса", "Target speaker isolation enabled", "Активне виділення цільового голосу", "Izolace cílového hlasu zapnuta",
                        "Włączona izolacja głosu docelowego", "Zielsprecher-Isolierung aktiviert", "Aislamiento de voz objetivo activo", "Isolation du locuteur cible activée")
                    : Loc.T(
                        "Создайте голосовой профиль слева", "Create a voice profile on the left", "Створіть голосовий профіль ліворуч", "Vytvořte hlasový profil vlevo",
                        "Utwórz profil głosowy po lewej", "Links ein Stimmprofil erstellen", "Cree un perfil de voz a la izquierda", "Créez un profil vocal à gauche");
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
            if (title != null) title.Text = Loc.T(
                "ОБРАБОТКА ПРИОСТАНОВЛЕНА", "PROCESSING PAUSED", "ОБРОБКУ ПРИЗУПИНЕНО", "ZPRACOVÁNÍ POZASTAVENO",
                "PRZETWARZANIE WSTRZYMANE", "VERARBEITUNG PAUSIERT", "PROCESAMIENTO EN PAUSA", "TRAITEMENT EN PAUSE");
            if (sub != null)
            {
                sub.Text = Loc.T(
                    "Сигнал микрофона передаётся напрямую", "Microphone audio passes through unfiltered", "Сигнал мікрофона передається напряму", "Signál mikrofonu prochází bez úprav",
                    "Dźwięk mikrofonu przechodzi bez filtracji", "Mikrofonsignal wird ungefiltert durchgeleitet", "El audio pasa directamente sin filtrar", "Le son du micro passe sans filtrage");
                sub.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
            }
            if (_trayIcon != null && _iconPaused != null) _trayIcon.Icon = _iconPaused;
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
        if (pillTxt != null) pillTxt.Text = Loc.T("ВКЛ", "ON", "УВІМК", "ZAP", "WŁ.", "EIN", "ON", "ON");
        if (pill != null)
            pill.Visibility = _settings.VoiceChangerEnabled ? Visibility.Visible : Visibility.Collapsed;

        if (_settings.VoiceChangerEnabled)
        {
            if (bd != null)
            {
                bd.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(42, 24, 78));
                bd.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(139, 92, 246));
            }
            string activeName = GetActiveVoicePresetDisplayName();
            if (title != null) title.Text = Loc.T(
                $"МОДУЛЯТОР ГОЛОСА: ВКЛЮЧЁН ({activeName})",
                $"VOICE CHANGER: ON ({activeName})",
                $"МОДУЛЯТОР ГОЛОСУ: УВІМКНЕНО ({activeName})",
                $"MĚNIČ HLASU: ZAPNUTO ({activeName})",
                $"MODULATOR GŁOSU: WŁĄCZONY ({activeName})",
                $"STIMMVERZERRER: AKTIV ({activeName})",
                $"MODULADOR DE VOZ: ACTIVO ({activeName})",
                $"MODULATEUR DE VOIX : ACTIVÉ ({activeName})");
            if (sub != null) sub.Text = Loc.T(
                "Эффект работает со сбалансированными настройками по умолчанию (нажмите, чтобы выключить)",
                "Preset active with tuned default settings (click here to turn off)",
                "Ефект працює зі збалансованими налаштуваннями (натисніть, щоб вимкнути)",
                "Efekt je aktivní s výchozím nastavením (kliknutím vypnete)",
                "Efekt działa z domyślnymi ustawieniami (kliknij, aby wyłączyć)",
                "Effekt mit Standardeinstellungen aktiv (zum Ausschalten klicken)",
                "Efecto activo con ajustes predeterminados (haga clic para apagar)",
                "Effet actif avec réglages par défaut (cliquez pour désactiver)");
        }
        else
        {
            if (bd != null)
            {
                bd.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(24, 31, 46));
                bd.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(71, 85, 105));
            }
            if (title != null) title.Text = Loc.T(
                "МОДУЛЯТОР ГОЛОСА: ВЫКЛЮЧЕН", "VOICE CHANGER: DISABLED", "МОДУЛЯТОР ГОЛОСУ: ВИМКНЕНО", "MĚNIČ HLASU: VYPNUTO",
                "MODULATOR GŁOSU: WYŁĄCZONY", "STIMMVERZERRER: AUS", "MODULADOR DE VOZ: DESACTIVADO", "MODULATEUR DE VOIX : DÉSACTIVÉ");
            if (sub != null) sub.Text = Loc.T(
                "Выберите любой готовый образ ниже — настройки уже подобраны по умолчанию",
                "Click any preset below — all effects are pre-tuned out of the box",
                "Оберіть будь-який готовий образ нижче — налаштування вже підібрані за замовчуванням",
                "Vyberte libovolný efekt níže — vše je předem optimálně nastaveno",
                "Wybierz dowolny efekt poniżej — wszystkie są gotowe do użycia",
                "Wählen Sie unten einen Effekt — alle Presets sind sofort einsatzbereit",
                "Elija cualquier efecto abajo — todos están preajustados por defecto",
                "Choisissez un effet ci-dessous — tous sont préréglés par défaut");
        }
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized || !IsVisible)
            return;

        UpdateMasterPowerVisuals();
        UpdateVoiceChangerVisuals();

        var tel = _audioEngine.Processor.Telemetry;
        string cpuLbl = Loc.T("ЦП", "CPU", "ЦП", "CPU", "CPU", "CPU", "CPU", "CPU");
        string latLbl = Loc.T("Задержка", "Latency", "Затримка", "Odezva", "Opóźnienie", "Latenz", "Latencia", "Latence");
        string msLbl = Loc.T("мс", "ms", "мс", "ms", "ms", "ms", "ms", "ms");
        PerfBadgeText.Text = $"{cpuLbl}: {tel.CpuUsagePercent:F1}%  •  {latLbl}: ~{tel.LatencyMs:F0} {msLbl}";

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
            ? (tel.IsRnNoiseActive ? "AI TSE + RNNoise" : "AI TSE: ON")
            : (_enrollment.IsEnrolled
                ? Loc.T("ИИ: Пауза", "AI: Paused", "ШІ: Пауза", "AI: Pauza", "AI: Pauza", "KI: Pause", "IA: Pausa", "IA : Pause")
                : Loc.T("Нет профиля", "No Profile", "Немає профілю", "Bez profilu", "Brak profilu", "Kein Profil", "Sin perfil", "Aucun profil"));
        string sign = tel.AgcGainDb >= 0 ? "+" : "";
        AiAgcBadgeText.Text = $"{engineLabel}  •  AGC: {sign}{tel.AgcGainDb:F1} dB";

        SuppressedStatusText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
        if (tel.IsOtherVoiceSuppressed)
        {
            SuppressedStatusText.Text = Loc.T(
                $"Подавлено: -{tel.SuppressionReductionDb:F0} дБ (фон {tel.SuppressedOtherDb:F0} дБ)",
                $"Suppressed: -{tel.SuppressionReductionDb:F0} dB (floor {tel.SuppressedOtherDb:F0} dB)",
                $"Подавлено: -{tel.SuppressionReductionDb:F0} дБ (фон {tel.SuppressedOtherDb:F0} дБ)",
                $"Potlačeno: -{tel.SuppressionReductionDb:F0} dB (pozadí {tel.SuppressedOtherDb:F0} dB)",
                $"Stłumiono: -{tel.SuppressionReductionDb:F0} dB (tło {tel.SuppressedOtherDb:F0} dB)",
                $"Gedämpft: -{tel.SuppressionReductionDb:F0} dB (Raum {tel.SuppressedOtherDb:F0} dB)",
                $"Suprimido: -{tel.SuppressionReductionDb:F0} dB (fondo {tel.SuppressedOtherDb:F0} dB)",
                $"Atténué : -{tel.SuppressionReductionDb:F0} dB (fond {tel.SuppressedOtherDb:F0} dB)");
        }
        else
        {
            SuppressedStatusText.Text = tel.SuppressedOtherDb > -52f
                ? Loc.T(
                    $"Фон: {tel.SuppressedOtherDb:F0} дБ", $"Ambient: {tel.SuppressedOtherDb:F0} dB", $"Фон: {tel.SuppressedOtherDb:F0} дБ", $"Pozadí: {tel.SuppressedOtherDb:F0} dB",
                    $"Tło: {tel.SuppressedOtherDb:F0} dB", $"Umgebung: {tel.SuppressedOtherDb:F0} dB", $"Fondo: {tel.SuppressedOtherDb:F0} dB", $"Ambiance : {tel.SuppressedOtherDb:F0} dB")
                : Loc.T(
                    "Фоновый шум отсутствует", "Low ambient floor", "Фоновий шум відсутній", "Tiché pozadí",
                    "Brak szumu w tle", "Ruhiger Hintergrund", "Sin ruido de fondo", "Fond sonore calme");
        }

        if (!string.IsNullOrEmpty(_audioEngine.ActiveError))
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(244, 63, 94));
            LiveStateText.Text = _audioEngine.ActiveError;
        }
        else if (!_settings.FilterEnabled)
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184));
            LiveStateText.Text = Loc.T(
                "Фильтрация приостановлена", "Filtering paused", "Фільтрацію призупинено", "Filtrace pozastavena",
                "Filtrowanie wstrzymane", "Filterung pausiert", "Filtrado en pausa", "Filtrage en pause");
        }
        else if (!_enrollment.IsEnrolled)
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 158, 11));
            LiveStateText.Text = Loc.T(
                "Запишите образец голоса для запуска ИИ-изоляции", "Record a voice sample to enable AI isolation", "Запишіть зразок голосу для запуску ШІ-ізоляції", "Nahrajte vzorek hlasu pro spuštění AI izolace",
                "Nagraj próbkę głosu, aby włączyć izolację AI", "Stimmprobe aufnehmen, um KI-Isolierung zu starten", "Grabe una muestra de voz para activar la IA", "Enregistrez votre voix pour activer l'isolation IA");
        }
        else if (tel.IsUserSpeaking)
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            LiveStateText.Text = Loc.T(
                "Передача вашего голоса", "Voice detected — transmitting cleanly", "Передача вашого голосу", "Přenos vašeho hlasu",
                "Przesyłanie Twojego głosu", "Ihre Stimme wird klar übertragen", "Transmitiendo su voz limpia", "Transmission claire de votre voix");
        }
        else if (tel.IsOtherVoiceSuppressed)
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(56, 189, 248));
            LiveStateText.Text = Loc.T(
                "Фоновая речь и шум подавлены", "Background speech & noise suppressed", "Фонове мовлення та шум подавлено", "Okolní řeč a hluk potlačeny",
                "Rozmowy i hałas w tle wyciszone", "Hintergrundsprache & Lärm unterdrückt", "Voces y ruido de fondo suprimidos", "Bruit et voix de fond supprimés");
        }
        else
        {
            LiveStateDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139));
            LiveStateText.Text = Loc.T(
                "Ожидание речи", "Standby — clean audio stream", "Очікування мовлення", "Čekání na řeč",
                "Oczekiwanie na mowę", "Bereit — sauberer Audiostream", "En espera de voz", "En attente de parole");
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
            RecordAbBtn.Content = Loc.T(
                $"⏺ Запись... {remSec} сек ({ab:F0}%)", $"⏺ Recording... {remSec}s ({ab:F0}%)", $"⏺ Запис... {remSec} сек ({ab:F0}%)", $"⏺ Nahrávání... {remSec} s ({ab:F0}%)",
                $"⏺ Nagrywanie... {remSec} s ({ab:F0}%)", $"⏺ Aufnahme... {remSec}s ({ab:F0}%)", $"⏺ Grabando... {remSec}s ({ab:F0}%)", $"⏺ Enregistrement... {remSec} s ({ab:F0}%)");
            AbStatusText.Text = Loc.T(
                "Говорите в микрофон...", "Speak into your microphone...", "Говоріть у мікрофон...", "Mluvte do mikrofonu...",
                "Mów do mikrofonu...", "Sprechen Sie ins Mikrofon...", "Hable al micrófono...", "Parlez dans le micro...");
        }
        else if (RecordAbBtn.Content is string rs && rs.StartsWith("⏺"))
        {
            RecordAbBtn.Content = Loc.T(
                "🔴 Записать тест (10 сек)", "🔴 Record Test (10s)", "🔴 Записати тест (10 сек)", "🔴 Nahrát test (10 s)",
                "🔴 Nagraj test (10 s)", "🔴 Test aufnehmen (10s)", "🔴 Grabar prueba (10s)", "🔴 Enregistrer (10 s)");
            var (raw, clean) = _audioEngine.Processor.GetAbTestBuffers();
            bool has = raw != null && clean != null;
            PlayRawBtn.IsEnabled = has;
            PlayCleanBtn.IsEnabled = has;
            AbStatusText.Text = Loc.T(
                "Тест записан (10 сек)", "10s sample ready", "Тест записано (10 сек)", "Test nahrán (10 s)",
                "Nagranie gotowe (10 s)", "10s-Aufnahme bereit", "Muestra lista (10 s)", "Test prêt (10 s)");
        }
    }

    // --- Window & System Tray Lifecycle ---

    private void Window_StateChanged(object sender, EventArgs e)
    {
        bool isMax = WindowState == WindowState.Maximized;
        RootWindowBorder.Margin = isMax ? new Thickness(7) : new Thickness(0);
        RootWindowBorder.BorderThickness = isMax ? new Thickness(0) : new Thickness(1.2);
        MaxRestoreBtn.Content = isMax ? "❐" : "□";

        var chrome = System.Windows.Shell.WindowChrome.GetWindowChrome(this);
        if (chrome != null)
        {
            chrome.ResizeBorderThickness = isMax ? new Thickness(0) : new Thickness(6);
            chrome.CaptionHeight = isMax ? 57 : 44;
            chrome.CornerRadius = isMax ? new CornerRadius(0) : new CornerRadius(14);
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
        if (_suppressUiEvents || !IsLoaded) return;

        _settings.StudioTonePolish = StudioToneCheck.IsChecked == true;

        UpdateSliderLabels();
        _audioEngine.Processor.UpdateSettings(_settings);
        SaveConfiguration();
    }

    private void CloseToTrayCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded) return;
        bool val = CloseToTrayCheck.IsChecked == true;
        _settings.MinimizeToTrayOnClose = val;
        _suppressUiEvents = true;
        SettingsCloseToTrayCheck.IsChecked = val;
        _suppressUiEvents = false;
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
            ok
                ? Loc.T("Голосовой профиль создан", "Voice Profile Created", "Голосовий профіль створено", "Hlasový profil vytvořen",
                        "Profil głosowy utworzony", "Stimmprofil erstellt", "Perfil de voz creado", "Profil vocal créé")
                : Loc.T("Повторите запись", "Recording Incomplete", "Повторіть запис", "Opakujte nahrávání",
                        "Powtórz nagranie", "Aufnahme wiederholen", "Repita la grabación", "Réessayez l'enregistrement"),
            msg,
            "OK");
    }

    private void ResetEnrollmentBtn_Click(object sender, RoutedEventArgs e)
    {
        ShowDarkDialog(
            Loc.T(
                "Сброс голосового профиля", "Reset Voice Profile", "Скидання голосового профілю", "Obnovení hlasového profilu",
                "Reset profilu głosowego", "Stimmprofil zurücksetzen", "Restablecer perfil de voz", "Réinitialiser le profil vocal"),
            Loc.T(
                "Удалить сохранённый голосовой профиль, чтобы записать образец заново?",
                "Delete your saved voice profile so you can record a fresh voice sample?",
                "Видалити збережений голосовий профіль, щоб записати зразок заново?",
                "Smazat uložený hlasový profil, abyste mohli nahrát nový vzorek hlasu?",
                "Usunąć zapisany profil głosowy, aby nagrać nową próbkę?",
                "Gespeichertes Stimmprofil löschen, um eine neue Probe aufzunehmen?",
                "¿Eliminar el perfil de voz guardado para grabar una nueva muestra?",
                "Supprimer le profil vocal enregistré pour faire un nouvel enregistrement ?"),
            Loc.T("Удалить", "Delete", "Видалити", "Smazat", "Usuń", "Löschen", "Eliminar", "Supprimer"),
            onPrimary: () =>
            {
                _audioEngine.Processor.ResetEnrollment();
                _enrollment = new NeuralVoiceEnrollment();
                AppStorage.DeleteSavedFiles();
                SaveConfiguration();

                RefreshEnrollmentSummary();
                UpdateMasterPowerVisuals();
            },
            secondaryText: Loc.T("Отмена", "Cancel", "Скасувати", "Zrušit", "Anuluj", "Abbrechen", "Cancelar", "Annuler"));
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
            string onTxt = Loc.T(
                "🎧 Прослушивание: ВКЛ", "🎧 Listen: ON", "🎧 Прослуховування: УВІМК", "🎧 Odposlech: ZAP",
                "🎧 Odsłuch: WŁ.", "🎧 Mithören: EIN", "🎧 Escuchar: ON", "🎧 Écoute : ON");
            MonitorToggleBtn.Content = onTxt;
            MonitorToggleBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            VcMonitorBtn.Content = onTxt;
            VcMonitorBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            AbStatusText.Text = Loc.T(
                "Мониторинг активен", "Sidetone active", "Моніторинг активний", "Odposlech aktivní",
                "Odsłuch aktywny", "Mithören aktiv", "Monitoreo activo", "Écoute active");
        }
        else
        {
            string offTxt = Loc.T(
                "🎧 Прослушивание: ВЫКЛ", "🎧 Listen: OFF", "🎧 Прослуховування: ВИМК", "🎧 Odposlech: VYP",
                "🎧 Odsłuch: WYŁ.", "🎧 Mithören: AUS", "🎧 Escuchar: OFF", "🎧 Écoute : OFF");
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
        RecordAbBtn.Content = Loc.T(
            "⏺ Запись... 10 сек (0%)", "⏺ Recording... 10s (0%)", "⏺ Запис... 10 сек (0%)", "⏺ Nahrávání... 10 s (0%)",
            "⏺ Nagrywanie... 10 s (0%)", "⏺ Aufnahme... 10s (0%)", "⏺ Grabando... 10s (0%)", "⏺ Enregistrement... 10 s (0%)");
    }

    private void PlayRawBtn_Click(object sender, RoutedEventArgs e)
    {
        var (raw, _) = _audioEngine.Processor.GetAbTestBuffers();
        if (raw == null) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        AbStatusText.Text = PlayRawBtn.Content?.ToString() ?? "";
        _audioEngine.PlayClipToMonitor(raw);
    }

    private void PlayCleanBtn_Click(object sender, RoutedEventArgs e)
    {
        var (_, clean) = _audioEngine.Processor.GetAbTestBuffers();
        if (clean == null) return;
        _audioEngine.MonitorEnabled = false;
        SyncMonitorButtonsVisual();
        AbStatusText.Text = PlayCleanBtn.Content?.ToString() ?? "";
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
        GitHubAutoUpdater.CleanupOldTempDownloads();

        _ = CheckGitHubUpdateOnStartupAsync();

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

    private async Task CheckGitHubUpdateOnStartupAsync()
    {
        var update = await GitHubAutoUpdater.CheckForUpdateAsync();
        if (update == null)
            return;

        _pendingUpdateInfo = update;
        await HandleDiscoveredUpdateAsync(update);
    }

    private async Task HandleDiscoveredUpdateAsync(GitHubUpdateInfo update)
    {
        _pendingUpdateInfo = update;
        _userPostponedAutoUpdate = false;

        PostponeAutoUpdateBtn.IsEnabled = true;
        PostponeAutoUpdateBtn.Content = Loc.T(
            "Обновить позже", "Update Later", "Оновити пізніше", "Aktualizovat později",
            "Aktualizuj później", "Später aktualisieren", "Actualizar más tarde", "Mettre à jour plus tard");
        UpdateNowBtn.Content = Loc.T(
            "Обновить сейчас", "Update Now", "Оновити зараз", "Aktualizovat nyní",
            "Aktualizuj teraz", "Jetzt aktualisieren", "Actualizar ahora", "Mettre à jour maintenant");

        if (_settings.AutoUpdateEnabled)
        {
            // Auto-Update ON: automatically download & install right away
            await StartUpdateDownloadAndInstallAsync(update);
        }
        else
        {
            // Auto-Update OFF: ask the user "Update Now" or "Update Later" before downloading anything
            AutoUpdateTitle.Text = Loc.T(
                $"🔔 Доступно обновление SoloVoice AI v{update.DisplayVersion}",
                $"🔔 Update Available: SoloVoice AI v{update.DisplayVersion}",
                $"🔔 Доступне оновлення SoloVoice AI v{update.DisplayVersion}",
                $"🔔 Je k dispozici aktualizace SoloVoice AI v{update.DisplayVersion}",
                $"🔔 Dostępna aktualizacja SoloVoice AI v{update.DisplayVersion}",
                $"🔔 Update verfügbar: SoloVoice AI v{update.DisplayVersion}",
                $"🔔 Actualización disponible: SoloVoice AI v{update.DisplayVersion}",
                $"🔔 Mise à jour disponible : SoloVoice AI v{update.DisplayVersion}");

            AutoUpdateDesc.Text = Loc.T(
                $"На GitHub вышла новая версия v{update.DisplayVersion}. Обновить программу сейчас или отложить до следующего запуска? Ваш голосовой профиль и все настройки сохранятся.",
                $"A new version (v{update.DisplayVersion}) is available on GitHub. Would you like to update now or update later? Your voice profile and settings will be preserved.",
                $"На GitHub вийшла нова версія v{update.DisplayVersion}. Оновити програму зараз чи відкласти на потім? Ваш голосовий профіль та всі налаштування збережуться.",
                $"Na GitHubu je k dispozici nová verze v{update.DisplayVersion}. Chcete aplikaci aktualizovat nyní, nebo později? Váš hlasový profil i nastavení zůstanou zachovány.",
                $"Na GitHubie dostępna jest nowa wersja v{update.DisplayVersion}. Zaktualizować teraz czy później? Twój profil głosowy i ustawienia zostaną zachowane.",
                $"Auf GitHub ist Version v{update.DisplayVersion} verfügbar. Möchten Sie jetzt oder später aktualisieren? Ihr Stimmprofil und alle Einstellungen bleiben erhalten.",
                $"Hay una nueva versión (v{update.DisplayVersion}) en GitHub. ¿Desea actualizar ahora o más tarde? Su perfil de voz y ajustes se conservarán.",
                $"Une nouvelle version (v{update.DisplayVersion}) est disponible sur GitHub. Voulez-vous mettre à jour maintenant ou plus tard ? Votre profil vocal sera conservé.");

            AutoUpdateProgressPanel.Visibility = Visibility.Collapsed;
            UpdateNowBtn.Visibility = Visibility.Visible;

            if (CableModal.Visibility != Visibility.Visible)
            {
                AutoUpdateModal.Visibility = Visibility.Visible;
            }
            else
            {
                _userPostponedAutoUpdate = true;
                HeaderUpdateBtn.Content = Loc.T(
                    $"⬇ Обновить до v{update.DisplayVersion}", $"⬇ Update to v{update.DisplayVersion}", $"⬇ Оновити до v{update.DisplayVersion}", $"⬇ Aktualizovat na v{update.DisplayVersion}",
                    $"⬇ Aktualizuj do v{update.DisplayVersion}", $"⬇ Update auf v{update.DisplayVersion}", $"⬇ Actualizar a v{update.DisplayVersion}", $"⬇ Mettre à jour v{update.DisplayVersion}");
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

        AutoUpdateTitle.Text = Loc.T(
            $"⬇ Обновление SoloVoice AI до v{update.DisplayVersion}",
            $"⬇ Updating SoloVoice AI to v{update.DisplayVersion}",
            $"⬇ Оновлення SoloVoice AI до v{update.DisplayVersion}",
            $"⬇ Aktualizace SoloVoice AI na v{update.DisplayVersion}",
            $"⬇ Aktualizacja SoloVoice AI do v{update.DisplayVersion}",
            $"⬇ Update SoloVoice AI auf v{update.DisplayVersion}",
            $"⬇ Actualizando SoloVoice AI a v{update.DisplayVersion}",
            $"⬇ Mise à jour de SoloVoice AI vers v{update.DisplayVersion}");

        AutoUpdateDesc.Text = Loc.T(
            "Идёт скачивание новой версии с GitHub. После загрузки программа сама обновится за пару секунд и перезапустится с сохранением вашего голосового профиля и всех настроек.",
            "Downloading the new release from GitHub. Once finished, SoloVoice AI will update in-place and restart while keeping your voice profile and settings.",
            "Триває завантаження нової версії з GitHub. Після завантаження програма сама оновиться за кілька секунд і перезапуститься зі збереженням вашого голосового профілю та налаштувань.",
            "Probíhá stahování nové verze z GitHubu. Po stažení se aplikace během pár sekund sama aktualizuje a restartuje se zachováním hlasového profilu a nastavení.",
            "Pobieranie nowej wersji z GitHuba. Po pobraniu program zaktualizuje się i uruchomi ponownie z zachowaniem profilu głosowego i ustawień.",
            "Die neue Version wird von GitHub geladen. Danach aktualisiert sich SoloVoice AI automatisch und startet neu — Ihr Stimmprofil bleibt erhalten.",
            "Descargando la nueva versión desde GitHub. Al finalizar, se actualizará y reiniciará conservando su perfil de voz y ajustes.",
            "Téléchargement de la nouvelle version depuis GitHub. SoloVoice AI se mettra ensuite à jour et redémarrera en conservant votre profil vocal.");

        UpdateNowBtn.Visibility = Visibility.Collapsed;
        AutoUpdateProgressPanel.Visibility = Visibility.Visible;
        AutoUpdateStatusText.Text = Loc.T(
            "Подключение к GitHub...", "Connecting to GitHub...", "Підключення до GitHub...", "Připojování ke GitHubu...",
            "Łączenie z GitHubem...", "Verbinde mit GitHub...", "Conectando con GitHub...", "Connexion à GitHub...");
        AutoUpdatePercentText.Text = "0%";
        AutoUpdateProgressBar.Value = 0;

        if (CableModal.Visibility != Visibility.Visible)
        {
            AutoUpdateModal.Visibility = Visibility.Visible;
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
            AutoUpdateStatusText.Text = Loc.T(
                $"Скачивание обновления: {p.DownloadedMb:F1} / {p.TotalMb:F1} МБ",
                $"Downloading update: {p.DownloadedMb:F1} / {p.TotalMb:F1} MB",
                $"Завантаження оновлення: {p.DownloadedMb:F1} / {p.TotalMb:F1} МБ",
                $"Stahování aktualizace: {p.DownloadedMb:F1} / {p.TotalMb:F1} MB",
                $"Pobieranie aktualizacji: {p.DownloadedMb:F1} / {p.TotalMb:F1} MB",
                $"Update wird geladen: {p.DownloadedMb:F1} / {p.TotalMb:F1} MB",
                $"Descargando actualización: {p.DownloadedMb:F1} / {p.TotalMb:F1} MB",
                $"Téléchargement : {p.DownloadedMb:F1} / {p.TotalMb:F1} Mo");

            if (_userPostponedAutoUpdate && _downloadedUpdateExePath == null)
            {
                HeaderUpdateBtn.Content = $"⬇ v{update.DisplayVersion} ({p.Percent}%)";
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
                HeaderUpdateBtn.Content = Loc.T(
                    $"⬇ Установить v{update.DisplayVersion}", $"⬇ Install v{update.DisplayVersion}", $"⬇ Встановити v{update.DisplayVersion}", $"⬇ Nainstalovat v{update.DisplayVersion}",
                    $"⬇ Zainstaluj v{update.DisplayVersion}", $"⬇ Installieren v{update.DisplayVersion}", $"⬇ Instalar v{update.DisplayVersion}", $"⬇ Installer v{update.DisplayVersion}");
                HeaderUpdateBtn.Visibility = Visibility.Visible;
                return;
            }

            AutoUpdateStatusText.Text = Loc.T(
                "Обновление скачано! Установка и перезапуск...",
                "Download complete! Installing update and restarting...",
                "Оновлення завантажено! Встановлення та перезапуск...",
                "Aktualizace stažena! Instalace a restartování...",
                "Pobrano! Instalacja i ponowne uruchomienie...",
                "Download abgeschlossen! Update wird installiert...",
                "¡Descarga completa! Instalando y reiniciando...",
                "Téléchargement terminé ! Installation et redémarrage...");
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
            HeaderUpdateBtn.Content = _downloadedUpdateExePath != null
                ? Loc.T(
                    $"⬇ Установить v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Install v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Встановити v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Nainstalovat v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Zainstaluj v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Installieren v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Instalar v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Installer v{_pendingUpdateInfo.DisplayVersion}")
                : Loc.T(
                    $"⬇ Обновить до v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Update to v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Оновити до v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Aktualizovat na v{_pendingUpdateInfo.DisplayVersion}",
                    $"⬇ Aktualizuj do v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Update auf v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Actualizar a v{_pendingUpdateInfo.DisplayVersion}", $"⬇ Mettre à jour v{_pendingUpdateInfo.DisplayVersion}");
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
        RestoreRealMicInWindowsSafe();
        if (GitHubAutoUpdater.LaunchSilentUpdater(installerExePath))
        {
            ExitApplication();
        }
        else
        {
            AutoUpdateModal.Visibility = Visibility.Collapsed;
            PostponeAutoUpdateBtn.IsEnabled = true;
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
            ? Loc.T("1. Виртуальный аудиокабель подключён", "1. Virtual Audio Cable Connected", "1. Віртуальний аудіокабель підключено", "1. Virtuální zvukový kabel připojen",
                    "1. Wirtualny kabel audio podłączony", "1. Virtuelles Audiokabel verbunden", "1. Cable de audio virtual conectado", "1. Câble audio virtuel connecté")
            : Loc.T("1. Установка виртуального аудиокабеля VB-Cable", "1. Install VB-Audio Virtual Cable", "1. Встановлення віртуального аудіокабелю VB-Cable", "1. Instalace virtuálního kabelu VB-Cable",
                    "1. Instalacja wirtualnego kabla VB-Cable", "1. Virtuelles Audiokabel VB-Cable installieren", "1. Instalar cable virtual VB-Cable", "1. Installer le câble virtuel VB-Cable");
        VbInstallStatusText.Text = hasCable
            ? Loc.T("Обработанный звук автоматически передаётся в виртуальный микрофон.", "Processed voice audio is routed to the virtual microphone automatically.",
                    "Оброблений звук автоматично передається у віртуальний мікрофон.", "Zpracovaný zvuk je automaticky směrován do virtuálního mikrofonu.",
                    "Przetworzony dźwięk jest automatycznie kierowany do wirtualnego mikrofonu.", "Bearbeitetes Audio wird automatisch an das virtuelle Mikrofon geleitet.",
                    "El audio procesado se envía automáticamente al micrófono virtual.", "Le son traité est envoyé automatiquement vers le micro virtuel.")
            : Loc.T("Выполняется автоматическая загрузка и установка драйвера...", "Automatically downloading and installing the virtual audio driver...",
                    "Виконується автоматичне завантаження та встановлення драйвера...", "Probíhá automatické stahování a instalace ovladače...",
                    "Trwa automatyczne pobieranie i instalacja sterownika...", "Treiber wird automatisch heruntergeladen und installiert...",
                    "Descargando e instalando automáticamente el controlador...", "Téléchargement et installation automatiques du pilote...");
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
        VbInstallStatusText.Text = Loc.T(
            "Настройки звука Windows обновлены: активен виртуальный микрофон.",
            "Windows audio configured: virtual microphone is now set as default input.",
            "Налаштування звуку Windows оновлено: активний віртуальний мікрофон.",
            "Nastavení zvuku Windows aktualizováno: virtuální mikrofon je nyní výchozí.",
            "Skonfigurowano dźwięk Windows: wirtualny mikrofon jest teraz domyślny.",
            "Windows-Audio konfiguriert: Virtuelles Mikrofon ist jetzt Standardeingang.",
            "Audio de Windows configurado: el micrófono virtual está activo.",
            "Audio Windows configuré : le micro virtuel est défini par défaut.");
    }

    private void RestoreRealMicDefaultBtn_Click(object sender, RoutedEventArgs e)
    {
        _windowsMicRestoredOnExit = false;
        RestoreRealMicInWindowsSafe();
        _windowsMicRestoredOnExit = false;
        VbInstallStatusText.Text = Loc.T(
            "В качестве устройства ввода Windows восстановлен ваш основной микрофон.",
            "Your physical microphone has been restored as the Windows default input.",
            "Як пристрій вводу Windows відновлено ваш основний мікрофон.",
            "Váš fyzický mikrofon byl obnoven jako výchozí vstup Windows.",
            "Przywrócono fizyczny mikrofon jako domyślne wejście Windows.",
            "Ihr physisches Mikrofon wurde als Windows-Standardeingang wiederhergestellt.",
            "Se ha restaurado su micrófono físico como entrada predeterminada de Windows.",
            "Votre microphone physique a été restauré par défaut dans Windows.");
    }

    private void OpenWinSoundBtn_Click(object sender, RoutedEventArgs e) => VbCableInstaller.OpenWindowsSoundSettings();
    private void OpenVbWebsiteBtn_Click(object sender, RoutedEventArgs e) => VbCableInstaller.OpenOfficialWebsite();
}
