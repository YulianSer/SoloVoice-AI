using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("SoloVoice AI Uninstaller")]
[assembly: AssemblyProduct("SoloVoice AI")]

namespace SoloVoiceUninstall
{
    static class Program
    {
        private const string GracefulExitEventName = @"Local\SoloVoiceAI_GracefulExit_Event";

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
                    string seed = Path.Combine(localApp, "SoloVoice", "setup_seed.json");
                    if (File.Exists(seed))
                    {
                        string seedJson = File.ReadAllText(seed);
                        Match ms = Regex.Match(seedJson, "\"Language\"\\s*:\\s*\"([a-zA-Z]{2})\"");
                        if (ms.Success)
                            return NormalizeCode(ms.Groups[1].Value);
                    }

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

        private static void ShutdownAndRestoreMicrophone(string appDir)
        {
            // 1. Signal running SoloVoice AI (even when minimized to system tray) to restore real Windows mic & exit cleanly
            bool signaled = false;
            try
            {
                using (EventWaitHandle evt = EventWaitHandle.OpenExisting(GracefulExitEventName))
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
                    Thread.Sleep(120);
                }
            }

            // 2. Fallback termination if any hung process is still alive after graceful timeout
            foreach (Process p in Process.GetProcessesByName("SoloVoice"))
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
                            p.WaitForExit(1500);
                        }
                    }
                }
                catch { }
                finally
                {
                    p.Dispose();
                }
            }

            // 3. Always run headless --restore-mic helper before removing binaries so Windows default mic
            //    and per-app AudioPolicyConfig bindings are guaranteed restored even if SoloVoice wasn't running!
            try
            {
                string soloExe = Path.Combine(appDir, "SoloVoice.exe");
                if (File.Exists(soloExe))
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = soloExe,
                        Arguments = "--restore-mic",
                        WorkingDirectory = appDir,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden,
                        UseShellExecute = false
                    };
                    using (Process helper = Process.Start(psi))
                    {
                        if (helper != null)
                            helper.WaitForExit(4500);
                    }
                }
            }
            catch { }
        }

        private static bool IsSafeAppDirectoryToRemove(string dirPath)
        {
            if (string.IsNullOrWhiteSpace(dirPath))
                return false;

            try
            {
                string full = Path.GetFullPath(dirPath).TrimEnd('\\', '/');
                string root = Path.GetPathRoot(full);
                if (!string.IsNullOrEmpty(root) && string.Equals(full, root.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                    return false;

                if (full.Length < 12)
                    return false;

                // Ensure directory actually looks like a SoloVoice installation folder
                bool hasMarker = File.Exists(Path.Combine(full, "SoloVoice.exe"))
                                 || File.Exists(Path.Combine(full, "SoloVoice.dll"))
                                 || File.Exists(Path.Combine(full, "Uninstall.exe"));
                if (!hasMarker)
                    return false;

                string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\', '/');
                string deskDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory).TrimEnd('\\', '/');
                string userDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\', '/');
                string pfDir = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).TrimEnd('\\', '/');
                string pfx86Dir = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86).TrimEnd('\\', '/');

                if (string.Equals(full, winDir, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(full, deskDir, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(full, userDir, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(full, pfDir, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(full, pfx86Dir, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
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

            string deleteDataQuestion = Pick26(lang, new string[]
            {
                "Do you also want to delete your saved voice profile and settings?",
                "Видалити також збережений голосовий профіль і налаштування?",
                "Chcete smazat také uložený hlasový profil a nastavení?",
                "Chcete vymazať aj uložený hlasový profil a nastavenia?",
                "Czy chcesz również usunąć zapisany profil głosowy i ustawienia?",
                "Möchten Sie auch Ihr gespeichertes Stimmprofil und Ihre Einstellungen löschen?",
                "Voulez-vous également supprimer votre profil vocal et vos paramètres enregistrés ?",
                "¿Desea eliminar también su perfil de voz guardado y sus ajustes?",
                "Vuoi eliminare anche il profilo vocale salvato e le impostazioni?",
                "Deseja também eliminar o seu perfil de voz guardado e as definições?",
                "Wilt u ook uw opgeslagen stemprofiel en instellingen verwijderen?",
                "Doriți să ștergeți și profilul vocal salvat și setările?",
                "Szeretné törölni a mentett hangprofilt és a beállításokat is?",
                "Θέλετε επίσης να διαγράψετε το αποθηκευμένο προφίλ φωνής και τις ρυθμίσεις;",
                "Искате ли да изтриете също запазения гласов профил и настройките?",
                "Želite li izbrisati i spremljeni glasovni profil te postavke?",
                "Ali želite izbrisati tudi shranjeni glasovni profil in nastavitve?",
                "Ar taip pat norite ištrinti išsaugotą balso profilį ir nustatymus?",
                "Vai vēlaties dzēst arī saglabāto balss profilu un iestatījumus?",
                "Kas soovite kustutada ka salvestatud hääleprofiili ja seaded?",
                "Haluatko poistaa myös tallennetun ääniprofiilin ja asetukset?",
                "Vill du även ta bort din sparade röstprofil och dina inställningar?",
                "Vil du også slette din gemte stemmeprofil og dine indstillinger?",
                "Trid tħassar ukoll il-profil tal-vuċi u s-settings salvati?",
                "Ar mhaith leat do phróifíl gutha shábháilte agus socruithe a scriosadh freisin?",
                "Удалить также сохранённый голосовой профиль и настройки?"
            });

            bool removeUserData = false;
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localApp) && Directory.Exists(Path.Combine(localApp, "SoloVoice")))
                {
                    var dataRes = MessageBox.Show(
                        deleteDataQuestion,
                        confirmTitle,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button2);
                    removeUserData = (dataRes == DialogResult.Yes);
                }
            }
            catch { }

            try
            {
                string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');

                // Gracefully stop SoloVoice AI and restore user's real Windows default microphone BEFORE deleting files
                ShutdownAndRestoreMicrophone(appDir);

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

                // Clean up temporary auto-update downloads
                try
                {
                    string tempUpd = Path.Combine(Path.GetTempPath(), "SoloVoice_AutoUpdate");
                    if (Directory.Exists(tempUpd))
                        Directory.Delete(tempUpd, true);
                }
                catch { }

                // Optionally remove %LocalAppData%\SoloVoice if requested by user
                if (removeUserData)
                {
                    try
                    {
                        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        if (!string.IsNullOrEmpty(localApp))
                        {
                            string cfgDir = Path.Combine(localApp, "SoloVoice");
                            if (Directory.Exists(cfgDir))
                                Directory.Delete(cfgDir, true);
                        }
                    }
                    catch { }
                }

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

                // Show completion dialog FIRST while Uninstall.exe is still alive, and ONLY start the delayed
                // folder self-delete command right before exiting Main() so Uninstall.exe never locks its own directory!
                MessageBox.Show(doneMsg, "SoloVoice AI", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (IsSafeAppDirectoryToRemove(appDir))
                {
                    string cmdArgs = string.Format(
                        "/C ping 127.0.0.1 -n 3 > NUL & rmdir /s /q \"{0}\" > NUL 2>&1",
                        appDir);
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = cmdArgs,
                        WorkingDirectory = Path.GetTempPath(),
                        WindowStyle = ProcessWindowStyle.Hidden,
                        CreateNoWindow = true,
                        UseShellExecute = false
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "SoloVoice AI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
