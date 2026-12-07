using System.IO;
using Microsoft.Win32;

namespace SoloVoice.Services;

/// <summary>
/// Manages per-user Windows login autostart registration under HKCU\Software\Microsoft\Windows\CurrentVersion\Run.
/// Disabled (false) by default on fresh installs and updates unless explicitly enabled by the user.
/// </summary>
public static class WindowsStartupManager
{
    private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ValueName = "SoloVoiceAI";

    public static bool IsRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunSubKey, writable: false);
            string? val = key?.GetValue(ValueName) as string;
            return !string.IsNullOrWhiteSpace(val);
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
            using var key = Registry.CurrentUser.CreateSubKey(RunSubKey, writable: true);
            if (key == null)
                return;

            if (enabled)
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath))
                    exePath = Path.Combine(AppContext.BaseDirectory, "SoloVoice.exe");

                if (File.Exists(exePath))
                {
                    key.SetValue(ValueName, $"\"{exePath}\" --autostart");
                }
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch { }
    }
}
