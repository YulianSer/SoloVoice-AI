namespace SoloVoice.Services;

public static partial class Loc
{
    private static readonly string[] CodesB = ["el", "bg", "hr", "sl", "lt", "lv", "et", "fi", "sv", "da", "mt", "ga", "ru"];

    private static void AddB(Dictionary<string, Dictionary<string, string>> map, string key, params string[] vals)
    {
        for (int i = 0; i < CodesB.Length && i < vals.Length; i++)
        {
            map[CodesB[i]][key] = vals[i];
        }
    }

    private static void RegisterGroupB(Dictionary<string, Dictionary<string, string>> m)
    {
        foreach (string c in CodesB) m[c] = new Dictionary<string, string>(200);

        AddB(m, "win_title",
            "SoloVoice AI — Απομόνωση φωνής", "SoloVoice AI — Изолиране на глас", "SoloVoice AI — Izolacija glasa", "SoloVoice AI — Izolacija glasu",
            "SoloVoice AI — Balso izoliavimas", "SoloVoice AI — Balss izolācija", "SoloVoice AI — Hääle isoleerimine", "SoloVoice AI — Ääneneristys",
            "SoloVoice AI — Röstisolering", "SoloVoice AI — Stemmeisolering", "SoloVoice AI — Iżolament tal-Vuċi", "SoloVoice AI — Aonrú Gutha",
            "SoloVoice AI — Изоляция голоса");

        AddB(m, "hdr_sub",
            "AI απομόνωση φωνής σε πραγματικό χρόνο", "AI изолиране на глас в реално време", "AI izolacija glasa u stvarnom vremenu", "AI izolacija glasu v realnem času",
            "DI balso izoliavimas realiuoju laiku", "MI balss izolācija reāllaikā", "Reaalajas AI hääle isoleerimine", "Reaaliaikainen tekoäly-ääneneristys",
            "AI-röstisolering i realtid", "AI-stemmeisolering i realtid", "Iżolament tal-vuċi AI f'ħin reali", "Aonrú gutha AI i bhfíor-am",
            "ИИ-изоляция голоса в реальном времени");

        AddB(m, "btn_settings",
            "⚙ Ρυθμίσεις", "⚙ Настройки", "⚙ Postavke", "⚙ Nastavitve", "⚙ Nustatymai", "⚙ Iestatījumi", "⚙ Seaded", "⚙ Asetukset",
            "⚙ Inställningar", "⚙ Indstillinger", "⚙ Settings", "⚙ Socruithe", "⚙ Настройки");

        AddB(m, "btn_tray",
            "▾ Δίσκος", "▾ В трея", "▾ U traku", "▾ V vrstico", "▾ Į dėklą", "▾ Joslā", "▾ Salve", "▾ Ilmoitusalue",
            "▾ Systemfält", "▾ Bakke", "▾ Tray", "▾ Tráidire", "▾ В трей");

        AddB(m, "btn_exit",
            "⏻ Έξοδος", "⏻ Изход", "⏻ Izlaz", "⏻ Izhod", "⏻ Išeiti", "⏻ Iziet", "⏻ Välju", "⏻ Poistu",
            "⏻ Avsluta", "⏻ Afslut", "⏻ Oħroġ", "⏻ Scoir", "⏻ Выход");

        AddB(m, "cpu_lbl", "CPU", "ЦП", "CPU", "CPE", "CPU", "CPU", "CPU", "Suoritin", "CPU", "CPU", "CPU", "LAP", "ЦП");
        AddB(m, "lat_lbl",
            "Καθυστέρηση", "Забавяне", "Latencija", "Zakasnitev", "Delsimas", "Aizture", "Viivitus", "Viive",
            "Latens", "Latens", "Latenza", "Moill", "Задержка");
        AddB(m, "ms_lbl", "ms", "мс", "ms", "ms", "ms", "ms", "ms", "ms", "ms", "ms", "ms", "ms", "мс");

        AddB(m, "ai_paused",
            "AI: Παύση", "AI: Пауза", "AI: Pauza", "AI: Pavza", "DI: Pauzė", "MI: Pauze", "AI: Pausil", "AI: Tauko",
            "AI: Pausad", "AI: Pause", "AI: Pawża", "AI: Sos", "ИИ: Пауза");

        AddB(m, "no_profile",
            "Χωρίς προφίλ", "Няма профил", "Nema profila", "Brez profila", "Nėra profilio", "Nav profila", "Profiil puudub", "Ei profiilia",
            "Ingen profil", "Ingen profil", "Ebda profil", "Gan próifíl", "Нет профиля");

        // Settings Modal
        AddB(m, "set_title",
            "⚙ Ρυθμίσεις εφαρμογής", "⚙ Настройки на приложението", "⚙ Postavke aplikacije", "⚙ Nastavitve aplikacije",
            "⚙ Programos nustatymai", "⚙ Lietotnes iestatījumi", "⚙ Rakenduse seaded", "⚙ Sovelluksen asetukset",
            "⚙ Programinställningar", "⚙ Programindstillinger", "⚙ Settings tal-Applikazzjoni", "⚙ Socruithe an Fheidhmchláir",
            "⚙ Настройки приложения");

        AddB(m, "set_lang_hdr",
            "🌐 Γλώσσα εφαρμογής", "🌐 Език на приложението", "🌐 Jezik aplikacije", "🌐 Jezik aplikacije",
            "🌐 Programos kalba", "🌐 Lietotnes valoda", "🌐 Rakenduse keel", "🌐 Sovelluksen kieli",
            "🌐 Programspråk", "🌐 Programsprog", "🌐 Lingwa tal-Applikazzjoni", "🌐 Teanga an Fheidhmchláir",
            "🌐 Язык приложения");

        AddB(m, "set_lang_desc",
            "Επιλέξτε τη γλώσσα διεπαφής — εφαρμόζεται αμέσως χωρίς επανεκκίνηση:",
            "Изберете език на интерфейса — прилага се веднага без рестартиране:",
            "Odaberite jezik sučelja — primjenjuje se odmah bez ponovnog pokretanja:",
            "Izberite jezik vmesnika — sprememba velja takoj brez ponovnega zagona:",
            "Pasirinkite sąsajos kalbą — pritaikoma iškart be paleidimo iš naujo:",
            "Izvēlieties saskarnes valodu — tiek lietota uzreiz bez pārstartēšanas:",
            "Valige liidese keel — rakendub kohe ilma taaskäivitamiseta:",
            "Valitse käyttöliittymän kieli — tulee voimaan heti ilman uudelleenkäynnistystä:",
            "Välj gränssnittsspråk — tillämpas direkt utan omstart:",
            "Vælg brugerfladesprog — anvendes straks uden genstart:",
            "Agħżel il-lingwa tal-interfaċċja — tinbidel mill-ewwel mingħajr restart:",
            "Roghnaigh teanga an chomhéadain — cuirtear i bhfeidhm láithreach í gan atosú:",
            "Выберите язык интерфейса — перевод применяется мгновенно без перезапуска:");

        AddB(m, "set_sys_hdr",
            "Ρυθμίσεις συστήματος", "Системни параметри", "Postavke sustava", "Sistemske nastavitve",
            "Sistemos parinktys", "Sistēmas iestatījumi", "Süsteemi eelistused", "Järjestelmäasetukset",
            "Systeminställningar", "Systemindstillinger", "Preferenzi tas-Sistema", "Sainroghanna Córais",
            "Системные параметры");

        AddB(m, "set_tray_chk",
            "Ελαχιστοποίηση στον δίσκο συστήματος κατά το κλείσιμο (✕)",
            "Минимизиране в системния трей при затваряне (✕)",
            "Minimiziraj u traku sustava pri zatvaranju (✕)",
            "Pomanjšaj v sistemsko vrstico ob zaprtju (✕)",
            "Sumažinti į sistemos dėklą uždarant langą (✕)",
            "Minimizēt sistēmas joslā, aizverot logu (✕)",
            "Minimeeri süsteemisalve sulgemisel (✕)",
            "Pienennä ilmoitusalueelle suljettaessa (✕)",
            "Minimera till systemfältet vid stängning (✕)",
            "Minimer til proceslinjen ved lukning (✕)",
            "Imminimizza fit-tray tas-sistema meta tagħlaq (✕)",
            "Íoslaghdaigh go dtí an tráidire córais agus tú ag dúnadh (✕)",
            "Сворачивать в область уведомлений при нажатии на крестик (✕)");

        AddB(m, "set_automic_chk",
            "Αυτόματη εναλλαγή μικροφώνου Windows σε εικονικό καλώδιο κατά την εκκίνηση",
            "Автоматично превключване на микрофона на Windows към виртуален при стартиране",
            "Automatski prebaci Windows mikrofon na virtualni kabel pri pokretanju",
            "Samodejno preklopi privzeti mikrofon Windows na navidezni kabel ob zagonu",
            "Automatiškai perjungti „Windows“ mikrofoną į virtualų kabelį paleidus",
            "Automātiski pārslēgt Windows mikrofonu uz virtuālo kabeli palaižot",
            "Lülita Windowsi vaikemikrofon käivitamisel automaatselt virtuaalkaablile",
            "Vaihda Windowsin oletusmikrofoni automaattisesti virtuaalikaapeliin käynnistettäessä",
            "Växla automatiskt Windows standardmikrofon till virtuell kabel vid start",
            "Skift automatisk Windows-standardmikrofon til virtuelt kabel ved start",
            "Aqleb awtomatikament il-mikrofonu ta' Windows għall-kejbil virtwali waqt li jkun mixgħul",
            "Athraigh micreafón réamhshocraithe Windows go cábla fíorúil go huathoibríoch",
            "Автоматически переключать микрофон Windows на виртуальный при запуске");

        AddB(m, "set_upd_hdr",
            "Ενημερώσεις προγράμματος", "Обновления на програмата", "Ažuriranja programa", "Posodobitve programa",
            "Programos atnaujinimai", "Programmas atjauninājumi", "Tarkvara uuendused", "Ohjelmistopäivitykset",
            "Programuppdateringar", "Programopdateringer", "Aġġornamenti tas-Software", "Nuashonruithe Bogearraí",
            "Обновления программы");

        AddB(m, "set_upd_btn",
            "Έλεγχος ενημερώσεων", "Провери за обновления", "Provjeri ažuriranja", "Preveri posodobitve",
            "Tikrinti atnaujinimus", "Pārbaudīt atjauninājumus", "Otsi uuendusi", "Tarkista päivitykset",
            "Sök efter uppdateringar", "Søg efter opdateringer", "Iċċekkja għal Aġġornamenti", "Seiceáil le haghaidh Nuashonruithe",
            "Проверить обновления");

        AddB(m, "set_upd_checking",
            "Έλεγχος για ενημερώσεις στο GitHub...", "Проверка за обновления в GitHub...", "Provjera ažuriranja na GitHubu...", "Preverjanje posodobitev na GitHubu...",
            "Tikrinami atnaujinimai „GitHub“...", "Pārbauda atjauninājumus GitHub...", "Uuenduste kontrollimine GitHubist...", "Tarkistetaan päivityksiä GitHubista...",
            "Söker efter uppdateringar på GitHub...", "Søger efter opdateringer på GitHub...", "Qed jiċċekkja GitHub għal aġġornamenti...", "Nuashonruithe á seiceáil ar GitHub...",
            "Проверка обновлений на GitHub...");

        AddB(m, "set_upd_latest",
            "Χρησιμοποιείτε την τελευταία έκδοση (v{0}).", "Използвате най-новата версия (v{0}).", "Koristite najnoviju verziju (v{0}).", "Uporabljate najnovejšo različico (v{0}).",
            "Naudojate naujausią versiją (v{0}).", "Jums ir jaunākā versija (v{0}).", "Kasutate uusimat versiooni (v{0}).", "Käytössäsi on uusin versio (v{0}).",
            "Du har den senaste versionen (v{0}).", "Du bruger den nyeste version (v{0}).", "Għandek l-aħħar verżjoni (v{0}).", "Tá an leagan is déanaí agat (v{0}).",
            "У вас установлена последняя версия (v{0}).");

        AddB(m, "set_upd_avail",
            "Νέα έκδοση διαθέσιμη: v{0}", "Налична е нова версия: v{0}", "Dostupna je nova verzija: v{0}", "Na voljo je nova različica: v{0}",
            "Galima nauja versija: v{0}", "Pieejama jauna versija: v{0}", "Saadaval on uus versioon: v{0}", "Uusi versio saatavilla: v{0}",
            "Ny version tillgänglig: v{0}", "Ny version tilgængelig: v{0}", "Verżjoni ġdida disponibbli: v{0}", "Leagan nua ar fáil: v{0}",
            "Доступна новая версия: v{0}");

        AddB(m, "set_upd_cur",
            "Τρέχουσα έκδοση: v{0}", "Текуща версия: v{0}", "Trenutna verzija: v{0}", "Trenutna različica: v{0}",
            "Dabartinė versija: v{0}", "Pašreizējā versija: v{0}", "Praegune versioon: v{0}", "Nykyinen versio: v{0}",
            "Aktuell version: v{0}", "Nuværende version: v{0}", "Verżjoni attwali: v{0}", "Leagan reatha: v{0}",
            "Текущая версия: v{0}");

        AddB(m, "set_autoupd_chk",
            "Αυτόματη ενημέρωση εφαρμογής κατά την εκκίνηση", "Автоматично обновяване при стартиране", "Automatski ažuriraj aplikaciju pri pokretanju", "Samodejno posodobi aplikacijo ob zagonu",
            "Automatiškai atnaujinti programą paleidžiant", "Automātiski atjaunināt lietotni palaižot", "Uuenda rakendust käivitamisel automaatselt", "Päivitä sovellus automaattisesti käynnistettäessä",
            "Uppdatera programmet automatiskt vid start", "Opdater automatisk programmet ved opstart", "Aġġorna l-applikazzjoni awtomatikament mal-ftuħ", "Nuashonraigh an feidhmchlár go huathoibríoch ag an tosú",
            "Автоматическое обновление при запуске приложения");

        AddB(m, "set_autoupd_desc",
            "Ενεργό: κατεβάζει και εγκαθιστά αυτόματα ενημερώσεις από το GitHub. Ανενεργό: ρωτά «Ενημέρωση τώρα» ή «Αργότερα».",
            "Включено: при стартиране програмата сама изтегля и инсталира обновления от GitHub. Изключено: пита „Обнови сега“ или „Обнови по-късно“.",
            "Uključeno: automatski preuzima i instalira ažuriranja s GitHuba pri pokretanju. Isključeno: pita „Ažuriraj sada” ili „Kasnije”.",
            "Vklopljeno: ob zagonu samodejno prenese in namesti posodobitve z GitHuba. Izklopljeno: vpraša »Posodobi zdaj« ali »Pozneje«.",
            "Įjungta: paleidus automatiškai atsiunčia ir įdiegia atnaujinimus iš „GitHub“. Išjungta: paklausia „Atnaujinti dabar“ ar „Vėliau“.",
            "Ieslēgts: palaižot automātiski lejupielādē un instalē GitHub atjauninājumus. Izslēgts: jautā “Atjaunināt tagad” vai “Vēlāk”.",
            "Sees: laadib ja installib käivitamisel GitHubi uuendused automaatselt. Väljas: küsib „Uuenda kohe” või „Hiljem”.",
            "Käytössä: lataa ja asentaa päivitykset GitHubista automaattisesti käynnistyessä. Pois: kysyy ”Päivitä nyt” tai ”Myöhemmin”.",
            "På: laddar ner och installerar GitHub-uppdateringar automatiskt vid start. Av: frågar ”Uppdatera nu” eller ”Senare”.",
            "Til: henter og installerer automatisk opdateringer fra GitHub ved start. Fra: spørger 'Opdater nu' eller 'Senere'.",
            "Mixgħul: iniżżel u jinstalla aġġornamenti minn GitHub awtomatikament. Mitfi: jistaqsi 'Aġġorna Issa' jew 'Aktar Tard'.",
            "Cumasaithe: íoslódálann agus suiteálann sé nuashonruithe GitHub go huathoibríoch. Díchumasaithe: fiafraíonn sé 'Nuashonraigh Anois' nó 'Níos Déanaí'.",
            "Включено: при запуске программа сама скачает и установит обновление с GitHub. Выключено: при запуске программа спросит «Обновить сейчас» или «Обновить позже».");

        AddB(m, "btn_done",
            "Τέλος", "Готово", "Gotovo", "Končano", "Atlikta", "Gatavs", "Valmis", "Valmis",
            "Klar", "Færdig", "Lest", "Déanta", "Готово");

        // Meters & Status
        AddB(m, "m_in",
            "Είσοδος μικροφώνου", "Входен сигнал от микрофона", "Ulazni signal mikrofona", "Vhodni signal mikrofona",
            "Mikrofono įvestis", "Mikrofona ieeja", "Mikrofoni sisend", "Mikrofonin tulo",
            "Mikrofoningång", "Mikrofonindgang", "Input tal-Mikrofonu", "Ionchur Micreafóin", "Входной сигнал микрофона");

        AddB(m, "m_sup",
            "Καταστολή θορύβου και ομιλίας παρασκηνίου", "Потиснат фонов шум и говор", "Potisnuta pozadinska buka i govor", "Zatrt šum in govor v ozadju",
            "Slopinamas fono triukšmas ir kalba", "Slāpētais fona troksnis un runa", "Summutatud taustamüra ja kõne", "Vaimennettu taustamelu ja puhe",
            "Dämpat bakgrundsljud och tal", "Dæmpet baggrundsstøj og tale", "Storbju u Diskors fl-Isfond Imrażżna", "Torann & Caint Chúlra faoi Chois",
            "Подавляемый фоновый шум и речь");

        AddB(m, "m_out",
            "Επεξεργασμένη έξοδος (Καθαρή φωνή)", "Изходен сигнал (изчистен глас)", "Obrađeni izlaz (čist glas)", "Obdelan izhod (čist glas)",
            "Apdorota išvestis (švarus balsas)", "Apstrādāta izeja (tīra balss)", "Töödeldud väljund (puhas hääl)", "Käsitelty lähtö (puhdas ääni)",
            "Bearbetad utgång (ren röst)", "Behandlet udgang (ren stemme)", "Output Ipproċessat (Vuċi Nadifa)", "Aschur Próiseáilte (Guth Glan)",
            "Выходной сигнал (очищенный голос)");

        AddB(m, "sup_active",
            "Καταστολή: -{0:F0} dB (βάση {1:F0} dB)", "Потиснато: -{0:F0} dB (фон {1:F0} dB)", "Potisnuto: -{0:F0} dB (pozadina {1:F0} dB)", "Zatrto: -{0:F0} dB (ozadje {1:F0} dB)",
            "Slopinama: -{0:F0} dB (fonas {1:F0} dB)", "Slāpēts: -{0:F0} dB (fons {1:F0} dB)", "Summutatud: -{0:F0} dB (taust {1:F0} dB)", "Vaimennettu: -{0:F0} dB (tausta {1:F0} dB)",
            "Dämpat: -{0:F0} dB (golv {1:F0} dB)", "Dæmpet: -{0:F0} dB (baggrund {1:F0} dB)", "Imrażżan: -{0:F0} dB (sfond {1:F0} dB)", "Faoi chois: -{0:F0} dB (bonn {1:F0} dB)",
            "Подавлено: -{0:F0} дБ (фон {1:F0} дБ)");

        AddB(m, "sup_amb",
            "Περιβάλλον: {0:F0} dB", "Фон: {0:F0} dB", "Pozadina: {0:F0} dB", "Ozadje: {0:F0} dB",
            "Aplinka: {0:F0} dB", " Vide: {0:F0} dB", "Taust: {0:F0} dB", "Tausta: {0:F0} dB",
            "Omgivning: {0:F0} dB", "Omgivelser: {0:F0} dB", "Ambjent: {0:F0} dB", "Timpeallacht: {0:F0} dB", "Фон: {0:F0} дБ");

        AddB(m, "sup_clean",
            "Ήσυχο περιβάλλον", "Няма фонов шум", "Tiha pozadina", "Tiho ozadje",
            "Tylus fonas", "Kluss fons", "Vaikne taust", "Hiljainen tausta",
            "Tyst bakgrund", "Stille baggrund", "Sfond kwiet", "Cúlra ciúin", "Фоновый шум отсутствует");

        AddB(m, "st_paused",
            "Το φιλτράρισμα σε παύση", "Филтрирането е на пауза", "Filtriranje pauzirano", "Filtriranje začasno ustavljeno",
            "Filtravimas pristabdytas", "Filtrēšana apturēta", "Filtreerimine peatatud", "Suodatus keskeytetty",
            "Filtrering pausad", "Filtrering sat på pause", "Filtrazzjoni waqfet", "Scagadh ar sos", "Фильтрация приостановлена");

        AddB(m, "st_need_enr",
            "Ηχογραφήστε δείγμα φωνής για ενεργοποίηση AI", "Запишете гласов образец за AI изолация", "Snimite uzorak glasa za AI izolaciju", "Posnemite vzorec glasu za vklop AI izolacije",
            "Įrašykite balso pavyzdį DI izoliacijai įjungti", "Ierakstiet balss paraugu MI izolācijai", "Salvesta häälenäidis AI-isolatsiooni lubamiseks", "Tallenna ääninäyte tekoälyeristyksen käyttöön",
            "Spela in ett röstprov för att aktivera AI-isolering", "Optag en stemmeprøve for at aktivere AI-isolering", "Irrekordja kampjun tal-vuċi biex tattiva l-AI", "Taifead sampla gutha chun aonrú AI a chumasú",
            "Запишите образец голоса для запуска ИИ-изоляции");

        AddB(m, "st_speaking",
            "Ανιχνεύθηκε φωνή — καθαρή μετάδοση", "Предаване на вашия глас", "Glas prepoznat — čist prijenos", "Zaznan glas — čist prenos",
            "Aptiktas balsas — švarus perdavimas", "Balss uztverta — tīra pārraide", "Hääl tuvastatud — puhas edastus", "Puhe havaittu — puhdas lähetys",
            "Röst identifierad — ren överföring", "Stemme registreret — ren transmission", "Vuċi misjuba — trażmissjoni ċara", "Guth braite — tarchur glan",
            "Передача вашего голоса");

        AddB(m, "st_suppressed",
            "Καταστολή ομιλίας και θορύβου παρασκηνίου", "Фоновият говор и шум са потиснати", "Pozadinski govor i buka potisnuti", "Govor in hrup v ozadju zatrta",
            "Fono kalba ir triukšmas nuslopinti", "Fona runa un troksnis slāpēts", "Taustakõne ja müra summutatud", "Taustapuhe ja melu vaimennettu",
            "Bakgrundstal och brus dämpat", "Baggrundstale og støj dæmpet", "Diskors u storbju fl-isfond imrażżna", "Caint agus torann cúlra faoi chois",
            "Фоновая речь и шум подавлены");

        AddB(m, "st_standby",
            "Αναμονή — καθαρή ροή ήχου", "Изчакване на говор", "Pripravnost — čist audiopotok", "Pripravljenost — čist zvočni tok",
            "Budėjimas — švarus garso srautas", "Gaidīšana — tīra audio plūsma", "Ootel — puhas helivoog", "Valmiustila — puhdas äänivirta",
            "Vänteläge — ren ljudström", "Standby — ren lydstrøm", "Standby — nixxiegħa tal-awdjo nadifa", "Fuireachas — sruth fuaime glan",
            "Ожидание речи");

        AddB(m, "pwr_on_title",
            "ΑΠΟΜΟΝΩΣΗ ΦΩΝΗΣ ΕΝΕΡΓΗ", "ИЗОЛАЦИЯТА НА ГЛАС Е АКТИВНА", "IZOLACIJA GLASA AKTIVNA", "IZOLACIJA GLASU AKTIVNA",
            "BALSO IZOLIAVIMAS AKTYVUS", "BALSS IZOLĀCIJA AKTĪVA", "HÄÄLE ISOLEERIMINE AKTIIVNE", "ÄÄNENERISTYS KÄYTÖSSÄ",
            "RÖSTISOLERING AKTIV", "STEMMEISOLERING AKTIV", "IŻOLAMENT TAL-VUĊI ATTIV", "AONRÚ GUTHA GNÍOMHACH",
            "ИЗОЛЯЦИЯ ГОЛОСА АКТИВНА");

        AddB(m, "pwr_on_sub",
            "Ενεργή απομόνωση φωνής-στόχου", "Активно отделяне на целевия глас", "Uključena izolacija ciljnog glasa", "Vklopljena izolacija ciljnega glasu",
            "Tikslinio balso izoliavimas įjungtas", "Mērķa balss izolācija ieslēgta", "Sihthääle isoleerimine lubatud", "Kohdeäänen eristys käytössä",
            "Målröstisolering aktiverad", "Målstemmeisolering aktiveret", "Iżolament tal-kelliem fil-mira mixgħul", "Aonrú an chainteora sprice cumasaithe",
            "Активно выделение целевого голоса");

        AddB(m, "pwr_need_prof",
            "Δημιουργήστε προφίλ φωνής αριστερά", "Създайте гласов профил вляво", "Izradite glasovni profil lijevo", "Ustvarite glasovni profil na levi",
            "Kairėje sukurkite balso profilį", "Izveidojiet balss profilu kreisajā pusē", "Looge vasakul hääleprofiil", "Luo ääniprofiili vasemmalla",
            "Skapa en röstprofil till vänster", "Opret en stemmeprofil til venstre", "Oħloq profil tal-vuċi fuq ix-xellug", "Cruthaigh próifíl gutha ar chlé",
            "Создайте голосовой профиль слева");

        AddB(m, "pwr_off_title",
            "ΕΠΕΞΕΡΓΑΣΙΑ ΣΕ ΠΑΥΣΗ", "ОБРАБОТКАТА Е НА ПАУЗА", "OBRADA PAUZIRANA", "OBDELAVA USTAVLJENA",
            "APDOROJIMAS PRISTABDYTAS", "APSTRĀDE APTURĒTA", "TÖÖTLEMINE PEATATUD", "KÄSITTELY KESKEYTETTY",
            "BEARBETNING PAUSAD", "BEHANDLING PÅ PAUSE", "IPPROĊESSAR WAQAF", "PRÓISEÁIL AR SOS",
            "ОБРАБОТКА ПРИОСТАНОВЛЕНА");

        AddB(m, "pwr_off_sub",
            "Ο ήχος μικροφώνου περνά χωρίς φίλτρο", "Сигналът от микрофона преминава директно", "Zvuk mikrofona prolazi bez filtriranja", "Zvok mikrofona prehaja brez filtriranja",
            "Mikrofono garsas perduodamas be filtro", "Mikrofona skaņa tiek padota bez filtra", "Mikrofoni heli liigub ilma filtrita", "Mikrofonin ääni kulkee suodattamatta",
            "Mikrofonljudet passerar ofiltrerat", "Mikrofonlyden sendes ufiltreret igennem", "L-awdjo tal-mikrofonu jgħaddi bla filtru", "Téann fuaim an mhicreafóin tríd gan scagadh",
            "Сигнал микрофона передаётся напрямую");

        // Tabs
        AddB(m, "tab_iso",
            "🧠 Απομόνωση φωνής", "🧠 Изолиране на глас", "🧠 Izolacija glasa", "🧠 Izolacija glasu",
            "🧠 Balso izoliavimas", "🧠 Balss izolācija", "🧠 Hääle isoleerimine", "🧠 Ääneneristys",
            "🧠 Röstisolering", "🧠 Stemmeisolering", "🧠 Iżolament tal-Vuċi", "🧠 Aonrú Gutha", "🧠 Изоляция голоса");

        AddB(m, "tab_vc",
            "🎭 Μετατροπέας φωνής", "🎭 Гласов модулатор", "🎭 Modulator glasa", "🎭 Spreminjevalnik glasu",
            "🎭 Balso keitiklis", "🎭 Balss mainītājs", "🎭 Häälemuundur", "🎭 Äänenmuunnin",
            "🎭 Röstförvrängare", "🎭 Stemmeændrer", "🎭 Tibdil tal-Vuċi", "🎭 Aistritheoir Gutha", "🎭 Модулятор голоса");

        AddB(m, "pill_on", "ΕΝΕΡΓΟ", "ВКЛ", "UKLJ", "VKLOPLJENO", "ĮJ.", "IESL.", "SEES", "PÄÄLLÄ", "PÅ", "TIL", "ON", "AR SIÚL", "ВКЛ");

        // Audio Devices Card
        AddB(m, "dev_title",
            "Συσκευές ήχου", "Аудиоустройства", "Audiouređaji", "Zvočne naprave",
            "Garso įrenginiai", "Audio ierīces", "Heliseadmed", "Äänilaitteet",
            "Ljudenheter", "Lydenheder", "Apparat tal-Awdjo", "Gléasanna Fuaime", "Аудиоустройства");

        AddB(m, "btn_refresh",
            "↻ Ανανέωση", "↻ Обнови", "↻ Osvježi", "↻ Osveži", "↻ Atnaujinti", "↻ Atsvaidzināt", "↻ Värskenda", "↻ Päivitä",
            "↻ Uppdatera", "↻ Opdater", "↻ Aġġorna", "↻ Athnuaigh", "↻ Обновить");

        AddB(m, "dev_in",
            "Συσκευή εισόδου (Μικρόφωνο):", "Входно устройство (микрофон):", "Ulazni uređaj (mikrofon):", "Vhodna naprava (mikrofon):",
            "Įvesties įrenginys (mikrofonas):", "Ievades ierīce (mikrofons):", "Sisendseade (mikrofon):", "Tulolaite (mikrofoni):",
            "Inmatningsenhet (mikrofon):", "Inputenhed (mikrofon):", "Apparat tad-Dħul (Mikrofonu):", "Gléas Ionchuir (Micreafón):",
            "Входное устройство (микрофон):");

        AddB(m, "dev_out",
            "Εικονική έξοδος ήχου:", "Виртуален аудиоизход:", "Virtualni audioizlaz:", "Navidezni zvočni izhod:",
            "Virtuali garso išvestis:", "Virtuālā audio izeja:", "Virtuaalne heliväljund:", "Virtuaalinen äänilähtö:",
            "Virtuell ljudutgång:", "Virtuel lydudgang:", "Output tal-Awdjo Virtwali:", "Aschur Fuaime Fíorúil:",
            "Виртуальный аудиовыход:");

        AddB(m, "def_tag",
            "Προεπιλογή", "По подразбиране", "Zadano", "Privzeto", "Numatytasis", "Noklusējuma", "Vaikimisi", "Oletus",
            "Standard", "Standard", "Default", "Réamhshocrú", "По умолчанию");

        AddB(m, "spk_tag",
            "Ηχεία/Ακουστικά", "Високоговорители/Слушалки", "Zvučnici/Slušalice", "Zvočniki/Slušalke",
            "Garsiakalbiai/Ausinės", "Skaļruņi/Austiņas", "Kõlarid/Kõrvaklapid", "Kaiuttimet/Kuulokkeet",
            "Högtalare/Hörlurar", "Højttalere/Hovedtelefoner", "Spikers/Headphones", "Callairí/Cluasáin", "Динамики/Наушники");

        AddB(m, "test_mode_opt",
            "— Μόνο λειτουργία δοκιμής (χωρίς εικονικό καλώδιο) —",
            "— Режим на тестване (без виртуален кабел) —",
            "— Samo testni način (bez virtualnog kabela) —",
            "— Samo testni način (brez navideznega kabla) —",
            "— Tik testavimo režimas (be virtualaus kabelio) —",
            "— Tikai testa režīms (bez virtuālā kabeļa) —",
            "— Ainult testrežiim (virtuaalkaablita) —",
            "— Vain testitila (ei virtuaalikaapelia) —",
            "— Endast testläge (ingen virtuell kabel vald) —",
            "— Kun testtilstand (intet virtuelt kabel valgt) —",
            "— Modalità tat-Test Biss (ebda kejbil virtwali) —",
            "— Mód Tástála Amháin (gan cábla fíorúil) —",
            "— Режим тестирования (без виртуального кабеля) —");

        AddB(m, "cbl_ok",
            "Εικονικό καλώδιο ενεργό. Επιλέξτε μικρόφωνο «Προεπιλογή» ή «CABLE Output» στις εφαρμογές.",
            "Виртуалният кабел е активен. В приложенията задайте микрофон „По подразбиране“ или „CABLE Output“.",
            "Virtualni kabel aktivan. U aplikacijama postavite mikrofon na „Zadano” ili „CABLE Output”.",
            "Navidezni kabel je aktiven. V aplikacijah nastavite mikrofon na »Privzeto« ali »CABLE Output«.",
            "Virtualus kabelis aktyvus. Programose nustatykite mikrofoną „Numatytasis“ arba „CABLE Output“.",
            "Virtuālais kabelis aktīvs. Lietotnēs iestatiet mikrofonu “Noklusējuma” vai “CABLE Output”.",
            "Virtuaalkaabel aktiivne. Valige rakendustes mikrofoniks „Vaikimisi” või „CABLE Output”.",
            "Virtuaalikaapeli käytössä. Aseta sovellusten mikrofoniksi ”Oletus” tai ”CABLE Output”.",
            "Virtuell kabel aktiv. Ställ in mikrofonen i appar på ”Standard” eller ”CABLE Output”.",
            "Virtuelt kabel aktivt. Indstil mikrofon i apps til 'Standard' eller 'CABLE Output'.",
            "Kejbil virtwali attiv. Issettja l-mikrofonu fuq 'Default' jew 'CABLE Output'.",
            "Cábla fíorúil gníomhach. Socraigh micreafón d'fheidhmchláir ar 'Réamhshocrú' nó 'CABLE Output'.",
            "Виртуальный кабель подключён. В приложениях используйте микрофон «По умолчанию» или «CABLE Output».");

        AddB(m, "cbl_guide", "Οδηγός", "Инструкция", "Upute", "Navodila", "Instrukcija", "Pamācība", "Juhend", "Ohje", "Guide", "Vejledning", "Gwida", "Treoir", "Инструкция");

        AddB(m, "cbl_spk_warn",
            "Επιλέχθηκαν κανονικά ηχεία. Επιλέξτε «CABLE Input» για φωνητική συνομιλία.",
            "Избрани са обикновени високоговорители. Изберете „CABLE Input“ за гласов чат.",
            "Odabrani su obični zvučnici. Odaberite „CABLE Input” za glasovni chat.",
            "Izbrani so običajni zvočniki. Za glasovni klepet izberite »CABLE Input«.",
            "Pasirinkti įprasti garsiakalbiai. Balso pokalbiams pasirinkite „CABLE Input“.",
            "Izvēlēti parastie skaļruņi. Balss tērzēšanai izvēlieties “CABLE Input”.",
            "Valitud on tavalised kõlarid. Häälvestluseks valige „CABLE Input”.",
            "Tavalliset kaiuttimet valittu. Valitse ”CABLE Input” puhekeskusteluja varten.",
            "Vanliga högtalare valda. Välj ”CABLE Input” för röstchatt.",
            "Standardhøjttalere valgt. Vælg 'CABLE Input' til stemmechat.",
            "Spikers standard magħżula. Agħżel 'CABLE Input' għall-voice chat.",
            "Gnáthchallairí roghnaithe. Roghnaigh 'CABLE Input' le haghaidh comhrá gutha.",
            "Выбрано обычное устройство вывода. Для передачи звука в чаты выберите «CABLE Input».");

        AddB(m, "cbl_setup", "Ρύθμιση", "Настрой", "Postavi", "Nastavi", "Nustatyti", "Iestatīt", "Seadista", "Määritä", "Konfigurera", "Opsæt", "Issettja", "Cumraigh", "Настроить");

        AddB(m, "cbl_pick_warn",
            "Επιλέξτε «CABLE Input» παραπάνω για ενεργοποίηση του εικονικού μικροφώνου.",
            "Изберете „CABLE Input“ по-горе, за да активирате виртуалния микрофон.",
            "Odaberite „CABLE Input” iznad za uključivanje virtualnog mikrofona.",
            "Zgoraj izberite »CABLE Input« za vklop navideznega mikrofona.",
            "Aukščiau pasirinkite „CABLE Input“, kad įjungtumėte virtualų mikrofoną.",
            "Augstāk izvēlieties “CABLE Input”, lai ieslēgtu virtuālo mikrofonu.",
            "Valige ülal „CABLE Input”, et lubada virtuaalne mikrofon.",
            "Valitse ylhäältä ”CABLE Input” ottaaksesi virtuaalimikrofonin käyttöön.",
            "Välj ”CABLE Input” ovan för att aktivera virtuell mikrofon.",
            "Vælg 'CABLE Input' ovenfor for at aktivere den virtuelle mikrofon.",
            "Agħżel 'CABLE Input' hawn fuq biex tattiva l-mikrofonu virtwali.",
            "Roghnaigh 'CABLE Input' thuas chun an micreafón fíorúil a chumasú.",
            "Выберите «CABLE Input» в списке выше для активации виртуального микрофона.");

        AddB(m, "cbl_help", "Βοήθεια", "Помощ", "Pomoć", "Pomoč", "Pagalba", "Palīdzība", "Abi", "Ohje", "Hjälp", "Hjælp", "Għajnuna", "Cabhair", "Помощь");

        AddB(m, "cbl_missing",
            "Δεν βρέθηκε εικονικό καλώδιο ήχου. Πατήστε «Ρύθμιση» για αυτόματη εγκατάσταση.",
            "Виртуалният аудиокабел не е намерен. Натиснете „Настрой“ за автоматична инсталация.",
            "Virtualni audiokabel nije pronađen. Kliknite „Postavi” za automatsku instalaciju.",
            "Navidezni zvočni kabel ni najden. Kliknite »Nastavi« za samodejno namestitev.",
            "Virtualus garso kabelis nerastas. Spustelėkite „Nustatyti“ automatiniam įdiegimui.",
            "Virtuālais audio kabelis nav atrasts. Spiediet “Iestatīt” automātiskai instalēšanai.",
            "Virtuaalset helikaablit ei leitud. Automaatseks installimiseks klõpsake „Seadista”.",
            "Virtuaalikaapelia ei löytynyt. Asenna automaattisesti napsauttamalla ”Määritä”.",
            "Virtuell ljudkabel hittades inte. Klicka på ”Konfigurera” för automatisk installation.",
            "Virtuelt lydkabel ikke fundet. Klik på 'Opsæt' for automatisk installation.",
            "Kejbil tal-awdjo virtwali ma nstabx. Ikklikkja 'Issettja' għal installazzjoni awtomatika.",
            "Níor aimsíodh cábla fuaime fíorúil. Cliceáil 'Cumraigh' le haghaidh suiteála uathoibríche.",
            "Виртуальный аудиокабель не обнаружен. Нажмите «Настроить» для автоматической установки.");

        AddB(m, "err_no_mic",
            "Δεν βρέθηκε μικρόφωνο. Συνδέστε μικρόφωνο και πατήστε «Ανανέωση».",
            "Микрофонът не е намерен. Свържете микрофон и натиснете „Обнови“.",
            "Mikrofon nije pronađen. Priključite mikrofon i kliknite „Osvježi”.",
            "Mikrofon ni najden. Priključite mikrofon in kliknite »Osveži«.",
            "Mikrofonas nerastas. Prijunkite mikrofoną ir spustelėkite „Atnaujinti“.",
            "Mikrofons nav atrasts. Pievienojiet mikrofonu un spiediet “Atsvaidzināt”.",
            "Mikrofoni ei leitud. Ühendage mikrofon ja klõpsake „Värskenda”.",
            "Mikrofonia ei löytynyt. Liitä mikrofoni ja napsauta ”Päivitä”.",
            "Ingen mikrofon hittades. Anslut en mikrofon och klicka på ”Uppdatera”.",
            "Ingen mikrofon fundet. Tilslut en mikrofon og klik på 'Opdater'.",
            "Mikrofonu ma nstabx. Qabbad mikrofonu u kklikkja 'Aġġorna'.",
            "Níor aimsíodh micreafón. Ceangail micreafón agus cliceáil 'Athnuaigh'.",
            "Микрофон не найден. Подключите микрофон и нажмите «Обновить».");

        AddB(m, "err_open_mic",
            "Δεν ήταν δυνατό το άνοιγμα του επιλεγμένου μικροφώνου.",
            "Избраният микрофон не можа да бъде отворен.",
            "Nije moguće otvoriti odabrani mikrofon.",
            "Izbranega mikrofona ni bilo mogoče odpreti.",
            "Nepavyko atidaryti pasirinkto mikrofono.",
            "Neizdevās atvērt izvēlēto mikrofonu.",
            "Valitud mikrofoni avamine ebaõnnestus.",
            "Valittua mikrofonia ei voitu avata.",
            "Det gick inte att öppna den valda mikrofonen.",
            "Den valgte mikrofon kunne ikke åbnes.",
            "Ma setax jinfetaħ il-mikrofonu magħżul.",
            "Níorbh fhéidir an micreafón roghnaithe a oscailt.",
            "Не удалось открыть выбранный микрофон.");

        // Voice Profile & Enrollment
        AddB(m, "prof_title",
            "Προφίλ φωνής", "Гласов профил", "Glasovni profil", "Glasovni profil",
            "Balso profilis", "Balss profils", "Hääleprofiil", "Ääniprofiili",
            "Röstprofil", "Stemmeprofil", "Profil tal-Vuċi", "Próifíl Gutha", "Голосовой профиль");

        AddB(m, "btn_reset",
            "Επαναφορά", "Нулирай", "Poništi", "Ponastavi", "Atstatyti", "Atiestatīt", "Lähtesta", "Nollaa",
            "Återställ", "Nulstil", "Irrisettja", "Athshocraigh", "Сбросить");

        AddB(m, "prof_active",
            "✅ Προφίλ φωνής ενεργό. Το AI απομονώνει τη φωνή σας από ομιλίες και θόρυβο.",
            "✅ Гласовият профил е активен. Невронната мрежа отделя вашия глас от околния шум.",
            "✅ Glasovni profil aktivan. AI izdvaja vaš glas od pozadinskog govora i buke.",
            "✅ Glasovni profil aktiven. AI ločuje vaš glas od govora in hrupa v ozadju.",
            "✅ Balso profilis aktyvus. DI išskiria jūsų balsą iš aplinkinių kalbų ir triukšmo.",
            "✅ Balss profils aktīvs. MI atdala jūsu balsi no fona sarunām un trokšņa.",
            "✅ Hääleprofiil aktiivne. AI eraldab teie hääle taustakõnest ja mürast.",
            "✅ Ääniprofiili käytössä. Tekoäly eristää äänesi taustapuheesta ja hälystä.",
            "✅ Röstprofil aktiv. AI isolerar din röst från bakgrundstal och brus.",
            "✅ Stemmeprofil aktiv. AI isolerer din stemme fra baggrundssnak og støj.",
            "✅ Profil tal-vuċi attiv. L-AI qed tiżola leħnek mill-istorbju ta' madwarek.",
            "✅ Próifíl gutha gníomhach. Tá AI ag aonrú do ghutha ó chaint agus ó thorann cúlra.",
            "✅ Голосовой профиль активен. Нейросеть выделяет ваш голос и отсекает постороннюю речь на фоне.");

        AddB(m, "btn_upd_sample",
            "🎙 Ενημέρωση δείγματος φωνής (12s)", "🎙 Обнови гласовия образец (12 сек)", "🎙 Ažuriraj uzorak glasa (12 s)", "🎙 Posodobi vzorec glasu (12 s)",
            "🎙 Atnaujinti balso pavyzdį (12 s)", "🎙 Atjaunināt balss paraugu (12 s)", "🎙 Uuenda häälenäidist (12 s)", "🎙 Päivitä ääninäyte (12 s)",
            "🎙 Uppdatera röstprov (12 s)", "🎙 Opdater stemmeprøve (12 s)", "🎙 Aġġorna l-Kampjun tal-Vuċi (12s)", "🎙 Nuashonraigh Sampla Gutha (12s)",
            "🎙 Обновить образец голоса (12 сек)");

        AddB(m, "prof_empty",
            "Ηχογραφήστε δείγμα 12 δευτερολέπτων της φωνής σας ώστε το μοντέλο AI να ξεχωρίζει τη χροιά σας από ομιλίες και θόρυβο.",
            "Запишете кратък образец на гласа си (12 сек), за да може невронната мрежа да отделя вашия тембър от околните разговори и шум.",
            "Snimite uzorak svog glasa od 12 sekundi kako bi AI model mogao izdvojiti vaš glas od okolnog govora i buke.",
            "Posnemite 12-sekundni vzorec svojega glasu, da bo model AI ločil vaš glas od okoliškega govora in šuma.",
            "Įrašykite 12 sekundžių savo balso pavyzdį, kad DI modelis atskirtų jūsų balso tembrą nuo aplinkinių pokalbių ir triukšmo.",
            "Ierakstiet 12 sekunžu savas balss paraugu, lai MI modelis varētu atdalīt jūsu balsi no apkārtējām sarunām un trokšņa.",
            "Salvestage 12-sekundiline häälenäidis, et AI-mudel saaks eraldada teie hääle ümbritsevast kõnest ja mürast.",
            "Tallenna 12 sekunnin näyte äänestäsi, jotta tekoälymalli pystyy erottamaan äänesi ympäröivästä puheesta ja melusta.",
            "Spela in ett 12-sekunders röstprov så att AI-modellen kan isolera din röst från omgivande samtal och brus.",
            "Optag en 12-sekunders prøve af din stemme, så AI-modellen kan isolere din stemme fra omgivende tale og støj.",
            "Irrekordja kampjun ta' 12-il sekonda tal-vuċi tiegħek biex il-mudell AI jifred leħnek mill-istorbju ta' madwarek.",
            "Taifead sampla 12 soicind de do ghuth ionas gur féidir leis an tsamhail AI do ghuth a scaradh ó chaint agus ó thorann.",
            "Запишите короткий образец своего голоса (12 секунд), чтобы нейросеть выделяла именно ваш тембр среди окружающих разговоров и шума.");

        AddB(m, "btn_rec_sample",
            "🎙 Ηχογράφηση δείγματος (12s)", "🎙 Запиши гласов образец (12 сек)", "🎙 Snimi uzorak glasa (12 s)", "🎙 Posnemi vzorec glasu (12 s)",
            "🎙 Įrašyti balso pavyzdį (12 s)", "🎙 Ierakstīt balss paraugu (12 s)", "🎙 Salvesta häälenäidis (12 s)", "🎙 Tallenna ääninäyte (12 s)",
            "🎙 Spela in röstprov (12 s)", "🎙 Optag stemmeprøve (12 s)", "🎙 Irrekordja Kampjun tal-Vuċi (12s)", "🎙 Taifead Sampla Gutha (12s)",
            "🎙 Записать образец голоса (12 сек)");

        AddB(m, "enr_modal_title",
            "🎙 Δημιουργία προφίλ φωνής (12 δευτ.)", "🎙 Създаване на гласов профил (12 сек)", "🎙 Izrada glasovnog profila (12 s)", "🎙 Ustvarjanje glasovnega profila (12 s)",
            "🎙 Balso profilio kūrimas (12 sek.)", "🎙 Balss profila izveide (12 sek.)", "🎙 Hääleprofiili loomine (12 sekundit)", "🎙 Ääniprofiilin luonti (12 sekuntia)",
            "🎙 Skapa röstprofil (12 sekunder)", "🎙 Opret stemmeprofil (12 sekunder)", "🎙 Oħloq Profil tal-Vuċi (12-il sekonda)", "🎙 Cruthaigh Próifíl Gutha (12 soicind)",
            "🎙 Создание голосового профиля (12 сек)");

        AddB(m, "enr_modal_inst",
            "Μιλήστε φυσικά στο μικρόφωνο σε ήσυχο χώρο. Μπορείτε να μιλήσετε ελεύθερα ή να διαβάσετε το παρακάτω κείμενο:",
            "Говорете нормално в микрофона в тиха стая. Можете да говорите свободно със свои думи или да прочетете примерния текст по-долу:",
            "Govorite prirodno u mikrofon u tihoj prostoriji. Možete govoriti svojim riječima ili pročitati tekst u nastavku:",
            "Govorite naravno v mikrofon v tihem prostoru. Govorite lahko prosto ali preberete spodnje besedilo:",
            "Kalbekite į mikrofoną įprastu balsu tylioje patalpoje. Galite kalbėti savais žodžiais arba perskaityti tekstą žemiau:",
            "Runājiet mikrofonā dabiskā balsī klusā telpā. Varat runāt brīvi saviem vārdiem vai nolasīt zemāk esošo tekstu:",
            "Rääkige vaikses ruumis loomuliku häälega mikrofoni. Võite rääkida vabalt või lugeda allolevat näidisteksti:",
            "Puhu luonnollisesti mikrofoniin hiljaisessa huoneessa. Voit puhua omin sanoin tai lukea alla olevan esimerkkitekstin:",
            "Tala naturligt i mikrofonen i ett tyst rum. Du kan prata fritt med egna ord eller läsa exempeltexten nedan:",
            "Tal naturligt ind i mikrofonen i et stille rum. Du kan tale frit med dine egne ord eller læse teksten nedenfor:",
            "Tkellem b'mod naturali fil-mikrofonu f'kamra kwieta. Tista' titkellem fi kliemek jew taqra t-test hawn taħt:",
            "Labhair go nádúrtha isteach sa mhicreafón i seomra ciúin. Is féidir leat labhairt leat féin nó an téacs thíos a léamh:",
            "Говорите в микрофон своим обычным голосом в тихой обстановке. Вы можете свободно рассказать о своих делах своими словами или прочитать текст ниже:");

        AddB(m, "enr_sample_text",
            "«Γεια σε όλους, αυτή τη στιγμή δοκιμάζω την ποιότητα ήχου του μικροφώνου μου. Όλα λειτουργούν άψογα σήμερα, σκοπεύω να ολοκληρώσω τις δουλειές μου, να μιλήσω με φίλους και να ξεκουραστώ το βράδυ. Ελπίζω η φωνή μου να ακούγεται καθαρά και χωρίς θόρυβο στο παρασκήνιο.»",
            "„Здравейте на всички, в момента тествам качеството на звука на моя микрофон. Днес всичко работи отлично, планирам да приключа със задачите си, да се чуя с приятели и да си почина довечера. Надявам се гласът ми да се чува ясно и без фонов шум.“",
            "„Pozdrav svima, upravo testiram kvalitetu zvuka svog mikrofona. Danas sve radi odlično, planiram završiti dnevne obveze, čuti se s prijateljima i odmoriti se navečer. Nadam se da se moj glas čuje čisto, ujednačeno i bez pozadinske buke.”",
            "»Pozdravljeni vsi, pravkar preizkušam kakovost zvoka svojega mikrofona. Danes vse deluje odlično, načrtujem dokončanje opravil, pogovor s prijatelji in večerni počitek. Upam, da se moj glas sliši čisto, enakomerno in brez hrupa v ozadju.«",
            "„Sveiki visi, šiuo metu tikrinu savo mikrofono garso kokybę. Šiandien viskas veikia puikiai, planuoju užbaigti dienos darbus, pasikalbėti su draugais ir vakare pailsėti. Tikiuosi, kad mano balsas girdimas aiškiai, tolygiai ir be jokio pašalinio triukšmo.“",
            "“Sveiki visiem, šobrīd pārbaudu sava mikrofona skaņas kvalitāti. Šodien viss darbojas lieliski, plānoju pabeigt ikdienas darbus, sazvanīties ar draugiem un vakarā nedaudz atpūsties. Ceru, ka mana balss skan skaidri, vienmērīgi un bez fona trokšņiem.”",
            "„Tere kõigile, testin praegu oma mikrofoni helikvaliteeti. Täna töötab kõik suurepäraselt, plaanin lõpetada pooleliolevad toimetused, helistada sõpradele ja õhtul puhata. Loodetavasti kostab mu hääl selgelt, ühtlaselt ja ilma taustamürata.”",
            "”Hei kaikille, testaan juuri nyt mikrofonini äänenlaatua. Tänään kaikki toimii hienosti, aion hoitaa päivän askareet loppuun, jutella ystävien kanssa ja rentoutua illalla. Toivottavasti ääneni kuuluu selkeästi, tasaisesti ja ilman taustamelua.”",
            "”Hej allihopa, jag testar ljudkvaliteten på min mikrofon just nu. Allt fungerar väldigt bra idag, jag planerar att bli klar med mina uppgifter, ringa några vänner och koppla av ikväll. Förhoppningsvis hörs min röst klart och tydligt utan bakgrundsbrus.”",
            "»Hej alle sammen, jeg tester lydkvaliteten på min mikrofon lige nu. Alt fungerer fint i dag, og jeg regner med at gøre mine opgaver færdige, tale med venner og slappe af i aften. Forhåbentlig går min stemme klart og tydeligt igennem uden baggrundsstøj.«",
            "“Bonġu lil kulħadd, bħalissa qed nittestja l-kwalità tal-awdjo tal-mikrofonu tiegħi. Kollox qed jaħdem tajjeb ħafna llum, biħsiebni nlesti x-xogħol tiegħi, nitkellem mal-ħbieb uzeż jistrieħ filgħaxija. Nispera li leħni jinstema' ċar u mingħajr storbju fl-isfond.”",
            "“Dia dhaoibh go léir, táim ag tástáil chaighdeán fuaime mo mhicreafóin faoi láthair. Tá gach rud ag obair go réidh inniu, agus táim ag súil le mo chuid oibre a chríochnú, labhairt le cairde agus scíth a ligean tráthnóna. Tá súil agam go bhfuil mo ghuth soiléir gan aon torann cúlra.”",
            "«Всем привет, проверяю качество звука и работу микрофона. Сегодня отличная погода, планирую закончить текущие дела, созвониться с друзьями и немного отдохнуть вечером. Надеюсь, меня слышно чётко, ровно и без постороннего шума на фоне.»");

        AddB(m, "enr_recording",
            "Ηχογράφηση δείγματος φωνής...", "Записване на гласов образец...", "Snimanje uzorka glasa...", "Snemanje vzorca glasu...",
            "Įrašomas balso pavyzdys...", "Notiek balss parauga ierakstīšana...", "Häälenäidise salvestamine...", "Tallennetaan ääninäytettä...",
            "Spelar in röstprov...", "Optager stemmeprøve...", "Qed jirrekordja l-kampjun tal-vuċi...", "Sampla gutha á thaifeadadh...",
            "Идёт запись образца голоса...");

        AddB(m, "btn_cancel",
            "Ακύρωση", "Отказ", "Odustani", "Prekliči", "Atšaukti", "Atcelt", "Tühista", "Peruuta",
            "Avbryt", "Annuller", "Ikkanċella", "Cealaigh", "Отмена");

        AddB(m, "enr_short_err",
            "Η ηχογράφηση ήταν πολύ σύντομη (απαιτούνται τουλάχιστον 4 δευτερόλεπτα ομιλίας).",
            "Записът е твърде кратък (необходими са поне 4 секунди реч).",
            "Snimka je prekratka (potrebne su najmanje 4 sekunde govora).",
            "Posnetek je prekratek (potrebne so vsaj 4 sekunde govora).",
            "Įrašas per trumpas (reikia bent 4 sekundžių kalbos).",
            "Ieraksts ir pārāk īss (nepieciešamas vismaz 4 sekundes runas).",
            "Salvestis oli liiga lühike (vaja on vähemalt 4 sekundit kõnet).",
            "Tallenne oli liian lyhyt (vähintään 4 sekuntia puhetta vaaditaan).",
            "Inspelningen var för kort (minst 4 sekunders tal krävs).",
            "Optagelsen var for kort (mindst 4 sekunders tale kræves).",
            "Ir-rekordjar kien qasir wisq (mill-inqas 4 sekondi ta' diskors meħtieġa).",
            "Bhí an taifeadadh ró-ghearr (ar a laghad 4 shoicind cainte ag teastáil).",
            "Запись слишком короткая (нужно минимум 4 секунды речи).");

        AddB(m, "enr_quiet_err",
            "Η ένταση της φωνής είναι πολύ χαμηλή. Μιλήστε λίγο πιο κοντά στο μικρόφωνο.",
            "Гласът в записа е твърде тих. Моля, говорете малко по-близо до микрофона.",
            "Snimljeni glas je previše tih. Govorite malo bliže mikrofonu.",
            "Posneti glas je pretiho. Prosimo, govorite nekoliko bližje mikrofonu.",
            "Įrašytas balsas per tylus. Kalbėkite šiek tiek arčiau mikrofono.",
            "Ierakstītā balss ir pārāk klusa. Lūdzu, runājiet nedaudz tuvāk mikrofonam.",
            "Salvestatud hääl on liiga vaikne. Palun rääkige mikrofonile veidi lähemal.",
            "Tallennettu ääni on liian hiljainen. Puhu hieman lähempänä mikrofonia.",
            "Den inspelade röstnivån är för låg. Tala lite närmare mikrofonen.",
            "Det optagede stemmeniveau er for lavt. Tal lidt tættere på mikrofonen.",
            "Il-livell tal-vuċi huwa baxx wisq. Jekk jogħġbok tkellem eqreb tal-mikrofonu.",
            "Tá leibhéal an ghutha ró-íseal. Labhair beagán níos gaire don mhicreafón.",
            "Голос на записи слишком тихий. Пожалуйста, говорите чуть ближе к микрофону.");

        AddB(m, "enr_ok_msg",
            "Το προφίλ φωνής δημιουργήθηκε επιτυχώς. Το SoloVoice AI απομονώνει τώρα τη φωνή σας.",
            "Гласовият профил е създаден успешно. Системата вече отделя вашия глас.",
            "Glasovni profil je uspješno izrađen. SoloVoice AI sada izdvaja vaš glas.",
            "Glasovni profil je uspešno ustvarjen. SoloVoice AI zdaj izolira vaš glas.",
            "Balso profilis sėkmingai sukurtas. „SoloVoice AI“ dabar išskiria jūsų balsą.",
            "Balss profils veiksmīgi izveidots. SoloVoice AI tagad izolē jūsu balsi.",
            "Hääleprofiil on edukalt loodud. SoloVoice AI eraldab nüüd teie hääle.",
            "Ääniprofiili luotiin onnistuneesti. SoloVoice AI eristää nyt äänesi.",
            "Röstprofilen har skapats. SoloVoice AI isolerar nu din röst.",
            "Stemmeprofil oprettet. SoloVoice AI isolerer nu din stemme.",
            "Il-profil tal-vuċi nħoloq b'suċċess. SoloVoice AI issa qed jiżola leħnek.",
            "Cruthaíodh próifíl gutha go rathúil. Tá SoloVoice AI ag aonrú do ghutha anois.",
            "Голосовой профиль успешно создан. Теперь система выделяет именно ваш голос.");

        AddB(m, "dlg_prof_created",
            "Το προφίλ φωνής δημιουργήθηκε", "Гласовият профил е създаден", "Glasovni profil izrađen", "Glasovni profil ustvarjen",
            "Balso profilis sukurtas", "Balss profils izveidots", "Hääleprofiil loodud", "Ääniprofiili luotu",
            "Röstprofil skapad", "Stemmeprofil oprettet", "Profil tal-Vuċi Maħluq", "Próifíl Gutha Cruthaithe", "Голосовой профиль создан");

        AddB(m, "dlg_rec_incomplete",
            "Επανάληψη ηχογράφησης", "Повторете записа", "Ponovite snimanje", "Ponovite snemanje",
            "Pakartokite įrašymą", "Atkārtojiet ierakstu", "Korrake salvestamist", "Toista tallennus",
            "Upprepa inspelning", "Gentag optagelse", "Irrepeti r-Rekordjar", "Déan Taifeadadh Arís", "Повторите запись");

        AddB(m, "dlg_reset_title",
            "Επαναφορά προφίλ φωνής", "Нулиране на гласов профил", "Poništavanje glasovnog profila", "Ponastavitev glasovnega profila",
            "Balso profilio atstatymas", "Balss profila atiestatīšana", "Hääleprofiili lähtestamine", "Ääniprofiilin nollaus",
            "Återställ röstprofil", "Nulstil stemmeprofil", "Irrisettja l-Profil tal-Vuċi", "Athshocraigh Próifíl Gutha", "Сброс голосового профиля");

        AddB(m, "dlg_reset_body",
            "Διαγραφή του αποθηκευμένου προφίλ φωνής ώστε να ηχογραφήσετε νέο δείγμα;",
            "Да се изтрие ли запазеният гласов профил, за да запишете нов образец?",
            "Izbrisati spremljeni glasovni profil kako biste snimili novi uzorak?",
            "Izbrišem shranjeni glasovni profil, da lahko posnamete nov vzorec?",
            "Ištrinti išsaugotą balso profilį, kad galėtumėte įrašyti naują pavyzdį?",
            "Dzēst saglabāto balss profilu, lai ierakstītu jaunu paraugu?",
            "Kas kustutada salvestatud hääleprofiil uue näidise salvestamiseks?",
            "Poistetaanko tallennettu ääniprofiili uuden ääninäytteen tallentamiseksi?",
            "Ta bort din sparade röstprofil så att du kan spela in ett nytt röstprov?",
            "Slet din gemte stemmeprofil, så du kan optage en ny stemmeprøve?",
            "Trid tħassar il-profil tal-vuċi salvat biex tirrekordja kampjun ġdid?",
            "Scrios do phróifíl gutha shábháilte chun sampla nua a thaifeadadh?",
            "Удалить сохранённый голосовой профиль, чтобы записать образец заново?");

        AddB(m, "btn_delete",
            "Διαγραφή", "Изтрий", "Izbriši", "Izbriši", "Ištrinti", "Dzēst", "Kustuta", "Poista",
            "Ta bort", "Slet", "Ħassar", "Scrios", "Удалить");

        // 10-Second Mic Test
        AddB(m, "test_title",
            "Δοκιμή μικροφώνου (10s)", "Тест на микрофона (10 сек)", "Test mikrofona (10 s)", "Preizkus mikrofona (10 s)",
            "Mikrofono testas (10 s)", "Mikrofona tests (10 s)", "Mikrofoni test (10 s)", "Mikrofonitesti (10 s)",
            "Mikrofontest (10 s)", "Mikrofontest (10 s)", "Test tal-Mikrofonu (10s)", "Tástáil Mhicreafóin (10s)", "Проверка микрофона (10 сек)");

        AddB(m, "test_desc",
            "Ηχογραφήστε 10 δευτ. ομιλίας για σύγκριση «Αρχικό» και «Επεξεργασμένο», ή ακούστε τη φωνή σας ζωντανά.",
            "Запишете 10 секунди реч, за да сравните „Оригинал“ и „Обработен“ звук, или чуйте гласа си на живо.",
            "Snimite 10 sekundi govora za usporedbu „Izvorno” i „Obrađeno” ili slušajte svoj glas uživo.",
            "Posnemite 10 sekund govora za primerjavo »Izvirnik« in »Obdelano« ali poslušajte svoj glas v živo.",
            "Įrašykite 10 sek. kalbos, kad palygintumėte „Originalas“ ir „Apdorotas“, arba klausykitės gyvai.",
            "Ierakstiet 10 sek. runas, lai salīdzinātu “Oriģināls” un “Apstrādāts”, vai klausieties tiešraidē.",
            "Salvestage 10 sekundit kõnet, et võrrelda „Originaal” ja „Töödeldud” heli, või kuulake end reaalajas.",
            "Tallenna 10 sekuntia puhetta verrataksesi ”Alkuperäinen” ja ”Käsitelty” ääntä tai kuuntele livenä.",
            "Spela in 10 sekunder tal för att jämföra ”Original” och ”Bearbetad”, eller lyssna på dig själv live.",
            "Optag 10 sekunders tale for at sammenligne 'Original' og 'Behandlet', eller lyt live.",
            "Irrekordja 10 sekondi diskors biex tqabbel 'Oriġinali' ma' 'Ipproċessat', jew isma' leħnek live.",
            "Taifead 10 soicind cainte chun 'Bunaidh' agus 'Próiseáilte' a chur i gcomparáid, nó éist beo.",
            "Запишите 10 секунд речи, чтобы сравнить необработанный звук («Оригинал») и очищенный («С обработкой») или послушать себя в реальном времени.");

        AddB(m, "mon_on",
            "🎧 Ακρόαση: ΕΝΕΡΓΗ", "🎧 Прослушване: ВКЛ", "🎧 Slušanje: UKLJ", "🎧 Poslušanje: VKLOP",
            "🎧 Klausymas: ĮJ.", "🎧 Klausīšanās: IESL.", "🎧 Kuulamine: SEES", "🎧 Kuuntelu: PÄÄLLÄ",
            "🎧 Medhörning: PÅ", "🎧 Medhør: TIL", "🎧 Isma': ON", "🎧 Éist: AR SIÚL", "🎧 Прослушивание: ВКЛ");

        AddB(m, "mon_off",
            "🎧 Ακρόαση: ΑΝΕΝΕΡΓΗ", "🎧 Прослушване: ИЗКЛ", "🎧 Slušanje: ISKLJ", "🎧 Poslušanje: IZKLOP",
            "🎧 Klausymas: IŠJ.", "🎧 Klausīšanās: IZSL.", "🎧 Kuulamine: VÄLJAS", "🎧 Kuuntelu: POIS",
            "🎧 Medhörning: AV", "🎧 Medhør: FRA", "🎧 Isma': OFF", "🎧 Éist: AS", "🎧 Прослушивание: ВЫКЛ");

        AddB(m, "mon_active",
            "Ζωντανή ακρόαση ενεργή", "Мониторингът е активен", "Praćenje aktivno", "Spremljanje aktivno",
            "Stebėjimas aktyvus", "Monitorings aktīvs", "Monitooring aktiivne", "Kuuntelu käytössä",
            "Medhörning aktiv", "Medhør aktiv", "Monitoraġġ attiv", "Monatóireacht ghníomhach", "Мониторинг активен");

        AddB(m, "btn_rec_test",
            "🔴 Εγγραφή δοκιμής (10s)", "🔴 Запиши тест (10 сек)", "🔴 Snimi test (10 s)", "🔴 Posnemi test (10 s)",
            "🔴 Įrašyti testą (10 s)", "🔴 Ierakstīt testu (10 s)", "🔴 Salvesta test (10 s)", "🔴 Tallenna testi (10 s)",
            "🔴 Spela in test (10 s)", "🔴 Optag test (10 s)", "🔴 Irrekordja Test (10s)", "🔴 Taifead Tástáil (10s)", "🔴 Записать тест (10 сек)");

        AddB(m, "rec_progress",
            "⏺ Εγγραφή... {0}s ({1:F0}%)", "⏺ Запис... {0} сек ({1:F0}%)", "⏺ Snimanje... {0} s ({1:F0}%)", "⏺ Snemanje... {0} s ({1:F0}%)",
            "⏺ Įrašoma... {0} s ({1:F0}%)", "⏺ Ierakstīšana... {0} s ({1:F0}%)", "⏺ Salvestamine... {0} s ({1:F0}%)", "⏺ Tallennetaan... {0} s ({1:F0}%)",
            "⏺ Spelar in... {0} s ({1:F0}%)", "⏺ Optager... {0} s ({1:F0}%)", "⏺ Rekordjar... {0}s ({1:F0}%)", "⏺ Ag taifeadadh... {0}s ({1:F0}%)",
            "⏺ Запись... {0} сек ({1:F0}%)");

        AddB(m, "rec_speak",
            "Μιλήστε στο μικρόφωνο...", "Говорете в микрофона...", "Govorite u mikrofon...", "Govorite v mikrofon...",
            "Kalbėkite į mikrofoną...", "Runājiet mikrofonā...", "Rääkige mikrofoni...", "Puhu mikrofoniin...",
            "Tala i mikrofonen...", "Tal ind i mikrofonen...", "Tkellem fil-mikrofonu...", "Labhair isteach sa mhicreafón...", "Говорите в микрофон...");

        AddB(m, "rec_ready",
            "Δείγμα 10s έτοιμο", "Тестът е записан (10 сек)", "Test snimljen (10 s)", "10s posnetek pripravljen",
            "10 s įrašas paruoštas", "10 s ieraksts gatavs", "10 s salvestis valmis", "10 s näyte valmis",
            "10 s inspelning klar", "10 s optagelse klar", "Kampjun ta' 10s lest", "Sampla 10s réidh", "Тест записан (10 сек)");

        AddB(m, "btn_play_raw",
            "▶ Αρχικό", "▶ Оригинал", "▶ Izvorno", "▶ Izvirnik", "▶ Originalas", "▶ Oriģināls", "▶ Originaal", "▶ Alkuperäinen",
            "▶ Original", "▶ Original", "▶ Oriġinali", "▶ Bunaidh", "▶ Оригинал");

        AddB(m, "btn_play_clean",
            "▶ Επεξεργασμένο", "▶ Обработен", "▶ Obrađeno", "▶ Obdelano", "▶ Apdorotas", "▶ Apstrādāts", "▶ Töödeldud", "▶ Käsitelty",
            "▶ Bearbetad", "▶ Behandlet", "▶ Ipproċessat", "▶ Próiseáilte", "▶ С обработкой");

        // Processing Settings, Presets & Mic Types
        AddB(m, "proc_title",
            "Ρυθμίσεις επεξεργασίας φωνής", "Параметри за обработка на гласа", "Postavke obrade glasa", "Nastavitve obdelave glasu",
            "Balso apdorojimo nustatymai", "Balss apstrādes iestatījumi", "Hääletöötluse seaded", "Äänenkäsittelyn asetukset",
            "Inställningar för röstbearbetning", "Indstillinger for stemmebehandling", "Settings tal-Ipproċessar tal-Vuċi", "Socruithe Próiseála Gutha",
            "Параметры обработки голоса");

        AddB(m, "pre_max", "Μέγιστο", "Максимум", "Maksimum", "Maksimum", "Maksimumas", "Maksimums", "Maksimum", "Maksimi", "Maximum", "Maksimum", "Massimu", "Uasmhéid", "Максимум");
        AddB(m, "pre_max_sub",
            "Διπλό AI (TSE + RNNoise)", "Двоен AI (TSE + RNNoise)", "Dvostruki AI (TSE + RNNoise)", "Dvojni AI (TSE + RNNoise)",
            "Dvigubas DI (TSE + RNNoise)", "Dubultais MI (TSE + RNNoise)", "Topelt-AI (TSE + RNNoise)", "Kaksois-AI (TSE + RNNoise)",
            "Dubbel AI (TSE + RNNoise)", "Dobbelt AI (TSE + RNNoise)", "AI Doppju (TSE + RNNoise)", "AI Déach (TSE + RNNoise)", "Двойной ИИ (TSE + RNNoise)");

        AddB(m, "pre_max_exp",
            "Λειτουργία «Μέγιστο» (Διπλό AI: TSE + RNNoise): καταστέλλει πλήρως ισχυρό θόρυβο και ομιλίες (η φωνή ίσως ακούγεται ελαφρώς συνθετική).",
            "Режим „Максимум“ (Двоен AI: TSE + RNNoise): напълно заглушава силен шум и околна реч (гласът може да звучи леко механично).",
            "Način „Maksimum” (Dvostruki AI: TSE + RNNoise): maksimalno uklanja jaku buku i tuđi govor (glas može zvučati blago sintetički).",
            "Način »Maksimum« (Dvojni AI: TSE + RNNoise): popolnoma zaduši močan hrup in govor v ozadju (glas lahko zveni rahlo sintetično).",
            "Režimas „Maksimumas“ (Dvigubas DI: TSE + RNNoise): maksimaliai slopina stiprų triukšmą ir pašalinius balsus (balsas gali skambėti šiek tiek sintetiškai).",
            "Režīms “Maksimums” (Dubultais MI: TSE + RNNoise): maksimāli slāpē spēcīgu troksni un sarunas (balss var skanēt nedaudz sintētiski).",
            "Režiim „Maksimum” (Topelt-AI: TSE + RNNoise): summutab tugeva taustamüra ja kõne täielikult (hääl võib kõlada veidi sünteetiliselt).",
            "Maksimitila (Kaksois-AI: TSE + RNNoise): vaimentaa kovan taustamelun ja puheen täysin (ääni voi kuulostaa hieman synteettiseltä).",
            "Läge ”Maximum” (Dubbel AI: TSE + RNNoise): dämpar kraftigt brus och prat maximalt (rösten kan låta aningen syntetisk).",
            "Tilstand 'Maksimum' (Dobbelt AI: TSE + RNNoise): fjerner kraftig støj og snak fuldstændigt (stemmen kan lyde let syntetisk).",
            "Modalità 'Massimu' (AI Doppju: TSE + RNNoise): jelimina storbju qawwi għalkollox (il-vuċi tista' tinstema' kemxejn sintetika).",
            "Mód 'Uasmhéid' (AI Déach: TSE + RNNoise): cuireann sé torann trom faoi chois go hiomlán (d'fhéadfadh an guth a bheith beagán sintéiseach).",
            "Режим «Максимум» (Двойной ИИ: TSE + RNNoise): максимально жёстко глушит любые шумы и чужую речь вокруг (голос может звучать немного зажато/роботизированно).");

        AddB(m, "pre_bal", "Ισορροπημένο", "Балансиран", "Uravnoteženo", "Uravnoteženo", "Subalansuotas", "Līdzsvarots", "Tasakaalustatud", "Tasapainoinen", "Balanserad", "Balanceret", "Bilanċjat", "Cothrom", "Сбалансированный");
        AddB(m, "pre_bal_sub",
            "Φυσική φωνή (1 AI)", "Жив глас (1 AI)", "Prirodan glas (1 AI)", "Naraven glas (1 AI)",
            "Natūralus balsas (1 DI)", "Dabiska balss (1 MI)", "Loomulik hääl (1 AI)", "Luonnollinen ääni (1 AI)",
            "Naturlig röst (1 AI)", "Naturlig stemme (1 AI)", "Vuċi Naturali (1 AI)", "Guth Nádúrtha (1 AI)", "Живой голос (1 ИИ)");

        AddB(m, "pre_bal_exp",
            "Λειτουργία «Ισορροπημένο» (1 AI): δεύτερο φίλτρο ανενεργό — καθαρή απομόνωση με φυσικό ανθρώπινο ηχόχρωμα.",
            "Режим „Балансиран“ (1 AI): вторият филтър е изключен — чисто отделяне на гласа със запазен естествен жив тембър.",
            "Način „Uravnoteženo” (1 AI): drugi filtar isključen — čista izolacija glasa uz prirodnu toplinu glasa.",
            "Način »Uravnoteženo« (1 AI): drugi filter izklopljen — čista izolacija glasu z naravno barvo glasu.",
            "Režimas „Subalansuotas“ (1 DI): antrasis filtras išjungtas — švarus balso išskyrimas su natūraliu tembru.",
            "Režīms “Līdzsvarots” (1 MI): otrais filtrs izslēgts — tīra balss izolācija ar dabisku tembru.",
            "Režiim „Tasakaalustatud” (1 AI): teine filter väljas — puhas hääleisolatsioon loomuliku hääletämbriga.",
            "Tasapainoinen tila (1 AI): toinen suodatin pois — puhdas ääneneristys luonnollisella äänensävyllä.",
            "Läge ”Balanserad” (1 AI): sekundärt filter avstängt — ren röstisolering med naturlig röstvärme.",
            "Tilstand 'Balanceret' (1 AI): sekundært filter slået fra — ren stemmeisolering med naturlig klang.",
            "Modalità 'Bilanċjat' (1 AI): it-tieni filtru mitfi — iżolament nadif b'vuċi naturali.",
            "Mód 'Cothrom' (1 AI): scagaire tánaisteach múchta — aonrú glan le guth nádúrtha.",
            "Режим «Сбалансированный» (1 ИИ): второй шумодав отключён — чистая изоляция вашего голоса с сохранением живого естественного тембра.");

        AddB(m, "pre_soft", "Απαλό", "Мек", "Blago", "Nežno", "Švelnus", "Maigs", "Õrn", "Pehmeä", "Mjuk", "Blid", "Ġentili", "Séimh", "Мягкий");
        AddB(m, "pre_soft_sub",
            "Ήσυχο δωμάτιο (1 AI)", "Тиха стая (1 AI)", "Tiha soba (1 AI)", "Tiha soba (1 AI)",
            "Tylus kambarys (1 DI)", "Klusa telpa (1 MI)", "Vaikne tuba (1 AI)", "Hiljainen huone (1 AI)",
            "Tyst rum (1 AI)", "Stille rum (1 AI)", "Kamra Kwieta (1 AI)", "Seomra Ciúin (1 AI)", "Тихая комната (1 ИИ)");

        AddB(m, "pre_soft_exp",
            "Λειτουργία «Απαλό» (1 AI): διακριτικός καθαρισμός ήπιου βόμβου για ήσυχα δωμάτια χωρίς αλλοίωση φωνής.",
            "Режим „Мек“ (1 AI): деликатно почистване на лек фонов шум за тиха стая без изкривяване на гласа.",
            "Način „Blago” (1 AI): nježno uklanjanje laganog šuma za tihe prostorije bez obojenja glasa.",
            "Način »Nežno« (1 AI): nežno čiščenje rahlega šuma za tihe prostore brez popačenja glasu.",
            "Režimas „Švelnus“ (1 DI): švelnus lengvo triukšmo valymas tylioms patalpoms be balso iškraipymo.",
            "Režīms “Maigs” (1 MI): saudzīga viegla fona trokšņa attīrīšana klusām telpām.",
            "Režiim „Õrn” (1 AI): kerge taustasumina õrn puhastus vaiksetele ruumidele.",
            "Pehmeä tila (1 AI): kevyt taustahuminan poisto hiljaisiin huoneisiin ilman värittymää.",
            "Läge ”Mjuk” (1 AI): skonsam brusreducering för tysta rum utan färgning av rösten.",
            "Tilstand 'Blid' (1 AI): nænsom fjernelse af svag støj i stille rum uden farvning.",
            "Modalità 'Ġentili' (1 AI): tindif ħafif tal-istorbju għal kmamar kwieti mingħajr distorsjoni.",
            "Mód 'Séimh' (1 AI): glanadh séimh ar thorann éadrom do sheomraí ciúine.",
            "Режим «Мягкий» (1 ИИ): деликатная очистка лёгкого фонового гула для тихой комнаты без искажения голоса.");

        AddB(m, "pre_cust_dual",
            "Προσαρμοσμένη λειτουργία (Διπλό AI ενεργό): χρήση των χειροκίνητων ρυθμίσεων παρακάτω.",
            "Ръчен режим (Двоен AI е активен): използват се вашите индивидуални настройки по-долу.",
            "Prilagođeni način (Dvostruki AI aktivan): koriste se vaše ručne postavke ispod.",
            "Način po meri (Dvojni AI aktiven): uporabljajo se vaše ročne nastavitve spodaj.",
            "Pasirinktinis režimas (Dvigubas DI aktyvus): naudojami jūsų rankiniai nustatymai žemiau.",
            "Pielāgots režīms (Dubultais MI aktīvs): tiek izmantoti jūsu manuālie iestatījumi zemāk.",
            "Kohandatud režiim (Topelt-AI aktiivne): kasutatakse allolevaid käsitsi seadeid.",
            "Mukautettu tila (Kaksois-AI käytössä): käytetään alla olevia manuaalisia asetuksia.",
            "Anpassat läge (Dubbel AI aktiv): använder dina manuella inställningar nedan.",
            "Brugerdefineret tilstand (Dobbelt AI aktiv): bruger dine manuelle indstillinger nedenfor.",
            "Modalità Personalizzata (AI Doppju attiv): qed jintużaw is-settings manwali tiegħek.",
            "Mód Saincheaptha (AI Déach gníomhach): ag úsáid do shocruithe láimhe thíos.",
            "Ручной режим (на базе «Максимум» с двойным ИИ): активны ваши индивидуальные настройки ниже.");

        AddB(m, "pre_cust_single",
            "Προσαρμοσμένη λειτουργία (1 AI, φυσική χροιά): χρήση των χειροκίνητων ρυθμίσεων παρακάτω.",
            "Ръчен режим (1 AI, естествен тембър): използват се вашите индивидуални настройки по-долу.",
            "Prilagođeni način (1 AI, prirodan ton): koriste se vaše ručne postavke ispod.",
            "Način po meri (1 AI, naraven ton): uporabljajo se vaše ročne nastavitve spodaj.",
            "Pasirinktinis režimas (1 DI, natūralus tembras): naudojami jūsų rankiniai nustatymai žemiau.",
            "Pielāgots režīms (1 MI, dabisks tembrs): tiek izmantoti jūsu manuālie iestatījumi zemāk.",
            "Kohandatud režiim (1 AI, loomulik tämber): kasutatakse allolevaid käsitsi seadeid.",
            "Mukautettu tila (1 AI, luonnollinen sävy): käytetään alla olevia manuaalisia asetuksia.",
            "Anpassat läge (1 AI, naturlig klang): använder dina manuella inställningar nedan.",
            "Brugerdefineret tilstand (1 AI, naturlig klang): bruger dine manuelle indstillinger nedenfor.",
            "Modalità Personalizzata (1 AI, vuċi naturali): qed jintużaw is-settings manwali tiegħek.",
            "Mód Saincheaptha (1 AI, guth nádúrtha): ag úsáid do shocruithe láimhe thíos.",
            "Ручной режим (1 ИИ, естественный тембр): активны ваши индивидуальные настройки ниже.");

        AddB(m, "mic_hdr",
            "Τύπος μικροφώνου (Ακουστική βαθμονόμηση):", "Тип на вашия микрофон (калибриране на честотите):", "Vrsta vašeg mikrofona (akustička kalibracija):", "Vrsta vašega mikrofona (akustična kalibracija):",
            "Jūsų mikrofono tipas (akustinis kalibravimas):", "Jūsu mikrofona tips (akustiskā kalibrēšana):", "Teie mikrofoni tüüp (akustiline kalibreerimine):", "Mikrofonin tyyppi (akustinen kalibrointi):",
            "Din mikrofontyp (akustisk kalibrering):", "Din mikrofontype (akustisk kalibrering):", "It-Tip tal-Mikrofonu Tiegħek (Kalibrazzjoni):", "Cineál do Mhicreafóin (Calabrú Fuaimiúil):",
            "Тип вашего микрофона (калибровка частот):");

        AddB(m, "mic_headset", "🎧 Ακουστικά", "🎧 Слушалки", "🎧 Slušalice", "🎧 Slušalke", "🎧 Ausinės", "🎧 Austiņas", "🎧 Peakomplekt", "🎧 Kuulokemikrofoni", "🎧 Headset", "🎧 Headset", "🎧 Headset", "🎧 Cluasáin", "🎧 Гарнитура");
        AddB(m, "mic_condenser", "🎙 Πυκνωτικό", "🎙 Кондензаторен", "🎙 Kondenzatorski", "🎙 Kondenzatorski", "🎙 Kondensatorinis", "🎙 Kondensatora", "🎙 Kondensaator", "🎙 Kondensaattori", "🎙 Kondensator", "🎙 Kondensator", "🎙 Kondensatur", "🎙 Comhdhlúthadán", "🎙 Конденсаторный");
        AddB(m, "mic_dynamic", "🎤 Δυναμικό", "🎤 Динамичен", "🎤 Dinamički", "🎤 Dinamični", "🎤 Dinaminis", "🎤 Dinamiskais", "🎤 Dünaamiline", "🎤 Dynaaminen", "🎤 Dynamisk", "🎤 Dynamisk", "🎤 Dinamiku", "🎤 Dinimiciúil", "🎤 Динамический");
        AddB(m, "mic_laptop", "💻 Λάπτοπ / Κάμερα", "💻 Лаптоп / Камера", "💻 Laptop / Kamera", "💻 Prenosnik / Kamera", "💻 Nešioj. / Kamera", "💻 Klēpjdators / Kamera", "💻 Sülearvuti / Kaamera", "💻 Kannettava / Kamera", "💻 Laptop / Kamera", "💻 Laptop / Webcam", "💻 Laptop / Webcam", "💻 Ríomhaire Glúine", "💻 Ноутбук / Вебка");

        AddB(m, "mic_exp_headset",
            "🎧 Ακουστικά / Πέτου: φιλτράρει τις εκπνοές κοντά στο στόμα (105 Hz), επαναφέρει ζεστά μπάσα και εξομαλύνει τις μεσαίες συχνότητες.",
            "🎧 Слушалки / Брошка: изрязва задухванията от дишане близо до устата (105 Hz), връща плътността и изглажда острите среди.",
            "🎧 Slušalice / Bubica: filtrira udare daha blizu usta (105 Hz), vraća toplinu dubokih tonova i zaglađuje oštre srednje.",
            "🎧 Slušalke / Kravatni: filtrirapihe diha blizu ust (105 Hz), povrne toplino nizkih tonov in zgladi ostre srednje tone.",
            "🎧 Ausinės / Segtukas: filtruoja kvėpavimo šuorus arti burnos (105 Hz), grąžina šiltus žemus dažnius ir sušvelnina vidurį.",
            "🎧 Austiņas / Piespraužamais: filtrē elpas pūtienus pie mutes (105 Hz), atjauno siltus zemus toņus un izlīdzina vidējos.",
            "🎧 Peakomplekt / Reväärimikrofon: filtreerib hingamispuhangud suu lähedal (105 Hz), taastab sooja bassi ja silub kesksagedusi.",
            "🎧 Kuulokemikrofoni: suodattaa hengityspuhallukset (105 Hz), palauttaa lämpimän alarekisterin ja pehmentää keskialuetta.",
            "🎧 Headset / Mygga: filtrerar andningspuffar nära munnen (105 Hz), återställer varm bas och jämnar ut vassa mellanregister.",
            "🎧 Headset / Knaphulsmikrofon: filtrerer åndedrætspust (105 Hz), genskaber varm bund og udjævner skarpe mellemtoner.",
            "🎧 Headset: jiffiltra n-nifs qrib il-ħalq (105 Hz), jagħti sħana lill-vuċi u jirtab il-frekwenzi tan-nofs.",
            "🎧 Cluasáin: scagann sé pléascanna anála (105 Hz), tugann sé teas don ghuth agus míníonn sé meánmhinicíochtaí géara.",
            "🎧 Гарнитура / Петличка: отсекает задувания от дыхания у рта (105 Гц), возвращает голосу тёплый низ и сглаживает резкую пластиковую середину.");

        AddB(m, "mic_exp_condenser",
            "🎙 Πυκνωτικό (USB / Στούντιο): καθαρίζει δονήσεις γραφείου και αντήχηση δωματίου, ενώ μαλακώνει τα συριστικά «σ» και «τσ».",
            "🎙 Кондензаторен (USB / студиен): премахва ниския тътен на бюрото и ехото в стаята, а де-есерът омекотява съскащите „с“ и „ц“.",
            "🎙 Kondenzatorski (USB / studijski): uklanja tutnjavu stola i jeku sobe te nježno ublažava oštre sibilante („s”, „c”, „š”).",
            "🎙 Kondenzatorski (USB / studijski): odstrani bobnenje mize in odmev sobe ter nežno umiri ostre sičnike (»s«, »c«, »š«).",
            "🎙 Kondensatorinis (USB / studijinis): pašalina stalo vibraciją ir kambario aidą bei švelniai slopina švilpiančius „s“, „š“.",
            "🎙 Kondensatora (USB / studijas): novērš galda dūkoņu un telpas atbalsi, vienlaikus maigi mīkstinot „s” un „š” skaņas.",
            "🎙 Kondensaator (USB / stuudio): eemaldab lauavibratsiooni ja ruumikõla ning pehmendab teravaid susisevaid häälikuid („s”, „š”).",
            "🎙 Kondensaattori (USB / studio): poistaa pöytäruminan ja huonekaiun sekä pehmentää kirkkaita s-äänteitä.",
            "🎙 Kondensator (USB / studio): tar bort bordsbuller och rumsresonans samt dämpar vassa s-ljud mjukt.",
            "🎙 Kondensator (USB / studie): fjerner bordrumlen og rumklang samt dæmper skarpe s-lyde blidt.",
            "🎙 Kondensatur (USB / Studjo): ineħħi l-vibrazzjoni tal-iskrivanija u l-eku tal-kamra filwaqt li jirtab il-ħsejjes 's'.",
            "🎙 Comhdhlúthadán (USB / Stiúideo): glanann sé creathadh boird agus macalla an tseomra agus bogann sé fuaimeanna 's'.",
            "🎙 Конденсаторный (USB / студийный): убирает низкий гул стола и гулкость комнаты, а де-эссер мягко сдерживает яркие свистящие «с» и «ц».");

        AddB(m, "mic_exp_dynamic",
            "🎤 Δυναμικό (Fifine AM8, Shure κ.λπ.): ελέγχει το θάμπωμα κοντινής ομιλίας και ανοίγει τις υψηλές συχνότητες για καθαρή άρθρωση.",
            "🎤 Динамичен (Fifine AM8, Shure и др.): премахва глухото бучене отблизо и отваря високите честоти за ясна дикция.",
            "🎤 Dinamički (Fifine AM8, Shure i dr.): kontrolira zamućenje izbliza i otvara visoke tonove za jasnu dikciju.",
            "🎤 Dinamični (Fifine AM8, Shure ipd.): zmanjša zamolklo bobnenje od blizu in odpre visoke tone za jasno izgovorjavo.",
            "🎤 Dinaminis (Fifine AM8, Shure ir kt.): sumažina duslų artumo efektą ir atveria aukštus dažnius aiškiai dikcijai.",
            "🎤 Dinamiskais (Fifine AM8, Shure u.c.): mazina tuvuma dūkoņu un atver augšējās frekvences skaidrai dikcijai.",
            "🎤 Dünaamiline (Fifine AM8, Shure jt): vähendab lähedalt rääkimise kuminat ja avab kõrged sagedused selgeks diktsiooniks.",
            "🎤 Dynaaminen (Fifine AM8, Shure jne.): hillitsee lähiefektin tunkkaisuutta ja avaa ylätaajuuksia selkeään artikulaatioon.",
            "🎤 Dynamisk (Fifine AM8, Shure m.fl.): kontrollerar dov närhetseffekt och öppnar upp diskanten för tydligt uttal.",
            "🎤 Dynamisk (Fifine AM8, Shure m.fl.): dæmper mudret nærhedseffekt og åbner toppen for tydelig udtale.",
            "🎤 Dinamiku (Fifine AM8, Shure, eċċ.): jikkontrolla l-ħoss baxx żejjed mill-viċin u jtejjeb iċ-ċarezza tal-kliem.",
            "🎤 Dinimiciúil (Fifine AM8, Shure, srl.): rialaíonn sé dord gar-chainte agus osclaíonn sé na hardmhinicíochtaí le haghaidh soiléireachta.",
            "🎤 Динамический (Fifine AM8, Shure и др.): прибирает глухой бубнеж вблизи капсюля и раскрывает верхние частоты для чёткой дикции.");

        AddB(m, "mic_exp_laptop",
            "💻 Λάπτοπ / Κάμερα: κόβει τον βόμβο ανεμιστήρα (120 Hz), αφαιρεί την αντήχηση και ενισχύει την ευκρίνεια από απόσταση.",
            "💻 Лаптоп / Уебкамера: изрязва шума от вентилатора (120 Hz), премахва „ефекта на буре“ и усилва тихата реч от разстояние.",
            "💻 Laptop / Web-kamera: reže šum ventilatora kućišta (120 Hz), uklanja šuplji prizvuk sobe i pojačava govor iz daljine.",
            "💻 Prenosnik / Kamera: odreže brnenje ventilatorjev (120 Hz), odstrani votel zvok prostora in poudari govor od daleč.",
            "💻 Nešiojamasis / Kamera: nupjauna ventiliatoriaus ūžesį (120 Hz), pašalina tuščią kambario aidą ir paryškina tolimą kalbą.",
            "💻 Klēpjdators / Kamera: nogriež ventilatora dūkoņu (120 Hz), novērš dobju telpas skaņu un pastiprina klusu runu.",
            "💻 Sülearvuti / Veebikaamera: lõikab ventilaatorimüra (120 Hz), eemaldab õõnsa ruumikõla ja võimendab kauget kõnet.",
            "💻 Kannettava / Webkamera: leikkaa tuuletinhuminan (120 Hz), poistaa laatikkomaisen huonekaiun ja selkeyttää puhetta kaukaa.",
            "💻 Laptop / Webbkamera: skär bort fläktbrum (120 Hz), tar bort burkigt rumsljud och lyfter fram tal på avstånd.",
            "💻 Laptop / Webcam: fjerner blæserstøj (120 Hz), fjerner dåseagtig rumklang og fremhæver tale på afstand.",
            "💻 Laptop / Webcam: jaqta' l-ħoss tal-fann (120 Hz), ineħħi l-eku vojt u jsaħħaħ iċ-ċarezza mill-bogħod.",
            "💻 Ríomhaire Glúine / Ceamara: gearrann sé crónán an luchtleanúna (120 Hz), baineann sé macalla cuasach agus neartaíonn sé caint i gcéin.",
            "💻 Ноутбук / Вебка: срезает низкий гул корпуса (105–120 Гц), убирает «эффект бочки» на расстоянии и усиливает разборчивость тихой речи.");

        // Sliders & Checkboxes
        AddB(m, "sl_tse",
            "Απομόνωση φωνής-στόχου (AI TSE)", "Изолиране на целевия глас (AI TSE)", "Izolacija ciljnog glasa (AI TSE)", "Izolacija ciljnega glasu (AI TSE)",
            "Tikslinio balso izoliavimas (AI TSE)", "Mērķa balss izolācija (AI TSE)", "Sihthääle isoleerimine (AI TSE)", "Kohdeäänen eristys (AI TSE)",
            "Målröstisolering (AI TSE)", "Målstemmeisolering (AI TSE)", "Iżolament tal-Vuċi fil-Mira (AI TSE)", "Aonrú Gutha Sprice (AI TSE)",
            "Изоляция целевого голоса (AI TSE)");

        AddB(m, "sl_tse_desc",
            "Διαχωρίζει τη δική σας φωνή από ξένες συνομιλίες και θόρυβο. Υψηλότερο % καταστέλλει ισχυρότερα τις φωνές στο βάθος· χαμηλότερο % διατηρεί περισσότερη φυσική ακουστική.",
            "Отделя точно вашия глас от чужди разговори и шум. По-високият % заглушава по-силно околните гласове; по-ниският оставя повече естествена акустика.",
            "Odvaja vaš snimljeni glas od tuđih razgovora i buke u sobi. Viši % jače potiskuje okolne glasove; niži % zadržava više prirodne akustike.",
            "Loči vaš posneti glas od tujih pogovorov in hrupa v sobi. Višji % močneje zatre glasove v ozadju; nižji % ohrani več naravne akustike.",
            "Atskiria jūsų įrašytą balsą nuo pašalinių pokalbių ir triukšmo. Didesnis % stipriau slopina svetimus balsus; mažesnis palieka daugiau natūralios akustikos.",
            "Atdala jūsu ierakstīto balsi no svešām sarunām un trokšņa. Augstāks % spēcīgāk slāpē fona balsis; zemāks % saglabā dabiskāku akustiku.",
            "Eraldab teie salvestatud hääle teiste jutust ja ruumimürast. Kõrgem % summutab taustakõnet tugevamalt; madalam % säilitab loomulikuma akustika.",
            "Erottaa tallennetun äänesi muiden puheesta ja huonemelusta. Suurempi % vaimentaa taustapuhetta voimakkaammin; pienempi % säilyttää enemmän huoneakustiikkaa.",
            "Separerar din inspelade röst från andras prat och rumsbrus. Högre % dämpar bakgrundsröster starkare; lägre % behåller mer naturlig rumsakustik.",
            "Adskiller din registrerede stemme fra andres snak og rumstøj. Højere % dæmper baggrundsstemmer kraftigere; lavere % bevarer mere naturlig rumakustik.",
            "Jifred leħnek minn diskors ta' ħaddieħor u storbju. % ogħla jrażżan aktar il-vuċijiet fl-isfond; % inqas iżomm aktar akustika naturali.",
            "Scarann sé do ghuth cláraithe ó chaint daoine eile agus torann. Cuireann % níos airde caint chúlra faoi chois níos láidre; coinníonn % níos ísle fuaimíocht nádúrtha.",
            "Отделяет именно ваш голос (по записанному образцу) от чужих разговоров и шума. Чем выше %, тем сильнее глушатся посторонние голоса; на меньших значениях остаётся больше естественной акустики.");

        AddB(m, "sl_agc",
            "Εξισορρόπηση έντασης (Auto Gain)", "Изравняване на силата на звука (Auto Gain)", "Izjednačavanje glasnoće (Auto Gain)", "Izravnava glasnosti (Auto Gain)",
            "Garso lygio išlyginimas (Auto Gain)", "Skaļuma izlīdzināšana (Auto Gain)", "Helitugevuse ühtlustamine (Auto Gain)", "Äänenvoimakkuuden tasaus (Auto Gain)",
            "Volymutjämning (Auto Gain)", "Lydstyrkeudjævning (Auto Gain)", "Illivellar tal-Volum (Auto Gain)", "Cothromú Airde (Auto Gain)",
            "Выравнивание громкости (Auto Gain)");

        AddB(m, "sl_agc_desc",
            "Διατηρεί αυτόματα σταθερή ένταση ομιλίας: ενισχύει ομαλά τις σιγανές φράσεις και συγκρατεί δυνατές φωνές χωρίς παραμόρφωση, χωρίς να ανεβάζει θόρυβο στις παύσεις.",
            "Автоматично поддържа речта на комфортна сила: плавно усилва тихите фрази и овладява резките викове без изкривяване, без да вдига шума в паузите.",
            "Automatski održava govor na ugodnoj glasnoći: blago pojačava tihe fraze i obuzdava nagle uzvike bez izobličenja, bez podizanja šuma u stankama.",
            "Samodejno ohranja govor na enakomerni glasnosti: nežno ojača tihe stavke in umiri nenadne vzklike brez popačenja, med tišino pa ne dviguje šuma.",
            "Automatiškai palaiko tolygų kalbos garsumą: švelniai sustiprina tylias frazes ir suvaldo staigius šūksnius be iškraipymų, nekeldamas triukšmo pauzėse.",
            "Automātiski uztur vienmērīgu runas skaļumu: maigi pastiprina klusas frāzes un ierobežo pēkšņus saucienus bez kropļojumiem, nepaceļot troksni pauzēs.",
            "Hoiab kõne automaatselt ühtlasel helitugevusel: võimendab vaikseid lauseid ja taltsutab valje hüüatusi ilma moonutuseta ega tõsta pauside ajal müra.",
            "Pitää puheen automaattisesti tasaisella voimakkuudella: vahvistaa hiljaisia lauseita ja hillitsee äkillisiä huutoja ilman säröä nostamatta kohinaa tauoilla.",
            "Håller automatiskt ditt tal på en jämn volym: lyfter mjukt tysta fraser och dämpar plötsliga rop utan klippning, utan att höja bruset under tystnad.",
            "Holder automatisk din tale på en jævn lydstyrke: hæver stille sætninger blidt og dæmper pludselige råb uden forvrængning uden at hæve støj i pauser.",
            "Iżomm id-diskors f'volum stabbli: jgħolli frażijiet baxxi bil-mod u jikkontrolla għajjat f'daqqa mingħajr distorsjoni jew storbju fil-pawżi.",
            "Coinníonn sé do chaint ag leibhéal seasta: ardaíonn sé abairtí ciúine go réidh agus smachtaíonn sé béiceanna gan saobhadh, gan torann a ardú le linn ciúinis.",
            "Автоматически держит речь на одной комфортной громкости: плавно усиливает тихие фразы (если вы отодвинулись от микрофона) и сдерживает резкие вскрики без перегруза, не поднимая шум в паузах.");

        AddB(m, "chk_tone",
            "Εξισορρόπηση χροιάς φωνής (Studio EQ & De-Esser)", "Изравняване на гласа и тембъра (Студиен EQ и де-есер)", "Izjednačavanje tona glasa (Studijski EQ i de-esser)", "Izravnava barve glasu (Studijski EQ in de-esser)",
            "Balso ir tembro išlyginimas (Studijinis EQ ir de-esser)", "Balss tembra izlīdzināšana (Studijas EQ un de-esser)", "Hääle ja tämbri ühtlustamine (Stuudio EQ ja de-esser)", "Äänensävyn tasaus (Studio-EQ ja de-esser)",
            "Röst- och klangutjämning (Studio-EQ & de-esser)", "Stemme- og klangudjævning (Studie-EQ & de-esser)", "Illivellar tat-Ton tal-Vuċi (Studio EQ & De-Esser)", "Cothromú Guta & Toin (EQ Stiúideo & De-Esser)",
            "Выравнивание голоса и тембра (Студийный EQ и де-эссер)");

        AddB(m, "chk_tone_desc",
            "Ισορροπεί τις συχνότητες της φωνής για το επιλεγμένο μικρόφωνο: προσθέτει ζεστασιά και καθαρότητα και μαλακώνει τα συριστικά («σ», «τσ», «ξ»).",
            "Изравнява честотния баланс на гласа според избрания микрофон: добавя плътност и яснота на речта и омекотява съскащите звуци („с“, „ц“, „ш“).",
            "Uravnotežuje frekvencije glasa prema odabranom mikrofonu: dodaje punoću i jasnoću govora te omekšava oštre sibilante („s”, „c”, „š”).",
            "Uravnoteži frekvence glasu glede na izbrani mikrofon: doda polnost in razločnost govora ter zmehča ostre sičnike (»s«, »c«, »š«).",
            "Subalansuoja balso dažnius pagal pasirinktą mikrofoną: suteikia sodrumo ir aiškumo bei sušvelnina švilpiančius garsus („s“, „c“, „š“).",
            "Līdzsvaro balss frekvences atbilstoši izvēlētajam mikrofonam: piešķir siltumu un skaidrību un mīkstina šņācošās skaņas („s”, „c”, „š”).",
            "Tasakaalustab häälesagedused valitud mikrofoni järgi: lisab soojust ja selgust ning pehmendab susisevaid häälikuid („s”, „ts”, „š”).",
            "Tasapainottaa äänitaajuudet valitulle mikrofonille: tuo lämpöä ja selkeyttä puheeseen sekä pehmentää teräviä s-äänteitä.",
            "Balanserar röstfrekvenserna för din valda mikrofon: ger värme och tydlighet samt mjukar upp skarpa sje- och s-ljud.",
            "Balancerer stemmefrekvenser til din valgte mikrofon: tilføjer varme og klarhed samt blødgør skarpe s-lyde.",
            "Jibbilanċja l-frekwenzi tal-vuċi għall-mikrofonu magħżul: iżid is-sħana u ċ-ċarezza u jirtab il-ħsejjes 's' u 'x'.",
            "Cothromaíonn sé minicíochtaí gutha do do mhicreafón: cuireann sé teas agus soiléireacht leis agus bogann sé fuaimeanna géara 's' agus 'sh'.",
            "Выравнивает частотный баланс самого голоса под выбранный тип микрофона: добавляет плотность и чёткость речи, сглаживает слоги по динамике и смягчает свистящие звуки («с», «ц», «ш»).");

        AddB(m, "sl_sil",
            "Καθαρισμός παύσεων", "Заглушаване в паузите", "Stišavanje u stankama", "Utišanje premorov",
            "Pauzių prislopinimas", "Paužu klusināšana", "Pauside summutamine", "Taukojen vaimennus",
            "Pausdämpning", "Pausedæmpning", "Tnaqqis fil-Pawżi", "Maolú Ciúinis",
            "Приглушение пауз");

        AddB(m, "sl_sil_desc",
            "Μειώνει ομαλά τον υπολειπόμενο βόμβο δωματίου, πληκτρολόγιο και αναπνοές όταν σωπαίνετε, χωρίς να κόβει τις λέξεις.",
            "Плавно премахва остатъчното шумолене, дишане и тих брум на стаята, когато мълчите, без да изрязва началото и края на думите.",
            "Glatko utišava preostali šum sobe, tipkovnicu i disanje dok šutite, bez rezanja početaka i završetaka riječi.",
            "Gladko utiša preostali šum prostora, tipkovnico in dihanje, ko molčite, brez rezanja začetkov in koncev besed.",
            "Sklandžiai pašalina likutinį kambario gaudesį, klaviatūrą ir kvėpavimą, kai tylite, nenukirpdamas žodžių pradžios ir pabaigos.",
            "Plūstoši samazina atlikušo telpas troksni, tastatūras klikšķus un elpu klusuma laikā, neapgriežot vārdu sākumu un beigas.",
            "Summutab vaikuse ajal sujuvalt ruumisumina, klaviatuuriklõpsud ja hingamise ilma sõnade algust ja lõppu lõikamata.",
            "Vaimentaa pehmeästi huoneen pohjakohinan, näppäimistön ja hengityksen ollessasi hiljaa leikkaamatta sanojen reunoja.",
            "Dämpar mjukt kvarvarande rumsbrum, tangentbord och andning när du är tyst utan att klippa ordens början eller slut.",
            "Dæmper blødt resterende rumstøj, tastaturklik og vejrtrækning, når du er stille, uden at klippe ordene af.",
            "Inaqqas bil-mod il-ħoss tal-kamra, it-tastiera u n-nifs meta tkun sieket mingħajr ma jaqta' l-kliem.",
            "Maolaíonn sé go réidh crónán an tseomra, cliceanna méarchláir agus análú nuair a bhíonn tú ciúin gan focail a ghearradh.",
            "Плавно убирает остаточный шорох, дыхание и тихий гул комнаты, когда вы молчите, не обрезая начала и окончания слов.");

        AddB(m, "sl_gain",
            "Ενίσχυση εξόδου (Gain)", "Усилване (Gain)", "Izlazno pojačanje (Gain)", "Izhodno ojačanje (Gain)",
            "Stiprinimas (Gain)", "Pastiprinājums (Gain)", "Väljundvõimendus (Gain)", "Ulostulon vahvistus (Gain)",
            "Utgångsförstärkning (Gain)", "Udgangsforstærkning (Gain)", "Qawwa tal-Output (Gain)", "Neartú Aschuir (Gain)",
            "Усиление (Gain)");

        AddB(m, "sl_gain_desc",
            "Χειροκίνητη ρύθμιση της τελικής έντασης μικροφώνου (σε dB) που στέλνεται σε Discord, παιχνίδια και κλήσεις.",
            "Ръчно регулиране на крайната сила на микрофона (в dB), изпращана към Discord, игри и разговори след обработката.",
            "Ručno podešavanje konačne glasnoće mikrofona (u dB) koja ide u Discord, igre i pozive nakon obrade.",
            "Ročna nastavitev končne glasnosti mikrofona (v dB), poslane v Discord, igre in klice po obdelavi.",
            "Rankinis galutinio mikrofono garsumo (dB), siunčiamo į „Discord“, žaidimus ir skambučius, reguliavimas.",
            "Manuāla gala mikrofona skaļuma (dB) regulēšana, kas tiek sūtīta uz Discord, spēlēm un zvaniem.",
            "Lõpliku mikrofoni helitugevuse (dB) käsitsi reguleerimine Discordi, mängude ja kõnede jaoks.",
            "Discordiin, peleihin ja puheluihin lähtevän lopullisen mikrofonivoimakkuuden (dB) manuaalinen säätö.",
            "Manuell justering av den slutliga mikrofonvolymen (i dB) som skickas till Discord, spel och samtal.",
            "Manuel justering af den endelige mikrofonlydstyrke (i dB) sendt til Discord, spil og opkald.",
            "Aġġustament manwali tal-volum finali tal-mikrofonu (f'dB) mibgħut lil Discord, logħob u telefonati.",
            "Coigeartú láimhe ar airde dheiridh an mhicreafóin (i dB) a sheoltar chuig Discord, cluichí agus glaonna.",
            "Ручная регулировка итоговой громкости микрофона (в дБ), уходящей в Discord, игры и звонки после всей обработки.");

        AddB(m, "chk_tray",
            "Ελαχιστοποίηση στην περιοχή ειδοποιήσεων κατά το κλείσιμο του παραθύρου",
            "Минимизиране в системния трей при затваряне на прозореца",
            "Minimiziraj u traku sustava pri zatvaranju prozora",
            "Pomanjšaj v sistemsko vrstico ob zaprtju okna",
            "Sumažinti į sistemos dėklą uždarant langą",
            "Minimizēt sistēmas joslā, aizverot logu",
            "Minimeeri süsteemisalve akna sulgemisel",
            "Pienennä ilmoitusalueelle ikkunaa suljettaessa",
            "Minimera till systemfältet när fönstret stängs",
            "Minimer til systembakken, når vinduet lukkes",
            "Imminimizza fit-tray tas-sistema meta tagħlaq it-tieqa",
            "Íoslaghdaigh go dtí tráidire an chórais nuair a dhúntar an fhuinneog",
            "Сворачивать в область уведомлений при закрытии окна");

        AddB(m, "lbl_autoswitch",
            "Κλείνοντας το παράθυρο, το SoloVoice AI συνεχίζει να λειτουργεί στον δίσκο συστήματος. Το εικονικό μικρόφωνο ενεργοποιείται αυτόματα και επανέρχεται κατά την έξοδο.",
            "При затваряне с кръстчето програмата продължава да работи в трея до часовника. Виртуалният микрофон се включва автоматично и се връща към физическия при изход.",
            "Zatvaranjem prozora SoloVoice AI nastavlja raditi u traci sustava. Virtualni mikrofon uključuje se automatski pri pokretanju i vraća na fizički pri izlazu.",
            "Ob zaprtju okna SoloVoice AI še naprej deluje v sistemski vrstici. Navidezni mikrofon se samodejno vklopi ob zagonu in ob izhodu povrne na fizičnega.",
            "Uždarius langą, „SoloVoice AI“ toliau veikia sistemos dėkle. Virtualus mikrofonas įjungiamas automatiškai paleidus ir grąžinamas į įprastą išėjus.",
            "Aizverot logu, SoloVoice AI turpina darboties sistēmas joslā. Virtuālais mikrofons tiek ieslēgts automātiski un atjaunots uz fizisko izejot.",
            "Akna sulgemisel jääb SoloVoice AI tööle süsteemisalve. Virtuaalmikrofon määratakse käivitamisel automaatselt ja taastatakse väljumisel.",
            "Ikkunan sulkeminen jättää SoloVoice AI:n käyntiin ilmoitusalueelle. Virtuaalimikrofoni kytkeytyy automaattisesti ja palautuu oikeaan mikrofoniin poistuttaessa.",
            "När fönstret stängs fortsätter SoloVoice AI att köras i systemfältet. Den virtuella mikrofonen aktiveras automatiskt och återställs vid avslut.",
            "Når vinduet lukkes, kører SoloVoice AI videre i systembakken. Den virtuelle mikrofon aktiveres automatisk ved start og gendannes ved afslutning.",
            "Meta tagħlaq it-tieqa, SoloVoice AI jibqa' jaħdem fit-tray. Il-mikrofonu virtwali jinxtegħel awtomatikament u jerġa' lura għan-normal meta toħroġ.",
            "Nuair a dhúntar an fhuinneog, leanann SoloVoice AI ag rith sa tráidire córais. Socraítear an micreafón fíorúil go huathoibríoch agus athchóirítear é ar scor.",
            "При закрытии на крестик программа продолжает работать в трее у часов. Виртуальный микрофон включается в Windows автоматически при запуске и возвращается на обычный при выходе.");

        // Voice Changer (12 Presets)
        AddB(m, "vc_hdr",
            "Επιλέξτε έτοιμο φωνητικό εφέ (όλα είναι προρυθμισμένα και ενεργοποιούνται με ένα κλικ):",
            "Изберете готов гласов ефект (всички ефекти са настроени по подразбиране и работят с един клик):",
            "Odaberite gotov glasovni efekt (svi su efekti tvornički podešeni za rad jednim klikom):",
            "Izberite pripravljen glasovni učinek (vsi učinki so prednastavljeni za vklop z enim klikom):",
            "Pasirinkite paruoštą balso efektą (visi efektai suderinti pagal numatytuosius nustatymus vienu spustelėjimu):",
            "Izvēlieties gatavu balss efektu (visi efekti ir iepriekš noregulēti lietošanai ar vienu klikšķi):",
            "Valige valmis hääleefekt (kõik efektid on vaikimisi häälestatud ühe klõpsuga kasutamiseks):",
            "Valitse valmis äänitehoste (kaikki esiasetukset on viritetty valmiiksi yhdellä napsautuksella):",
            "Välj en färdig rösteffekt (alla effekter är förinställda för direkt användning med ett klick):",
            "Vælg en færdig stemmeeffekt (alle effekter er forudindstillet til brug med ét klik):",
            "Agħżel effett tal-vuċi lest (l-effetti kollha huma ssettjati awtomatikament bi klikk waħda):",
            "Roghnaigh éifeacht gutha réidh le húsáid (tá gach réamhshocrú tiúnta le haghaidh aon chliceáil amháin):",
            "Выберите готовый голосовой эффект (все эффекты уже настроены по умолчанию и работают в один клик):");

        AddB(m, "btn_vc_reset",
            "↺ Κανονική φωνή", "↺ Нормален глас", "↺ Normalan glas", "↺ Običajen glas", "↺ Įprastas balsas", "↺ Parasta balss", "↺ Tavaline hääl", "↺ Normaali ääni",
            "↺ Normal röst", "↺ Normal stemme", "↺ Vuċi Normali", "↺ Gnáthghuth", "↺ Обычный голос");

        AddB(m, "vc_on_title",
            "ΜΕΤΑΤΡΟΠΕΑΣ ΦΩΝΗΣ: ΕΝΕΡΓΟΣ ({0})", "ГЛАСОВ МОДУЛАТОР: ВКЛЮЧЕН ({0})", "MODULATOR GLASA: UKLJUČEN ({0})", "SPREMINJEVALNIK GLASU: VKLOPLJEN ({0})",
            "BALSO KEITIKLIS: ĮJUNGTAS ({0})", "BALSS MAINĪTĀJS: IESLĒGTS ({0})", "HÄÄLEMUUNDUR: SEES ({0})", "ÄÄNENMUUNNIN: PÄÄLLÄ ({0})",
            "RÖSTFÖRVRÄNGARE: PÅ ({0})", "STEMMEÆNDRER: TIL ({0})", "TIBDIL TAL-VUĊI: MIXGĦUL ({0})", "AISTRITHEOIR GUTHA: AR SIÚL ({0})",
            "МОДУЛЯТОР ГОЛОСА: ВКЛЮЧЁН ({0})");

        AddB(m, "vc_on_sub",
            "Ενεργό εφέ με προεπιλεγμένες ρυθμίσεις (κάντε κλικ για απενεργοποίηση)",
            "Ефектът работи с балансирани настройки по подразбиране (натиснете за изключване)",
            "Efekt aktivan sa zadanim postavkama (kliknite za isključivanje)",
            "Učinek je aktiven s privzetimi nastavitvami (kliknite za izklop)",
            "Efektas veikia su numatytaisiais nustatymais (spustelėkite išjungti)",
            "Efekts darbojas ar noklusējuma iestatījumiem (noklikšķiniet, lai izslēgtu)",
            "Efekt töötab vaikeseadetega (klõpsake väljalülitamiseks)",
            "Tehoste käytössä oletusasetuksilla (napsauta sammuttaaksesi)",
            "Effekt aktiv med standardinställningar (klicka här för att stänga av)",
            "Effekt aktiv med standardindstillinger (klik her for at slå fra)",
            "Effett attiv bis-settings default (ikklikkja biex titfi)",
            "Éifeacht ghníomhach le socruithe réamhshocraithe (cliceáil chun múchadh)",
            "Эффект работает со сбалансированными настройками по умолчанию (нажмите, чтобы выключить)");

        AddB(m, "vc_off_title",
            "ΜΕΤΑΤΡΟΠΕΑΣ ΦΩΝΗΣ: ΑΝΕΝΕΡΓΟΣ", "ГЛАСОВ МОДУЛАТОР: ИЗКЛЮЧЕН", "MODULATOR GLASA: ISKLJUČEN", "SPREMINJEVALNIK GLASU: IZKLOPLJEN",
            "BALSO KEITIKLIS: IŠJUNGTAS", "BALSS MAINĪTĀJS: IZSLĒGTS", "HÄÄLEMUUNDUR: VÄLJAS", "ÄÄNENMUUNNIN: POIS PÄÄLTÄ",
            "RÖSTFÖRVRÄNGARE: AV", "STEMMEÆNDRER: FRA", "TIBDIL TAL-VUĊI: MITFI", "AISTRITHEOIR GUTHA: MÚCHTA",
            "МОДУЛЯТОР ГОЛОСА: ВЫКЛЮЧЕН");

        AddB(m, "vc_off_sub",
            "Επιλέξτε οποιοδήποτε εφέ παρακάτω — όλα είναι έτοιμα προς χρήση",
            "Изберете произволен образ по-долу — настройките са готови по подразбиране",
            "Odaberite bilo koji efekt ispod — svi su unaprijed podešeni",
            "Izberite poljuben učinek spodaj — vsi so prednastavljeni",
            "Pasirinkite bet kurį efektą žemiau — visi paruošti naudojimui",
            "Izvēlieties jebkuru efektu zemāk — visi ir gatavi lietošanai",
            "Valige allpool mõni efekt — kõik on kohe kasutusvalmis",
            "Valitse mikä tahansa tehoste alta — kaikki ovat käyttövalmiita",
            "Klicka på valfri effekt nedan — alla är färdiginställda",
            "Klik på en effekt nedenfor — alle er klar til brug",
            "Agħżel kwalunkwe effett hawn taħt — kollha lesti għall-użu",
            "Cliceáil aon réamhshocrú thíos — tá gach ceann réidh le húsáid",
            "Выберите любой готовый образ ниже — настройки уже подобраны по умолчанию");

        AddB(m, "vc1_t", "🧔 Βαρύτονος", "🧔 Дълбок баритон", "🧔 Duboki bariton", "🧔 Globok bariton", "🧔 Žemas baritonas", "🧔 Dziļš baritons", "🧔 Madal bariton", "🧔 Matala baritoni", "🧔 Djup baryton", "🧔 Dyb baryton", "🧔 Baritonu Fond", "🧔 Baratóin Doimhin", "🧔 Низкий баритон");
        AddB(m, "vc1_s", "Ζεστή βαθιά ανδρική χροιά", "Дълбок кадифен мъжки тембър", "Topao duboki muški glas", "Topel globok moški glas", "Sodrus žemas vyriškas tembras", "Silts dziļš vīriešu tembrs", "Soe sügav meeshääl", "Lämmin matala miesääni", "Varm djup mansröst", "Varm dyb manderøst", "Vuċi maskili sħuna u fonda", "Guth firinscneach te doimhin", "Глубокий бархатный мужской тембр");

        AddB(m, "vc2_t", "🎙 Ραδιοφωνικός παραγωγός", "🎙 Радиоводещ", "🎙 Radijski voditelj", "🎙 Radijski voditelj", "🎙 Radijo diktorius", "🎙 Radio diktors", "🎙 Raadiosaatejuht", "🎙 Radiojuontaja", "🎙 Radiopratare", "🎙 Radiovært", "🎙 Preżentatur tar-Radju", "🎙 Craoltóir Raidió", "🎙 Радиоведущий");
        AddB(m, "vc2_s", "Πλούσια φωνή στούντιο FM", "Плътен дикторски глас от FM студио", "Pun studijski glas FM radija", "Poln studijski glas FM radia", "Sodrus FM studijos diktoriaus balsas", "Bagātīga FM studijas balss", "Rikkalik FM-stuudio hääl", "Täyteläinen FM-studioääni", "Fyllig FM-studioröst", "Fyldig FM-studiestemme", "Vuċi rikka ta' studjo FM", "Guth saibhir stiúideo FM", "Плотный дикторский голос FM-студии");

        AddB(m, "vc3_t", "👹 Άρχοντας του σκότους", "👹 Господар на мрака", "👹 Gospodar tame", "👹 Gospodar teme", "👹 Tamsos valdovas", "👹 Tumsas pavēlnieks", "👹 Pimeduse isand", "👹 Pimeyden valtias", "👹 Mörkrets härskare", "👹 Mørkets fyrste", "👹 Sid id-Dlam", "👹 Tiarna an Dorchadais", "👹 Повелитель тьмы");
        AddB(m, "vc3_s", "Δαιμονικό μπάσο με υπο-οκτάβα", "Демоничен бас със суб-октава", "Demonski bas sa suboktavom", "Demonski bas s suboktavo", "Demoniškas bosas su suboktava", "Dēmonisks bass ar suboktāvu", "Deemonlik bass suboktaaviga", "Demoninen basso alaoktaavilla", "Demonisk bas med suboktav", "Dæmonisk bas med suboktav", "Bass demoniku b'sub-ottava", "Dord deamhnach le fo-ochtach", "Демонический бас с суб-октавой");

        AddB(m, "vc4_t", "🐿 Σκιουράκι (Ήλιο)", "🐿 Катеричок (Хелий)", "🐿 Vjeverica (Helij)", "🐿 Veverička (Helij)", "🐿 Burundukas (Helis)", "🐿 Burunduks (Hēlijs)", "🐿 Vöötorav (Heelium)", "🐿 Pikkuorava (Helium)", "🐿 Jordekorre (Helium)", "🐿 Jordegern (Helium)", "🐿 Chipmunk (Elju)", "🐿 Iora Rua (Héiliam)", "🐿 Бурундук (Гелий)");
        AddB(m, "vc4_s", "Παιχνιδιάρικη ψηλή φωνή κινουμένων σχεδίων", "Весел анимационен висок глас", "Veseli visoki crtani glas", "Igriv visok risani glas", "Žaismingas aukštas animacinis balsas", "Jautra augsta multfilmu balss", "Lõbus kõrge multifilmihääl", "Hauska korkea heliumääni", "Lekfull ljus heliumröst", "Sjov lys heliumstemme", "Vuċi għolja u divertenti", "Guth ard spraíúil héiliam", "Весёлый мультяшный высокий голос");

        AddB(m, "vc5_t", "🌸 Ψηλή φωνή", "🌸 Висок глас", "🌸 Visoki glas", "🌸 Visok glas", "🌸 Aukštas balsas", "🌸 Augsta balss", "🌸 Kõrge hääl", "🌸 Korkea ääni", "🌸 Ljus röst", "🌸 Lys stemme", "🌸 Vuċi Għolja", "🌸 Guth Ard", "🌸 Высокий голос");
        AddB(m, "vc5_s", "Ομαλά υψωμένος φωτεινός τόνος", "Меко повишаване на тона", "Glatko podignut svijetli ton", "Mehko zvišan svetel ton glasu", "Švelniai pakeltas šviesus tonas", "Maigi paaugstināts gaišs tonis", "Pehmelt kõrgendatud hele toon", "Pehmeästi korotettu kirkas sävy", "Mjukt höjd ljus röstklang", "Blødt hævet lys stemmeklang", "Ton tal-vuċi ogħla u naturali", "Ton gutha ardaithe go réidh", "Мягкое повышение тона без писка");

        AddB(m, "vc6_t", "🤖 Ρομπότ Σάιμποργκ", "🤖 Киборг-робот", "🤖 Kiborg robot", "🤖 Kiborg robot", "🤖 Kiborgas robotas", "🤖 Kiborgs robots", "🤖 Küborg-robot", "🤖 Kyborgirobotti", "🤖 Cyborg-robot", "🤖 Cyborg-robot", "🤖 Robot Cyborg", "🤖 Róbat Cyborg", "🤖 Киборг-робот");
        AddB(m, "vc6_s", "Συνθετική μεταλλική φωνή ρομπότ", "Синтетичен метален глас", "Sintetički metalni glas robota", "Sintetični kovinski glas robota", "Sintetinis metalinis roboto balsas", "Sintētiska metāliska robota balss", "Sünteetiline metalne robotihääl", "Synteettinen metallinen robottiääni", "Syntetisk metallisk robotröst", "Syntetisk metallisk robotstemme", "Vuċi metallika sintetika", "Guth miotalach sintéiseach", "Синтетический металлический голос");

        AddB(m, "vc7_t", "📻 Ασύρματος", "📻 Тактическа радиостанция", "📻 Taktička radiostanica", "📻 Taktična postaja", "📻 Racija", "📻 Rācija", "📻 Raadiosaatja", "📻 Radiopuhelin", "📻 Komradio", "📻 Walkie-talkie", "📻 Radju Tattiku", "📻 Raidió Oirbheartaíochta", "📻 Рация спецназа");
        AddB(m, "vc7_s", "Επικοινωνία ασυρμάτου με παράσιτα", "Радиовръзка с леки смущения", "Walkie-talkie veza sa šumom", "Radijska zveza z rahlim šumom", "Radijo ryšys su lengvais trukdžiais", "Rācijas sakari ar vieglu troksni", "Raadioside kerge sahinaga", "Radiopuhelin pienellä kohinalla", "Walkie-talkie med lätt radiobrus", "Walkie-talkie med let radiostøj", "Trażmissjoni tar-radju bi ħoss statiku", "Craoladh walkie-talkie le torann raidió", "Тактическая радиосвязь с помехами");

        AddB(m, "vc8_t", "☎️ Παλιό τηλέφωνο", "☎️ Стар телефон", "☎️ Stari telefon", "☎️ Star telefon", "☎️ Senas telefonas", "☎️ Vecais telefons", "☎️ Vana telefon", "☎️ Lankapuhelin", "☎️ Gammal telefon", "☎️ Gammel telefon", "☎️ Telefown Antik", "☎️ Seanguthán", "☎️ Старый телефон");
        AddB(m, "vc8_s", "Κλασικός ήχος τηλεφώνου δεκαετίας '90", "Звук на ретро слушалка от 90-те", "Zvuk klasične slušalice iz 90-ih", "Zvok klasične slušalke iz 90-ih", "90-ųjų laidinio telefono garsas", "90. gadu klausules skaņa", "90ndate lauatelefoni heli", "90-luvun lankapuhelinääni", "Klassiskt 90-tals telefonljud", "Klassisk 90'er fastnettelefon", "Ħoss klassiku tat-telefown tas-snin 90", "Fuaim líne gutháin ó na 90idí", "Звук ретро-трубки из 90-х");

        AddB(m, "vc9_t", "📢 Μεγάφωνο", "📢 Мегафон", "📢 Megafon", "📢 Megafon", "📢 Megafonas", "📢 Megafons", "📢 Megafon", "📢 Megafoni", "📢 Megafon", "📢 Megafon", "📢 Megafonu", "📢 Meigeafón", "📢 Мегафон");
        AddB(m, "vc9_s", "Εξωτερικό ηχείο με ηχώ", "Уличен високоговорител с ехо", "Ulični razglas s jekom", "Ulični zvočnik z odmevom", "Gatvės garsiakalbis su aidu", "Ielas skaļrunis ar atbalsi", "Tänavavaljuhääldi kajaga", "Kovaääninen ulkokaiulla", "Gatuhögtalare med eko", "Gadehøjttaler med ekko", "Spiker ta' barra bl-eku", "Callaire sráide le macalla", "Уличный громкоговоритель с эхом");

        AddB(m, "vc10_t", "🗿 Γίγαντας σπηλιάς", "🗿 Великан в пещера", "🗿 Div u špilji", "🗿 Velikan v jami", "🗿 Urvo milžinas", "🗿 Alas milzis", "🗿 Koopahiiglane", "🗿 Luolajätti", "🗿 Grottjätte", "🗿 Hulekæmpe", "🗿 Ġgant tal-Għar", "🗿 Fathach Uaimhe", "🗿 Великан в пещере");
        AddB(m, "vc10_s", "Βαθύ μπάσο με αντήχηση σπηλιάς", "Масивен бас и ехо от подземие", "Snažan bas i jeka podzemlja", "Mogočen bas in jamski odmev", "Galingas bosas ir urvo aidas", "Spēcīgs bass un alas atbalss", "Võimas bass ja koopakaja", "Jylisevä basso ja luolakaiku", "Mäktig bas med grotteko", "Mægtig bas med huleklang", "Vuċi fonda b'eku ta' għar", "Guth dordmhar i bpluais", "Массивный бас и эхо подземелья");

        AddB(m, "vc11_t", "👽 Εξωγήινος", "👽 Извънземен", "👽 Izvanzemaljac", "👽 Nezemljan", "👽 Ateivis", "👽 Citplanētietis", "👽 Tulnukas", "👽 Avaruusolento", "👽 Utomjording", "👽 Rumvæsen", "👽 Aljen UFO", "👽 Eachtardhomhanda", "👽 Пришелец");
        AddB(m, "vc11_s", "Διαστημικό βιμπράτο UFO", "Космическо вибрато на НЛО", "Svemirski vibrato i jeka NLO-a", "Vesoljski vibrato NLP", "Kosminis NSO vibrato efektas", "Kosmisks NLO vibrato", "Ulmeline UFO vibraato", "Sci-fi-vibrato ja avaruuskaiku", "Sci-fi-vibrato och rymdeko", "Sci-fi-vibrato og rumekko", "Vibrato spazjali tax-xjenza fizzjoni", "Creathadh spáis ficsean eolaíochta", "Космическое частотное вибрато НЛО");

        AddB(m, "vc12_t", "👻 Φάντασμα", "👻 Призрак", "👻 Duh", "👻 Duh", "👻 Vaiduoklis", "👻 Spoks", "👻 Kummitus", "👻 Aave", "👻 Spöke", "👻 Spøgelse", "👻 Fatat", "👻 Taibhse", "👻 Призрак");
        AddB(m, "vc12_s", "Απόκοσμη φωνή με παγωμένη ηχώ", "Отвъден глас със студено ехо", "Sablasni glas s hladnom jekom", "Srhljiv glas z mrzlim odmevom", "Šiurpus balsas su šaltu aidu", "Spocīga balss ar aukstu atbalsi", "Kõhe kummitushääl pika kajaga", "Aavemainen ääni pitkällä kaiulla", "Kuslig spökröst med långt eko", "Uhyggelig spøgelsesstemme med ekko", "Vuċi spettrali b'eku kiesaħ", "Guth scanrúil le macalla fada", "Потусторонний голос с холодным эхом");

        // Cable Setup Modal & VB-Cable Messages
        AddB(m, "cbl_mod_hdr",
            "Ρύθμιση εικονικού καλωδίου ήχου", "Настройка на виртуален аудиокабел", "Postavljanje virtualnog audiokabela", "Nastavitev navideznega zvočnega kabla",
            "Virtualaus garso kabelio sąranka", "Virtuālā audio kabeļa iestatīšana", "Virtuaalse helikaabli seadistamine", "Virtuaalisen äänikaapelin asennus",
            "Konfiguration av virtuell ljudkabel", "Opsætning af virtuelt lydkabel", "Setup tal-Kejbil tal-Awdjo Virtwali", "Socrú Cábla Fuaime Fíorúil",
            "Настройка виртуального аудиокабеля");

        AddB(m, "btn_inst_vb", "Εγκατάσταση VB-Cable", "Инсталирай VB-Cable", "Instaliraj VB-Cable", "Namesti VB-Cable", "Įdiegti VB-Cable", "Instalēt VB-Cable", "Installi VB-Cable", "Asenna VB-Cable", "Installera VB-Cable", "Installer VB-Cable", "Installa VB-Cable", "Suiteáil VB-Cable", "Установить VB-Cable");
        AddB(m, "btn_cfg_win", "Ρύθμιση ήχου Windows", "Настрой звука на Windows", "Podesi zvuk Windowsa", "Nastavi zvok Windows", "Konfigūruoti Windows garsą", "Konfigurēt Windows skaņu", "Seadista Windowsi heli", "Määritä Windows-ääni", "Konfigurera Windows-ljud", "Konfigurer Windows-lyd", "Ikkonfigura Windows Audio", "Cumraigh Fuaim Windows", "Настроить звук Windows");
        AddB(m, "btn_snd_cpl", "Ρυθμίσεις ήχου", "Звукови настройки", "Postavke zvuka", "Nastavitve zvoka", "Garso nustatymai", "Skaņas iestatījumi", "Heliseaded", "Ääniasetukset", "Ljudinställningar", "Lydindstillinger", "Settings tal-Ħoss", "Socruithe Fuaime", "Параметры звука");
        AddB(m, "btn_rest_mic", "Επαναφορά μικροφώνου", "Върни обикновения микрофон", "Vrati zadani mikrofon", "Obnovi privzeti mikrofon", "Atkurti įprastą mikrofoną", "Atjaunot parasto mikrofonu", "Taasta vaikemikrofon", "Palauta oletusmikrofoni", "Återställ fysisk mikrofon", "Gendan fysisk mikrofon", "Irrestawra l-Mikrofonu", "Athchóirigh an Micreafón", "Вернуть обычный микрофон");

        AddB(m, "cbl_step2_t",
            "2. Χρήση σε εφαρμογές επικοινωνίας και παιχνίδια", "2. Използване в приложения за връзка и игри", "2. Korištenje u aplikacijama i igrama", "2. Uporaba v komunikacijskih aplikacijah in igrah",
            "2. Naudojimas pokalbių programose ir žaidimuose", "2. Izmantošana saziņas lietotnēs un spēlēs", "2. Kasutamine suhtlusrakendustes ja mängudes", "2. Käyttö viestintäsovelluksissa ja peleissä",
            "2. Användning i röstchatt och spel", "2. Brug i kommunikationsapps og spil", "2. Użu f'Apps tal-Komunikazzjoni u Logħob", "2. Úsáid in Aipeanna Cumarsáide & Cluichí",
            "2. Использование в приложениях связи и играх");

        AddB(m, "cbl_step2_b",
            "1. Στις ρυθμίσεις ήχου (Discord, Zoom, Teams, παιχνίδια), αφήστε την είσοδο σε «Προεπιλογή» ή επιλέξτε «CABLE Output».\n2. Για πιο φυσικό ήχο, απενεργοποιήστε την ενσωματωμένη καταστολή θορύβου (π.χ. Krisp στο Discord), αφού το φιλτράρισμα γίνεται ήδη από το SoloVoice AI.",
            "1. В звуковите настройки (Discord, Zoom, Teams или игри) оставете входното устройство на „По подразбиране“ или изберете „CABLE Output“.\n2. За най-чист и естествен глас изключете вграденото шумопотискане (напр. Krisp в Discord), тъй като обработката вече се извършва от SoloVoice AI.",
            "1. U postavkama zvuka (Discord, Zoom, Teams ili igre) ostavite ulaz na „Zadano” ili odaberite „CABLE Output”.\n2. Za najčišći glas isključite ugrađeno uklanjanje buke (npr. Krisp u Discordu), jer filtriranje već obavlja SoloVoice AI.",
            "1. V zvočnih nastavitvah (Discord, Zoom, Teams ali igre) pustite vhodno napravo na »Privzeto« ali izberite »CABLE Output«.\n2. Za najčistejši glas izklopite vgrajeno odpravljanje šuma (npr. Krisp v Discordu), saj filtriranje že izvaja SoloVoice AI.",
            "1. Garso nustatymuose („Discord“, „Zoom“, „Teams“ ar žaidimuose) palikite įvestį „Numatytasis“ arba pasirinkite „CABLE Output“.\n2. Natūraliausiam balsui išjunkite programėlės triukšmo slopinimą (pvz., „Krisp“ programoje „Discord“), nes filtravimą jau atlieka „SoloVoice AI“.",
            "1. Skaņas iestatījumos (Discord, Zoom, Teams vai spēlēs) atstājiet ievadi “Noklusējuma” vai izvēlieties “CABLE Output”.\n2. Vislabākajai kvalitātei izslēdziet iebūvēto trokšņu slāpēšanu (piem., Krisp iekš Discord), jo apstrādi jau veic SoloVoice AI.",
            "1. Jätke suhtlusrakenduse või mängu (Discord, Zoom, Teams) heliseadetes sisendiks „Vaikimisi” või valige „CABLE Output”.\n2. Parima kvaliteedi jaoks lülitage sisseehitatud mürasummutus (nt Krisp Discordis) välja, sest SoloVoice AI juba filtreerib teie häält.",
            "1. Jätä sovelluksen tai pelin (Discord, Zoom, Teams, Steam) ääniasetuksissa tulolaitteeksi ”Oletus” tai valitse ”CABLE Output”.\n2. Parhaan äänenlaadun saat poistamalla sovelluksen oman melunvaimennuksen (esim. Discord Krisp) käytöstä.",
            "1. Lämna inmatningsenheten på ”Standard” eller välj ”CABLE Output” i ljudinställningarna (Discord, Zoom, Teams, spel).\n2. För renast ljud, stäng av inbyggd brusreducering (t.ex. Krisp i Discord) eftersom SoloVoice AI redan isolerar din röst.",
            "1. Lad inputenheden stå på 'Standard' eller vælg 'CABLE Output' i lydindstillingerne (Discord, Zoom, Teams, spil).\n2. Slå indbygget støjreduktion (f.eks. Krisp i Discord) fra for den reneste stemmekvalitet.",
            "1. Fis-settings tal-awdjo (Discord, Zoom, Teams, logħob), ħalli l-Input fuq 'Default' jew agħżel 'CABLE Output'.\n2. Għall-aħjar kwalità, itfi t-tnaqqis tal-istorbju integrat (bħal Krisp f'Discord).",
            "1. I socruithe fuaime (Discord, Zoom, Teams, cluichí), fág an Gléas Ionchuir ar 'Réamhshocrú' nó roghnaigh 'CABLE Output'.\n2. Chun an guth is glaine a fháil, díchumasaigh cosc torainn ionsuite (mar Krisp i Discord).",
            "1. В настройках звука (Discord, Zoom, Teams или игр) оставьте устройство ввода «По умолчанию» (Default) или выберите «CABLE Output».\n2. Для наиболее естественного звучания рекомендуется отключить встроенное шумоподавление мессенджера (например, Krisp в Discord) и автоопределение порога чувствительности, так как обработку уже выполняет SoloVoice AI.");

        AddB(m, "btn_vb_site", "Επίσημος ιστότοπος (vb-audio.com)", "Официален сайт (vb-audio.com)", "Službena stranica (vb-audio.com)", "Uradna stran (vb-audio.com)", "Oficiali svetainė (vb-audio.com)", "Oficiālā vietne (vb-audio.com)", "Ametlik veebisait (vb-audio.com)", "Virallinen sivusto (vb-audio.com)", "Officiell webbplats (vb-audio.com)", "Officiel hjemmeside (vb-audio.com)", "Sit Uffiċjali (vb-audio.com)", "Suíomh Oifigiúil (vb-audio.com)", "Официальный сайт vb-audio.com");
        AddB(m, "btn_close", "Κλείσιμο", "Затвори", "Zatvori", "Zapri", "Uždaryti", "Aizvērt", "Sulge", "Sulje", "Stäng", "Luk", "Agħlaq", "Dún", "Закрыть");

        AddB(m, "vb_step1_ok", "1. Το εικονικό καλώδιο ήχου συνδέθηκε", "1. Виртуалният аудиокабел е свързан", "1. Virtualni audiokabel povezan", "1. Navidezni zvočni kabel povezan", "1. Virtualus garso kabelis prijungtas", "1. Virtuālais audio kabelis pievienots", "1. Virtuaalne helikaabel ühendatud", "1. Virtuaalikaapeli yhdistetty", "1. Virtuell ljudkabel ansluten", "1. Virtuelt lydkabel tilsluttet", "1. Kejbil Virtwali Konness", "1. Cábla Fuaime Fíorúil Ceangailte", "1. Виртуальный аудиокабель подключён");
        AddB(m, "vb_step1_inst", "1. Εγκατάσταση εικονικού καλωδίου VB-Cable", "1. Инсталиране на виртуален кабел VB-Cable", "1. Instalacija virtualnog kabela VB-Cable", "1. Namestitev navideznega kabla VB-Cable", "1. Virtualaus kabelio VB-Cable diegimas", "1. Virtuālā kabeļa VB-Cable instalēšana", "1. Virtuaalkaabli VB-Cable installimine", "1. VB-Cable-virtuaalikaapelin asennus", "1. Installera virtuell kabel VB-Cable", "1. Installer virtuelt kabel VB-Cable", "1. Installa l-Kejbil Virtwali VB-Cable", "1. Suiteáil Cábla Fíorúil VB-Cable", "1. Установка виртуального аудиокабеля VB-Cable");
        AddB(m, "vb_stat_ok", "Ο επεξεργασμένος ήχος δρομολογείται αυτόματα στο εικονικό μικρόφωνο.", "Обработеният звук автоматично се предава към виртуалния микрофон.", "Obrađeni zvuk automatski se šalje u virtualni mikrofon.", "Obdelan zvok se samodejno usmeri v navidezni mikrofon.", "Apdorotas garsas automatiškai nukreipiamas į virtualų mikrofoną.", "Apstrādātā skaņa tiek automātiski novirzīta uz virtuālo mikrofonu.", "Töödeldud heli suunatakse automaatselt virtuaalmikrofoni.", "Käsitelty ääni ohjataan automaattisesti virtuaalimikrofoniin.", "Bearbetat ljud skickas automatiskt till den virtuella mikrofonen.", "Behandlet lyd sendes automatisk til den virtuelle mikrofon.", "L-awdjo pproċessat jintbagħat awtomatikament lill-mikrofonu virtwali.", "Seoltar fuaim phróiseáilte chuig an micreafón fíorúil go huathoibríoch.", "Обработанный звук автоматически передаётся в виртуальный микрофон.");
        AddB(m, "vb_stat_dl", "Αυτόματη λήψη και εγκατάσταση του προγράμματος οδήγησης...", "Извършва се автоматично изтегляне и инсталиране на драйвера...", "Automatsko preuzimanje i instalacija upravljačkog programa...", "Samodejno prenašanje in nameščanje gonilnika...", "Automatiškai atsiunčiama ir diegiama tvarkyklė...", "Notiek automātiska draivera lejupielāde un instalēšana...", "Draiveri automaatne allalaadimine ja installimine...", "Ladataan ja asennetaan virtuaaliajuria automaattisesti...", "Laddar ner och installerar drivrutinen automatiskt...", "Henter og installerer driveren automatisk...", "Qed iniżżel u jinstalla d-driver awtomatikament...", "An tiománaí fuaime fíorúil á íoslódáil agus á shuiteáil...", "Выполняется автоматическая загрузка и установка драйвера...");
        AddB(m, "vb_win_ok", "Ο ήχος Windows ρυθμίστηκε: το εικονικό μικρόφωνο είναι ενεργό.", "Звукът на Windows е настроен: виртуалният микрофон е по подразбиране.", "Zvuk Windowsa podešen: virtualni mikrofon je sada zadani ulaz.", "Zvok Windows nastavljen: navidezni mikrofon je privzeti vhod.", "„Windows“ garsas sukonfigūruotas: virtualus mikrofonas aktyvus.", "Windows skaņa konfigurēta: virtuālais mikrofons ir noklusējuma ievade.", "Windowsi heli seadistatud: virtuaalmikrofon on nüüd vaikesissend.", "Windows-ääni määritetty: virtuaalimikrofoni on oletustulo.", "Windows-ljud konfigurerat: virtuell mikrofon är nu standard.", "Windows-lyd konfigureret: virtuel mikrofon er nu standardinput.", "Windows audio kkonfigurat: il-mikrofonu virtwali huwa default.", "Fuaim Windows cumraithe: is é an micreafón fíorúil an t-ionchur réamhshocraithe.", "Настройки звука Windows обновлены: активен виртуальный микрофон.");
        AddB(m, "vb_rest_ok", "Το φυσικό σας μικρόφωνο επανήλθε ως προεπιλεγμένη είσοδος Windows.", "Основният ви физически микрофон е възстановен в Windows.", "Vaš fizički mikrofon vraćen je kao zadani ulaz Windowsa.", "Vaš fizični mikrofon je obnovljen kot privzeti vhod Windows.", "Jūsų fizinis mikrofonas atkurtas kaip numatytasis „Windows“ įrenginys.", "Jūsu fiziskais mikrofons ir atjaunots kā Windows noklusējuma ievade.", "Teie füüsiline mikrofon on taastatud Windowsi vaikesissendiks.", "Fyysinen mikrofonisi on palautettu Windowsin oletustuloksi.", "Din fysiska mikrofon har återställts som standard i Windows.", "Din fysiske mikrofon er gendannet som standard i Windows.", "Il-mikrofonu fiżiku tiegħek ġie rrestawrat bħala default.", "Athchóiríodh do mhicreafón fisiciúil mar ionchur réamhshocraithe Windows.", "В качестве устройства ввода Windows восстановлен ваш основной микрофон.");

        AddB(m, "vb_dl_msg", "Λήψη προγράμματος οδήγησης VB-Cable (~1,3 MB) από τον επίσημο διακομιστή...", "Изтегляне на драйвера VB-Cable (~1,3 MB) от официалния сървър...", "Preuzimanje VB-Cable pogonskog programa (~1,3 MB) sa službenog poslužitelja...", "Prenašanje gonilnika VB-Cable (~1,3 MB) z uradnega strežnika...", "Atsiunčiama „VB-Cable“ tvarkyklė (~1,3 MB) iš oficialaus serverio...", "Lejupielādē VB-Cable draiveri (~1,3 MB) no oficiālā servera...", "VB-Cable draiveri (~1,3 MB) allalaadimine ametlikust serverist...", "Ladataan VB-Cable-ajuria (~1,3 Mt) viralliselta palvelimelta...", "Laddar ner VB-Cable-drivrutin (~1,3 MB) från den officiella servern...", "Henter VB-Cable-driver (~1,3 MB) fra den officielle server...", "Qed iniżżel id-driver VB-Cable (~1.3 MB) mis-server uffiċjali...", "Tiománaí VB-Cable (~1.3 MB) á íoslódáil ón bhfreastalaí oifigiúil...", "Автоматическое скачивание драйвера VB-Cable (~1.3 МБ) с официального сервера...");
        AddB(m, "vb_dl_err", "Αδυναμία λήψης του προγράμματος οδήγησης. Ελέγξτε το διαδίκτυο ή κατεβάστε από το vb-audio.com.", "Неуспешно изтегляне на драйвера. Проверете интернета или изтеглете от vb-audio.com.", "Preuzimanje nije uspjelo. Provjerite internet ili preuzmite s vb-audio.com.", "Prenos gonilnika ni uspel. Preverite internet ali prenesite z vb-audio.com.", "Nepavyko atsisiųsti tvarkyklės. Patikrinkite internetą arba atsisiųskite iš vb-audio.com.", "Neizdevās lejupielādēt draiveri. Pārbaudiet internetu vai lejupielādējiet no vb-audio.com.", "Draiveri allalaadimine ebaõnnestus. Kontrollige internetti või laadige lehelt vb-audio.com.", "Ajurin lataus epäonnistui. Tarkista verkkoyhteys tai lataa osoitteesta vb-audio.com.", "Kunde inte ladda ner drivrutinen. Kontrollera internet eller ladda ner från vb-audio.com.", "Kunne ikke hente driveren. Tjek internetforbindelsen eller hent fra vb-audio.com.", "Ma setax jitniżżel id-driver. Iċċekkja l-internet jew niżżlu minn vb-audio.com.", "Níorbh fhéidir an tiománaí a íoslódáil. Seiceáil an t-idirlíon nó íoslódáil ó vb-audio.com.", "Не удалось скачать драйвер. Проверьте подключение к интернету или скачайте вручную с сайта vb-audio.com.");
        AddB(m, "vb_ext_msg", "Αποσυμπίεση προγράμματος οδήγησης...", "Разархивиране на драйвера...", "Raspakiravanje pogonskog programa...", "Razširjanje gonilnika...", "Išskleidžiama garso tvarkyklė...", "Atarhivē virtuālo audio draiveri...", "Virtuaalse helidraiveri lahtipakkimine...", "Puretaan virtuaaliajuria...", "Packar upp drivrutin...", "Udpakker virtuel lyddriver...", "Qed joħroġ id-driver...", "Tiománaí fuaime fíorúil á bhaint amach...", "Распаковка драйвера виртуального аудиокабеля...");
        AddB(m, "vb_adm_msg", "Εγκατάσταση εικονικού καλωδίου... Εγκρίνετε το αίτημα διαχειριστή Windows.", "Инсталиране на виртуалния кабел... Потвърдете правата на администратор в Windows.", "Instaliranje virtualnog kabela... Potvrdite zahtjev administratora Windowsa.", "Nameščanje navideznega kabla... Potrdite zahtevo skrbnika Windows.", "Diegiamas virtualus kabelis... Patvirtinkite „Windows“ administratoriaus užklausą.", "Instalē virtuālo kabeli... Apstipriniet Windows administratora pieprasījumu.", "Virtuaalkaabli installimine... Kinnitage Windowsi administraatori viip.", "Asennetaan virtuaaliajuria... Hyväksy Windowsin järjestelmänvalvojan pyyntö.", "Installerar drivrutin... Godkänn Windows administratörsfråga.", "Installerer driver... Godkend Windows-administratoranmodningen.", "Qed jinstalla d-driver... Jekk jogħġbok approva t-talba ta' amministratur ta' Windows.", "Tiománaí á shuiteáil... Ceadaigh leid riarthóra Windows le do thoil.", "Установка виртуального аудиокабеля... Подтвердите запрос прав администратора Windows.");
        AddB(m, "vb_done_ok", "Το εικονικό καλώδιο ήχου εγκαταστάθηκε και συνδέθηκε επιτυχώς.", "Виртуалният аудиокабел е успешно инсталиран и свързан.", "Virtualni audiokabel uspješno je instaliran i povezan.", "Navidezni zvočni kabel je uspešno nameščen in povezan.", "Virtualus garso kabelis sėkmingai įdiegtas ir prijungtas.", "Virtuālais audio kabelis veiksmīgi instalēts un pievienots.", "Virtuaalne helikaabel on edukalt installitud ja ühendatud.", "Virtuaalinen äänikaapeli asennettiin ja yhdistettiin onnistuneesti.", "Virtuell ljudkabel installerad och ansluten.", "Virtuelt lydkabel installeret og tilsluttet.", "Il-kejbil tal-awdjo virtwali ġie installat u konness b'suċċess.", "Suiteáladh agus ceanglaíodh an cábla fuaime fíorúil go rathúil.", "Виртуальный аудиокабель успешно установлен и подключён.");
        AddB(m, "vb_done_reboot", "Το πρόγραμμα οδήγησης εγκαταστάθηκε. Επανεκκινήστε τον υπολογιστή αν δεν εμφανίζεται ακόμη.", "Драйверът е инсталиран. Рестартирайте компютъра, ако устройството все още не се показва.", "Pogonski program instaliran. Ponovno pokrenite računalo ako se kabel još ne prikazuje.", "Gonilnik je nameščen. Znova zaženite računalnik, če naprava še ni vidna.", "Tvarkyklė įdiegta. Paleiskite kompiuterį iš naujo, jei įrenginys dar nerodomas.", "Draiveris instalēts. Pārstartējiet datoru, ja ierīce vēl neparādās.", "Draiver installitud. Taaskäivitage arvuti, kui seade veel ei ilmu.", "Ajuri asennettu. Käynnistä tietokone uudelleen, jos kaapeli ei vielä näy.", "Drivrutin installerad. Starta om datorn om den virtuella kabeln inte syns än.", "Driver installeret. Genstart computeren, hvis det virtuelle kabel endnu ikke vises.", "Id-driver ġie installat. Irrestartja l-kompjuter jekk il-kejbil għadu ma jidhirx.", "Tiománaí suiteáilte. Atosaigh do ríomhaire mura bhfeictear an cábla fós.", "Драйвер установлен. Если устройство ещё не появилось в списке, перезагрузите компьютер.");
        AddB(m, "vb_cancelled", "Η εγκατάσταση ακυρώθηκε.", "Инсталацията беше отказана.", "Instalacija je otkazana.", "Namestitev je bila preklicana.", "Diegimas atšauktas.", "Instalēšana tika atcelta.", "Installimine tühistati.", "Asennus peruutettiin.", "Installationen avbröts.", "Installationen blev annulleret.", "L-installazzjoni ġiet ikkanċellata.", "Cealaíodh an tsuiteáil.", "Установка была отменена пользователем.");

        // Tray Menu & Auto-Updater
        AddB(m, "tray_open", "Άνοιγμα SoloVoice AI", "Отвори SoloVoice AI", "Otvori SoloVoice AI", "Odpri SoloVoice AI", "Atidaryti SoloVoice AI", "Atvērt SoloVoice AI", "Ava SoloVoice AI", "Avaa SoloVoice AI", "Öppna SoloVoice AI", "Åbn SoloVoice AI", "Iftaħ SoloVoice AI", "Oscail SoloVoice AI", "Открыть SoloVoice AI");
        AddB(m, "tray_iso", "Εναλλαγή απομόνωσης φωνής", "Вкл / Изкл изолация на глас", "Uklj / Isklj izolaciju glasa", "Vklop / Izklop izolacije glasu", "Įj. / Išj. balso izoliavimą", "Iesl. / Izsl. balss izolāciju", "Lülita hääleisolatsioon sisse/välja", "Ääneneristys Päälle / Pois", "Slå på / av röstisolering", "Slå stemmeisolering til / fra", "Ixgħel / Itfi l-Iżolament", "Scoránaigh Aonrú Gutha", "Вкл / Выкл изоляцию голоса");
        AddB(m, "tray_vc", "Εναλλαγή μετατροπέα φωνής", "Вкл / Изкл гласов модулатор", "Uklj / Isklj modulator glasa", "Vklop / Izklop spreminjevalnika", "Įj. / Išj. balso keitiklį", "Iesl. / Izsl. balss mainītāju", "Lülita häälemuundur sisse/välja", "Äänenmuunnin Päälle / Pois", "Slå på / av röstförvrängare", "Slå stemmeændrer til / fra", "Ixgħel / Itfi t-Tibdil tal-Vuċi", "Scoránaigh Aistritheoir Gutha", "Вкл / Выкл модулятор голоса");
        AddB(m, "tray_exit", "Έξοδος", "Изход", "Izlaz", "Izhod", "Išeiti", "Iziet", "Välju", "Poistu", "Avsluta", "Afslut", "Oħroġ", "Scoir", "Выход");

        AddB(m, "upd_prompt_title",
            "🔔 Διαθέσιμη ενημέρωση: SoloVoice AI v{0}", "🔔 Налично е обновление: SoloVoice AI v{0}", "🔔 Dostupno ažuriranje: SoloVoice AI v{0}", "🔔 Na voljo je posodobitev: SoloVoice AI v{0}",
            "🔔 Galimas atnaujinimas: SoloVoice AI v{0}", "🔔 Pieejams atjauninājums: SoloVoice AI v{0}", "🔔 Uuendus saadaval: SoloVoice AI v{0}", "🔔 Päivitys saatavilla: SoloVoice AI v{0}",
            "🔔 Uppdatering tillgänglig: SoloVoice AI v{0}", "🔔 Opdatering tilgængelig: SoloVoice AI v{0}", "🔔 Aġġornament Disponibbli: SoloVoice AI v{0}", "🔔 Nuashonrú ar Fáil: SoloVoice AI v{0}",
            "🔔 Доступно обновление SoloVoice AI v{0}");

        AddB(m, "upd_prompt_desc",
            "Μια νέα έκδοση (v{0}) είναι διαθέσιμη στο GitHub. Θέλετε ενημέρωση τώρα ή αργότερα; Το προφίλ φωνής και οι ρυθμίσεις σας θα διατηρηθούν.",
            "В GitHub е налична нова версия v{0}. Желаете ли да обновите сега или по-късно? Вашият гласов профил и настройки ще се запазят.",
            "Nova verzija (v{0}) dostupna je na GitHubu. Želite li ažurirati sada ili kasnije? Vaš glasovni profil i postavke ostat će sačuvani.",
            "Na GitHubu je na voljo nova različica (v{0}). Želite posodobiti zdaj ali pozneje? Vaš glasovni profil in nastavitve se ohranijo.",
            "„GitHub“ prieinama nauja versija (v{0}). Atnaujinti dabar ar vėliau? Jūsų balso profilis ir visi nustatymai išliks.",
            "Vietnē GitHub ir pieejama jauna versija (v{0}). Atjaunināt tagad vai vēlāk? Jūsu balss profils un iestatījumi tiks saglabāti.",
            "GitHubis on saadaval uus versioon (v{0}). Kas uuendada kohe või hiljem? Teie hääleprofiil ja seaded säilitatakse.",
            "Uusi versio (v{0}) on saatavilla GitHubissa. Haluatko päivittää nyt vai myöhemmin? Ääniprofiilisi ja asetuksesi säilyvät.",
            "En ny version (v{0}) finns på GitHub. Vill du uppdatera nu eller senare? Din röstprofil och dina inställningar sparas.",
            "En ny version (v{0}) er tilgængelig på GitHub. Vil du opdatere nu eller senere? Din stemmeprofil og indstillinger bevares.",
            "Verżjoni ġdida (v{0}) hija disponibbli fuq GitHub. Tixtieq taġġorna issa jew aktar tard? Il-profil tal-vuċi u s-settings tiegħek jinżammu.",
            "Tá leagan nua (v{0}) ar fáil ar GitHub. Ar mhaith leat nuashonrú anois nó níos déanaí? Coimeádfar do phróifíl gutha agus do shocruithe.",
            "На GitHub вышла новая версия v{0}. Обновить программу сейчас или отложить до следующего запуска? Ваш голосовой профиль и все настройки сохранятся.");

        AddB(m, "upd_dl_title",
            "⬇ Ενημέρωση SoloVoice AI σε v{0}", "⬇ Обновяване на SoloVoice AI до v{0}", "⬇ Ažuriranje SoloVoice AI na v{0}", "⬇ Posodabljanje SoloVoice AI na v{0}",
            "⬇ Atnaujinama „SoloVoice AI“ į v{0}", "⬇ SoloVoice AI atjaunināšana uz v{0}", "⬇ SoloVoice AI uuendamine versioonile v{0}", "⬇ Päivitetään SoloVoice AI versioon v{0}",
            "⬇ Uppdaterar SoloVoice AI till v{0}", "⬇ Opdaterer SoloVoice AI til v{0}", "⬇ Qed Jaġġorna SoloVoice AI għal v{0}", "⬇ SoloVoice AI á Nuashonrú go v{0}",
            "⬇ Обновление SoloVoice AI до v{0}");

        AddB(m, "upd_dl_desc",
            "Λήψη της νέας έκδοσης από το GitHub. Μόλις ολοκληρωθεί, το πρόγραμμα θα ενημερωθεί και θα επανεκκινηθεί διατηρώντας το προφίλ φωνής σας.",
            "Изтегляне на новата версия от GitHub. След приключване програмата ще се обнови и рестартира със запазване на гласовия профил и настройките.",
            "Preuzimanje nove verzije s GitHuba. Po završetku aplikacija će se ažurirati i ponovno pokrenuti uz očuvanje vašeg glasovnog profila.",
            "Prenašanje nove različice z GitHuba. Po končanem prenosu se bo program posodobil in znova zagnal ter ohranil vaš glasovni profil.",
            "Atsiunčiama nauja versija iš „GitHub“. Baigus atsisiuntimą programa automatiškai atsinaujins ir pasileis iš naujo išsaugodama profilį.",
            "Notiek jaunās versijas lejupielāde no GitHub. Pēc tam lietotne tiks atjaunināta un pārstartēta, saglabājot jūsu balss profilu.",
            "Uue versiooni allalaadimine GitHubist. Pärast lõpetamist uuendatakse rakendus ja taaskäivitatakse hääleprofiili säilitades.",
            "Ladataan uutta versiota GitHubista. Valmistuttuaan SoloVoice AI päivittyy ja käynnistyy uudelleen säilyttäen ääniprofiilisi.",
            "Laddar ner den nya versionen från GitHub. När det är klart uppdateras och startas SoloVoice AI om med bibehållen röstprofil.",
            "Henter den nye version fra GitHub. Når den er færdig, opdateres og genstartes SoloVoice AI med din stemmeprofil bevaret.",
            "Qed tniżżel il-verżjoni l-ġdida minn GitHub. Malli tlesti, SoloVoice AI jaġġorna u jerġa' jixgħel filwaqt li jżomm il-profil tiegħek.",
            "An leagan nua á íoslódáil ó GitHub. Nuair a bheidh sé críochnaithe, nuashonróidh SoloVoice AI agus atosóidh sé agus do phróifíl gutha slán.",
            "Идёт скачивание новой версии с GitHub. После загрузки программа сама обновится за пару секунд и перезапустится с сохранением вашего голосового профиля и всех настроек.");

        AddB(m, "upd_conn", "Σύνδεση στο GitHub...", "Свързване с GitHub...", "Povezivanje s GitHubom...", "Povezovanje z GitHubom...", "Jungiamasi prie „GitHub“...", "Savienojas ar GitHub...", "Ühendumine GitHubiga...", "Yhdistetään GitHubiin...", "Ansluter till GitHub...", "Forbinder til GitHub...", "Qed jikkonnettja ma' GitHub...", "Ag ceangal le GitHub...", "Подключение к GitHub...");
        AddB(m, "upd_dl_prog", "Λήψη ενημέρωσης: {0:F1} / {1:F1} MB", "Изтегляне на обновление: {0:F1} / {1:F1} МБ", "Preuzimanje ažuriranja: {0:F1} / {1:F1} MB", "Prenašanje posodobitve: {0:F1} / {1:F1} MB", "Atsiunčiamas atnaujinimas: {0:F1} / {1:F1} MB", "Atjauninājuma lejupielāde: {0:F1} / {1:F1} MB", "Uuenduse allalaadimine: {0:F1} / {1:F1} MB", "Ladataan päivitystä: {0:F1} / {1:F1} Mt", "Laddar ner uppdatering: {0:F1} / {1:F1} MB", "Henter opdatering: {0:F1} / {1:F1} MB", "Qed iniżżel l-aġġornament: {0:F1} / {1:F1} MB", "Nuashonrú á íoslódáil: {0:F1} / {1:F1} MB", "Скачивание обновления: {0:F1} / {1:F1} МБ");
        AddB(m, "upd_done_inst", "Η λήψη ολοκληρώθηκε! Εγκατάσταση και επανεκκίνηση...", "Изтеглянето завърши! Инсталиране и рестартиране...", "Preuzimanje završeno! Instalacija i ponovno pokretanje...", "Prenos končan! Nameščanje in ponovni zagon...", "Atsisiųsta! Diegiama ir paleidžiama iš naujo...", "Lejupielāde pabeigta! Instalēšana un pārstartēšana...", "Allalaadimine valmis! Installimine ja taaskäivitamine...", "Lataus valmis! Asennetaan ja käynnistetään uudelleen...", "Nedladdning klar! Installerar och startar om...", "Download fuldført! Installerer og genstarter...", "It-tniżżil lest! Qed jinstalla u jerġa' jixgħel...", "Íoslódáil críochnaithe! Á shuiteáil agus á atosú...", "Обновление скачано! Установка и перезапуск...");

        AddB(m, "btn_upd_now", "Ενημέρωση τώρα", "Обнови сега", "Ažuriraj sada", "Posodobi zdaj", "Atnaujinti dabar", "Atjaunināt tagad", "Uuenda kohe", "Päivitä nyt", "Uppdatera nu", "Opdater nu", "Aġġorna Issa", "Nuashonraigh Anois", "Обновить сейчас");
        AddB(m, "btn_upd_later", "Ενημέρωση αργότερα", "Обнови по-късно", "Ažuriraj kasnije", "Posodobi pozneje", "Atnaujinti vėliau", "Atjaunināt vēlāk", "Uuenda hiljem", "Päivitä myöhemmin", "Uppdatera senare", "Opdater senere", "Aġġorna Aktar Tard", "Nuashonraigh Níos Déanaí", "Обновить позже");
        AddB(m, "hdr_btn_inst", "⬇ Εγκατάσταση v{0}", "⬇ Инсталирай v{0}", "⬇ Instaliraj v{0}", "⬇ Namesti v{0}", "⬇ Įdiegti v{0}", "⬇ Instalēt v{0}", "⬇ Installi v{0}", "⬇ Asenna v{0}", "⬇ Installera v{0}", "⬇ Installer v{0}", "⬇ Installa v{0}", "⬇ Suiteáil v{0}", "⬇ Установить v{0}");
        AddB(m, "hdr_btn_upd", "⬇ Ενημέρωση σε v{0}", "⬇ Обнови до v{0}", "⬇ Ažuriraj na v{0}", "⬇ Posodobi na v{0}", "⬇ Atnaujinti į v{0}", "⬇ Atjaunināt uz v{0}", "⬇ Uuenda v{0}", "⬇ Päivitä v{0}", "⬇ Uppdatera till v{0}", "⬇ Opdater til v{0}", "⬇ Aġġorna għal v{0}", "⬇ Nuashonraigh go v{0}", "⬇ Обновить до v{0}");
        AddB(m, "upd_notes_hdr", "📋 Τι νέο υπάρχει στην v{0}:", "📋 Какво е новото във v{0}:", "📋 Što je novo u v{0}:", "📋 Kaj je novega v v{0}:", "📋 Kas naujo versijoje v{0}:", "📋 Kas jauns versijā v{0}:", "📋 Mis on uut versioonis v{0}:", "📋 Mitä uutta versiossa v{0}:", "📋 Nyheter i v{0}:", "📋 Nyheder i v{0}:", "📋 X'hemm ġdid f'v{0}:", "📋 Cad atá nua i v{0}:", "📋 Что нового в версии v{0}:");

        // Global Hotkeys & On-Screen HUD Overlay
        AddB(m, "hk_hdr", "⌨ Συντομεύσεις πληκτρολογίου", "⌨ Клавишни комбинации", "⌨ Tipkovni prečaci", "⌨ Tipkovne bližnjice", "⌨ Spartieji klavišai", "⌨ Karstie taustiņi", "⌨ Kiirklahvid", "⌨ Pikanäppäimet", "⌨ Kortkommandon", "⌨ Genvejstaster", "⌨ Shortcuts tat-Tastiera", "⌨ Aicearraí Méarchláir", "⌨ Комбинации клавиш (Горячие клавиши)");
        AddB(m, "hk_desc",
            "Κάντε κλικ σε ένα πεδίο και πατήστε οποιοδήποτε πλήκτρο ή συνδυασμό (λειτουργεί στο παρασκήνιο). Esc ή ✕ για εκκαθάριση:",
            "Щракнете върху бутон и натиснете клавиш или комбинация (работи във фонов режим). Esc или ✕ за изчистване:",
            "Kliknite na gumb i pritisnite bilo koju tipku ili prečac (radi u pozadini). Esc ili ✕ za brisanje:",
            "Kliknite na gumb in pritisnite poljubno tipko ali bližnjico (deluje v ozadju). Esc ali ✕ za izbris:",
            "Spustelėkite mygtuką ir paspauskite bet kurį klavišą ar derinį (veikia fone). Esc arba ✕ — išvalyti:",
            "Noklikšķiniet uz pogas un nospiediet jebkuru taustiņu vai kombināciju (darbojas fonā). Esc vai ✕ — notīrīt:",
            "Klõpsake nuppu ja vajutage suvalist klahvi või kombinatsiooni (töötab taustal). Esc või ✕ tühjendab:",
            "Napsauta painiketta ja paina mitä tahansa näppäintä tai yhdistelmää (toimii taustalla). Esc tai ✕ tyhjentää:",
            "Klicka på en ruta och tryck på valfri tangent eller kombination (fungerar i bakgrunden). Esc eller ✕ rensar:",
            "Klik på et felt og tryk på en tast eller genvej (virker i baggrunden). Esc eller ✕ rydder:",
            "Ikklikkja buttuna u agħfas kwalunkwe buttuna jew shortcut (taħdem fl-isfond). Esc jew ✕ biex tħassar:",
            "Cliceáil cnaipe agus brúigh aon eochair nó aicearra (oibríonn sa chúlra). Esc nó ✕ chun glanadh:",
            "Нажмите на кнопку и задайте любую клавишу или сочетание (работают в фоне поверх всех окон). Esc или ✕ — сбросить:");
        AddB(m, "hk_toggle", "Εναλλαγή απομόνωσης φωνής:", "Вкл / Изкл изолация на глас:", "Uklj / Isklj izolaciju glasa:", "Vklop / Izklop izolacije glasu:", "Įj. / Išj. balso izoliavimą:", "Iesl. / Izsl. balss izolāciju:", "Hääleisolatsioon Sisse / Välja:", "Ääneneristys Päälle / Pois:", "Röstisolering På / Av:", "Stemmeisolering Til / Fra:", "Iżolament tal-Vuċi Mixgħul / Mitfi:", "Aonrú Gutha Ar Siúl / As:", "Вкл / Выкл изоляцию голоса:");
        AddB(m, "hk_max", "Λειτουργία «Μέγιστο»:", "Режим „Максимум“:", "Način „Maksimum”:", "Način »Maksimum«:", "Režimas „Maksimumas“:", "Režīms “Maksimums”:", "Režiim „Maksimum”:", "Tila ”Maksimi”:", "Läge ”Maximum”:", "Tilstand 'Maksimum':", "Modalità 'Massimu':", "Mód 'Uasmhéid':", "Режим «Максимум»:");
        AddB(m, "hk_bal", "Λειτουργία «Ισορροπημένο»:", "Режим „Балансиран“:", "Način „Uravnoteženo”:", "Način »Uravnoteženo«:", "Režimas „Subalansuotas“:", "Režīms “Līdzsvarots”:", "Režiim „Tasakaalustatud”:", "Tila ”Tasapainoinen”:", "Läge ”Balanserad”:", "Tilstand 'Balanceret':", "Modalità 'Bilanċjat':", "Mód 'Cothrom':", "Режим «Сбалансированный»:");
        AddB(m, "hk_soft", "Λειτουργία «Απαλό»:", "Режим „Мек“:", "Način „Blago”:", "Način »Nežno«:", "Režimas „Švelnus“:", "Režīms “Maigs”:", "Režiim „Õrn”:", "Tila ”Pehmeä”:", "Läge ”Mjuk”:", "Tilstand 'Blid':", "Modalità 'Ġentili':", "Mód 'Séimh':", "Режим «Мягкий»:");
        AddB(m, "hk_none", "Δεν ορίστηκε", "Не е зададено", "Nije postavljeno", "Ni nastavljeno", "Nenustatyta", "Nav iestatīts", "Pole määratud", "Ei asetettu", "Inte angiven", "Ikke angivet", "Mhux issettjat", "Gan socrú", "Не назначено");
        AddB(m, "hk_press", "Πατήστε πλήκτρα...", "Натиснете клавиши...", "Pritisnite tipke...", "Pritisnite tipke...", "Spauskite klavišus...", "Nospiediet taustiņus...", "Vajutage klahve...", "Paina näppäimiä...", "Tryck på tangenter...", "Tryk på taster...", "Agħfas buttuni...", "Brúigh eochracha...", "Нажмите клавиши...");
        AddB(m, "hk_osd_chk",
            "Εμφάνιση ημιδιαφανούς ειδοποίησης στο κάτω μέρος της οθόνης",
            "Показвай полупрозрачно прозорче в долната част на екрана при превключване",
            "Prikaži poluprozirnu obavijest na dnu zaslona pri prebacivanju",
            "Prikaži polprozorno obvestilo na dnu zaslona ob preklopu",
            "Rodyti pusiau permatomą pranešimą ekrano apačioje perjungiant",
            "Rādīt daļēji caurspīdīgu paziņojumu ekrāna apakšā pārslēdzot",
            "Kuva poolläbipaistev teade ekraani allservas lülitamisel",
            "Näytä läpikuultava ilmoitus näytön alareunassa vaihdettaessa",
            "Visa halvgenomskinlig avisering längst ner på skärmen vid byte",
            "Vis halvgennemsigtig besked nederst på skærmen ved skift",
            "Uri tieqa trasparenti fin-naħa t'isfel tal-iskrin meta taqleb",
            "Taispeáin fógra leath-thrédhearcach ag bun an scáileáin",
            "Показывать полупрозрачную всплывающую табличку внизу экрана при переключении");
        AddB(m, "osd_iso_on", "Απομόνωση φωνής: ΕΝΕΡΓΗ", "Изолация на глас: ВКЛ", "Izolacija glasa: UKLJ", "Izolacija glasu: VKLOP", "Balso izoliavimas: ĮJ.", "Balss izolācija: IESL.", "Hääleisolatsioon: SEES", "Ääneneristys: PÄÄLLÄ", "Röstisolering: PÅ", "Stemmeisolering: TIL", "Iżolament tal-Vuċi: ON", "Aonrú Gutha: AR SIÚL", "Изоляция голоса: ВКЛ");
        AddB(m, "osd_iso_off", "Απομόνωση φωνής: ΑΝΕΝΕΡΓΗ", "Изолация на глас: ИЗКЛ", "Izolacija glasa: ISKLJ", "Izolacija glasu: IZKLOP", "Balso izoliavimas: IŠJ.", "Balss izolācija: IZSL.", "Hääleisolatsioon: VÄLJAS", "Ääneneristys: POIS", "Röstisolering: AV", "Stemmeisolering: FRA", "Iżolament tal-Vuċi: OFF", "Aonrú Gutha: AS", "Изоляция голоса: ВЫКЛ");
        AddB(m, "osd_mode_fmt", "Λειτουργία: {0}", "Режим: {0}", "Način: {0}", "Način: {0}", "Režimas: {0}", "Režīms: {0}", "Režiim: {0}", "Tila: {0}", "Läge: {0}", "Tilstand: {0}", "Modalità: {0}", "Mód: {0}", "Режим: {0}");

        // Windows Autostart & Voicemeeter Audio SDK Integration
        AddB(m, "set_autostart_chk",
            "Αυτόματη εκκίνηση του SoloVoice AI μαζί με τα Windows",
            "Автоматично стартиране на SoloVoice AI при включване на Windows",
            "Pokreni SoloVoice AI automatski pri pokretanju Windowsa",
            "Samodejno zaženi SoloVoice AI ob zagonu sistema Windows",
            "Automatiškai paleisti „SoloVoice AI“ įjungus „Windows“",
            "Automātiski palaist SoloVoice AI, startējot Windows",
            "Käivita SoloVoice AI automaatselt Windowsi käivitumisel",
            "Käynnistä SoloVoice AI automaattisesti Windowsin käynnistyessä",
            "Starta SoloVoice AI automatiskt när Windows startar",
            "Start SoloVoice AI automatisk, når Windows starter",
            "Iftaħ SoloVoice AI awtomatikament meta jixgħel Windows",
            "Seol SoloVoice AI go huathoibríoch nuair a thosaíonn Windows",
            "Автоматически запускать SoloVoice AI при включении Windows");

        AddB(m, "vm_hdr",
            "🎛 Ενσωμάτωση Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Интеграция с Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Integracija s Voicemeeterom (Voicemeeter Audio SDK)",
            "🎛 Integracija z Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 „Voicemeeter“ integracija (Voicemeeter Audio SDK)",
            "🎛 Voicemeeter integrācija (Voicemeeter Audio SDK)",
            "🎛 Voicemeeteri integratsioon (Voicemeeter Audio SDK)",
            "🎛 Voicemeeter-integraatio (Voicemeeter Audio SDK)",
            "🎛 Voicemeeter-integration (Voicemeeter Audio SDK)",
            "🎛 Voicemeeter-integration (Voicemeeter Audio SDK)",
            "🎛 Integrazzjoni Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Comhtháthú Voicemeeter (Voicemeeter Audio SDK)",
            "🎛 Интеграция с Voicemeeter (Voicemeeter Audio SDK)");

        AddB(m, "vm_desc",
            "Για χρήστες Voicemeeter: επεξεργασία μικροφώνου απευθείας μέσα στο Voicemeeter μέσω του επίσημου SDK χωρίς VB-Cable:",
            "За потребители на Voicemeeter: директна обработка на микрофона вътре в миксера чрез официалния Voicemeeter SDK без VB-Cable:",
            "Za korisnike Voicemeetera: izravna obrada mikrofona unutar miksera putem službenog Voicemeeter SDK-a bez VB-Cablea:",
            "Za uporabnike Voicemeeter: neposredna obdelava mikrofona znotraj mešalnika prek uradnega SDK brez VB-Cable:",
            "„Voicemeeter“ naudotojams: apdorokite mikrofoną tiesiai mikšeryje per oficialų SDK be „VB-Cable“:",
            "Voicemeeter lietotājiem: apstrādājiet mikrofonu tieši mikserī caur oficiālo SDK bez VB-Cable:",
            "Voicemeeteri kasutajatele: töödelge mikrofoni otse mikseris ametliku SDK kaudu ilma VB-Cable'ita:",
            "Voicemeeter-käyttäjille: käsittele mikrofonia suoraan mikserin sisällä virallisen SDK:n kautta ilman VB-Cablea:",
            "För Voicemeeter-användare: bearbeta mikrofonen direkt inuti Voicemeeter via officiellt SDK utan VB-Cable:",
            "Til Voicemeeter-brugere: behandl mikrofonen direkte i Voicemeeter via officielt SDK uden VB-Cable:",
            "Għall-utenti ta' Voicemeeter: ipproċessa l-mikrofonu direttament ġo Voicemeeter permezz tas-SDK uffiċjali mingħajr VB-Cable:",
            "D'úsáideoirí Voicemeeter: próiseáil do mhicreafón go díreach laistigh de Voicemeeter tríd an SDK oifigiúil gan VB-Cable:",
            "Для пользователей Voicemeeter: прямая обработка микрофона прямо внутри микшера через официальный Voicemeeter SDK без VB-Cable:");

        AddB(m, "vm_enable_chk",
            "Επεξεργασία μικροφώνου απευθείας μέσα στο Voicemeeter (Insert API)",
            "Обработвай звука на микрофона директно във Voicemeeter (Insert API)",
            "Obrađuj zvuk mikrofona izravno unutar Voicemeetera (Insert API)",
            "Obdeluj zvok mikrofona neposredno v Voicemeeterju (Insert API)",
            "Apdoroti mikrofono garsą tiesiogiai „Voicemeeter“ viduje (Insert API)",
            "Apstrādāt mikrofonu tieši Voicemeeter iekšienē (Insert API)",
            "Töötle mikrofoni heli otse Voicemeeteris (Insert API)",
            "Käsittele mikrofonin ääntä suoraan Voicemeeterissä (Insert API)",
            "Bearbeta mikrofonljud direkt i Voicemeeter (Insert API)",
            "Behandl mikrofonlyd direkte i Voicemeeter (Insert API)",
            "Ipproċessa l-awdjo direttament ġo Voicemeeter (Insert API)",
            "Próiseáil fuaim an mhicreafóin go díreach i Voicemeeter (Insert API)",
            "Обрабатывать звук микрофона напрямую внутри Voicemeeter (Insert API)");

        AddB(m, "vm_strip_lbl",
            "Κανάλι μικροφώνου Voicemeeter:", "Канал на микрофона във Voicemeeter:", "Kanal mikrofona u Voicemeeteru:", "Kanal mikrofona v Voicemeeterju:",
            "„Voicemeeter“ mikrofono kanalas:", "Voicemeeter mikrofona kanāls:", "Voicemeeteri mikrofonikanal:", "Voicemeeter-mikrofonikanava:",
            "Mikrofonkanal i Voicemeeter:", "Mikrofonkanal i Voicemeeter:", "Kanal tal-Mikrofonu f'Voicemeeter:", "Cainéal Micreafóin Voicemeeter:",
            "Канал микрофона в Voicemeeter:");

        AddB(m, "vm_stat_active",
            "✅ Συνδέθηκε σε {0} (Ενεργό κανάλι Strip #{1})", "✅ Свързано с {0} (активен канал Strip #{1})", "✅ Povezano s {0} (aktivan kanal Strip #{1})", "✅ Povezano z {0} (aktiven kanal Strip #{1})",
            "✅ Prijungta prie {0} (aktyvus kanalas Strip #{1})", "✅ Savienots ar {0} (aktīvs kanāls Strip #{1})", "✅ Ühendatud: {0} (Strip #{1} aktiivne)", "✅ Yhdistetty: {0} (kanava Strip #{1} käytössä)",
            "✅ Ansluten till {0} (kanal Strip #{1} aktiv)", "✅ Forbundet til {0} (kanal Strip #{1} aktiv)", "✅ Konness ma' {0} (Strip #{1} attiv)", "✅ Ceangailte le {0} (Strip #{1} gníomhach)",
            "✅ Подключено к {0} (активен инсерт канала Strip #{1})");

        AddB(m, "vm_stat_ready",
            "Το Voicemeeter εντοπίστηκε — ενεργοποιήστε το παραπάνω πλαίσιο για άμεση σύνδεση.",
            "Voicemeeter е открит на този ПК — включете отметката по-горе за директна връзка.",
            "Voicemeeter pronađen na računalu — uključite opciju iznad za izravnu obradu.",
            "Voicemeeter zaznan v računalniku — označite zgoraj za neposredno obdelavo.",
            "„Voicemeeter“ aptiktas šiame PK — pažymėkite aukščiau tiesioginiam apdorojimui.",
            "Voicemeeter atrasts šajā datorā — atzīmējiet augstāk tiešai apstrādei.",
            "Voicemeeter tuvastati selles arvutis — märkige ülal otsetöötluse lubamiseks.",
            "Voicemeeter havaittu tietokoneella — ota käyttöön yllä olevasta valinnasta.",
            "Voicemeeter hittades på datorn — kryssa i ovan för direktbearbetning.",
            "Voicemeeter fundet på denne pc — sæt flueben ovenfor for direkte behandling.",
            "Voicemeeter instab fuq dan il-PC — ixgħel il-kaxxa hawn fuq għal konnessjoni diretta.",
            "Aimsíodh Voicemeeter ar an ríomhaire seo — cuir tic thuas le haghaidh próiseála dírí.",
            "Voicemeeter обнаружен на этом ПК — включите галочку выше для прямой работы.");

        AddB(m, "vm_stat_none",
            "Το Voicemeeter δεν είναι εγκατεστημένο (ενεργή τυπική λειτουργία WASAPI / VB-Cable).",
            "Voicemeeter не е инсталиран на този ПК (работи стандартният режим WASAPI / VB-Cable).",
            "Voicemeeter nije instaliran na ovom računalu (aktivan standardni WASAPI / VB-Cable način).",
            "Voicemeeter ni nameščen v tem računalniku (aktiven standardni način WASAPI / VB-Cable).",
            "„Voicemeeter“ neįdiegtas šiame PK (aktyvus standartinis WASAPI / VB-Cable režimas).",
            "Voicemeeter nav instalēts šajā datorā (aktīvs standarta WASAPI / VB-Cable režīms).",
            "Voicemeeter pole selles arvutis installitud (töötab tavaline WASAPI / VB-Cable režiim).",
            "Voicemeeter ei ole asennettuna (tavallinen WASAPI / VB-Cable -tila käytössä).",
            "Voicemeeter är inte installerat på denna dator (standardläge WASAPI / VB-Cable aktivt).",
            "Voicemeeter er ikke installeret på denne pc (standard WASAPI / VB-Cable-tilstand aktiv).",
            "Voicemeeter mhux installat fuq dan il-PC (modalità standard WASAPI / VB-Cable attiva).",
            "Níl Voicemeeter suiteáilte ar an ríomhaire seo (gnáthmhód WASAPI / VB-Cable gníomhach).",
            "Voicemeeter не установлен на этом ПК (работает стандартный режим WASAPI / VB-Cable).");

        AddB(m, "vm_cbl_banner",
            "🎛 Voicemeeter SDK ενεργό ({0}, Strip #{1}). Ο ήχος επεξεργάζεται απευθείας στο Voicemeeter.",
            "🎛 Активен Voicemeeter SDK ({0}, Strip #{1}). Звукът се обработва директно във Voicemeeter.",
            "🎛 Voicemeeter SDK aktivan ({0}, Strip #{1}). Zvuk se obrađuje izravno u Voicemeeteru.",
            "🎛 Voicemeeter SDK aktiven ({0}, Strip #{1}). Zvok se obdeluje neposredno v Voicemeeterju.",
            "🎛 „Voicemeeter SDK“ aktyvus ({0}, Strip #{1}). Garsas apdorojamas tiesiai „Voicemeeter“.",
            "🎛 Voicemeeter SDK aktīvs ({0}, Strip #{1}). Skaņa tiek apstrādāta tieši Voicemeeter.",
            "🎛 Voicemeeter SDK aktiivne ({0}, Strip #{1}). Heli töödeldakse otse Voicemeeteris.",
            "🎛 Voicemeeter SDK käytössä ({0}, Strip #{1}). Ääni käsitellään suoraan Voicemeeterissä.",
            "🎛 Voicemeeter SDK aktivt ({0}, Strip #{1}). Ljudet bearbetas direkt i Voicemeeter.",
            "🎛 Voicemeeter SDK aktivt ({0}, Strip #{1}). Lyden behandles direkte i Voicemeeter.",
            "🎛 Voicemeeter SDK attiv ({0}, Strip #{1}). L-awdjo qed jiġi pproċessat ġo Voicemeeter.",
            "🎛 SDK Voicemeeter gníomhach ({0}, Strip #{1}). Fuaim á próiseáil go díreach i Voicemeeter.",
            "🎛 Активен Voicemeeter SDK ({0}, Strip #{1}). Голос очищается напрямую внутри микшера Voicemeeter.");

        AddB(m, "vm_err_not_installed",
            "Το Voicemeeter δεν είναι εγκατεστημένο σε αυτόν τον υπολογιστή.", "Voicemeeter не е инсталиран на този компютър.", "Voicemeeter nije instaliran na ovom računalu.", "Voicemeeter ni nameščen v tem računalniku.",
            "„Voicemeeter“ nėra įdiegtas šiame kompiuteryje.", "Voicemeeter šajā datorā nav instalēts.", "Voicemeeter pole selles arvutis installitud.", "Voicemeeter ei ole asennettuna tähän tietokoneeseen.",
            "Voicemeeter är inte installerat på den här datorn.", "Voicemeeter er ikke installeret på denne computer.", "Voicemeeter mhux installat fuq dan il-kompjuter.", "Níl Voicemeeter suiteáilte ar an ríomhaire seo.",
            "Voicemeeter не установлен на этом компьютере.");

        AddB(m, "vm_err_login",
            "Αδυναμία σύνδεσης στο Voicemeeter Audio API. Βεβαιωθείτε ότι το Voicemeeter εκτελείται.",
            "Неуспешно свързване с Voicemeeter Audio API. Уверете се, че Voicemeeter е стартиран.",
            "Nije moguće povezati se s Voicemeeter Audio API-jem. Provjerite je li Voicemeeter pokrenut.",
            "Povezava z Voicemeeter Audio API ni uspela. Preverite, ali Voicemeeter teče.",
            "Nepavyko prisijungti prie „Voicemeeter Audio API“. Įsitikinkite, kad „Voicemeeter“ paleistas.",
            "Neizdevās savienoties ar Voicemeeter Audio API. Pārliecinieties, ka Voicemeeter ir palaists.",
            "Voicemeeter Audio API-ga ühendumine ebaõnnestus. Veenduge, et Voicemeeter töötab.",
            "Voicemeeter Audio API -yhteys epäonnistui. Varmista, että Voicemeeter on käynnissä.",
            "Kunde inte ansluta till Voicemeeter Audio API. Kontrollera att Voicemeeter körs.",
            "Kunne ikke oprette forbindelse til Voicemeeter Audio API. Sørg for, at Voicemeeter kører.",
            "Ma setax jikkonnettja ma' Voicemeeter Audio API. Kun ċert li Voicemeeter huwa mixgħul.",
            "Níorbh fhéidir ceangal le Voicemeeter Audio API. Cinntigh go bhfuil Voicemeeter ag rith.",
            "Не удалось подключиться к Voicemeeter Audio API. Убедитесь, что Voicemeeter запущен.");

        AddB(m, "vm_err_busy",
            "Το Input Insert του Voicemeeter χρησιμοποιείται ήδη από: {0}", "Входният инсерт на Voicemeeter вече се използва от: {0}", "Ulazni insert Voicemeetera već koristi: {0}", "Vhodni insert Voicemeeterja že uporablja: {0}",
            "„Voicemeeter“ įvesties insertą jau naudoja: {0}", "Voicemeeter ieejas insertu jau izmanto: {0}", "Voicemeeteri sisend-insert on juba kasutusel: {0}", "Voicemeeter-tuloinserttiä käyttää jo: {0}",
            "Voicemeeter Input Insert används redan av: {0}", "Voicemeeter Input Insert bruges allerede af: {0}", "L-Input Insert ta' Voicemeeter diġà qed jintuża minn: {0}", "Tá Insert Ionchuir Voicemeeter in úsáid cheana ag: {0}",
            "Входной инсерт Voicemeeter уже занят приложением: {0}");

        AddB(m, "cbl_apps_ok",
            "{0}  •  Επεξεργασμένος ήχος σε: {1}",
            "{0}  •  Обработен звук получават: {1}",
            "{0}  •  Obrađeni glas prima: {1}",
            "{0}  •  Obdelan glas prejema: {1}",
            "{0}  •  Apdorotą balsą gauna: {1}",
            "{0}  •  Apstrādātu balsi saņem: {1}",
            "{0}  •  Töödeldud heli kasutab: {1}",
            "{0}  •  Käsiteltyä ääntä vastaanottaa: {1}",
            "{0}  •  Bearbetat ljud aktivt i: {1}",
            "{0}  •  Behandlet stemme aktiv i: {1}",
            "{0}  •  Vuċi pproċessata attiva fi: {1}",
            "{0}  •  Guth próiseáilte gníomhach i: {1}",
            "{0}  •  Обработанный звук получают: {1}");

        AddB(m, "cbl_app_direct_warn",
            "⚠️ Το {0} χρησιμοποιεί απευθείας το μικρόφωνο — επιλέξτε «Default» ή «CABLE Output» στις ρυθμίσεις του {0}.",
            "⚠️ {0} използва физическия микрофон директно — изберете „Default“ или „CABLE Output“ в настройките на {0}.",
            "⚠️ {0} izravno koristi fizički mikrofon — odaberite „Default” ili „CABLE Output” u postavkama {0}.",
            "⚠️ {0} neposredno uporablja fizični mikrofon — v nastavitvah {0} izberite »Default« ali »CABLE Output«.",
            "⚠️ {0} tiesiogiai naudoja fizinį mikrofoną — {0} nustatymuose pasirinkite „Default“ arba „CABLE Output“.",
            "⚠️ {0} tieši izmanto fizisko mikrofonu — {0} iestatījumos izvēlieties “Default” vai “CABLE Output”.",
            "⚠️ {0} kasutab otse füüsilist mikrofoni — valige {0} seadetes „Default” või „CABLE Output”.",
            "⚠️ {0} käyttää suoraan raakamikrofonia — valitse {0}-asetuksista ”Default” tai ”CABLE Output”.",
            "⚠️ {0} använder råmikrofonen direkt — välj ”Default” eller ”CABLE Output” i inställningarna för {0}.",
            "⚠️ {0} bruger den rå mikrofon direkte — vælg 'Default' eller 'CABLE Output' i {0}-indstillingerne.",
            "⚠️ {0} qed juża l-mikrofonu direttament — agħżel 'Default' jew 'CABLE Output' fis-settings ta' {0}.",
            "⚠️ Tá {0} ag úsáid an mhicreafóin amh go díreach — roghnaigh 'Default' nó 'CABLE Output' i {0}.",
            "⚠️ {0} берёт микрофон без обработки напрямую — выберите «Default (По умолчанию)» или «CABLE Output» в настройках {0}.");

        AddB(m, "osd_warn_no_cable",
            "⚠️ Το εικονικό καλώδιο δεν χρησιμοποιείται — ο επεξεργασμένος ήχος δεν στέλνεται στις εφαρμογές. Επιλέξτε «CABLE Input».",
            "⚠️ Виртуалният кабел не се използва — обработеният глас не отива към приложенията. Изберете „CABLE Input“ в SoloVoice AI.",
            "⚠️ Virtualni kabel se ne koristi — obrađeni glas ne šalje se aplikacijama. Odaberite „CABLE Input” u SoloVoice AI.",
            "⚠️ Navidezni kabel se ne uporablja — obdelan glas se ne pošilja aplikacijam. Izberite »CABLE Input« v SoloVoice AI.",
            "⚠️ Virtualus kabelis nenaudojamas — apdorotas balsas nesiunčiamas programoms. Pasirinkite „CABLE Input“ programoje SoloVoice AI.",
            "⚠️ Virtuālais kabelis netiek izmantots — apstrādātā balss netiek sūtīta lietotnēm. Izvēlieties “CABLE Input” SoloVoice AI.",
            "⚠️ Virtuaalkaablit ei kasutata — töödeldud hääl ei jõua rakendustesse. Valige SoloVoice AI-s „CABLE Input”.",
            "⚠️ Virtuaalikaapelia ei käytetä — käsitelty ääni ei mene sovelluksiin. Valitse SoloVoice AI:ssa ”CABLE Input”.",
            "⚠️ Virtuell kabel används inte — bearbetad röst skickas inte till appar. Välj ”CABLE Input” i SoloVoice AI.",
            "⚠️ Virtuelt kabel bruges ikke — behandlet stemme sendes ikke til apps. Vælg 'CABLE Input' i SoloVoice AI.",
            "⚠️ Il-kejbil virtwali mhux qed jintuża — il-vuċi pproċessata mhix qed tintbagħat lill-apps. Agħżel 'CABLE Input'.",
            "⚠️ Níl an cábla fíorúil in úsáid — níl an guth próiseáilte á sheoladh chuig feidhmchláir. Roghnaigh 'CABLE Input'.",
            "⚠️ Виртуальный кабель не используется — очищенный голос не передаётся в приложения. Выберите «CABLE Input» в SoloVoice AI.");

        AddB(m, "osd_vc_on_fmt",
            "Μετατροπέας φωνής: {0}", "Гласов модулатор: {0}", "Modulator glasa: {0}", "Spreminjevalnik glasu: {0}",
            "Balso keitiklis: {0}", "Balss mainītājs: {0}", "Häälemuundur: {0}", "Äänenmuunnin: {0}",
            "Röstförvrängare: {0}", "Stemmeændrer: {0}", "Tibdil tal-Vuċi: {0}", "Aistritheoir Gutha: {0}", "Модулятор голоса: {0}");

        AddB(m, "osd_vc_off",
            "Μετατροπέας φωνής: ΑΠΕΝΕΡΓΟ", "Гласов модулатор: ИЗКЛ", "Modulator glasa: ISKLJ", "Spreminjevalnik glasu: IZKLOPLJENO",
            "Balso keitiklis: IŠJ.", "Balss mainītājs: IZSL.", "Häälemuundur: VÄLJAS", "Äänenmuunnin: POIS",
            "Röstförvrängare: AV", "Stemmeændrer: FRA", "Tibdil tal-Vuċi: MITFI", "Aistritheoir Gutha: AS", "Модулятор голоса: ВЫКЛ");

        AddB(m, "set_aec_chk",
            "Καταστολή ήχου ηχείων και ήχων συστήματος Η/Υ (ακύρωση ηχούς AEC)",
            "Потискане на звука от колоните и системните звуци на компютъра (ехопотискане AEC)",
            "Potisni zvuk iz zvučnika i sistemske zvukove računala (poništavanje jeke AEC)",
            "Duši zvok iz zvočnikov in sistemske zvoke računalnika (odpravljanje odmeva AEC)",
            "Slopinti garsiakalbių garsą ir kompiuterio sistemos garsus (aido slopinimas AEC)",
            "Slāpēt skaļruņu skaņu un datora sistēmas skaņas (atbalss slāpēšana AEC)",
            "Summuta kõlarite heli ja arvuti süsteemihelid (kaja eemaldamine AEC)",
            "Vaimenna kaiutinäänet ja tietokoneen järjestelmääänet (kaiunpoisto AEC)",
            "Dämpa högtalarljud och datorns systemljud (akustisk ekodämpning AEC)",
            "Undertryk højttalerlyd og pc-systemlyde (akustisk ekkodæmpning AEC)",
            "Sopprimi l-ħoss tal-ispikers u l-ħsejjes tas-sistema tal-PC (kanċellazzjoni tal-eku AEC)",
            "Múch fuaim nagcainteoirí agus fuaimeanna córais an ríomhaire (cealú macalla AEC)",
            "Подавлять звук из колонок и любые системные звуки компьютера (эхоподавление AEC)");

        AddB(m, "dev_generic_fmt",
            "Συσκευή ήχου {0}", "Аудиоустройство {0}", "Audio uređaj {0}", "Zvočna naprava {0}",
            "Garso įrenginys {0}", "Audio ierīce {0}", "Heliseade {0}", "Äänilaite {0}",
            "Ljudenhet {0}", "Lydenhed {0}", "Apparat tal-Awdjo {0}", "Gléas Fuaime {0}", "Аудиоустройство {0}");

        AddB(m, "err_mic_client",
            "Αποτυχία ενεργοποίησης προγράμματος-πελάτη ήχου μικροφώνου.",
            "Неуспешно активиране на аудиоклиента на микрофона.",
            "Nije uspjelo aktiviranje audio klijenta mikrofona.",
            "Zvočnega odjemalca mikrofona ni bilo mogoče aktivirati.",
            "Nepavyko aktyvuoti mikrofono garso kliento.",
            "Neizdevās aktivizēt mikrofona audio klientu.",
            "Mikrofoni helikliendi aktiveerimine ebaõnnestus.",
            "Mikrofonin ääniasiakkaan aktivointi epäonnistui.",
            "Kunde inte aktivera mikrofonens ljudklient.",
            "Kunne ikke aktivere mikrofonens lydklient.",
            "Ma setax jiġi attivat il-klijent tal-awdjo tal-mikrofonu.",
            "Theip ar chliant fuaime an mhicreafóin a ghníomhachtú.",
            "Не удалось активировать аудиоклиент микрофона.");

        AddB(m, "err_mic_wasapi",
            "Το πρόγραμμα οδήγησης μικροφώνου δεν υποστηρίζει την τυπική λειτουργία εγγραφής WASAPI.",
            "Драйверът на микрофона не поддържа стандартния режим на запис WASAPI.",
            "Upravljački program mikrofona ne podržava standardni WASAPI način snimanja.",
            "Gonilnik mikrofona ne podpira standardnega načina zajema WASAPI.",
            "Mikrofono tvarkyklė nepalaiko standartinio WASAPI įrašymo režimo.",
            "Mikrofona draiveris neatbalsta standarta WASAPI tveršanas režīmu.",
            "Mikrofoni draiver ei toeta standardset WASAPI salvestusrežiimi.",
            "Mikrofonin ohjain ei tue tavallista WASAPI-kaappaustilaa.",
            "Mikrofondrivrutinen stöder inte standardläget för WASAPI-inspelning.",
            "Mikrofondriveren understøtter ikke standard WASAPI-optagelsestilstand.",
            "Id-driver tal-mikrofonu ma jappoġġjax il-modalità standard WASAPI.",
            "Ní thacaíonn tiománaí an mhicreafóin leis an mód caighdeánach WASAPI.",
            "Драйвер микрофона не поддержал стандартный режим захвата WASAPI.");

        AddB(m, "err_mic_capture",
            "Αποτυχία εκκίνησης ροής εγγραφής μικροφώνου.",
            "Неуспешно стартиране на потока за запис от микрофона.",
            "Nije uspjelo pokretanje toka snimanja mikrofona.",
            "Toka zajema mikrofona ni bilo mogoče zagnati.",
            "Nepavyko paleisti mikrofono įrašymo srauto.",
            "Neizdevās palaist mikrofona tveršanas straumi.",
            "Mikrofoni salvestusvoo käivitamine ebaõnnestus.",
            "Mikrofonin kaappausvirran käynnistys epäonnistui.",
            "Kunde inte starta mikrofonens inspelningsström.",
            "Kunne ikke starte mikrofonens optagelsesstrøm.",
            "Ma setax jinbeda l-fluss tal-qbid tal-mikrofonu.",
            "Theip ar shruth gabhála an mhicreafóin a thosú.",
            "Не удалось запустить поток чтения с микрофона.");

        AddB(m, "err_stream_fmt",
            "Σφάλμα ροής ήχου: {0}", "Грешка в аудиопотока: {0}", "Pogreška audio toka: {0}", "Napaka zvočnega toka: {0}",
            "Garso srauto klaida: {0}", "Audio straumes kļūda: {0}", "Helivoo viga: {0}", "Äänivirran virhe: {0}",
            "Ljudströmsfel: {0}", "Lydstrømsfejl: {0}", "Żball fil-fluss tal-awdjo: {0}", "Earráid srutha fuaime: {0}",
            "Ошибка аудиопотока: {0}");

        AddB(m, "err_models_missing",
            "Τα αρχεία νευρωνικού μοντέλου δεν βρέθηκαν στο {0}",
            "Файловете на невронната мрежа не са намерени в {0}",
            "Datoteke neuronskog modela nisu pronađene u {0}",
            "Datoteke nevronskega modela niso bile najdene v {0}",
            "Neuroninio modelio failai nerasti aplanke {0}",
            "Neironu modeļa faili nav atrasti mapē {0}",
            "Närvivõrgu mudelifaile ei leitud asukohast {0}",
            "Neuroverkon mallitiedostoja ei löytynyt kohteesta {0}",
            "Neurala modellfiler hittades inte i {0}",
            "Neurale modelfiler blev ikke fundet i {0}",
            "Il-fajls tal-mudell newrali ma nstabux f'{0}",
            "Níor aimsíodh comhaid an mhúnla néaraigh i {0}",
            "Файлы нейросети не найдены в {0}");

        AddB(m, "err_enroll_missing",
            "Το νευρωνικό μοντέλο enroll.onnx δεν βρέθηκε.",
            "Невронният модел enroll.onnx не е намерен.",
            "Neuronski model enroll.onnx nije pronađen.",
            "Nevronski model enroll.onnx ni bil najden.",
            "Neuroninis modelis enroll.onnx nerastas.",
            "Neironu modelis enroll.onnx nav atrasts.",
            "Mudelit enroll.onnx ei leitud.",
            "Neuroverkkomallia enroll.onnx ei löytynyt.",
            "Den neurala modellen enroll.onnx hittades inte.",
            "Den neurale model enroll.onnx blev ikke fundet.",
            "Il-mudell newrali enroll.onnx ma nstabx.",
            "Níor aimsíodh an múnla néarach enroll.onnx.",
            "Нейросеть enroll.onnx не найдена.");

        AddB(m, "vb_err_no_exe",
            "Το εκτελέσιμο αρχείο εγκατάστασης δεν βρέθηκε στο αρχείο.",
            "Инсталационният файл не е намерен в архива.",
            "Izvršna datoteka instalacije nije pronađena u arhivi.",
            "Namestitvena datoteka ni bila najdena v arhivu.",
            "Diegimo failas archyve nerastas.",
            "Instalētāja fails arhīvā nav atrasts.",
            "Paigaldusfaili arhiivist ei leitud.",
            "Asennustiedostoa ei löytynyt arkistosta.",
            "Installationsfilen hittades inte i arkivet.",
            "Installationsfilen blev ikke fundet i arkivet.",
            "Il-fajl tal-installazzjoni ma nstabx fl-arkivju.",
            "Níor aimsíodh comhad inrite an tsuiteálaí sa chartlann.",
            "Установщик внутри архива не найден.");

        AddB(m, "vb_err_sig",
            "Η επαλήθευση ψηφιακής υπογραφής του προγράμματος οδήγησης απέτυχε.",
            "Проверката на цифровия подпис на драйвера е неуспешна.",
            "Provjera digitalnog potpisa upravljačkog programa nije uspjela.",
            "Preverjanje digitalnega podpisa gonilnika ni uspelo.",
            "Nepavyko patikrinti tvarkyklės skaitmeninio parašo.",
            "Draivera ciparparaksta pārbaude neizdevās.",
            "Draiveri digitaalallkirja kontrollimine ebaõnnestus.",
            "Ohjaimen digitaalisen allekirjoituksen tarkistus epäonnistui.",
            "Verifiering av drivrutinens digitala signatur misslyckades.",
            "Verificering af driverens digitale signatur mislykkedes.",
            "Il-verifika tal-firma diġitali tad-driver falliet.",
            "Theip ar fhíorú shíniú digiteach an tiománaí.",
            "Проверка цифровой подписи драйвера не пройдена.");

        AddB(m, "vb_manual_prompt",
            "Πατήστε «Install Driver» στο παράθυρο εγκατάστασης του VB-Cable.",
            "Натиснете „Install Driver“ в отворения прозорец на VB-Cable.",
            "Kliknite „Install Driver” u otvorenom prozoru VB-Cable instalacije.",
            "V oknu namestitvenega programa VB-Cable kliknite »Install Driver«.",
            "Atidarytame VB-Cable lange spustelėkite „Install Driver“.",
            "Atvērtajā VB-Cable logā noklikšķiniet uz “Install Driver”.",
            "Klõpsake avanenud VB-Cable aknas „Install Driver”.",
            "Napsauta VB-Cable-asennusikkunassa ”Install Driver”.",
            "Klicka på ”Install Driver” i VB-Cable-installationsfönstret.",
            "Klik på 'Install Driver' i VB-Cable-installationsvinduet.",
            "Ikklikkja 'Install Driver' fit-tieqa tas-setup ta' VB-Cable.",
            "Cliceáil 'Install Driver' i bhfuinneog shuiteála VB-Cable.",
            "Нажмите «Install Driver» в открывшемся окне установщика VB-Cable.");

        AddB(m, "vb_err_fmt",
            "Σφάλμα εγκατάστασης: {0}", "Грешка при инсталиране: {0}", "Pogreška pri instalaciji: {0}", "Napaka pri namestitvi: {0}",
            "Diegimo klaida: {0}", "Instalēšanas kļūda: {0}", "Paigaldusviga: {0}", "Asennusvirhe: {0}",
            "Installationsfel: {0}", "Installationsfejl: {0}", "Żball fl-installazzjoni: {0}", "Earráid shuiteála: {0}",
            "Ошибка при установке: {0}");
    }
}
