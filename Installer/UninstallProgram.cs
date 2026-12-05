using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SoloVoiceUninstall
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            bool isRu = (ui == "ru" || ui == "be" || ui == "uk" || ui == "kk");

            var res = MessageBox.Show(
                isRu ? "Удалить SoloVoice AI и ярлыки с компьютера?" : "Are you sure you want to uninstall SoloVoice AI?",
                isRu ? "Удаление SoloVoice AI" : "Uninstall SoloVoice AI",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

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

                MessageBox.Show(
                    isRu ? "SoloVoice AI успешно удалён." : "SoloVoice AI has been uninstalled.",
                    "SoloVoice AI",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "SoloVoice AI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
