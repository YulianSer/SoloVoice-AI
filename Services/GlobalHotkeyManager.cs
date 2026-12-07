using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace SoloVoice.Services;

public enum HotkeyAction
{
    ToggleIsolation = 1,
    PresetMax = 2,
    PresetBalanced = 3,
    PresetSoft = 4
}

/// <summary>
/// Registers system-wide Win32 hotkeys (working in background & system tray) via a dedicated message-only HWND.
/// </summary>
public sealed class GlobalHotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;
    private static readonly IntPtr HWND_MESSAGE = new(-3);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private HwndSource? _hwndSource;
    private readonly HashSet<int> _registeredIds = [];
    private bool _disposed;

    public event Action<HotkeyAction>? HotkeyPressed;

    public GlobalHotkeyManager()
    {
        try
        {
            var parameters = new HwndSourceParameters("SoloVoiceGlobalHotkeySink")
            {
                Width = 0,
                Height = 0,
                ParentWindow = HWND_MESSAGE
            };
            _hwndSource = new HwndSource(parameters);
            _hwndSource.AddHook(WndProc);
        }
        catch
        {
            _hwndSource = null;
        }
    }

    public void ApplyBindings(
        string? toggleIso,
        string? presetMax,
        string? presetBalanced,
        string? presetSoft)
    {
        UnregisterAll();
        if (_hwndSource == null || _hwndSource.Handle == IntPtr.Zero)
            return;

        TryRegisterBinding(HotkeyAction.ToggleIsolation, toggleIso);
        TryRegisterBinding(HotkeyAction.PresetMax, presetMax);
        TryRegisterBinding(HotkeyAction.PresetBalanced, presetBalanced);
        TryRegisterBinding(HotkeyAction.PresetSoft, presetSoft);
    }

    private bool TryRegisterBinding(HotkeyAction action, string? comboSpec)
    {
        if (_hwndSource == null || string.IsNullOrWhiteSpace(comboSpec))
            return false;

        if (!TryParseCombo(comboSpec, out uint mods, out uint vk, out _))
            return false;

        int id = (int)action;
        if (RegisterHotKey(_hwndSource.Handle, id, mods | MOD_NOREPEAT, vk))
        {
            _registeredIds.Add(id);
            return true;
        }
        return false;
    }

    public void UnregisterAll()
    {
        if (_hwndSource != null && _hwndSource.Handle != IntPtr.Zero)
        {
            foreach (int id in _registeredIds)
            {
                try { UnregisterHotKey(_hwndSource.Handle, id); } catch { }
            }
        }
        _registeredIds.Clear();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (Enum.IsDefined(typeof(HotkeyAction), id))
            {
                handled = true;
                HotkeyPressed?.Invoke((HotkeyAction)id);
            }
        }
        return IntPtr.Zero;
    }

    public static bool TryCaptureFromKeyEvent(System.Windows.Input.KeyEventArgs e, out bool shouldClear, out string? serializedCombo)
    {
        shouldClear = false;
        serializedCombo = null;

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.None || key == Key.DeadCharProcessed || key == Key.ImeProcessed)
            return false;

        // Ignore standalone modifier key presses while user is holding Ctrl/Alt/Shift/Win
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return false;
        }

        ModifierKeys mods = Keyboard.Modifiers;
        if (mods == ModifierKeys.None && key is Key.Escape or Key.Back or Key.Delete)
        {
            shouldClear = true;
            return true;
        }

        int vk = KeyInterop.VirtualKeyFromKey(key);
        if (vk <= 0)
            return false;

        var parts = new List<string>(4);
        if ((mods & ModifierKeys.Control) != 0) parts.Add("Ctrl");
        if ((mods & ModifierKeys.Alt) != 0) parts.Add("Alt");
        if ((mods & ModifierKeys.Shift) != 0) parts.Add("Shift");
        if ((mods & ModifierKeys.Windows) != 0) parts.Add("Win");
        parts.Add(key.ToString());

        serializedCombo = string.Join("+", parts);
        return true;
    }

    public static bool TryParseCombo(string? spec, out uint win32Mods, out uint vk, out string prettyDisplay)
    {
        win32Mods = 0;
        vk = 0;
        prettyDisplay = "";

        if (string.IsNullOrWhiteSpace(spec))
            return false;

        string[] tokens = spec.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length == 0)
            return false;

        Key parsedKey = Key.None;
        var displayParts = new List<string>();

        foreach (string tok in tokens)
        {
            if (tok.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || tok.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                win32Mods |= MOD_CONTROL;
                if (!displayParts.Contains("Ctrl")) displayParts.Add("Ctrl");
            }
            else if (tok.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                win32Mods |= MOD_ALT;
                if (!displayParts.Contains("Alt")) displayParts.Add("Alt");
            }
            else if (tok.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                win32Mods |= MOD_SHIFT;
                if (!displayParts.Contains("Shift")) displayParts.Add("Shift");
            }
            else if (tok.Equals("Win", StringComparison.OrdinalIgnoreCase) || tok.Equals("Windows", StringComparison.OrdinalIgnoreCase))
            {
                win32Mods |= MOD_WIN;
                if (!displayParts.Contains("Win")) displayParts.Add("Win");
            }
            else if (Enum.TryParse<Key>(tok, ignoreCase: true, out var k) && k != Key.None)
            {
                parsedKey = k;
            }
        }

        if (parsedKey == Key.None)
            return false;

        int rawVk = KeyInterop.VirtualKeyFromKey(parsedKey);
        if (rawVk <= 0)
            return false;

        vk = (uint)rawVk;
        displayParts.Add(FormatKeyFriendlyName(parsedKey));
        prettyDisplay = string.Join(" + ", displayParts);
        return true;
    }

    public static string FormatForDisplay(string? spec, string emptyFallback)
    {
        return TryParseCombo(spec, out _, out _, out string pretty) ? pretty : emptyFallback;
    }

    private static string FormatKeyFriendlyName(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((int)(key - Key.D0)).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => $"Num {(int)(key - Key.NumPad0)}",
        Key.OemPlus => "+",
        Key.OemMinus => "-",
        Key.OemTilde => "~",
        Key.OemOpenBrackets => "[",
        Key.OemCloseBrackets => "]",
        Key.OemPipe => "\\",
        Key.OemSemicolon => ";",
        Key.OemQuotes => "'",
        Key.OemComma => ",",
        Key.OemPeriod => ".",
        Key.OemQuestion => "/",
        Key.Prior => "PageUp",
        Key.Next => "PageDown",
        Key.Multiply => "Num *",
        Key.Add => "Num +",
        Key.Subtract => "Num -",
        Key.Divide => "Num /",
        Key.Decimal => "Num .",
        _ => key.ToString()
    };

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        UnregisterAll();
        if (_hwndSource != null)
        {
            try { _hwndSource.RemoveHook(WndProc); } catch { }
            try { _hwndSource.Dispose(); } catch { }
            _hwndSource = null;
        }
    }
}
