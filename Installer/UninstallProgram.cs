using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SoloVoiceUninstall
{
    static class Program
    {
        private static readonly string[] Codes = new string[]
        {
            "en", "uk", "cs", "sk", "pl", "de", "fr", "es", "it", "pt", "nl", "ro", "hu",
            "el", "bg", "hr", "sl", "lt", "lv", "et", "fi", "sv", "da", "mt", "ga", "ru"
        };

        private static string NormalizeCode(string raw)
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

            for (int i = 0; i < Codes.Length; i++)
            {
                if (Codes[i] == raw) return raw;
            }
            return "en";
        }

        private static string DetectLangCode()
        {
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localApp))
                {
                    string cfg = Path.Combine(localApp, "SoloVoice", "solovoice_tse_v2.json");
                    if (File.Exists(cfg))
                    {
                        string json = File.ReadAllText(cfg);
                        Match m = Regex.Match(json, "\"Language\"\\s*:\\s*\"([a-zA-Z]{2})\"");
                        if (m.Success)
                            return NormalizeCode(m.Groups[1].Value);
                    }
                }
            }
            catch { }

            return NormalizeCode(null);
        }

        private static string Pick26(string code, string[] vals)
        {
            for (int i = 0; i < Codes.Length && i < vals.Length; i++)
            {
                if (Codes[i] == code) return vals[i];
            }
            return vals[0];
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            string lang = DetectLangCode();

            string confirmBody = Pick26(lang, new string[]
            {
                "Are you sure you want to uninstall SoloVoice AI?",
                "Видалити SoloVoice AI та ярлики з комп'ютера?",
                "Opravdu chcete odinstalovat SoloVoice AI z počítače?",
                "Naozaj chcete odinštalovať SoloVoice AI z počítača?",
                "Czy na pewno chcesz odinstalować SoloVoice AI?",
                "Möchten Sie SoloVoice AI wirklich deinstallieren?",
                "Voulez-vous vraiment désinstaller SoloVoice AI ?",
                "¿Está seguro de que desea desinstalar SoloVoice AI?",
                "Vuoi davvero disinstallare SoloVoice AI?",
                "Tem a certeza de que deseja desinstalar o SoloVoice AI?",
                "Weet u zeker dat u SoloVoice AI wilt verwijderen?",
                "Sigur doriți să dezinstalați SoloVoice AI?",
                "Biztosan el szeretné távolítani a SoloVoice AI alkalmazást?",
                "Είστε βέβαιοι ότι θέλετε να απεγκαταστήσετε το SoloVoice AI;",
                "Сигурни ли сте, че искате да деинсталирате SoloVoice AI?",
                "Jeste li sigurni da želite deinstalirati SoloVoice AI?",
                "Ali ste prepričani, da želite odstraniti SoloVoice AI?",
                "Ar tikrai norite pašalinti „SoloVoice AI“?",
                "Vai tiešām vēlaties atinstalēt SoloVoice AI?",
                "Kas olete kindel, et soovite SoloVoice AI desinstallida?",
                "Haluatko varmasti poistaa SoloVoice AI -sovelluksen?",
                "Är du säker på att du vill avinstallera SoloVoice AI?",
                "Er du sikker på, at du vil afinstallere SoloVoice AI?",
                "Ċert li trid tneħħi SoloVoice AI?",
                "An bhfuil tú cinnte gur mhaith leat SoloVoice AI a dhíshuiteáil?",
                "Удалить SoloVoice AI и ярлыки с компьютера?"
            });

            string confirmTitle = Pick26(lang, new string[]
            {
                "Uninstall SoloVoice AI",
                "Видалення SoloVoice AI",
                "Odinstalace SoloVoice AI",
                "Odinštalácia SoloVoice AI",
                "Odinstaluj SoloVoice AI",
                "SoloVoice AI deinstallieren",
                "Désinstaller SoloVoice AI",
                "Desinstalar SoloVoice AI",
                "Disinstalla SoloVoice AI",
                "Desinstalar SoloVoice AI",
                "SoloVoice AI verwijderen",
                "Dezinstalare SoloVoice AI",
                "SoloVoice AI eltávolítása",
                "Απεγκατάσταση SoloVoice AI",
                "Деинсталиране на SoloVoice AI",
                "Deinstalacija SoloVoice AI",
                "Odstranitev SoloVoice AI",
                "Pašalinti SoloVoice AI",
                "Atinstalēt SoloVoice AI",
                "SoloVoice AI eemaldamine",
                "Poista SoloVoice AI",
                "Avinstallera SoloVoice AI",
                "Afinstaller SoloVoice AI",
                "Neħħi SoloVoice AI",
                "Díshuiteáil SoloVoice AI",
                "Удаление SoloVoice AI"
            });

            var res = MessageBox.Show(confirmBody, confirmTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (res != DialogResult.Yes)
                return;

            try
            {
                foreach (var p in Process.GetProcessesByName("SoloVoice"))
                {
                    try { p.Kill(); p.WaitForExit(1500); } catch { }
                }

                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SoloVoice AI.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

                string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "SoloVoice AI.lnk");
                if (File.Exists(startMenuLnk)) File.Delete(startMenuLnk);

                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SoloVoiceAI", false);
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (runKey != null)
                        runKey.DeleteValue("SoloVoiceAI", false);
                }

                string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
                string cmdArgs = string.Format("/C timeout /t 2 /nobreak > NUL & rmdir /s /q \"{0}\"", appDir);
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = cmdArgs,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });

                string doneMsg = Pick26(lang, new string[]
                {
                    "SoloVoice AI has been uninstalled.",
                    "SoloVoice AI успішно видалено.",
                    "SoloVoice AI byl úspěšně odinstalován.",
                    "SoloVoice AI bol úspešne odinštalovaný.",
                    "Program SoloVoice AI został odinstalowany.",
                    "SoloVoice AI wurde erfolgreich deinstalliert.",
                    "SoloVoice AI a été désinstallé avec succès.",
                    "SoloVoice AI se ha desinstalado correctamente.",
                    "SoloVoice AI è stato disinstallato con successo.",
                    "O SoloVoice AI foi desinstalado com sucesso.",
                    "SoloVoice AI is succesvol verwijderd.",
                    "SoloVoice AI a fost dezinstalat cu succes.",
                    "A SoloVoice AI sikeresen eltávolítva.",
                    "Το SoloVoice AI απεγκαταστάθηκε επιτυχώς.",
                    "SoloVoice AI беше деинсталиран успешно.",
                    "SoloVoice AI je uspješno deinstaliran.",
                    "SoloVoice AI je bil uspešno odstranjen.",
                    "„SoloVoice AI“ sėkmingai pašalinta.",
                    "SoloVoice AI ir veiksmīgi atinstalēts.",
                    "SoloVoice AI on edukalt eemaldatud.",
                    "SoloVoice AI on poistettu.",
                    "SoloVoice AI har avinstallerats.",
                    "SoloVoice AI er blevet afinstalleret.",
                    "SoloVoice AI tneħħa b'suċċess.",
                    "Díshuiteáladh SoloVoice AI.",
                    "SoloVoice AI успешно удалён."
                });

                MessageBox.Show(doneMsg, "SoloVoice AI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "SoloVoice AI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
