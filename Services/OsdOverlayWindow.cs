using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace SoloVoice.Services;

/// <summary>
/// Translucent gaming-laptop style HUD popup near the bottom of the screen.
/// Click-through, non-activating (never steals focus from games or desktop apps), and topmost.
/// Supports instant race-free replacement when rapid actions occur, 4s default status hold,
/// and extended hold duration for readable multi-line virtual cable warnings.
/// </summary>
public sealed class OsdOverlayWindow : Window
{
    public const int DefaultHoldDurationMs = 4000;
    public const int WarningHoldDurationMs = 6500;

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_TOPMOST = 0x00000008;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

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

    private readonly Border _pillBorder;
    private readonly Border _iconCircle;
    private readonly System.Windows.Shapes.Path _iconPath;
    private readonly TextBlock _captionText;
    private readonly TextBlock _statusText;
    private readonly TranslateTransform _slideTransform;
    private readonly DispatcherTimer _hideTimer;
    private int _toastGeneration;
    private bool _isFadingOut;
    private bool _allowClose;

    public int ToastGeneration => _toastGeneration;
    public string CurrentStatusText => _statusText.Text;
    public int CurrentHoldDurationMs { get; private set; } = DefaultHoldDurationMs;

    public OsdOverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        Opacity = 1.0; // Always keep base Window.Opacity = 1.0; animate _pillBorder instead to prevent animation-cancel races!
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        IsHitTestVisible = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        _slideTransform = new TranslateTransform(0, 0);

        _iconPath = new System.Windows.Shapes.Path
        {
            Data = GeomMic,
            Width = 17,
            Height = 17,
            Stretch = Stretch.Uniform,
            Fill = System.Windows.Media.Brushes.White,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _iconCircle = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(19),
            Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129)),
            Margin = new Thickness(0, 0, 13, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _iconPath
        };

        _captionText = new TextBlock
        {
            Text = "SOLOVOICE AI",
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(205, 255, 255, 255)),
            Margin = new Thickness(0, 0, 0, 2)
        };

        _statusText = new TextBlock
        {
            Text = "",
            FontSize = 13.8,
            FontWeight = FontWeights.Bold,
            Foreground = System.Windows.Media.Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 540,
            LineHeight = 19
        };

        var textStack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center
        };
        textStack.Children.Add(_captionText);
        textStack.Children.Add(_statusText);

        var row = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(_iconCircle);
        row.Children.Add(textStack);

        _pillBorder = new Border
        {
            // ~88% opacity deep obsidian card (translucent gaming-laptop HUD look)
            Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(226, 11, 16, 27)),
            BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, 16, 185, 129)),
            BorderThickness = new Thickness(1.6),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(16, 11, 22, 11),
            MinWidth = 250,
            MaxWidth = 640,
            Opacity = 1.0,
            RenderTransform = _slideTransform,
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 22,
                ShadowDepth = 4,
                Opacity = 0.65
            },
            Child = row
        };

        Content = new Grid
        {
            Margin = new Thickness(18),
            IsHitTestVisible = false,
            Children = { _pillBorder }
        };

        _hideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(DefaultHoldDurationMs)
        };
        _hideTimer.Tick += (_, _) => BeginFadeOut();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ApplyClickThroughTopmostStyles();
    }

    private void ApplyClickThroughTopmostStyles()
    {
        try
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST);
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }
        catch { }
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

    public void ShowToast(
        string icon,
        string statusLine,
        System.Windows.Media.Color accentColor,
        int durationMs = DefaultHoldDurationMs,
        bool headlessTestMode = false)
    {
        // Increment generation FIRST so any cancelled fade-out Completed callback becomes a guaranteed no-op!
        _toastGeneration++;
        _isFadingOut = false;
        _hideTimer.Stop();

        int clampedDuration = Math.Max(1000, durationMs);
        CurrentHoldDurationMs = clampedDuration;
        _hideTimer.Interval = TimeSpan.FromMilliseconds(clampedDuration);

        // Stop any running animations on the pill before setting fresh content
        _pillBorder.BeginAnimation(OpacityProperty, null);
        _slideTransform.BeginAnimation(TranslateTransform.YProperty, null);
        _pillBorder.Opacity = 1.0;
        _slideTransform.Y = 0.0;

        _iconPath.Data = ResolveVectorIcon(icon);
        _statusText.Text = statusLine;
        _iconCircle.Background = new SolidColorBrush(accentColor);
        _pillBorder.BorderBrush = new SolidColorBrush(
            System.Windows.Media.Color.FromArgb(240, accentColor.R, accentColor.G, accentColor.B));

        if (headlessTestMode)
        {
            _hideTimer.Start();
            return;
        }

        bool wasAlreadyShowing = IsVisible;
        if (!wasAlreadyShowing)
        {
            Opacity = 1.0;
            _pillBorder.Opacity = 0.0;
            Show();
        }

        InvalidateMeasure();
        UpdateLayout();
        PositionBottomCenter();
        ApplyClickThroughTopmostStyles();

        if (!wasAlreadyShowing)
        {
            var fadeIn = new DoubleAnimation(0.0, 1.0, new Duration(TimeSpan.FromMilliseconds(120)))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var slideUp = new DoubleAnimation(10.0, 0.0, new Duration(TimeSpan.FromMilliseconds(140)))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            _pillBorder.BeginAnimation(OpacityProperty, fadeIn);
            _slideTransform.BeginAnimation(TranslateTransform.YProperty, slideUp);
        }
        else
        {
            // Instant visual replacement: snap full opacity immediately + crisp 90ms micro-bounce so every change is unmistakable
            _pillBorder.Opacity = 1.0;
            var popSlide = new DoubleAnimation(5.0, 0.0, new Duration(TimeSpan.FromMilliseconds(95)))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            _slideTransform.BeginAnimation(TranslateTransform.YProperty, popSlide);
        }

        _hideTimer.Start();
    }

    internal void SimulateFadeOutForSelfCheck() => BeginFadeOut();

    private void PositionBottomCenter()
    {
        Rect workArea = SystemParameters.WorkArea;
        double w = ActualWidth > 10 ? ActualWidth : 320;
        double h = ActualHeight > 10 ? ActualHeight : 86;

        Left = workArea.Left + (workArea.Width - w) / 2.0;
        Top = workArea.Bottom - h - 42.0;
    }

    private void BeginFadeOut()
    {
        _hideTimer.Stop();
        int fadeGen = _toastGeneration;
        _isFadingOut = true;

        double startOpacity = _pillBorder.Opacity > 0.05 ? _pillBorder.Opacity : 1.0;
        var fadeOut = new DoubleAnimation(startOpacity, 0.0, new Duration(TimeSpan.FromMilliseconds(220)))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };
        fadeOut.Completed += (_, _) =>
        {
            // Never hide the window if a newer toast replaced this one while fading out!
            if (fadeGen != _toastGeneration || !_isFadingOut || _hideTimer.IsEnabled)
                return;

            _isFadingOut = false;
            Hide();
        };
        _pillBorder.BeginAnimation(OpacityProperty, fadeOut);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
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
        _allowClose = true;
        _toastGeneration++;
        _isFadingOut = false;
        _hideTimer.Stop();
        try { Close(); } catch { }
    }
}
