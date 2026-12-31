using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace SoloVoice.Services;

/// <summary>
/// Translucent gaming-laptop style HUD popup near the bottom of the screen on Linux (X11 &amp; Wayland / XWayland).
/// Renders the Avalonia vector visual tree offscreen via <see cref="RenderTargetBitmap"/> (Bgra8888 premultiplied alpha)
/// and blits directly into a dedicated single-surface 32-bit ARGB X11 <c>override_redirect = 1</c> window via <c>XPutImage</c>.
///
/// Why dedicated X11 ARGB surface instead of <see cref="Window"/>:
/// Avalonia's X11Window creates a nested OpenGL child subwindow (_renderHandle) that waits for WM ConfigureNotify events;
/// setting override_redirect on an Avalonia Window prevents GNOME Mutter / KDE KWin from sending ConfigureNotify, leaving
/// the OpenGL child unresized and invisible. Owning a flat 32-bit ARGB X11 window directly guarantees instant visibility
/// above active native Wayland and X11 windows even when SoloVoice AI is hidden in the system tray, never appears in the
/// dock/taskbar, never steals focus, and is 100% mouse click-through via XShape empty ShapeInput mask.
/// </summary>
public sealed unsafe class OsdOverlayWindow : IDisposable
{
    public const int DefaultHoldDurationMs = 4000;
    public const int WarningHoldDurationMs = 6500;

    // Unified crisp white monochrome vector geometries (1:1 identical with App.axaml & Windows OsdOverlayWindow.cs)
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

    // X11 constants (LP64 linux-x64 ABI)
    private const int InputOutput = 1;
    private const int TrueColor = 4;
    private const int AllocNone = 0;
    private const int ZPixmap = 2;
    private const int PropModeReplace = 0;
    private const int ExposeEvent = 12;
    private const nint ExposureMask = 1 << 15;

    private const nuint CWBackPixel = 1 << 1;
    private const nuint CWBorderPixel = 1 << 3;
    private const nuint CWOverrideRedirect = 1 << 9;
    private const nuint CWSaveUnder = 1 << 10;
    private const nuint CWEventMask = 1 << 11;
    private const nuint CWColormap = 1 << 13;

    private const int ShapeBounding = 0;
    private const int ShapeInput = 2;
    private const int ShapeSet = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct XVisualInfo
    {
        public IntPtr visual;
        public nuint visualid;
        public int screen;
        public int depth;
        public int c_class;
        public nuint red_mask;
        public nuint green_mask;
        public nuint blue_mask;
        public int colormap_size;
        public int bits_per_rgb;
    }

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

    [StructLayout(LayoutKind.Explicit, Size = 192)]
    private struct XEvent
    {
        [FieldOffset(0)] public int type;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XRRMonitorInfo
    {
        public nuint name;
        public int primary;
        public int automatic;
        public int noutput;
        public int x;
        public int y;
        public int width;
        public int height;
        public int mwidth;
        public int mheight;
        public IntPtr outputs;
    }

    [DllImport("libX11.so.6")]
    private static extern IntPtr XOpenDisplay(IntPtr displayName);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XDefaultScreen(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern nuint XRootWindow(IntPtr display, int screenNumber);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XDefaultVisual(IntPtr display, int screenNumber);

    [DllImport("libX11.so.6")]
    private static extern int XDefaultDepth(IntPtr display, int screenNumber);

    [DllImport("libX11.so.6")]
    private static extern nuint XDefaultColormap(IntPtr display, int screenNumber);

    [DllImport("libX11.so.6")]
    private static extern int XDisplayWidth(IntPtr display, int screenNumber);

    [DllImport("libX11.so.6")]
    private static extern int XDisplayHeight(IntPtr display, int screenNumber);

    [DllImport("libX11.so.6")]
    private static extern int XMatchVisualInfo(IntPtr display, int screen, int depth, int c_class, out XVisualInfo vinfoReturn);

    [DllImport("libX11.so.6")]
    private static extern nuint XCreateColormap(IntPtr display, nuint w, IntPtr visual, int alloc);

    [DllImport("libX11.so.6")]
    private static extern int XFreeColormap(IntPtr display, nuint colormap);

    [DllImport("libX11.so.6")]
    private static extern nuint XCreateWindow(
        IntPtr display, nuint parent, int x, int y, uint width, uint height, uint borderWidth,
        int depth, uint c_class, IntPtr visual, nuint valuemask, ref XSetWindowAttributes attributes);

    [DllImport("libX11.so.6")]
    private static extern int XDestroyWindow(IntPtr display, nuint w);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XCreateGC(IntPtr display, nuint d, nuint valuemask, IntPtr values);

    [DllImport("libX11.so.6")]
    private static extern int XFreeGC(IntPtr display, IntPtr gc);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XCreateImage(
        IntPtr display, IntPtr visual, uint depth, int format, int offset,
        IntPtr data, uint width, uint height, int bitmapPad, int bytesPerLine);

    [DllImport("libX11.so.6")]
    private static extern int XPutImage(
        IntPtr display, nuint d, IntPtr gc, IntPtr image,
        int srcX, int srcY, int destX, int destY, uint width, uint height);

    [DllImport("libX11.so.6")]
    private static extern int XFree(IntPtr data);

    [DllImport("libX11.so.6")]
    private static extern nuint XInternAtom(IntPtr display, [MarshalAs(UnmanagedType.LPUTF8Str)] string atomName, int onlyIfExists);

    [DllImport("libX11.so.6")]
    private static extern nuint XGetSelectionOwner(IntPtr display, nuint selection);

    [DllImport("libX11.so.6")]
    private static extern int XChangeProperty(IntPtr display, nuint w, nuint property, nuint type, int format, int mode, nuint[] data, int nelements);

    [DllImport("libX11.so.6")]
    private static extern int XStoreName(IntPtr display, nuint w, [MarshalAs(UnmanagedType.LPUTF8Str)] string windowName);

    [DllImport("libX11.so.6")]
    private static extern int XMoveResizeWindow(IntPtr display, nuint w, int x, int y, uint width, uint height);

    [DllImport("libX11.so.6")]
    private static extern int XMapRaised(IntPtr display, nuint w);

    [DllImport("libX11.so.6")]
    private static extern int XRaiseWindow(IntPtr display, nuint w);

    [DllImport("libX11.so.6")]
    private static extern int XUnmapWindow(IntPtr display, nuint w);

    [DllImport("libX11.so.6")]
    private static extern int XPending(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XNextEvent(IntPtr display, out XEvent eventReturn);

    [DllImport("libX11.so.6")]
    private static extern int XSync(IntPtr display, int discard);

    [DllImport("libX11.so.6")]
    private static extern int XFlush(IntPtr display);

    [DllImport("libXext.so.6")]
    private static extern void XShapeCombineRectangles(
        IntPtr display, nuint dest, int destKind, int xOff, int yOff,
        XRectangle[]? rectangles, int nRects, int op, int ordering);

    [DllImport("libXrandr.so.2")]
    private static extern XRRMonitorInfo* XRRGetMonitors(IntPtr dpy, nuint window, int getActive, out int nmonitors);

    [DllImport("libXrandr.so.2")]
    private static extern void XRRFreeMonitors(XRRMonitorInfo* monitors);

    private readonly DispatcherTimer _hideTimer;
    private readonly DispatcherTimer _waylandCommitRetryTimer;
    private int _waylandCommitRetriesRemaining;
    private string _currentStatusText = "";

    // Dedicated X11 ARGB surface state
    private readonly object _x11Lock = new();
    private IntPtr _dpy;
    private int _screen;
    private nuint _root;
    private IntPtr _visual;
    private int _depth;
    private nuint _colormap;
    private bool _ownsColormap;
    private nuint _win;
    private IntPtr _gc;
    private bool _hasXShape;
    private bool _hasXRandr;
    private bool _isArgb32;
    private bool _isMapped;

    private IntPtr _pixelBuffer;
    private int _pixelBufferCapBytes;
    private int _curWidthPx;
    private int _curHeightPx;

    private Thread? _exposeThread;
    private volatile bool _running;
    private int _toastGeneration;
    private bool _isDisposed;

    public int ToastGeneration => _toastGeneration;
    public string CurrentStatusText => _currentStatusText;
    public int CurrentHoldDurationMs { get; private set; } = DefaultHoldDurationMs;
    public bool IsReusable => !_isDisposed;

    public OsdOverlayWindow()
    {
        _hideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(DefaultHoldDurationMs)
        };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            _waylandCommitRetryTimer?.Stop();
            HideSurface();
        };

        _waylandCommitRetryTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(45)
        };
        _waylandCommitRetryTimer.Tick += (_, _) =>
        {
            lock (_x11Lock)
            {
                if (_isMapped && _dpy != IntPtr.Zero && _win != 0)
                {
                    XRaiseWindow(_dpy, _win);
                    BlitCurrentBufferLocked();
                    XFlush(_dpy);
                }
            }

            _waylandCommitRetriesRemaining--;
            if (_waylandCommitRetriesRemaining <= 0)
                _waylandCommitRetryTimer.Stop();
        };

        InitializeX11Surface();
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
        if (_isDisposed)
            return;

        _toastGeneration++;
        _hideTimer.Stop();
        _waylandCommitRetryTimer.Stop();

        int clamped = Math.Max(1000, durationMs);
        CurrentHoldDurationMs = clamped;
        _currentStatusText = statusLine;
        _hideTimer.Interval = TimeSpan.FromMilliseconds(clamped);

        RenderAndPresentOnX11(ResolveVectorIcon(icon), statusLine, accentColor);

        // Re-commit damage 45ms and 90ms after map/raise so Wayland compositors (GNOME Mutter / KDE KWin / Sway)
        // that asynchronously bind XWayland WL_SURFACE_ID after MapNotify always receive a post-bind surface commit.
        _waylandCommitRetryTimer.Stop();
        _waylandCommitRetriesRemaining = 2;
        _waylandCommitRetryTimer.Start();

        _hideTimer.Start();
    }

    private void InitializeX11Surface()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DISPLAY")) ||
                !NativeLibrary.TryLoad("libX11.so.6", out _))
            {
                return;
            }

            _hasXShape = NativeLibrary.TryLoad("libXext.so.6", out _);
            _hasXRandr = NativeLibrary.TryLoad("libXrandr.so.2", out _);

            lock (_x11Lock)
            {
                _dpy = XOpenDisplay(IntPtr.Zero);
                if (_dpy == IntPtr.Zero)
                    return;

                _screen = XDefaultScreen(_dpy);
                _root = XRootWindow(_dpy, _screen);

                // Check whether a compositing manager (XWayland / Mutter / KWin / Picom / Xcompmgr) is active
                nuint cmAtom = XInternAtom(_dpy, $"_NET_WM_CM_S{_screen}", 0);
                bool hasCompositor = cmAtom != 0 && XGetSelectionOwner(_dpy, cmAtom) != 0;
                if (!hasCompositor && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
                {
                    hasCompositor = true; // XWayland is always composited by the Wayland server
                }

                if (hasCompositor && XMatchVisualInfo(_dpy, _screen, 32, TrueColor, out XVisualInfo vinfo) != 0 && vinfo.visual != IntPtr.Zero)
                {
                    _visual = vinfo.visual;
                    _depth = 32;
                    _colormap = XCreateColormap(_dpy, _root, _visual, AllocNone);
                    _ownsColormap = true;
                    _isArgb32 = true;
                }
                else
                {
                    _visual = XDefaultVisual(_dpy, _screen);
                    _depth = XDefaultDepth(_dpy, _screen);
                    _colormap = XDefaultColormap(_dpy, _screen);
                    _ownsColormap = false;
                    _isArgb32 = false;
                }

                var attrs = new XSetWindowAttributes
                {
                    background_pixel = 0,
                    border_pixel = 0,
                    override_redirect = 1,
                    save_under = 1,
                    event_mask = ExposureMask,
                    colormap = _colormap
                };

                nuint mask = CWBackPixel | CWBorderPixel | CWOverrideRedirect | CWSaveUnder | CWEventMask | CWColormap;
                _win = XCreateWindow(_dpy, _root, -2000, -2000, 320, 90, 0, _depth, InputOutput, _visual, mask, ref attrs);
                if (_win == 0)
                    return;

                XStoreName(_dpy, _win, "SoloVoice AI OSD");
                _gc = XCreateGC(_dpy, _win, 0, IntPtr.Zero);

                // Set EWMH Notification + Above + SkipTaskbar + SkipPager + Sticky hints for compositors
                nuint xaAtom = XInternAtom(_dpy, "ATOM", 0);
                nuint wmType = XInternAtom(_dpy, "_NET_WM_WINDOW_TYPE", 0);
                nuint wmTypeNotif = XInternAtom(_dpy, "_NET_WM_WINDOW_TYPE_NOTIFICATION", 0);
                if (wmType != 0 && xaAtom != 0 && wmTypeNotif != 0)
                {
                    nuint[] types = [wmTypeNotif];
                    XChangeProperty(_dpy, _win, wmType, xaAtom, 32, PropModeReplace, types, 1);
                }

                nuint wmState = XInternAtom(_dpy, "_NET_WM_STATE", 0);
                if (wmState != 0 && xaAtom != 0)
                {
                    nuint[] states =
                    [
                        XInternAtom(_dpy, "_NET_WM_STATE_ABOVE", 0),
                        XInternAtom(_dpy, "_NET_WM_STATE_SKIP_TASKBAR", 0),
                        XInternAtom(_dpy, "_NET_WM_STATE_SKIP_PAGER", 0),
                        XInternAtom(_dpy, "_NET_WM_STATE_STICKY", 0)
                    ];
                    XChangeProperty(_dpy, _win, wmState, xaAtom, 32, PropModeReplace, states, states.Length);
                }

                // Empty ShapeInput makes the entire HUD pill 100% mouse click-through
                if (_hasXShape)
                {
                    XShapeCombineRectangles(_dpy, _win, ShapeInput, 0, 0, null, 0, ShapeSet, 0);
                }

                XSync(_dpy, 0);
            }

            _running = true;
            _exposeThread = new Thread(ExposeEventPumpLoop)
            {
                Name = "SoloVoice-Linux-OSD-X11",
                IsBackground = true
            };
            _exposeThread.Start();
        }
        catch { }
    }

    private static Grid BuildFreshToastVisualTree(Geometry iconGeom, string statusLine, Color accentColor, bool isArgb32)
    {
        // Building a fresh lightweight offscreen visual tree per toast guarantees zero stale Layoutable
        // _measureValid / _arrangeValid / TextLayout caching when rendering without a TopLevel VisualRoot.
        var iconPath = new Avalonia.Controls.Shapes.Path
        {
            Data = iconGeom,
            Width = 17,
            Height = 17,
            Stretch = Stretch.Uniform,
            Fill = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var iconCircle = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(19),
            Background = new SolidColorBrush(accentColor),
            Margin = new Thickness(0, 0, 13, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = iconPath
        };

        var captionText = new TextBlock
        {
            Text = "SOLOVOICE AI",
            FontSize = 10,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(Color.FromArgb(205, 255, 255, 255)),
            Margin = new Thickness(0, 0, 0, 2)
        };

        var statusText = new TextBlock
        {
            Text = statusLine,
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
            Children = { captionText, statusText }
        };

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { iconCircle, textStack }
        };

        var pillBorder = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(236, 11, 16, 27)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(242, accentColor.R, accentColor.G, accentColor.B)),
            BorderThickness = new Thickness(1.6),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(16, 11, 22, 11),
            MinWidth = 250,
            MaxWidth = 640,
            BoxShadow = isArgb32
                ? new BoxShadows(new BoxShadow { OffsetX = 0, OffsetY = 4, Blur = 16, Color = Color.FromArgb(150, 0, 0, 0) })
                : default,
            Child = row
        };

        return new Grid
        {
            Margin = isArgb32 ? new Thickness(14) : new Thickness(0),
            Children = { pillBorder }
        };
    }

    private void RenderAndPresentOnX11(Geometry iconGeom, string statusLine, Color accentColor)
    {
        lock (_x11Lock)
        {
            if (_dpy == IntPtr.Zero || _win == 0 || _gc == IntPtr.Zero)
                return;
        }

        double scale = GetTargetMonitorScaleAndBounds(out int monX, out int monY, out int monW, out int monH);

        Grid toastRoot = BuildFreshToastVisualTree(iconGeom, statusLine, accentColor, _isArgb32);
        toastRoot.Measure(new Size(660, 280));
        Size desired = toastRoot.DesiredSize;
        double wDip = Math.Max(250, Math.Ceiling(desired.Width));
        double hDip = Math.Max(62, Math.Ceiling(desired.Height));
        toastRoot.Arrange(new Rect(0, 0, wDip, hDip));

        int wPx = Math.Max(250, (int)Math.Ceiling(wDip * scale));
        int hPx = Math.Max(62, (int)Math.Ceiling(hDip * scale));
        int stride = wPx * 4;
        int totalBytes = stride * hPx;

        using var rtb = new RenderTargetBitmap(new PixelSize(wPx, hPx), new Vector(96.0 * scale, 96.0 * scale));
        rtb.Render(toastRoot);

        lock (_x11Lock)
        {
            if (_dpy == IntPtr.Zero || _win == 0 || _gc == IntPtr.Zero)
                return;

            EnsurePixelBufferCapacityLocked(totalBytes);
            var span = new Span<byte>((void*)_pixelBuffer, totalBytes);
            span.Clear();

            rtb.CopyPixels(new PixelRect(0, 0, wPx, hPx), _pixelBuffer, totalBytes, stride);

            if (!_isArgb32)
            {
                // Composite premultiplied BGRA over deep obsidian #0B101B for 24-bit non-composited X11 servers
                CompositeOverSolidObsidian((byte*)_pixelBuffer, wPx * hPx);
            }

            _curWidthPx = wPx;
            _curHeightPx = hPx;

            int targetX = monX + (monW - wPx) / 2;
            int targetY = monY + monH - hPx - (int)Math.Round(42 * scale);

            XMoveResizeWindow(_dpy, _win, targetX, targetY, (uint)wPx, (uint)hPx);

            if (!_isArgb32 && _hasXShape)
            {
                ApplyRoundedBoundingShapeLocked(wPx, hPx, (int)Math.Round(16 * scale));
            }
            if (_hasXShape)
            {
                XShapeCombineRectangles(_dpy, _win, ShapeInput, 0, 0, null, 0, ShapeSet, 0);
            }

            if (!_isMapped)
            {
                XMapRaised(_dpy, _win);
                _isMapped = true;
            }
            else
            {
                XRaiseWindow(_dpy, _win);
            }

            BlitCurrentBufferLocked();
            XSync(_dpy, 0);
        }
    }

    private static void CompositeOverSolidObsidian(byte* px, int count)
    {
        const int bgB = 27, bgG = 16, bgR = 11;
        for (int i = 0; i < count; i++)
        {
            byte* p = px + (i * 4);
            int a = p[3];
            int inv = 255 - a;
            p[0] = (byte)Math.Clamp(p[0] + ((bgB * inv + 127) / 255), 0, 255);
            p[1] = (byte)Math.Clamp(p[1] + ((bgG * inv + 127) / 255), 0, 255);
            p[2] = (byte)Math.Clamp(p[2] + ((bgR * inv + 127) / 255), 0, 255);
            p[3] = 255;
        }
    }

    private void ApplyRoundedBoundingShapeLocked(int w, int h, int radius)
    {
        int r = Math.Clamp(radius, 2, Math.Min(w, h) / 2);
        var rects = new List<XRectangle>(r * 2 + 2);
        for (int y = 0; y < r; y++)
        {
            double dy = r - (y + 0.5);
            int inset = Math.Max(0, (int)Math.Round(r - Math.Sqrt(Math.Max(0, r * r - dy * dy))));
            int rw = Math.Max(1, w - inset * 2);
            rects.Add(new XRectangle { x = (short)inset, y = (short)y, width = (ushort)rw, height = 1 });
            rects.Add(new XRectangle { x = (short)inset, y = (short)(h - 1 - y), width = (ushort)rw, height = 1 });
        }
        if (h > r * 2)
        {
            rects.Add(new XRectangle { x = 0, y = (short)r, width = (ushort)w, height = (ushort)(h - r * 2) });
        }
        var arr = rects.ToArray();
        XShapeCombineRectangles(_dpy, _win, ShapeBounding, 0, 0, arr, arr.Length, ShapeSet, 0);
    }

    private void EnsurePixelBufferCapacityLocked(int neededBytes)
    {
        if (_pixelBuffer != IntPtr.Zero && _pixelBufferCapBytes >= neededBytes)
            return;

        if (_pixelBuffer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_pixelBuffer);
            _pixelBuffer = IntPtr.Zero;
        }

        int alloc = Math.Max(neededBytes, 640 * 160 * 4);
        _pixelBuffer = Marshal.AllocHGlobal(alloc);
        _pixelBufferCapBytes = alloc;
    }

    private void BlitCurrentBufferLocked()
    {
        if (_dpy == IntPtr.Zero || _win == 0 || _gc == IntPtr.Zero || _pixelBuffer == IntPtr.Zero)
            return;
        if (_curWidthPx <= 0 || _curHeightPx <= 0)
            return;

        IntPtr ximg = XCreateImage(
            _dpy, _visual, (uint)_depth, ZPixmap, 0,
            _pixelBuffer, (uint)_curWidthPx, (uint)_curHeightPx, 32, _curWidthPx * 4);

        if (ximg == IntPtr.Zero)
            return;

        try
        {
            XPutImage(_dpy, _win, _gc, ximg, 0, 0, 0, 0, (uint)_curWidthPx, (uint)_curHeightPx);
        }
        finally
        {
            // Detach our persistent HGlobal data pointer at XImage.data (offset 16 on LP64) before XFree
            *(IntPtr*)(ximg + 16) = IntPtr.Zero;
            XFree(ximg);
        }
    }

    private double GetTargetMonitorScaleAndBounds(out int monX, out int monY, out int monW, out int monH)
    {
        monX = 0;
        monY = 0;
        monW = 1920;
        monH = 1080;
        double scale = 1.0;

        // Check desktop scale environment hints if present
        string? gdkScale = Environment.GetEnvironmentVariable("GDK_SCALE");
        if (double.TryParse(gdkScale, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double gs) && gs >= 1.0)
        {
            scale = gs;
        }

        try
        {
            if (Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime { MainWindow: { } mw })
            {
                var scr = mw.Screens.Primary ?? mw.Screens.All.FirstOrDefault();
                if (scr != null && scr.Bounds.Width > 200 && scr.Bounds.Height > 200)
                {
                    if (scr.Scaling > 0.5) scale = scr.Scaling;
                    var work = scr.WorkingArea.Width > 200 ? scr.WorkingArea : scr.Bounds;
                    monX = work.X;
                    monY = work.Y;
                    monW = work.Width;
                    monH = work.Height;
                    return scale;
                }
            }
        }
        catch { }

        lock (_x11Lock)
        {
            if (_dpy == IntPtr.Zero)
                return scale;

            if (_hasXRandr)
            {
                try
                {
                    XRRMonitorInfo* mons = XRRGetMonitors(_dpy, _root, 1, out int n);
                    if (mons != null)
                    {
                        try
                        {
                            if (n > 0)
                            {
                                int chosen = 0;
                                for (int i = 0; i < n; i++)
                                {
                                    if (mons[i].primary != 0)
                                    {
                                        chosen = i;
                                        break;
                                    }
                                }
                                if (mons[chosen].width > 200 && mons[chosen].height > 200)
                                {
                                    monX = mons[chosen].x;
                                    monY = mons[chosen].y;
                                    monW = mons[chosen].width;
                                    monH = mons[chosen].height;
                                    return scale;
                                }
                            }
                        }
                        finally
                        {
                            XRRFreeMonitors(mons);
                        }
                    }
                }
                catch { }
            }

            int dw = XDisplayWidth(_dpy, _screen);
            int dh = XDisplayHeight(_dpy, _screen);
            if (dw > 200 && dh > 200)
            {
                monW = dw;
                monH = dh;
            }
        }

        return scale;
    }

    private void ExposeEventPumpLoop()
    {
        while (_running)
        {
            bool didWork = false;
            lock (_x11Lock)
            {
                if (_dpy != IntPtr.Zero && _win != 0)
                {
                    int pending = XPending(_dpy);
                    bool needsBlit = false;
                    while (pending-- > 0)
                    {
                        didWork = true;
                        XNextEvent(_dpy, out XEvent ev);
                        if (ev.type == ExposeEvent && _isMapped)
                            needsBlit = true;
                    }

                    if (needsBlit)
                    {
                        BlitCurrentBufferLocked();
                        XFlush(_dpy);
                    }
                }
            }

            if (!didWork)
                Thread.Sleep(16);
        }
    }

    private void HideSurface()
    {
        lock (_x11Lock)
        {
            if (_dpy != IntPtr.Zero && _win != 0 && _isMapped)
            {
                XUnmapWindow(_dpy, _win);
                XFlush(_dpy);
                _isMapped = false;
            }
        }
    }

    public void DisposeClose() => Dispose();

    public void Dispose()
    {
        if (_isDisposed)
            return;
        _isDisposed = true;
        _running = false;
        _toastGeneration++;
        _hideTimer.Stop();
        _waylandCommitRetryTimer.Stop();

        if (_exposeThread is { IsAlive: true })
            _exposeThread.Join(200);

        lock (_x11Lock)
        {
            try
            {
                if (_dpy != IntPtr.Zero)
                {
                    if (_isMapped && _win != 0)
                    {
                        XUnmapWindow(_dpy, _win);
                        _isMapped = false;
                    }
                    if (_gc != IntPtr.Zero)
                    {
                        XFreeGC(_dpy, _gc);
                        _gc = IntPtr.Zero;
                    }
                    if (_win != 0)
                    {
                        XDestroyWindow(_dpy, _win);
                        _win = 0;
                    }
                    if (_ownsColormap && _colormap != 0)
                    {
                        XFreeColormap(_dpy, _colormap);
                        _colormap = 0;
                    }
                    XSync(_dpy, 0);
                    XCloseDisplay(_dpy);
                    _dpy = IntPtr.Zero;
                }
            }
            catch { }

            if (_pixelBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_pixelBuffer);
                _pixelBuffer = IntPtr.Zero;
            }
        }
    }
}
