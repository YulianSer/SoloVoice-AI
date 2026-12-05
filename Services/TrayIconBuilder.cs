using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SoloVoice.Services;

public static class TrayIconBuilder
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon CreateTrayIcon(bool active)
    {
        using var bmp = RenderLogoBitmap(64, active);
        IntPtr hIcon = bmp.GetHicon();
        using var temp = Icon.FromHandle(hIcon);
        var cloned = (Icon)temp.Clone();
        DestroyIcon(hIcon);
        return cloned;
    }

    public static ImageSource CreateWindowIcon()
    {
        using var bmp = RenderLogoBitmap(128, true);
        IntPtr hBitmap = bmp.GetHbitmap();
        try
        {
            var src = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        finally
        {
            DeleteObject(hBitmap);
        }
    }

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private static Bitmap RenderLogoBitmap(int size, bool active)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(System.Drawing.Color.Transparent);

        float pad = size * 0.06f;
        float rectSize = size - pad * 2f;
        using var path = RoundedRect(pad, pad, rectSize, rectSize, size * 0.26f);

        var c1 = active ? System.Drawing.Color.FromArgb(255, 16, 185, 129) : System.Drawing.Color.FromArgb(255, 71, 85, 105);
        var c2 = active ? System.Drawing.Color.FromArgb(255, 79, 70, 229) : System.Drawing.Color.FromArgb(255, 30, 41, 59);

        using (var bg = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(0, 0, size, size), c1, c2, 45f))
        {
            g.FillPath(bg, path);
        }

        // Draw stylized microphone capsule + shield arc in crisp white
        float cx = size * 0.5f;
        float capW = size * 0.24f;
        float capH = size * 0.36f;
        float capX = cx - capW * 0.5f;
        float capY = size * 0.20f;

        using var whiteBrush = new SolidBrush(System.Drawing.Color.White);
        using var whitePen = new System.Drawing.Pen(System.Drawing.Color.White, Math.Max(2f, size * 0.075f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        using (var micPath = RoundedRect(capX, capY, capW, capH, capW * 0.5f))
        {
            g.FillPath(whiteBrush, micPath);
        }

        float arcW = size * 0.42f;
        float arcH = size * 0.36f;
        g.DrawArc(whitePen, cx - arcW * 0.5f, size * 0.32f, arcW, arcH, 0f, 180f);
        g.DrawLine(whitePen, cx, size * 0.68f, cx, size * 0.80f);
        g.DrawLine(whitePen, cx - size * 0.13f, size * 0.80f, cx + size * 0.13f, size * 0.80f);

        return bmp;
    }

    private static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
    {
        float d = r * 2f;
        var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
