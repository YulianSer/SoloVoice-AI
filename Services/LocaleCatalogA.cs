namespace SoloVoice.Services;

public static partial class Loc
{
    private static readonly string[] CodesA = ["en", "uk", "cs", "sk", "pl", "de", "fr", "es", "it", "pt", "nl", "ro", "hu"];

    private static void AddA(Dictionary<string, Dictionary<string, string>> map, string key, params string[] vals)
    {
        for (int i = 0; i < CodesA.Length && i < vals.Length; i++)
        {
            map[CodesA[i]][key] = vals[i];
        }
    }

    private static void RegisterGroupA(Dictionary<string, Dictionary<string, string>> m)
    {
        foreach (string c in CodesA) m[c] = new Dictionary<string, string>(160);

        AddA(m, "win_title",
            "SoloVoice AI — Voice Isolation", "SoloVoice AI — Ізоляція голосу", "SoloVoice AI — Izolace hlasu", "SoloVoice AI — Izolácia hlasu",
            "SoloVoice AI — Izolacja głosu", "SoloVoice AI — Stimmisolierung", "SoloVoice AI — Isolation vocale", "SoloVoice AI — Aislamiento de voz",
            "SoloVoice AI — Isolamento vocale", "SoloVoice AI — Isolamento de voz", "SoloVoice AI — Stemisolatie", "SoloVoice AI — Izolare vocală",
            "SoloVoice AI — Hangizoláció");

        AddA(m, "hdr_sub",
            "Real-Time AI Voice Isolation", "ШІ-ізоляція голосу в реальному часі", "AI izolace hlasu v reálném čase", "AI izolácia hlasu v reálnom čase",
            "Izolacja głosu AI w czasie rzeczywistym", "KI-Stimmisolierung in Echtzeit", "Isolation vocale IA en temps réel", "Aislamiento de voz IA en tiempo real",
            "Isolamento vocale IA in tempo reale", "Isolamento de voz IA em tempo real", "Real-time AI-stemisolatie", "Izolare vocală AI în timp real",
            "Valós idejű MI hangizoláció");

        AddA(m, "btn_settings",
            "⚙ Settings", "⚙ Налаштування", "⚙ Nastavení", "⚙ Nastavenia", "⚙ Ustawienia", "⚙ Einstellungen", "⚙ Paramètres", "⚙ Ajustes",
            "⚙ Impostazioni", "⚙ Definições", "⚙ Instellingen", "⚙ Setări", "⚙ Beállítások");

        AddA(m, "btn_tray",
            "▾ Tray", "▾ У трей", "▾ Do lišty", "▾ Do lišty", "▾ Do zasobnika", "▾ Tray", "▾ Réduire", "▾ Bandeja",
            "▾ Icona", "▾ Bandeja", "▾ Systeemvak", "▾ În bară", "▾ Tálcára");

        AddA(m, "btn_exit",
            "⏻ Exit", "⏻ Вихід", "⏻ Ukončit", "⏻ Ukončiť", "⏻ Wyjdź", "⏻ Beenden", "⏻ Quitter", "⏻ Salir",
            "⏻ Esci", "⏻ Sair", "⏻ Afsluiten", "⏻ Ieșire", "⏻ Kilépés");

        AddA(m, "cpu_lbl", "CPU", "ЦП", "CPU", "CPU", "CPU", "CPU", "CPU", "CPU", "CPU", "CPU", "CPU", "CPU", "CPU");
        AddA(m, "lat_lbl",
            "Latency", "Затримка", "Odezva", "Odozva", "Opóźnienie", "Latenz", "Latence", "Latencia",
            "Latenza", "Latência", "Latentie", "Latență", "Késleltetés");
        AddA(m, "ms_lbl", "ms", "мс", "ms", "ms", "ms", "ms", "ms", "ms", "ms", "ms", "ms", "ms", "ms");

        AddA(m, "ai_paused",
            "AI: Paused", "ШІ: Пауза", "AI: Pauza", "AI: Pauza", "AI: Pauza", "KI: Pause", "IA : Pause", "IA: Pausa",
            "IA: Pausa", "IA: Pausa", "AI: Gepauzeerd", "AI: Pauză", "MI: Szünet");
        AddA(m, "no_profile",
            "No Profile", "Немає профілю", "Bez profilu", "Bez profilu", "Brak profilu", "Kein Profil", "Aucun profil", "Sin perfil",
            "Nessun profilo", "Sem perfil", "Geen profiel", "Fără profil", "Nincs profil");

        // Settings Modal
        AddA(m, "set_title",
            "⚙ Application Settings", "⚙ Налаштування програми", "⚙ Nastavení aplikace", "⚙ Nastavenia aplikácie",
            "⚙ Ustawienia aplikacji", "⚙ Anwendungseinstellungen", "⚙ Paramètres de l'application", "⚙ Ajustes de la aplicación",
            "⚙ Impostazioni dell'applicazione", "⚙ Definições da aplicação", "⚙ Applicatie-instellingen", "⚙ Setările aplicației",
            "⚙ Alkalmazás beállításai");

        AddA(m, "set_lang_hdr",
            "🌐 Application Language", "🌐 Мова програми", "🌐 Jazyk aplikace", "🌐 Jazyk aplikácie",
            "🌐 Język aplikacji", "🌐 Anwendungssprache", "🌐 Langue de l'application", "🌐 Idioma de la aplicación",
            "🌐 Lingua dell'applicazione", "🌐 Idioma da aplicação", "🌐 Taal van de applicatie", "🌐 Limba aplicației",
            "🌐 Alkalmazás nyelve");

        AddA(m, "set_lang_desc",
            "Choose your interface language — changes apply immediately without restarting:",
            "Оберіть мову інтерфейсу — переклад застосовується миттєво без перезапуску:",
            "Vyberte jazyk rozhraní — změna se projeví okamžitě bez nutnosti restartu:",
            "Vyberte jazyk rozhrania — zmena sa prejaví okamžite bez reštartu:",
            "Wybierz język interfejsu — zmiana działa natychmiast bez restartu:",
            "Wählen Sie die Oberflächensprache — wird sofort ohne Neustart übernommen:",
            "Choisissez la langue de l'interface (appliquée immédiatement sans redémarrer) :",
            "Seleccione el idioma de la interfaz (se aplica al instante sin reiniciar):",
            "Scegli la lingua dell'interfaccia (applicata subito senza riavvio):",
            "Escolha o idioma da interface (aplicado imediatamente sem reiniciar):",
            "Kies uw interfacetaal — wordt direct toegepast zonder herstart:",
            "Alegeți limba interfeței — se aplică imediat fără repornire:",
            "Válassza ki a felület nyelvét — azonnal érvénybe lép újraindítás nélkül:");

        AddA(m, "set_sys_hdr",
            "System Preferences", "Системні параметри", "Systémové předvolby", "Systémové nastavenia",
            "Ustawienia systemowe", "Systemverhalten", "Préférences système", "Preferencias del sistema",
            "Preferenze di sistema", "Preferências do sistema", "Systeemvoorkeuren", "Preferințe de sistem",
            "Rendszerbeállítások");

        AddA(m, "set_tray_chk",
            "Minimize to system tray when clicking Close (✕)",
            "Згортати в область сповіщень під час натискання на хрестик (✕)",
            "Při zavření křížkem (✕) minimalizovat do oznamovací oblasti",
            "Pri zatvorení krížikom (✕) minimalizovať do oznamovacej oblasti",
            "Minimalizuj do zasobnika systemowego po kliknięciu Zamknij (✕)",
            "Beim Schließen (✕) in den Infobereich (Tray) minimieren",
            "Réduire dans la zone de notification lors de la fermeture (✕)",
            "Minimizar a la bandeja del sistema al cerrar la ventana (✕)",
            "Riduci a icona nell'area di notifica alla chiusura (✕)",
            "Minimizar para a bandeja do sistema ao fechar (✕)",
            "Minimaliseren naar systeemvak bij klikken op Sluiten (✕)",
            "Minimizare în bara de sistem la închidere (✕)",
            "Kicsinyítés a tálcára bezáráskor (✕)");

        AddA(m, "set_automic_chk",
            "Automatically switch Windows default mic to Virtual Cable while running",
            "Автоматично перемикати мікрофон Windows на віртуальний під час запуску",
            "Automaticky přepnout mikrofon Windows na virtuální při spuštění",
            "Automaticky prepnúť mikrofón Windows na virtuálny pri spustení",
            "Automatycznie przełączaj mikrofon Windows na wirtualny podczas działania",
            "Windows-Standardmikrofon beim Start automatisch auf virtuelles Mikrofon schalten",
            "Basculer automatiquement le micro Windows sur le câble virtuel au lancement",
            "Cambiar automáticamente el micrófono de Windows al cable virtual al iniciar",
            "Imposta automaticamente il microfono virtuale su Windows all'avvio",
            "Mudar automaticamente o microfone do Windows para o cabo virtual ao iniciar",
            "Standaard Windows-microfoon automatisch overschakelen naar virtuele kabel",
            "Comutare automată a microfonului Windows pe cablul virtual la pornire",
            "Windows alapértelmezett mikrofon automatikus átkapcsolása virtuális kábelre");

        AddA(m, "set_upd_hdr",
            "Software Updates", "Оновлення програми", "Aktualizace programu", "Aktualizácie programu",
            "Aktualizacje programu", "Programm-Updates", "Mises à jour", "Actualizaciones",
            "Aggiornamenti software", "Atualizações do programa", "Software-updates", "Actualizări program",
            "Programfrissítések");

        AddA(m, "set_upd_btn",
            "Check for Updates", "Перевірити оновлення", "Zkontrolovat aktualizace", "Skontrolovať aktualizácie",
            "Sprawdź aktualizacje", "Nach Updates suchen", "Vérifier les mises à jour", "Buscar actualizaciones",
            "Controlla aggiornamenti", "Procurar atualizações", "Controleren op updates", "Verifică actualizări",
            "Frissítések keresése");

        AddA(m, "set_upd_checking",
            "Checking GitHub for updates...", "Перевірка оновлень на GitHub...", "Kontrola aktualizací na GitHubu...", "Kontrola aktualizácií na GitHube...",
            "Sprawdzanie aktualizacji na GitHubie...", "Suche nach Updates auf GitHub...", "Recherche de mises à jour sur GitHub...", "Buscando actualizaciones en GitHub...",
            "Ricerca aggiornamenti su GitHub...", "A procurar atualizações no GitHub...", "Controleren op updates op GitHub...", "Se caută actualizări pe GitHub...",
            "Frissítések keresése a GitHubon...");

        AddA(m, "set_upd_latest",
            "You are running the latest version (v{0}).", "У вас встановлено найновішу версію (v{0}).", "Máte nainstalovanou nejnovější verzi (v{0}).", "Máte nainštalovanú najnovšiu verziu (v{0}).",
            "Masz zainstalowaną najnowszą wersję (v{0}).", "Sie verwenden die neueste Version (v{0}).", "Vous utilisez la dernière version (v{0}).", "Ya tienes la última versión (v{0}).",
            "Stai usando l'ultima versione (v{0}).", "Já tem a versão mais recente (v{0}).", "U gebruikt de nieuwste versie (v{0}).", "Aveți cea mai recentă versiune (v{0}).",
            "A legújabb verziót használja (v{0}).");

        AddA(m, "set_upd_avail",
            "New version available: v{0}", "Доступна нова версія: v{0}", "Je k dispozici nová verze: v{0}", "Je k dispozícii nová verzia: v{0}",
            "Dostępna nowa wersja: v{0}", "Neue Version verfügbar: v{0}", "Nouvelle version disponible : v{0}", "Nueva versión disponible: v{0}",
            "Nuova versione disponibile: v{0}", "Nova versão disponível: v{0}", "Nieuwe versie beschikbaar: v{0}", "Versiune nouă disponibilă: v{0}",
            "Új verzió érhető el: v{0}");

        AddA(m, "set_upd_cur",
            "Current version: v{0}", "Поточна версія: v{0}", "Aktuální verze: v{0}", "Aktuálna verzia: v{0}",
            "Aktualna wersja: v{0}", "Aktuelle Version: v{0}", "Version actuelle : v{0}", "Versión actual: v{0}",
            "Versione attuale: v{0}", "Versão atual: v{0}", "Huidige versie: v{0}", "Versiunea curentă: v{0}",
            "Jelenlegi verzió: v{0}");

        AddA(m, "set_autoupd_chk",
            "Automatically update application on launch", "Автоматичне оновлення під час запуску програми", "Automaticky aktualizovat aplikaci při spuštění", "Automaticky aktualizovať aplikáciu pri spustení",
            "Automatycznie aktualizuj aplikację przy starcie", "Anwendung beim Start automatisch aktualisieren", "Mettre à jour automatiquement au lancement", "Actualizar automáticamente al iniciar",
            "Aggiorna automaticamente l'applicazione all'avvio", "Atualizar automaticamente a aplicação ao iniciar", "Applicatie automatisch bijwerken bij opstarten", "Actualizează automat aplicația la pornire",
            "Alkalmazás automatikus frissítése indításkor");

        AddA(m, "set_autoupd_desc",
            "Enabled: automatically downloads and installs new GitHub updates on startup. Disabled: asks 'Update Now' or 'Update Later' on startup.",
            "Увімкнено: під час запуску програма сама завантажить та встановить оновлення з GitHub. Вимкнено: програма запитає «Оновити зараз» чи «Оновити пізніше».",
            "Zapnuto: při spuštění automaticky stáhne a nainstaluje novou verzi z GitHubu. Vypnuto: při spuštění se zeptá „Aktualizovat nyní“ nebo „Aktualizovat později“.",
            "Zapnuté: pri spustení automaticky stiahne a nainštaluje aktualizáciu z GitHubu. Vypnuté: pri spustení sa opýta „Aktualizovať teraz“ alebo „Neskôr“.",
            "Włączone: przy starcie automatycznie pobiera i instaluje aktualizację z GitHuba. Wyłączone: pyta „Aktualizuj teraz” lub „Aktualizuj później”.",
            "Aktiviert: lädt und installiert GitHub-Updates beim Start automatisch. Deaktiviert: fragt beim Start „Jetzt aktualisieren“ oder „Später“.",
            "Activé : télécharge et installe automatiquement les mises à jour au démarrage. Désactivé : demande « Mettre à jour maintenant » ou « Plus tard ».",
            "Activado: descarga e instala automáticamente nuevas versiones al iniciar. Desactivado: pregunta «Actualizar ahora» o «Más tarde».",
            "Attivo: scarica e installa automaticamente gli aggiornamenti all'avvio. Disattivo: chiede «Aggiorna ora» o «Aggiorna più tardi».",
            "Ativado: transfere e instala atualizações automaticamente ao iniciar. Desativado: pergunta «Atualizar agora» ou «Atualizar mais tarde».",
            "Ingeschakeld: downloadt en installeert updates automatisch bij opstarten. Uitgeschakeld: vraagt 'Nu bijwerken' of 'Later bijwerken'.",
            "Activat: descarcă și instalează automat actualizările la pornire. Dezactivat: întreabă «Actualizează acum» sau «Mai târziu».",
            "Bekapcsolva: indításkor automatikusan letölti és telepíti a frissítéseket. Kikapcsolva: rákérdez, hogy „Frissítés most” vagy „Később”.");

        AddA(m, "btn_done",
            "Done", "Готово", "Hotovo", "Hotovo", "Gotowe", "Fertig", "Terminé", "Listo",
            "Fatto", "Concluído", "Gereed", "Gata", "Kész");

        // Meters & Status
        AddA(m, "m_in",
            "Microphone Input", "Вхідний сигнал мікрофона", "Vstupní signál mikrofonu", "Vstupný signál mikrofónu",
            "Sygnał wejściowy mikrofonu", "Mikrofoneingang", "Entrée microphone", "Entrada del micrófono",
            "Ingresso microfono", "Entrada do microfone", "Microfooningang", "Intrare microfon", "Mikrofon bemenet");

        AddA(m, "m_sup",
            "Suppressed Background & Speech", "Подавлюваний фоновий шум і мовлення", "Potlačený okolní hluk a řeč", "Potlačený okolitý hluk a reč",
            "Tłumiony hałas i rozmowy w tle", "Unterdrückte Hintergrundgeräusche & Sprache", "Bruit et voix de fond supprimés", "Ruido y voces de fondo suprimidos",
            "Rumore e voci di fondo soppressi", "Ruído e vozes de fundo suprimidos", "Onderdrukt achtergrondgeluid & spraak", "Zgomot și voci de fundal suprimate",
            "Elnyomott háttérzaj és beszéd");

        AddA(m, "m_out",
            "Processed Output (Clean Voice)", "Вихідний сигнал (очищений голос)", "Výstupní signál (vyčištěný hlas)", "Výstupný signál (vyčistený hlas)",
            "Sygnał wyjściowy (oczyszczony głos)", "Ausgangssignal (klare Stimme)", "Signal de sortie (voix isolée)", "Salida procesada (voz limpia)",
            "Uscita elaborata (voce pulita)", "Saída processada (voz limpa)", "Verwerkte uitgang (schone stem)", "Ieșire procesată (voce curată)",
            "Feldolgozott kimenet (tiszta hang)");

        AddA(m, "sup_active",
            "Suppressed: -{0:F0} dB (floor {1:F0} dB)", "Подавлено: -{0:F0} дБ (фон {1:F0} дБ)", "Potlačeno: -{0:F0} dB (pozadí {1:F0} dB)", "Potlačené: -{0:F0} dB (pozadie {1:F0} dB)",
            "Stłumiono: -{0:F0} dB (tło {1:F0} dB)", "Gedämpft: -{0:F0} dB (Raum {1:F0} dB)", "Atténué : -{0:F0} dB (fond {1:F0} dB)", "Suprimido: -{0:F0} dB (fondo {1:F0} dB)",
            "Soppresso: -{0:F0} dB (fondo {1:F0} dB)", "Suprimido: -{0:F0} dB (fundo {1:F0} dB)", "Onderdrukt: -{0:F0} dB (vloer {1:F0} dB)", "Suprimat: -{0:F0} dB (fond {1:F0} dB)",
            "Elnyomva: -{0:F0} dB (alap {1:F0} dB)");

        AddA(m, "sup_amb",
            "Ambient: {0:F0} dB", "Фон: {0:F0} дБ", "Pozadí: {0:F0} dB", "Pozadie: {0:F0} dB",
            "Tło: {0:F0} dB", "Umgebung: {0:F0} dB", "Ambiance : {0:F0} dB", "Fondo: {0:F0} dB",
            "Ambiente: {0:F0} dB", "Ambiente: {0:F0} dB", "Omgeving: {0:F0} dB", "Ambiant: {0:F0} dB", "Háttér: {0:F0} dB");

        AddA(m, "sup_clean",
            "Low ambient floor", "Фоновий шум відсутній", "Tiché pozadí", "Tiché pozadie",
            "Brak szumu w tle", "Ruhiger Hintergrund", "Fond sonore calme", "Sin ruido de fondo",
            "Fondo silenzioso", "Fundo silencioso", "Stille achtergrond", "Fundal liniștit", "Csendes háttér");

        AddA(m, "st_paused",
            "Filtering paused", "Фільтрацію призупинено", "Filtrace pozastavena", "Filtrácia pozastavená",
            "Filtrowanie wstrzymane", "Filterung pausiert", "Filtrage en pause", "Filtrado en pausa",
            "Filtro in pausa", "Filtragem em pausa", "Filteren gepauzeerd", "Filtrare întreruptă", "Szűrés szüneteltetve");

        AddA(m, "st_need_enr",
            "Record a voice sample to enable AI isolation", "Запишіть зразок голосу для запуску ШІ-ізоляції", "Nahrajte vzorek hlasu pro spuštění AI izolace", "Nahrajte vzorku hlasu na spustenie AI izolácie",
            "Nagraj próbkę głosu, aby włączyć izolację AI", "Stimmprobe aufnehmen, um KI-Isolierung zu starten", "Enregistrez votre voix pour activer l'isolation IA", "Grabe una muestra de voz para activar la IA",
            "Registra un campione vocale per attivare l'IA", "Grave uma amostra de voz para ativar a IA", "Neem een stemmonster op om AI-isolatie te starten", "Înregistrați o mostră vocală pentru activarea AI",
            "Rögzítsen hangmintát az MI-izoláció indításához");

        AddA(m, "st_speaking",
            "Voice detected — transmitting cleanly", "Передача вашого голосу", "Přenos vašeho hlasu", "Prenos vášho hlasu",
            "Przesyłanie Twojego głosu", "Ihre Stimme wird klar übertragen", "Transmission claire de votre voix", "Transmitiendo su voz limpia",
            "Trasmissione chiara della tua voce", "A transmitir a sua voz limpa", "Stem gedetecteerd — heldere overdracht", "Transmitere clară a vocii dvs.",
            "Saját hang tiszta továbbítása");

        AddA(m, "st_suppressed",
            "Background speech & noise suppressed", "Фонове мовлення та шум подавлено", "Okolní řeč a hluk potlačeny", "Okolitá reč a hluk potlačené",
            "Rozmowy i hałas w tle wyciszone", "Hintergrundsprache & Lärm unterdrückt", "Bruit et voix de fond supprimés", "Voces y ruido de fondo suprimidos",
            "Voci e rumori di fondo soppressi", "Vozes e ruído de fundo suprimidos", "Achtergrondspraak en ruis onderdrukt", "Voci și zgomot de fundal suprimate",
            "Háttérbeszéd és zaj elnyomva");

        AddA(m, "st_standby",
            "Standby — clean audio stream", "Очікування мовлення", "Čekání na řeč", "Čakanie na reč",
            "Oczekiwanie na mowę", "Bereit — sauberer Audiostream", "En attente de parole", "En espera de voz",
            "In attesa di voce", "Em espera de voz", "Stand-by — schone audiostream", "În așteptare — flux curat",
            "Készenlét — tiszta hangfolyam");

        AddA(m, "pwr_on_title",
            "VOICE ISOLATION ACTIVE", "ІЗОЛЯЦІЯ ГОЛОСУ АКТИВНА", "IZOLACE HLASU AKTIVNÍ", "IZOLÁCIA HLASU AKTÍVNA",
            "IZOLACJA GŁOSU AKTYWNA", "STIMMISOLIERUNG AKTIV", "ISOLATION VOCALE ACTIVE", "AISLAMIENTO DE VOZ ACTIVO",
            "ISOLAMENTO VOCALE ATTIVO", "ISOLAMENTO DE VOZ ATIVO", "STEMISOLATIE ACTIEF", "IZOLARE VOCALĂ ACTIVĂ",
            "HANGIZOLÁCIÓ AKTÍV");

        AddA(m, "pwr_on_sub",
            "Target speaker isolation enabled", "Активне виділення цільового голосу", "Izolace cílového hlasu zapnuta", "Izolácia cieľového hlasu zapnutá",
            "Włączona izolacja głosu docelowego", "Zielsprecher-Isolierung aktiviert", "Isolation du locuteur cible activée", "Aislamiento de voz objetivo activo",
            "Isolamento della voce selezionata attivo", "Isolamento da voz alvo ativado", "Doelspreker-isolatie ingeschakeld", "Izolarea vocii țintă activată",
            "Célhang-izoláció bekapcsolva");

        AddA(m, "pwr_need_prof",
            "Create a voice profile on the left", "Створіть голосовий профіль ліворуч", "Vytvořte hlasový profil vlevo", "Vytvorte hlasový profil vľavo",
            "Utwórz profil głosowy po lewej", "Links ein Stimmprofil erstellen", "Créez un profil vocal à gauche", "Cree un perfil de voz a la izquierda",
            "Crea un profilo vocale a sinistra", "Crie um perfil de voz à esquerda", "Maak links een stemprofiel aan", "Creați un profil vocal în stânga",
            "Hozzon létre hangprofilt bal oldalon");

        AddA(m, "pwr_off_title",
            "PROCESSING PAUSED", "ОБРОБКУ ПРИЗУПИНЕНО", "ZPRACOVÁNÍ POZASTAVENO", "SPRACOVANIE POZASTAVENÉ",
            "PRZETWARZANIE WSTRZYMANE", "VERARBEITUNG PAUSIERT", "TRAITEMENT EN PAUSE", "PROCESAMIENTO EN PAUSA",
            "ELABORAZIONE IN PAUSA", "PROCESSAMENTO EM PAUSA", "VERWERKING GEPAUZEERD", "PROCESARE ÎN PAUZĂ",
            "FELDOLGOZÁS SZÜNETEL");

        AddA(m, "pwr_off_sub",
            "Microphone audio passes through unfiltered", "Сигнал мікрофона передається напряму", "Signál mikrofonu prochází bez úprav", "Signál mikrofónu prechádza bez úprav",
            "Dźwięk mikrofonu przechodzi bez filtracji", "Mikrofonsignal wird ungefiltert durchgeleitet", "Le son du micro passe sans filtrage", "El audio pasa directamente sin filtrar",
            "L'audio del microfono passa senza filtri", "O áudio do microfone passa sem filtro", "Microfoongeluid gaat ongefilterd door", "Sunetul trece direct fără filtrare",
            "A mikrofon hangja szűrés nélkül halad át");

        // Tabs
        AddA(m, "tab_iso",
            "🧠 Voice Isolation", "🧠 Ізоляція голосу", "🧠 Izolace hlasu", "🧠 Izolácia hlasu",
            "🧠 Izolacja głosu", "🧠 Stimmisolierung", "🧠 Isolation vocale", "🧠 Aislamiento de voz",
            "🧠 Isolamento vocale", "🧠 Isolamento de voz", "🧠 Stemisolatie", "🧠 Izolare vocală", "🧠 Hangizoláció");

        AddA(m, "tab_vc",
            "🎭 Voice Changer", "🎭 Модулятор голосу", "🎭 Měnič hlasu", "🎭 Menič hlasu",
            "🎭 Modulator głosu", "🎭 Stimmverzerrer", "🎭 Modulateur de voix", "🎭 Modulador de voz",
            "🎭 Modificatore vocale", "🎭 Modulador de voz", "🎭 Stemvervormer", "🎭 Modulator de voce", "🎭 Hangtorzító");

        AddA(m, "pill_on", "ON", "УВІМК", "ZAP", "ZAP", "WŁ.", "EIN", "ON", "ON", "ON", "ON", "AAN", "PORNIT", "BE");

        // Audio Devices Card
        AddA(m, "dev_title",
            "Audio Devices", "Аудіопристрої", "Zvuková zařízení", "Zvukové zariadenia",
            "Urządzenia audio", "Audiogeräte", "Périphériques audio", "Dispositivos de audio",
            "Dispositivi audio", "Dispositivos de áudio", "Audioapparaten", "Dispozitive audio", "Hangeszközök");

        AddA(m, "btn_refresh",
            "↻ Refresh", "↻ Оновити", "↻ Obnovit", "↻ Obnoviť", "↻ Odśwież", "↻ Aktualisieren", "↻ Actualiser", "↻ Actualizar",
            "↻ Aggiorna", "↻ Atualizar", "↻ Vernieuwen", "↻ Reîmprospătare", "↻ Frissítés");

        AddA(m, "dev_in",
            "Input Device (Microphone):", "Вхідний пристрій (мікрофон):", "Vstupní zařízení (mikrofon):", "Vstupné zariadenie (mikrofón):",
            "Urządzenie wejściowe (mikrofon):", "Eingabegerät (Mikrofon):", "Périphérique d'entrée (micro) :", "Dispositivo de entrada (micrófono):",
            "Dispositivo di ingresso (microfono):", "Dispositivo de entrada (microfone):", "Invoerapparaat (microfoon):", "Dispozitiv de intrare (microfon):",
            "Bemeneti eszköz (mikrofon):");

        AddA(m, "dev_out",
            "Virtual Audio Output:", "Віртуальний аудіовихід:", "Virtuální zvukový výstup:", "Virtuálny zvukový výstup:",
            "Wirtualne wyjście audio:", "Virtueller Audioausgang:", "Sortie audio virtuelle :", "Salida de audio virtual:",
            "Uscita audio virtuale:", "Saída de áudio virtual:", "Virtuele audio-uitgang:", "Ieșire audio virtuală:",
            "Virtuális hangkimenet:");

        AddA(m, "def_tag",
            "Default", "За замовчуванням", "Výchozí", "Predvolené", "Domyślne", "Standard", "Par défaut", "Predeterminado",
            "Predefinito", "Predefinido", "Standaard", "Implicit", "Alapértelmezett");

        AddA(m, "spk_tag",
            "Speakers/Headphones", "Динаміки/Навушники", "Reproduktory/Sluchátka", "Reproduktory/Slúchadlá",
            "Głośniki/Słuchawki", "Lautsprecher/Kopfhörer", "Haut-parleurs/Casque", "Altavoces/Auriculares",
            "Altoparlanti/Cuffie", "Altifalantes/Auscultadores", "Luidsprekers/Koptelefoon", "Boxe/Căști", "Hangszóró/Fejhallgató");

        AddA(m, "test_mode_opt",
            "— Test Mode Only (no virtual cable selected) —", "— Режим тестування (без віртуального кабелю) —", "— Pouze testovací režim (bez virtuálního kabelu) —", "— Iba testovací režim (bez virtuálneho kábla) —",
            "— Tryb testowy (bez wirtualnego kabla) —", "— Nur Testmodus (kein virtuelles Kabel) —", "— Mode test uniquement (sans câble virtuel) —", "— Solo modo de prueba (sin cable virtual) —",
            "— Solo modalità test (nessun cavo virtuale) —", "— Apenas modo de teste (sem cabo virtual) —", "— Alleen testmodus (geen virtuele kabel) —", "— Doar mod test (fără cablu virtual) —",
            "— Csak tesztmód (virtuális kábel nélkül) —");

        AddA(m, "cbl_ok",
            "Virtual cable active. Set your app microphone to 'Default' or 'CABLE Output'.",
            "Віртуальний кабель підключено. У програмах використовуйте мікрофон «За замовчуванням» або «CABLE Output».",
            "Virtuální kabel je připojen. V aplikacích nechte mikrofon „Výchozí“ nebo vyberte „CABLE Output“.",
            "Virtuálny kábel je pripojený. V aplikáciách nechajte mikrofón „Predvolené“ alebo vyberte „CABLE Output“.",
            "Wirtualny kabel aktywny. W aplikacjach ustaw mikrofon „Domyślne” lub „CABLE Output”.",
            "Virtuelles Kabel aktiv. Stellen Sie in Apps das Mikrofon auf „Standard“ oder „CABLE Output“.",
            "Câble virtuel actif. Utilisez le micro « Par défaut » ou « CABLE Output » dans vos applications.",
            "Cable virtual activo. Use el micrófono «Predeterminado» o «CABLE Output» en sus apps.",
            "Cavo virtuale attivo. Usa il microfono «Predefinito» o «CABLE Output» nelle app.",
            "Cabo virtual ativo. Use o microfone «Predefinido» ou «CABLE Output» nas aplicações.",
            "Virtuele kabel actief. Stel uw app-microfoon in op 'Standaard' of 'CABLE Output'.",
            "Cablu virtual activ. Lăsați microfonul pe «Implicit» sau alegeți «CABLE Output».",
            "Virtuális kábel aktív. Állítsa a mikrofont „Alapértelmezett” vagy „CABLE Output” értékre.");

        AddA(m, "cbl_guide", "Guide", "Інструкція", "Návod", "Návod", "Instrukcja", "Anleitung", "Guide", "Guía", "Guida", "Guia", "Uitleg", "Ghid", "Útmutató");

        AddA(m, "cbl_spk_warn",
            "Standard speakers selected. Please select 'CABLE Input' for voice chat routing.",
            "Обрано звичайний пристрій виводу. Для передачі звуку в чати оберіть «CABLE Input».",
            "Je vybrán běžný výstup. Pro přenos hlasu do chatu vyberte „CABLE Input“.",
            "Je vybraný bežný výstup. Pre prenos hlasu do chatu vyberte „CABLE Input“.",
            "Wybrano zwykłe głośniki. Wybierz „CABLE Input”, aby przesyłać głos do czatów.",
            "Standard-Lautsprecher gewählt. Bitte „CABLE Input“ für Sprach-Chats auswählen.",
            "Haut-parleurs sélectionnés. Choisissez « CABLE Input » pour les chats vocaux.",
            "Altavoces normales seleccionados. Elija «CABLE Input» para enviar voz al chat.",
            "Altoparlanti standard selezionati. Seleziona «CABLE Input» per le chat vocali.",
            "Altifalantes normais selecionados. Selecione «CABLE Input» para o chat de voz.",
            "Standaardluidsprekers geselecteerd. Kies 'CABLE Input' voor spraakchat.",
            "Boxe normale selectate. Alegeți «CABLE Input» pentru chat vocal.",
            "Normál hangszóró kiválasztva. Válassza a „CABLE Input” eszközt a hangcsevegéshez.");

        AddA(m, "cbl_setup", "Setup", "Налаштувати", "Nastavit", "Nastaviť", "Konfiguruj", "Einrichten", "Configurer", "Configurar", "Configura", "Configurar", "Instellen", "Configurare", "Beállítás");

        AddA(m, "cbl_pick_warn",
            "Select 'CABLE Input' above to enable virtual microphone routing.",
            "Оберіть «CABLE Input» у списку вище для активації віртуального мікрофона.",
            "Vyberte výše „CABLE Input“ pro aktivaci virtuálního mikrofonu.",
            "Vyberte vyššie „CABLE Input“ pre aktiváciu virtuálneho mikrofónu.",
            "Wybierz powyżej „CABLE Input”, aby włączyć wirtualny mikrofon.",
            "Wählen Sie oben „CABLE Input“, um das virtuelle Mikrofon zu aktivieren.",
            "Sélectionnez « CABLE Input » ci-dessus pour activer le micro virtuel.",
            "Seleccione «CABLE Input» arriba para activar el micrófono virtual.",
            "Seleziona «CABLE Input» qui sopra per attivare il microfono virtuale.",
            "Selecione «CABLE Input» acima para ativar o microfone virtual.",
            "Selecteer hierboven 'CABLE Input' om de virtuele microfoon te activeren.",
            "Selectați «CABLE Input» mai sus pentru activarea microfonului virtual.",
            "Válassza fent a „CABLE Input” lehetőséget a virtuális mikrofonhoz.");

        AddA(m, "cbl_help", "Help", "Допомога", "Nápověda", "Pomoc", "Pomoc", "Hilfe", "Aide", "Ayuda", "Aiuto", "Ajuda", "Hulp", "Ajutor", "Súgó");

        AddA(m, "cbl_missing",
            "Virtual audio cable not found. Click 'Setup' for automatic installation.",
            "Віртуальний аудіокабель не знайдено. Натисніть «Налаштувати» для автоматичного встановлення.",
            "Virtuální zvukový kabel nebyl nalezen. Klikněte na „Nastavit“ pro automatickou instalaci.",
            "Virtuálny zvukový kábel sa nenašiel. Kliknite na „Nastaviť“ pre automatickú inštaláciu.",
            "Nie wykryto wirtualnego kabla. Kliknij „Konfiguruj”, aby zainstalować automatycznie.",
            "Virtuelles Audiokabel nicht gefunden. Klicken Sie auf „Einrichten“ zur automatischen Installation.",
            "Câble virtuel introuvable. Cliquez sur « Configurer » pour l'installation automatique.",
            "No se detectó el cable virtual. Pulse «Configurar» para instalarlo automáticamente.",
            "Cavo audio virtuale non trovato. Clicca su «Configura» per l'installazione automatica.",
            "Cabo virtual não encontrado. Clique em «Configurar» para instalação automática.",
            "Virtuele audiokabel niet gevonden. Klik op 'Instellen' voor automatische installatie.",
            "Cablul virtual nu a fost găsit. Apăsați «Configurare» pentru instalare automată.",
            "Virtuális kábel nem található. Kattintson a „Beállítás” gombra a telepítéshez.");

        AddA(m, "err_no_mic",
            "Microphone not found. Connect a microphone and click 'Refresh'.",
            "Мікрофон не знайдено. Підключіть мікрофон і натисніть «Оновити».",
            "Mikrofon nebyl nalezen. Připojte mikrofon a klikněte na „Obnovit“.",
            "Mikrofón sa nenašiel. Pripojte mikrofón a kliknite na „Obnoviť“.",
            "Nie znaleziono mikrofonu. Podłącz mikrofon i kliknij „Odśwież”.",
            "Kein Mikrofon gefunden. Mikrofon anschließen und auf „Aktualisieren“ klicken.",
            "Microphone introuvable. Branchez un micro et cliquez sur « Actualiser ».",
            "Micrófono no encontrado. Conecte un micrófono y pulse «Actualizar».",
            "Microfono non trovato. Collega un microfono e clicca su «Aggiorna».",
            "Microfone não encontrado. Ligue um microfone e clique em «Atualizar».",
            "Geen microfoon gevonden. Sluit een microfoon aan en klik op 'Vernieuwen'.",
            "Microfon negăsit. Conectați un microfon și apăsați «Reîmprospătare».",
            "Mikrofon nem található. Csatlakoztasson mikrofont és kattintson a „Frissítés” gombra.");

        AddA(m, "err_open_mic",
            "Could not open the selected microphone.", "Не вдалося відкрити вибраний мікрофон.", "Nepodařilo se otevřít vybraný mikrofon.", "Nepodarilo sa otvoriť vybraný mikrofón.",
            "Nie udało się otworzyć wybranego mikrofonu.", "Ausgewähltes Mikrofon konnte nicht geöffnet werden.", "Impossible d'ouvrir le microphone sélectionné.", "No se pudo abrir el micrófono seleccionado.",
            "Impossibile aprire il microfono selezionato.", "Não foi possível abrir o microfone selecionado.", "Kan geselecteerde microfoon niet openen.", "Nu s-a putut deschide microfonul selectat.",
            "A kiválasztott mikrofon nem nyitható meg.");

        // Voice Profile & Enrollment
        AddA(m, "prof_title",
            "Voice Profile", "Голосовий профіль", "Hlasový profil", "Hlasový profil", "Profil głosowy", "Stimmprofil", "Profil vocal", "Perfil de voz",
            "Profilo vocale", "Perfil de voz", "Stemprofiel", "Profil vocal", "Hangprofil");

        AddA(m, "btn_reset",
            "Reset", "Скинути", "Obnovit", "Obnoviť", "Resetuj", "Zurücksetzen", "Réinitialiser", "Restablecer",
            "Reimposta", "Repor", "Resetten", "Resetare", "Visszaállítás");

        AddA(m, "prof_active",
            "✅ Voice profile active. Isolating your voice from background speech and ambient noise.",
            "✅ Голосовий профіль активний. Нейромережа виділяє ваш голос і відсікає стороннє мовлення на фоні.",
            "✅ Hlasový profil je aktivní. Neuronová síť izoluje váš hlas a potlačuje okolní řeč i hluk.",
            "✅ Hlasový profil je aktívny. Neurónová sieť izoluje váš hlas a potláča okolitú reč aj hluk.",
            "✅ Profil głosowy aktywny. Sieć neuronowa izoluje Twój głos od rozmów i hałasu w tle.",
            "✅ Stimmprofil aktiv. Die KI isoliert Ihre Stimme von Hintergrundgesprächen und Lärm.",
            "✅ Profil vocal actif. L'IA isole votre voix des conversations et du bruit ambiant.",
            "✅ Perfil de voz activo. La IA aísla su voz de las conversaciones y el ruido de fondo.",
            "✅ Profilo vocale attivo. L'IA isola la tua voce dalle conversazioni e dal rumore di fondo.",
            "✅ Perfil de voz ativo. A IA isola a sua voz de conversas e ruídos de fundo.",
            "✅ Stemprofiel actief. AI isoleert uw stem van achtergrondgesprekken en omgevingsgeluid.",
            "✅ Profil vocal activ. AI izolează vocea dvs. de conversațiile și zgomotul din jur.",
            "✅ Hangprofil aktív. Az MI elkülöníti a hangját a háttérbeszédtől és a zajtól.");

        AddA(m, "btn_upd_sample",
            "🎙 Update Voice Sample (12s)", "🎙 Оновити зразок голосу (12 сек)", "🎙 Aktualizovat vzorek hlasu (12 s)", "🎙 Aktualizovať vzorku hlasu (12 s)",
            "🎙 Zaktualizuj próbkę głosu (12 s)", "🎙 Stimmprobe erneuern (12 Sek.)", "🎙 Mettre à jour l'échantillon (12 s)", "🎙 Actualizar muestra de voz (12s)",
            "🎙 Aggiorna campione vocale (12s)", "🎙 Atualizar amostra de voz (12s)", "🎙 Stemmonster bijwerken (12s)", "🎙 Actualizează mostra vocală (12s)",
            "🎙 Hangminta frissítése (12 mp)");

        AddA(m, "prof_empty",
            "Record a 12-second sample of your voice so the AI model can isolate your vocal profile from surrounding speech and noise.",
            "Запишіть короткий зразок свого голосу (12 секунд), щоб нейромережа виділяла саме ваш тембр серед навколишніх розмов і шуму.",
            "Nahrajte krátký vzorek svého hlasu (12 sekund), aby neuronová síť dokázala oddělit váš hlas od okolních rozhovorů a šumu.",
            "Nahrajte krátku vzorku svojho hlasu (12 sekúnd), aby neurónová sieť dokázala oddeliť váš hlas od okolitých rozhovorov a šumu.",
            "Nagraj 12-sekundową próbkę swojego głosu, aby model AI mógł oddzielić Twój głos od rozmów i szumu otoczenia.",
            "Nehmen Sie eine 12-sekündige Stimmprobe auf, damit das KI-Modell Ihre Stimme von Umgebungsgesprächen trennen kann.",
            "Enregistrez un échantillon de 12 secondes de votre voix pour que l'IA puisse isoler votre timbre du bruit ambiant.",
            "Grabe una muestra de 12 segundos de su voz para que la IA separe su timbre de las conversaciones y el ruido cercano.",
            "Registra un campione di 12 secondi della tua voce affinché l'IA isoli il tuo timbro dalle conversazioni vicine.",
            "Grave uma amostra de 12 segundos da sua voz para que a IA separe o seu timbre das conversas e do ruído ambiente.",
            "Neem een stemmonster van 12 seconden op zodat het AI-model uw stem kan isoleren van omgevingsgeluid en spraak.",
            "Înregistrați o mostră de 12 secunde a vocii dvs. pentru ca modelul AI să vă izoleze timbrul de zgomotul ambiant.",
            "Rögzítsen egy 12 másodperces hangmintát, hogy az MI elkülönítse a hangszínét a környezeti beszédtől és zajtól.");

        AddA(m, "btn_rec_sample",
            "🎙 Record Voice Sample (12s)", "🎙 Записати зразок голосу (12 сек)", "🎙 Nahrát vzorek hlasu (12 s)", "🎙 Nahrať vzorku hlasu (12 s)",
            "🎙 Nagraj próbkę głosu (12 s)", "🎙 Stimmprobe aufnehmen (12 Sek.)", "🎙 Enregistrer ma voix (12 s)", "🎙 Grabar muestra de voz (12s)",
            "🎙 Registra campione vocale (12s)", "🎙 Gravar amostra de voz (12s)", "🎙 Stemmonster opnemen (12s)", "🎙 Înregistrează mostra vocală (12s)",
            "🎙 Hangminta rögzítése (12 mp)");

        AddA(m, "enr_modal_title",
            "🎙 Create Voice Profile (12 seconds)", "🎙 Створення голосового профілю (12 сек)", "🎙 Vytvoření hlasového profilu (12 s)", "🎙 Vytvorenie hlasového profilu (12 s)",
            "🎙 Tworzenie profilu głosowego (12 s)", "🎙 Stimmprofil erstellen (12 Sekunden)", "🎙 Créer le profil vocal (12 secondes)", "🎙 Crear perfil de voz (12 segundos)",
            "🎙 Crea profilo vocale (12 secondi)", "🎙 Criar perfil de voz (12 segundos)", "🎙 Stemprofiel maken (12 seconden)", "🎙 Creare profil vocal (12 secunde)",
            "🎙 Hangprofil létrehozása (12 másodperc)");

        AddA(m, "enr_modal_inst",
            "Speak naturally into your microphone in a quiet room. You can talk freely in your own words or read the sample text below:",
            "Говоріть у мікрофон своїм звичайним голосом у тихій обстановці. Ви можете вільно розповісти про свої справи або прочитати текст нижче:",
            "Mluvte do mikrofonu svým běžným hlasem v klidném prostředí. Můžete mluvit vlastními slovy nebo přečíst ukázkový text níže:",
            "Hovorte do mikrofónu svojím bežným hlasom v tichom prostredí. Môžete hovoriť vlastnými slovami alebo prečítať ukážkový text nižšie:",
            "Mów do mikrofonu swoim naturalnym głosem w cichym otoczeniu. Możesz mówić własnymi słowami lub przeczytać poniższy tekst:",
            "Sprechen Sie in einem ruhigen Raum ganz normal in Ihr Mikrofon. Erzählen Sie frei oder lesen Sie den Beispieltext unten vor:",
            "Parlez naturellement dans votre micro dans un endroit calme. Vous pouvez improviser ou lire le texte ci-dessous :",
            "Hable con normalidad al micrófono en un lugar tranquilo. Puede hablar con sus propias palabras o leer el texto de ejemplo:",
            "Parla normalmente nel microfono in una stanza silenziosa. Puoi parlare liberamente o leggere il testo di esempio qui sotto:",
            "Fale naturalmente para o microfone num local silencioso. Pode falar livremente ou ler o texto de exemplo abaixo:",
            "Spreek op normale toon in uw microfoon in een stille ruimte. U kunt vrijuit praten of de onderstaande voorbeeldtekst voorlezen:",
            "Vorbiți natural la microfon într-o cameră liniștită. Puteți vorbi liber sau citi textul demonstrativ de mai jos:",
            "Beszéljen természetesen a mikrofonba csendes szobában. Beszélhet szabadon saját szavaival, vagy felolvashatja az alábbi szöveget:");

        AddA(m, "enr_sample_text",
            "“Hello everyone, I am testing my microphone audio quality right now. Everything seems to be working smoothly today, and I am looking forward to catching up on calls and relaxing later this evening. Hopefully my voice comes through clear and balanced without any background noise.”",
            "«Усім привіт, перевіряю якість звуку та роботу мікрофона. Сьогодні чудова погода, планую завершити поточні справи, зідзвонитися з друзями та трохи відпочити ввечері. Сподіваюся, мене чутно чітко, рівно і без стороннього шуму на фоні.»",
            "„Ahoj všichni, právě zkouším kvalitu zvuku a fungování svého mikrofonu. Dnes je venku hezké počasí, plánuji dokončit běžné úkoly, zavolat si s přáteli a večer si trochu odpočinout. Doufám, že je mě slyšet čistě, vyrovnaně a bez rušivého hluku v pozadí.“",
            "„Ahojte všetci, práve testujem kvalitu zvuku a fungovanie svojho mikrofónu. Dnes všetko beží plynulo, plánujem dokončiť bežné úlohy, zavolať si s priateľmi a večer si trochu oddýchnuť. Dúfam, že ma je počuť čisto, vyrovnane a bez rušivého šumu v pozadí.“",
            "„Cześć wszystkim, testuję właśnie jakość dźwięku i działanie mojego mikrofonu. Dzisiaj wszystko działa bardzo sprawnie, planuję dokończyć bieżące sprawy, porozmawiać ze znajomymi i odpocząć wieczorem. Mam nadzieję, że słychać mnie czysto i wyraźnie bez hałasu w tle.”",
            "„Hallo zusammen, ich teste gerade die Tonqualität meines Mikrofons. Heute läuft alles wunderbar, ich möchte meine Aufgaben erledigen, später mit Freunden telefonieren und am Abend entspannen. Hoffentlich ist meine Stimme klar, ausgewogen und ohne Hintergrundgeräusche zu hören.“",
            "« Bonjour à tous, je teste actuellement la qualité sonore de mon microphone. Tout fonctionne très bien aujourd'hui, je prévois de terminer mes tâches, d'appeler des amis et de me détendre ce soir. J'espère que ma voix est claire, équilibrée et sans aucun bruit de fond. »",
            "«Hola a todos, estoy probando la calidad de sonido de mi micrófono en este momento. Hoy todo funciona muy bien, planeo terminar mis tareas pendientes, hablar con amigos y descansar por la tarde. Espero que mi voz se escuche clara y sin ruido de fondo.»",
            "«Ciao a tutti, in questo momento sto provando la qualità audio del mio microfono. Oggi tutto funziona benissimo, penso di completare il lavoro, sentire gli amici in chiamata e rilassarmi stasera. Spero che la mia voce arrivi nitida, uniforme e senza rumori di fondo.»",
            "«Olá a todos, estou a testar a qualidade de som do meu microfone neste momento. Hoje tudo está a funcionar muito bem, planeio terminar as minhas tarefas, falar com amigos e descansar mais logo à noite. Espero que a minha voz se ouça clara e sem ruído de fundo.»",
            "“Hallo allemaal, ik test op dit moment de geluidskwaliteit van mijn microfoon. Alles werkt vandaag uitstekend, ik ben van plan mijn taken af te ronden, met vrienden te bellen en vanavond rustig te ontspannen. Hopelijk klinkt mijn stem helder en zonder achtergrondgeluid.”",
            "„Salutare tuturor, în acest moment testez calitatea sunetului microfonului meu. Totul merge foarte bine astăzi, plănuiesc să termin treburile curente, să vorbesc cu prietenii și să mă relaxez diseară. Sper că vocea mea se aude clar, echilibrat și fără zgomot de fundal.”",
            "„Sziasztok, éppen a mikrofonom hangminőségét tesztelem. Ma minden remekül működik, tervezem befejezni a napi feladataimat, beszélni a barátaimmal, este pedig kicsit kikapcsolódni. Remélem, a hangom tisztán, egyenletesen és háttérzaj nélkül hallható.”");

        AddA(m, "enr_recording",
            "Recording voice sample...", "Триває запис зразка голосу...", "Probíhá nahrávání vzorku hlasu...", "Prebieha nahrávanie vzorky hlasu...",
            "Trwa nagrywanie próbki głosu...", "Stimmprobe wird aufgenommen...", "Enregistrement de l'échantillon vocal...", "Grabando muestra de voz...",
            "Registrazione campione vocale...", "A gravar amostra de voz...", "Stemmonster opnemen...", "Se înregistrează mostra vocală...",
            "Hangminta rögzítése folyamatban...");

        AddA(m, "btn_cancel",
            "Cancel", "Скасувати", "Zrušit", "Zrušiť", "Anuluj", "Abbrechen", "Annuler", "Cancelar",
            "Annulla", "Cancelar", "Annuleren", "Anulare", "Mégse");

        AddA(m, "enr_short_err",
            "Recording was too short (at least 4 seconds of speech required).",
            "Запис занадто короткий (потрібно щонайменше 4 секунди мовлення).",
            "Nahrávka je příliš krátká (jsou vyžadovány alespoň 4 sekundy řeči).",
            "Nahrávka je príliš krátka (vyžadujú sa aspoň 4 sekundy reči).",
            "Nagranie jest zbyt krótkie (wymagane są co najmniej 4 sekundy mowy).",
            "Aufnahme zu kurz (mindestens 4 Sekunden Sprache erforderlich).",
            "L'enregistrement est trop court (au moins 4 secondes de parole requises).",
            "La grabación es demasiado corta (se requieren al menos 4 segundos de voz).",
            "Registrazione troppo breve (servono almeno 4 secondi di parlato).",
            "Gravação demasiado curta (são necessários pelo menos 4 segundos de fala).",
            "Opname te kort (minimaal 4 seconden spraak vereist).",
            "Înregistrare prea scurtă (sunt necesare cel puțin 4 secunde de vorbire).",
            "A felvétel túl rövid (legalább 4 másodperc beszéd szükséges).");

        AddA(m, "enr_quiet_err",
            "The recorded voice level is too low. Please speak slightly closer to your microphone.",
            "Голос на записі занадто тихий. Будь ласка, говоріть трохи ближче до мікрофона.",
            "Nahraný hlas je příliš tichý. Mluvte prosím o něco blíže k mikrofonu.",
            "Nahraný hlas je príliš tichý. Hovorte prosím trochu bližšie k mikrofónu.",
            "Nagrany głos jest zbyt cichy. Mów nieco bliżej mikrofonu.",
            "Die Aufnahme ist zu leise. Bitte sprechen Sie etwas näher am Mikrofon.",
            "Le volume enregistré est trop faible. Parlez un peu plus près du microphone.",
            "El volumen grabado es demasiado bajo. Hable un poco más cerca del micrófono.",
            "Il volume registrato è troppo basso. Parla un po' più vicino al microfono.",
            "O volume gravado está muito baixo. Fale um pouco mais perto do microfone.",
            "Het opnamevolume is te zacht. Spreek iets dichter bij uw microfoon.",
            "Volumul înregistrat este prea scăzut. Vorbiți puțin mai aproape de microfon.",
            "A felvett hang túl halk. Kérjük, beszéljen kicsit közelebb a mikrofonhoz.");

        AddA(m, "enr_ok_msg",
            "Voice profile created successfully. SoloVoice AI is now isolating your voice.",
            "Голосовий профіль успішно створено. Тепер система виділяє саме ваш голос.",
            "Hlasový profil byl úspěšně vytvořen. Systém nyní izoluje pouze váš hlas.",
            "Hlasový profil bol úspešne vytvorený. Systém teraz izoluje iba váš hlas.",
            "Profil głosowy został utworzony. System izoluje teraz Twój głos.",
            "Stimmprofil erfolgreich erstellt. SoloVoice AI isoliert jetzt Ihre Stimme.",
            "Profil vocal créé avec succès. SoloVoice AI isole désormais votre voix.",
            "Perfil de voz creado con éxito. SoloVoice AI ahora aísla su voz.",
            "Profilo vocale creato con successo. SoloVoice AI ora isola la tua voce.",
            "Perfil de voz criado com sucesso. O SoloVoice AI está agora a isolar a sua voz.",
            "Stemprofiel succesvol aangemaakt. SoloVoice AI isoleert nu uw stem.",
            "Profilul vocal a fost creat cu succes. SoloVoice AI vă izolează acum vocea.",
            "A hangprofil sikeresen elkészült. A SoloVoice AI mostantól az Ön hangját emeli ki.");

        AddA(m, "dlg_prof_created",
            "Voice Profile Created", "Голосовий профіль створено", "Hlasový profil vytvořen", "Hlasový profil vytvorený",
            "Profil głosowy utworzony", "Stimmprofil erstellt", "Profil vocal créé", "Perfil de voz creado",
            "Profilo vocale creato", "Perfil de voz criado", "Stemprofiel aangemaakt", "Profil vocal creat", "Hangprofil létrehozva");

        AddA(m, "dlg_rec_incomplete",
            "Recording Incomplete", "Повторіть запис", "Opakujte nahrávání", "Zopakujte nahrávanie",
            "Powtórz nagranie", "Aufnahme wiederholen", "Réessayez l'enregistrement", "Repita la grabación",
            "Ripeti registrazione", "Repetir gravação", "Opname herhalen", "Repetați înregistrarea", "Ismételje meg a felvételt");

        AddA(m, "dlg_reset_title",
            "Reset Voice Profile", "Скидання голосового профілю", "Obnovení hlasového profilu", "Obnovenie hlasového profilu",
            "Reset profilu głosowego", "Stimmprofil zurücksetzen", "Réinitialiser le profil vocal", "Restablecer perfil de voz",
            "Reimposta profilo vocale", "Repor perfil de voz", "Stemprofiel resetten", "Resetare profil vocal", "Hangprofil visszaállítása");

        AddA(m, "dlg_reset_body",
            "Delete your saved voice profile so you can record a fresh voice sample?",
            "Видалити збережений голосовий профіль, щоб записати зразок заново?",
            "Smazat uložený hlasový profil, abyste mohli nahrát nový vzorek hlasu?",
            "Odstrániť uložený hlasový profil, aby ste mohli nahrať novú vzorku hlasu?",
            "Usunąć zapisany profil głosowy, aby nagrać nową próbkę?",
            "Gespeichertes Stimmprofil löschen, um eine neue Probe aufzunehmen?",
            "Supprimer le profil vocal enregistré pour faire un nouvel enregistrement ?",
            "¿Eliminar el perfil de voz guardado para grabar una nueva muestra?",
            "Eliminare il profilo vocale salvato per registrare un nuovo campione?",
            "Eliminar o perfil de voz guardado para gravar uma nova amostra?",
            "Opgeslagen stemprofiel verwijderen om een nieuw stemmonster op te nemen?",
            "Ștergeți profilul vocal salvat pentru a înregistra o mostră nouă?",
            "Törli a mentett hangprofilt, hogy új hangmintát rögzíthessen?");

        AddA(m, "btn_delete",
            "Delete", "Видалити", "Smazat", "Odstrániť", "Usuń", "Löschen", "Supprimer", "Eliminar",
            "Elimina", "Eliminar", "Verwijderen", "Șterge", "Törlés");

        // 10-Second Mic Test
        AddA(m, "test_title",
            "Microphone Test (10s)", "Перевірка мікрофона (10 сек)", "Test mikrofonu (10 s)", "Test mikrofónu (10 s)",
            "Test mikrofonu (10 s)", "Mikrofontest (10 Sek.)", "Test du micro (10 s)", "Prueba de micrófono (10 s)",
            "Test microfono (10 s)", "Teste de microfone (10 s)", "Microfoontest (10 s)", "Test microfon (10 s)", "Mikrofonteszt (10 mp)");

        AddA(m, "test_desc",
            "Record 10 seconds of speech to compare raw ('Original') vs. isolated ('Processed') audio, or monitor your voice live.",
            "Запишіть 10 секунд мовлення, щоб порівняти сирий звук («Оригінал») та очищений («З обробкою») або послухати себе наживо.",
            "Nahrajte 10 sekund řeči pro porovnání původního („Originál“) a vyčištěného („Upravený“) zvuku, nebo si zapněte živý odposlech.",
            "Nahrajte 10 sekúnd reči na porovnanie pôvodného („Originál“) a vyčisteného („Upravený“) zvuku, alebo si zapnite živý odposluch.",
            "Nagraj 10 sekund mowy, aby porównać dźwięk „Oryginał” oraz „Po obróbce” lub włącz odsłuch na żywo.",
            "Nehmen Sie 10 Sekunden Sprache auf, um „Original“ und „Bearbeitet“ zu vergleichen, oder hören Sie sich live.",
            "Enregistrez 10 secondes de voix pour comparer l'audio « Original » et « Traité », ou écoutez-vous en direct.",
            "Grabe 10 segundos de voz para comparar el audio «Original» y «Procesado», o escúchese en tiempo real.",
            "Registra 10 secondi di voce per confrontare «Originale» ed «Elaborato», o ascoltati in tempo reale.",
            "Grave 10 segundos de voz para comparar «Original» e «Processado», ou oiça-se em tempo real.",
            "Neem 10 seconden spraak op om 'Origineel' en 'Bewerkt' te vergelijken, of luister live mee.",
            "Înregistrați 10 secunde pentru a compara sunetul «Original» și «Procesat», sau ascultați-vă live.",
            "Rögzítsen 10 másodperc beszédet az „Eredeti” és „Feldolgozott” hang összehasonlításához, vagy hallgassa vissza élőben.");

        AddA(m, "mon_on",
            "🎧 Listen: ON", "🎧 Прослуховування: УВІМК", "🎧 Odposlech: ZAP", "🎧 Odposluch: ZAP",
            "🎧 Odsłuch: WŁ.", "🎧 Mithören: EIN", "🎧 Écoute : ON", "🎧 Escuchar: ON",
            "🎧 Ascolto: ON", "🎧 Ouvir: ON", "🎧 Meeluisteren: AAN", "🎧 Ascultare: PORNIT", "🎧 Visszahallgatás: BE");

        AddA(m, "mon_off",
            "🎧 Listen: OFF", "🎧 Прослуховування: ВИМК", "🎧 Odposlech: VYP", "🎧 Odposluch: VYP",
            "🎧 Odsłuch: WYŁ.", "🎧 Mithören: AUS", "🎧 Écoute : OFF", "🎧 Escuchar: OFF",
            "🎧 Ascolto: OFF", "🎧 Ouvir: OFF", "🎧 Meeluisteren: UIT", "🎧 Ascultare: OPRIT", "🎧 Visszahallgatás: KI");

        AddA(m, "mon_active",
            "Sidetone active", "Моніторинг активний", "Odposlech aktivní", "Odposluch aktívny",
            "Odsłuch aktywny", "Mithören aktiv", "Écoute active", "Monitoreo activo",
            "Monitoraggio attivo", "Monitorização ativa", "Monitoring actief", "Monitorizare activă", "Monitorozás aktív");

        AddA(m, "btn_rec_test",
            "🔴 Record Test (10s)", "🔴 Записати тест (10 сек)", "🔴 Nahrát test (10 s)", "🔴 Nahrať test (10 s)",
            "🔴 Nagraj test (10 s)", "🔴 Test aufnehmen (10s)", "🔴 Enregistrer (10 s)", "🔴 Grabar prueba (10s)",
            "🔴 Registra test (10s)", "🔴 Gravar teste (10s)", "🔴 Test opnemen (10s)", "🔴 Înregistrează test (10s)", "🔴 Tesztfelvétel (10 mp)");

        AddA(m, "rec_progress",
            "⏺ Recording... {0}s ({1:F0}%)", "⏺ Запис... {0} сек ({1:F0}%)", "⏺ Nahrávání... {0} s ({1:F0}%)", "⏺ Nahrávanie... {0} s ({1:F0}%)",
            "⏺ Nagrywanie... {0} s ({1:F0}%)", "⏺ Aufnahme... {0}s ({1:F0}%)", "⏺ Enregistrement... {0} s ({1:F0}%)", "⏺ Grabando... {0}s ({1:F0}%)",
            "⏺ Registrazione... {0}s ({1:F0}%)", "⏺ A gravar... {0}s ({1:F0}%)", "⏺ Opnemen... {0}s ({1:F0}%)", "⏺ Înregistrare... {0}s ({1:F0}%)", "⏺ Felvétel... {0} mp ({1:F0}%)");

        AddA(m, "rec_speak",
            "Speak into your microphone...", "Говоріть у мікрофон...", "Mluvte do mikrofonu...", "Hovorte do mikrofónu...",
            "Mów do mikrofonu...", "Sprechen Sie ins Mikrofon...", "Parlez dans le micro...", "Hable al micrófono...",
            "Parla nel microfono...", "Fale para o microfone...", "Spreek in uw microfoon...", "Vorbiți în microfon...", "Beszéljen a mikrofonba...");

        AddA(m, "rec_ready",
            "10s sample ready", "Тест записано (10 сек)", "Test nahrán (10 s)", "Test nahraný (10 s)",
            "Nagranie gotowe (10 s)", "10s-Aufnahme bereit", "Test prêt (10 s)", "Muestra lista (10 s)",
            "Test pronto (10 s)", "Amostra pronta (10 s)", "10s-opname gereed", "Test pregătit (10 s)", "10 mp-es felvétel kész");

        AddA(m, "btn_play_raw",
            "▶ Original", "▶ Оригінал", "▶ Originál", "▶ Originál", "▶ Oryginał", "▶ Original", "▶ Original", "▶ Original",
            "▶ Originale", "▶ Original", "▶ Origineel", "▶ Original", "▶ Eredeti");

        AddA(m, "btn_play_clean",
            "▶ Processed", "▶ З обробкою", "▶ Upravený", "▶ Upravený", "▶ Po obróbce", "▶ Bearbeitet", "▶ Traité", "▶ Procesado",
            "▶ Elaborato", "▶ Processado", "▶ Bewerkt", "▶ Procesat", "▶ Feldolgozott");

        // Processing Settings, Presets & Mic Types
        AddA(m, "proc_title",
            "Voice Processing Settings", "Параметри обробки голосу", "Nastavení zpracování hlasu", "Nastavenia spracovania hlasu",
            "Parametry przetwarzania głosu", "Sprachverarbeitungseinstellungen", "Paramètres de traitement vocal", "Ajustes de procesamiento de voz",
            "Impostazioni elaborazione vocale", "Definições de processamento de voz", "Instellingen spraakverwerking", "Setări procesare vocală",
            "Hangfeldolgozási beállítások");

        AddA(m, "pre_max", "Maximum", "Максимум", "Maximum", "Maximum", "Maksimum", "Maximum", "Maximum", "Máximo", "Massimo", "Máximo", "Maximum", "Maxim", "Maximum");
        AddA(m, "pre_max_sub",
            "Dual AI (TSE + RNNoise)", "Подвійний ШІ (TSE + RNNoise)", "Duální AI (TSE + RNNoise)", "Duálna AI (TSE + RNNoise)",
            "Podwójne AI (TSE + RNNoise)", "Dual-KI (TSE + RNNoise)", "Double IA (TSE + RNNoise)", "Doble IA (TSE + RNNoise)",
            "Doppia IA (TSE + RNNoise)", "Dupla IA (TSE + RNNoise)", "Dubbele AI (TSE + RNNoise)", "Dublu AI (TSE + RNNoise)", "Dupla MI (TSE + RNNoise)");

        AddA(m, "pre_max_exp",
            "Maximum Mode (Dual AI: TSE + RNNoise): crushes severe background noise and chatter completely (voice may sound slightly synthetic).",
            "Режим «Максимум» (Подвійний ШІ: TSE + RNNoise): максимально жорстко глушить будь-які шуми та чуже мовлення навколо (голос може звучати трохи роботизовано).",
            "Režim „Maximum“ (Duální AI: TSE + RNNoise): maximálně potlačí silný hluk a cizí hlasy v okolí (hlas může znít mírně synteticky).",
            "Režim „Maximum“ (Duálna AI: TSE + RNNoise): maximálne potlačí silný hluk a cudzie hlasy v okolí (hlas môže znieť mierne synteticky).",
            "Tryb „Maksimum” (Podwójne AI: TSE + RNNoise): maksymalnie wycisza silny hałas i cudze rozmowy (głos może brzmieć lekko syntetycznie).",
            "Modus „Maximum“ (Dual-KI: TSE + RNNoise): unterdrückt starken Lärm und Gespräche maximal (Stimme kann leicht synthetisch klingen).",
            "Mode « Maximum » (Double IA : TSE + RNNoise) : supprime au maximum les bruits forts et les voix proches (timbre légèrement synthétique).",
            "Modo «Máximo» (Doble IA: TSE + RNNoise): elimina al máximo el ruido fuerte y voces cercanas (la voz puede sonar algo sintética).",
            "Modalità «Massimo» (Doppia IA: TSE + RNNoise): elimina al massimo rumori forti e voci vicine (la voce può suonare lievemente sintetica).",
            "Modo «Máximo» (Dupla IA: TSE + RNNoise): suprime ao máximo ruídos fortes e conversas próximas (a voz pode soar ligeiramente sintética).",
            "Modus 'Maximum' (Dubbele AI: TSE + RNNoise): onderdrukt zwaar lawaai en spraak maximaal (stem kan licht synthetisch klinken).",
            "Mod «Maxim» (Dublu AI: TSE + RNNoise): elimină la maximum zgomotul puternic și vocile din jur (vocea poate suna ușor sintetic).",
            "„Maximum” mód (Dupla MI: TSE + RNNoise): maximálisan elnyomja az erős zajt és beszédet (a hang kissé szintetikusnak tűnhet).");

        AddA(m, "pre_bal", "Balanced", "Збалансований", "Vyvážený", "Vyvážený", "Zbalansowany", "Ausgewogen", "Équilibré", "Equilibrado", "Bilanciato", "Equilibrado", "Gebalanceerd", "Echilibrat", "Kiegyensúlyozott");
        AddA(m, "pre_bal_sub",
            "Natural Voice (1 AI)", "Живий голос (1 ШІ)", "Přirozený hlas (1 AI)", "Prirodzený hlas (1 AI)",
            "Naturalny głos (1 AI)", "Natürliche Stimme (1 KI)", "Voix naturelle (1 IA)", "Voz natural (1 IA)",
            "Voce naturale (1 IA)", "Voz natural (1 IA)", "Natuurlijke stem (1 AI)", "Voce naturală (1 AI)", "Természetes hang (1 MI)");

        AddA(m, "pre_bal_exp",
            "Balanced Mode (Single AI): secondary denoiser disabled — clean voice isolation with natural, organic vocal warmth.",
            "Режим «Збалансований» (1 ШІ): другий шумодав вимкнено — чиста ізоляція вашого голосу зі збереженням живого природного тембру.",
            "Režim „Vyvážený“ (1 AI): druhý filtr je vypnutý — čistá izolace vašeho hlasu se zachováním přirozené barvy hlasu.",
            "Režim „Vyvážený“ (1 AI): druhý filter je vypnutý — čistá izolácia vášho hlasu so zachovaním prirodzenej farby hlasu.",
            "Tryb „Zbalansowany” (1 AI): drugi filtr wyłączony — czysta izolacja głosu przy zachowaniu naturalnego brzmienia.",
            "Modus „Ausgewogen“ (1 KI): Zweitfilter deaktiviert — saubere Stimmisolierung mit natürlicher Stimmwärme.",
            "Mode « Équilibré » (1 IA) : filtre secondaire désactivé — isolation nette avec un timbre vocal naturel.",
            "Modo «Equilibrado» (1 IA): segundo filtro desactivado — aislamiento limpio conservando la calidez natural de la voz.",
            "Modalità «Bilanciato» (1 IA): secondo filtro disattivato — isolamento pulito con timbro vocale caldo e naturale.",
            "Modo «Equilibrado» (1 IA): filtro secundário desativado — isolamento limpo com timbre vocal natural.",
            "Modus 'Gebalanceerd' (1 AI): tweede filter uitgeschakeld — schone stemisolatie met natuurlijke stemwarmte.",
            "Mod «Echilibrat» (1 AI): al doilea filtru dezactivat — izolare curată cu păstrarea timbrului natural al vocii.",
            "„Kiegyensúlyozott” mód (1 MI): második szűrő kikapcsolva — tiszta hangizoláció természetes hangszínnel.");

        AddA(m, "pre_soft", "Gentle", "М'який", "Jemný", "Jemný", "Łagodny", "Sanft", "Doux", "Suave", "Delicato", "Suave", "Zacht", "Blând", "Lágy");
        AddA(m, "pre_soft_sub",
            "Quiet Room (1 AI)", "Тиха кімната (1 ШІ)", "Tichá místnost (1 AI)", "Tichá miestnosť (1 AI)",
            "Cichy pokój (1 AI)", "Ruhiger Raum (1 KI)", "Pièce calme (1 IA)", "Sala silenciosa (1 IA)",
            "Stanza silenziosa (1 IA)", "Sala silenciosa (1 IA)", "Stille kamer (1 AI)", "Cameră liniștită (1 AI)", "Csendes szoba (1 MI)");

        AddA(m, "pre_soft_exp",
            "Gentle Mode (Single AI): light ambient hum cleanup for quiet rooms with zero synthetic coloration.",
            "Режим «М'який» (1 ШІ): делікатне очищення легкого фонового гулу для тихої кімнати без спотворення голосу.",
            "Režim „Jemný“ (1 AI): citlivé odstranění lehkého šumu pro tiché místnosti bez zkreslení hlasu.",
            "Režim „Jemný“ (1 AI): citlivé odstránenie ľahkého šumu pre tiché miestnosti bez skreslenia hlasu.",
            "Tryb „Łagodny” (1 AI): delikatne usuwanie lekkiego szumu tła dla cichego pokoju bez zniekształceń.",
            "Modus „Sanft“ (1 KI): dezente Entfernung leiser Hintergrundgeräusche für ruhige Räume ohne Verfärbung.",
            "Mode « Doux » (1 IA) : nettoyage léger du bruit ambiant pour les pièces calmes sans altération vocale.",
            "Modo «Suave» (1 IA): limpieza delicada de ruido leve para salas tranquilas sin alterar la voz.",
            "Modalità «Delicato» (1 IA): pulizia leggera del fruscio per stanze silenziose senza alcuna alterazione vocale.",
            "Modo «Suave» (1 IA): limpeza suave de ruído leve para salas silenciosas sem coloração artificial.",
            "Modus 'Zacht' (1 AI): lichte ruisonderdrukking voor stille kamers zonder enige vervorming.",
            "Mod «Blând» (1 AI): curățare fină a zgomotului ușor pentru camere liniștite, fără distorsiuni.",
            "„Lágy” mód (1 MI): finom háttérzaj-szűrés csendes szobákhoz, mesterséges elszíneződés nélkül.");

        AddA(m, "pre_cust_dual",
            "Custom Mode (Dual AI active): using your manually adjusted parameters below.",
            "Ручний режим (на базі «Максимум» із подвійним ШІ): активні ваші індивідуальні налаштування нижче.",
            "Vlastní režim (Duální AI aktivní): používají se vaše ručně upravené parametry níže.",
            "Vlastný režim (Duálna AI aktívna): používajú sa vaše ručne upravené parametre nižšie.",
            "Tryb własny (Podwójne AI aktywne): działają Twoje ręczne ustawienia poniżej.",
            "Benutzerdefiniert (Dual-KI aktiv): Ihre manuellen Einstellungen unten sind aktiv.",
            "Mode personnalisé (Double IA active) : utilise vos réglages manuels ci-dessous.",
            "Modo personalizado (Doble IA activa): usando sus ajustes manuales inferiores.",
            "Modalità personalizzata (Doppia IA attiva): parametri manuali attivi qui sotto.",
            "Modo personalizado (Dupla IA ativa): a usar os seus ajustes manuais abaixo.",
            "Aangepaste modus (Dubbele AI actief): uw handmatige instellingen hieronder zijn actief.",
            "Mod personalizat (Dublu AI activ): se folosesc setările manuale de mai jos.",
            "Egyéni mód (Dupla MI aktív): az alábbi kézi beállítások érvényesek.");

        AddA(m, "pre_cust_single",
            "Custom Mode (Single AI, natural timbre): using your manually adjusted parameters below.",
            "Ручний режим (1 ШІ, природний тембр): активні ваші індивідуальні налаштування нижче.",
            "Vlastní režim (1 AI, přirozený tón): používají se vaše ručně upravené parametry níže.",
            "Vlastný režim (1 AI, prirodzený tón): používajú sa vaše ručne upravené parametre nižšie.",
            "Tryb własny (1 AI, naturalny głos): działają Twoje ręczne ustawienia poniżej.",
            "Benutzerdefiniert (1 KI, natürlicher Klang): Ihre manuellen Einstellungen unten sind aktiv.",
            "Mode personnalisé (1 IA, timbre naturel) : utilise vos réglages manuels ci-dessous.",
            "Modo personalizado (1 IA, voz natural): usando sus ajustes manuales inferiores.",
            "Modalità personalizzata (1 IA, timbro naturale): parametri manuali attivi qui sotto.",
            "Modo personalizado (1 IA, timbre natural): a usar os seus ajustes manuais abaixo.",
            "Aangepaste modus (1 AI, natuurlijke klank): uw handmatige instellingen hieronder zijn actief.",
            "Mod personalizat (1 AI, timbru natural): se folosesc setările manuale de mai jos.",
            "Egyéni mód (1 MI, természetes hangszín): az alábbi kézi beállítások érvényesek.");

        AddA(m, "mic_hdr",
            "Your Microphone Type (Acoustic Calibration):", "Тип вашого мікрофона (калібрування частот):", "Typ vašeho mikrofonu (akustická kalibrace):", "Typ vášho mikrofónu (akustická kalibrácia):",
            "Typ Twojego mikrofonu (kalibracja akustyczna):", "Ihr Mikrofontyp (Akustische Kalibrierung):", "Type de votre microphone (calibrage acoustique) :", "Tipo de micrófono (calibración acústica):",
            "Tipo di microfono (calibrazione acustica):", "Tipo de microfone (calibração acústica):", "Uw microfoontype (akoestische kalibratie):", "Tipul microfonului (calibrare acustică):",
            "Mikrofon típusa (akusztikai kalibrálás):");

        AddA(m, "mic_headset", "🎧 Headset", "🎧 Гарнітура", "🎧 Sluchátka", "🎧 Slúchadlá", "🎧 Słuchawki", "🎧 Headset", "🎧 Casque", "🎧 Auriculares", "🎧 Cuffie", "🎧 Headset", "🎧 Headset", "🎧 Căști", "🎧 Headset");
        AddA(m, "mic_condenser", "🎙 Condenser", "🎙 Конденсаторний", "🎙 Kondenzátorový", "🎙 Kondenzátorový", "🎙 Pojemnościowy", "🎙 Kondensator", "🎙 Statique", "🎙 Condensador", "🎙 Condensatore", "🎙 Condensador", "🎙 Condensator", "🎙 Condensator", "🎙 Kondenzátor");
        AddA(m, "mic_dynamic", "🎤 Dynamic", "🎤 Динамічний", "🎤 Dynamický", "🎤 Dynamický", "🎤 Dynamiczny", "🎤 Dynamisch", "🎤 Dynamique", "🎤 Dinámico", "🎤 Dinamico", "🎤 Dinâmico", "🎤 Dynamisch", "🎤 Dinamic", "🎤 Dinamikus");
        AddA(m, "mic_laptop", "💻 Laptop / Cam", "💻 Ноутбук / Вебка", "💻 Notebook / Cam", "💻 Notebook / Cam", "💻 Laptop / Kamera", "💻 Laptop / Webcam", "💻 Portable / Cam", "💻 Portátil / Cam", "💻 Portatile / Cam", "💻 Portátil / Cam", "💻 Laptop / Webcam", "💻 Laptop / Cam", "💻 Laptop / Kamera");

        AddA(m, "mic_exp_headset",
            "🎧 Headset / Lavalier: filters close-mic breath plosives (105 Hz), restores warm chest body, and smooths harsh midrange peaks.",
            "🎧 Гарнітура / Петличка: відсікає задування від дихання біля рота (105 Гц), повертає голосу теплий низ і згладжує різку середину.",
            "🎧 Sluchátka / Klopový mikrofon: odfiltruje nárazy dechu u úst (105 Hz), dodá hlasu teplé basy a zjemní ostré středy.",
            "🎧 Slúchadlá / Klopový mikrofón: odfiltruje nárazy dychu pri ústach (105 Hz), dodá hlasu teplé basy a zjemní ostré stredy.",
            "🎧 Słuchawki / Krawatowy: usuwa podmuchy oddechu blisko ust (105 Hz), przywraca ciepły dół i wygładza ostre średnie tony.",
            "🎧 Headset / Ansteckmikrofon: filtert Atemgeräusche nah am Mund (105 Hz), gibt Brustwärme zurück und glättet scharfe Mitten.",
            "🎧 Casque / Cravate : filtre les souffles proches de la bouche (105 Hz), redonne du corps et adoucit les médiums durs.",
            "🎧 Auriculares / Solapa: filtra el soplo del aliento cercano (105 Hz), devuelve cuerpo grave y suaviza los medios ásperos.",
            "🎧 Cuffie / Lavalier: filtra i soffi ravvicinati (105 Hz), restituisce corpo ai bassi e ammorbidisce i medi aspri.",
            "🎧 Headset / Lapela: filtra sopros próximos da boca (105 Hz), devolve graves quentes e suaviza médios agressivos.",
            "🎧 Headset / Dasspeld: filtert ademstoten dicht bij de mond (105 Hz), herstelt warme lage tonen en verzacht scherpe middentonen.",
            "🎧 Căști / Lavalieră: filtrează suflul apropiat (105 Hz), redă căldura gravă și netezește mediile stridente.",
            "🎧 Headset / Csíptetős: kiszűri a közeli levegőbefújást (105 Hz), visszaadja a meleg mélyeket és lágyítja az éles közepeket.");

        AddA(m, "mic_exp_condenser",
            "🎙 Condenser (USB / Studio): cleans low desk rumble and room boxiness while gently taming bright condenser sibilance ('s', 'sh').",
            "🎙 Конденсаторний (USB / студійний): прибирає низький гул столу та луну кімнати, а де-есер м'яко стримує яскраві свистячі «с» та «ц».",
            "🎙 Kondenzátorový (USB / studiový): čistí dunění stolu a ozvěnu místnosti, de-esser jemně krotí ostré sykavky „s“ a „c“.",
            "🎙 Kondenzátorový (USB / štúdiový): čistí dunenie stola a ozvenu miestnosti, de-esser jemne krotí ostré sykavky „s“ a „c“.",
            "🎙 Pojemnościowy (USB / studyjny): usuwa drgania biurka i pogłos pokoju, a de-esser łagodzi jasne głoski syczące „s” i „c”.",
            "🎙 Kondensator (USB / Studio): bereinigt Tischrumpeln und Raumhall, während der De-Esser scharfe „s“-Laute sanft zähmt.",
            "🎙 Statique / USB : élimine les vibrations du bureau et la résonance de pièce tout en adoucissant les sifflantes brillantes.",
            "🎙 Condensador (USB / estudio): limpia vibraciones de mesa y resonancia de sala mientras suaviza las «s» brillantes.",
            "🎙 Condensatore (USB / studio): riduce vibrazioni della scrivania e rimbombo, attenuando dolcemente le «s» sibilanti.",
            "🎙 Condensador (USB / estúdio): limpa vibrações da secretária e eco da sala, suavizando as sibilantes brilhantes.",
            "🎙 Condensator (USB / studio): verwijdert bureautrillingen en kamergalm en temt scherpe 's'-klanken.",
            "🎙 Condensator (USB / studio): curăță vibrațiile biroului și ecoul camerei, atenuând ușor consoanele sibilante.",
            "🎙 Kondenzátor (USB / stúdió): csökkenti az asztali dübörgést és szobazengést, finoman lágyítva az éles „sz” hangokat.");

        AddA(m, "mic_exp_dynamic",
            "🎤 Dynamic (Fifine AM8, Shure, etc.): controls close-talk proximity mud and opens up upper clarity for crisp articulation.",
            "🎤 Динамічний (Fifine AM8, Shure тощо): прибирає глухе бубоніння поблизу капсуля та розкриває верхні частоти для чіткої дикції.",
            "🎤 Dynamický (Fifine AM8, Shure aj.): potlačí dunění zblízka u kapsle a otevře výšky pro čistou výslovnost.",
            "🎤 Dynamický (Fifine AM8, Shure a i.): potlačí dunenie zblízka pri kapsule a otvorí výšky pre čistú výslovnosť.",
            "🎤 Dynamiczny (Fifine AM8, Shure itp.): redukuje dudnienie z bliska i otwiera górne pasmo dla wyraźnej dykcji.",
            "🎤 Dynamisch (Fifine AM8, Shure usw.): reduziert Nahbesprechungs-Mulm und öffnet die Höhen für klare Artikulation.",
            "🎤 Dynamique (Fifine AM8, Shure, etc.) : réduit l'effet de proximité sourd et ouvre les aigus pour une diction nette.",
            "🎤 Dinámico (Fifine AM8, Shure, etc.): controla el retumbo por cercanía y abre los agudos para mayor nitidez.",
            "🎤 Dinamico (Fifine AM8, Shure, ecc.): controlla il rimbombo ravvicinato e apre le alte frequenze per una dizione nitida.",
            "🎤 Dinâmico (Fifine AM8, Shure, etc.): controla graves excessivos de proximidade e abre os agudos para dicção clara.",
            "🎤 Dynamisch (Fifine AM8, Shure, enz.): beperkt nabijheidsbrom en opent hoge tonen voor heldere articulatie.",
            "🎤 Dinamic (Fifine AM8, Shure etc.): controlează efectul de proximitate înfundat și deschide înaltele pentru dicție clară.",
            "🎤 Dinamikus (Fifine AM8, Shure stb.): csökkenti a közeli dörmögést és megnyitja a magasakat a tiszta artikulációért.");

        AddA(m, "mic_exp_laptop",
            "💻 Laptop / Webcam: cuts chassis fan hum (120 Hz), removes hollow room boxiness, and boosts distant speech clarity.",
            "💻 Ноутбук / Вебка: зрізає низький гул корпусу (120 Гц), прибирає «ефект бочки» на відстані та підсилює розбірливість тихого мовлення.",
            "💻 Notebook / Webkamera: ořízne hučení větráků šasi (120 Hz), odstraní „sudový“ zvuk z dálky a zvýrazní tichou řeč.",
            "💻 Notebook / Webkamera: oreže hučanie ventilátorov (120 Hz), odstráni „sudový“ zvuk z diaľky a zvýrazní tichú reč.",
            "💻 Laptop / Kamerka: odcina szum obudowy i wentylatorów (120 Hz), usuwa „pudełkowy” pogłos i wzmacnia cichą mowę.",
            "💻 Laptop / Webcam: filtert Lüfterbrummen (120 Hz), entfernt hohlen Raumklang und verstärkt leise Sprache auf Distanz.",
            "💻 PC portable / Webcam : coupe le bourdonnement des ventilateurs (120 Hz), réduit la résonance creuse et clarifie la voix éloignée.",
            "💻 Portátil / Webcam: corta el zumbido del ventilador (120 Hz), elimina el eco hueco y refuerza la claridad a distancia.",
            "💻 Portatile / Webcam: taglia il ronzio delle ventole (120 Hz), rimuove l'effetto scatola e migliora la chiarezza a distanza.",
            "💻 Portátil / Webcam: corta o ruído da ventoinha (120 Hz), remove o som oco da sala e reforça a clareza à distância.",
            "💻 Laptop / Webcam: filtert ventilatorgeruis (120 Hz), verwijdert hol kamergeluid en versterkt spraak op afstand.",
            "💻 Laptop / Webcam: taie zumzetul ventilatoarelor (120 Hz), elimină sunetul «din butoi» și întărește claritatea la distanță.",
            "💻 Laptop / Webkamera: levágja a ventilátorzúgást (120 Hz), megszünteti a dobozhangot és kiemeli a távoli beszédet.");

        // Sliders & Checkboxes
        AddA(m, "sl_tse",
            "Target Voice Isolation (AI TSE)", "Ізоляція цільового голосу (AI TSE)", "Izolace cílového hlasu (AI TSE)", "Izolácia cieľového hlasu (AI TSE)",
            "Izolacja głosu docelowego (AI TSE)", "Zielstimmen-Isolierung (AI TSE)", "Isolation de la voix cible (AI TSE)", "Aislamiento de voz objetivo (AI TSE)",
            "Isolamento voce bersaglio (AI TSE)", "Isolamento da voz alvo (AI TSE)", "Doelstem-isolatie (AI TSE)", "Izolarea vocii țintă (AI TSE)", "Célhang-izoláció (AI TSE)");

        AddA(m, "sl_tse_desc",
            "Separates your enrolled voice from other people talking and room noise. Higher % suppresses background chatter more strongly; lower % keeps more natural room acoustics.",
            "Відділяє саме ваш голос (за записаним зразком) від чужих розмов та шуму. Що вищий %, то сильніше глушаться сторонні голоси; на менших значеннях залишається більше природної акустики.",
            "Odděluje váš hlas (podle nahraného vzorku) od cizích rozhovorů a hluku. Vyšší % silněji potlačuje okolní hlasy; nižší % ponechává více přirozené akustiky místnosti.",
            "Oddeľuje váš hlas (podľa nahranej vzorky) od cudzích rozhovorov a hluku. Vyššie % silnejšie potláča okolité hlasy; nižšie % ponecháva viac prirodzenej akustiky.",
            "Oddziela Twój głos (wg nagranego wzorca) od cudzych rozmów i hałasu. Wyższy % mocniej tłumi głosy w tle; niższy zachowuje więcej naturalnej akustyki pokoju.",
            "Trennt Ihre gespeicherte Stimme von fremden Gesprächen und Raumlärm. Höhere % dämpfen Hintergrundstimmen stärker; niedrigere % erhalten mehr Raumakustik.",
            "Sépare votre voix enregistrée des conversations alentour et du bruit ambiant. Un % élevé atténue fortement les voix de fond ; un % bas garde plus d'acoustique naturelle.",
            "Separa su voz registrada de otras conversaciones y del ruido ambiental. Un % mayor suprime más las voces de fondo; un % menor conserva más acústica natural.",
            "Separa la tua voce registrata dalle conversazioni altrui e dal rumore. Una % più alta attenua maggiormente le voci vicine; una % più bassa mantiene più acustica naturale.",
            "Separa a sua voz registada de outras conversas e do ruído da sala. Maior % suprime mais as vozes de fundo; menor % mantém mais acústica natural.",
            "Scheidt uw geregistreerde stem van andere gesprekken en kamergeluid. Een hoger % dempt achtergrondspraak sterker; een lager % behoudt meer kamerakoestiek.",
            "Separă vocea dvs. înregistrată de conversațiile altor persoane și zgomot. Un % mai mare suprimă mai puternic vocile din jur; un % mai mic păstrează acustica naturală.",
            "Leválasztja a rögzített hangját mások beszédéről és a szobazajról. A magasabb % erősebben nyomja el a hátteret, az alacsonyabb % természetesebb térhangzást hagy.");

        AddA(m, "sl_agc",
            "Volume Leveling (Auto Gain)", "Вирівнювання гучності (Auto Gain)", "Vyrovnání hlasitosti (Auto Gain)", "Vyrovnanie hlasitosti (Auto Gain)",
            "Wyrównanie głośności (Auto Gain)", "Lautstärkeausgleich (Auto Gain)", "Nivellement du volume (Auto Gain)", "Nivelación de volumen (Auto Gain)",
            "Livellamento volume (Auto Gain)", "Nivelamento de volume (Auto Gain)", "Volumenivellering (Auto Gain)", "Egalizare volum (Auto Gain)", "Hangerő-kiegyenlítés (Auto Gain)");

        AddA(m, "sl_agc_desc",
            "Automatically keeps your speech at a steady comfortable volume: gently boosts quiet phrases and tames sudden loud shouts without clipping, while freezing gain during silence.",
            "Автоматично тримає мовлення на комфортній гучності: плавно підсилює тихі фрази та стримує різкі вигуки без перевантаження, не піднімаючи шум у паузах.",
            "Automaticky udržuje řeč na vyrovnané hlasitosti: plynule zesiluje tiché fráze a tlumí náhlé výkřiky bez přebuzení, aniž by zesilovalo šum v pauzách.",
            "Automaticky udržiava reč na vyrovnanej hlasitosti: plynule zosilňuje tiché frázy a tlmí náhle výkriky bez prebudenia, pričom v pauzách nezosilňuje šum.",
            "Automatycznie utrzymuje stałą głośność mowy: podbija ciche zdania i łagodzi nagłe krzyki bez przesterów, zamrażając wzmocnienie podczas ciszy.",
            "Hält Ihre Sprache automatisch auf konstanter Lautstärke: hebt leise Sätze sanft an und bremst laute Rufe ohne Übersteuerung, ohne Pausenrauschen anzuheben.",
            "Maintient automatiquement votre voix à un volume constant : amplifie les phrases douces et limite les cris soudains sans saturation, sans monter le bruit pendant les silences.",
            "Mantiene su voz a un volumen constante: sube suavemente las frases bajas y frena los gritos repentinos sin distorsión, sin amplificar el ruido en las pausas.",
            "Mantiene la voce a un volume costante: alza dolcemente le frasi basse e frena le urla improvvise senza distorsioni, bloccando il guadagno nelle pause.",
            "Mantém a sua voz num volume estável: aumenta frases baixas e controla gritos repentinos sem distorção, congelando o ganho durante o silêncio.",
            "Houdt uw spraak automatisch op een constant volume: versterkt zachte zinnen en dempt plotselinge uitroepen zonder vervorming, zonder ruis in pauzes op te halen.",
            "Menține automat vocea la un volum constant: amplifică frazele încete și temperează strigătele bruște fără distorsiuni, fără a ridica zgomotul în pauze.",
            "Automatikusan egyenletes hangerőn tartja a beszédet: finoman kiemeli a halk mondatokat és megfogja a hirtelen kiáltásokat torzítás nélkül, szünetben pedig nem emeli a zajt.");

        AddA(m, "chk_tone",
            "Voice & Tone Leveling (Studio EQ & Soft De-Esser)", "Вирівнювання голосу та тембру (Студійний EQ і де-есер)", "Vyrovnání tónu a barvy hlasu (Studiové EQ a de-esser)", "Vyrovnanie tónu a farby hlasu (Štúdiové EQ a de-esser)",
            "Wyrównanie barwy głosu (Studyjne EQ i de-esser)", "Stimm- & Klangausgleich (Studio-EQ & sanfter De-Esser)", "Équilibrage du timbre vocal (EQ studio et dé-esseur)", "Nivelación de tono vocal (EQ de estudio y de-esser)",
            "Bilanciamento timbro vocale (EQ studio e de-esser)", "Nivelamento de timbre vocal (EQ de estúdio e de-esser)", "Stem- en klankbalans (Studio-EQ & zachte de-esser)", "Echilibrare timbru vocal (EQ studio și de-esser)",
            "Hangszín-kiegyenlítés (Stúdió EQ és de-esser)");

        AddA(m, "chk_tone_desc",
            "Balances vocal frequencies for your selected microphone type: adds chest warmth and clarity, evens out syllable dynamics, and softens harsh sibilants ('s', 'sh', 'ch').",
            "Вирівнює частотний баланс самого голосу під обраний тип мікрофона: додає щільність і чіткість дикції, згладжує склади за динамікою та пом'якшує свистячі звуки («с», «ц», «ш»).",
            "Vyrovnává frekvenční rovnováhu hlasu podle zvoleného mikrofonu: dodává plnost a srozumitelnost řeči, vyrovnává dynamiku slabik a zjemňuje ostré sykavky („s“, „c“, „š“).",
            "Vyrovnáva frekvenčnú rovnováhu hlasu podľa zvoleného mikrofónu: dodáva plnosť a zrozumiteľnosť reči, vyrovnáva dynamiku slabík a zjemňuje ostré sykavky („s“, „c“, „š“).",
            "Wyrównuje balans częstotliwości głosu pod wybrany mikrofon: dodaje głębi i wyrazistości dykcji oraz łagodzi ostre głoski syczące („s”, „c”, „sz”).",
            "Gleicht den Frequenzgang Ihrer Stimme passend zum Mikrofontyp aus: sorgt für Wärme, klare Verständlichkeit und sanfte Zischlaute („s“, „sch“).",
            "Équilibre les fréquences vocales selon votre micro : ajoute de la chaleur et de la clarté tout en adoucissant les sifflantes (« s », « ch »).",
            "Equilibra las frecuencias de la voz según su micrófono: aporta cuerpo y claridad al habla, suaviza las sílabas y atenúa las sibilantes bruscas («s», «sh»).",
            "Bilancia le frequenze della voce in base al microfono scelto: aggiunge corpo e chiarezza e ammorbidisce le sibilanti («s», «sc»).",
            "Equilibra as frequências da voz para o seu microfone: adiciona corpo e clareza à fala e suaviza sons sibilantes («s», «ch»).",
            "Balanceert stemfrequenties voor uw gekozen microfoon: geeft warmte en verstaanbaarheid en verzacht scherpe sisklanken ('s', 'sj').",
            "Echilibrează frecvențele vocii pentru microfonul ales: adaugă plinătate și claritate dicției și îmblânzește consoanele sibilante («s», «ș»).",
            "Kiegyenlíti a hang frekvenciáit a kiválasztott mikrofonhoz: teltséget és érthetőséget ad, valamint lágyítja az éles sziszegő hangokat („sz”, „s”, „cs”).");

        AddA(m, "sl_sil",
            "Idle Silence Cleanup", "Приглушення пауз", "Ztlumení v pauzách", "Stlmenie v pauzách",
            "Wyciszanie pauz", "Pausenabsenkung", "Atténuation des silences", "Atenuación de pausas",
            "Attenuazione pause", "Atenuação de pausas", "Pauzedemping", "Atenuarea pauzelor", "Szünetek halkítása");

        AddA(m, "sl_sil_desc",
            "Smoothly attenuates residual room hum, keyboard clicks, and breathing while you are silent without chopping word edges.",
            "Плавно прибирає залишковий шурхіт, дихання та тихий гул кімнати, коли ви мовчите, не обрізаючи початки й закінчення слів.",
            "Plynule ztišuje zbytkový šelest, dech a tiché hučení místnosti, když mlčíte, aniž by usekávalo začátky a konce slov.",
            "Plynule stíšuje zvyškový šelest, dych a tiché hučanie miestnosti, keď mlčíte, bez usekávania začiatkov a koncov slov.",
            "Płynnie wycisza resztkowy szum pokoju, oddech i klikanie klawiatury, gdy milczysz, bez ucinania początku i końca słów.",
            "Senkt sanft Restgeräusche, Atmen und leises Raumbrummen in Sprechpausen ab, ohne Wortanfänge oder -enden abzuschneiden.",
            "Atténue en douceur le souffle résiduel et le bruit de fond lorsque vous ne parlez pas, sans couper le début ou la fin des mots.",
            "Atenúa suavemente el murmullo residual, el teclado y la respiración cuando guarda silencio, sin cortar las palabras.",
            "Attenua dolcemente il fruscio residuo, il respiro e i clic quando taci, senza tagliare l'inizio o la fine delle parole.",
            "Atenua suavemente o ruído residual, teclado e respiração quando está em silêncio, sem cortar o início ou fim das palavras.",
            "Dempt vloeiend resterende kamerruis, toetsenbordtikken en ademhaling wanneer u zwijgt, zonder woorden af te kappen.",
            "Atenuează lin fâșâitul rezidual, respirația și tastatura când tăceți, fără a tăia începutul sau sfârșitul cuvintelor.",
            "Finoman lehalkítja a maradék szobazajt, billentyűzetkattogást és légzést beszédszünetben, a szavak levágása nélkül.");

        AddA(m, "sl_gain",
            "Output Gain", "Підсилення (Gain)", "Výstupní zesílení (Gain)", "Výstupné zosilnenie (Gain)",
            "Wzmocnienie (Gain)", "Ausgangspegel (Gain)", "Gain de sortie", "Ganancia de salida (Gain)",
            "Guadagno uscita (Gain)", "Ganho de saída (Gain)", "Uitgangsvolume (Gain)", "Amplificare (Gain)", "Kimeneti erősítés (Gain)");

        AddA(m, "sl_gain_desc",
            "Manual adjustment of final microphone output volume (in dB) sent to Discord, games, and calls after processing.",
            "Ручне регулювання підсумкової гучності мікрофона (у дБ), яка передається в Discord, ігри та дзвінки після обробки.",
            "Ruční doladění výsledné hlasitosti mikrofonu (v dB) odesílané do Discordu, her a hovorů po veškerém zpracování.",
            "Ručné doladenie výslednej hlasitosti mikrofónu (v dB) odosielanej do Discordu, hier a hovorov po spracovaní.",
            "Ręczna regulacja końcowej głośności mikrofonu (w dB) wysyłanej do Discorda, gier i rozmów po obróbce.",
            "Manuelle Anpassung der endgültigen Mikrofonlautstärke (in dB) für Discord, Spiele und Anrufe.",
            "Réglage manuel du volume final du micro (en dB) envoyé vers Discord, les jeux et les appels.",
            "Ajuste manual del volumen final del micrófono (en dB) enviado a Discord, juegos y llamadas.",
            "Regolazione manuale del volume finale (in dB) inviato a Discord, giochi e chiamate dopo l'elaborazione.",
            "Ajuste manual do volume final do microfone (em dB) enviado para o Discord, jogos e chamadas.",
            "Handmatige aanpassing van het uiteindelijke microfoonvolume (in dB) voor Discord, games en gesprekken.",
            "Reglare manuală a volumului final al microfonului (în dB) trimis către Discord, jocuri și apeluri.",
            "A Discordba, játékokba és hívásokba küldött végső mikrofonhangerő (dB) kézi finomhangolása.");

        AddA(m, "chk_tray",
            "Minimize to system tray when closing the window", "Згортати в область сповіщень під час закриття вікна", "Při zavření okna minimalizovat do oznamovací oblasti", "Pri zatvorení okna minimalizovať do oznamovacej oblasti",
            "Minimalizuj do zasobnika systemowego przy zamykaniu okna", "Beim Schließen des Fensters in den Infobereich minimieren", "Réduire dans la zone de notification à la fermeture", "Minimizar a la bandeja del sistema al cerrar la ventana",
            "Riduci nell'area di notifica alla chiusura della finestra", "Minimizar para a bandeja do sistema ao fechar a janela", "Minimaliseren naar systeemvak bij sluiten van venster", "Minimizare în bara de sistem la închiderea ferestrei",
            "Kicsinyítés a tálcára az ablak bezárásakor");

        AddA(m, "lbl_autoswitch",
            "Closing the window keeps SoloVoice AI running in the system tray. Virtual microphone is set automatically while running and restored to your physical mic on exit.",
            "Під час закриття на хрестик програма продовжує працювати в треї біля годинника. Віртуальний мікрофон вмикається у Windows автоматично під час запуску й повертається на звичайний під час виходу.",
            "Po zavření křížkem běží program dál v liště u hodin. Virtuální mikrofon se ve Windows nastaví automaticky při spuštění a při ukončení se vrátí váš původní mikrofon.",
            "Po zatvorení krížikom beží program ďalej v lište pri hodinách. Virtuálny mikrofón sa vo Windows nastaví automaticky pri spustení a pri ukončení sa vráti pôvodný mikrofón.",
            "Po zamknięciu krzyżykiem program działa dalej w zasobniku obok zegara. Wirtualny mikrofon włącza się automatycznie przy starcie i przywraca fizyczny mikrofon przy wyjściu.",
            "Beim Schließen läuft SoloVoice AI im System-Tray weiter. Das virtuelle Mikrofon wird beim Start automatisch aktiviert und beim Beenden auf Ihr echtes Mikrofon zurückgesetzt.",
            "À la fermeture, l'application reste active dans la barre des tâches. Le micro virtuel est activé automatiquement au lancement et votre micro physique est restauré en quittant.",
            "Al cerrar la ventana, el programa sigue activo en la bandeja del sistema. El micrófono virtual se activa automáticamente al iniciar y restaura su micrófono físico al salir.",
            "Chiudendo la finestra, SoloVoice AI resta attivo nell'area di notifica. Il microfono virtuale viene impostato all'avvio e ripristinato all'uscita.",
            "Ao fechar a janela, o programa continua ativo na bandeja. O microfone virtual é ativado automaticamente ao iniciar e restaurado ao sair.",
            "Bij sluiten blijft SoloVoice AI actief in het systeemvak. De virtuele microfoon wordt automatisch ingesteld bij starten en hersteld bij afsluiten.",
            "La închidere, programul continuă să ruleze în bară. Microfonul virtual este activat automat la pornire și restaurat la ieșire.",
            "Bezáráskor a program tovább fut a tálcán az óra mellett. A virtuális mikrofon indításkor automatikusan bekapcsol, kilépéskor pedig visszaáll.");

        // Voice Changer (12 Presets)
        AddA(m, "vc_hdr",
            "Select a ready-to-use voice effect (all presets are pre-tuned by default for instant one-click use):",
            "Оберіть готовий голосовий ефект (усі ефекти вже збалансовані за замовчуванням і вмикаються в один клік):",
            "Vyberte hotový hlasový efekt (všechny efekty jsou předem vyladěny pro okamžité zapnutí jedním kliknutím):",
            "Vyberte hotový hlasový efekt (všetky efekty sú vopred vyladené na okamžité zapnutie jedným kliknutím):",
            "Wybierz gotowy efekt głosowy (wszystkie efekty są fabrycznie dostrojone i działają jednym kliknięciem):",
            "Wählen Sie einen fertigen Stimmeffekt (alle Presets sind optimal voreingestellt und sofort per Klick aktiv):",
            "Choisissez un effet vocal prêt à l'emploi (tous les effets sont préréglés par défaut en un clic) :",
            "Seleccione un efecto de voz listo para usar (todos vienen ajustados por defecto con un solo clic):",
            "Scegli un effetto vocale pronto all'uso (tutti i preset sono già calibrati con un clic):",
            "Selecione um efeito de voz pronto a usar (todos os efeitos estão pré-ajustados num clique):",
            "Kies een kant-en-klaar stemeffect (alle presets zijn standaard afgesteld voor gebruik met één klik):",
            "Alegeți un efect vocal gata pregătit (toate efectele sunt reglate implicit printr-un singur clic):",
            "Válasszon kész hangeffektet (minden effekt előre hangolt, egyetlen kattintással működik):");

        AddA(m, "btn_vc_reset",
            "↺ Normal Voice", "↺ Звичайний голос", "↺ Normální hlas", "↺ Normálny hlas", "↺ Normalny głos", "↺ Normale Stimme", "↺ Voix normale", "↺ Voz normal",
            "↺ Voce normale", "↺ Voz normal", "↺ Normale stem", "↺ Voce normală", "↺ Normál hang");

        AddA(m, "vc_on_title",
            "VOICE CHANGER: ON ({0})", "МОДУЛЯТОР ГОЛОСУ: УВІМКНЕНО ({0})", "MĚNIČ HLASU: ZAPNUTO ({0})", "MENIČ HLASU: ZAPNUTÝ ({0})",
            "MODULATOR GŁOSU: WŁĄCZONY ({0})", "STIMMVERZERRER: AKTIV ({0})", "MODULATEUR DE VOIX : ACTIVÉ ({0})", "MODULADOR DE VOZ: ACTIVO ({0})",
            "MODIFICATORE VOCE: ATTIVO ({0})", "MODULADOR DE VOZ: ATIVO ({0})", "STEMVERVORMER: AAN ({0})", "MODULATOR VOCE: PORNIT ({0})", "HANGTORZÍTÓ: BE ({0})");

        AddA(m, "vc_on_sub",
            "Preset active with tuned default settings (click here to turn off)", "Ефект працює зі збалансованими налаштуваннями (натисніть, щоб вимкнути)",
            "Efekt je aktivní s výchozím nastavením (kliknutím vypnete)", "Efekt je aktívny s predvoleným nastavením (kliknutím vypnete)",
            "Efekt działa z domyślnymi ustawieniami (kliknij, aby wyłączyć)", "Effekt mit Standardeinstellungen aktiv (zum Ausschalten klicken)",
            "Effet actif avec réglages par défaut (cliquez pour désactiver)", "Efecto activo con ajustes predeterminados (haga clic para apagar)",
            "Effetto attivo con impostazioni predefinite (clicca per disattivare)", "Efeito ativo com definições padrão (clique para desligar)",
            "Preset actief met standaardinstellingen (klik om uit te schakelen)", "Efect activ cu setări implicite (clic pentru oprire)",
            "Effekt aktív alapbeállításokkal (kattintson a kikapcsoláshoz)");

        AddA(m, "vc_off_title",
            "VOICE CHANGER: DISABLED", "МОДУЛЯТОР ГОЛОСУ: ВИМКНЕНО", "MĚNIČ HLASU: VYPNUTO", "MENIČ HLASU: VYPNUTÝ",
            "MODULATOR GŁOSU: WYŁĄCZONY", "STIMMVERZERRER: AUS", "MODULATEUR DE VOIX : DÉSACTIVÉ", "MODULADOR DE VOZ: DESACTIVADO",
            "MODIFICATORE VOCE: DISATTIVO", "MODULADOR DE VOZ: DESATIVADO", "STEMVERVORMER: UIT", "MODULATOR VOCE: OPRIT", "HANGTORZÍTÓ: KI");

        AddA(m, "vc_off_sub",
            "Click any preset below — all effects are pre-tuned out of the box", "Оберіть будь-який готовий образ нижче — налаштування вже підібрані за замовчуванням",
            "Vyberte libovolný efekt níže — vše je předem optimálně nastaveno", "Vyberte ľubovoľný efekt nižšie — všetko je vopred optimálne nastavené",
            "Wybierz dowolny efekt poniżej — wszystkie są gotowe do użycia", "Wählen Sie unten einen Effekt — alle Presets sind sofort einsatzbereit",
            "Choisissez un effet ci-dessous — tous sont préréglés par défaut", "Elija cualquier efecto abajo — todos están preajustados por defecto",
            "Scegli un effetto qui sotto — tutti pronti all'uso", "Escolha qualquer efeito abaixo — todos pré-ajustados de fábrica",
            "Klik hieronder op een preset — direct klaar voor gebruik", "Alegeți orice efect de mai jos — toate sunt preconfigurate",
            "Kattintson bármelyik effektre alább — mindegyik azonnal használatra kész");

        AddA(m, "vc1_t", "🧔 Deep Baritone", "🧔 Низький баритон", "🧔 Hluboký baryton", "🧔 Hlboký barytón", "🧔 Niski baryton", "🧔 Tiefer Bariton", "🧔 Baryton grave", "🧔 Barítono profundo", "🧔 Baritono profondo", "🧔 Barítono grave", "🧔 Diepe bariton", "🧔 Bariton profund", "🧔 Mély bariton");
        AddA(m, "vc1_s", "Warm deep masculine register", "Глибокий оксамитовий чоловічий тембр", "Hluboký sametový mužský hlas", "Hlboký zamatový mužský hlas", "Głęboki, ciepły męski głos", "Warme, tiefe Männerstimme", "Voix masculine grave et chaleureuse", "Timbre masculino cálido y grave", "Timbro maschile caldo e profondo", "Timbre masculino grave e quente", "Warme, diepe mannenstem", "Timbru masculin cald și grav", "Mély, bársonyos férfihang");

        AddA(m, "vc2_t", "🎙 Radio Broadcaster", "🎙 Радіоведучий", "🎙 Rádiový moderátor", "🎙 Rádiový moderátor", "🎙 Prezenter radiowy", "🎙 Radiomoderator", "🎙 Animateur radio", "🎙 Locutor de radio", "🎙 Speaker radiofonico", "🎙 Locutor de rádio", "🎙 Radiopresentator", "🎙 Prezentator radio", "🎙 Rádiós műsorvezető");
        AddA(m, "vc2_s", "Rich FM broadcast studio voice", "Щільний дикторський голос FM-студії", "Plný studiový hlas FM vysílání", "Plný štúdiový hlas FM vysielania", "Gęsty głos lektora ze studia FM", "Volle FM-Studio-Sprecherstimme", "Voix riche de studio FM", "Voz cálida de estudio FM", "Voce corposa da studio FM", "Voz rica de estúdio FM", "Volle FM-studiostem", "Voce plină de studio FM", "Telt FM stúdióhang");

        AddA(m, "vc3_t", "👹 Dark Overlord", "👹 Володар темряви", "👹 Pán temnot", "👹 Pán temnôt", "👹 Władca ciemności", "👹 Dunkler Herrscher", "👹 Seigneur des ténèbres", "👹 Señor oscuro", "👹 Signore oscuro", "👹 Senhor das trevas", "👹 Duistere heerser", "👹 Stăpânul întunericului", "👹 Sötét nagyúr");
        AddA(m, "vc3_s", "Ultra-deep pitch with sub-octave", "Демонічний бас із суб-октавою", "Démonický bas se suboktávou", "Démonický bas so suboktávou", "Demoniczny bas z suboktawą", "Dämonischer Bass mit Suboktave", "Basse démoniaque avec sous-octave", "Bajo demoníaco con suboctava", "Basso demoniaco con sub-ottava", "Baixo demoníaco com sub-oitava", "Demonische bas met sub-octaaf", "Bas demonic cu sub-octavă", "Démoni mély szuboktávval");

        AddA(m, "vc4_t", "🐿 Chipmunk (Helium)", "🐿 Бурундук (Гелій)", "🐿 Chipmunk (Helium)", "🐿 Chipmunk (Hélium)", "🐿 Wiewiórka (Hel)", "🐿 Streifenhörnchen", "🐿 Tamia (Hélium)", "🐿 Ardilla (Helio)", "🐿 Scoiattolo (Elio)", "🐿 Esquilo (Hélio)", "🐿 Eekhoorn (Helium)", "🐿 Veveriță (Heliu)", "🐿 Mókus (Hélium)");
        AddA(m, "vc4_s", "Playful high-pitched helium voice", "Веселий мультяшний високий голос", "Veselý kreslený vysoký hlas", "Veselý kreslený vysoký hlas", "Wesoły, wysoki kreskówkowy głos", "Lustige hohe Helium-Stimme", "Voix aiguë et amusante à l'hélium", "Voz aguda y divertida", "Voce acuta e divertente", "Voz aguda divertida de hélio", "Grappige hoge heliumstem", "Voce subțire și amuzantă", "Vidám, magas rajzfilmhang");

        AddA(m, "vc5_t", "🌸 High Voice", "🌸 Високий голос", "🌸 Vysoký hlas", "🌸 Vysoký hlas", "🌸 Wysoki głos", "🌸 Hohe Stimme", "🌸 Voix aiguë", "🌸 Voz aguda", "🌸 Voce acuta", "🌸 Voz aguda", "🌸 Hoge stem", "🌸 Voce înaltă", "🌸 Magas hang");
        AddA(m, "vc5_s", "Smoothly raised bright vocal tone", "М'яке підвищення тону без писку", "Jemně zvýšený jasný tón hlasu", "Jemne zvýšený jasný tón hlasu", "Łagodnie podwyższony, jasny ton", "Sanft angehobener heller Stimmklang", "Ton vocal relevé en douceur", "Tono elevado suave y natural", "Tono vocale più alto e naturale", "Tom elevado suave e brilhante", "Zacht verhoogde heldere stem", "Ton vocal ridicat fin și clar", "Finoman megemelt, világos hangszín");

        AddA(m, "vc6_t", "🤖 Cyborg Robot", "🤖 Кіборг-робот", "🤖 Kyborg robot", "🤖 Kyborg robot", "🤖 Cyborg-robot", "🤖 Cyborg-Roboter", "🤖 Robot cyborg", "🤖 Robot cíborg", "🤖 Robot cyborg", "🤖 Robô ciborgue", "🤖 Cyborg-robot", "🤖 Robot cyborg", "🤖 Kiborg robot");
        AddA(m, "vc6_s", "Synthetic metallic ring modulation", "Синтетичний металевий голос", "Syntetický kovový hlas robota", "Syntetický kovový hlas robota", "Syntetyczny metaliczny głos", "Synthetische metallische Roboterstimme", "Voix métallique synthétique", "Voz metálica sintética", "Voce metallica sintetica", "Voz metálica sintética", "Synthetische metalen robotstem", "Voce metalică sintetică", "Szintetikus fémes robothang");

        AddA(m, "vc7_t", "📻 Tactical Radio", "📻 Рація спецназу", "📻 Taktická vysílačka", "📻 Taktická vysielačka", "📻 Krótkofalówka", "📻 Funkgerät", "📻 Talkie-walkie", "📻 Walkie-talkie", "📻 Walkie-talkie", "📻 Rádio tático", "📻 Portofoon", "📻 Stație radio", "📻 Adóvevő rádió");
        AddA(m, "vc7_s", "Walkie-talkie band with radio static", "Тактичний радіозв'язок із перешкодами", "Vysílačka s jemným šumem přenosu", "Vysielačka s jemným šumom prenosu", "Łączność radiowa z lekkim trzaskiem", "Funkspruch mit leichtem Rauschen", "Liaison radio avec léger grésillement", "Transmisión por radio con interferencia", "Trasmissione radio con fruscio", "Transmissão de rádio com interferência", "Portofoonkanaal met lichte ruis", "Transmisie radio cu ușor bruiaj", "Taktikai rádió enyhe zajjal");

        AddA(m, "vc8_t", "☎️ Vintage Phone", "☎️ Старий телефон", "☎️ Starý telefon", "☎️ Starý telefón", "☎️ Stary telefon", "☎️ Altes Telefon", "☎️ Vieux téléphone", "☎️ Teléfono antiguo", "☎️ Vecchio telefono", "☎️ Telefone antigo", "☎️ Oude telefoon", "☎️ Telefon vechi", "☎️ Régi telefon");
        AddA(m, "vc8_s", "Classic 90s landline telephone line", "Звук ретро-слухавки з 90-х", "Zvuk klasického sluchátka z 90. let", "Zvuk klasického slúchadla z 90. rokov", "Brzmienie słuchawki z lat 90.", "Klassischer Festnetz-Telefonklang", "Son rétro de combiné téléphonique", "Sonido clásico de línea telefónica", "Suono retrò di cornetta anni '90", "Som clássico de telefone dos anos 90", "Klassiek 90s telefoonlijn-geluid", "Sunet retro de receptor telefonic", "Klasszikus 90-es évekbeli telefonhang");

        AddA(m, "vc9_t", "📢 Megaphone", "📢 Мегафон", "📢 Megafon", "📢 Megafón", "📢 Megafon", "📢 Megafon", "📢 Mégaphone", "📢 Megáfono", "📢 Megafono", "📢 Megafone", "📢 Megafoon", "📢 Megafon", "📢 Megafon");
        AddA(m, "vc9_s", "PA horn speaker with outdoor echo", "Вуличний гучномовець із відлунням", "Pouliční tlampač s krátkou ozvěnou", "Pouličný tlampač s krátkou ozvenou", "Uliczny głośnik z krótkim echem", "Lautsprecherdurchsage mit Echo", "Haut-parleur extérieur avec écho", "Altavoz callejero con eco", "Altoparlante stradale con eco", "Altifalante de rua com eco", "Straatluidspreker met echo", "Difuzor stradal cu ecou", "Utcai hangosbemondó visszhanggal");

        AddA(m, "vc10_t", "🗿 Cave Giant", "🗿 Велетень у печері", "🗿 Obr v jeskyni", "🗿 Obor v jaskyni", "🗿 Olbrzym w jaskini", "🗿 Höhlenriese", "🗿 Géant des cavernes", "🗿 Gigante de cueva", "🗿 Gigante nella grotta", "🗿 Gigante da caverna", "🗿 Grotreus", "🗿 Uriaș în peșteră", "🗿 Barlangi óriás");
        AddA(m, "vc10_s", "Booming giant voice in a cavern", "Масивний бас і відлуння підземелля", "Mohutný bas a ozvěna podzemí", "Mohutný bas a ozvena podzemia", "Potężny bas i echo podziemi", "Mächtiger Bass mit Höhlenhall", "Voix grave avec réverbération de grotte", "Voz grave resonando en una caverna", "Voce profonda con eco di caverna", "Voz grave com eco de caverna", "Zware basstem met grotecho", "Bas masiv și ecou de peșteră", "Mély basszus és barlangi visszhang");

        AddA(m, "vc11_t", "👽 Alien UFO", "👽 Прибулець", "👽 Mimozemšťan", "👽 Mimozemšťan", "👽 Kosmita", "👽 Außerirdischer", "👽 Extraterrestre", "👽 Alienígena", "👽 Alieno UFO", "👽 Extraterrestre", "👽 Buitenaards", "👽 Extraterestru", "👽 Űrlény");
        AddA(m, "vc11_s", "Sci-fi pitch vibrato and delay", "Космічне частотне вібрато НЛО", "Vesmírné frekvenční vibrato UFO", "Vesmírne frekvenčné vibrato UFO", "Kosmiczne wibrato i modulacja UFO", "Sci-Fi-Vibrato und Weltraumecho", "Vibrato spatial de science-fiction", "Vibrato espacial de ciencia ficción", "Vibrato spaziale fantascientifico", "Vibrato espacial de ficção científica", "Sci-fi vibrato en ruimte-echo", "Vibrato cosmic SF și ecou", "Sci-fi űrvibrato és visszhang");

        AddA(m, "vc12_t", "👻 Haunting Ghost", "👻 Привид", "👻 Přízrak", "👻 Prízrak", "👻 Duch", "👻 Geist", "👻 Fantôme", "👻 Fantasma", "👻 Fantasma", "👻 Fantasma", "👻 Spook", "👻 Fantomă", "👻 Szellem");
        AddA(m, "vc12_s", "Eerie spectral voice with long echo", "Потойбічний голос із холодним відлунням", "Nadpřirozený hlas s mrazivou ozvěnou", "Nadprirodzený hlas s mrazivou ozvenou", "Zaświatowy głos z chłodnym echem", "Unheimliche Geisterstimme mit Hall", "Voix spectrale avec long écho glacé", "Voz espectral con eco frío", "Voce spettrale con lungo eco freddo", "Voz espectral com longo eco frio", "Spookachtige stem met koude galm", "Voce spectrală cu ecou rece", "Túlvilági hang jeges visszhanggal");

        // Cable Setup Modal & VB-Cable Messages
        AddA(m, "cbl_mod_hdr",
            "Virtual Audio Cable Setup", "Налаштування віртуального аудіокабелю", "Nastavení virtuálního zvukového kabelu", "Nastavenie virtuálneho zvukového kábla",
            "Konfiguracja wirtualnego kabla audio", "Einrichtung des virtuellen Audiokabels", "Configuration du câble audio virtuel", "Configuración del cable de audio virtual",
            "Configurazione cavo audio virtuale", "Configuração do cabo de áudio virtual", "Virtuele audiokabel instellen", "Configurare cablu audio virtual",
            "Virtuális hangkábel beállítása");

        AddA(m, "btn_inst_vb", "Install VB-Cable", "Встановити VB-Cable", "Nainstalovat VB-Cable", "Nainštalovať VB-Cable", "Zainstaluj VB-Cable", "VB-Cable installieren", "Installer VB-Cable", "Instalar VB-Cable", "Installa VB-Cable", "Instalar VB-Cable", "VB-Cable installeren", "Instalează VB-Cable", "VB-Cable telepítése");
        AddA(m, "btn_cfg_win", "Configure Windows Audio", "Налаштувати звук Windows", "Nastavit zvuk Windows", "Nastaviť zvuk Windows", "Skonfiguruj dźwięk Windows", "Windows-Audio einrichten", "Configurer l'audio Windows", "Configurar audio de Windows", "Configura audio Windows", "Configurar áudio do Windows", "Windows-audio instellen", "Configurează sunetul Windows", "Windows hang beállítása");
        AddA(m, "btn_snd_cpl", "Sound Settings", "Параметри звуку", "Nastavení zvuku", "Nastavenia zvuku", "Ustawienia dźwięku", "Sound-Einstellungen", "Paramètres de son", "Ajustes de sonido", "Impostazioni audio", "Definições de som", "Geluidsinstellingen", "Setări sunet", "Hangbeállítások");
        AddA(m, "btn_rest_mic", "Restore Default Mic", "Повернути звичайний мікрофон", "Vrátit původní mikrofon", "Vrátiť pôvodný mikrofón", "Przywróć zwykły mikrofon", "Standardmikrofon wiederherstellen", "Restaurer le micro physique", "Restaurar micrófono físico", "Ripristina microfono fisico", "Restaurar microfone físico", "Standaardmicrofoon herstellen", "Restaurează microfonul fizic", "Fizikai mikrofon visszaállítása");

        AddA(m, "cbl_step2_t",
            "2. Using with Communication Apps & Games", "2. Використання у програмах зв'язку та іграх", "2. Použití v komunikačních aplikacích a hrách", "2. Použitie v komunikačných aplikáciách a hrách",
            "2. Używanie w komunikatorach i grach", "2. Verwendung in Sprach-Chats & Spielen", "2. Utilisation dans les jeux et appels vocaux", "2. Uso en aplicaciones de voz y juegos",
            "2. Utilizzo in app di comunicazione e giochi", "2. Utilização em chats de voz e jogos", "2. Gebruik in communicatie-apps en games", "2. Utilizare în aplicații de comunicare și jocuri",
            "2. Használat csevegőprogramokban és játékokban");

        AddA(m, "cbl_step2_b",
            "1. In your communication app or game audio settings (Discord, Zoom, Teams, Steam), leave Input Device set to 'Default' or select 'CABLE Output'.\n2. For the cleanest voice quality, disable built-in noise suppression (such as Krisp in Discord) and automatic input sensitivity gating, since SoloVoice AI already isolates and levels your voice.",
            "1. У налаштуваннях звуку (Discord, Zoom, Teams або ігор) залиште пристрій вводу «За замовчуванням» (Default) або оберіть «CABLE Output».\n2. Для максимально природного звучання вимкніть вбудоване шумозаглушення месенджера (наприклад, Krisp у Discord), оскільки обробку вже виконує SoloVoice AI.",
            "1. V nastavení zvuku (Discord, Zoom, Teams nebo hry) ponechte vstupní zařízení na „Výchozí“ (Default) nebo vyberte „CABLE Output“.\n2. Pro nejčistší hlas doporučujeme vypnout vestavěné potlačení šumu v aplikaci (např. Krisp v Discordu), protože filtraci již zajišťuje SoloVoice AI.",
            "1. V nastaveniach zvuku (Discord, Zoom, Teams alebo hry) ponechajte vstupné zariadenie na „Predvolené“ alebo vyberte „CABLE Output“.\n2. Pre najčistejší hlas vypnite vstavané potlačenie šumu (napr. Krisp v Discorde), pretože filtráciu už vykonáva SoloVoice AI.",
            "1. W ustawieniach audio (Discord, Zoom, Teams, gry) pozostaw urządzenie wejściowe jako „Domyślne” lub wybierz „CABLE Output”.\n2. Dla najlepszej jakości głosu wyłącz wbudowane odszumianie (np. Krisp na Discordzie), ponieważ izolację wykonuje już SoloVoice AI.",
            "1. Lassen Sie in den Audioeinstellungen (Discord, Zoom, Teams, Spiele) das Eingabegerät auf „Standard“ oder wählen Sie „CABLE Output“.\n2. Deaktivieren Sie für den natürlichsten Klang die integrierte Rauschunterdrückung (z. B. Krisp in Discord), da SoloVoice AI die Filterung bereits übernimmt.",
            "1. Dans vos paramètres vocaux (Discord, Zoom, Teams, jeux), laissez l'entrée sur « Par défaut » ou sélectionnez « CABLE Output ».\n2. Pour une voix naturelle, désactivez la réduction de bruit intégrée (comme Krisp sur Discord), car SoloVoice AI assure déjà le filtrage.",
            "1. En los ajustes de voz (Discord, Zoom, Teams o juegos), deje la entrada en «Predeterminado» o elija «CABLE Output».\n2. Para obtener la voz más natural, desactive la supresión de ruido integrada (como Krisp en Discord), ya que SoloVoice AI realiza el filtrado.",
            "1. Nelle impostazioni audio (Discord, Zoom, Teams o giochi), lascia il dispositivo di ingresso su «Predefinito» o scegli «CABLE Output».\n2. Per una voce più naturale, disattiva la riduzione del rumore integrata (come Krisp su Discord), poiché il filtro è già gestito da SoloVoice AI.",
            "1. Nas definições de áudio (Discord, Zoom, Teams ou jogos), deixe a entrada em «Predefinido» ou selecione «CABLE Output».\n2. Para uma voz mais natural, desative a supressão de ruído integrada (como o Krisp no Discord), pois o SoloVoice AI já isola a sua voz.",
            "1. Laat in uw app- of game-instellingen (Discord, Zoom, Teams, Steam) het invoerapparaat op 'Standaard' staan of kies 'CABLE Output'.\n2. Schakel voor de beste stemkwaliteit ingebouwde ruisonderdrukking (zoals Krisp in Discord) uit, omdat SoloVoice AI uw stem al filtert.",
            "1. În setările audio (Discord, Zoom, Teams sau jocuri), lăsați intrarea pe «Implicit» sau selectați «CABLE Output».\n2. Pentru cea mai naturală voce, dezactivați reducerea de zgomot integrată (precum Krisp în Discord), deoarece SoloVoice AI filtrează deja vocea.",
            "1. A csevegőprogramok vagy játékok (Discord, Zoom, Teams, Steam) hangbeállításaiban hagyja a bemenetet „Alapértelmezett” értéken, vagy válassza a „CABLE Output” eszközt.\n2. A legtermészetesebb hangzásért kapcsolja ki a beépített zajszűrést (pl. Krisp a Discordban), mivel a SoloVoice AI már elvégzi a szűrést.");

        AddA(m, "btn_vb_site", "Official Website (vb-audio.com)", "Офіційний сайт vb-audio.com", "Oficiální web (vb-audio.com)", "Oficiálny web (vb-audio.com)", "Oficjalna strona (vb-audio.com)", "Offizielle Website (vb-audio.com)", "Site officiel (vb-audio.com)", "Sitio oficial (vb-audio.com)", "Sito ufficiale (vb-audio.com)", "Site oficial (vb-audio.com)", "Officiële website (vb-audio.com)", "Site oficial (vb-audio.com)", "Hivatalos weboldal (vb-audio.com)");
        AddA(m, "btn_close", "Close", "Закрити", "Zavřít", "Zavrieť", "Zamknij", "Schließen", "Fermer", "Cerrar", "Chiudi", "Fechar", "Sluiten", "Închide", "Bezárás");

        AddA(m, "vb_step1_ok", "1. Virtual Audio Cable Connected", "1. Віртуальний аудіокабель підключено", "1. Virtuální zvukový kabel připojen", "1. Virtuálny zvukový kábel pripojený", "1. Wirtualny kabel audio podłączony", "1. Virtuelles Audiokabel verbunden", "1. Câble audio virtuel connecté", "1. Cable de audio virtual conectado", "1. Cavo audio virtuale connesso", "1. Cabo de áudio virtual ligado", "1. Virtuele audiokabel verbonden", "1. Cablu audio virtual conectat", "1. Virtuális hangkábel csatlakoztatva");
        AddA(m, "vb_step1_inst", "1. Install VB-Audio Virtual Cable", "1. Встановлення віртуального аудіокабелю VB-Cable", "1. Instalace virtuálního kabelu VB-Cable", "1. Inštalácia virtuálneho kábla VB-Cable", "1. Instalacja wirtualnego kabla VB-Cable", "1. Virtuelles Audiokabel VB-Cable installieren", "1. Installer le câble virtuel VB-Cable", "1. Instalar cable virtual VB-Cable", "1. Installa cavo virtuale VB-Cable", "1. Instalar cabo virtual VB-Cable", "1. Virtuele kabel VB-Cable installeren", "1. Instalare cablu virtual VB-Cable", "1. VB-Cable virtuális kábel telepítése");
        AddA(m, "vb_stat_ok", "Processed voice audio is routed to the virtual microphone automatically.", "Оброблений звук автоматично передається у віртуальний мікрофон.", "Zpracovaný zvuk je automaticky směrován do virtuálního mikrofonu.", "Spracovaný zvuk je automaticky smerovaný do virtuálneho mikrofónu.", "Przetworzony dźwięk jest automatycznie kierowany do wirtualnego mikrofonu.", "Bearbeitetes Audio wird automatisch an das virtuelle Mikrofon geleitet.", "Le son traité est envoyé automatiquement vers le micro virtuel.", "El audio procesado se envía automáticamente al micrófono virtual.", "L'audio elaborato viene inviato automaticamente al microfono virtuale.", "O áudio processado é encaminhado automaticamente para o microfone virtual.", "Bewerkt stemgeluid wordt automatisch naar de virtuele microfoon gestuurd.", "Sunetul procesat este direcționat automat către microfonul virtual.", "A feldolgozott hang automatikusan a virtuális mikrofonba kerül.");
        AddA(m, "vb_stat_dl", "Automatically downloading and installing the virtual audio driver...", "Виконується автоматичне завантаження та встановлення драйвера...", "Probíhá automatické stahování a instalace ovladače...", "Prebieha automatické sťahovanie a inštalácia ovládača...", "Trwa automatyczne pobieranie i instalacja sterownika...", "Treiber wird automatisch heruntergeladen und installiert...", "Téléchargement et installation automatiques du pilote...", "Descargando e instalando automáticamente el controlador...", "Download e installazione automatica del driver...", "A transferir e instalar automaticamente o controlador...", "Virtuele audiodriver automatisch downloaden en installeren...", "Se descarcă și se instalează automat driverul...", "A virtuális hangillesztő automatikus letöltése és telepítése...");
        AddA(m, "vb_win_ok", "Windows audio configured: virtual microphone is now set as default input.", "Налаштування звуку Windows оновлено: активний віртуальний мікрофон.", "Nastavení zvuku Windows aktualizováno: virtuální mikrofon je nyní výchozí.", "Nastavenia zvuku Windows aktualizované: virtuálny mikrofón je predvolený.", "Skonfigurowano dźwięk Windows: wirtualny mikrofon jest teraz domyślny.", "Windows-Audio konfiguriert: Virtuelles Mikrofon ist jetzt Standardeingang.", "Audio Windows configuré : le micro virtuel est défini par défaut.", "Audio de Windows configurado: el micrófono virtual está activo.", "Audio Windows configurato: il microfono virtuale è ora predefinito.", "Áudio do Windows configurado: o microfone virtual está definido por defeito.", "Windows-audio ingesteld: virtuele microfoon is nu standaard.", "Sunet Windows configurat: microfonul virtual este acum implicit.", "Windows hang beállítva: a virtuális mikrofon az alapértelmezett.");
        AddA(m, "vb_rest_ok", "Your physical microphone has been restored as the Windows default input.", "Як пристрій вводу Windows відновлено ваш основний мікрофон.", "Váš fyzický mikrofon byl obnoven jako výchozí vstup Windows.", "Váš fyzický mikrofón bol obnovený ako predvolený vstup Windows.", "Przywrócono fizyczny mikrofon jako domyślne wejście Windows.", "Ihr physisches Mikrofon wurde als Windows-Standardeingang wiederhergestellt.", "Votre microphone physique a été restauré par défaut dans Windows.", "Se ha restaurado su micrófono físico como entrada predeterminada de Windows.", "Il tuo microfono fisico è stato ripristinato come ingresso predefinito.", "O seu microfone físico foi restaurado como entrada predefinida.", "Uw fysieke microfoon is hersteld als standaard Windows-invoer.", "Microfonul fizic a fost restaurat ca intrare implicită în Windows.", "A fizikai mikrofon visszaállítva alapértelmezett Windows bemenetként.");

        AddA(m, "vb_dl_msg", "Downloading VB-Cable driver (~1.3 MB) from the official server...", "Автоматичне завантаження драйвера VB-Cable (~1.3 МБ) з офіційного сервера...", "Stahování ovladače VB-Cable (~1,3 MB) z oficiálního serveru...", "Sťahovanie ovládača VB-Cable (~1,3 MB) z oficiálneho servera...", "Pobieranie sterownika VB-Cable (~1,3 MB) z oficjalnego serwera...", "VB-Cable-Treiber (~1,3 MB) wird vom offiziellen Server geladen...", "Téléchargement du pilote VB-Cable (~1,3 Mo) depuis le serveur officiel...", "Descargando el controlador VB-Cable (~1,3 MB) desde el servidor oficial...", "Download del driver VB-Cable (~1,3 MB) dal server ufficiale...", "A transferir o controlador VB-Cable (~1,3 MB) do servidor oficial...", "VB-Cable-driver (~1,3 MB) downloaden van de officiële server...", "Se descarcă driverul VB-Cable (~1,3 MB) de pe serverul oficial...", "VB-Cable illesztőprogram (~1,3 MB) letöltése a hivatalos szerverről...");
        AddA(m, "vb_dl_err", "Could not download the driver. Check your internet connection or download manually from vb-audio.com.", "Не вдалося завантажити драйвер. Перевірте інтернет або завантажте з vb-audio.com.", "Ovladač se nepodařilo stáhnout. Zkontrolujte internet nebo jej stáhněte z vb-audio.com.", "Ovládač sa nepodarilo stiahnuť. Skontrolujte internet alebo ho stiahnite z vb-audio.com.", "Nie udało się pobrać sterownika. Sprawdź internet lub pobierz z vb-audio.com.", "Treiber konnte nicht geladen werden. Prüfen Sie das Internet oder laden Sie ihn von vb-audio.com.", "Impossible de télécharger le pilote. Vérifiez Internet ou téléchargez sur vb-audio.com.", "No se pudo descargar el controlador. Compruebe internet o descárguelo de vb-audio.com.", "Impossibile scaricare il driver. Controlla Internet o scaricalo da vb-audio.com.", "Não foi possível transferir o controlador. Verifique a internet ou transfira de vb-audio.com.", "Kan driver niet downloaden. Controleer uw internet of download via vb-audio.com.", "Driverul nu a putut fi descărcat. Verificați internetul sau descărcați de pe vb-audio.com.", "Az illesztőprogram letöltése sikertelen. Ellenőrizze az internetet, vagy töltse le a vb-audio.com oldalról.");
        AddA(m, "vb_ext_msg", "Extracting virtual audio driver...", "Розпакування драйвера віртуального аудіокабелю...", "Rozbalování ovladače virtuálního kabelu...", "Rozbaľovanie ovládača virtuálneho kábla...", "Rozpakowywanie sterownika...", "Virtueller Audiotreiber wird entpackt...", "Extraction du pilote audio virtuel...", "Extrayendo el controlador...", "Estrazione del driver virtuale...", "A extrair o controlador...", "Virtuele audiodriver uitpakken...", "Se extrage driverul audio...", "Virtuális illesztőprogram kibontása...");
        AddA(m, "vb_adm_msg", "Installing virtual audio driver... Please approve the Windows administrator prompt.", "Встановлення віртуального аудіокабелю... Підтвердьте запит прав адміністратора Windows.", "Instalace virtuálního kabelu... Potvrďte prosím výzvu správce Windows.", "Inštalácia virtuálneho kábla... Potvrďte prosím výzvu správcu Windows.", "Instalowanie wirtualnego kabla... Zatwierdź monit administratora Windows.", "Treiber wird installiert... Bitte bestätigen Sie die Windows-Administratorabfrage.", "Installation du câble virtuel... Veuillez accepter l'invite administrateur Windows.", "Instalando cable virtual... Acepte el permiso de administrador de Windows.", "Installazione cavo virtuale... Conferma la richiesta di amministratore di Windows.", "A instalar cabo virtual... Aprove o pedido de administrador do Windows.", "Virtuele driver installeren... Keur de Windows-beheerdersmelding goed.", "Instalare cablu virtual... Confirmați solicitarea de administrator Windows.", "Virtuális kábel telepítése... Kérjük, hagyja jóvá a Windows rendszergazdai kérését.");
        AddA(m, "vb_done_ok", "Virtual audio cable installed and connected successfully.", "Віртуальний аудіокабель успішно встановлено та підключено.", "Virtuální zvukový kabel byl úspěšně nainstalován a připojen.", "Virtuálny zvukový kábel bol úspešne nainštalovaný a pripojený.", "Wirtualny kabel audio został zainstalowany i podłączony.", "Virtuelles Audiokabel erfolgreich installiert und verbunden.", "Câble audio virtuel installé et connecté avec succès.", "Cable de audio virtual instalado y conectado correctamente.", "Cavo audio virtuale installato e connesso con successo.", "Cabo de áudio virtual instalado e ligado com sucesso.", "Virtuele audiokabel succesvol geïnstalleerd en verbonden.", "Cablul audio virtual a fost instalat și conectat cu succes.", "A virtuális hangkábel sikeresen telepítve és csatlakoztatva.");
        AddA(m, "vb_done_reboot", "Driver installed. Please restart your computer if the virtual cable does not appear yet.", "Драйвер встановлено. Якщо пристрій ще не з'явився, перезавантажте комп'ютер.", "Ovladač nainstalován. Pokud se zařízení nezobrazuje, restartujte počítač.", "Ovládač nainštalovaný. Ak sa zariadenie nezobrazuje, reštartujte počítač.", "Sterownik zainstalowany. Uruchom ponownie komputer, jeśli urządzenie się nie pojawiło.", "Treiber installiert. Starten Sie den PC neu, falls das Gerät noch nicht erscheint.", "Pilote installé. Redémarrez le PC si le périphérique n'apparaît pas encore.", "Controlador instalado. Reinicie el PC si el dispositivo aún no aparece.", "Driver installato. Riavvia il PC se il cavo virtuale non appare ancora.", "Controlador instalado. Reinicie o PC se o cabo virtual ainda não aparecer.", "Driver geïnstalleerd. Herstart uw pc als de kabel nog niet verschijnt.", "Driver instalat. Reporniți PC-ul dacă dispozitivul nu apare încă.", "Illesztőprogram telepítve. Indítsa újra a gépet, ha az eszköz még nem látható.");
        AddA(m, "vb_cancelled", "Installation was cancelled.", "Встановлення було скасовано.", "Instalace byla zrušena.", "Inštalácia bola zrušená.", "Instalacja została anulowana.", "Installation wurde abgebrochen.", "L'installation a été annulée.", "La instalación fue cancelada.", "Installazione annullata.", "A instalação foi cancelada.", "Installatie geannuleerd.", "Instalarea a fost anulată.", "A telepítést megszakították.");

        // Tray Menu & Auto-Updater
        AddA(m, "tray_open", "Open SoloVoice AI", "Відкрити SoloVoice AI", "Otevřít SoloVoice AI", "Otvoriť SoloVoice AI", "Otwórz SoloVoice AI", "SoloVoice AI öffnen", "Ouvrir SoloVoice AI", "Abrir SoloVoice AI", "Apri SoloVoice AI", "Abrir SoloVoice AI", "SoloVoice AI openen", "Deschide SoloVoice AI", "SoloVoice AI megnyitása");
        AddA(m, "tray_iso", "Toggle Voice Isolation", "Увімк / Вимк ізоляцію голосу", "Zap / Vyp izolaci hlasu", "Zap / Vyp izoláciu hlasu", "Wł. / Wył. izolację głosu", "Stimmisolierung Ein / Aus", "Activer / Désactiver l'isolation", "Activar / Desactivar aislamiento", "Attiva / Disattiva isolamento", "Ativar / Desativar isolamento", "Stemisolatie Aan / Uit", "Activare / Dezactivare izolare", "Hangizoláció Be / Ki");
        AddA(m, "tray_vc", "Toggle Voice Changer", "Увімк / Вимк модулятор голосу", "Zap / Vyp měnič hlasu", "Zap / Vyp menič hlasu", "Wł. / Wył. modulator głosu", "Stimmverzerrer Ein / Aus", "Activer / Désactiver le modulateur", "Activar / Desactivar modulador", "Attiva / Disattiva modificatore", "Ativar / Desativar modulador", "Stemvervormer Aan / Uit", "Activare / Dezactivare modulator", "Hangtorzító Be / Ki");
        AddA(m, "tray_exit", "Exit", "Вихід", "Ukončit", "Ukončiť", "Wyjdź", "Beenden", "Quitter", "Salir", "Esci", "Sair", "Afsluiten", "Ieșire", "Kilépés");

        AddA(m, "upd_prompt_title", "🔔 Update Available: SoloVoice AI v{0}", "🔔 Доступне оновлення SoloVoice AI v{0}", "🔔 Je k dispozici aktualizace SoloVoice AI v{0}", "🔔 Je k dispozícii aktualizácia SoloVoice AI v{0}", "🔔 Dostępna aktualizacja SoloVoice AI v{0}", "🔔 Update verfügbar: SoloVoice AI v{0}", "🔔 Mise à jour disponible : SoloVoice AI v{0}", "🔔 Actualización disponible: SoloVoice AI v{0}", "🔔 Aggiornamento disponibile: SoloVoice AI v{0}", "🔔 Atualização disponível: SoloVoice AI v{0}", "🔔 Update beschikbaar: SoloVoice AI v{0}", "🔔 Actualizare disponibilă: SoloVoice AI v{0}", "🔔 Frissítés érhető el: SoloVoice AI v{0}");
        AddA(m, "upd_prompt_desc",
            "A new version (v{0}) is available on GitHub. Would you like to update now or update later? Your voice profile and settings will be preserved.",
            "На GitHub вийшла нова версія v{0}. Оновити програму зараз чи відкласти на потім? Ваш голосовий профіль та всі налаштування збережуться.",
            "Na GitHubu je k dispozici nová verze v{0}. Chcete aplikaci aktualizovat nyní, nebo později? Váš hlasový profil i nastavení zůstanou zachovány.",
            "Na GitHube je k dispozícii nová verzia v{0}. Chcete aplikáciu aktualizovať teraz, alebo neskôr? Váš hlasový profil aj nastavenia zostanú zachované.",
            "Na GitHubie dostępna jest nowa wersja v{0}. Zaktualizować teraz czy później? Twój profil głosowy i ustawienia zostaną zachowane.",
            "Auf GitHub ist Version v{0} verfügbar. Möchten Sie jetzt oder später aktualisieren? Ihr Stimmprofil und alle Einstellungen bleiben erhalten.",
            "Une nouvelle version (v{0}) est disponible sur GitHub. Voulez-vous mettre à jour maintenant ou plus tard ? Votre profil vocal sera conservé.",
            "Hay una nueva versión (v{0}) en GitHub. ¿Desea actualizar ahora o más tarde? Su perfil de voz y ajustes se conservarán.",
            "È disponibile la versione v{0} su GitHub. Vuoi aggiornare ora o più tardi? Il tuo profilo vocale e le impostazioni verranno mantenuti.",
            "Está disponível a versão v{0} no GitHub. Deseja atualizar agora ou mais tarde? O seu perfil de voz e definições serão mantidos.",
            "Er is een nieuwe versie (v{0}) beschikbaar op GitHub. Wilt u nu of later bijwerken? Uw stemprofiel en instellingen blijven behouden.",
            "O nouă versiune (v{0}) este disponibilă pe GitHub. Doriți să actualizați acum sau mai târziu? Profilul vocal și setările se păstrează.",
            "Új verzió (v{0}) érhető el a GitHubon. Frissít most, vagy később? A hangprofilja és beállításai megmaradnak.");

        AddA(m, "upd_dl_title", "⬇ Updating SoloVoice AI to v{0}", "⬇ Оновлення SoloVoice AI до v{0}", "⬇ Aktualizace SoloVoice AI na v{0}", "⬇ Aktualizácia SoloVoice AI na v{0}", "⬇ Aktualizacja SoloVoice AI do v{0}", "⬇ Update SoloVoice AI auf v{0}", "⬇ Mise à jour de SoloVoice AI vers v{0}", "⬇ Actualizando SoloVoice AI a v{0}", "⬇ Aggiornamento SoloVoice AI a v{0}", "⬇ A atualizar SoloVoice AI para v{0}", "⬇ SoloVoice AI bijwerken naar v{0}", "⬇ Actualizare SoloVoice AI la v{0}", "⬇ SoloVoice AI frissítése v{0} verzióra");
        AddA(m, "upd_dl_desc",
            "Downloading the new release from GitHub. Once finished, SoloVoice AI will update in-place and restart while keeping your voice profile and settings.",
            "Триває завантаження нової версії з GitHub. Після завантаження програма сама оновиться і перезапуститься зі збереженням вашого голосового профілю.",
            "Probíhá stahování nové verze z GitHubu. Po stažení se aplikace sama aktualizuje a restartuje se zachováním hlasového profilu a nastavení.",
            "Prebieha sťahovanie novej verzie z GitHubu. Po stiahnutí sa aplikácia sama aktualizuje a reštartuje so zachovaním hlasového profilu.",
            "Pobieranie nowej wersji z GitHuba. Po pobraniu program zaktualizuje się i uruchomi ponownie z zachowaniem profilu głosowego.",
            "Die neue Version wird von GitHub geladen. Danach aktualisiert sich SoloVoice AI automatisch und startet neu — Ihr Stimmprofil bleibt erhalten.",
            "Téléchargement de la nouvelle version depuis GitHub. SoloVoice AI se mettra ensuite à jour et redémarrera en conservant votre profil vocal.",
            "Descargando la nueva versión desde GitHub. Al finalizar, se actualizará y reiniciará conservando su perfil de voz y ajustes.",
            "Download della nuova versione da GitHub in corso. Al termine, l'app si aggiornerà e riavvierà mantenendo il tuo profilo vocale.",
            "A transferir a nova versão do GitHub. Ao terminar, a aplicação será atualizada e reiniciada mantendo o seu perfil de voz.",
            "De nieuwe versie wordt gedownload van GitHub. Daarna wordt SoloVoice AI bijgewerkt en herstart met behoud van uw stemprofiel.",
            "Se descarcă noua versiune de pe GitHub. La final, aplicația se va actualiza și reporni păstrând profilul vocal.",
            "Az új verzió letöltése a GitHubról. Utána a program frissíti magát és újraindul a hangprofil megtartásával.");

        AddA(m, "upd_conn", "Connecting to GitHub...", "Підключення до GitHub...", "Připojování ke GitHubu...", "Pripájanie ku GitHubu...", "Łączenie z GitHubem...", "Verbinde mit GitHub...", "Connexion à GitHub...", "Conectando con GitHub...", "Connessione a GitHub...", "A ligar ao GitHub...", "Verbinden met GitHub...", "Conectare la GitHub...", "Kapcsolódás a GitHubhoz...");
        AddA(m, "upd_dl_prog", "Downloading update: {0:F1} / {1:F1} MB", "Завантаження оновлення: {0:F1} / {1:F1} МБ", "Stahování aktualizace: {0:F1} / {1:F1} MB", "Sťahovanie aktualizácie: {0:F1} / {1:F1} MB", "Pobieranie aktualizacji: {0:F1} / {1:F1} MB", "Update wird geladen: {0:F1} / {1:F1} MB", "Téléchargement : {0:F1} / {1:F1} Mo", "Descargando actualización: {0:F1} / {1:F1} MB", "Download aggiornamento: {0:F1} / {1:F1} MB", "A transferir atualização: {0:F1} / {1:F1} MB", "Update downloaden: {0:F1} / {1:F1} MB", "Descărcare actualizare: {0:F1} / {1:F1} MB", "Frissítés letöltése: {0:F1} / {1:F1} MB");
        AddA(m, "upd_done_inst", "Download complete! Installing update and restarting...", "Оновлення завантажено! Встановлення та перезапуск...", "Aktualizace stažena! Instalace a restartování...", "Aktualizácia stiahnutá! Inštalácia a reštart...", "Pobrano! Instalacja i ponowne uruchomienie...", "Download abgeschlossen! Update wird installiert...", "Téléchargement terminé ! Installation et redémarrage...", "¡Descarga completa! Instalando y reiniciando...", "Download completato! Installazione e riavvio...", "Transferência concluída! A instalar e reiniciar...", "Download voltooid! Installeren en herstarten...", "Descărcare completă! Instalare și repornire...", "Letöltés kész! Telepítés és újraindítás...");

        AddA(m, "btn_upd_now", "Update Now", "Оновити зараз", "Aktualizovat nyní", "Aktualizovať teraz", "Aktualizuj teraz", "Jetzt aktualisieren", "Mettre à jour maintenant", "Actualizar ahora", "Aggiorna ora", "Atualizar agora", "Nu bijwerken", "Actualizează acum", "Frissítés most");
        AddA(m, "btn_upd_later", "Update Later", "Оновити пізніше", "Aktualizovat později", "Aktualizovať neskôr", "Aktualizuj później", "Später aktualisieren", "Mettre à jour plus tard", "Actualizar más tarde", "Aggiorna più tardi", "Atualizar mais tarde", "Later bijwerken", "Actualizează mai târziu", "Frissítés később");
        AddA(m, "hdr_btn_inst", "⬇ Install v{0}", "⬇ Встановити v{0}", "⬇ Nainstalovat v{0}", "⬇ Nainštalovať v{0}", "⬇ Zainstaluj v{0}", "⬇ Installieren v{0}", "⬇ Installer v{0}", "⬇ Instalar v{0}", "⬇ Installa v{0}", "⬇ Instalar v{0}", "⬇ Installeer v{0}", "⬇ Instalează v{0}", "⬇ Telepítés v{0}");
        AddA(m, "hdr_btn_upd", "⬇ Update to v{0}", "⬇ Оновити до v{0}", "⬇ Aktualizovat na v{0}", "⬇ Aktualizovať na v{0}", "⬇ Aktualizuj do v{0}", "⬇ Update auf v{0}", "⬇ Mettre à jour v{0}", "⬇ Actualizar a v{0}", "⬇ Aggiorna a v{0}", "⬇ Atualizar para v{0}", "⬇ Bijwerken naar v{0}", "⬇ Actualizare v{0}", "⬇ Frissítés v{0}");
        AddA(m, "upd_notes_hdr", "📋 What's new in v{0}:", "📋 Що нового у версії v{0}:", "📋 Co je nového ve verzi v{0}:", "📋 Čo je nové vo verzii v{0}:", "📋 Co nowego w wersji v{0}:", "📋 Neu in Version v{0}:", "📋 Nouveautés de la version v{0} :", "📋 Novedades en la versión v{0}:", "📋 Novità nella versione v{0}:", "📋 Novidades na versão v{0}:", "📋 Nieuw in versie v{0}:", "📋 Noutăți în versiunea v{0}:", "📋 Újdonságok a(z) v{0} verzióban:");

        // Global Hotkeys & On-Screen HUD Overlay
        AddA(m, "hk_hdr", "⌨ Keyboard Shortcuts (Hotkeys)", "⌨ Комбінації клавіш (Гарячі клавіші)", "⌨ Klávesové zkratky", "⌨ Klávesové skratky", "⌨ Skróty klawiszowe", "⌨ Tastenkombinationen (Hotkeys)", "⌨ Raccourcis clavier", "⌨ Atajos de teclado", "⌨ Scorciatoie da tastiera", "⌨ Atalhos de teclado", "⌨ Sneltoetsen", "⌨ Scurtături de tastatură", "⌨ Gyorsbillentyűk");
        AddA(m, "hk_desc",
            "Click a button and press any key or shortcut (works globally in the background). Press Esc or ✕ to clear:",
            "Натисніть кнопку та введіть будь-яку клавішу або комбінацію (працює у фоні). Esc або ✕ — очистити:",
            "Klikněte na tlačítko a stiskněte libovolnou klávesu či zkratku (funguje i na pozadí). Esc nebo ✕ vymaže:",
            "Kliknite na tlačidlo a stlačte ľubovoľnú klávesu či skratku (funguje aj na pozadí). Esc alebo ✕ vymaže:",
            "Kliknij przycisk i naciśnij dowolny klawisz lub skrót (działa w tle). Esc lub ✕ czyści:",
            "Auf ein Feld klicken und beliebige Taste/Kombination drücken (funktioniert im Hintergrund). Esc oder ✕ löscht:",
            "Cliquez et appuyez sur une touche ou combinaison (actif en arrière-plan). Échap ou ✕ pour effacer :",
            "Haga clic y pulse cualquier tecla o combinación (funciona en segundo plano). Esc o ✕ para borrar:",
            "Clicca e premi un tasto o una combinazione (attiva in background). Esc o ✕ per cancellare:",
            "Clique num botão e prima qualquer tecla ou atalho (funciona em segundo plano). Esc ou ✕ para limpar:",
            "Klik op een vak en druk op een toets of combinatie (werkt op de achtergrond). Esc of ✕ om te wissen:",
            "Apăsați pe un câmp și tastați orice tastă sau combinație (funcționează în fundal). Esc sau ✕ șterge:",
            "Kattintson egy gombra, és nyomjon le bármilyen billentyűt (háttérben is működik). Esc vagy ✕: törlés:");
        AddA(m, "hk_toggle", "Toggle Voice Isolation ON / OFF:", "Увімк / Вимк ізоляцію голосу:", "Zap / Vyp izolaci hlasu:", "Zap / Vyp izoláciu hlasu:", "Wł. / Wył. izolację głosu:", "Stimmisolierung Ein / Aus:", "Activer / Désactiver l'isolation :", "Activar / Desactivar aislamiento:", "Attiva / Disattiva isolamento:", "Ativar / Desativar isolamento:", "Stemisolatie Aan / Uit:", "Activare / Dezactivare izolare:", "Hangizoláció Be / Ki:");
        AddA(m, "hk_max", "Mode 'Maximum':", "Режим «Максимум»:", "Režim „Maximum“:", "Režim „Maximum“:", "Tryb „Maksimum”:", "Modus „Maximum“:", "Mode « Maximum » :", "Modo «Máximo»:", "Modalità «Massimo»:", "Modo «Máximo»:", "Modus 'Maximum':", "Mod «Maxim»:", "„Maximum” mód:");
        AddA(m, "hk_bal", "Mode 'Balanced':", "Режим «Збалансований»:", "Režim „Vyvážený“:", "Režim „Vyvážený“:", "Tryb „Zbalansowany”:", "Modus „Ausgewogen“:", "Mode « Équilibré » :", "Modo «Equilibrado»:", "Modalità «Bilanciato»:", "Modo «Equilibrado»:", "Modus 'Gebalanceerd':", "Mod «Echilibrat»:", "„Kiegyensúlyozott” mód:");
        AddA(m, "hk_soft", "Mode 'Gentle':", "Режим «М'який»:", "Režim „Jemný“:", "Režim „Jemný“:", "Tryb „Łagodny”:", "Modus „Sanft“:", "Mode « Doux » :", "Modo «Suave»:", "Modalità «Delicato»:", "Modo «Suave»:", "Modus 'Zacht':", "Mod «Blând»:", "„Lágy” mód:");
        AddA(m, "hk_none", "Not set", "Не призначено", "Nenastaveno", "Nenastavené", "Nie przypisano", "Nicht belegt", "Non défini", "Sin asignar", "Non assegnato", "Não definido", "Niet ingesteld", "Nesetat", "Nincs megadva");
        AddA(m, "hk_press", "Press keys...", "Натисніть клавіші...", "Stiskněte klávesy...", "Stlačte klávesy...", "Naciśnij klawisze...", "Tasten drücken...", "Appuyez...", "Pulse teclas...", "Premi i tasti...", "Prima teclas...", "Druk op toetsen...", "Apăsați tastele...", "Nyomjon gombot...");
        AddA(m, "hk_osd_chk",
            "Show translucent on-screen popup at the bottom when switching",
            "Показувати напівпрозоре віконце стану внизу екрана під час перемикання",
            "Zobrazovat poloprůhledné oznámení dole na obrazovce při přepnutí",
            "Zobrazovať polopriehľadné oznámenie dole na obrazovke pri prepnutí",
            "Pokazuj półprzezroczyste powiadomienie u dołu ekranu przy przełączaniu",
            "Halbtransparente Statusanzeige unten auf dem Bildschirm einblenden",
            "Afficher une notification semi-transparente en bas de l'écran",
            "Mostrar aviso semitransparente en la parte inferior de la pantalla",
            "Mostra avviso semitrasparente in basso sullo schermo",
            "Mostrar aviso semitransparente na parte inferior do ecrã",
            "Halftransparante melding onderaan het scherm tonen bij schakelen",
            "Afișează o casetă semitransparentă în partea de jos a ecranului",
            "Félig átlátszó állapotjelző megjelenítése a képernyő alján");
        AddA(m, "osd_iso_on", "Voice Isolation: ON", "Ізоляція голосу: УВІМК", "Izolace hlasu: ZAP", "Izolácia hlasu: ZAP", "Izolacja głosu: WŁ.", "Stimmisolierung: EIN", "Isolation vocale : ON", "Aislamiento de voz: ON", "Isolamento vocale: ON", "Isolamento de voz: ON", "Stemisolatie: AAN", "Izolare vocală: PORNIT", "Hangizoláció: BE");
        AddA(m, "osd_iso_off", "Voice Isolation: OFF", "Ізоляція голосу: ВИМК", "Izolace hlasu: VYP", "Izolácia hlasu: VYP", "Izolacja głosu: WYŁ.", "Stimmisolierung: AUS", "Isolation vocale : OFF", "Aislamiento de voz: OFF", "Isolamento vocale: OFF", "Isolamento de voz: OFF", "Stemisolatie: UIT", "Izolare vocală: OPRIT", "Hangizoláció: KI");
        AddA(m, "osd_mode_fmt", "Mode: {0}", "Режим: {0}", "Režim: {0}", "Režim: {0}", "Tryb: {0}", "Modus: {0}", "Mode : {0}", "Modo: {0}", "Modalità: {0}", "Modo: {0}", "Modus: {0}", "Mod: {0}", "Mód: {0}");

        // Windows Autostart & Voicemeeter Audio SDK Integration
        AddA(m, "set_autostart_chk",
            "Launch SoloVoice AI automatically when Windows starts",
            "Запускати SoloVoice AI автоматично під час входу у Windows",
            "Spouštět SoloVoice AI automaticky při startu Windows",
            "Spúšťať SoloVoice AI automaticky pri štarte Windows",
            "Uruchamiaj SoloVoice AI automatycznie przy starcie systemu Windows",
            "SoloVoice AI beim Windows-Start automatisch starten",
            "Lancer SoloVoice AI automatiquement au démarrage de Windows",
            "Iniciar SoloVoice AI automáticamente al arrancar Windows",
            "Avvia automaticamente SoloVoice AI all'avvio di Windows",
            "Iniciar o SoloVoice AI automaticamente com o Windows",
            "SoloVoice AI automatisch starten bij het opstarten van Windows",
            "Pornește automat SoloVoice AI la pornirea Windows",
            "A SoloVoice AI automatikus indítása a Windows indulásakor");

        AddA(m, "vm_hdr",
            "🎛 Voicemeeter Integration (Voicemeeter Audio SDK)",
            "🎛 Інтеграція з Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Integrace s Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Integrácia s Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Integracja z Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Voicemeeter-Integration (Voicemeeter Audio SDK)",
            "🎛 Intégration Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Integración con Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Integrazione Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Integração Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Voicemeeter-integratie (Voicemeeter Audio SDK)",
            "🎛 Integrare Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Voicemeeter integráció (Voicemeeter Audio SDK)");

        AddA(m, "vm_desc",
            "For Voicemeeter users: process your microphone channel directly inside Voicemeeter via the official Voicemeeter Remote API without needing VB-Cable:",
            "Для користувачів Voicemeeter: пряма обробка каналу мікрофона всередині мікшера через офіційний Voicemeeter SDK без VB-Cable:",
            "Pro uživatele Voicemeeteru: přímé zpracování kanálu mikrofonu uvnitř mixéru přes oficiální Voicemeeter SDK bez nutnosti VB-Cable:",
            "Pre používateľov Voicemeetera: priame spracovanie kanála mikrofónu v mixéri cez oficiálny Voicemeeter SDK bez VB-Cable:",
            "Dla użytkowników Voicemeeter: bezpośrednie przetwarzanie mikrofonu wewnątrz miksera przez oficjalne Voicemeeter SDK bez VB-Cable:",
            "Für Voicemeeter-Nutzer: Mikrofonkanal direkt im Voicemeeter-Mixer über das offizielle Voicemeeter-SDK ohne VB-Cable filtern:",
            "Pour les utilisateurs de Voicemeeter : traitez votre micro directement dans Voicemeeter via le SDK officiel sans VB-Cable :",
            "Para usuarios de Voicemeeter: procese su micrófono directamente dentro de Voicemeeter mediante el SDK oficial sin VB-Cable:",
            "Per gli utenti Voicemeeter: elabora il microfono direttamente nel mixer tramite il SDK ufficiale senza bisogno di VB-Cable:",
            "Para utilizadores do Voicemeeter: processe o microfone diretamente no misturador via SDK oficial sem precisar do VB-Cable:",
            "Voor Voicemeeter-gebruikers: verwerk uw microfoon rechtstreeks in Voicemeeter via de officiële SDK zonder VB-Cable:",
            "Pentru utilizatorii Voicemeeter: procesați microfonul direct în mixer prin SDK-ul oficial, fără VB-Cable:",
            "Voicemeeter felhasználóknak: a mikrofon közvetlen szűrése a keverőn belül a hivatalos SDK-val, VB-Cable nélkül:");

        AddA(m, "vm_enable_chk",
            "Process microphone audio directly inside Voicemeeter (Insert API)",
            "Обробляти звук мікрофона напряму всередині Voicemeeter (Insert API)",
            "Zpracovávat zvuk mikrofonu přímo uvnitř Voicemeeteru (Insert API)",
            "Spracovávať zvuk mikrofónu priamo vo Voicemeeteri (Insert API)",
            "Przetwarzaj dźwięk mikrofonu bezpośrednio w Voicemeeter (Insert API)",
            "Mikrofon direkt innerhalb von Voicemeeter verarbeiten (Insert API)",
            "Traiter l'audio du micro directement dans Voicemeeter (Insert API)",
            "Procesar el micrófono directamente dentro de Voicemeeter (Insert API)",
            "Elabora il microfono direttamente in Voicemeeter (Insert API)",
            "Processar microfone diretamente dentro do Voicemeeter (Insert API)",
            "Microfoon rechtstreeks in Voicemeeter verwerken (Insert API)",
            "Procesează microfonul direct în Voicemeeter (Insert API)",
            "Mikrofon közvetlen feldolgozása a Voicemeeterben (Insert API)");

        AddA(m, "vm_strip_lbl",
            "Voicemeeter Microphone Strip:", "Канал мікрофона у Voicemeeter:", "Kanál mikrofonu ve Voicemeeteru:", "Kanál mikrofónu vo Voicemeeteri:",
            "Kanał mikrofonu w Voicemeeter:", "Mikrofonkanal in Voicemeeter:", "Tranche micro Voicemeeter :", "Canal de micrófono en Voicemeeter:",
            "Canale microfono Voicemeeter:", "Canal de microfone no Voicemeeter:", "Microfoonkanaal in Voicemeeter:", "Canal microfon în Voicemeeter:",
            "Voicemeeter mikrofoncsatorna:");

        AddA(m, "vm_stat_active",
            "✅ Connected to {0} (Strip #{1} Insert active)", "✅ Підключено до {0} (активний канал Strip #{1})", "✅ Připojeno k {0} (aktivní kanál Strip #{1})", "✅ Pripojené k {0} (aktívny kanál Strip #{1})",
            "✅ Połączono z {0} (aktywny kanał Strip #{1})", "✅ Verbunden mit {0} (Kanal Strip #{1} aktiv)", "✅ Connecté à {0} (Insert Strip #{1} actif)", "✅ Conectado a {0} (canal Strip #{1} activo)",
            "✅ Connesso a {0} (canale Strip #{1} attivo)", "✅ Ligado ao {0} (canal Strip #{1} ativo)", "✅ Verbonden met {0} (Strip #{1} actief)", "✅ Conectat la {0} (canal Strip #{1} activ)",
            "✅ Csatlakozva: {0} (Strip #{1} aktív)");

        AddA(m, "vm_stat_ready",
            "Voicemeeter detected on this PC — check the box above to enable direct processing.",
            "Voicemeeter виявлено на ПК — увімкніть прапорець вище для прямої обробки.",
            "Voicemeeter nalezen v počítači — zaškrtněte políčko výše pro přímé propojení.",
            "Voicemeeter nájdený v počítači — zaškrtnite políčko vyššie pre priame prepojenie.",
            "Wykryto Voicemeeter na tym PC — zaznacz pole powyżej, aby włączyć tryb bezpośredni.",
            "Voicemeeter auf diesem PC erkannt — oben aktivieren für direkte Verarbeitung.",
            "Voicemeeter détecté sur ce PC — cochez ci-dessus pour activer le traitement direct.",
            "Voicemeeter detectado en este PC — marque la casilla superior para conexión directa.",
            "Voicemeeter rilevato su questo PC — spunta sopra per attivare la modalità diretta.",
            "Voicemeeter detetado neste PC — ative a opção acima para processamento direto.",
            "Voicemeeter gedetecteerd op deze pc — vink hierboven aan voor directe verwerking.",
            "Voicemeeter detectat pe acest PC — bifați mai sus pentru procesare directă.",
            "Voicemeeter észlelve ezen a gépen — pipálja be fent a közvetlen módhoz.");

        AddA(m, "vm_stat_none",
            "Voicemeeter is not installed on this PC (standard WASAPI / VB-Cable mode active).",
            "Voicemeeter не встановлено на цьому ПК (працює стандартний режим WASAPI / VB-Cable).",
            "Voicemeeter není na tomto PC nainstalován (aktivní standardní režim WASAPI / VB-Cable).",
            "Voicemeeter nie je na tomto PC nainštalovaný (aktívny štandardný režim WASAPI / VB-Cable).",
            "Voicemeeter nie jest zainstalowany na tym PC (działa standardowy tryb WASAPI / VB-Cable).",
            "Voicemeeter ist nicht installiert (Standardmodus WASAPI / VB-Cable aktiv).",
            "Voicemeeter n'est pas installé sur ce PC (mode standard WASAPI / VB-Cable actif).",
            "Voicemeeter no está instalado en este PC (modo estándar WASAPI / VB-Cable activo).",
            "Voicemeeter non installato su questo PC (modalità standard WASAPI / VB-Cable attiva).",
            "O Voicemeeter não está instalado neste PC (modo padrão WASAPI / VB-Cable ativo).",
            "Voicemeeter is niet geïnstalleerd op deze pc (standaard WASAPI / VB-Cable-modus actief).",
            "Voicemeeter nu este instalat pe acest PC (modul standard WASAPI / VB-Cable este activ).",
            "A Voicemeeter nincs telepítve ezen a gépen (normál WASAPI / VB-Cable mód aktív).");

        AddA(m, "vm_cbl_banner",
            "🎛 Voicemeeter SDK active ({0}, Strip #{1}). Audio is processed directly inside Voicemeeter.",
            "🎛 Активний Voicemeeter SDK ({0}, Strip #{1}). Звук обробляється напряму всередині Voicemeeter.",
            "🎛 Voicemeeter SDK aktivní ({0}, Strip #{1}). Zvuk se zpracovává přímo ve Voicemeeteru.",
            "🎛 Voicemeeter SDK aktívny ({0}, Strip #{1}). Zvuk sa spracováva priamo vo Voicemeeteri.",
            "🎛 Voicemeeter SDK aktywne ({0}, Strip #{1}). Dźwięk przetwarzany bezpośrednio w Voicemeeter.",
            "🎛 Voicemeeter-SDK aktiv ({0}, Strip #{1}). Audio wird direkt in Voicemeeter gefiltert.",
            "🎛 SDK Voicemeeter actif ({0}, Strip #{1}). Audio traité directement dans Voicemeeter.",
            "🎛 Voicemeeter SDK activo ({0}, Strip #{1}). Audio procesado directamente en Voicemeeter.",
            "🎛 SDK Voicemeeter attivo ({0}, Strip #{1}). Audio elaborato direttamente in Voicemeeter.",
            "🎛 SDK Voicemeeter ativo ({0}, Strip #{1}). Áudio processado diretamente no Voicemeeter.",
            "🎛 Voicemeeter SDK actief ({0}, Strip #{1}). Geluid wordt direct in Voicemeeter verwerkt.",
            "🎛 SDK Voicemeeter activ ({0}, Strip #{1}). Sunetul este procesat direct în Voicemeeter.",
            "🎛 Voicemeeter SDK aktív ({0}, Strip #{1}). A hang közvetlenül a Voicemeeterben szűrődik.");

        AddA(m, "vm_err_not_installed",
            "Voicemeeter is not installed on this computer.", "Voicemeeter не встановлено на цьому комп'ютері.", "Voicemeeter není v tomto počítači nainstalován.", "Voicemeeter nie je v tomto počítači nainštalovaný.",
            "Voicemeeter nie jest zainstalowany na tym komputerze.", "Voicemeeter ist auf diesem PC nicht installiert.", "Voicemeeter n'est pas installé sur cet ordinateur.", "Voicemeeter no está instalado en este equipo.",
            "Voicemeeter non è installato su questo computer.", "O Voicemeeter não está instalado neste computador.", "Voicemeeter is niet geïnstalleerd op deze pc.", "Voicemeeter nu este instalat pe acest PC.",
            "A Voicemeeter nincs telepítve ezen a számítógépen.");

        AddA(m, "vm_err_login",
            "Could not connect to Voicemeeter Audio API. Make sure Voicemeeter is running.",
            "Не вдалося підключитися до Voicemeeter Audio API. Переконайтеся, що Voicemeeter запущено.",
            "Nepodařilo se připojit k Voicemeeter Audio API. Ujistěte se, že Voicemeeter běží.",
            "Nepodarilo sa pripojiť k Voicemeeter Audio API. Uistite sa, že Voicemeeter beží.",
            "Nie udało się połączyć z Voicemeeter Audio API. Upewnij się, że Voicemeeter jest uruchomiony.",
            "Verbindung zur Voicemeeter Audio API fehlgeschlagen. Prüfen Sie, ob Voicemeeter läuft.",
            "Impossible de se connecter à l'API Voicemeeter. Vérifiez que Voicemeeter est lancé.",
            "No se pudo conectar a la API de Voicemeeter. Asegúrese de que Voicemeeter esté abierto.",
            "Impossibile connettersi all'API Voicemeeter. Assicurati che Voicemeeter sia avviato.",
            "Não foi possível ligar à API do Voicemeeter. Certifique-se de que o Voicemeeter está aberto.",
            "Kan niet verbinden met Voicemeeter Audio API. Controleer of Voicemeeter actief is.",
            "Nu s-a putut conecta la API-ul Voicemeeter. Asigurați-vă că Voicemeeter rulează.",
            "Nem sikerült csatlakozni a Voicemeeter API-hoz. Ellenőrizze, hogy fut-e a Voicemeeter.");

        AddA(m, "vm_err_busy",
            "Voicemeeter Input Insert is already in use by: {0}", "Вхідний інсерт Voicemeeter вже зайнятий програмою: {0}", "Vstupní insert Voicemeeteru již používá: {0}", "Vstupný insert Voicemeetera už používa: {0}",
            "Insert wejściowy Voicemeeter jest już używany przez: {0}", "Voicemeeter-Eingangs-Insert wird bereits verwendet von: {0}", "L'insert d'entrée Voicemeeter est déjà utilisé par : {0}", "El insert de entrada de Voicemeeter ya está en uso por: {0}",
            "L'insert di ingresso Voicemeeter è già usato da: {0}", "O insert de entrada do Voicemeeter já está a ser usado por: {0}", "Voicemeeter Input Insert is al in gebruik door: {0}", "Insertul de intrare Voicemeeter este deja folosit de: {0}",
            "A Voicemeeter bemeneti inzert már használatban van: {0}");

        AddA(m, "cbl_apps_ok",
            "{0}  •  Receiving processed voice: {1}",
            "{0}  •  Оброблений звук отримують: {1}",
            "{0}  •  Zpracovaný hlas přijímá: {1}",
            "{0}  •  Spracovaný hlas prijíma: {1}",
            "{0}  •  Przetworzony głos odbiera: {1}",
            "{0}  •  Verarbeitete Stimme aktiv in: {1}",
            "{0}  •  Voix traitée reçue par : {1}",
            "{0}  •  Recibiendo voz procesada: {1}",
            "{0}  •  Voce elaborata attiva in: {1}",
            "{0}  •  A receber voz processada: {1}",
            "{0}  •  Verwerkte stem actief in: {1}",
            "{0}  •  Voce procesată activă în: {1}",
            "{0}  •  Szűrt hangot használ: {1}");

        AddA(m, "cbl_app_direct_warn",
            "⚠️ {0} is using the raw mic directly — select 'Default' or 'CABLE Output' in {0} audio settings.",
            "⚠️ {0} бере мікрофон напряму без обробки — оберіть «Default» або «CABLE Output» у налаштуваннях {0}.",
            "⚠️ {0} čte fyzický mikrofon napřímo — zvolte v nastavení {0} vstup „Default“ nebo „CABLE Output“.",
            "⚠️ {0} číta fyzický mikrofón napriamo — zvoľte v nastaveniach {0} vstup „Default“ alebo „CABLE Output“.",
            "⚠️ {0} używa surowego mikrofonu bezpośrednio — wybierz „Default” lub „CABLE Output” w ustawieniach {0}.",
            "⚠️ {0} greift direkt auf das Rohmikrofon zu — bitte in {0} „Standard“ oder „CABLE Output“ wählen.",
            "⚠️ {0} utilise le micro brut directement — sélectionnez « Par défaut » ou « CABLE Output » dans {0}.",
            "⚠️ {0} usa el micrófono sin procesar directamente — elija «Predeterminado» o «CABLE Output» en {0}.",
            "⚠️ {0} usa il microfono grezzo direttamente — seleziona «Predefinito» o «CABLE Output» in {0}.",
            "⚠️ {0} usa o microfone bruto diretamente — selecione «Padrão» ou «CABLE Output» nas definições de {0}.",
            "⚠️ {0} gebruikt de ruwe microfoon rechtstreeks — kies 'Standaard' of 'CABLE Output' in {0}.",
            "⚠️ {0} folosește microfonul brut direct — selectați „Default” sau „CABLE Output” în setările {0}.",
            "⚠️ A(z) {0} közvetlenül a nyers mikrofont használja — válassza a „Default” vagy „CABLE Output” bemenetet.");

        AddA(m, "osd_warn_no_cable",
            "⚠️ Virtual cable is not used — processed voice is not routed to apps. Select 'CABLE Input' in SoloVoice AI.",
            "⚠️ Віртуальний кабель не використовується — оброблений голос не передається в програми. Оберіть «CABLE Input» у SoloVoice AI.",
            "⚠️ Virtuální kabel se nepoužívá — upravený hlas nejde do aplikací. Vyberte „CABLE Input“ v SoloVoice AI.",
            "⚠️ Virtuálny kábel sa nepoužíva — upravený hlas nejde do aplikácií. Vyberte „CABLE Input“ v SoloVoice AI.",
            "⚠️ Wirtualny kabel nie jest używany — oczyszczony głos nie trafia do aplikacji. Wybierz „CABLE Input” w SoloVoice AI.",
            "⚠️ Virtuelles Kabel wird nicht verwendet — gefilterte Stimme geht nicht an Apps. „CABLE Input“ in SoloVoice AI wählen.",
            "⚠️ Câble virtuel non utilisé — la voix traitée n'est pas envoyée aux applications. Choisissez « CABLE Input ».",
            "⚠️ No se usa el cable virtual — la voz procesada no llega a las apps. Seleccione «CABLE Input» en SoloVoice AI.",
            "⚠️ Cavo virtuale non in uso — la voce elaborata non viene inviata alle app. Seleziona «CABLE Input» in SoloVoice AI.",
            "⚠️ Cabo virtual não utilizado — a voz processada não é enviada às aplicações. Selecione «CABLE Input» no SoloVoice AI.",
            "⚠️ Virtuele kabel wordt niet gebruikt — verwerkte stem gaat niet naar apps. Kies 'CABLE Input' in SoloVoice AI.",
            "⚠️ Cablul virtual nu este utilizat — vocea procesată nu ajunge în aplicații. Selectați «CABLE Input» în SoloVoice AI.",
            "⚠️ A virtuális kábel nincs használatban — a szűrt hang nem jut el az alkalmazásokhoz. Válassza a „CABLE Input” kimenetet.");

        AddA(m, "osd_vc_on_fmt",
            "Voice Changer: {0}", "Модулятор голосу: {0}", "Měnič hlasu: {0}", "Menič hlasu: {0}",
            "Modulator głosu: {0}", "Stimmverzerrer: {0}", "Modulateur de voix : {0}", "Modulador de voz: {0}",
            "Modificatore vocale: {0}", "Modulador de voz: {0}", "Stemvervormer: {0}", "Modulator de voce: {0}", "Hangtorzító: {0}");

        AddA(m, "osd_vc_off",
            "Voice Changer: OFF", "Модулятор голосу: ВИМК", "Měnič hlasu: VYP", "Menič hlasu: VYP",
            "Modulator głosu: WYŁ.", "Stimmverzerrer: AUS", "Modulateur de voix : OFF", "Modulador de voz: OFF",
            "Modificatore vocale: OFF", "Modulador de voz: OFF", "Stemvervormer: UIT", "Modulator de voce: OPRIT", "Hangtorzító: KI");

        AddA(m, "set_aec_chk",
            "Suppress speaker audio and PC system sounds (Acoustic Echo Cancellation)",
            "Приглушувати звук із колонок і системні звуки ПК (ехозаглушення AEC)",
            "Potlačit zvuk z reproduktorů a systémové zvuky PC (potlačení ozvěny AEC)",
            "Potlačiť zvuk z reproduktorov a systémové zvuky PC (potlačenie ozveny AEC)",
            "Tłum dźwięk z głośników i dźwięki systemowe PC (usuwanie echa AEC)",
            "Lautsprecher- und PC-Systemtöne unterdrücken (Akustische Echokompensation AEC)",
            "Supprimer le son des haut-parleurs et les sons système du PC (annulation d'écho AEC)",
            "Suprimir el audio de los altavoces y sonidos del sistema del PC (cancelación de eco AEC)",
            "Sopprimi l'audio degli altoparlanti e i suoni di sistema del PC (cancellazione eco AEC)",
            "Suprimir áudio das colunas e sons do sistema do PC (cancelamento de eco AEC)",
            "Onderdruk luidsprekergeluid en pc-systeemgeluiden (akoestische echo-onderdrukking AEC)",
            "Suprimă sunetul din boxe și sunetele de sistem ale PC-ului (anulare ecou AEC)",
            "Hangszóróból érkező és PC-rendszerhangok elnyomása (AEC visszhangszűrés)");

        AddA(m, "dev_generic_fmt",
            "Audio Device {0}", "Аудіопристрій {0}", "Zvukové zařízení {0}", "Zvukové zariadenie {0}",
            "Urządzenie audio {0}", "Audiogerät {0}", "Périphérique audio {0}", "Dispositivo de audio {0}",
            "Dispositivo audio {0}", "Dispositivo de áudio {0}", "Audioapparaat {0}", "Dispozitiv audio {0}", "Audioeszköz {0}");

        AddA(m, "err_mic_client",
            "Failed to activate microphone audio client.", "Не вдалося активувати аудіоклієнт мікрофона.",
            "Nepodařilo se aktivovat zvukového klienta mikrofonu.", "Nepodarilo sa aktivovať zvukového klienta mikrofónu.",
            "Nie udało się aktywować klienta audio mikrofonu.", "Audio-Client des Mikrofons konnte nicht aktiviert werden.",
            "Impossible d'activer le client audio du microphone.", "No se pudo activar el cliente de audio del micrófono.",
            "Impossibile attivare il client audio del microfono.", "Não foi possível ativar o cliente de áudio do microfone.",
            "Kan audioclient van microfoon niet activeren.", "Nu s-a putut activa clientul audio al microfonului.",
            "Nem sikerült aktiválni a mikrofon audiokliensét.");

        AddA(m, "err_mic_wasapi",
            "Microphone driver does not support standard WASAPI capture mode.",
            "Драйвер мікрофона не підтримує стандартний режим захоплення WASAPI.",
            "Ovladač mikrofonu nepodporuje standardní režim záznamu WASAPI.",
            "Ovládač mikrofónu nepodporuje štandardný režim záznamu WASAPI.",
            "Sterownik mikrofonu nie obsługuje standardowego trybu przechwytywania WASAPI.",
            "Der Mikrofontreiber unterstützt den Standard-WASAPI-Aufnahmemodus nicht.",
            "Le pilote du microphone ne prend pas en charge le mode de capture WASAPI standard.",
            "El controlador del micrófono no admite el modo de captura estándar WASAPI.",
            "Il driver del microfono non supporta la modalità di acquisizione standard WASAPI.",
            "O controlador do microfone não suporta o modo de captura padrão WASAPI.",
            "Microfoonstuurprogramma ondersteunt de standaard WASAPI-opnamemodus niet.",
            "Driverul microfonului nu acceptă modul standard de captură WASAPI.",
            "A mikrofon illesztőprogramja nem támogatja a szabványos WASAPI felvételi módot.");

        AddA(m, "err_mic_capture",
            "Failed to start microphone capture stream.", "Не вдалося запустити потік читання з мікрофона.",
            "Nepodařilo se spustit záznamový proud mikrofonu.", "Nepodarilo sa spustiť záznamový prúd mikrofónu.",
            "Nie udało się uruchomić strumienia przechwytywania mikrofonu.", "Aufnahmestream des Mikrofons konnte nicht gestartet werden.",
            "Impossible de démarrer le flux de capture du microphone.", "No se pudo iniciar el flujo de captura del micrófono.",
            "Impossibile avviare il flusso di acquisizione del microfono.", "Não foi possível iniciar o fluxo de captura do microfone.",
            "Kan opnamestream van microfoon niet starten.", "Nu s-a putut porni fluxul de captură al microfonului.",
            "Nem sikerült elindítani a mikrofon felvételi adatfolyamát.");

        AddA(m, "err_stream_fmt",
            "Audio stream error: {0}", "Помилка аудіопотоку: {0}", "Chyba zvukového proudu: {0}", "Chyba zvukového prúdu: {0}",
            "Błąd strumienia audio: {0}", "Audiostream-Fehler: {0}", "Erreur du flux audio : {0}", "Error del flujo de audio: {0}",
            "Errore del flusso audio: {0}", "Erro no fluxo de áudio: {0}", "Audiostreamfout: {0}", "Eroare flux audio: {0}",
            "Audiofolyam-hiba: {0}");

        AddA(m, "err_models_missing",
            "Neural model files not found in {0}", "Файли нейромережі не знайдено в {0}",
            "Soubory neuronové sítě nebyly nalezeny v {0}", "Súbory neurónovej siete sa nenašli v {0}",
            "Nie znaleziono plików modelu neuronowego w {0}", "KI-Modelldateien nicht gefunden in {0}",
            "Fichiers du modèle neuronal introuvables dans {0}", "Archivos del modelo neuronal no encontrados en {0}",
            "File del modello neurale non trovati in {0}", "Ficheiros do modelo neuronal não encontrados em {0}",
            "Neurale modelbestanden niet gevonden in {0}", "Fișierele modelului neuronal nu au fost găsite în {0}",
            "A neurális modellfájlok nem találhatók itt: {0}");

        AddA(m, "err_enroll_missing",
            "Neural model enroll.onnx not found.", "Нейромережу enroll.onnx не знайдено.",
            "Model enroll.onnx nebyl nalezen.", "Model enroll.onnx sa nenašiel.",
            "Nie znaleziono modelu enroll.onnx.", "KI-Modell enroll.onnx nicht gefunden.",
            "Modèle neuronal enroll.onnx introuvable.", "No se encontró el modelo enroll.onnx.",
            "Modello neurale enroll.onnx non trovato.", "Modelo neuronal enroll.onnx não encontrado.",
            "Neuraal model enroll.onnx niet gevonden.", "Modelul neuronal enroll.onnx nu a fost găsit.",
            "Az enroll.onnx neurális modell nem található.");

        AddA(m, "vb_err_no_exe",
            "Installer executable not found in archive.", "Установник усередині архіву не знайдено.",
            "Spustitelný instalátor nebyl v archivu nalezen.", "Spustiteľný inštalátor sa v archíve nenašiel.",
            "Nie znaleziono pliku instalatora w archiwum.", "Installationsdatei im Archiv nicht gefunden.",
            "Exécutable d'installation introuvable dans l'archive.", "Ejecutable del instalador no encontrado en el archivo.",
            "Eseguibile di installazione non trovato nell'archivio.", "Executável do instalador não encontrado no arquivo.",
            "Installatiebestand niet gevonden in archief.", "Executabilul instalatorului nu a fost găsit în arhivă.",
            "A telepítőfájl nem található az archívumban.");

        AddA(m, "vb_err_sig",
            "Driver digital signature verification failed.", "Перевірку цифрового підпису драйвера не пройдено.",
            "Ověření digitálního podpisu ovladače selhalo.", "Overenie digitálneho podpisu ovládača zlyhalo.",
            "Weryfikacja podpisu cyfrowego sterownika nie powiodła się.", "Überprüfung der digitalen Treibersignatur fehlgeschlagen.",
            "Échec de la vérification de la signature numérique du pilote.", "Falló la verificación de la firma digital del controlador.",
            "Verifica della firma digitale del driver non riuscita.", "Falha na verificação da assinatura digital do controlador.",
            "Verificatie van digitale handtekening van stuurprogramma mislukt.", "Verificarea semnăturii digitale a driverului a eșuat.",
            "Az illesztőprogram digitális aláírásának ellenőrzése sikertelen.");

        AddA(m, "vb_manual_prompt",
            "Please click 'Install Driver' in the VB-Cable setup window.",
            "Натисніть «Install Driver» у відкритому вікні установника VB-Cable.",
            "Klikněte prosím na „Install Driver“ v okně instalátoru VB-Cable.",
            "Kliknite prosím na „Install Driver“ v okne inštalátora VB-Cable.",
            "Kliknij „Install Driver” w otwartym oknie instalatora VB-Cable.",
            "Bitte klicken Sie im VB-Cable-Setupfenster auf „Install Driver“.",
            "Veuillez cliquer sur « Install Driver » dans la fenêtre VB-Cable.",
            "Pulse «Install Driver» en la ventana de instalación de VB-Cable.",
            "Clicca su «Install Driver» nella finestra di installazione di VB-Cable.",
            "Clique em «Install Driver» na janela de instalação do VB-Cable.",
            "Klik op 'Install Driver' in het VB-Cable-installatievenster.",
            "Apăsați «Install Driver» în fereastra de instalare VB-Cable.",
            "Kattintson az „Install Driver” gombra a VB-Cable telepítőablakában.");

        AddA(m, "vb_err_fmt",
            "Installation error: {0}", "Помилка встановлення: {0}", "Chyba instalace: {0}", "Chyba inštalácie: {0}",
            "Błąd instalacji: {0}", "Installationsfehler: {0}", "Erreur d'installation : {0}", "Error de instalación: {0}",
            "Errore di installazione: {0}", "Erro de instalação: {0}", "Installatiefout: {0}", "Eroare la instalare: {0}",
            "Telepítési hiba: {0}");
    }
}
