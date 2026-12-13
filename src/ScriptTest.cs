using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
partial class Welcome
{
    static void CheckLetters()
    {
        try
        {
            if (alphabet.Count != 52)
                throw new Exception("alphabet");
            int n = 0;
            foreach (var text in new[] { "Welcome to Codex", "Hello World", "Good morning, Alex!",
                                         "你好 Codex 2026", "abcdefghijklmnopqrstuvwxyz",
                                         "ABCDEFGHIJKLMNOPQRSTUVWXYZ", "Stay curious", "Make it happen",
                                         "HELLO WORLD", "你好世界", "W", "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW",
                                         "quick brown fox", "jump over lazy dogs",
                                         "Create something beautiful" })
            {
                prefs = new WelcomeOptions { Text = text, Theme = n < 3 ? n : 0, Motion = n != 10 };
                var art = new Welcome(prefs.Theme, true);
                art.MockFocus();
                foreach (var seg in art.run)
                    if (seg.pen != null && seg.pen.exit <= 0)
                        throw new Exception(text + " exit");
                for (int i = 0; i <= 90; i++)
                    art.Frame(i * .1);
                if (art.Opacity != 0)
                    throw new Exception("end");
                art.Frame(0);
                if (art.Opacity != 1 || art.pointLight.Opacity != 0)
                    throw new Exception("start");
                foreach (var seg in art.run)
                    if (seg.pen != null && seg.pen.shape.Data != null)
                        throw new Exception("seek");
                art.Frame(5.8);
                var g = art.root;
                g.Measure(new Size(800, 450));
                g.Arrange(new Rect(0, 0, 800, 450));
                g.UpdateLayout();
                if (art.group.ActualWidth > 695)
                    throw new Exception("width " + text);
                var bmp = new RenderTargetBitmap(800, 450, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(g);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bmp));
                using (var file = File.Create(dir + "letters-" + n + ".png")) png.Save(file);
                art.Close();
                n++;
            }
            File.WriteAllText(dir + "letters-report.txt", n + " cases passed");
        }
        catch (Exception ex)
        {
            File.WriteAllText(dir + "letters-report.txt", ex.ToString());
            Environment.Exit(15);
        }
    }
}
