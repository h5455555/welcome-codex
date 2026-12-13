using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Diagnostics;
partial class Welcome
{
    static string CachePath
    {
        get {
            return PerfData.PathOf("first-frame.bin");
        }
    }
    static string Signature(int w, int h, uint dpi)
    {
        return PerfData.Fingerprint("v2-" + typeof(Welcome).Assembly.ManifestModule.ModuleVersionId, w, h,
                                    dpi, prefs);
    }
    static bool CanCache(int w, int h)
    {
        return w >= 250 && h >= 180 && w <= 8192 && h <= 8192 && (long)w * h <= 9000000;
    }
    static BitmapSource LoadFrame(int w, int h, uint dpi)
    {
        if (!CanCache(w, h))
            return null;
        try
        {
            using (var file = File.OpenRead(CachePath)) using (var reader = new BinaryReader(file))
            {
                int count = 4 * w * h;
                if (file.Length != count + 96 ||
                    System.Text.Encoding.ASCII.GetString(reader.ReadBytes(64)) != Signature(w, h, dpi))
                    return null;
                var digest = reader.ReadBytes(32);
                var pixels = reader.ReadBytes(count);
                using (var hash = SHA256.Create())
                {
                    var actual = hash.ComputeHash(pixels);
                    for (int i = 0; i < 32; i++)
                        if (actual[i] != digest[i])
                            return null;
                }
                var bitmap = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
                bitmap.Freeze();
                return bitmap;
            }
        }
        catch
        {
            return null;
        }
    }
    static void MakeFrame(int w, int h, uint dpi)
    {
        if (!CanCache(w, h))
            return;
        var tmp = CachePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var art = new Welcome(prefs.Theme, true);
            var g = art.root;
            art.Content = null;
            art.Close();
            var size = new Size(w * 96.0 / dpi, h * 96.0 / dpi);
            g.Measure(size);
            g.Arrange(new Rect(size));
            g.UpdateLayout();
            var bmp = new RenderTargetBitmap(w, h, dpi, dpi, PixelFormats.Pbgra32);
            bmp.Render(g);
            byte[] bytes = new byte[4 * w * h];
            bmp.CopyPixels(bytes, w * 4, 0);
            using (var writer = new BinaryWriter(File.Create(tmp))) using (var hash = SHA256.Create())
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes(Signature(w, h, dpi)));
                writer.Write(hash.ComputeHash(bytes));
                writer.Write(bytes);
            }
            if (File.Exists(CachePath))
                File.Replace(tmp, CachePath, null);
            else
                File.Move(tmp, CachePath);
        }
        catch (Exception ex)
        {
            TraceLaunch("cache skip " + ex.GetType().Name);
            try
            {
                File.Delete(tmp);
            }
            catch
            {
            }
        }
    }
    Image still;
    bool cacheUsed;
    void Prepaint()
    {
        int w = parkWidth, h = parkHeight;
        uint dpi = parkDpi;
        var bitmap = LoadFrame(w, h, dpi);
        if (bitmap == null)
            return;
        still = new Image { Source = bitmap, Stretch = Stretch.Fill, SnapsToDevicePixels = true };
        foreach (UIElement child in root.Children)
            child.Visibility = Visibility.Hidden;
        root.Children.Add(still);
        cacheUsed = true;
    }
    void Live()
    {
        if (still == null)
            return;
        root.Children.Remove(still);
        still.Source = null;
        still = null;
        foreach (UIElement child in root.Children)
            child.Visibility = Visibility.Visible;
    }
    int alignPasses;
    void VerifyPosition()
    {
        if (alignPasses >= 2)
            return;
        R actual;
        var handle = new WindowInteropHelper(this).Handle;
        if (!GetWindowRect(handle, out actual))
            return;
        if (actual.x != last.x || actual.y != last.y || actual.r != last.r || actual.b != last.b)
        {
            SetWindowPos(handle, IntPtr.Zero, last.x, last.y, last.r - last.x, last.b - last.y, 0x14);
            GetWindowRect(handle, out actual);
        }
        if (++alignPasses == 2)
            TraceLaunch("aligned edges delta=" + (actual.x - last.x) + "," + (actual.y - last.y) + "," +
                        (actual.r - last.r) + "," + (actual.b - last.b) + " cache=" + cacheUsed +
                        " estimate=" + pacing.Estimate.ToString("F2"));
    }
    static void MetricHint(bool max, int w, int h)
    {
        try
        {
            var a = PerfData.Read("frame-metrics.txt").Split(' ');
            if (a.Length != 8 || a[0] != (max ? "max" : "normal") || int.Parse(a[1]) != w ||
                int.Parse(a[2]) != h || uint.Parse(a[3]) != density)
                return;
            int x = int.Parse(a[4]), y = int.Parse(a[5]), inset = int.Parse(a[6]), pref = int.Parse(a[7]);
            if (!CanCache(x, y) || Math.Abs(x - w) > 64 || Math.Abs(y - h) > 64 || inset < 0 || inset > 5)
                return;
            memory = new R { r = x, b = y };
            priorBorder = inset;
            priorCorner = pref;
        }
        catch
        {
        }
    }
    static int VerifyCache()
    {
        var app = new Application();
        PrimeLayout();
        int w = memory.r - memory.x, h = memory.b - memory.y;
        MakeFrame(w, h, density);
        var img = LoadFrame(w, h, density);
        if (img == null || LoadFrame(w + 1, h, density) != null || LoadFrame(w, h, density + 24) != null)
            return 10;
        var before = prefs.Theme;
        prefs.Theme = (before + 1) % 3;
        if (LoadFrame(w, h, density) != null)
            return 11;
        prefs.Theme = before;
        Console.WriteLine("cache " + w + "x" + h + " checked; size/DPI/theme invalidation OK");
        return 0;
    }
}
