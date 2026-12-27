using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("SoloVoice AI Setup")]
[assembly: AssemblyProduct("SoloVoice AI")]
[assembly: AssemblyDescription("SoloVoice AI Multilingual Installer & Updater (26 Languages)")]

namespace SoloVoiceSetup
{
    internal sealed class SetupLangOption
    {
        public string Code;
        public string Title;

        public SetupLangOption(string code, string title)
        {
            Code = code;
            Title = title;
        }

        public override string ToString()
        {
            return Title;
        }
    }

    internal static class SetupLoc
    {
        public static readonly SetupLangOption[] Languages = new SetupLangOption[]
        {
            new SetupLangOption("en", "English"),
            new SetupLangOption("uk", "Українська (Ukrainian)"),
            new SetupLangOption("cs", "Čeština (Czech)"),
            new SetupLangOption("sk", "Slovenčina (Slovak)"),
            new SetupLangOption("pl", "Polski (Polish)"),
            new SetupLangOption("de", "Deutsch (German)"),
            new SetupLangOption("fr", "Français (French)"),
            new SetupLangOption("es", "Español (Spanish)"),
            new SetupLangOption("it", "Italiano (Italian)"),
            new SetupLangOption("pt", "Português (Portuguese)"),
            new SetupLangOption("nl", "Nederlands (Dutch)"),
            new SetupLangOption("ro", "Română (Romanian)"),
            new SetupLangOption("hu", "Magyar (Hungarian)"),
            new SetupLangOption("el", "Ελληνικά (Greek)"),
            new SetupLangOption("bg", "Български (Bulgarian)"),
            new SetupLangOption("hr", "Hrvatski (Croatian)"),
            new SetupLangOption("sl", "Slovenščina (Slovenian)"),
            new SetupLangOption("lt", "Lietuvių (Lithuanian)"),
            new SetupLangOption("lv", "Latviešu (Latvian)"),
            new SetupLangOption("et", "Eesti (Estonian)"),
            new SetupLangOption("fi", "Suomi (Finnish)"),
            new SetupLangOption("sv", "Svenska (Swedish)"),
            new SetupLangOption("da", "Dansk (Danish)"),
            new SetupLangOption("mt", "Malti (Maltese)"),
            new SetupLangOption("ga", "Gaeilge (Irish)"),
            new SetupLangOption("ru", "Русский (Russian)")
        };

        private static readonly Dictionary<string, string[]> Table = BuildTable();

        public static string NormalizeCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                raw = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

            raw = raw.Trim().ToLowerInvariant();
            if (raw.Length > 2) raw = raw.Substring(0, 2);

            if (raw == "uk" || raw == "ua") return "uk";
            if (raw == "cs" || raw == "cz") return "cs";
            if (raw == "el" || raw == "gr") return "el";
            if (raw == "hr" || raw == "bs") return "hr";
            if (raw == "ru" || raw == "be" || raw == "kk") return "ru";

            for (int i = 0; i < Languages.Length; i++)
            {
                if (Languages[i].Code == raw) return raw;
            }
            return "en";
        }

        public static int IndexOfCode(string code)
        {
            string norm = NormalizeCode(code);
            for (int i = 0; i < Languages.Length; i++)
            {
                if (Languages[i].Code == norm) return i;
            }
            return 0;
        }

        public static string Get(string code, string key)
        {
            string[] arr;
            if (Table.TryGetValue(key, out arr) && arr != null && arr.Length > 0)
            {
                int idx = IndexOfCode(code);
                if (idx >= 0 && idx < arr.Length && !string.IsNullOrEmpty(arr[idx]))
                    return arr[idx];
                return arr[0];
            }
            return key;
        }

        public static bool VerifyTable()
        {
            foreach (KeyValuePair<string, string[]> kv in Table)
            {
                if (kv.Value == null || kv.Value.Length != Languages.Length)
                    return false;
                for (int i = 0; i < kv.Value.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value[i]))
                        return false;
                }
            }
            return true;
        }

        private static Dictionary<string, string[]> BuildTable()
        {
            var d = new Dictionary<string, string[]>(StringComparer.Ordinal);

            // Order: en, uk, cs, sk, pl, de, fr, es, it, pt, nl, ro, hu, el, bg, hr, sl, lt, lv, et, fi, sv, da, mt, ga, ru
            d["sel_title"] = new string[] {
                "Select Language", "Оберіть мову", "Vyberte jazyk", "Vyberte jazyk", "Wybierz język", "Sprache wählen", "Choisir la langue", "Seleccionar idioma",
                "Seleziona lingua", "Selecionar idioma", "Taal kiezen", "Selectați limba", "Nyelv kiválasztása", "Επιλέξτε γλώσσα", "Изберете език", "Odaberite jezik",
                "Izberite jezik", "Pasirinkite kalbą", "Izvēlieties valodu", "Valige keel", "Valitse kieli", "Välj språk", "Vælg sprog", "Agħżel il-Lingwa", "Roghnaigh Teanga", "Выберите язык"
            };
            d["sel_hint"] = new string[] {
                "This language will be used for Setup and inside the SoloVoice AI application:",
                "Ця мова використовуватиметься в установнику та в самій програмі SoloVoice AI:",
                "Tento jazyk bude použit v instalátoru i přímo v aplikaci SoloVoice AI:",
                "Tento jazyk sa použije v inštalátore aj priamo v aplikácii SoloVoice AI:",
                "Ten język będzie używany w instalatorze oraz w aplikacji SoloVoice AI:",
                "Diese Sprache wird im Setup und in der Anwendung SoloVoice AI verwendet:",
                "Cette langue sera utilisée pour l'installation et dans SoloVoice AI :",
                "Este idioma se usará en el instalador y dentro de SoloVoice AI:",
                "Questa lingua verrà usata nell'installazione e nell'app SoloVoice AI:",
                "Este idioma será usado no instalador e na aplicação SoloVoice AI:",
                "Deze taal wordt gebruikt tijdens de installatie en in SoloVoice AI:",
                "Această limbă va fi folosită în instalator și în aplicația SoloVoice AI:",
                "Ez a nyelv lesz használva a telepítőben és a SoloVoice AI programban:",
                "Αυτή η γλώσσα θα χρησιμοποιηθεί στην εγκατάσταση και στην εφαρμογή SoloVoice AI:",
                "Този език ще се използва в инсталатора и в приложението SoloVoice AI:",
                "Ovaj jezik koristit će se u instalaciji i unutar aplikacije SoloVoice AI:",
                "Ta jezik bo uporabljen v namestitvenem programu in v aplikaciji SoloVoice AI:",
                "Ši kalba bus naudojama diegimo programoje ir „SoloVoice AI“ programėlėje:",
                "Šī valoda tiks izmantota instalētājā un lietotnē SoloVoice AI:",
                "Seda keelt kasutatakse nii paigaldajas kui ka rakenduses SoloVoice AI:",
                "Tätä kieltä käytetään asennusohjelmassa ja SoloVoice AI -sovelluksessa:",
                "Detta språk används i installationsprogrammet och i SoloVoice AI:",
                "Dette sprog bruges i installationsprogrammet og i SoloVoice AI:",
                "Din il-lingwa tintuża fis-Setup u fl-applikazzjoni SoloVoice AI:",
                "Úsáidfear an teanga seo sa Suiteálaí agus laistigh d'fheidhmchlár SoloVoice AI:",
                "Этот язык будет использоваться в установщике и в самом приложении SoloVoice AI:"
            };
            d["btn_continue"] = new string[] {
                "Continue", "Продовжити", "Pokračovat", "Pokračovať", "Dalej", "Weiter", "Continuer", "Continuar",
                "Continua", "Continuar", "Doorgaan", "Continuă", "Tovább", "Συνέχεια", "Продължи", "Nastavi",
                "Nadaljuj", "Tęsti", "Turpināt", "Jätka", "Jatka", "Fortsätt", "Fortsæt", "Kompli", "Lean ort", "Продолжить"
            };
            d["btn_cancel"] = new string[] {
                "Cancel", "Скасувати", "Zrušit", "Zrušiť", "Anuluj", "Abbrechen", "Annuler", "Cancelar",
                "Annulla", "Cancelar", "Annuleren", "Anulare", "Mégse", "Ακύρωση", "Отказ", "Odustani",
                "Prekliči", "Atšaukti", "Atcelt", "Tühista", "Peruuta", "Avbryt", "Annuller", "Ikkanċella", "Cealaigh", "Отмена"
            };
            d["upd_title"] = new string[] {
                "Update SoloVoice AI", "Оновлення SoloVoice AI", "Aktualizace SoloVoice AI", "Aktualizácia SoloVoice AI",
                "Aktualizacja SoloVoice AI", "SoloVoice AI aktualisieren", "Mettre à jour SoloVoice AI", "Actualizar SoloVoice AI",
                "Aggiorna SoloVoice AI", "Atualizar SoloVoice AI", "SoloVoice AI bijwerken", "Actualizare SoloVoice AI",
                "SoloVoice AI frissítése", "Ενημέρωση SoloVoice AI", "Обновяване на SoloVoice AI", "Ažuriranje SoloVoice AI",
                "Posodobitev SoloVoice AI", "Atnaujinti SoloVoice AI", "Atjaunināt SoloVoice AI", "Uuenda SoloVoice AI",
                "Päivitä SoloVoice AI", "Uppdatera SoloVoice AI", "Opdater SoloVoice AI", "Aġġorna SoloVoice AI",
                "Nuashonraigh SoloVoice AI", "Обновление SoloVoice AI"
            };
            d["upd_sub"] = new string[] {
                "Existing installation found — updating without resetting your voice profile or settings",
                "Знайдено встановлену версію — оновимо без скидання голосового профілю та налаштувань",
                "Nalezena nainstalovaná verze — aktualizujeme bez smazání hlasového profilu a nastavení",
                "Nájdená nainštalovaná verzia — aktualizujeme bez vymazania hlasového profilu a nastavení",
                "Wykryto zainstalowaną wersję — aktualizacja zachowa profil głosowy i ustawienia",
                "Installation gefunden — Update ohne Verlust Ihres Stimmprofils und Ihrer Einstellungen",
                "Installation détectée — mise à jour en conservant votre profil vocal et vos réglages",
                "Instalación detectada — se actualizará conservando su perfil de voz y ajustes",
                "Installazione rilevata — aggiornamento senza perdere profilo vocale e impostazioni",
                "Instalação detetada — atualização mantendo o perfil de voz e definições",
                "Bestaande installatie gevonden — bijwerken met behoud van stemprofiel en instellingen",
                "Instalare existentă găsită — actualizare fără resetarea profilului vocal și a setărilor",
                "Meglévő telepítés található — frissítés a hangprofil és beállítások megtartásával",
                "Βρέθηκε εγκατάσταση — ενημέρωση με διατήρηση του προφίλ φωνής και των ρυθμίσεων",
                "Намерена е инсталирана версия — обновяване със запазване на гласовия профил и настройките",
                "Pronađena postojeća instalacija — ažuriranje uz očuvanje glasovnog profila i postavki",
                "Najdena obstoječa namestitev — posodobitev z ohranitvijo glasovnega profila in nastavitev",
                "Rasta įdiegta versija — atnaujinama išsaugant balso profilį ir nustatymus",
                "Atrasta esoša instalācija — atjaunināšana, saglabājot balss profilu un iestatījumus",
                "Leiti olemasolev paigaldus — uuendamine hääleprofiili ja seadeid säilitades",
                "Aiempi asennus löytyi — päivitetään säilyttäen ääniprofiili ja asetukset",
                "Befintlig installation hittades — uppdaterar med bibehållen röstprofil och inställningar",
                "Eksisterende installation fundet — opdaterer uden at nulstille stemmeprofil og indstillinger",
                "Instab programm installat — aġġornament mingħajr telf tal-profil tal-vuċi u s-settings",
                "Aimsíodh suiteáil — ag nuashonrú gan do phróifíl gutha ná socruithe a athshocrú",
                "Найдена установленная версия — обновим без сброса голосового профиля и настроек"
            };
            d["upd_folder"] = new string[] {
                "Installed application folder:", "Встановлена папка програми:", "Nainstalovaná složka aplikace:", "Nainštalovaný priečinok aplikácie:",
                "Zainstalowany folder programu:", "Installierter Programmordner:", "Dossier de l'application installée :", "Carpeta de la aplicación instalada:",
                "Cartella applicazione installata:", "Pasta da aplicação instalada:", "Geïnstalleerde programmamap:", "Dosarul aplicației instalate:",
                "Telepített alkalmazás mappája:", "Φάκελος εγκατεστημένης εφαρμογής:", "Папка на инсталираната програма:", "Mapa instalirane aplikacije:",
                "Mapa nameščene aplikacije:", "Įdiegtos programos aplankas:", "Instalētās lietotnes mape:", "Paigaldatud rakenduse kaust:",
                "Asennetun sovelluksen kansio:", "Installerad programmapp:", "Installeret programmappe:", "Folder tal-applikazzjoni installata:",
                "Fillteán an fheidhmchláir shuiteáilte:", "Установленная папка программы:"
            };
            d["upd_space"] = new string[] {
                "In-place update mode: only application binaries will be updated.",
                "Режим оновлення: будуть оновлені лише файли програми.",
                "Režim aktualizace: budou aktualizovány pouze soubory aplikace.",
                "Režim aktualizácie: aktualizujú sa iba súbory aplikácie.",
                "Tryb aktualizacji: zostaną zaktualizowane tylko pliki programu.",
                "Update-Modus: Es werden nur die Programmdateien aktualisiert.",
                "Mode mise à jour : seuls les fichiers de l'application seront mis à jour.",
                "Modo de actualización: solo se actualizarán los archivos del programa.",
                "Modalità aggiornamento: verranno aggiornati solo i file del programma.",
                "Modo de atualização: apenas os ficheiros da aplicação serão atualizados.",
                "Updatemodus: alleen programmabestanden worden bijgewerkt.",
                "Mod actualizare: vor fi actualizate doar fișierele programului.",
                "Frissítési mód: csak a programfájlok frissülnek.",
                "Λειτουργία ενημέρωσης: θα ενημερωθούν μόνο τα αρχεία της εφαρμογής.",
                "Режим на обновяване: ще бъдат обновени само файловете на програмата.",
                "Način ažuriranja: ažurirat će se samo datoteke aplikacije.",
                "Način posodobitve: posodobljeni bodo samo programski podatki.",
                "Atnaujinimo režimas: bus atnaujinti tik programos failai.",
                "Atjaunināšanas režīms: tiks atjaunināti tikai lietotnes faili.",
                "Uuendusrežiim: uuendatakse ainult rakenduse faile.",
                "Päivitystila: vain sovellustiedostot päivitetään.",
                "Uppdateringsläge: endast programfiler uppdateras.",
                "Opdateringstilstand: kun programfiler opdateres.",
                "Modalità ta' aġġornament: il-fajls tal-programm biss jiġu aġġornati.",
                "Mód nuashonraithe: ní nuashonrófar ach comhaid an fheidhmchláir.",
                "Режим обновления: будут обновлены только файлы приложения."
            };
            d["upd_launch"] = new string[] {
                "Launch updated SoloVoice AI", "Запустити оновлений SoloVoice AI", "Spustit aktualizovaný SoloVoice AI", "Spustiť aktualizovaný SoloVoice AI",
                "Uruchom zaktualizowany SoloVoice AI", "SoloVoice AI nach Update starten", "Lancer SoloVoice AI mis à jour", "Iniciar SoloVoice AI actualizado",
                "Avvia SoloVoice AI aggiornato", "Iniciar SoloVoice AI atualizado", "Bijgewerkte SoloVoice AI starten", "Pornește SoloVoice AI actualizat",
                "Frissített SoloVoice AI indítása", "Εκκίνηση ενημερωμένου SoloVoice AI", "Стартирай обновения SoloVoice AI", "Pokreni ažurirani SoloVoice AI",
                "Zaženi posodobljeni SoloVoice AI", "Paleisti atnaujintą SoloVoice AI", "Palaist atjaunināto SoloVoice AI", "Käivita uuendatud SoloVoice AI",
                "Käynnistä päivitetty SoloVoice AI", "Starta uppdaterad SoloVoice AI", "Start opdateret SoloVoice AI", "Iftaħ SoloVoice AI aġġornat",
                "Seol SoloVoice AI nuashonraithe", "Запустить обновлённый SoloVoice AI"
            };
            d["inst_title"] = new string[] {
                "SoloVoice AI Setup", "Встановлення SoloVoice AI", "Instalace SoloVoice AI", "Inštalácia SoloVoice AI",
                "Instalacja SoloVoice AI", "SoloVoice AI Setup", "Installation de SoloVoice AI", "Instalación de SoloVoice AI",
                "Installazione di SoloVoice AI", "Instalação do SoloVoice AI", "SoloVoice AI Installatie", "Instalare SoloVoice AI",
                "SoloVoice AI telepítése", "Εγκατάσταση SoloVoice AI", "Инсталиране на SoloVoice AI", "Instalacija SoloVoice AI",
                "Namestitev SoloVoice AI", "SoloVoice AI diegimas", "SoloVoice AI instalēšana", "SoloVoice AI paigaldamine",
                "SoloVoice AI -asennus", "Installation av SoloVoice AI", "Installation af SoloVoice AI", "Installazzjoni ta' SoloVoice AI",
                "Suiteáil SoloVoice AI", "Установка SoloVoice AI"
            };
            d["inst_sub"] = new string[] {
                "Real-time AI voice isolation and noise suppression",
                "ШІ-ізоляція голосу та шумозаглушення в реальному часі",
                "AI izolace hlasu a potlačení šumu v reálném čase",
                "AI izolácia hlasu a potlačenie šumu v reálnom čase",
                "Izolacja głosu AI i redukcja szumów w czasie rzeczywistym",
                "Echtzeit-KI-Stimmisolierung und Rauschunterdrückung",
                "Isolation vocale IA et réduction du bruit en temps réel",
                "Aislamiento de voz y supresión de ruido con IA en tiempo real",
                "Isolamento vocale IA e riduzione del rumore in tempo reale",
                "Isolamento de voz IA e supressão de ruído em tempo real",
                "Real-time AI-stemisolatie en ruisonderdrukking",
                "Izolare vocală AI și reducere a zgomotului în timp real",
                "Valós idejű MI hangizoláció és zajszűrés",
                "AI απομόνωση φωνής και καταστολή θορύβου σε πραγματικό χρόνο",
                "AI изолиране на глас и шумопотискане в реално време",
                "AI izolacija glasa i uklanjanje buke u stvarnom vremenu",
                "AI izolacija glasu in odpravljanje šuma v realnem času",
                "DI balso izoliavimas ir triukšmo slopinimas realiuoju laiku",
                "MI balss izolācija un trokšņu slāpēšana reāllaikā",
                "Reaalajas AI hääle isoleerimine ja mürasummutus",
                "Reaaliaikainen tekoäly-ääneneristys ja melunvaimennus",
                "AI-röstisolering och brusreducering i realtid",
                "AI-stemmeisolering og støjreduktion i realtid",
                "Iżolament tal-vuċi AI u tnaqqis tal-istorbju f'ħin reali",
                "Aonrú gutha AI agus cosc torainn i bhfíor-am",
                "Изоляция голоса и шумоподавление в реальном времени"
            };
            d["inst_folder"] = new string[] {
                "Installation folder:", "Папка встановлення:", "Složka instalace:", "Priečinok inštalácie:",
                "Folder instalacji:", "Installationsordner:", "Dossier d'installation :", "Carpeta de instalación:",
                "Cartella di installazione:", "Pasta de instalação:", "Installatiemap:", "Dosar de instalare:",
                "Telepítési mappa:", "Φάκελος εγκατάστασης:", "Папка за инсталиране:", "Mapa za instalaciju:",
                "Namestitvena mapa:", "Diegimo aplankas:", "Instalācijas mape:", "Paigalduskaust:",
                "Asennuskansio:", "Installationsmapp:", "Installationsmappe:", "Folder tal-installazzjoni:",
                "Fillteán suiteála:", "Папка установки:"
            };
            d["btn_browse"] = new string[] {
                "Browse...", "Огляд...", "Procházet...", "Prehľadávať...", "Przeglądaj...", "Durchsuchen...", "Parcourir...", "Examinar...",
                "Sfoglia...", "Procurar...", "Bladeren...", "Răsfoire...", "Tallózás...", "Αναζήτηση...", "Преглед...", "Odaberi...",
                "Prebrskaj...", "Naršyti...", "Pārlūkot...", "Sirvi...", "Selaa...", "Bläddra...", "Gennemse...", "Fittex...", "Brabhsáil...", "Обзор..."
            };
            d["inst_space"] = new string[] {
                "Required disk space: ~45 MB", "Потрібно вільного місця на диску: ~45 МБ", "Potřebné volné místo na disku: ~45 MB", "Potrebné voľné miesto na disku: ~45 MB",
                "Wymagane wolne miejsce na dysku: ~45 MB", "Erforderlicher Speicherplatz: ~45 MB", "Espace disque requis : ~45 Mo", "Espacio requerido en disco: ~45 MB",
                "Spazio su disco richiesto: ~45 MB", "Espaço em disco necessário: ~45 MB", "Vereiste schijfruimte: ~45 MB", "Spațiu necesar pe disc: ~45 MB",
                "Szükséges lemezterület: ~45 MB", "Απαιτούμενος χώρος στον δίσκο: ~45 MB", "Необходимо свободно място: ~45 МБ", "Potreban prostor na disku: ~45 MB",
                "Potreben prostor na disku: ~45 MB", "Reikalinga vieta diske: ~45 MB", "Nepieciešamā vieta diskā: ~45 MB", "Vajalik kettaruum: ~45 MB",
                "Tarvittava levytila: ~45 Mt", "Erforderligt diskutrymme: ~45 MB", "Påkrævet diskplads: ~45 MB", "Spazju meħtieġ: ~45 MB",
                "Spás diosca riachtanach: ~45 MB", "Требуется свободного места на диске: ~45 МБ"
            };
            d["chk_desktop"] = new string[] {
                "Create a desktop shortcut", "Створити ярлик на робочому столі", "Vytvořit zástupce na ploše", "Vytvoriť odkaz na pracovnej ploche",
                "Utwórz skrót na pulpicie", "Desktop-Verknüpfung erstellen", "Créer un raccourci sur le Bureau", "Crear acceso directo en el escritorio",
                "Crea collegamento sul desktop", "Criar atalho no Ambiente de Trabalho", "Snelkoppeling op bureaublad maken", "Creează scurtătură pe Desktop",
                "Parancsikon létrehozása az Asztalon", "Δημιουργία συντόμευσης στην επιφάνεια εργασίας", "Създай пряк път на работния плот", "Stvori prečac na radnoj površini",
                "Ustvari bližnjico na namizju", "Sukurti nuorodą darbalaukyje", "Izveidot saīsni darbvirsmai", "Loo otsetee töölauale",
                "Luo pikakuvake työpöydälle", "Skapa en genväg på skrivbordet", "Opret genvej på skrivebordet", "Oħloq shortcut fuq id-Desktop",
                "Cruthaigh aicearra ar an Deasc", "Создать ярлык на рабочем столе"
            };
            d["chk_startmenu"] = new string[] {
                "Create a Start Menu shortcut", "Створити ярлик у меню «Пуск»", "Vytvořit zástupce v nabídce Start", "Vytvoriť odkaz v ponuke Štart",
                "Utwórz skrót w menu Start", "Startmenü-Verknüpfung erstellen", "Créer un raccourci dans le menu Démarrer", "Crear acceso directo en el menú Inicio",
                "Crea collegamento nel menu Start", "Criar atalho no menu Iniciar", "Snelkoppeling in menu Start maken", "Creează scurtătură în meniul Start",
                "Parancsikon létrehozása a Start menüben", "Δημιουργία συντόμευσης στο μενού Έναρξη", "Създай пряк път в менюто „Старт“", "Stvori prečac u izborniku Start",
                "Ustvari bližnjico v meniju Start", "Sukurti nuorodą meniu „Pradėti“", "Izveidot saīsni izvēlnē Sākt", "Loo otsetee menüüsse Start",
                "Luo pikakuvake Käynnistä-valikkoon", "Skapa en genväg i Start-menyn", "Opret genvej i menuen Start", "Oħloq shortcut fil-Menu Start",
                "Cruthaigh aicearra sa Roghchlár Tosaigh", "Создать ярлык в меню «Пуск»"
            };
            d["chk_autostart"] = new string[] {
                "Launch SoloVoice AI automatically when Windows starts",
                "Запускати SoloVoice AI автоматично під час входу у Windows",
                "Spouštět SoloVoice AI automaticky při startu Windows",
                "Spúšťať SoloVoice AI automaticky pri štarte Windows",
                "Uruchamiaj SoloVoice AI automatycznie przy starcie Windows",
                "SoloVoice AI beim Windows-Start automatisch starten",
                "Lancer SoloVoice AI automatiquement au démarrage de Windows",
                "Iniciar SoloVoice AI automáticamente al arrancar Windows",
                "Avvia automaticamente SoloVoice AI all'avvio di Windows",
                "Iniciar o SoloVoice AI automaticamente com o Windows",
                "SoloVoice AI automatisch starten bij het opstarten van Windows",
                "Pornește automat SoloVoice AI la pornirea Windows",
                "A SoloVoice AI automatikus indítása a Windows indulásakor",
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
                "Автоматически запускать SoloVoice AI при включении Windows"
            };
            d["inst_launch"] = new string[] {
                "Launch SoloVoice AI after installation", "Запустити SoloVoice AI після встановлення", "Spustit SoloVoice AI po instalaci", "Spustiť SoloVoice AI po inštalácii",
                "Uruchom SoloVoice AI po instalacji", "SoloVoice AI nach der Installation starten", "Lancer SoloVoice AI après l'installation", "Iniciar SoloVoice AI al finalizar",
                "Avvia SoloVoice AI al termine", "Iniciar SoloVoice AI após a instalação", "SoloVoice AI starten na installatie", "Pornește SoloVoice AI după instalare",
                "SoloVoice AI indítása a telepítés után", "Εκκίνηση SoloVoice AI μετά την εγκατάσταση", "Стартирай SoloVoice AI след инсталацията", "Pokreni SoloVoice AI nakon instalacije",
                "Zaženi SoloVoice AI po namestitvi", "Paleisti SoloVoice AI po įdiegimo", "Palaist SoloVoice AI pēc instalēšanas", "Käivita SoloVoice AI pärast paigaldamist",
                "Käynnistä SoloVoice AI asennuksen jälkeen", "Starta SoloVoice AI efter installationen", "Start SoloVoice AI efter installationen", "Iftaħ SoloVoice AI wara l-installazzjoni",
                "Seol SoloVoice AI tar éis na suiteála", "Запустить SoloVoice AI после установки"
            };
            d["chk_dotnet"] = new string[] {
                "Install Microsoft .NET 9.0 Desktop Runtime (required)",
                "Встановити Microsoft .NET 9.0 Desktop Runtime (необхідно для роботи)",
                "Nainstalovat Microsoft .NET 9.0 Desktop Runtime (vyžadováno)",
                "Nainštalovať Microsoft .NET 9.0 Desktop Runtime (vyžadované)",
                "Zainstaluj Microsoft .NET 9.0 Desktop Runtime (wymagane)",
                "Microsoft .NET 9.0 Desktop Runtime installieren (erforderlich)",
                "Installer Microsoft .NET 9.0 Desktop Runtime (requis)",
                "Instalar Microsoft .NET 9.0 Desktop Runtime (obligatorio)",
                "Installa Microsoft .NET 9.0 Desktop Runtime (richiesto)",
                "Instalar Microsoft .NET 9.0 Desktop Runtime (necessário)",
                "Microsoft .NET 9.0 Desktop Runtime installeren (vereist)",
                "Instalează Microsoft .NET 9.0 Desktop Runtime (necesar)",
                "Microsoft .NET 9.0 Desktop Runtime telepítése (szükséges)",
                "Εγκατάσταση Microsoft .NET 9.0 Desktop Runtime (απαιτείται)",
                "Инсталирай Microsoft .NET 9.0 Desktop Runtime (задължително)",
                "Instaliraj Microsoft .NET 9.0 Desktop Runtime (obavezno)",
                "Namesti Microsoft .NET 9.0 Desktop Runtime (zahtevano)",
                "Įdiegti Microsoft .NET 9.0 Desktop Runtime (būtina)",
                "Instalēt Microsoft .NET 9.0 Desktop Runtime (nepieciešams)",
                "Installi Microsoft .NET 9.0 Desktop Runtime (nõutav)",
                "Asenna Microsoft .NET 9.0 Desktop Runtime (vaaditaan)",
                "Installera Microsoft .NET 9.0 Desktop Runtime (krävs)",
                "Installer Microsoft .NET 9.0 Desktop Runtime (påkrævet)",
                "Installa Microsoft .NET 9.0 Desktop Runtime (meħtieġ)",
                "Suiteáil Microsoft .NET 9.0 Desktop Runtime (riachtanach)",
                "Установить Microsoft .NET 9.0 Desktop Runtime (необходимо для работы)"
            };
            d["btn_finish"] = new string[] {
                "Finish ✔", "Готово ✔", "Dokončit ✔", "Dokončiť ✔", "Zakończ ✔", "Fertig ✔", "Terminer ✔", "Finalizar ✔",
                "Fine ✔", "Concluir ✔", "Voltooien ✔", "Finalizare ✔", "Befejezés ✔", "Τέλος ✔", "Готово ✔", "Završi ✔",
                "Končaj ✔", "Baigti ✔", "Pabeigt ✔", "Valmis ✔", "Valmis ✔", "Slutför ✔", "Afslut ✔", "Lest ✔", "Críochnaigh ✔", "Готово ✔"
            };
            d["upd_done"] = new string[] {
                "Update installed successfully!", "Оновлення успішно встановлено!", "Aktualizace byla úspěšně nainstalována!", "Aktualizácia bola úspešne nainštalovaná!",
                "Aktualizacja zainstalowana pomyślnie!", "Update erfolgreich installiert!", "Mise à jour installée avec succès !", "¡Actualización instalada correctamente!",
                "Aggiornamento installato con successo!", "Atualização instalada com sucesso!", "Update succesvol geïnstalleerd!", "Actualizarea a fost instalată cu succes!",
                "A frissítés sikeresen telepítve!", "Η ενημέρωση εγκαταστάθηκε επιτυχώς!", "Обновлението е инсталирано успешно!", "Ažuriranje uspješno instalirano!",
                "Posodobitev je bila uspešno nameščena!", "Atnaujinimas sėkmingai įdiegtas!", "Atjauninājums veiksmīgi instalēts!", "Uuendus on edukalt paigaldatud!",
                "Päivitys asennettiin onnistuneesti!", "Uppdateringen har installerats!", "Opdateringen blev installeret!", "L-aġġornament ġie installat b'suċċess!",
                "Suiteáladh an nuashonrú go rathúil!", "Обновление успешно установлено!"
            };
            d["inst_done"] = new string[] {
                "Installation completed successfully.", "Встановлення успішно завершено.", "Instalace byla úspěšně dokončena.", "Inštalácia bola úspešne dokončená.",
                "Instalacja zakończona pomyślnie.", "Installation erfolgreich abgeschlossen.", "Installation terminée avec succès.", "Instalación completada correctamente.",
                "Installazione completata con successo.", "Instalação concluída com sucesso.", "Installatie succesvol voltooid.", "Instalarea s-a finalizat cu succes.",
                "A telepítés sikeresen befejeződött.", "Η εγκατάσταση ολοκληρώθηκε επιτυχώς.", "Инсталацията завърши успешно.", "Instalacija je uspješno završena.",
                "Namestitev je bila uspešno končana.", "Diegimas sėkmingai baigtas.", "Instalēšana veiksmīgi pabeigta.", "Paigaldamine on edukalt lõpule viidud.",
                "Asennus valmistui onnistuneesti.", "Installationen har slutförts.", "Installationen er fuldført.", "L-installazzjoni tlestiet b'suċċess.",
                "Críochnaíodh an tsuiteáil go rathúil.", "Установка успешно завершена."
            };
            d["btn_update"] = new string[] {
                "Update", "Оновити", "Aktualizovat", "Aktualizovať", "Aktualizuj", "Aktualisieren", "Mettre à jour", "Actualizar",
                "Aggiorna", "Atualizar", "Bijwerken", "Actualizează", "Frissítés", "Ενημέρωση", "Обнови", "Ažuriraj",
                "Posodobi", "Atnaujinti", "Atjaunināt", "Uuenda", "Päivitä", "Uppdatera", "Opdater", "Aġġorna", "Nuashonraigh", "Обновить"
            };
            d["btn_install"] = new string[] {
                "Install", "Встановити", "Instalovat", "Inštalovať", "Zainstaluj", "Installieren", "Installer", "Instalar",
                "Installa", "Instalar", "Installeren", "Instalează", "Telepítés", "Εγκατάσταση", "Инсталирай", "Instaliraj",
                "Namesti", "Įdiegti", "Instalēt", "Installi", "Asenna", "Installera", "Installer", "Installa", "Suiteáil", "Установить"
            };
            d["click_upd"] = new string[] {
                "Click 'Update' to continue.", "Натисніть «Оновити», щоб продовжити.", "Klikněte na „Aktualizovat“ pro pokračování.", "Kliknite na „Aktualizovať“ pre pokračovanie.",
                "Kliknij „Aktualizuj”, aby kontynuować.", "Klicken Sie auf „Aktualisieren“, um fortzufahren.", "Cliquez sur « Mettre à jour » pour continuer.", "Pulse «Actualizar» para continuar.",
                "Clicca su «Aggiorna» per continuare.", "Clique em «Atualizar» para continuar.", "Klik op 'Bijwerken' om door te gaan.", "Apăsați «Actualizează» pentru a continua.",
                "Kattintson a „Frissítés” gombra a folytatáshoz.", "Πατήστε «Ενημέρωση» για συνέχεια.", "Натиснете „Обнови“, за да продължите.", "Kliknite „Ažuriraj” za nastavak.",
                "Kliknite »Posodobi« za nadaljevanje.", "Spustelėkite „Atnaujinti“, kad tęstumėte.", "Noklikšķiniet uz “Atjaunināt”, lai turpinātu.", "Jätkamiseks klõpsake „Uuenda”.",
                "Jatka napsauttamalla ”Päivitä”.", "Klicka på ”Uppdatera” för att fortsätta.", "Klik på 'Opdater' for at fortsætte.", "Ikklikkja 'Aġġorna' biex tkompli.",
                "Cliceáil 'Nuashonraigh' chun leanúint ar aghaidh.", "Нажмите «Обновить», чтобы продолжить."
            };
            d["click_inst"] = new string[] {
                "Click 'Install' to continue.", "Натисніть «Встановити», щоб продовжити.", "Klikněte na „Instalovat“ pro pokračování.", "Kliknite na „Inštalovať“ pre pokračovanie.",
                "Kliknij „Zainstaluj”, aby kontynuować.", "Klicken Sie auf „Installieren“, um fortzufahren.", "Cliquez sur « Installer » pour continuer.", "Pulse «Instalar» para continuar.",
                "Clicca su «Installa» per continuare.", "Clique em «Instalar» para continuar.", "Klik op 'Installeren' om door te gaan.", "Apăsați «Instalează» pentru a continua.",
                "Kattintson a „Telepítés” gombra a folytatáshoz.", "Πατήστε «Εγκατάσταση» για συνέχεια.", "Натиснете „Инсталирай“, за да продължите.", "Kliknite „Instaliraj” za nastavak.",
                "Kliknite »Namesti« za nadaljevanje.", "Spustelėkite „Įdiegti“, kad tęstumėte.", "Noklikšķiniet uz “Instalēt”, lai turpinātu.", "Jätkamiseks klõpsake „Installi”.",
                "Jatka napsauttamalla ”Asenna”.", "Klicka på ”Installera” för att fortsätta.", "Klik på 'Installer' for at fortsætte.", "Ikklikkja 'Installa' biex tkompli.",
                "Cliceáil 'Suiteáil' chun leanúint ar aghaidh.", "Нажмите «Установить», чтобы продолжить."
            };
            d["dlg_folder"] = new string[] {
                "Select destination folder for SoloVoice AI:", "Оберіть папку для встановлення SoloVoice AI:", "Vyberte cílovou složku pro SoloVoice AI:", "Vyberte cieľový priečinok pre SoloVoice AI:",
                "Wybierz folder instalacji SoloVoice AI:", "Zielordner für SoloVoice AI auswählen:", "Choisissez le dossier d'installation :", "Seleccione la carpeta de instalación:",
                "Seleziona la cartella di installazione:", "Selecione a pasta de instalação:", "Selecteer de installatiemap:", "Selectați dosarul de instalare:",
                "Válassza ki a telepítési mappát:", "Επιλέξτε φάκελο εγκατάστασης:", "Изберете папка за инсталиране:", "Odaberite mapu za instalaciju:",
                "Izberite ciljno mapo za namestitev:", "Pasirinkite diegimo aplanką:", "Izvēlieties instalācijas mapi:", "Valige paigalduskaust:",
                "Valitse SoloVoice AI:n asennuskansio:", "Välj installationsmapp:", "Vælg installationsmappe:", "Agħżel il-folder tal-installazzjoni:",
                "Roghnaigh fillteán suiteála:", "Выберите папку для установки SoloVoice AI:"
            };
            d["err_folder"] = new string[] {
                "Please enter a valid installation folder.", "Вкажіть коректний шлях для встановлення.", "Zadejte platnou složku pro instalaci.", "Zadajte platný priečinok pre inštaláciu.",
                "Podaj prawidłowy folder instalacji.", "Bitte geben Sie einen gültigen Ordner an.", "Veuillez indiquer un dossier valide.", "Indique una carpeta de instalación válida.",
                "Inserisci una cartella valida.", "Indique uma pasta válida.", "Voer een geldige map in.", "Introduceți un dosar valid.",
                "Adjon meg érvényes mappát.", "Εισαγάγετε έγκυρο φάκελο εγκατάστασης.", "Въведете валидна папка за инсталиране.", "Unesite valjanu mapu za instalaciju.",
                "Vnesite veljavno mapo za namestitev.", "Įveskite tinkamą diegimo aplanką.", "Ievadiet derīgu instalācijas mapi.", "Sisestage kehtiv paigalduskaust.",
                "Anna kelvollinen asennuskansio.", "Ange en giltig installationsmapp.", "Angiv en gyldig installationsmappe.", "Daħħal folder validu.",
                "Cuir isteach fillteán bailí suiteála.", "Укажите корректный путь для установки."
            };
            d["st_closing"] = new string[] {
                "Closing running SoloVoice AI instance...", "Закриття запущеної копії SoloVoice AI...", "Ukončování běžící aplikace SoloVoice AI...", "Ukončovanie bežiacej aplikácie SoloVoice AI...",
                "Zamykanie uruchomionego programu...", "Laufende Instanz wird beendet...", "Fermeture de SoloVoice AI en cours...", "Cerrando SoloVoice AI en ejecución...",
                "Chiusura di SoloVoice AI in esecuzione...", "A fechar o SoloVoice AI em execução...", "Actieve SoloVoice AI afsluiten...", "Se închide SoloVoice AI...",
                "Futó SoloVoice AI bezárása...", "Κλείσιμο ενεργού SoloVoice AI...", "Затваряне на работещия SoloVoice AI...", "Zatvaranje pokrenutog programa...",
                "Zapiranje delujoče aplikacije...", "Uždaroma veikianti programa...", "Aizver darbojošos lietotni...", "Töötava SoloVoice AI sulgemine...",
                "Suljetaan käynnissä oleva SoloVoice AI...", "Stänger körande SoloVoice AI...", "Lukker kørende SoloVoice AI...", "Qed jagħlaq SoloVoice AI...",
                "SoloVoice AI atá ag rith á dhúnadh...", "Закрытие запущенной копии SoloVoice AI..."
            };
            d["st_prep"] = new string[] {
                "Preparing installation...", "Підготовка до встановлення...", "Příprava instalace...", "Príprava inštalácie...",
                "Przygotowywanie instalacji...", "Installation wird vorbereitet...", "Préparation de l'installation...", "Preparando la instalación...",
                "Preparazione dell'installazione...", "A preparar a instalação...", "Installatie voorbereiden...", "Se pregătește instalarea...",
                "Telepítés előkészítése...", "Προετοιμασία εγκατάστασης...", "Подготовка за инсталиране...", "Priprema instalacije...",
                "Priprava namestitve...", "Ruošiamasi diegimui...", "Sagatavo instalēšanu...", "Paigalduse ettevalmistamine...",
                "Valmistellaan asennusta...", "Förbereder installation...", "Forbereder installation...", "Qed jipprepara l-installazzjoni...",
                "Suiteáil á hullmhú...", "Подготовка к установке..."
            };
            d["st_dl_net"] = new string[] {
                "Downloading Microsoft .NET 9.0 Desktop Runtime...", "Завантаження Microsoft .NET 9.0 Desktop Runtime...", "Stahování Microsoft .NET 9.0 Desktop Runtime...", "Sťahovanie Microsoft .NET 9.0 Desktop Runtime...",
                "Pobieranie Microsoft .NET 9.0 Desktop Runtime...", "Microsoft .NET 9.0 Desktop Runtime wird geladen...", "Téléchargement de .NET 9.0 Desktop Runtime...", "Descargando .NET 9.0 Desktop Runtime...",
                "Download di .NET 9.0 Desktop Runtime...", "A transferir .NET 9.0 Desktop Runtime...", ".NET 9.0 Desktop Runtime downloaden...", "Se descarcă .NET 9.0 Desktop Runtime...",
                ".NET 9.0 Desktop Runtime letöltése...", "Λήψη Microsoft .NET 9.0 Desktop Runtime...", "Изтегляне на .NET 9.0 Desktop Runtime...", "Preuzimanje .NET 9.0 Desktop Runtime...",
                "Prenašanje .NET 9.0 Desktop Runtime...", "Atsiunčiama .NET 9.0 Desktop Runtime...", "Lejupielādē .NET 9.0 Desktop Runtime...", ".NET 9.0 Desktop Runtime allalaadimine...",
                "Ladataan Microsoft .NET 9.0 Desktop Runtime...", "Laddar ner .NET 9.0 Desktop Runtime...", "Henter .NET 9.0 Desktop Runtime...", "Qed iniżżel .NET 9.0 Desktop Runtime...",
                ".NET 9.0 Desktop Runtime á íoslódáil...", "Загрузка Microsoft .NET 9.0 Desktop Runtime..."
            };
            d["st_inst_net"] = new string[] {
                "Installing .NET 9.0 Desktop Runtime...", "Встановлення .NET 9.0 Desktop Runtime...", "Instalace .NET 9.0 Desktop Runtime...", "Inštalácia .NET 9.0 Desktop Runtime...",
                "Instalowanie .NET 9.0 Desktop Runtime...", ".NET 9.0 Desktop Runtime wird installiert...", "Installation de .NET 9.0 Desktop Runtime...", "Instalando .NET 9.0 Desktop Runtime...",
                "Installazione di .NET 9.0 Desktop Runtime...", "A instalar .NET 9.0 Desktop Runtime...", ".NET 9.0 Desktop Runtime installeren...", "Se instalează .NET 9.0 Desktop Runtime...",
                ".NET 9.0 Desktop Runtime telepítése...", "Εγκατάσταση .NET 9.0 Desktop Runtime...", "Инсталиране на .NET 9.0 Desktop Runtime...", "Instaliranje .NET 9.0 Desktop Runtime...",
                "Nameščanje .NET 9.0 Desktop Runtime...", "Diegiama .NET 9.0 Desktop Runtime...", "Instalē .NET 9.0 Desktop Runtime...", ".NET 9.0 Desktop Runtime installimine...",
                "Asennetaan .NET 9.0 Desktop Runtime...", "Installerar .NET 9.0 Desktop Runtime...", "Installerer .NET 9.0 Desktop Runtime...", "Qed jinstalla .NET 9.0 Desktop Runtime...",
                ".NET 9.0 Desktop Runtime á shuiteáil...", "Установка .NET 9.0 Desktop Runtime..."
            };
            d["st_upd_files"] = new string[] {
                "Updating application files...", "Оновлення файлів програми...", "Aktualizace souborů aplikace...", "Aktualizácia súborov aplikácie...",
                "Aktualizowanie plików programu...", "Programmdateien werden aktualisiert...", "Mise à jour des fichiers...", "Actualizando archivos...",
                "Aggiornamento file applicazione...", "A atualizar ficheiros...", "Programmabestanden bijwerken...", "Se actualizează fișierele...",
                "Programfájlok frissítése...", "Ενημέρωση αρχείων εφαρμογής...", "Обновяване на файловете...", "Ažuriranje datoteka...",
                "Posodabljanje datotek...", "Atnaujinami programos failai...", "Atjaunina lietotnes failus...", "Rakenduse failide uuendamine...",
                "Päivitetään sovellustiedostoja...", "Uppdaterar programfiler...", "Opdaterer programfiler...", "Qed jaġġorna l-fajls...",
                "Comhaid á nuashonrú...", "Обновление файлов программы..."
            };
            d["st_ext_files"] = new string[] {
                "Extracting application files...", "Копіювання файлів програми...", "Kopírování souborů aplikace...", "Kopírovanie súborov aplikácie...",
                "Rozpakowywanie plików programu...", "Programmdateien werden kopiert...", "Extraction des fichiers...", "Extrayendo archivos...",
                "Estrazione file applicazione...", "A extrair ficheiros...", "Programmabestanden uitpakken...", "Se extrag fișierele...",
                "Programfájlok másolása...", "Εξαγωγή αρχείων εφαρμογής...", "Копиране на файловете...", "Kopiranje datoteka...",
                "Kopiranje datotek...", "Kopijuojami programos failai...", "Kopē lietotnes failus...", "Rakenduse failide kopeerimine...",
                "Puretaan sovellustiedostoja...", "Extraherar programfiler...", "Udpakker programfiler...", "Qed joħroġ il-fajls...",
                "Comhaid á mbaint amach...", "Копирование файлов приложения..."
            };
            d["st_copy_pfx"] = new string[] {
                "Extracting: ", "Копіювання: ", "Kopírování: ", "Kopírovanie: ", "Kopiowanie: ", "Kopiere: ", "Copie : ", "Copiando: ",
                "Copia: ", "A copiar: ", "Kopiëren: ", "Copiere: ", "Másolás: ", "Αντιγραφή: ", "Копиране: ", "Kopiranje: ",
                "Kopiranje: ", "Kopijuojama: ", "Kopēšana: ", "Kopeerimine: ", "Kopioidaan: ", "Kopierar: ", "Kopierer: ", "Ikkopjar: ", "Ag cóipeáil: ", "Копирование: "
            };

            return d;
        }
    }

    internal static class Program
    {
        public const string AppVersion = SoloVoiceCommon.BuildInfo.AppVersion;
        private const string GracefulExitEventName = @"Local\SoloVoiceAI_GracefulExit_Event";

        public static void StopRunningSoloVoiceGracefully()
        {
            bool signaled = false;
            try
            {
                using (System.Threading.EventWaitHandle evt = System.Threading.EventWaitHandle.OpenExisting(GracefulExitEventName))
                {
                    evt.Set();
                    signaled = true;
                }
            }
            catch { }

            if (signaled)
            {
                Stopwatch sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 3500)
                {
                    Process[] running = Process.GetProcessesByName("SoloVoice");
                    bool anyAlive = false;
                    for (int i = 0; i < running.Length; i++)
                    {
                        try
                        {
                            if (!running[i].HasExited)
                                anyAlive = true;
                        }
                        catch { }
                        finally
                        {
                            running[i].Dispose();
                        }
                    }
                    if (!anyAlive)
                        break;
                    System.Threading.Thread.Sleep(120);
                }
            }

            foreach (var p in Process.GetProcessesByName("SoloVoice"))
            {
                try
                {
                    if (!p.HasExited)
                    {
                        if (p.CloseMainWindow())
                            p.WaitForExit(1200);
                        if (!p.HasExited)
                        {
                            p.Kill();
                            p.WaitForExit(2000);
                        }
                    }
                }
                catch { }
                finally
                {
                    p.Dispose();
                }
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void ApplyDarkTitleBar(IntPtr handle)
        {
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(handle, 20, ref useDark, 4) != 0)
                    DwmSetWindowAttribute(handle, 19, ref useDark, 4);
            }
            catch { }
        }

        public static bool DetectExistingInstallation(out string existingDir, out string existingVer, out string savedLang)
        {
            existingDir = null;
            existingVer = null;
            savedLang = null;

            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localApp))
                {
                    string seedFile = Path.Combine(localApp, "SoloVoice", "setup_seed.json");
                    if (File.Exists(seedFile))
                    {
                        string seedJson = File.ReadAllText(seedFile);
                        Match ms = Regex.Match(seedJson, "\"Language\"\\s*:\\s*\"([a-zA-Z]{2})\"");
                        if (ms.Success)
                        {
                            savedLang = SetupLoc.NormalizeCode(ms.Groups[1].Value);
                        }
                    }

                    if (string.IsNullOrEmpty(savedLang))
                    {
                        string cfgFile = Path.Combine(localApp, "SoloVoice", "solovoice_tse_v2.json");
                        if (File.Exists(cfgFile))
                        {
                            string json = File.ReadAllText(cfgFile);
                            Match m = Regex.Match(json, "\"Language\"\\s*:\\s*\"([a-zA-Z]{2})\"");
                            if (m.Success)
                            {
                                savedLang = SetupLoc.NormalizeCode(m.Groups[1].Value);
                            }
                        }
                    }
                }

                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SoloVoiceAI"))
                {
                    if (key != null)
                    {
                        string loc = key.GetValue("InstallLocation") as string;
                        string ver = key.GetValue("DisplayVersion") as string;
                        if (!string.IsNullOrWhiteSpace(loc) && File.Exists(Path.Combine(loc, "SoloVoice.exe")))
                        {
                            existingDir = loc;
                            existingVer = ver;
                            return true;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(localApp))
                {
                    string defDir = Path.Combine(localApp, "Programs", "SoloVoice AI");
                    if (File.Exists(Path.Combine(defDir, "SoloVoice.exe")))
                    {
                        existingDir = defDir;
                        return true;
                    }
                }
            }
            catch { }

            return false;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Any(a => string.Equals(a, "--verify", StringComparison.OrdinalIgnoreCase)))
            {
                if (!SetupLoc.VerifyTable())
                {
                    Console.Error.WriteLine("ERROR: SetupLoc 26-language table incomplete!");
                    return 5;
                }
                string ver;
                bool hasNet9 = RuntimeDetector.IsDotNet9DesktopInstalled(out ver);
                string exDir, exVer, sLang;
                bool hasExisting = DetectExistingInstallation(out exDir, out exVer, out sLang);
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("SoloVoiceSetup.payload.zip"))
                {
                    if (s == null || s.Length < 1000000)
                    {
                        Console.Error.WriteLine("ERROR: Embedded payload.zip missing!");
                        return 2;
                    }
                    Console.WriteLine(string.Format(
                        "[Setup Verify] OK! Version={0} | Payload={1:F2} MB | DotNet9Installed={2} ({3}) | UpdateMode={4} ({5}) | Languages={6}",
                        AppVersion, s.Length / 1048576.0, hasNet9, ver ?? "none", hasExisting, exDir ?? "fresh", SetupLoc.Languages.Length));
                }
                return 0;
            }

            if (args != null && args.Any(a => string.Equals(a, "--silent-update", StringComparison.OrdinalIgnoreCase)))
            {
                return RunSilentUpdate(args);
            }

            try { SetProcessDPIAware(); } catch { }
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string existingDir, existingVer, savedLang;
            bool isUpdate = DetectExistingInstallation(out existingDir, out existingVer, out savedLang);

            using (var langDlg = new LanguageSelectorDialog(savedLang))
            {
                if (langDlg.ShowDialog() != DialogResult.OK)
                    return 0;

                Application.Run(new SetupForm(langDlg.SelectedLangCode, isUpdate, existingDir, existingVer));
            }

            return 0;
        }

        private static int RunSilentUpdate(string[] args)
        {
            try
            {
                string targetDir = null;
                int waitPid = 0;
                bool relaunch = false;
                bool relaunchInTray = false;

                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--silent-update", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                    {
                        targetDir = args[++i];
                    }
                    else if (string.Equals(args[i], "--wait-pid", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        int.TryParse(args[++i], out waitPid);
                    }
                    else if (string.Equals(args[i], "--relaunch-tray", StringComparison.OrdinalIgnoreCase))
                    {
                        relaunch = true;
                        relaunchInTray = true;
                    }
                    else if (string.Equals(args[i], "--relaunch", StringComparison.OrdinalIgnoreCase))
                    {
                        relaunch = true;
                    }
                }

                if (string.IsNullOrWhiteSpace(targetDir))
                {
                    string exDir, exVer, sLang;
                    if (DetectExistingInstallation(out exDir, out exVer, out sLang))
                        targetDir = exDir;
                }

                if (string.IsNullOrWhiteSpace(targetDir))
                    return 3;

                if (waitPid > 0)
                {
                    try
                    {
                        using (var p = Process.GetProcessById(waitPid))
                        {
                            p.WaitForExit(8000);
                        }
                    }
                    catch { }
                }

                Program.StopRunningSoloVoiceGracefully();

                System.Threading.Thread.Sleep(250);

                ExtractPayloadToDirectory(targetDir, null);

                string exePath = Path.Combine(targetDir, "SoloVoice.exe");
                string iconPath = Path.Combine(targetDir, "SoloVoice.ico");
                SetupForm.RegisterUninstaller(targetDir, iconPath);

                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SoloVoice AI.lnk");
                string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "SoloVoice AI.lnk");
                if (File.Exists(desktopLnk))
                    SetupForm.CreateShortcut(desktopLnk, exePath, targetDir, iconPath, "SoloVoice AI");
                if (File.Exists(startMenuLnk))
                    SetupForm.CreateShortcut(startMenuLnk, exePath, targetDir, iconPath, "SoloVoice AI");

                if (relaunch && File.Exists(exePath))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = exePath,
                            Arguments = relaunchInTray ? "--autostart" : "",
                            WorkingDirectory = targetDir,
                            UseShellExecute = true
                        });
                    }
                    catch { }
                }

                return 0;
            }
            catch
            {
                return 4;
            }
        }

        public static void ExtractPayloadToDirectory(string targetDir, Action<string, int> progressCallback)
        {
            Directory.CreateDirectory(targetDir);
            string normalizedTarget = Path.GetFullPath(targetDir);

            using (Stream resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SoloVoiceSetup.payload.zip"))
            {
                if (resStream == null)
                    throw new Exception("Embedded application archive missing.");

                using (var archive = new ZipArchive(resStream, ZipArchiveMode.Read))
                {
                    int total = Math.Max(1, archive.Entries.Count);
                    int idx = 0;

                    foreach (var entry in archive.Entries)
                    {
                        idx++;
                        string fullPath = Path.GetFullPath(Path.Combine(targetDir, entry.FullName));
                        if (!fullPath.StartsWith(normalizedTarget, StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(fullPath);
                            continue;
                        }

                        string parent = Path.GetDirectoryName(fullPath);
                        if (!string.IsNullOrEmpty(parent))
                            Directory.CreateDirectory(parent);

                        Exception lastErr = null;
                        for (int attempt = 0; attempt < 20; attempt++)
                        {
                            try
                            {
                                entry.ExtractToFile(fullPath, overwrite: true);
                                lastErr = null;
                                break;
                            }
                            catch (Exception ex)
                            {
                                lastErr = ex;
                                System.Threading.Thread.Sleep(250);
                            }
                        }
                        if (lastErr != null)
                            throw lastErr;

                        if (progressCallback != null)
                        {
                            int p = 60 + (idx * 30 / total);
                            progressCallback(entry.Name, p);
                        }
                    }
                }
            }
        }
    }

    internal static class LogoPainter
    {
        public static Icon LoadEmbeddedIcon()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("SoloVoiceSetup.SoloVoice.ico"))
                {
                    if (s != null) return new Icon(s);
                }
            }
            catch { }
            return null;
        }

        public static void DrawLogo(Graphics g, float x, float y, float size)
        {
            float r = size * 0.26f;
            float d = r * 2f;
            using (var path = new GraphicsPath())
            {
                path.AddArc(x, y, d, d, 180, 90);
                path.AddArc(x + size - d, y, d, d, 270, 90);
                path.AddArc(x + size - d, y + size - d, d, d, 0, 90);
                path.AddArc(x, y + size - d, d, d, 90, 90);
                path.CloseFigure();

                using (var brush = new LinearGradientBrush(
                    new RectangleF(x, y, size, size),
                    Color.FromArgb(16, 185, 129),
                    Color.FromArgb(79, 70, 229),
                    45f))
                {
                    g.FillPath(brush, path);
                }
            }

            float cx = x + size * 0.5f;
            float capW = size * 0.24f;
            float capH = size * 0.36f;
            float capX = cx - capW * 0.5f;
            float capY = y + size * 0.20f;

            using (var micPath = new GraphicsPath())
            {
                micPath.AddArc(capX, capY, capW, capW, 180, 90);
                micPath.AddArc(capX, capY, capW, capW, 270, 90);
                micPath.AddArc(capX, capY + capH - capW, capW, capW, 0, 90);
                micPath.AddArc(capX, capY + capH - capW, capW, capW, 90, 90);
                micPath.CloseFigure();
                g.FillPath(Brushes.White, micPath);
            }

            using (var pen = new Pen(Color.White, Math.Max(2f, size * 0.075f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float arcW = size * 0.42f;
                float arcH = size * 0.36f;
                g.DrawArc(pen, cx - arcW * 0.5f, y + size * 0.32f, arcW, arcH, 0f, 180f);
                g.DrawLine(pen, cx, y + size * 0.68f, cx, y + size * 0.80f);
                g.DrawLine(pen, cx - size * 0.13f, y + size * 0.80f, cx + size * 0.13f, y + size * 0.80f);
            }
        }
    }

    internal sealed class LanguageSelectorDialog : Form
    {
        public string SelectedLangCode { get; private set; }
        private readonly ComboBox _combo;
        private readonly Label _lblTitle;
        private readonly Label _lblHint;
        private readonly Button _btnOk;
        private readonly Button _btnCancel;

        public LanguageSelectorDialog(string preferredLangCode)
        {
            Text = "SoloVoice AI Setup";
            ClientSize = new Size(430, 220);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(11, 15, 23);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9.5f);
            HandleCreated += (s, e) => Program.ApplyDarkTitleBar(Handle);

            var ico = LogoPainter.LoadEmbeddedIcon();
            if (ico != null) Icon = ico;

            Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                LogoPainter.DrawLogo(e.Graphics, 24, 22, 44);
            };

            _lblTitle = new Label
            {
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(80, 18),
                Size = new Size(330, 24),
                BackColor = Color.Transparent
            };

            _lblHint = new Label
            {
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(226, 232, 240),
                Location = new Point(80, 42),
                Size = new Size(330, 38),
                BackColor = Color.Transparent
            };

            _combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(24, 96),
                Size = new Size(382, 32),
                MaxDropDownItems = 12,
                IntegralHeight = false,
                BackColor = Color.FromArgb(19, 26, 40),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5f)
            };
            foreach (var item in SetupLoc.Languages)
            {
                _combo.Items.Add(item);
            }
            _combo.SelectedIndex = SetupLoc.IndexOfCode(preferredLangCode);

            _btnOk = new Button
            {
                Text = "OK",
                Location = new Point(176, 158),
                Size = new Size(122, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(99, 102, 241),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnOk.FlatAppearance.BorderColor = Color.FromArgb(129, 140, 248);
            _btnOk.Click += (s, e) =>
            {
                var opt = _combo.SelectedItem as SetupLangOption;
                SelectedLangCode = opt != null ? opt.Code : "en";
                DialogResult = DialogResult.OK;
                Close();
            };

            _btnCancel = new Button
            {
                Location = new Point(306, 158),
                Size = new Size(100, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnCancel.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            _combo.SelectedIndexChanged += (s, e) => RefreshDialogLabels();
            RefreshDialogLabels();

            AcceptButton = _btnOk;
            CancelButton = _btnCancel;

            Controls.Add(_lblTitle);
            Controls.Add(_lblHint);
            Controls.Add(_combo);
            Controls.Add(_btnOk);
            Controls.Add(_btnCancel);
        }

        private void RefreshDialogLabels()
        {
            var opt = _combo.SelectedItem as SetupLangOption;
            string c = opt != null ? opt.Code : "en";

            _lblTitle.Text = SetupLoc.Get(c, "sel_title");
            _lblHint.Text = SetupLoc.Get(c, "sel_hint");
            _btnOk.Text = SetupLoc.Get(c, "btn_continue");
            _btnCancel.Text = SetupLoc.Get(c, "btn_cancel");
        }
    }

    internal static class RuntimeDetector
    {
        private static bool IsSupportedMajor(string ver)
        {
            if (string.IsNullOrEmpty(ver)) return false;
            int dot = ver.IndexOf('.');
            int major;
            return int.TryParse(dot > 0 ? ver.Substring(0, dot) : ver, out major) && major >= 9;
        }

        public static bool IsDotNet9DesktopInstalled(out string detectedVersion)
        {
            detectedVersion = null;
            try
            {
                string progFilesX64 = Environment.GetEnvironmentVariable("ProgramW6432")
                                      ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if (!string.IsNullOrEmpty(progFilesX64))
                {
                    string sharedDesktop = Path.Combine(progFilesX64, "dotnet", "shared", "Microsoft.WindowsDesktop.App");
                    if (Directory.Exists(sharedDesktop))
                    {
                        var dirs = Directory.GetDirectories(sharedDesktop)
                                            .Where(d => IsSupportedMajor(Path.GetFileName(d)))
                                            .OrderByDescending(d => d)
                                            .ToArray();
                        foreach (string dir in dirs)
                        {
                            if (File.Exists(Path.Combine(dir, "PresentationFramework.dll")))
                            {
                                detectedVersion = Path.GetFileName(dir);
                                return true;
                            }
                        }
                    }
                }

                using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var key = hklm.OpenSubKey(@"SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App"))
                {
                    if (key != null)
                    {
                        foreach (string valName in key.GetValueNames())
                        {
                            if (IsSupportedMajor(valName))
                            {
                                object v = key.GetValue(valName);
                                if (v is int && (int)v == 1)
                                {
                                    detectedVersion = valName;
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            return false;
        }
    }

    internal sealed class SetupForm : Form
    {
        private const string DotNet9InstallerUrl = "https://aka.ms/dotnet/9.0/windowsdesktop-runtime-win-x64.exe";

        private readonly Color BgDeep = Color.FromArgb(11, 15, 23);
        private readonly Color BgCard = Color.FromArgb(19, 26, 40);
        private readonly Color BgInput = Color.FromArgb(14, 19, 30);
        private readonly Color BorderSubtle = Color.FromArgb(38, 50, 74);
        private readonly Color AccentIndigo = Color.FromArgb(99, 102, 241);
        private readonly Color AccentEmerald = Color.FromArgb(16, 185, 129);
        private readonly Color TextPrimary = Color.White;
        private readonly Color TextSecondary = Color.FromArgb(235, 240, 248);

        private string _langCode;
        private readonly bool _isUpdateMode;
        private readonly string _existingInstallDir;
        private readonly string _existingVersion;
        private readonly bool _dotNetAlreadyInstalled;

        private Label _lblTitle;
        private Label _lblSub;
        private ComboBox _cmbLang;
        private Label _lblPathHeader;
        private TextBox _txtPath;
        private Button _btnBrowse;
        private Label _lblSpace;

        private CheckBox _chkDotNet;
        private CheckBox _chkDesktopShortcut;
        private CheckBox _chkStartMenuShortcut;
        private CheckBox _chkAutostart;
        private CheckBox _chkLaunchAfter;
        private ProgressBar _progressBar;
        private Label _lblProgress;
        private Button _btnInstall;
        private Button _btnCancel;

        private bool _installFinished;
        private string _installedExePath;

        public SetupForm(string langCode, bool isUpdateMode, string existingInstallDir, string existingVersion)
        {
            _langCode = SetupLoc.NormalizeCode(langCode);
            _isUpdateMode = isUpdateMode;
            _existingInstallDir = existingInstallDir;
            _existingVersion = existingVersion;

            string ver;
            _dotNetAlreadyInstalled = RuntimeDetector.IsDotNet9DesktopInstalled(out ver);

            int formHeight;
            if (_isUpdateMode)
            {
                formHeight = _dotNetAlreadyInstalled ? 328 : 406;
            }
            else
            {
                formHeight = _dotNetAlreadyInstalled ? 456 : 534;
            }

            ClientSize = new Size(620, formHeight);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDeep;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            HandleCreated += (s, e) => Program.ApplyDarkTitleBar(Handle);

            var ico = LogoPainter.LoadEmbeddedIcon();
            if (ico != null) Icon = ico;

            BuildUi();
            ApplyLanguageText();
        }

        private string L(string key)
        {
            return SetupLoc.Get(_langCode, key);
        }

        private void BuildUi()
        {
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 84,
                BackColor = Color.FromArgb(15, 21, 34)
            };
            headerPanel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                LogoPainter.DrawLogo(e.Graphics, 22, 16, 50);
                using (var pen = new Pen(BorderSubtle, 1f))
                    e.Graphics.DrawLine(pen, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1);
            };

            _lblTitle = new Label
            {
                Font = new Font("Segoe UI", 13.8f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(84, 15),
                Size = new Size(360, 28),
                BackColor = Color.Transparent
            };

            _lblSub = new Label
            {
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = TextSecondary,
                Location = new Point(86, 45),
                Size = new Size(362, 34),
                BackColor = Color.Transparent
            };

            _cmbLang = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(450, 26),
                Size = new Size(148, 28),
                DropDownWidth = 230,
                MaxDropDownItems = 12,
                IntegralHeight = false,
                BackColor = Color.FromArgb(24, 33, 52),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f)
            };
            foreach (var opt in SetupLoc.Languages)
            {
                _cmbLang.Items.Add(opt);
            }
            _cmbLang.SelectedIndex = SetupLoc.IndexOfCode(_langCode);
            _cmbLang.SelectedIndexChanged += (s, e) =>
            {
                var sel = _cmbLang.SelectedItem as SetupLangOption;
                if (sel != null)
                {
                    _langCode = sel.Code;
                    ApplyLanguageText();
                }
            };

            headerPanel.Controls.Add(_lblTitle);
            headerPanel.Controls.Add(_lblSub);
            headerPanel.Controls.Add(_cmbLang);
            Controls.Add(headerPanel);

            int curY = 102;

            // Card 1: Installation / Update Folder
            var pathCard = CreateCard(24, curY, 572, 96);
            _lblPathHeader = new Label
            {
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoSize = true,
                Location = new Point(16, 12)
            };

            string defaultDir = (_isUpdateMode && !string.IsNullOrWhiteSpace(_existingInstallDir))
                ? _existingInstallDir
                : Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    "SoloVoice AI");

            _txtPath = new TextBox
            {
                Text = defaultDir,
                Location = new Point(16, 40),
                Size = new Size(_isUpdateMode ? 540 : 428, 28),
                ReadOnly = _isUpdateMode,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f)
            };

            _btnBrowse = new Button
            {
                Location = new Point(452, 38),
                Size = new Size(104, 30),
                Visible = !_isUpdateMode,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = TextPrimary,
                Cursor = Cursors.Hand
            };
            _btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(56, 71, 102);
            _btnBrowse.Click += BtnBrowse_Click;

            _lblSpace = new Label
            {
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = TextSecondary,
                AutoSize = true,
                Location = new Point(16, 71)
            };

            pathCard.Controls.Add(_lblPathHeader);
            pathCard.Controls.Add(_txtPath);
            pathCard.Controls.Add(_btnBrowse);
            pathCard.Controls.Add(_lblSpace);
            Controls.Add(pathCard);

            curY += 110;

            // Card 2: Shown ONLY if .NET 9.0 Desktop Runtime is NOT installed
            if (!_dotNetAlreadyInstalled)
            {
                var netCard = CreateCard(24, curY, 572, 66);
                _chkDotNet = new CheckBox
                {
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(18, 22),
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    ForeColor = Color.White,
                    Cursor = Cursors.Hand
                };
                netCard.Controls.Add(_chkDotNet);
                Controls.Add(netCard);
                curY += 78;
            }

            // Card 3: Shortcuts & Optional Windows Autostart (Fresh Install only; Autostart UNCHECKED by default!)
            if (!_isUpdateMode)
            {
                var optCard = CreateCard(24, curY, 572, 114);
                _chkDesktopShortcut = new CheckBox
                {
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(18, 16),
                    ForeColor = TextPrimary,
                    Cursor = Cursors.Hand
                };

                _chkStartMenuShortcut = new CheckBox
                {
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(18, 46),
                    ForeColor = TextPrimary,
                    Cursor = Cursors.Hand
                };

                _chkAutostart = new CheckBox
                {
                    Checked = false, // Disabled by default unless user explicitly opts in!
                    AutoSize = true,
                    Location = new Point(18, 76),
                    ForeColor = TextPrimary,
                    Cursor = Cursors.Hand
                };

                optCard.Controls.Add(_chkDesktopShortcut);
                optCard.Controls.Add(_chkStartMenuShortcut);
                optCard.Controls.Add(_chkAutostart);
                Controls.Add(optCard);
                curY += 128;
            }

            // Progress & Action Bar
            _lblProgress = new Label
            {
                Font = new Font("Segoe UI", 9f),
                ForeColor = TextSecondary,
                Location = new Point(26, curY),
                Size = new Size(570, 20)
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(24, curY + 22),
                Size = new Size(572, 11),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Style = ProgressBarStyle.Continuous
            };

            _chkLaunchAfter = new CheckBox
            {
                Checked = true,
                AutoSize = true,
                Location = new Point(24, curY + 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            _btnInstall = new Button
            {
                Location = new Point(348, curY + 44),
                Size = new Size(142, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = AccentIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnInstall.FlatAppearance.BorderColor = Color.FromArgb(129, 140, 248);
            _btnInstall.Click += BtnInstall_Click;

            _btnCancel = new Button
            {
                Location = new Point(498, curY + 44),
                Size = new Size(98, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = TextPrimary,
                Cursor = Cursors.Hand
            };
            _btnCancel.FlatAppearance.BorderColor = BorderSubtle;
            _btnCancel.Click += (s, e) => Close();

            Controls.Add(_lblProgress);
            Controls.Add(_progressBar);
            Controls.Add(_chkLaunchAfter);
            Controls.Add(_btnInstall);
            Controls.Add(_btnCancel);
        }

        private void ApplyLanguageText()
        {
            if (_isUpdateMode)
            {
                Text = L("upd_title");
                _lblTitle.Text = Text + " (v" + Program.AppVersion + ")";
                _lblSub.Text = L("upd_sub");
                _lblPathHeader.Text = L("upd_folder");
                _lblSpace.Text = L("upd_space");
                _chkLaunchAfter.Text = L("upd_launch");
            }
            else
            {
                Text = L("inst_title");
                _lblTitle.Text = Text + " (v" + Program.AppVersion + ")";
                _lblSub.Text = L("inst_sub");
                _lblPathHeader.Text = L("inst_folder");
                _btnBrowse.Text = L("btn_browse");
                _lblSpace.Text = L("inst_space");

                if (_chkDesktopShortcut != null)
                    _chkDesktopShortcut.Text = L("chk_desktop");
                if (_chkStartMenuShortcut != null)
                    _chkStartMenuShortcut.Text = L("chk_startmenu");
                if (_chkAutostart != null)
                    _chkAutostart.Text = L("chk_autostart");

                _chkLaunchAfter.Text = L("inst_launch");
            }

            if (_chkDotNet != null)
            {
                _chkDotNet.Text = L("chk_dotnet");
            }

            if (_installFinished)
            {
                _btnInstall.Text = L("btn_finish");
                _lblProgress.Text = _isUpdateMode ? L("upd_done") : L("inst_done");
            }
            else
            {
                _btnInstall.Text = _isUpdateMode ? L("btn_update") : L("btn_install");
                _btnCancel.Text = L("btn_cancel");
                if (_progressBar.Value == 0)
                {
                    _lblProgress.Text = _isUpdateMode ? L("click_upd") : L("click_inst");
                }
            }
        }

        private Panel CreateCard(int x, int y, int w, int h)
        {
            var panel = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = BgCard
            };
            panel.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderSubtle, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            return panel;
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = L("dlg_folder");
                dlg.ShowNewFolderButton = true;
                if (Directory.Exists(_txtPath.Text))
                    dlg.SelectedPath = _txtPath.Text;

                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    string picked = dlg.SelectedPath.TrimEnd('\\', '/');
                    if (!picked.EndsWith("SoloVoice AI", StringComparison.OrdinalIgnoreCase) &&
                        !picked.EndsWith("SoloVoice", StringComparison.OrdinalIgnoreCase))
                    {
                        picked = Path.Combine(picked, "SoloVoice AI");
                    }
                    _txtPath.Text = picked;
                }
            }
        }

        private async void BtnInstall_Click(object sender, EventArgs e)
        {
            if (_installFinished)
            {
                if (_chkLaunchAfter.Checked && !string.IsNullOrEmpty(_installedExePath) && File.Exists(_installedExePath))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = _installedExePath,
                            WorkingDirectory = Path.GetDirectoryName(_installedExePath),
                            UseShellExecute = true
                        });
                    }
                    catch { }
                }
                Close();
                return;
            }

            string targetDir = (_txtPath.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(targetDir))
            {
                MessageBox.Show(this, L("err_folder"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool needDotNet = !_dotNetAlreadyInstalled && (_chkDotNet != null && _chkDotNet.Checked);
            bool createDesktop = !_isUpdateMode && (_chkDesktopShortcut != null && _chkDesktopShortcut.Checked);
            bool createStartMenu = !_isUpdateMode && (_chkStartMenuShortcut != null && _chkStartMenuShortcut.Checked);
            bool enableAutostart = !_isUpdateMode && (_chkAutostart != null && _chkAutostart.Checked);

            SetControlsEnabled(false);

            try
            {
                SetStatus(_isUpdateMode ? L("st_closing") : L("st_prep"), 5);

                await Task.Run(() => Program.StopRunningSoloVoiceGracefully());

                if (needDotNet)
                {
                    string tempRuntimeExe = Path.Combine(Path.GetTempPath(), "windowsdesktop-runtime-9.0-win-x64.exe");
                    SetStatus(L("st_dl_net"), 10);

                    await DownloadFileWithProgressAsync(DotNet9InstallerUrl, tempRuntimeExe, 10, 50);

                    SetStatus(L("st_inst_net"), 52);

                    int exitCode = await Task.Run(() =>
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = tempRuntimeExe,
                            Arguments = "/install /quiet /norestart",
                            UseShellExecute = true,
                            Verb = "runas"
                        };
                        using (var proc = Process.Start(psi))
                        {
                            if (proc == null) return -1;
                            proc.WaitForExit();
                            return proc.ExitCode;
                        }
                    });

                    try { File.Delete(tempRuntimeExe); } catch { }

                    if (exitCode != 0 && exitCode != 1638 && exitCode != 3010)
                    {
                        throw new Exception(".NET 9.0 Desktop Runtime installation failed (code " + exitCode + ").");
                    }
                }

                SetStatus(_isUpdateMode ? L("st_upd_files") : L("st_ext_files"), 60);
                await Task.Run(() => ExtractEmbeddedPayload(targetDir));

                _installedExePath = Path.Combine(targetDir, "SoloVoice.exe");
                SaveSelectedPreferences(_langCode, !_isUpdateMode, enableAutostart, _installedExePath);

                string iconPath = Path.Combine(targetDir, "SoloVoice.ico");
                string desc = "SoloVoice AI";

                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SoloVoice AI.lnk");
                string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "SoloVoice AI.lnk");

                if (_isUpdateMode)
                {
                    if (File.Exists(desktopLnk))
                        CreateShortcut(desktopLnk, _installedExePath, targetDir, iconPath, desc);
                    if (File.Exists(startMenuLnk))
                        CreateShortcut(startMenuLnk, _installedExePath, targetDir, iconPath, desc);
                }
                else
                {
                    if (createDesktop)
                        CreateShortcut(desktopLnk, _installedExePath, targetDir, iconPath, desc);
                    if (createStartMenu)
                        CreateShortcut(startMenuLnk, _installedExePath, targetDir, iconPath, desc);
                }

                RegisterUninstaller(targetDir, iconPath);

                SetStatus(_isUpdateMode ? L("upd_done") : L("inst_done"), 100);
                _lblProgress.ForeColor = AccentEmerald;
                _lblProgress.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

                _installFinished = true;
                _btnInstall.Text = L("btn_finish");
                _btnInstall.BackColor = AccentEmerald;
                _btnInstall.Enabled = true;
                _btnCancel.Visible = false;
                _btnInstall.Location = new Point(454, _btnInstall.Location.Y);
                _chkLaunchAfter.Enabled = true;
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message, 0);
                _lblProgress.ForeColor = Color.FromArgb(244, 63, 94);
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                SetControlsEnabled(true);
            }
        }

        private static void WriteTextAtomically(string targetPath, string content)
        {
            string dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string tmpPath = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var sw = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
                {
                    sw.Write(content);
                    sw.Flush();
                    fs.Flush(true);
                }

                if (File.Exists(targetPath))
                {
                    try
                    {
                        File.Replace(tmpPath, targetPath, null, true);
                        return;
                    }
                    catch { }
                }

                File.Copy(tmpPath, targetPath, true);
            }
            finally
            {
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
            }
        }

        private static void SaveSelectedPreferences(string langCode, bool isFreshInstall, bool enableAutostart, string exePath)
        {
            try
            {
                string safeLang = SetupLoc.NormalizeCode(langCode);
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrWhiteSpace(localAppData))
                {
                    string cfgDir = Path.Combine(localAppData, "SoloVoice");
                    Directory.CreateDirectory(cfgDir);
                    string cfgPath = Path.Combine(cfgDir, "solovoice_tse_v2.json");
                    string seedPath = Path.Combine(cfgDir, "setup_seed.json");

                    string autoBool = enableAutostart ? "true" : "false";
                    string freshBool = isFreshInstall ? "true" : "false";

                    // Never regex-edit an existing solovoice_tse_v2.json containing neural voice tensors!
                    // Write a tiny atomic setup_seed.json that SoloVoice merges via System.Text.Json on startup.
                    string seedJson = "{\"Language\":\"" + safeLang + "\",\"StartWithWindows\":" + autoBool + ",\"ApplyAutostart\":" + freshBool + "}";
                    WriteTextAtomically(seedPath, seedJson);

                    if (!File.Exists(cfgPath))
                    {
                        WriteTextAtomically(cfgPath, "{\"Settings\":{\"Language\":\"" + safeLang + "\",\"StartWithWindows\":" + autoBool + "}}");
                    }
                }

                if (isFreshInstall)
                {
                    using (var runKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                    {
                        if (runKey != null)
                        {
                            if (enableAutostart && File.Exists(exePath))
                                runKey.SetValue("SoloVoiceAI", "\"" + exePath + "\" --autostart");
                            else
                                runKey.DeleteValue("SoloVoiceAI", false);
                        }
                    }
                }
            }
            catch { }
        }

        private void SetControlsEnabled(bool enabled)
        {
            _txtPath.Enabled = enabled;
            if (_btnBrowse != null) _btnBrowse.Enabled = enabled;
            _cmbLang.Enabled = enabled;
            if (_chkDotNet != null) _chkDotNet.Enabled = enabled;
            if (_chkDesktopShortcut != null) _chkDesktopShortcut.Enabled = enabled;
            if (_chkStartMenuShortcut != null) _chkStartMenuShortcut.Enabled = enabled;
            if (_chkAutostart != null) _chkAutostart.Enabled = enabled;
            _btnInstall.Enabled = enabled;
            _btnCancel.Enabled = enabled;
        }

        private void SetStatus(string text, int progress)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => SetStatus(text, progress)));
                return;
            }
            _lblProgress.Text = text;
            _progressBar.Value = Math.Max(0, Math.Min(100, progress));
        }

        private Task DownloadFileWithProgressAsync(string url, string destFile, int startProg, int endProg)
        {
            var tcs = new TaskCompletionSource<bool>();
            var wc = new WebClient();
            wc.Headers.Add("User-Agent", "Mozilla/5.0 SoloVoiceSetup/2.0");

            wc.DownloadProgressChanged += (s, e) =>
            {
                int mapped = startProg + (endProg - startProg) * e.ProgressPercentage / 100;
                double mbRecv = e.BytesReceived / 1048576.0;
                double mbTotal = e.TotalBytesToReceive > 0 ? e.TotalBytesToReceive / 1048576.0 : 58.0;
                SetStatus(string.Format(".NET 9.0 Runtime: {0}% ({1:F1} / {2:F1} MB)", e.ProgressPercentage, mbRecv, mbTotal), mapped);
            };

            wc.DownloadFileCompleted += (s, e) =>
            {
                wc.Dispose();
                if (e.Error != null)
                    tcs.TrySetException(new Exception(e.Error.Message));
                else if (e.Cancelled)
                    tcs.TrySetCanceled();
                else
                    tcs.TrySetResult(true);
            };

            wc.DownloadFileAsync(new Uri(url), destFile);
            return tcs.Task;
        }

        private void ExtractEmbeddedPayload(string targetDir)
        {
            string prefix = L("st_copy_pfx");
            Program.ExtractPayloadToDirectory(targetDir, (name, p) =>
            {
                SetStatus(prefix + name, p);
            });
        }

        internal static void CreateShortcut(string lnkPath, string targetExe, string workingDir, string iconPath, string description)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            object shell = Activator.CreateInstance(shellType);
            try
            {
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath + ",0" });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                Marshal.FinalReleaseComObject(shortcut);
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }

        internal static void RegisterUninstaller(string installDir, string iconPath)
        {
            try
            {
                string uninstallExe = Path.Combine(installDir, "Uninstall.exe");
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SoloVoiceAI"))
                {
                    if (key == null) return;
                    key.SetValue("DisplayName", "SoloVoice AI");
                    key.SetValue("DisplayVersion", Program.AppVersion);
                    key.SetValue("Publisher", "SoloVoice AI");
                    key.SetValue("InstallLocation", installDir);
                    key.SetValue("DisplayIcon", iconPath);
                    key.SetValue("UninstallString", "\"" + uninstallExe + "\"");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    key.SetValue("EstimatedSize", 45000, RegistryValueKind.DWord);
                }
            }
            catch { }
        }
    }
}
