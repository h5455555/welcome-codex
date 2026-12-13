using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Diagnostics;
using System.Collections.Generic;
partial class Welcome : Window
{
    static WelcomeOptions prefs = WelcomeOptions.Load();
    static string dir = AppDomain.CurrentDomain.BaseDirectory;
    static double Ease(double x)
    {
        x = Math.Min(1, Math.Max(0, x));
        return x * x * (3 - 2 * x);
    }
    Grid root = new Grid { ClipToBounds = true };
    StackPanel group = new StackPanel { VerticalAlignment = VerticalAlignment.Center,
                                        HorizontalAlignment = HorizontalAlignment.Center };
    List<TextBlock> letters = new List<TextBlock>();
    Image sky = new Image { Stretch = Stretch.Fill, RenderTransformOrigin = new Point(.5, .5) };
    ScaleTransform scale = new ScaleTransform();
    Viewbox mark = new Viewbox { RenderTransformOrigin = new Point(.5, .5) };
    readonly ScaleTransform markSize = new ScaleTransform();
    readonly TranslateTransform markShift = new TranslateTransform();
    Stopwatch clock = new Stopwatch();
    double unit;

    readonly TranslateTransform lift = new TranslateTransform();
    readonly RadialGradientBrush light = new RadialGradientBrush(
        Color.FromArgb(90, 181, 240, 255), Color.FromArgb(0, 181, 240, 255)) { RadiusX = .37, RadiusY = .55 };
    readonly RadialGradientBrush violet = new RadialGradientBrush(
        Color.FromArgb(98, 218, 159, 255), Color.FromArgb(0, 218, 159, 255)) { RadiusX = .34, RadiusY = .58 };
    Welcome(int style, bool render)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = false;
        ShowActivated = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = render ? 0 : -4000;
        Top = render ? 0 : -4000;
        Width = 800;
        Height = 450;
        unit = 51.75;
        Content = root;
        root.Children.Add(sky);
        sky.Source = new BitmapImage(new Uri(dir + "sky" + style + ".png"));
        sky.RenderTransform = scale;
        if (style == 0)
        {
            root.Children.Add(new Border { Background = light });
            root.Children.Add(new Border { Background = violet });
        }
        Atmosphere();
        AddFocus();
        root.Children.Add(new Viewbox { Child = new Grid { Width = 800, Height = 450, Children = { group } },
                                        Stretch = Stretch.Uniform });
        var tile = Glass();
        var markTransform = new TransformGroup();
        markTransform.Children.Add(markSize);
        markTransform.Children.Add(markShift);
        mark.RenderTransform = markTransform;
        mark.Child = tile;
        mark.Height = unit * 1.68;
        mark.Margin = new Thickness(0, 0, 0, .22 * unit);
        group.Children.Add(mark);
        if (prefs.Signature)
        {
            Script();
        }
        else
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal,
                                       Effect = new DropShadowEffect { BlurRadius = 12, ShadowDepth = 2,
                                                                       Opacity = .14 } };
            group.Children.Add(row);
            var chars = System.Globalization.StringInfo.GetTextElementEnumerator(prefs.Text);
            while (chars.MoveNext())
            {
                string c = chars.GetTextElement();
                var t = new TextBlock {
                    Text = c.ToString(),
                    FontFamily = new FontFamily(new[] { "Segoe Script", "Segoe UI", "Georgia" }[prefs.Font]),
                    FontStyle = prefs.Font == 2 ? FontStyles.Italic : FontStyles.Normal,
                    FontWeight = prefs.Font == 1 ? FontWeights.SemiBold : FontWeights.Normal,
                    FontSize = unit,
                    Foreground = Brushes.White,
                    RenderTransform = new TranslateTransform()
                };
                row.Children.Add(t);
                if (c != " ")
                    letters.Add(t);
                else
                    t.Width = unit * .32;
            }
            row.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (row.DesiredSize.Width > 685)
                row.LayoutTransform =
                    new ScaleTransform(685 / row.DesiredSize.Width, 685 / row.DesiredSize.Width);
        }
        Frame(0);
        KeyDown += (s, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape)
                Close();
        };
        MouseLeftButtonDown += (s, e) => Close();
    }

    void Frame(double t, double timeline = -1)
    {
        double drift = clock.IsRunning ? clock.Elapsed.TotalSeconds : (timeline >= 0 ? timeline : t);
        if (!prefs.Motion)
            drift = 0;
        light.Center = light.GradientOrigin =
            new Point(.22 + .21 * Math.Sin(.46 * drift - .85), .34 + .22 * Math.Cos(.44 * drift));
        violet.Center = violet.GradientOrigin =
            new Point(.83 + .16 * Math.Cos(.48 * drift), .56 + .27 * Math.Sin(.51 * drift + .9));
        Silk(t, drift);
        gleam.X = 205 * Ease((drift - .25) / 4.8);
        lift.Y = -18 * Ease((t - 6.9) / 1.95);
        scale.ScaleX = scale.ScaleY = prefs.Motion ? 1.14 - .135 * Ease(t / 9) : 1.04;
        double arrive = 1 - Math.Pow(1 - Math.Min(1, t / 1.08), 3);
        double exit = Ease((t - 6.65) / 2.05);
        mark.Opacity = .8 + .2 * arrive;
        markSize.ScaleX = markSize.ScaleY =
            .93 + .07 * arrive + (prefs.Motion ? .008 * Math.Sin(drift * 1.75) * arrive : 0) - .04 * exit;
        markShift.Y = unit * (.12 * (1 - arrive) - .12 * exit);
        for (int i = 0; i < letters.Count; i++)
        {
            var c = letters[i];
            double p = Ease((t - .98 - i * 4.0 / Math.Max(1, letters.Count - 1)) / 1.0);
            c.Opacity = p;
            ((TranslateTransform)c.RenderTransform).Y = unit * .24 * (1 - p);
        }
        if (run.Count > 0)
            WriteScript(t);
        group.Opacity = 1 - Ease((t - 7.04) / 1.72);
        FocusFrame(t);
    }
    [STAThread]
    static void Main(string[] args)
    {
        if (Array.IndexOf(args, "/letters") >= 0)
        {
            CheckLetters();
            return;
        }
        if (Array.IndexOf(args, "/cache") >= 0)
        {
            Environment.Exit(VerifyCache());
            return;
        }
        if (Array.IndexOf(args, "/pid") >= 0 && (!WelcomeOptions.PluginOn() || !prefs.Enabled))
            return;
        if (Array.IndexOf(args, "/pace") >= 0)
        {
            CheckPace();
            return;
        }
        if (Array.IndexOf(args, "/render") >= 0)
        {
            foreach (double moment in new[] { 0.0, 2.9, 5.07, 6.4, 7.7 })
            {
                int i = 0;
                var w = new Welcome(i, true);
                w.MockFocus();
                w.Theme(IntPtr.Zero);
                w.Frame(moment);
                var g = w.root;
                g.Measure(new Size(800, 450));
                g.Arrange(new Rect(0, 0, 800, 450));
                g.UpdateLayout();
                var bmp = new RenderTargetBitmap(800, 450, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(g);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bmp));
                using (var file = File.Create(
                           dir + "smooth-v2-" +
                           moment.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ".png"))
                    png.Save(file);
            }
            return;
        }
        int style = Array.IndexOf(args, "/night") >= 0 ? 1 : Array.IndexOf(args, "/dusk") >= 0 ? 2 : 0;
        if (Array.IndexOf(args, "/audit") >= 0)
        {
            CheckFrames();
            Audit();
            return;
        }
        if (Array.IndexOf(args, "/corners") >= 0)
        {
            try
            {
                Corners();
            }
            catch (Exception ex)
            {
                File.WriteAllText(dir + "corner-error.log", ex.ToString());
                Environment.Exit(5);
            }
            return;
        }
        Watch(Array.IndexOf(args, "/test") >= 0);
    }
}
