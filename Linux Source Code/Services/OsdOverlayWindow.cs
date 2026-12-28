using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace SoloVoice.Services;

/// <summary>
/// Translucent gaming-laptop style HUD popup near the bottom of the screen on Linux (X11 &amp; XWayland).
/// Uses X11 override_redirect + _NET_WM_WINDOW_TYPE_NOTIFICATION + XShape empty input mask + XRaiseWindow
/// so it ALWAYS appears above active X11 and Wayland windows (even when SoloVoice AI is hidden in the system tray,
/// completely bypassing Mutter / KWin focus-stealing prevention), never appears in the dock/taskbar,
/// never steals keyboard focus, and passes mouse clicks straight through.
/// </summary>
public sealed class OsdOverlayWindow : Window
{
    public const int DefaultHoldDurationMs = 4000;
    public const int WarningHoldDurationMs = 6500;

    // Unified crisp white monochrome vector geometries (matching App.axaml & Windows UI)
    private static readonly Geometry GeomMic = Geometry.Parse(
        "M 12 2 A 3.4 3.4 0 0 0 8.6 5.4 V 11.2 A 3.4 3.4 0 0 0 15.4 11.2 V 5.4 A 3.4 3.4 0 0 0 12 2 Z M 5.2 10.6 A 1 1 0 0 1 7.2 10.6 A 4.8 4.8 0 0 0 16.8 10.6 A 1 1 0 0 1 18.8 10.6 A 6.8 6.8 0 0 1 13 17.33 V 20 H 16.2 A 1 1 0 0 1 16.2 22 H 7.8 A 1 1 0 0 1 7.8 20 H 11 V 17.33 A 6.8 6.8 0 0 1 5.2 10.6 Z");
    private static readonly Geometry GeomPause = Geometry.Parse(
        "M 6 4 H 10 V 20 H 6 Z M 14 4 H 18 V 20 H 14 Z");
    private static readonly Geometry GeomBolt = Geometry.Parse(
        "M 13.5 1.5 L 4.5 13 H 11.2 L 9.5 22.5 L 19.5 10.5 H 12.6 Z");
    private static readonly Geometry GeomLeaf = Geometry.Parse(
        "M 19.5 3.5 C 12 3.5 6 7.5 4.5 14.5 C 4.2 16 4.5 17.5 5.2 18.8 L 3 21 L 4.4 22.4 L 6.8 20 C 8.3 20.6 10 20.8 11.8 20.5 C 18.2 19.2 21 12.8 19.5 3.5 Z");
    private static readonly Geometry GeomMasks = Geometry.Parse(
        "M 3 3.5 H 13.5 V 10.5 C 13.5 14.1 11.1 16.8 8.25 16.8 C 5.4 16.8 3 14.1 3 10.5 Z M 5.8 7.4 A 1.1 1.1 0 1 0 5.8 9.6 A 1.1 1.1 0 1 0 5.8 7.4 Z M 10.7 7.4 A 1.1 1.1 0 1 0 10.7 9.6 A 1.1 1.1 0 1 0 10.7 7.4 Z M 5.8 11.8 C 6.4 13.3 10.1 13.3 10.7 11.8 Z M 15 7.5 H 21 V 13.8 C 21 17.2 18.8 19.8 16 19.8 C 14.2 19.8 12.7 18.8 11.8 17.2 C 13.8 16.1 15 13.7 15 10.8 Z");
    private static readonly Geometry GeomWarn = Geometry.Parse(
        "M 12 2.5 L 22 20.5 H 2 Z M 11 9 V 14.5 H 13 V 9 Z M 11 16.5 V 18.5 H 13 V 16.5 Z");

    // X11 interop for override_redirect, EWMH notification hints, click-through XShape, and topmost raise
    private const nuint CWOverrideRedirect = 1 << 9;
    private const int PropModeReplace = 0;
    private const int ShapeInput = 2;
    private const int ShapeSet = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct XSetWindowAttributes
    {
        public nuint background_pixmap;
        public nuint background_pixel;
        public nuint border_pixmap;
        public nuint border_pixel;
        public int bit_gravity;
        public int win_gravity;
        public int backing_store;
        public nuint backing_planes;
        public nuint backing_pixel;
        public int save_under;
        public nint event_mask;
        public nint do_not_propagate_mask;
        public int override_redirect;
        public nuint colormap;
        public nuint cursor;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XRectangle
    {
        public short x, y;
        public ushort width, height;
    }

    [DllImport("libX11.so.6")]
    private static extern IntPtr XOpenDisplay(IntPtr displayName);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern nuint XInternAtom(IntPtr display, [MarshalAs(UnmanagedType.LPUTF8Str)] string atomName, int onlyIfExists);

    [DllImport("libX11.so.6")]
    private static extern int XChangeWindowAttributes(IntPtr display, nuint w, nuint valuemask, ref XSetWindowAttributes attributes);

    [DllImport("libX11.so.6")]
    private static extern int XChangeProperty(IntPtr display, nuint w, nuint property, nuint type, int format, int mode, nuint[] data, int nelements);

    [DllImport("libX11.so.6")]
    private static extern int XMoveWindow(IntPtr display, nuint w, int x, int y);

    [DllImport("libX11.so.6")]
    private static extern int XRaiseWindow(IntPtr display, nuint w);

    [DllImport("libX11.so.6")]
    private static extern int XMapRaised(IntPtr display, nuint w);

    [DllImport("libX11.so.6")]
    private static extern int XSync(IntPtr display, int discard);

    [DllImport("libXext.so.6")]
    private static extern void XShapeCombineRectangles(
        IntPtr display, nuint dest, int destKind, int xOff, int yOff,
        XRectangle[]? rectangles, int nRects, int op, int ordering);

    private static IntPtr _xDisplay;
    private static bool _x11Checked;
    private static bool _hasXShape;

    private readonly Border _pillBorder;
    private readonly Border _iconCircle;
    private readonly PathIcon _iconPath;
    private readonly TextBlock _statusText;
    private readonly DispatcherTimer _hideTimer;
    private int _toastGeneration;
    private bool _allowClose;
    private bool _isDisposed;

    public int ToastGeneration => _toastGeneration;
    public string CurrentStatusText => _statusText.Text ?? "";
    public int CurrentHoldDurationMs { get; private set; } = DefaultHoldDurationMs;
    public bool IsReusable => !_isDisposed;

    public OsdOverlayWindow()
    {
        SystemDecorations = SystemDecorations.None;
        CanResize = false;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        IsHitTestVisible = false;
        SizeToContent = SizeToContent.WidthAndHeight;

        _iconPath = new PathIcon
        {
            Data = GeomMic,
            Width = 17,
            Height = 17,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _iconCircle = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(19),
            Background = new SolidColorBrush(Color.FromRgb(16, 185, 129)),
            Margin = new Thickness(0, 0, 13, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _iconPath
        };

        var captionText = new TextBlock
        {
            Text = "SOLOVOICE AI",
            FontSize = 10,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(Color.FromArgb(205, 255, 255, 255)),
            Margin = new Thickness(0, 0, 0, 2)
        };

        _statusText = new TextBlock
        {
            Text = "",
            FontSize = 13.8,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 540,
            LineHeight = 19
        };

        var textStack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children = { captionText, _statusText }
        };

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _iconCircle, textStack }
        };

        _pillBorder = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(232, 11, 16, 27)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(235, 16, 185, 129)),
            BorderThickness = new Thickness(1.6),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(16, 11, 22, 11),
            MinWidth = 250,
            MaxWidth = 640,
            Child = row
        };

        Content = new Grid
        {
            Margin = new Thickness(14),
            IsHitTestVisible = false,
            Children = { _pillBorder }
        };

        _hideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(DefaultHoldDurationMs)
        };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            DisposeClose();
        };

        // Configure X11 override_redirect + notification hints BEFORE first Show() so WM never intercepts or puts on dock
        ApplyX11UnmappedOverlayHints();
    }

    private static Geometry ResolveVectorIcon(string icon)
    {
        if (string.IsNullOrEmpty(icon)) return GeomMic;
        if (icon.Contains("⏸", StringComparison.Ordinal)) return GeomPause;
        if (icon.Contains("⚡", StringComparison.Ordinal)) return GeomBolt;
        if (icon.Contains("🍃", StringComparison.Ordinal)) return GeomLeaf;
        if (icon.Contains("🎭", StringComparison.Ordinal)) return GeomMasks;
        if (icon.Contains("⚠", StringComparison.Ordinal)) return GeomWarn;
        return GeomMic;
    }

    public void ShowToast(string icon, string statusLine, Color accentColor, int durationMs = DefaultHoldDurationMs)
    {
        int gen = ++_toastGeneration;
        _hideTimer.Stop();

        int clamped = Math.Max(1000, durationMs);
        CurrentHoldDurationMs = clamped;
        _hideTimer.Interval = TimeSpan.FromMilliseconds(clamped);

        _iconPath.Data = ResolveVectorIcon(icon);
        _statusText.Text = statusLine;
        _iconCircle.Background = new SolidColorBrush(accentColor);
        _pillBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(240, accentColor.R, accentColor.G, accentColor.B));

        // Pre-measure exact toast dimensions so initial X11 position is accurate even before mapping
        var rootGrid = (Control)Content!;
        rootGrid.Measure(new Size(680, 260));
        PixelPoint targetPos = ComputeBottomCenterPosition(rootGrid.DesiredSize);
        Position = targetPos;

        if (!IsVisible)
        {
            ApplyX11UnmappedOverlayHints();
            Show();
        }

        UpdateLayout();
        targetPos = ComputeBottomCenterPosition(Bounds.Width > 10 ? Bounds.Size : rootGrid.DesiredSize);
        Position = targetPos;
        RaiseX11OverlayAtPosition(targetPos);

        // Second post-layout raise on next UI tick guarantees top stacking after async X11/XWayland MapNotify
        Dispatcher.UIThread.Post(() =>
        {
            if (_toastGeneration != gen || !IsVisible || _allowClose)
                return;
            PixelPoint finalPos = ComputeBottomCenterPosition(Bounds.Width > 10 ? Bounds.Size : rootGrid.DesiredSize);
            Position = finalPos;
            RaiseX11OverlayAtPosition(finalPos);
        }, DispatcherPriority.Render);

        _hideTimer.Start();
    }

    private PixelPoint ComputeBottomCenterPosition(Size logicalSize)
    {
        try
        {
            var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
            if (screen != null)
            {
                var work = screen.WorkingArea;
                double scale = screen.Scaling > 0 ? screen.Scaling : 1.0;
                double wDip = logicalSize.Width > 20 ? logicalSize.Width : 340;
                double hDip = logicalSize.Height > 20 ? logicalSize.Height : 88;
                int wPx = (int)Math.Round(wDip * scale);
                int hPx = (int)Math.Round(hDip * scale);

                int x = work.X + (work.Width - wPx) / 2;
                int y = work.Y + work.Height - hPx - (int)Math.Round(40 * scale);
                return new PixelPoint(x, y);
            }
        }
        catch { }

        return new PixelPoint(400, 820);
    }

    private static IntPtr GetSharedX11Display()
    {
        if (!_x11Checked)
        {
            _x11Checked = true;
            try
            {
                if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DISPLAY")) &&
                    NativeLibrary.TryLoad("libX11.so.6", out _))
                {
                    _xDisplay = XOpenDisplay(IntPtr.Zero);
                    _hasXShape = _xDisplay != IntPtr.Zero && NativeLibrary.TryLoad("libXext.so.6", out _);
                }
            }
            catch
            {
                _xDisplay = IntPtr.Zero;
            }
        }
        return _xDisplay;
    }

    private nuint TryGetX11WindowId()
    {
        try
        {
            var handle = TryGetPlatformHandle();
            if (handle != null && handle.Handle != IntPtr.Zero &&
                (string.Equals(handle.HandleDescriptor, "XID", StringComparison.OrdinalIgnoreCase) ||
                 !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DISPLAY"))))
            {
                return (nuint)handle.Handle;
            }
        }
        catch { }
        return 0;
    }

    private void ApplyX11UnmappedOverlayHints()
    {
        IntPtr dpy = GetSharedX11Display();
        nuint xid = TryGetX11WindowId();
        if (dpy == IntPtr.Zero || xid == 0)
            return;

        try
        {
            // 1. override_redirect = 1 bypasses Mutter/KWin focus-stealing prevention & keeps window off dock/taskbar
            var attrs = new XSetWindowAttributes { override_redirect = 1 };
            XChangeWindowAttributes(dpy, xid, CWOverrideRedirect, ref attrs);

            // 2. EWMH Notification + Above + SkipTaskbar + SkipPager + Sticky atoms for compositors
            nuint xaAtom = XInternAtom(dpy, "ATOM", 0);
            nuint wmType = XInternAtom(dpy, "_NET_WM_WINDOW_TYPE", 0);
            nuint wmTypeNotif = XInternAtom(dpy, "_NET_WM_WINDOW_TYPE_NOTIFICATION", 0);
            nuint wmTypeOverlay = XInternAtom(dpy, "_NET_WM_WINDOW_TYPE_DOCK", 0);
            if (wmType != 0 && xaAtom != 0)
            {
                nuint[] types = [wmTypeNotif, wmTypeOverlay];
                XChangeProperty(dpy, xid, wmType, xaAtom, 32, PropModeReplace, types, types.Length);
            }

            nuint wmState = XInternAtom(dpy, "_NET_WM_STATE", 0);
            if (wmState != 0 && xaAtom != 0)
            {
                nuint[] states =
                [
                    XInternAtom(dpy, "_NET_WM_STATE_ABOVE", 0),
                    XInternAtom(dpy, "_NET_WM_STATE_SKIP_TASKBAR", 0),
                    XInternAtom(dpy, "_NET_WM_STATE_SKIP_PAGER", 0),
                    XInternAtom(dpy, "_NET_WM_STATE_STICKY", 0)
                ];
                XChangeProperty(dpy, xid, wmState, xaAtom, 32, PropModeReplace, states, states.Length);
            }

            // 3. Empty XShape input mask makes the HUD toast 100% click-through (identical to Win32 WS_EX_TRANSPARENT)
            if (_hasXShape)
            {
                XShapeCombineRectangles(dpy, xid, ShapeInput, 0, 0, null, 0, ShapeSet, 0);
            }

            XSync(dpy, 0);
        }
        catch { }
    }

    private void RaiseX11OverlayAtPosition(PixelPoint pos)
    {
        IntPtr dpy = GetSharedX11Display();
        nuint xid = TryGetX11WindowId();
        if (dpy == IntPtr.Zero || xid == 0)
            return;

        try
        {
            XMoveWindow(dpy, xid, pos.X, pos.Y);
            XMapRaised(dpy, xid);
            XRaiseWindow(dpy, xid);
            XSync(dpy, 0);
        }
        catch { }
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnClosing(e);
    }

    public void DisposeClose()
    {
        if (_isDisposed)
            return;
        _isDisposed = true;
        _allowClose = true;
        _toastGeneration++;
        _hideTimer.Stop();
        try { Close(); } catch { }
    }
}
