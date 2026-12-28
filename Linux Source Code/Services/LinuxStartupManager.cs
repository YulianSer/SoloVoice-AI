namespace SoloVoice.Services;

/// <summary>
/// Manages per-user Linux XDG autostart registration under ~/.config/autostart/solovoice-ai.desktop.
/// Disabled (false) by default on fresh installs and updates unless explicitly enabled by the user.
/// </summary>
public static class LinuxStartupManager
{
    private static string GetDesktopEntryPath()
    {
        string configHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") ?? "";
        if (string.IsNullOrWhiteSpace(configHome))
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            configHome = Path.Combine(home, ".config");
        }
        return Path.Combine(configHome, "autostart", "solovoice-ai.desktop");
    }

    public static bool IsRegistered()
    {
        try
        {
            return File.Exists(GetDesktopEntryPath());
        }
        catch
        {
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        try
        {
            string desktopPath = GetDesktopEntryPath();
            if (!enabled)
            {
                if (File.Exists(desktopPath))
                    File.Delete(desktopPath);
                return;
            }

            string? dir = Path.GetDirectoryName(desktopPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string execPath = ResolveLaunchCommand();
            string content =
                "[Desktop Entry]\n" +
                "Type=Application\n" +
                "Version=1.0\n" +
                "Name=SoloVoice AI\n" +
                "Comment=Real-Time AI Target Speaker Voice Isolation\n" +
                $"Exec=\"{execPath}\" --autostart\n" +
                "Icon=solovoice-ai\n" +
                "Terminal=false\n" +
                "Categories=AudioVideo;Audio;\n" +
                "StartupNotify=false\n" +
                "X-GNOME-Autostart-enabled=true\n";

            File.WriteAllText(desktopPath, content);
        }
        catch { }
    }

    private static string ResolveLaunchCommand()
    {
        string? appImage = Environment.GetEnvironmentVariable("APPIMAGE");
        if (!string.IsNullOrWhiteSpace(appImage) && File.Exists(appImage))
            return appImage;

        if (File.Exists("/usr/bin/solovoice-ai"))
            return "/usr/bin/solovoice-ai";

        return Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "SoloVoice");
    }
}
