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
                            return m.Groups[1].Value.ToLowerInvariant();
                    }
                }
            }
            catch { }

            string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            if (ui == "uk" || ui == "ua") return "uk";
            if (ui == "cs" || ui == "cz" || ui == "sk") return "cs";
            if (ui == "ru" || ui == "be" || ui == "kk") return "ru";
            if (ui == "pl") return "pl";
            if (ui == "de") return "de";
            if (ui == "es") return "es";
            if (ui == "fr") return "fr";
            return "en";
        }

        private static string T(string code, string ru, string en, string uk, string cs, string pl, string de, string es, string fr)
        {
            if (code == "ru") return ru;
            if (code == "uk") return uk;
            if (code == "cs") return cs;
            if (code == "pl") return pl;
            if (code == "de") return de;
            if (code == "es") return es;
            if (code == "fr") return fr;
            return en;
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            string lang = DetectLangCode();

            string confirmBody = T(lang,
                "Удалить SoloVoice AI и ярлыки с компьютера?",
                "Are you sure you want to uninstall SoloVoice AI?",
                "Видалити SoloVoice AI та ярлики з комп'ютера?",
                "Opravdu chcete odinstalovat SoloVoice AI z počítače?",
                "Czy na pewno chcesz odinstalować SoloVoice AI?",
                "Möchten Sie SoloVoice AI wirklich deinstallieren?",
                "¿Está seguro de que desea desinstalar SoloVoice AI?",
                "Voulez-vous vraiment désinstaller SoloVoice AI ?");

            string confirmTitle = T(lang,
                "Удаление SoloVoice AI",
                "Uninstall SoloVoice AI",
                "Видалення SoloVoice AI",
                "Odinstalace SoloVoice AI",
                "Odinstaluj SoloVoice AI",
                "SoloVoice AI deinstallieren",
                "Desinstalar SoloVoice AI",
                "Désinstaller SoloVoice AI");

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

                string doneMsg = T(lang,
                    "SoloVoice AI успешно удалён.",
                    "SoloVoice AI has been uninstalled.",
                    "SoloVoice AI успішно видалено.",
                    "SoloVoice AI byl úspěšně odinstalován.",
                    "Program SoloVoice AI został odinstalowany.",
                    "SoloVoice AI wurde erfolgreich deinstalliert.",
                    "SoloVoice AI se ha desinstalado correctamente.",
                    "SoloVoice AI a été désinstallé avec succès.");

                MessageBox.Show(doneMsg, "SoloVoice AI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "SoloVoice AI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
