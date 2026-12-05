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
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("SoloVoice AI Setup")]
[assembly: AssemblyProduct("SoloVoice AI")]
[assembly: AssemblyDescription("SoloVoice AI Installer")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace SoloVoiceSetup
{
    internal static class Program
    {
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

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Any(a => string.Equals(a, "--verify", StringComparison.OrdinalIgnoreCase)))
            {
                string ver;
                bool hasNet9 = RuntimeDetector.IsDotNet9DesktopInstalled(out ver);
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("SoloVoiceSetup.payload.zip"))
                {
                    if (s == null || s.Length < 1000000)
                    {
                        Console.Error.WriteLine("ERROR: Embedded payload.zip missing!");
                        return 2;
                    }
                    Console.WriteLine(string.Format("[Setup Verify] OK! Payload={0:F2} MB | DotNet9Installed={1} ({2})",
                        s.Length / 1048576.0, hasNet9, ver ?? "none"));
                }
                return 0;
            }

            try { SetProcessDPIAware(); } catch { }
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Step 0: Language selector dialog on startup
            using (var langDlg = new LanguageSelectorDialog())
            {
                if (langDlg.ShowDialog() != DialogResult.OK)
                    return 0;

                Application.Run(new SetupForm(langDlg.SelectedIsEnglish));
            }

            return 0;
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
        public bool SelectedIsEnglish { get; private set; }
        private readonly ComboBox _combo;

        public LanguageSelectorDialog()
        {
            string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            bool defaultEn = (ui != "ru" && ui != "be" && ui != "uk" && ui != "kk");

            Text = "SoloVoice AI Setup";
            ClientSize = new Size(380, 195);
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
                LogoPainter.DrawLogo(e.Graphics, 24, 22, 42);
            };

            var lblTitle = new Label
            {
                Text = "Select Setup Language\nВыберите язык установки",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(241, 245, 249),
                AutoSize = true,
                Location = new Point(78, 21),
                BackColor = Color.Transparent
            };

            _combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(24, 84),
                Size = new Size(332, 30),
                BackColor = Color.FromArgb(19, 26, 40),
                ForeColor = Color.FromArgb(241, 245, 249),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5f)
            };
            _combo.Items.Add("English");
            _combo.Items.Add("Русский");
            _combo.SelectedIndex = defaultEn ? 0 : 1;

            var btnOk = new Button
            {
                Text = "OK",
                Location = new Point(146, 138),
                Size = new Size(104, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(99, 102, 241),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnOk.FlatAppearance.BorderColor = Color.FromArgb(129, 140, 248);
            btnOk.Click += (s, e) =>
            {
                SelectedIsEnglish = (_combo.SelectedIndex == 0);
                DialogResult = DialogResult.OK;
                Close();
            };

            var btnCancel = new Button
            {
                Text = defaultEn ? "Cancel" : "Отмена",
                Location = new Point(258, 138),
                Size = new Size(98, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(241, 245, 249),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            _combo.SelectedIndexChanged += (s, e) =>
            {
                btnCancel.Text = (_combo.SelectedIndex == 0) ? "Cancel" : "Отмена";
            };

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.Add(lblTitle);
            Controls.Add(_combo);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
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

        private bool _isEn;
        private readonly bool _dotNetAlreadyInstalled;

        private Label _lblTitle;
        private Label _lblSub;
        private Button _btnLangToggle;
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

        public SetupForm(bool isEnglish)
        {
            _isEn = isEnglish;
            string ver;
            _dotNetAlreadyInstalled = RuntimeDetector.IsDotNet9DesktopInstalled(out ver);

            // Compact height when .NET 9 is already present (no .NET section shown at all!)
            int formHeight = _dotNetAlreadyInstalled ? 426 : 504;

            ClientSize = new Size(600, formHeight);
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

        private string T(string ru, string en)
        {
            return _isEn ? en : ru;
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
                LogoPainter.DrawLogo(e.Graphics, 24, 16, 50);
                using (var pen = new Pen(BorderSubtle, 1f))
                    e.Graphics.DrawLine(pen, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1);
            };

            _lblTitle = new Label
            {
                Font = new Font("Segoe UI", 15.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoSize = true,
                Location = new Point(88, 17),
                BackColor = Color.Transparent
            };

            _lblSub = new Label
            {
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                ForeColor = TextSecondary,
                AutoSize = true,
                Location = new Point(90, 48),
                BackColor = Color.Transparent
            };

            _btnLangToggle = new Button
            {
                Location = new Point(526, 24),
                Size = new Size(50, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(24, 33, 52),
                ForeColor = Color.FromArgb(165, 180, 252),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnLangToggle.FlatAppearance.BorderColor = BorderSubtle;
            _btnLangToggle.Click += (s, e) =>
            {
                _isEn = !_isEn;
                ApplyLanguageText();
            };

            headerPanel.Controls.Add(_lblTitle);
            headerPanel.Controls.Add(_lblSub);
            headerPanel.Controls.Add(_btnLangToggle);
            Controls.Add(headerPanel);

            int curY = 102;

            // Card 1: Installation Folder
            var pathCard = CreateCard(24, curY, 552, 96);
            _lblPathHeader = new Label
            {
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoSize = true,
                Location = new Point(16, 12)
            };

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "SoloVoice AI");

            _txtPath = new TextBox
            {
                Text = defaultDir,
                Location = new Point(16, 40),
                Size = new Size(416, 28),
                BackColor = BgInput,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f)
            };

            _btnBrowse = new Button
            {
                Location = new Point(440, 38),
                Size = new Size(96, 30),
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

            // Card 2: Shown ONLY if .NET 9.0 Desktop Runtime is NOT installed on this PC!
            if (!_dotNetAlreadyInstalled)
            {
                var netCard = CreateCard(24, curY, 552, 66);
                _chkDotNet = new CheckBox
                {
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(18, 22),
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(253, 224, 71),
                    Cursor = Cursors.Hand
                };
                netCard.Controls.Add(_chkDotNet);
                Controls.Add(netCard);
                curY += 78;
            }

            // Card 3: Shortcuts
            var optCard = CreateCard(24, curY, 552, 86);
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

            // Progress & Action Bar
            _lblProgress = new Label
            {
                Font = new Font("Segoe UI", 9f),
                ForeColor = TextSecondary,
                Location = new Point(26, curY),
                Size = new Size(550, 20)
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(24, curY + 22),
                Size = new Size(552, 11),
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
                ForeColor = AccentEmerald,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            _btnInstall = new Button
            {
                Location = new Point(338, curY + 44),
                Size = new Size(138, 36),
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
                Location = new Point(484, curY + 44),
                Size = new Size(92, 36),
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
            Text = T("Установка SoloVoice AI", "SoloVoice AI Setup");
            _lblTitle.Text = T("Установка SoloVoice AI", "SoloVoice AI Setup");
            _lblSub.Text = T("Изоляция голоса и шумоподавление в реальном времени", "Real-time AI voice isolation and noise suppression");
            _btnLangToggle.Text = _isEn ? "EN" : "RU";

            _lblPathHeader.Text = T("Папка установки:", "Installation folder:");
            _btnBrowse.Text = T("Обзор...", "Browse...");
            _lblSpace.Text = T("Требуется свободного места на диске: ~45 МБ", "Required disk space: ~45 MB");

            if (_chkDotNet != null)
            {
                _chkDotNet.Text = T(
                    "Установить Microsoft .NET 9.0 Desktop Runtime (необходимо для работы)",
                    "Install Microsoft .NET 9.0 Desktop Runtime (required)");
            }

            _chkDesktopShortcut.Text = T("Создать ярлык на рабочем столе", "Create a desktop shortcut");
            _chkStartMenuShortcut.Text = T("Создать ярлык в меню «Пуск»", "Create a Start Menu shortcut");
            _chkLaunchAfter.Text = T("Запустить SoloVoice AI после установки", "Launch SoloVoice AI after installation");

            if (_installFinished)
            {
                _btnInstall.Text = T("Готово ✔", "Finish ✔");
                _lblProgress.Text = T("Установка успешно завершена.", "Installation completed successfully.");
            }
            else
            {
                _btnInstall.Text = T("Установить", "Install");
                _btnCancel.Text = T("Отмена", "Cancel");
                if (_progressBar.Value == 0)
                    _lblProgress.Text = T("Нажмите «Установить», чтобы продолжить.", "Click 'Install' to continue.");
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
                dlg.Description = T("Выберите папку для установки SoloVoice AI:", "Select destination folder for SoloVoice AI:");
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
                MessageBox.Show(this, T("Укажите корректный путь для установки.", "Please enter a valid installation folder."),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool needDotNet = !_dotNetAlreadyInstalled && (_chkDotNet != null && _chkDotNet.Checked);
            bool createDesktop = _chkDesktopShortcut.Checked;
            bool createStartMenu = _chkStartMenuShortcut.Checked;

            SetControlsEnabled(false);

            try
            {
                SetStatus(T("Подготовка к установке...", "Preparing installation..."), 5);
                await Task.Run(() =>
                {
                    foreach (var p in Process.GetProcessesByName("SoloVoice"))
                    {
                        try { p.Kill(); p.WaitForExit(2000); } catch { }
                    }
                });

                if (needDotNet)
                {
                    string tempRuntimeExe = Path.Combine(Path.GetTempPath(), "windowsdesktop-runtime-9.0-win-x64.exe");
                    SetStatus(T("Загрузка Microsoft .NET 9.0 Desktop Runtime...", "Downloading Microsoft .NET 9.0 Desktop Runtime..."), 10);

                    await DownloadFileWithProgressAsync(DotNet9InstallerUrl, tempRuntimeExe, 10, 50);

                    SetStatus(T("Установка .NET 9.0 Desktop Runtime...", "Installing .NET 9.0 Desktop Runtime..."), 52);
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
                        throw new Exception(T(
                            "Не удалось завершить установку .NET 9.0 Desktop Runtime (код " + exitCode + ").",
                            ".NET 9.0 Desktop Runtime installation did not complete (exit code " + exitCode + ")."));
                    }
                }

                SetStatus(T("Копирование файлов приложения...", "Extracting application files..."), 60);
                await Task.Run(() => ExtractEmbeddedPayload(targetDir));

                SaveSelectedLanguagePreference(_isEn ? "en" : "ru");

                _installedExePath = Path.Combine(targetDir, "SoloVoice.exe");
                string iconPath = Path.Combine(targetDir, "SoloVoice.ico");

                SetStatus(T("Создание ярлыков...", "Creating shortcuts..."), 92);
                string desc = T("SoloVoice AI — Изоляция голоса в реальном времени", "SoloVoice AI — Real-Time Voice Isolation");
                if (createDesktop)
                {
                    string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SoloVoice AI.lnk");
                    CreateShortcut(desktopLnk, _installedExePath, targetDir, iconPath, desc);
                }

                if (createStartMenu)
                {
                    string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "SoloVoice AI.lnk");
                    CreateShortcut(startMenuLnk, _installedExePath, targetDir, iconPath, desc);
                }

                RegisterUninstaller(targetDir, iconPath);

                SetStatus(T("Установка успешно завершена.", "Installation completed successfully."), 100);
                _lblProgress.ForeColor = AccentEmerald;
                _lblProgress.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

                _installFinished = true;
                _btnInstall.Text = T("Готово ✔", "Finish ✔");
                _btnInstall.BackColor = AccentEmerald;
                _btnInstall.Enabled = true;
                _btnCancel.Visible = false;
                _btnInstall.Location = new Point(438, _btnInstall.Location.Y);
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
            }
            catch { }
        }

        private void SetControlsEnabled(bool enabled)
        {
            _txtPath.Enabled = enabled;
            _btnBrowse.Enabled = enabled;
            _btnLangToggle.Enabled = enabled;
            if (_chkDotNet != null) _chkDotNet.Enabled = enabled;
            _chkDesktopShortcut.Enabled = enabled;
            _chkStartMenuShortcut.Enabled = enabled;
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
                string fmt = _isEn
                    ? "Downloading .NET 9.0 Desktop Runtime: {0}% ({1:F1} / {2:F1} MB)..."
                    : "Загрузка .NET 9.0 Desktop Runtime: {0}% ({1:F1} / {2:F1} МБ)...";
                SetStatus(string.Format(fmt, e.ProgressPercentage, mbRecv, mbTotal), mapped);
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
            Directory.CreateDirectory(targetDir);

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
                        if (!fullPath.StartsWith(Path.GetFullPath(targetDir), StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(fullPath);
                            continue;
                        }

                        string parent = Path.GetDirectoryName(fullPath);
                        if (!string.IsNullOrEmpty(parent))
                            Directory.CreateDirectory(parent);

                        entry.ExtractToFile(fullPath, overwrite: true);
                        int p = 60 + (idx * 30 / total);
                        SetStatus((_isEn ? "Extracting: " : "Распаковка: ") + entry.Name, p);
                    }
                }
            }
        }

        private static void CreateShortcut(string lnkPath, string targetExe, string workingDir, string iconPath, string description)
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

        private static void RegisterUninstaller(string installDir, string iconPath)
        {
            try
            {
                string uninstallExe = Path.Combine(installDir, "Uninstall.exe");
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SoloVoiceAI"))
                {
                    if (key == null) return;
                    key.SetValue("DisplayName", "SoloVoice AI");
                    key.SetValue("DisplayVersion", "2.0.0");
                    key.SetValue("Publisher", "SoloVoice AI");
                    key.SetValue("InstallLocation", installDir);
                    key.SetValue("DisplayIcon", iconPath);
                    key.SetValue("UninstallString", "\"" + uninstallExe + "\"");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    key.SetValue("EstimatedSize", 44500, RegistryValueKind.DWord);
                }
            }
            catch { }
        }
    }
}
