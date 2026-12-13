using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
partial class Welcome
{
    [STAThread]
    public static void PreviewMain()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool sample = args.Length > 1 && args[1] == "sample";
        if (sample)
            prefs.Text = "Stay curious";
        var w = new Welcome(prefs.Theme, true);
        w.MockFocus();
        var g = w.root;
        var p = new Pacing();
        w.wash.Background = Brushes.White;
        using (var f = new StreamWriter(sample ? "SignaturePreview.html" : "WelcomePreview.html"))
        {
            f.Write(File.ReadAllText("PreviewHead.txt")
                        .Replace("Welcome to Codex", sample ? "Stay curious" : "Welcome to Codex"));
            for (int i = 0; i <= 216; i++)
            {
                double t = i / 24.0;
                var phase = p.Step(t, t >= Pacing.PreviewReady);
                if (t > Pacing.PreviewReady + Pacing.Tail + 1.0 / 24)
                    break;
                w.Frame(phase, t);
                g.Measure(new Size(800, 450));
                g.Arrange(new Rect(0, 0, 800, 450));
                g.UpdateLayout();
                var bmp = new RenderTargetBitmap(800, 450, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(g);
                var jpg = new JpegBitmapEncoder { QualityLevel = 88 };
                jpg.Frames.Add(BitmapFrame.Create(bmp));
                using (var m = new MemoryStream())
                {
                    jpg.Save(m);
                    f.WriteLine("[" +
                                w.Opacity.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) +
                                ",'" + Convert.ToBase64String(m.ToArray()) + "'],");
                }
            }
            f.Write(File.ReadAllText("PreviewTail.txt"));
        }
    }
}
class ExportSilk
{
    [STAThread]
    public static void Main()
    {
        Welcome.PreviewMain();
    }
}
