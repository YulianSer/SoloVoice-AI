using System;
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
[assembly: AssemblyDescription("SoloVoice AI Multilingual Installer & Updater")]
[assembly: AssemblyVersion("1.0.4.0")]
[assembly: AssemblyFileVersion("1.0.4.0")]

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
            new SetupLangOption("ru", "Русский (Russian)"),
            new SetupLangOption("pl", "Polski (Polish)"),
            new SetupLangOption("de", "Deutsch (German)"),
            new SetupLangOption("es", "Español (Spanish)"),
            new SetupLangOption("fr", "Français (French)")
        };

        public static string NormalizeCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                raw = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

            raw = raw.Trim().ToLowerInvariant();
            if (raw.Length > 2) raw = raw.Substring(0, 2);

            if (raw == "uk" || raw == "ua") return "uk";
            if (raw == "cs" || raw == "cz" || raw == "sk") return "cs";
            if (raw == "ru" || raw == "be" || raw == "kk") return "ru";
            if (raw == "pl") return "pl";
            if (raw == "de") return "de";
            if (raw == "es") return "es";
            if (raw == "fr") return "fr";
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

        public static string T(string code, string ru, string en, string uk, string cs, string pl, string de, string es, string fr)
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
    }

    internal static class Program
    {
        public const string AppVersion = "1.0.4";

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

            // Always show the startup language selector so the user can choose installation & app language across all 8 languages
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

                foreach (var p in Process.GetProcessesByName("SoloVoice"))
                {
                    try
                    {
                        if (p.CloseMainWindow())
                            p.WaitForExit(1200);
                        if (!p.HasExited)
                        {
                            p.Kill();
                            p.WaitForExit(2000);
                        }
                    }
                    catch { }
                }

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
            ClientSize = new Size(420, 215);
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
                Location = new Point(80, 20),
                Size = new Size(320, 24),
                BackColor = Color.Transparent
            };

            _lblHint = new Label
            {
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(226, 232, 240),
                Location = new Point(80, 44),
                Size = new Size(320, 34),
                BackColor = Color.Transparent
            };

            _combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(24, 94),
                Size = new Size(372, 32),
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
                Location = new Point(176, 154),
                Size = new Size(112, 36),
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
                Location = new Point(296, 154),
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

            _lblTitle.Text = SetupLoc.T(c,
                "Выберите язык",
                "Select Language",
                "Оберіть мову",
                "Vyberte jazyk",
                "Wybierz język",
                "Sprache wählen",
                "Seleccionar idioma",
                "Choisir la langue");

            _lblHint.Text = SetupLoc.T(c,
                "Этот язык будет использоваться в установщике и в самом приложении SoloVoice AI:",
                "This language will be used for Setup and inside the SoloVoice AI application:",
                "Ця мова використовуватиметься в установнику та в самій програмі SoloVoice AI:",
                "Tento jazyk bude použit v instalátoru i přímo v aplikaci SoloVoice AI:",
                "Ten język będzie używany w instalatorze oraz w aplikacji SoloVoice AI:",
                "Diese Sprache wird im Setup und in der Anwendung SoloVoice AI verwendet:",
                "Este idioma se usará en el instalador y dentro de SoloVoice AI:",
                "Cette langue sera utilisée pour l'installation et dans l'application SoloVoice AI :");

            _btnOk.Text = SetupLoc.T(c,
                "Продолжить", "Continue", "Продовжити", "Pokračovat", "Dalej", "Weiter", "Continuar", "Continuer");

            _btnCancel.Text = SetupLoc.T(c,
                "Отмена", "Cancel", "Скасувати", "Zrušit", "Anuluj", "Abbrechen", "Cancelar", "Annuler");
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
                formHeight = _dotNetAlreadyInstalled ? 426 : 504;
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

        private string T(string ru, string en, string uk, string cs, string pl, string de, string es, string fr)
        {
            return SetupLoc.T(_langCode, ru, en, uk, cs, pl, de, es, fr);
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
                Font = new Font("Segoe UI", 14.2f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(84, 15),
                Size = new Size(372, 28),
                BackColor = Color.Transparent
            };

            _lblSub = new Label
            {
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                ForeColor = TextSecondary,
                Location = new Point(86, 45),
                Size = new Size(375, 34),
                BackColor = Color.Transparent
            };

            _cmbLang = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(464, 26),
                Size = new Size(134, 28),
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

            // Card 3: Shortcuts (Fresh Install only)
            if (!_isUpdateMode)
            {
                var optCard = CreateCard(24, curY, 572, 86);
                _chkDesktopShortcut = new CheckBox
                {
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(18, 18),
                    ForeColor = TextPrimary,
                    Cursor = Cursors.Hand
                };

                _chkStartMenuShortcut = new CheckBox
                {
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(18, 48),
                    ForeColor = TextPrimary,
                    Cursor = Cursors.Hand
                };

                optCard.Controls.Add(_chkDesktopShortcut);
                optCard.Controls.Add(_chkStartMenuShortcut);
                Controls.Add(optCard);
                curY += 100;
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
                Text = T("Обновление SoloVoice AI", "Update SoloVoice AI", "Оновлення SoloVoice AI", "Aktualizace SoloVoice AI",
                         "Aktualizacja SoloVoice AI", "SoloVoice AI aktualisieren", "Actualizar SoloVoice AI", "Mettre à jour SoloVoice AI");
                _lblTitle.Text = Text + " (v" + Program.AppVersion + ")";
                _lblSub.Text = T(
                    "Найдена установленная версия — обновим без сброса голосового профиля и настроек",
                    "Existing installation found — updating without resetting your voice profile or settings",
                    "Знайдено встановлену версію — оновимо без скидання голосового профілю та налаштувань",
                    "Nalezena nainstalovaná verze — aktualizujeme bez smazání hlasového profilu a nastavení",
                    "Wykryto zainstalowaną wersję — aktualizacja zachowa profil głosowy i ustawienia",
                    "Installation gefunden — Update ohne Verlust Ihres Stimmprofils und Ihrer Einstellungen",
                    "Instalación detectada — se actualizará conservando su perfil de voz y ajustes",
                    "Installation détectée — mise à jour en conservant votre profil vocal et vos réglages");

                _lblPathHeader.Text = T(
                    "Установленная папка программы:", "Installed application folder:", "Встановлена папка програми:", "Nainstalovaná složka aplikace:",
                    "Zainstalowany folder programu:", "Installierter Programmordner:", "Carpeta de la aplicación instalada:", "Dossier de l'application installée :");
                _lblSpace.Text = T(
                    "Режим обновления: будут обновлены только файлы приложения.",
                    "In-place update mode: only application binaries will be updated.",
                    "Режим оновлення: будуть оновлені лише файли програми.",
                    "Režim aktualizace: budou aktualizovány pouze soubory aplikace.",
                    "Tryb aktualizacji: zostaną zaktualizowane tylko pliki programu.",
                    "Update-Modus: Es werden nur die Programmdateien aktualisiert.",
                    "Modo de actualización: solo se actualizarán los archivos del programa.",
                    "Mode mise à jour : seuls les fichiers de l'application seront mis à jour.");

                _chkLaunchAfter.Text = T(
                    "Запустить обновлённый SoloVoice AI", "Launch updated SoloVoice AI", "Запустити оновлений SoloVoice AI", "Spustit aktualizovaný SoloVoice AI",
                    "Uruchom zaktualizowany SoloVoice AI", "SoloVoice AI nach Update starten", "Iniciar SoloVoice AI actualizado", "Lancer SoloVoice AI mis à jour");
            }
            else
            {
                Text = T("Установка SoloVoice AI", "SoloVoice AI Setup", "Встановлення SoloVoice AI", "Instalace SoloVoice AI",
                         "Instalacja SoloVoice AI", "SoloVoice AI Setup", "Instalación de SoloVoice AI", "Installation de SoloVoice AI");
                _lblTitle.Text = Text + " (v" + Program.AppVersion + ")";
                _lblSub.Text = T(
                    "Изоляция голоса и шумоподавление в реальном времени",
                    "Real-time AI voice isolation and noise suppression",
                    "ШІ-ізоляція голосу та шумозаглушення в реальному часі",
                    "AI izolace hlasu a potlačení šumu v reálném čase",
                    "Izolacja głosu AI i redukcja szumów w czasie rzeczywistym",
                    "Echtzeit-KI-Stimmisolierung und Rauschunterdrückung",
                    "Aislamiento de voz y supresión de ruido con IA en tiempo real",
                    "Isolation vocale IA et réduction du bruit en temps réel");

                _lblPathHeader.Text = T(
                    "Папка установки:", "Installation folder:", "Папка встановлення:", "Složka instalace:",
                    "Folder instalacji:", "Installationsordner:", "Carpeta de instalación:", "Dossier d'installation :");
                _btnBrowse.Text = T(
                    "Обзор...", "Browse...", "Огляд...", "Procházet...",
                    "Przeglądaj...", "Durchsuchen...", "Examinar...", "Parcourir...");
                _lblSpace.Text = T(
                    "Требуется свободного места на диске: ~45 МБ", "Required disk space: ~45 MB", "Потрібно вільного місця на диску: ~45 МБ", "Potřebné volné místo na disku: ~45 MB",
                    "Wymagane wolne miejsce na dysku: ~45 MB", "Erforderlicher Speicherplatz: ~45 MB", "Espacio requerido en disco: ~45 MB", "Espace disque requis : ~45 Mo");

                if (_chkDesktopShortcut != null)
                    _chkDesktopShortcut.Text = T(
                        "Создать ярлык на рабочем столе", "Create a desktop shortcut", "Створити ярлик на робочому столі", "Vytvořit zástupce na ploše",
                        "Utwórz skrót na pulpicie", "Desktop-Verknüpfung erstellen", "Crear acceso directo en el escritorio", "Créer un raccourci sur le Bureau");
                if (_chkStartMenuShortcut != null)
                    _chkStartMenuShortcut.Text = T(
                        "Создать ярлык в меню «Пуск»", "Create a Start Menu shortcut", "Створити ярлик у меню «Пуск»", "Vytvořit zástupce v nabídce Start",
                        "Utwórz skrót w menu Start", "Startmenü-Verknüpfung erstellen", "Crear acceso directo en el menú Inicio", "Créer un raccourci dans le menu Démarrer");

                _chkLaunchAfter.Text = T(
                    "Запустить SoloVoice AI после установки", "Launch SoloVoice AI after installation", "Запустити SoloVoice AI після встановлення", "Spustit SoloVoice AI po instalaci",
                    "Uruchom SoloVoice AI po instalacji", "SoloVoice AI nach der Installation starten", "Iniciar SoloVoice AI al finalizar", "Lancer SoloVoice AI après l'installation");
            }

            if (_chkDotNet != null)
            {
                _chkDotNet.Text = T(
                    "Установить Microsoft .NET 9.0 Desktop Runtime (необходимо для работы)",
                    "Install Microsoft .NET 9.0 Desktop Runtime (required)",
                    "Встановити Microsoft .NET 9.0 Desktop Runtime (необхідно для роботи)",
                    "Nainstalovat Microsoft .NET 9.0 Desktop Runtime (vyžadováno)",
                    "Zainstaluj Microsoft .NET 9.0 Desktop Runtime (wymagane)",
                    "Microsoft .NET 9.0 Desktop Runtime installieren (erforderlich)",
                    "Instalar Microsoft .NET 9.0 Desktop Runtime (obligatorio)",
                    "Installer Microsoft .NET 9.0 Desktop Runtime (requis)");
            }

            if (_installFinished)
            {
                _btnInstall.Text = T("Готово ✔", "Finish ✔", "Готово ✔", "Dokončit ✔", "Zakończ ✔", "Fertig ✔", "Finalizar ✔", "Terminer ✔");
                _lblProgress.Text = _isUpdateMode
                    ? T("Обновление успешно установлено!", "Update installed successfully!", "Оновлення успішно встановлено!", "Aktualizace byla úspěšně nainstalována!",
                        "Aktualizacja zainstalowana pomyślnie!", "Update erfolgreich installiert!", "¡Actualización instalada correctamente!", "Mise à jour installée avec succès !")
                    : T("Установка успешно завершена.", "Installation completed successfully.", "Встановлення успішно завершено.", "Instalace byla úspěšně dokončena.",
                        "Instalacja zakończona pomyślnie.", "Installation erfolgreich abgeschlossen.", "Instalación completada correctamente.", "Installation terminée avec succès.");
            }
            else
            {
                _btnInstall.Text = _isUpdateMode
                    ? T("Обновить", "Update", "Оновити", "Aktualizovat", "Aktualizuj", "Aktualisieren", "Actualizar", "Mettre à jour")
                    : T("Установить", "Install", "Встановити", "Instalovat", "Zainstaluj", "Installieren", "Instalar", "Installer");
                _btnCancel.Text = T("Отмена", "Cancel", "Скасувати", "Zrušit", "Anuluj", "Abbrechen", "Cancelar", "Annuler");
                if (_progressBar.Value == 0)
                {
                    _lblProgress.Text = _isUpdateMode
                        ? T("Нажмите «Обновить», чтобы продолжить.", "Click 'Update' to continue.", "Натисніть «Оновити», щоб продовжити.", "Klikněte na „Aktualizovat“ pro pokračování.",
                            "Kliknij „Aktualizuj”, aby kontynuować.", "Klicken Sie auf „Aktualisieren“, um fortzufahren.", "Pulse «Actualizar» para continuar.", "Cliquez sur « Mettre à jour » pour continuer.")
                        : T("Нажмите «Установить», чтобы продолжить.", "Click 'Install' to continue.", "Натисніть «Встановити», щоб продовжити.", "Klikněte na „Instalovat“ pro pokračování.",
                            "Kliknij „Zainstaluj”, aby kontynuować.", "Klicken Sie auf „Installieren“, um fortzufahren.", "Pulse «Instalar» para continuar.", "Cliquez sur « Installer » pour continuer.");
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
                dlg.Description = T(
                    "Выберите папку для установки SoloVoice AI:", "Select destination folder for SoloVoice AI:",
                    "Оберіть папку для встановлення SoloVoice AI:", "Vyberte cílovou složku pro SoloVoice AI:",
                    "Wybierz folder instalacji SoloVoice AI:", "Zielordner für SoloVoice AI auswählen:",
                    "Seleccione la carpeta de instalación de SoloVoice AI:", "Choisissez le dossier d'installation de SoloVoice AI :");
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
                MessageBox.Show(this,
                    T("Укажите корректный путь для установки.", "Please enter a valid installation folder.",
                      "Вкажіть коректний шлях для встановлення.", "Zadejte platnou složku pro instalaci.",
                      "Podaj prawidłowy folder instalacji.", "Bitte geben Sie einen gültigen Ordner an.",
                      "Indique una carpeta de instalación válida.", "Veuillez indiquer un dossier valide."),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool needDotNet = !_dotNetAlreadyInstalled && (_chkDotNet != null && _chkDotNet.Checked);
            bool createDesktop = !_isUpdateMode && (_chkDesktopShortcut != null && _chkDesktopShortcut.Checked);
            bool createStartMenu = !_isUpdateMode && (_chkStartMenuShortcut != null && _chkStartMenuShortcut.Checked);

            SetControlsEnabled(false);

            try
            {
                SetStatus(
                    _isUpdateMode
                        ? T("Закрытие запущенной копии SoloVoice AI...", "Closing running SoloVoice AI instance...",
                            "Закриття запущеної копії SoloVoice AI...", "Ukončování běžící aplikace SoloVoice AI...",
                            "Zamykanie uruchomionego programu SoloVoice AI...", "Laufende Instanz wird beendet...",
                            "Cerrando SoloVoice AI en ejecución...", "Fermeture de SoloVoice AI en cours...")
                        : T("Подготовка к установке...", "Preparing installation...",
                            "Підготовка до встановлення...", "Příprava instalace...",
                            "Przygotowywanie instalacji...", "Installation wird vorbereitet...",
                            "Preparando la instalación...", "Préparation de l'installation..."),
                    5);

                await Task.Run(() =>
                {
                    foreach (var p in Process.GetProcessesByName("SoloVoice"))
                    {
                        try
                        {
                            if (p.CloseMainWindow())
                                p.WaitForExit(1200);
                            if (!p.HasExited)
                            {
                                p.Kill();
                                p.WaitForExit(2000);
                            }
                        }
                        catch { }
                    }
                });

                if (needDotNet)
                {
                    string tempRuntimeExe = Path.Combine(Path.GetTempPath(), "windowsdesktop-runtime-9.0-win-x64.exe");
                    SetStatus(T(
                        "Загрузка Microsoft .NET 9.0 Desktop Runtime...", "Downloading Microsoft .NET 9.0 Desktop Runtime...",
                        "Завантаження Microsoft .NET 9.0 Desktop Runtime...", "Stahování Microsoft .NET 9.0 Desktop Runtime...",
                        "Pobieranie Microsoft .NET 9.0 Desktop Runtime...", "Microsoft .NET 9.0 Desktop Runtime wird geladen...",
                        "Descargando Microsoft .NET 9.0 Desktop Runtime...", "Téléchargement de Microsoft .NET 9.0 Desktop Runtime..."), 10);

                    await DownloadFileWithProgressAsync(DotNet9InstallerUrl, tempRuntimeExe, 10, 50);

                    SetStatus(T(
                        "Установка .NET 9.0 Desktop Runtime...", "Installing .NET 9.0 Desktop Runtime...",
                        "Встановлення .NET 9.0 Desktop Runtime...", "Instalace .NET 9.0 Desktop Runtime...",
                        "Instalowanie .NET 9.0 Desktop Runtime...", ".NET 9.0 Desktop Runtime wird installiert...",
                        "Instalando .NET 9.0 Desktop Runtime...", "Installation de .NET 9.0 Desktop Runtime..."), 52);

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

                SetStatus(
                    _isUpdateMode
                        ? T("Обновление файлов программы...", "Updating application files...", "Оновлення файлів програми...", "Aktualizace souborů aplikace...",
                            "Aktualizowanie plików programu...", "Programmdateien werden aktualisiert...", "Actualizando archivos...", "Mise à jour des fichiers...")
                        : T("Копирование файлов приложения...", "Extracting application files...", "Копіювання файлів програми...", "Kopírování souborů aplikace...",
                            "Rozpakowywanie plików programu...", "Programmdateien werden kopiert...", "Extrayendo archivos...", "Extraction des fichiers..."),
                    60);
                await Task.Run(() => ExtractEmbeddedPayload(targetDir));

                // Save chosen language into SoloVoice configuration (preserving existing voice profile & settings if present!)
                SaveSelectedLanguagePreference(_langCode);

                _installedExePath = Path.Combine(targetDir, "SoloVoice.exe");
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

                SetStatus(
                    _isUpdateMode
                        ? T("Обновление успешно установлено!", "Update installed successfully!", "Оновлення успішно встановлено!", "Aktualizace byla úspěšně nainstalována!",
                            "Aktualizacja zainstalowana pomyślnie!", "Update erfolgreich installiert!", "¡Actualización instalada correctamente!", "Mise à jour installée avec succès !")
                        : T("Установка успешно завершена.", "Installation completed successfully.", "Встановлення успішно завершено.", "Instalace byla úspěšně dokončena.",
                            "Instalacja zakończona pomyślnie.", "Installation erfolgreich abgeschlossen.", "Instalación completada correctamente.", "Installation terminée avec succès."),
                    100);
                _lblProgress.ForeColor = AccentEmerald;
                _lblProgress.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

                _installFinished = true;
                _btnInstall.Text = T("Готово ✔", "Finish ✔", "Готово ✔", "Dokončit ✔", "Zakończ ✔", "Fertig ✔", "Finalizar ✔", "Terminer ✔");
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

        private static void SaveSelectedLanguagePreference(string langCode)
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrWhiteSpace(localAppData)) return;

                string cfgDir = Path.Combine(localAppData, "SoloVoice");
                Directory.CreateDirectory(cfgDir);
                string cfgPath = Path.Combine(cfgDir, "solovoice_tse_v2.json");

                if (!File.Exists(cfgPath))
                {
                    File.WriteAllText(cfgPath, "{\"Settings\":{\"Language\":\"" + langCode + "\"}}");
                }
                else
                {
                    string existing = File.ReadAllText(cfgPath);
                    if (Regex.IsMatch(existing, "\"Language\"\\s*:\\s*\"[^\"]*\""))
                    {
                        string updated = Regex.Replace(existing, "\"Language\"\\s*:\\s*\"[^\"]*\"", "\"Language\":\"" + langCode + "\"");
                        File.WriteAllText(cfgPath, updated);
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
            string prefix = T("Копирование: ", "Extracting: ", "Копіювання: ", "Kopírování: ",
                              "Kopiowanie: ", "Kopiere: ", "Copiando: ", "Copie : ");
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
