using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia.Input;

namespace SoloVoice.Services;

public enum HotkeyAction
{
    ToggleIsolation = 1,
    PresetMax = 2,
    PresetBalanced = 3,
    PresetSoft = 4
}

/// <summary>
/// Multi-backend system-wide global hotkey engine for Linux (X11 &amp; Wayland — GNOME, KDE Plasma, Cinnamon, XFCE, Sway, Hyprland):
/// 1. X11 XInput2 (`XI_RawKeyPress`) + live `XQueryKeymap` modifier query (eliminates stuck modifiers across Wayland focus changes)
///    + layout-independent hardware keycode table (works identically on Russian, Ukrainian, English, and all EU keyboard layouts).
/// 2. X11 Passive `XGrabKey` root-window registration for modifier/function shortcuts (forwarded natively by KDE KWin Wayland &amp; X11 WMs
///    even when all app windows are hidden in the system tray).
/// 3. Automatic GNOME / Ubuntu / Pop!_OS / Cinnamon Wayland compositor shortcut bridge (`gsettings` custom-keybindings -> fast Unix socket
///    `--hotkey` IPC) so shortcuts work 100% natively on Ubuntu/Fedora GNOME Wayland even when focused on native Wayland apps while in tray.
/// 4. Optional direct `/dev/input/event*` pass-through evdev reader when readable by user (`input` group).
/// Cross-backend 180 ms deduplication guarantees each physical keypress fires strictly once.
/// </summary>
public sealed unsafe class GlobalHotkeyManager : IDisposable
{
    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_WIN = 0x0008;

    // X11 event & modifier constants
    private const int KeyPressEvent = 2;
    private const int GenericEvent = 35;
    private const int XIAllMasterDevices = 1;
    private const int XI_RawKeyPress = 13;
    private const int XI_RawKeyRelease = 14;
    private const int GrabModeAsync = 1;

    private const uint X11ShiftMask = 1u << 0;
    private const uint X11LockMask = 1u << 1;   // CapsLock
    private const uint X11ControlMask = 1u << 2;
    private const uint X11Mod1Mask = 1u << 3;   // Alt
    private const uint X11Mod2Mask = 1u << 4;   // NumLock
    private const uint X11Mod4Mask = 1u << 6;   // Super / Win

    private const ulong XK_Shift_L = 0xFFE1;
    private const ulong XK_Shift_R = 0xFFE2;
    private const ulong XK_Control_L = 0xFFE3;
    private const ulong XK_Control_R = 0xFFE4;
    private const ulong XK_Alt_L = 0xFFE9;
    private const ulong XK_Alt_R = 0xFFEA;
    private const ulong XK_Super_L = 0xFFEB;
    private const ulong XK_Super_R = 0xFFEC;
    private const ulong XK_ISO_Level3_Shift = 0xFE03;

    [StructLayout(LayoutKind.Sequential)]
    private struct XIEventMask
    {
        public int deviceid;
        public int mask_len;
        public byte* mask;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XGenericEventCookie
    {
        public int type;
        public nuint serial;
        public int send_event;
        public IntPtr display;
        public int extension;
        public int evtype;
        public uint cookie;
        public IntPtr data;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XKeyEvent
    {
        public int type;
        public nuint serial;
        public int send_event;
        public IntPtr display;
        public nuint window;
        public nuint root;
        public nuint subwindow;
        public nuint time;
        public int x, y;
        public int x_root, y_root;
        public uint state;
        public uint keycode;
        public int same_screen;
    }

    [StructLayout(LayoutKind.Explicit, Size = 192)]
    private struct XEvent
    {
        [FieldOffset(0)] public int type;
        [FieldOffset(0)] public XKeyEvent xkey;
        [FieldOffset(0)] public XGenericEventCookie xcookie;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XIRawEventPrefix
    {
        public int type;
        public nuint serial;
        public int send_event;
        public IntPtr display;
        public int extension;
        public int evtype;
        public nuint time;
        public int deviceid;
        public int sourceid;
        public int detail;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LinuxInputEvent
    {
        public long tv_sec;
        public long tv_usec;
        public ushort type;
        public ushort code;
        public int value;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int XErrorHandlerDelegate(IntPtr display, IntPtr errorEvent);

    private static readonly XErrorHandlerDelegate IgnoreXErrorDelegate = (_, _) => 0;

    [DllImport("libX11.so.6")]
    private static extern IntPtr XOpenDisplay(IntPtr displayName);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern nuint XDefaultRootWindow(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XSetErrorHandler(XErrorHandlerDelegate handler);

    [DllImport("libX11.so.6")]
    private static extern int XQueryExtension(
        IntPtr display,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string name,
        out int majorOpcode,
        out int firstEvent,
        out int firstError);

    [DllImport("libX11.so.6")]
    private static extern int XPending(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XNextEvent(IntPtr display, out XEvent eventReturn);

    [DllImport("libX11.so.6")]
    private static extern int XGetEventData(IntPtr display, ref XGenericEventCookie cookie);

    [DllImport("libX11.so.6")]
    private static extern void XFreeEventData(IntPtr display, ref XGenericEventCookie cookie);

    [DllImport("libX11.so.6")]
    private static extern ulong XkbKeycodeToKeysym(IntPtr display, byte kc, int group, int level);

    [DllImport("libX11.so.6")]
    private static extern byte XKeysymToKeycode(IntPtr display, nuint keysym);

    [DllImport("libX11.so.6")]
    private static extern int XQueryKeymap(IntPtr display, byte* keysReturn);

    [DllImport("libX11.so.6")]
    private static extern int XGrabKey(
        IntPtr display, int keycode, uint modifiers, nuint grabWindow,
        int ownerEvents, int pointerMode, int keyboardMode);

    [DllImport("libX11.so.6")]
    private static extern int XUngrabKey(IntPtr display, int keycode, uint modifiers, nuint grabWindow);

    [DllImport("libX11.so.6")]
    private static extern int XSync(IntPtr display, int discard);

    [DllImport("libX11.so.6")]
    private static extern int XFlush(IntPtr display);

    [DllImport("libXi.so.6")]
    private static extern int XIQueryVersion(IntPtr display, ref int major, ref int minor);

    [DllImport("libXi.so.6")]
    private static extern int XISelectEvents(IntPtr display, nuint win, ref XIEventMask masks, int numMasks);

    private readonly record struct HotkeyBinding(HotkeyAction Action, uint Mods, Key KeyCode, string RawSpec);

    private readonly object _bindLock = new();
    private readonly List<HotkeyBinding> _bindings = new(4);
    private readonly Dictionary<int, bool> _keycodeDown = [];
    private readonly Dictionary<int, long> _lastPressTick = [];
    private readonly long[] _lastActionDispatchTicks = new long[8];

    private Thread? _x11Thread;
    private readonly List<Thread> _evdevThreads = [];
    private volatile bool _running;
    private volatile bool _regrabRequested;
    private bool _disposed;

    public bool IsBackendListening { get; private set; }
    public int ActiveBindingCount
    {
        get { lock (_bindLock) return _bindings.Count; }
    }

    public event Action<HotkeyAction>? HotkeyPressed;

    public GlobalHotkeyManager()
    {
        _running = true;

        try
        {
            string? disp = Environment.GetEnvironmentVariable("DISPLAY");
            if (!string.IsNullOrWhiteSpace(disp) &&
                NativeLibrary.TryLoad("libX11.so.6", out _) &&
                NativeLibrary.TryLoad("libXi.so.6", out _))
            {
                _x11Thread = new Thread(X11HotkeyLoop)
                {
                    Name = "SoloVoice-Linux-X11-Hotkeys",
                    IsBackground = true
                };
                _x11Thread.Start();
            }
        }
        catch { }

        TryStartEvdevPassThroughListeners();
    }

    public void ApplyBindings(string? toggleIso, string? presetMax, string? presetBalanced, string? presetSoft)
    {
        List<HotkeyBinding> snapshot;
        lock (_bindLock)
        {
            _bindings.Clear();
            TryAddBindingLocked(HotkeyAction.ToggleIsolation, toggleIso);
            TryAddBindingLocked(HotkeyAction.PresetMax, presetMax);
            TryAddBindingLocked(HotkeyAction.PresetBalanced, presetBalanced);
            TryAddBindingLocked(HotkeyAction.PresetSoft, presetSoft);
            snapshot = _bindings.ToList();
            _regrabRequested = true;
        }

        // Sync native Wayland compositor shortcuts (GNOME / Ubuntu / Pop!_OS / Cinnamon) asynchronously
        _ = Task.Run(() => SyncDesktopCompositorShortcuts(snapshot));
    }

    private void TryAddBindingLocked(HotkeyAction action, string? spec)
    {
        if (TryParseCombo(spec, out uint mods, out Key key, out _) && !string.IsNullOrWhiteSpace(spec))
            _bindings.Add(new HotkeyBinding(action, mods, key, spec));
    }

    public void UnregisterAll()
    {
        lock (_bindLock)
        {
            _bindings.Clear();
            _regrabRequested = true;
        }
        _ = Task.Run(() => SyncDesktopCompositorShortcuts([]));
    }

    /// <summary>
    /// Thread-safe, deduplicated hotkey dispatcher shared across XInput2, XGrabKey, Evdev, and Wayland IPC.
    /// Suppresses duplicate notifications within 180 ms when multiple backends report the same physical press.
    /// </summary>
    public void DispatchExternalOrLocalAction(HotkeyAction action)
    {
        int idx = (int)action;
        if (idx <= 0 || idx >= _lastActionDispatchTicks.Length)
            return;

        long now = Environment.TickCount64;
        long prev = Interlocked.Read(ref _lastActionDispatchTicks[idx]);
        if (now - prev < 180)
            return;

        Interlocked.Exchange(ref _lastActionDispatchTicks[idx], now);
        HotkeyPressed?.Invoke(action);
    }

    internal void SimulateKeyPressForSelfCheck(Key key, uint mods) => TriggerMatchingBinding(key, mods);

    private void TriggerMatchingBinding(Key key, uint mods)
    {
        HotkeyAction? hit = null;
        lock (_bindLock)
        {
            foreach (var b in _bindings)
            {
                if (b.KeyCode == key && b.Mods == mods)
                {
                    hit = b.Action;
                    break;
                }
            }
        }
        if (hit.HasValue)
            DispatchExternalOrLocalAction(hit.Value);
    }

    // =========================================================================
    // BACKEND 1 & 2: X11 XInput2 (Live XQueryKeymap + Hardware Keycodes) + XGrabKey
    // =========================================================================
    private void X11HotkeyLoop()
    {
        IntPtr dpy = IntPtr.Zero;
        var grabbedPairs = new List<(int Keycode, uint Mask)>();
        nuint rootWin = 0;

        try
        {
            dpy = XOpenDisplay(IntPtr.Zero);
            if (dpy == IntPtr.Zero)
                return;

            XSetErrorHandler(IgnoreXErrorDelegate);
            rootWin = XDefaultRootWindow(dpy);

            int xiOpcode = -1;
            if (XQueryExtension(dpy, "XInputExtension", out int op, out _, out _) != 0)
            {
                int maj = 2, min = 0;
                if (XIQueryVersion(dpy, ref maj, ref min) == 0)
                {
                    xiOpcode = op;
                    byte* maskBuf = stackalloc byte[4];
                    maskBuf[0] = 0; maskBuf[1] = 0; maskBuf[2] = 0; maskBuf[3] = 0;
                    maskBuf[XI_RawKeyPress >> 3] |= (byte)(1 << (XI_RawKeyPress & 7));
                    maskBuf[XI_RawKeyRelease >> 3] |= (byte)(1 << (XI_RawKeyRelease & 7));

                    var mask = new XIEventMask
                    {
                        deviceid = XIAllMasterDevices,
                        mask_len = 4,
                        mask = maskBuf
                    };
                    XISelectEvents(dpy, rootWin, ref mask, 1);
                    XFlush(dpy);
                }
            }

            // Resolve physical modifier keycodes once for live XQueryKeymap checks
            byte kcCtrlL = XKeysymToKeycode(dpy, (nuint)XK_Control_L);
            byte kcCtrlR = XKeysymToKeycode(dpy, (nuint)XK_Control_R);
            byte kcAltL = XKeysymToKeycode(dpy, (nuint)XK_Alt_L);
            byte kcAltR = XKeysymToKeycode(dpy, (nuint)XK_Alt_R);
            byte kcAltGr = XKeysymToKeycode(dpy, (nuint)XK_ISO_Level3_Shift);
            byte kcShiftL = XKeysymToKeycode(dpy, (nuint)XK_Shift_L);
            byte kcShiftR = XKeysymToKeycode(dpy, (nuint)XK_Shift_R);
            byte kcSuperL = XKeysymToKeycode(dpy, (nuint)XK_Super_L);
            byte kcSuperR = XKeysymToKeycode(dpy, (nuint)XK_Super_R);

            if (kcCtrlL == 0) kcCtrlL = 37;
            if (kcCtrlR == 0) kcCtrlR = 105;
            if (kcAltL == 0) kcAltL = 64;
            if (kcAltR == 0) kcAltR = 108;
            if (kcShiftL == 0) kcShiftL = 50;
            if (kcShiftR == 0) kcShiftR = 62;
            if (kcSuperL == 0) kcSuperL = 133;
            if (kcSuperR == 0) kcSuperR = 134;

            IsBackendListening = true;
            byte* keymap = stackalloc byte[32];

            static bool IsKeyBitDown(byte* km, byte kc) =>
                kc > 0 && (km[kc >> 3] & (1 << (kc & 7))) != 0;

            uint ReadLiveModifiers()
            {
                for (int i = 0; i < 32; i++) keymap[i] = 0;
                XQueryKeymap(dpy, keymap);

                uint m = 0;
                if (IsKeyBitDown(keymap, kcCtrlL) || IsKeyBitDown(keymap, kcCtrlR)) m |= MOD_CONTROL;
                if (IsKeyBitDown(keymap, kcAltL) || IsKeyBitDown(keymap, kcAltR) || IsKeyBitDown(keymap, kcAltGr)) m |= MOD_ALT;
                if (IsKeyBitDown(keymap, kcShiftL) || IsKeyBitDown(keymap, kcShiftR)) m |= MOD_SHIFT;
                if (IsKeyBitDown(keymap, kcSuperL) || IsKeyBitDown(keymap, kcSuperR)) m |= MOD_WIN;
                return m;
            }

            _regrabRequested = true;

            while (_running)
            {
                if (_regrabRequested)
                {
                    _regrabRequested = false;
                    RefreshX11PassiveGrabs(dpy, rootWin, grabbedPairs);
                }

                if (XPending(dpy) <= 0)
                {
                    Thread.Sleep(8);
                    continue;
                }

                XNextEvent(dpy, out XEvent ev);

                // Path A: Passive XGrabKey event (works even on KDE Wayland when minimized to tray!)
                if (ev.type == KeyPressEvent)
                {
                    int kc = (int)ev.xkey.keycode;
                    if (kc is > 0 and <= 255)
                    {
                        Key mapped = ResolveAvaloniaKeyFromX11(dpy, kc);
                        if (mapped != Key.None)
                        {
                            uint mods = 0;
                            if ((ev.xkey.state & X11ControlMask) != 0) mods |= MOD_CONTROL;
                            if ((ev.xkey.state & X11Mod1Mask) != 0) mods |= MOD_ALT;
                            if ((ev.xkey.state & X11ShiftMask) != 0) mods |= MOD_SHIFT;
                            if ((ev.xkey.state & X11Mod4Mask) != 0) mods |= MOD_WIN;
                            TriggerMatchingBinding(mapped, mods);
                        }
                    }
                    continue;
                }

                // Path B: XInput2 Raw Key Press/Release (100% pass-through on X11 & XWayland)
                if (xiOpcode >= 0 && ev.type == GenericEvent && ev.xcookie.extension == xiOpcode)
                {
                    if (XGetEventData(dpy, ref ev.xcookie) != 0 && ev.xcookie.data != IntPtr.Zero)
                    {
                        try
                        {
                            int evType = ev.xcookie.evtype;
                            if (evType is XI_RawKeyPress or XI_RawKeyRelease)
                            {
                                var raw = *(XIRawEventPrefix*)ev.xcookie.data;
                                int keycode = raw.detail;
                                if (keycode is > 0 and <= 255)
                                {
                                    if (evType == XI_RawKeyRelease)
                                    {
                                        _keycodeDown[keycode] = false;
                                    }
                                    else if (!IsModifierHardwareKeycode(keycode, kcCtrlL, kcCtrlR, kcAltL, kcAltR, kcAltGr, kcShiftL, kcShiftR, kcSuperL, kcSuperR))
                                    {
                                        long now = Environment.TickCount64;
                                        uint liveMods = ReadLiveModifiers();

                                        // Suppress typematic auto-repeat only while key is still physically held (<400ms window)
                                        if (_keycodeDown.TryGetValue(keycode, out bool wasDown) && wasDown &&
                                            _lastPressTick.TryGetValue(keycode, out long lastTick) && (now - lastTick <= 350))
                                        {
                                            _lastPressTick[keycode] = now;
                                        }
                                        else
                                        {
                                            _keycodeDown[keycode] = true;
                                            _lastPressTick[keycode] = now;

                                            Key mapped = ResolveAvaloniaKeyFromX11(dpy, keycode);
                                            if (mapped != Key.None)
                                                TriggerMatchingBinding(mapped, liveMods);
                                        }
                                    }
                                }
                            }
                        }
                        finally
                        {
                            XFreeEventData(dpy, ref ev.xcookie);
                        }
                    }
                }
            }
        }
        catch { }
        finally
        {
            IsBackendListening = false;
            if (dpy != IntPtr.Zero)
            {
                try
                {
                    foreach (var (kc, mask) in grabbedPairs)
                        XUngrabKey(dpy, kc, mask, rootWin);
                    XSync(dpy, 0);
                    XCloseDisplay(dpy);
                }
                catch { }
            }
        }
    }

    private void RefreshX11PassiveGrabs(IntPtr dpy, nuint rootWin, List<(int Keycode, uint Mask)> grabbedPairs)
    {
        try
        {
            foreach (var (kc, mask) in grabbedPairs)
                XUngrabKey(dpy, kc, mask, rootWin);
            grabbedPairs.Clear();

            List<HotkeyBinding> snapshot;
            lock (_bindLock) snapshot = _bindings.ToList();

            uint[] lockVariants = [0u, X11LockMask, X11Mod2Mask, X11LockMask | X11Mod2Mask];

            foreach (var b in snapshot)
            {
                // Only XGrabKey combinations with modifiers or dedicated F-keys/nav keys so normal typing is never swallowed
                bool safeToGrab = b.Mods != 0 || (b.KeyCode is >= Key.F1 and <= Key.F12 or Key.PageUp or Key.PageDown or Key.Insert or Key.Home or Key.End);
                if (!safeToGrab)
                    continue;

                int xkc = MapAvaloniaKeyToX11Keycode(dpy, b.KeyCode);
                if (xkc <= 0)
                    continue;

                uint baseMask = 0;
                if ((b.Mods & MOD_CONTROL) != 0) baseMask |= X11ControlMask;
                if ((b.Mods & MOD_ALT) != 0) baseMask |= X11Mod1Mask;
                if ((b.Mods & MOD_SHIFT) != 0) baseMask |= X11ShiftMask;
                if ((b.Mods & MOD_WIN) != 0) baseMask |= X11Mod4Mask;

                foreach (uint lv in lockVariants)
                {
                    uint fullMask = baseMask | lv;
                    XGrabKey(dpy, xkc, fullMask, rootWin, 0, GrabModeAsync, GrabModeAsync);
                    grabbedPairs.Add((xkc, fullMask));
                }
            }

            XSync(dpy, 0);
        }
        catch { }
    }

    private static bool IsModifierHardwareKeycode(int kc, params byte[] modKcs)
    {
        foreach (byte m in modKcs)
        {
            if (m != 0 && kc == m)
                return true;
        }
        return false;
    }

    private static Key ResolveAvaloniaKeyFromX11(IntPtr dpy, int x11Keycode)
    {
        // 1. Layout-independent Linux evdev+8 physical keycode lookup (works identically on RU/UA/EN layouts!)
        Key hw = MapEvdevCodeToAvaloniaKey(x11Keycode - 8);
        if (hw != Key.None)
            return hw;

        // 2. Fallback across XKB layout groups 0..3
        for (int grp = 0; grp < 4; grp++)
        {
            ulong ks = XkbKeycodeToKeysym(dpy, (byte)x11Keycode, grp, 0);
            if (ks == 0) continue;
            Key k = MapKeysymToAvaloniaKey(ks);
            if (k != Key.None)
                return k;
        }
        return Key.None;
    }

    private static int MapAvaloniaKeyToX11Keycode(IntPtr dpy, Key key)
    {
        int evdev = MapAvaloniaKeyToEvdevCode(key);
        if (evdev > 0)
            return evdev + 8;

        ulong ks = key switch
        {
            >= Key.A and <= Key.Z => (ulong)('a' + (key - Key.A)),
            >= Key.D0 and <= Key.D9 => (ulong)('0' + (key - Key.D0)),
            >= Key.F1 and <= Key.F12 => 0xFFBEul + (ulong)(key - Key.F1),
            _ => 0
        };
        return ks != 0 ? XKeysymToKeycode(dpy, (nuint)ks) : 0;
    }

    // =========================================================================
    // BACKEND 3: NATIVE WAYLAND COMPOSITOR BRIDGE (GNOME / Ubuntu / Cinnamon)
    // =========================================================================
    private static readonly (HotkeyAction Action, string Slug, string CliArg, string Label)[] WaylandShortcutSlots =
    [
        (HotkeyAction.ToggleIsolation, "solovoice-ai-toggle", "toggle", "SoloVoice AI Toggle Isolation"),
        (HotkeyAction.PresetMax, "solovoice-ai-max", "max", "SoloVoice AI Maximum Mode"),
        (HotkeyAction.PresetBalanced, "solovoice-ai-balanced", "balanced", "SoloVoice AI Balanced Mode"),
        (HotkeyAction.PresetSoft, "solovoice-ai-soft", "soft", "SoloVoice AI Gentle Mode")
    ];

    public static void CleanupDesktopCompositorShortcutsStatic() => SyncDesktopCompositorShortcuts([]);

    private static void SyncDesktopCompositorShortcuts(List<HotkeyBinding> activeBindings)
    {
        try
        {
            string desktop = (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "") + ":" +
                             (Environment.GetEnvironmentVariable("DESKTOP_SESSION") ?? "");
            bool isGnomeLike = desktop.Contains("GNOME", StringComparison.OrdinalIgnoreCase) ||
                               desktop.Contains("ubuntu", StringComparison.OrdinalIgnoreCase) ||
                               desktop.Contains("Pop", StringComparison.OrdinalIgnoreCase) ||
                               desktop.Contains("zorin", StringComparison.OrdinalIgnoreCase) ||
                               desktop.Contains("Budgie", StringComparison.OrdinalIgnoreCase) ||
                               desktop.Contains("Unity", StringComparison.OrdinalIgnoreCase);

            if (!isGnomeLike)
                return;

            var (okSchema, curListRaw) = RunProcessCapture("gsettings", ["get", "org.gnome.settings-daemon.plugins.media-keys", "custom-keybindings"]);
            if (!okSchema)
                return;

            // Parse existing custom-keybinding paths while stripping any previous solovoice-ai-* entries
            var preservedPaths = new List<string>();
            int q1 = curListRaw.IndexOf('\'');
            while (q1 >= 0)
            {
                int q2 = curListRaw.IndexOf('\'', q1 + 1);
                if (q2 < 0) break;
                string path = curListRaw[(q1 + 1)..q2];
                if (!path.Contains("/solovoice-ai-", StringComparison.OrdinalIgnoreCase))
                    preservedPaths.Add(path);
                q1 = curListRaw.IndexOf('\'', q2 + 1);
            }

            string selfCmd = ResolveSelfExecutableForCli();
            const string basePrefix = "/org/gnome/settings-daemon/plugins/media-keys/custom-keybindings/";

            foreach (var slot in WaylandShortcutSlots)
            {
                string slotPath = $"{basePrefix}{slot.Slug}/";
                string schemaWithPath = $"org.gnome.settings-daemon.plugins.media-keys.custom-keybinding:{slotPath}";
                var match = activeBindings.FirstOrDefault(b => b.Action == slot.Action);

                // Only register modifier combinations or dedicated function/navigation/numpad keys in GNOME compositor
                // so bare typing keys (a..z, 0..9) are never swallowed globally!
                bool safeCompositorShortcut = match.KeyCode != Key.None &&
                    (match.Mods != 0 ||
                     match.KeyCode is (>= Key.F1 and <= Key.F12)
                         or (>= Key.NumPad0 and <= Key.NumPad9)
                         or Key.PageUp or Key.PageDown or Key.Insert or Key.Home or Key.End);

                if (safeCompositorShortcut)
                {
                    string gtkAccel = FormatGtkAccelerator(match.Mods, match.KeyCode);
                    if (!string.IsNullOrEmpty(gtkAccel))
                    {
                        // IMPORTANT: gsettings parses arguments with g_variant_parse() first — a string starting with '"'
                        // followed by trailing CLI flags fails with 'expected end of input' and leaves command empty!
                        // Using an unquoted clean path (or 'sh -c ...' when spaces exist) always starts with '/' or 's'
                        // and parses as a valid GVariant string 's' 100% of the time.
                        string gsettingsCmd = BuildSafeGsettingsCommand(selfCmd, slot.CliArg);
                        preservedPaths.Add(slotPath);
                        RunProcessCapture("gsettings", ["set", schemaWithPath, "name", slot.Label]);
                        RunProcessCapture("gsettings", ["set", schemaWithPath, "command", gsettingsCmd]);
                        RunProcessCapture("gsettings", ["set", schemaWithPath, "binding", gtkAccel]);
                        continue;
                    }
                }

                // Clear inactive slot binding
                RunProcessCapture("gsettings", ["set", schemaWithPath, "binding", ""]);
            }

            string arrayLiteral = preservedPaths.Count == 0
                ? "@as []"
                : "[" + string.Join(", ", preservedPaths.Select(p => $"'{p}'")) + "]";

            RunProcessCapture("gsettings", ["set", "org.gnome.settings-daemon.plugins.media-keys", "custom-keybindings", arrayLiteral]);
        }
        catch { }
    }

    private static string BuildSafeGsettingsCommand(string exePath, string hotkeyArg)
    {
        bool needsShellQuoting = exePath.Any(ch => char.IsWhiteSpace(ch) || ch is '\'' or '"' or '$' or '&' or ';' or '(' or ')');
        if (!needsShellQuoting)
            return $"{exePath} --hotkey {hotkeyArg}";

        string singleQuoteEscaped = exePath.Replace("'", "'\\''", StringComparison.Ordinal);
        return $"sh -c \"'{singleQuoteEscaped}' --hotkey {hotkeyArg}\"";
    }

    private static string ResolveSelfExecutableForCli()
    {
        string? appImg = Environment.GetEnvironmentVariable("APPIMAGE");
        if (!string.IsNullOrWhiteSpace(appImg) && File.Exists(appImg))
            return appImg;

        if (File.Exists("/usr/bin/solovoice-ai"))
            return "/usr/bin/solovoice-ai";

        if (File.Exists("/opt/solovoice-ai/SoloVoice"))
            return "/opt/solovoice-ai/SoloVoice";

        return Environment.ProcessPath ?? "/usr/bin/solovoice-ai";
    }

    private static string FormatGtkAccelerator(uint mods, Key key)
    {
        string keyToken = key switch
        {
            >= Key.A and <= Key.Z => ((char)('a' + (key - Key.A))).ToString(),
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            >= Key.F1 and <= Key.F12 => $"F{1 + (key - Key.F1)}",
            >= Key.NumPad0 and <= Key.NumPad9 => $"KP_{(int)(key - Key.NumPad0)}",
            Key.PageUp => "Page_Up",
            Key.PageDown => "Page_Down",
            Key.Home => "Home",
            Key.End => "End",
            Key.Insert => "Insert",
            Key.Space => "space",
            Key.Tab => "Tab",
            Key.OemMinus => "minus",
            Key.OemPlus => "equal",
            Key.OemOpenBrackets => "bracketleft",
            Key.OemCloseBrackets => "bracketright",
            Key.OemPipe => "backslash",
            Key.OemSemicolon => "semicolon",
            Key.OemQuotes => "apostrophe",
            Key.OemComma => "comma",
            Key.OemPeriod => "period",
            Key.OemQuestion => "slash",
            Key.OemTilde => "grave",
            _ => ""
        };

        if (string.IsNullOrEmpty(keyToken))
            return "";

        var sb = new StringBuilder();
        if ((mods & MOD_CONTROL) != 0) sb.Append("<Control>");
        if ((mods & MOD_ALT) != 0) sb.Append("<Alt>");
        if ((mods & MOD_SHIFT) != 0) sb.Append("<Shift>");
        if ((mods & MOD_WIN) != 0) sb.Append("<Super>");
        sb.Append(keyToken);
        return sb.ToString();
    }

    private static (bool Ok, string Output) RunProcessCapture(string fileName, IReadOnlyList<string> args, int timeoutMs = 2000)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (string a in args)
                psi.ArgumentList.Add(a);

            using var p = Process.Start(psi);
            if (p == null) return (false, "");
            string outStr = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(); } catch { }
                return (false, "");
            }
            return (p.ExitCode == 0, outStr.Trim());
        }
        catch
        {
            return (false, "");
        }
    }

    // =========================================================================
    // BACKEND 4: DIRECT /dev/input/event* EVDEV PASS-THROUGH (when readable)
    // =========================================================================
    private void TryStartEvdevPassThroughListeners()
    {
        try
        {
            if (!Directory.Exists("/dev/input"))
                return;

            foreach (string devPath in Directory.EnumerateFiles("/dev/input", "event*"))
            {
                // Verify sysfs capability bitmask marks EV_KEY keyboard support (has standard letter/F-keys)
                string evName = Path.GetFileName(devPath);
                string capKeyPath = $"/sys/class/input/{evName}/device/capabilities/key";
                if (File.Exists(capKeyPath))
                {
                    string capHex = File.ReadAllText(capKeyPath).Trim();
                    if (capHex == "0" || capHex.Length < 8)
                        continue;
                }

                FileStream fs;
                try
                {
                    fs = new FileStream(devPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                }
                catch
                {
                    continue; // User not in 'input' group; X11 + Wayland compositor bridges handle it
                }

                var t = new Thread(() => EvdevReaderLoop(fs))
                {
                    Name = $"SoloVoice-Evdev-{evName}",
                    IsBackground = true
                };
                _evdevThreads.Add(t);
                t.Start();
            }
        }
        catch { }
    }

    private void EvdevReaderLoop(FileStream fs)
    {
        bool ctrlL = false, ctrlR = false, altL = false, altR = false, shiftL = false, shiftR = false, supL = false, supR = false;
        byte[] buf = new byte[sizeof(LinuxInputEvent)];

        using (fs)
        {
            while (_running)
            {
                try
                {
                    int got = 0;
                    while (got < buf.Length)
                    {
                        int n = fs.Read(buf, got, buf.Length - got);
                        if (n <= 0) return;
                        got += n;
                    }

                    LinuxInputEvent ev;
                    fixed (byte* p = buf)
                        ev = *(LinuxInputEvent*)p;

                    if (ev.type != 1) // EV_KEY = 1
                        continue;

                    // value: 0 = release, 1 = initial press, 2 = kernel autorepeat
                    if (ev.value == 2)
                        continue;

                    bool down = ev.value == 1;
                    switch (ev.code)
                    {
                        case 29: ctrlL = down; continue;
                        case 97: ctrlR = down; continue;
                        case 56: altL = down; continue;
                        case 100: altR = down; continue;
                        case 42: shiftL = down; continue;
                        case 54: shiftR = down; continue;
                        case 125: supL = down; continue;
                        case 126: supR = down; continue;
                    }

                    if (!down)
                        continue;

                    Key mapped = MapEvdevCodeToAvaloniaKey(ev.code);
                    if (mapped == Key.None)
                        continue;

                    uint mods = 0;
                    if (ctrlL || ctrlR) mods |= MOD_CONTROL;
                    if (altL || altR) mods |= MOD_ALT;
                    if (shiftL || shiftR) mods |= MOD_SHIFT;
                    if (supL || supR) mods |= MOD_WIN;

                    TriggerMatchingBinding(mapped, mods);
                }
                catch
                {
                    return;
                }
            }
        }
    }

    // =========================================================================
    // LAYOUT-INDEPENDENT EVDEV / X11 / AVALONIA KEY MAPPING
    // =========================================================================
    private static Key MapEvdevCodeToAvaloniaKey(int evdev) => evdev switch
    {
        2 => Key.D1, 3 => Key.D2, 4 => Key.D3, 5 => Key.D4, 6 => Key.D5,
        7 => Key.D6, 8 => Key.D7, 9 => Key.D8, 10 => Key.D9, 11 => Key.D0,
        12 => Key.OemMinus, 13 => Key.OemPlus, 15 => Key.Tab,
        16 => Key.Q, 17 => Key.W, 18 => Key.E, 19 => Key.R, 20 => Key.T,
        21 => Key.Y, 22 => Key.U, 23 => Key.I, 24 => Key.O, 25 => Key.P,
        26 => Key.OemOpenBrackets, 27 => Key.OemCloseBrackets,
        30 => Key.A, 31 => Key.S, 32 => Key.D, 33 => Key.F, 34 => Key.G,
        35 => Key.H, 36 => Key.J, 37 => Key.K, 38 => Key.L,
        39 => Key.OemSemicolon, 40 => Key.OemQuotes, 41 => Key.OemTilde, 43 => Key.OemPipe,
        44 => Key.Z, 45 => Key.X, 46 => Key.C, 47 => Key.V, 48 => Key.B,
        49 => Key.N, 50 => Key.M,
        51 => Key.OemComma, 52 => Key.OemPeriod, 53 => Key.OemQuestion, 57 => Key.Space,
        59 => Key.F1, 60 => Key.F2, 61 => Key.F3, 62 => Key.F4, 63 => Key.F5,
        64 => Key.F6, 65 => Key.F7, 66 => Key.F8, 67 => Key.F9, 68 => Key.F10,
        87 => Key.F11, 88 => Key.F12,
        71 => Key.NumPad7, 72 => Key.NumPad8, 73 => Key.NumPad9,
        75 => Key.NumPad4, 76 => Key.NumPad5, 77 => Key.NumPad6,
        79 => Key.NumPad1, 80 => Key.NumPad2, 81 => Key.NumPad3, 82 => Key.NumPad0,
        102 => Key.Home, 104 => Key.PageUp, 107 => Key.End, 109 => Key.PageDown, 110 => Key.Insert,
        _ => Key.None
    };

    private static int MapAvaloniaKeyToEvdevCode(Key key) => key switch
    {
        Key.D1 => 2, Key.D2 => 3, Key.D3 => 4, Key.D4 => 5, Key.D5 => 6,
        Key.D6 => 7, Key.D7 => 8, Key.D8 => 9, Key.D9 => 10, Key.D0 => 11,
        Key.OemMinus => 12, Key.OemPlus => 13, Key.Tab => 15,
        Key.Q => 16, Key.W => 17, Key.E => 18, Key.R => 19, Key.T => 20,
        Key.Y => 21, Key.U => 22, Key.I => 23, Key.O => 24, Key.P => 25,
        Key.OemOpenBrackets => 26, Key.OemCloseBrackets => 27,
        Key.A => 30, Key.S => 31, Key.D => 32, Key.F => 33, Key.G => 34,
        Key.H => 35, Key.J => 36, Key.K => 37, Key.L => 38,
        Key.OemSemicolon => 39, Key.OemQuotes => 40, Key.OemTilde => 41, Key.OemPipe => 43,
        Key.Z => 44, Key.X => 45, Key.C => 46, Key.V => 47, Key.B => 48,
        Key.N => 49, Key.M => 50,
        Key.OemComma => 51, Key.OemPeriod => 52, Key.OemQuestion => 53, Key.Space => 57,
        Key.F1 => 59, Key.F2 => 60, Key.F3 => 61, Key.F4 => 62, Key.F5 => 63,
        Key.F6 => 64, Key.F7 => 65, Key.F8 => 66, Key.F9 => 67, Key.F10 => 68,
        Key.F11 => 87, Key.F12 => 88,
        Key.NumPad7 => 71, Key.NumPad8 => 72, Key.NumPad9 => 73,
        Key.NumPad4 => 75, Key.NumPad5 => 76, Key.NumPad6 => 77,
        Key.NumPad1 => 79, Key.NumPad2 => 80, Key.NumPad3 => 81, Key.NumPad0 => 82,
        Key.Home => 102, Key.PageUp => 104, Key.End => 107, Key.PageDown => 109, Key.Insert => 110,
        _ => 0
    };

    private static Key MapKeysymToAvaloniaKey(ulong ks)
    {
        if (ks is >= 'a' and <= 'z')
            return Key.A + (int)(ks - 'a');
        if (ks is >= 'A' and <= 'Z')
            return Key.A + (int)(ks - 'A');
        if (ks is >= '0' and <= '9')
            return Key.D0 + (int)(ks - '0');
        if (ks is >= 0xFFBE and <= 0xFFC9)
            return Key.F1 + (int)(ks - 0xFFBE);

        return ks switch
        {
            0xFF55 => Key.PageUp,
            0xFF56 => Key.PageDown,
            0xFF50 => Key.Home,
            0xFF57 => Key.End,
            0xFF63 => Key.Insert,
            0xFF20 or 0x0020 => Key.Space,
            0xFF09 => Key.Tab,
            0x002D => Key.OemMinus,
            0x003D => Key.OemPlus,
            0x005B => Key.OemOpenBrackets,
            0x005D => Key.OemCloseBrackets,
            0x005C => Key.OemPipe,
            0x003B => Key.OemSemicolon,
            0x0027 => Key.OemQuotes,
            0x002C => Key.OemComma,
            0x002E => Key.OemPeriod,
            0x002F => Key.OemQuestion,
            0x0060 => Key.OemTilde,
            _ => Key.None
        };
    }

    public static bool TryCaptureFromKeyEvent(KeyEventArgs e, out bool shouldClear, out string? serializedCombo)
    {
        shouldClear = false;
        serializedCombo = null;

        // Prefer PhysicalKey for letters/digits so recording hotkeys on Russian/Ukrainian layouts still binds physical A..Z!
        Key key = MapPhysicalKeyToLogicalKey(e.PhysicalKey);
        if (key == Key.None)
            key = e.Key;

        if (key == Key.None)
            return false;

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return false;
        }

        KeyModifiers mods = e.KeyModifiers;
        if (mods == KeyModifiers.None && key is Key.Escape or Key.Back or Key.Delete)
        {
            shouldClear = true;
            return true;
        }

        var parts = new List<string>(4);
        if ((mods & KeyModifiers.Control) != 0) parts.Add("Ctrl");
        if ((mods & KeyModifiers.Alt) != 0) parts.Add("Alt");
        if ((mods & KeyModifiers.Shift) != 0) parts.Add("Shift");
        if ((mods & KeyModifiers.Meta) != 0) parts.Add("Win");
        parts.Add(key.ToString());

        serializedCombo = string.Join("+", parts);
        return true;
    }

    private static Key MapPhysicalKeyToLogicalKey(PhysicalKey pk) => pk switch
    {
        >= PhysicalKey.A and <= PhysicalKey.Z => Key.A + (int)(pk - PhysicalKey.A),
        >= PhysicalKey.Digit0 and <= PhysicalKey.Digit9 => Key.D0 + (int)(pk - PhysicalKey.Digit0),
        >= PhysicalKey.F1 and <= PhysicalKey.F12 => Key.F1 + (int)(pk - PhysicalKey.F1),
        PhysicalKey.Minus => Key.OemMinus,
        PhysicalKey.Equal => Key.OemPlus,
        PhysicalKey.BracketLeft => Key.OemOpenBrackets,
        PhysicalKey.BracketRight => Key.OemCloseBrackets,
        PhysicalKey.Backslash => Key.OemPipe,
        PhysicalKey.Semicolon => Key.OemSemicolon,
        PhysicalKey.Quote => Key.OemQuotes,
        PhysicalKey.Backquote => Key.OemTilde,
        PhysicalKey.Comma => Key.OemComma,
        PhysicalKey.Period => Key.OemPeriod,
        PhysicalKey.Slash => Key.OemQuestion,
        PhysicalKey.Space => Key.Space,
        PhysicalKey.Tab => Key.Tab,
        PhysicalKey.PageUp => Key.PageUp,
        PhysicalKey.PageDown => Key.PageDown,
        PhysicalKey.Home => Key.Home,
        PhysicalKey.End => Key.End,
        PhysicalKey.Insert => Key.Insert,
        PhysicalKey.Escape => Key.Escape,
        PhysicalKey.Backspace => Key.Back,
        PhysicalKey.Delete => Key.Delete,
        _ => Key.None
    };

    public static bool TryParseCombo(string? spec, out uint mods, out Key key, out string prettyDisplay)
    {
        mods = 0;
        key = Key.None;
        prettyDisplay = "";

        if (string.IsNullOrWhiteSpace(spec))
            return false;

        string[] tokens = spec.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length == 0)
            return false;

        var displayParts = new List<string>();
        foreach (string tok in tokens)
        {
            if (tok.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || tok.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                mods |= MOD_CONTROL;
                if (!displayParts.Contains("Ctrl")) displayParts.Add("Ctrl");
            }
            else if (tok.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                mods |= MOD_ALT;
                if (!displayParts.Contains("Alt")) displayParts.Add("Alt");
            }
            else if (tok.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                mods |= MOD_SHIFT;
                if (!displayParts.Contains("Shift")) displayParts.Add("Shift");
            }
            else if (tok.Equals("Win", StringComparison.OrdinalIgnoreCase) || tok.Equals("Super", StringComparison.OrdinalIgnoreCase) || tok.Equals("Meta", StringComparison.OrdinalIgnoreCase))
            {
                mods |= MOD_WIN;
                if (!displayParts.Contains("Super")) displayParts.Add("Super");
            }
            else if (tok.Equals("Prior", StringComparison.OrdinalIgnoreCase))
            {
                key = Key.PageUp;
            }
            else if (tok.Equals("Next", StringComparison.OrdinalIgnoreCase))
            {
                key = Key.PageDown;
            }
            else if (Enum.TryParse<Key>(tok, ignoreCase: true, out var parsed) && parsed != Key.None)
            {
                key = parsed;
            }
        }

        if (key == Key.None)
            return false;

        displayParts.Add(FormatKeyFriendlyName(key));
        prettyDisplay = string.Join(" + ", displayParts);
        return true;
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
        _ => key.ToString()
    };

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _running = false;

        lock (_bindLock) _bindings.Clear();
        SyncDesktopCompositorShortcuts([]);

        if (_x11Thread is { IsAlive: true })
            _x11Thread.Join(300);
    }
}
