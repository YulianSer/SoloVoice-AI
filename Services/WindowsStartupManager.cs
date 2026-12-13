using System.IO;
using System.Runtime.InteropServices;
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

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegisterApplicationRestart(string? pwzCommandline, uint dwFlags);

    [DllImport("kernel32.dll")]
    private static extern int UnregisterApplicationRestart();

    /// <summary>
    /// Ensures Windows 10/11 "Restartable Apps" Session Manager either passes --autostart (tray mode)
    /// when autostart is enabled, or does not auto-relaunch SoloVoice as a visible window after reboot.
    /// </summary>
    public static void SyncWindowsRestartPolicy(bool startWithWindows)
    {
        try
        {
            if (startWithWindows)
                RegisterApplicationRestart("--autostart", 0);
            else
                UnregisterApplicationRestart();
        }
        catch { }
    }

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

            SyncWindowsRestartPolicy(enabled);
        }
        catch { }
    }
}
