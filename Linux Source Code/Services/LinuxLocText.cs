namespace SoloVoice.Services;

/// <summary>
/// Provides Linux-native PipeWire / PulseAudio ("SoloVoice AI Microphone") localized strings
/// across all 26 supported languages without altering the shared Windows VB-Cable catalog.
/// Eliminates all references to "CABLE Output", "CABLE Input", "VB-Cable", "virtual cable", or "Windows".
/// </summary>
public static class LinuxLocText
{
    public const string MicName = "SoloVoice AI Microphone";

    public static string GetVirtualMicActive() => Loc.CurrentCode switch
    {
        "ru" => $"Виртуальный микрофон активен. В программах используйте микрофон «По умолчанию» или «{MicName}».",
        "uk" => $"Віртуальний мікрофон активний. У програмах використовуйте мікрофон «За замовчуванням» або «{MicName}».",
        "en" => $"Virtual microphone active. Set your app microphone to 'Default' or '{MicName}'.",
        "cs" => $"Virtuální mikrofon je aktivní. V aplikacích nechte mikrofon „Výchozí“ nebo vyberte „{MicName}“.",
        "sk" => $"Virtuálny mikrofón je aktívny. V aplikáciách nechajte mikrofón „Predvolené“ alebo vyberte „{MicName}“.",
        "pl" => $"Wirtualny mikrofon aktywny. W aplikacjach ustaw mikrofon „Domyślne” lub „{MicName}”.",
        "de" => $"Virtuelles Mikrofon aktiv. Stellen Sie in Apps das Mikrofon auf „Standard“ oder „{MicName}“.",
        "fr" => $"Micro virtuel actif. Utilisez le micro « Par défaut » ou « {MicName} » dans vos applications.",
        "es" => $"Micrófono virtual activo. Use el micrófono «Predeterminado» o «{MicName}» en sus aplicaciones.",
        "it" => $"Microfono virtuale attivo. Usa il microfono «Predefinito» o «{MicName}» nelle app.",
        "pt" => $"Microfone virtual ativo. Use o microfone «Predefinido» ou «{MicName}» nas aplicações.",
        "nl" => $"Virtuele microfoon actief. Stel uw app-microfoon in op 'Standaard' of '{MicName}'.",
        "ro" => $"Microfon virtual activ. Lăsați microfonul pe «Implicit» sau alegeți «{MicName}».",
        "hu" => $"Virtuális mikrofon aktív. Állítsa a mikrofont „Alapértelmezett” vagy „{MicName}” értékre.",
        "el" => $"Εικονικό μικρόφωνο ενεργό. Επιλέξτε μικρόφωνο «Προεπιλογή» ή «{MicName}» στις εφαρμογές.",
        "bg" => $"Виртуалният микрофон е активен. В приложенията задайте микрофон „По подразбиране“ или „{MicName}“.",
        "hr" => $"Virtualni mikrofon aktivan. U aplikacijama postavite mikrofon na „Zadano” ili „{MicName}”.",
        "sl" => $"Navidezni mikrofon je aktiven. V aplikacijah nastavite mikrofon na »Privzeto« ali »{MicName}«.",
        "lt" => $"Virtualus mikrofonas aktyvus. Programose nustatykite mikrofoną „Numatytasis“ arba „{MicName}“.",
        "lv" => $"Virtuālais mikrofons aktīvs. Lietotnēs iestatiet mikrofonu “Noklusējuma” vai “{MicName}”.",
        "et" => $"Virtuaalne mikrofon aktiivne. Valige rakendustes mikrofoniks „Vaikimisi” või „{MicName}”.",
        "fi" => $"Virtuaalimikrofoni käytössä. Aseta sovellusten mikrofoniksi ”Oletus” tai ”{MicName}”.",
        "sv" => $"Virtuell mikrofon aktiv. Ställ in mikrofonen i appar på ”Standard” eller ”{MicName}”.",
        "da" => $"Virtuel mikrofon aktiv. Indstil mikrofon i apps til 'Standard' eller '{MicName}'.",
        "mt" => $"Mikrofonu virtwali attiv. Issettja l-mikrofonu fuq 'Default' jew '{MicName}'.",
        "ga" => $"Micreafón fíorúil gníomhach. Socraigh micreafón d'fheidhmchláir ar 'Réamhshocrú' nó '{MicName}'.",
        _ => $"Virtual microphone active. Set your app microphone to 'Default' or '{MicName}'."
    };

    public static string GetTestModeOption() => Loc.CurrentCode switch
    {
        "ru" => "— Режим тестирования (без виртуального микрофона) —",
        "uk" => "— Режим тестування (без віртуального мікрофона) —",
        "en" => "— Test Mode Only (no virtual microphone selected) —",
        "cs" => "— Pouze testovací režim (bez virtuálního mikrofonu) —",
        "sk" => "— Iba testovací režim (bez virtuálneho mikrofónu) —",
        "pl" => "— Tryb testowy (bez wirtualnego mikrofonu) —",
        "de" => "— Nur Testmodus (kein virtuelles Mikrofon) —",
        "fr" => "— Mode test uniquement (sans micro virtuel) —",
        "es" => "— Solo modo de prueba (sin micrófono virtual) —",
        "it" => "— Solo modalità test (nessun microfono virtuale) —",
        "pt" => "— Apenas modo de teste (sem microfone virtual) —",
        "nl" => "— Alleen testmodus (geen virtuele microfoon) —",
        "ro" => "— Doar mod test (fără microfon virtual) —",
        "hu" => "— Csak tesztmód (virtuális mikrofon nélkül) —",
        "el" => "— Μόνο λειτουργία δοκιμής (χωρίς εικονικό μικρόφωνο) —",
        "bg" => "— Режим на тестване (без виртуален микрофон) —",
        "hr" => "— Samo testni način (bez virtualnog mikrofona) —",
        "sl" => "— Samo testni način (brez navideznega mikrofona) —",
        "lt" => "— Tik testavimo režimas (be virtualaus mikrofono) —",
        "lv" => "— Tikai testa režīms (bez virtuālā mikrofona) —",
        "et" => "— Ainult testrežiim (virtuaalmikrofonita) —",
        "fi" => "— Vain testitila (ei virtuaalimikrofonia) —",
        "sv" => "— Endast testläge (ingen virtuell mikrofon vald) —",
        "da" => "— Kun testtilstand (ingen virtuel mikrofon valgt) —",
        "mt" => "— Modalità tat-Test Biss (ebda mikrofonu virtwali) —",
        "ga" => "— Mód Tástála Amháin (gan micreafón fíorúil) —",
        _ => "— Test Mode Only (no virtual microphone selected) —"
    };

    public static string GetVirtualMicMissing() => Loc.CurrentCode switch
    {
        "ru" => "Виртуальный микрофон не активен. Нажмите «Настроить» для автоматического включения.",
        "uk" => "Віртуальний мікрофон не активний. Натисніть «Налаштувати» для автоматичного увімкнення.",
        "en" => "Virtual microphone not active. Click 'Setup' for automatic configuration.",
        "cs" => "Virtuální mikrofon není aktivní. Klikněte na „Nastavit“ pro automatickou konfiguraci.",
        "sk" => "Virtuálny mikrofón nie je aktívny. Kliknite na „Nastaviť“ pre automatickú konfiguráciu.",
        "pl" => "Wirtualny mikrofon nie jest aktywny. Kliknij „Konfiguruj”, aby włączyć automatycznie.",
        "de" => "Virtuelles Mikrofon nicht aktiv. Klicken Sie auf „Einrichten“ zur automatischen Aktivierung.",
        "fr" => "Micro virtuel inactif. Cliquez sur « Configurer » pour l'activation automatique.",
        "es" => "Micrófono virtual no activo. Pulse «Configurar» para activarlo automáticamente.",
        "it" => "Microfono virtuale non attivo. Clicca su «Configura» per l'attivazione automatica.",
        "pt" => "Microfone virtual inativo. Clique em «Configurar» para ativação automática.",
        "nl" => "Virtuele microfoon niet actief. Klik op 'Instellen' voor automatische configuratie.",
        "ro" => "Microfonul virtual nu este activ. Apăsați «Configurare» pentru activare automată.",
        "hu" => "A virtuális mikrofon nem aktív. Kattintson a „Beállítás” gombra az aktiváláshoz.",
        "el" => "Το εικονικό μικρόφωνο δεν είναι ενεργό. Πατήστε «Ρύθμιση» για αυτόματη ενεργοποίηση.",
        "bg" => "Виртуалният микрофон не е активен. Натиснете „Настрой“ за автоматично включване.",
        "hr" => "Virtualni mikrofon nije aktivan. Kliknite „Postavi” za automatsko uključivanje.",
        "sl" => "Navidezni mikrofon ni aktiven. Kliknite »Nastavi« za samodejni vklop.",
        "lt" => "Virtualus mikrofonas neaktyvus. Spustelėkite „Nustatyti“ automatiniam įjungimui.",
        "lv" => "Virtuālais mikrofons nav aktīvs. Spiediet “Iestatīt” automātiskai ieslēgšanai.",
        "et" => "Virtuaalne mikrofon pole aktiivne. Klõpsake „Seadista” automaatseks lubamiseks.",
        "fi" => "Virtuaalimikrofoni ei ole käytössä. Ota käyttöön napsauttamalla ”Määritä”.",
        "sv" => "Virtuell mikrofon är inte aktiv. Klicka på ”Konfigurera” för automatisk aktivering.",
        "da" => "Virtuel mikrofon ikke aktiv. Klik på 'Opsæt' for automatisk aktivering.",
        "mt" => "Mikrofonu virtwali mhux attiv. Ikklikkja 'Issettja' għal konfigurazzjoni awtomatika.",
        "ga" => "Micreafón fíorúil neamhghníomhach. Cliceáil 'Cumraigh' le haghaidh cumraíochta uathoibríche.",
        _ => "Virtual microphone not active. Click 'Setup' for automatic configuration."
    };

    public static string GetModalHeader() => Loc.CurrentCode switch
    {
        "ru" => "Настройка виртуального микрофона",
        "uk" => "Налаштування віртуального мікрофона",
        "en" => "Virtual Microphone Setup",
        "cs" => "Nastavení virtuálního mikrofonu",
        "sk" => "Nastavenie virtuálneho mikrofónu",
        "pl" => "Konfiguracja wirtualnego mikrofonu",
        "de" => "Einrichtung des virtuellen Mikrofons",
        "fr" => "Configuration du microphone virtuel",
        "es" => "Configuración del micrófono virtual",
        "it" => "Configurazione microfono virtuale",
        "pt" => "Configuração do microfone virtual",
        "nl" => "Virtuele microfoon instellen",
        "ro" => "Configurare microfon virtual",
        "hu" => "Virtuális mikrofon beállítása",
        "el" => "Ρύθμιση εικονικού μικροφώνου",
        "bg" => "Настройка на виртуалния микрофон",
        "hr" => "Postavljanje virtualnog mikrofona",
        "sl" => "Nastavitev navideznega mikrofona",
        "lt" => "Virtualaus mikrofono nustatymas",
        "lv" => "Virtuālā mikrofona iestatīšana",
        "et" => "Virtuaalse mikrofoni seadistamine",
        "fi" => "Virtuaalimikrofonin asetukset",
        "sv" => "Inställning av virtuell mikrofon",
        "da" => "Opsætning af virtuel mikrofon",
        "mt" => "Konfigurazzjoni tal-Mikrofonu Virtwali",
        "ga" => "Socrú Micreafóin Fhíorúil",
        _ => "Virtual Microphone Setup"
    };

    public static string GetAutoSwitchMicCheck() => Loc.CurrentCode switch
    {
        "ru" => "Автоматически переключать системный микрофон Linux на виртуальный при запуске",
        "uk" => "Автоматично перемикати системний мікрофон Linux на віртуальний під час запуску",
        "en" => "Automatically switch system default mic to Virtual Microphone while running",
        "de" => "System-Standardmikrofon beim Start automatisch auf virtuelles Mikrofon schalten",
        "fr" => "Basculer automatiquement le micro système sur le micro virtuel au lancement",
        "es" => "Cambiar automáticamente el micrófono del sistema al micrófono virtual al iniciar",
        "pl" => "Automatycznie przełączaj mikrofon systemowy na wirtualny podczas działania",
        "cs" => "Automaticky přepnout systémový mikrofon na virtuální při spuštění",
        "sk" => "Automaticky prepnúť systémový mikrofón na virtuálny pri spustení",
        "it" => "Imposta automaticamente il microfono virtuale di sistema all'avvio",
        "pt" => "Mudar automaticamente o microfone do sistema para o microfone virtual ao iniciar",
        _ => AdaptCableAndOsTerms(Loc.Get("set_automic_chk"))
    };

    public static string GetNoVirtualMicOsdWarning() => Loc.CurrentCode switch
    {
        "ru" => $"⚠️ Виртуальный микрофон не используется — обработанный голос не передаётся в программы. Выберите «{MicName}» в SoloVoice AI.",
        "uk" => $"⚠️ Віртуальний мікрофон не використовується — оброблений голос не передається в програми. Оберіть «{MicName}» у SoloVoice AI.",
        "en" => $"⚠️ Virtual microphone is not used — processed voice is not routed to apps. Select '{MicName}' in SoloVoice AI.",
        _ => AdaptCableAndOsTerms(Loc.Get("osd_warn_no_cable"))
    };

    public static string GetSpeakerSelectedWarn() => AdaptCableAndOsTerms(Loc.Get("cbl_spk_warn"));
    public static string GetPickVirtualMicWarn() => AdaptCableAndOsTerms(Loc.Get("cbl_pick_warn"));
    public static string GetDirectBypassWarn(string appList) => AdaptCableAndOsTerms(Loc.Fmt("cbl_app_direct_warn", appList));
    public static string GetGuideStep2Body() => AdaptCableAndOsTerms(Loc.Get("cbl_step2_b"));
    public static string GetAutostartCheck() => AdaptCableAndOsTerms(Loc.Get("set_autostart_chk"));
    public static string GetAutoSwitchFooter() => AdaptCableAndOsTerms(Loc.Get("lbl_autoswitch"));
    public static string GetConfigureAudioBtn() => AdaptCableAndOsTerms(Loc.Get("btn_cfg_win"));
    public static string GetAudioConfiguredOk() => AdaptCableAndOsTerms(Loc.Get("vb_win_ok"));
    public static string GetRealMicRestoredOk() => AdaptCableAndOsTerms(Loc.Get("vb_rest_ok"));

    private static string AdaptCableAndOsTerms(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        return text
            .Replace("CABLE Output (VB-Audio Virtual Cable)", MicName, StringComparison.OrdinalIgnoreCase)
            .Replace("CABLE Input (VB-Audio Virtual Cable)", MicName, StringComparison.OrdinalIgnoreCase)
            .Replace("CABLE Output", MicName, StringComparison.OrdinalIgnoreCase)
            .Replace("CABLE Input", MicName, StringComparison.OrdinalIgnoreCase)
            .Replace("VB-Audio Virtual Cable", MicName, StringComparison.OrdinalIgnoreCase)
            .Replace("VB-Cable", MicName, StringComparison.OrdinalIgnoreCase)
            .Replace("Windows", "Linux", StringComparison.Ordinal);
    }
}
