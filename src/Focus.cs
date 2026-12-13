using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using Drawing = System.Drawing;
partial class Welcome
{
    readonly Image haze = new Image { Stretch = Stretch.Fill, Opacity = 0, IsHitTestVisible = false };
    readonly Grid focus = new Grid { Opacity = 0, IsHitTestVisible = false };
    bool requested, simulated;
    IntPtr focusOwner;
    int focusW, focusH;
    volatile BitmapSource pending;
    void AddFocus()
    {
        if (!prefs.Motion)
            return;
        root.Children.Insert(root.Children.IndexOf(wash), haze);
        root.Children.Add(focus);
    }
    void MockFocus()
    {
        if (!prefs.Motion)
            return;
        simulated = true;
        focus.Background = Brushes.White;
        focus.Children.Add(new TextBlock { Text = "Codex", FontSize = 27, Foreground = Brushes.Black,
                                           HorizontalAlignment = HorizontalAlignment.Center,
                                           VerticalAlignment = VerticalAlignment.Center,
                                           Effect = new BlurEffect { Radius = 13 } });
    }
    // Average a small grid twice along each axis; never apply a full-window blur per tick.
    static BitmapSource Diffuse(byte[] pixels, int w, int h, int r)
    {
        var scratch = new byte[pixels.Length];
        for (int k = 0; k < 4; k++)
        {
            bool horiz = k % 2 == 0;
            int stride = horiz ? 4 : w * 4;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int center = (y * w + x) * 4;
                    int left = Math.Min(r, horiz ? x : y), right = Math.Min(r, horiz ? w - x - 1 : h - y - 1);
                    for (int c = 0; c < 3; c++)
                    {
                        int sum = 0;
                        for (int j = -left; j <= right; j++)
                            sum += pixels[center + j * stride + c];
                        scratch[center + c] = (byte)(sum / (left + right + 1));
                    }
                }
            var tmp = pixels;
            pixels = scratch;
            scratch = tmp;
        }
        var img = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, pixels, w * 4);
        img.Freeze();
        return img;
    }
    void FocusFrame(double phase)
    {
        if (!prefs.Motion)
        {
            Opacity = 1 - Ease((phase - 6.9) / 2.1);
            return;
        }
        if (phase > 5.8 && haze.Source == null)
        {
            var source = (BitmapSource)sky.Source;
            var mini = new TransformedBitmap(
                source, new ScaleTransform(80.0 / source.PixelWidth, 45.0 / source.PixelHeight));
            var rgb = new FormatConvertedBitmap(mini, PixelFormats.Bgr32, null, 0);
            var data = new byte[rgb.PixelWidth * rgb.PixelHeight * 4];
            rgb.CopyPixels(data, rgb.PixelWidth * 4, 0);
            haze.Source = Diffuse(data, rgb.PixelWidth, rgb.PixelHeight, 3);
        }
        haze.Opacity = .93 * Ease((phase - 5.93) / 1.42);
        bool has = simulated || focus.Background != null;
        focus.Opacity = has ? Ease((phase - 6.85) / 1.34) : 0;
        Opacity = 1 - Ease(has ? (phase - 7.55) / 1.45 : (phase - 6.9) / 2.1);
    }
    [DllImport("user32.dll")]
    static extern bool PrintWindow(IntPtr hwnd, IntPtr dc, uint flags);
    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr hwnd, out R rect);
    bool Usable(IntPtr h)
    {
        return !done && !paused && target == h && IsWindowVisible(h) && !IsIconic(h) &&
               GetForegroundWindow() == h && (test || Expected(h)) && Match(h);
    }
    // One transient client-only frame, after readiness. Never read the desktop or persist any pixels.
    BitmapSource SampleClient(IntPtr h, int width, int height)
    {
        R area;
        if (!Usable(h) || !GetClientRect(h, out area) || !CanCache(area.r, area.b) ||
            Math.Abs(area.r - width) > 48 || Math.Abs(area.b - height) > 48)
            return null;
        int w = Math.Max(48, Math.Min(276, width / 7)),
            hh = Math.Max(32, (int)Math.Round(w * height / (double)width));
        byte[] data = new byte[w * hh * 4];
        var fmt = Drawing.Imaging.PixelFormat.Format32bppRgb;
        using (var frame = new Drawing.Bitmap(area.r, area.b, fmt)) using (var small =
                                                                               new Drawing.Bitmap(w, hh, fmt))
        {
            using (var graphics = Drawing.Graphics.FromImage(frame))
            {
                IntPtr dc = graphics.GetHdc();
                try
                {
                    if (!Usable(h) || !PrintWindow(h, dc, 3))
                        return null;
                }
                finally
                {
                    graphics.ReleaseHdc(dc);
                }
            }
            if (!Usable(h))
                return null;
            using (var g = Drawing.Graphics.FromImage(small))
            {
                g.InterpolationMode = Drawing.Drawing2D.InterpolationMode.Bilinear;
                g.DrawImage(frame, new Drawing.Rectangle(0, 0, w, hh),
                            new Drawing.Rectangle(1, 1, area.r - 2, area.b - 2), Drawing.GraphicsUnit.Pixel);
            }
            var locked = small.LockBits(new Drawing.Rectangle(0, 0, w, hh),
                                        Drawing.Imaging.ImageLockMode.ReadOnly, fmt);
            try
            {
                Marshal.Copy(locked.Scan0, data, 0, data.Length);
            }
            finally
            {
                small.UnlockBits(locked);
            }
        }
        int low = 255, high = 0, black = 0;
        for (int i = 0; i < data.Length; i += 4)
        {
            int v = (data[i] + data[i + 1] + data[i + 2]) / 3;
            low = Math.Min(low, v);
            high = Math.Max(high, v);
            if (v < 3)
                black++;
        }
        if (high - low < 16 || black > w * hh * .85)
            return null;
        return Diffuse(data, w, hh, 1);
    }
    void PrepareFocus(double t)
    {
        if (!prefs.Motion || !ready || done)
            return;
        int width = last.r - last.x, height = last.b - last.y;
        if (!requested && t >= 5.15 && t < 6.9)
        {
            requested = true;
            focusOwner = target;
            focusW = width;
            focusH = height;
            var h = target;
            ThreadPool.QueueUserWorkItem(delegate {
                try
                {
                    pending = SampleClient(h, width, height);
                }
                catch
                {
                    pending = null;
                }
            });
        }
        if (!requested)
            return;
        if (target != focusOwner || width != focusW || height != focusH || paused)
        {
            pending = null;
            focus.Background = null;
            focusOwner = IntPtr.Zero;
        }
        else if (pending != null)
        {
            if (t < 6.92)
            {
                focus.Background = new ImageBrush(pending) { Stretch = Stretch.Fill };
                TraceLaunch("focus ready");
            }
            pending = null;
        }
    }
}
