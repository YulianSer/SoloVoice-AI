using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using SoloVoice.Services;

namespace SoloVoice;

public partial class App : Application
{
    private TrayIcon? _trayIcon;
    private NativeMenuItem? _trayOpenItem;
    private NativeMenuItem? _trayToggleIsoItem;
    private NativeMenuItem? _trayToggleVcItem;
    private NativeMenuItem? _trayExitItem;
    private WindowIcon? _iconActive;
    private WindowIcon? _iconPaused;
    private MainWindow? _mainWin;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            _iconActive = LinuxIconGenerator.CreateWindowIcon(64, active: true);
            _iconPaused = LinuxIconGenerator.CreateWindowIcon(64, active: false);

            _mainWin = new MainWindow(startInTray: Program.LaunchHiddenInTray);
            SetupLinuxSystemTray(_mainWin);

            Program.ExternalActivateRequested += () =>
                Dispatcher.UIThread.Post(() => _mainWin?.BringToFrontFromExternalLaunch());

            Program.ExternalHideToTrayRequested += () =>
                Dispatcher.UIThread.Post(() => _mainWin?.HideToTrayFromIpc());

            Program.ExternalGracefulExitRequested += () =>
                Dispatcher.UIThread.Post(() => _mainWin?.ExitFromExternalInstaller());

            Program.ExternalHotkeyRequested += act =>
                _mainWin?.TriggerHotkeyFromIpc(act);

            desktop.ShutdownRequested += (_, _) => _mainWin?.RestoreRealMicInLinuxSafe();
            AppDomain.CurrentDomain.ProcessExit += (_, _) => _mainWin?.RestoreRealMicInLinuxSafe();

            if (!Program.LaunchHiddenInTray)
            {
                desktop.MainWindow = _mainWin;
                _mainWin.Show();
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void SetupLinuxSystemTray(MainWindow win)
    {
        try
        {
            var menu = new NativeMenu();

            _trayOpenItem = new NativeMenuItem(Loc.Get("tray_open"));
            _trayOpenItem.Click += (_, _) => Dispatcher.UIThread.Post(win.BringToFrontFromExternalLaunch);

            _trayToggleIsoItem = new NativeMenuItem(Loc.Get("tray_iso"));
            _trayToggleIsoItem.Click += (_, _) => Dispatcher.UIThread.Post(win.ToggleIsolationFromTray);

            _trayToggleVcItem = new NativeMenuItem(Loc.Get("tray_vc"));
            _trayToggleVcItem.Click += (_, _) => Dispatcher.UIThread.Post(win.ToggleVoiceChangerFromTray);

            _trayExitItem = new NativeMenuItem(Loc.Get("tray_exit"));
            _trayExitItem.Click += (_, _) => Dispatcher.UIThread.Post(win.ExitFromExternalInstaller);

            menu.Items.Add(_trayOpenItem);
            menu.Items.Add(_trayToggleIsoItem);
            menu.Items.Add(_trayToggleVcItem);
            menu.Items.Add(new NativeMenuItemSeparator());
            menu.Items.Add(_trayExitItem);

            _trayIcon = new TrayIcon
            {
                Icon = win.IsIsolationActive ? _iconActive : _iconPaused,
                ToolTipText = "SoloVoice AI",
                Menu = menu,
                IsVisible = true
            };
            _trayIcon.Clicked += (_, _) => Dispatcher.UIThread.Post(win.BringToFrontFromExternalLaunch);

            TrayIcon.SetIcons(this, [_trayIcon]);
        }
        catch { }
    }

    public void RefreshTrayState(bool isolationActive)
    {
        try
        {
            if (_trayOpenItem != null) _trayOpenItem.Header = Loc.Get("tray_open");
            if (_trayToggleIsoItem != null) _trayToggleIsoItem.Header = Loc.Get("tray_iso");
            if (_trayToggleVcItem != null) _trayToggleVcItem.Header = Loc.Get("tray_vc");
            if (_trayExitItem != null) _trayExitItem.Header = Loc.Get("tray_exit");

            if (_trayIcon != null)
                _trayIcon.Icon = isolationActive ? _iconActive : _iconPaused;
        }
        catch { }
    }

    public void DisposeTray()
    {
        try
        {
            if (_trayIcon != null)
            {
                _trayIcon.IsVisible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }
        catch { }
    }
}
