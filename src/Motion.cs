using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Runtime.InteropServices;
using Microsoft.Win32;
partial class Welcome
{
    readonly Ellipse pointLight = new Ellipse { Width = 30, Height = 30, IsHitTestVisible = false };
    readonly Border wash = new Border { Opacity = 0, IsHitTestVisible = false };
    readonly Path[] folds = new Path[2];
    readonly TranslateTransform[] offsets = { new TranslateTransform(), new TranslateTransform() };
    void Atmosphere()
    {
        for (int k = 0; k < 2; k++)
        {
            var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            Color tone = k == 0 ? Color.FromRgb(163, 231, 255) : Color.FromRgb(243, 193, 255);
            foreach (double q in new[] { 0, .28, .43, .51, .60, .8, 1 })
            {
                tone.A = (byte)((k == 0 ? 39 : 31) * Math.Exp(-Math.Pow((q - .51) / .17, 2)));
                b.GradientStops.Add(new GradientStop(tone, q));
            }
            var layer = new Canvas { Width = 1000, Height = 600, ClipToBounds = true };
            var ribbon = new Path {
                Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 21 },
                CacheMode = new BitmapCache(.8), Fill = b, RenderTransform = offsets[k],
                Data = Geometry.Parse(
                    k == 0 ? "M-450 200 C 60 860 520 -80 1450 260 L1450 380 C580 40 50 990 -450 320Z"
                           : "M-450 140 C100 -220 490 740 1450 50 L1450 220 C540 845 100 -55 -450 290Z")
            };
            folds[k] = ribbon;
            layer.Children.Add(ribbon);
            root.Children.Add(new Viewbox { Stretch = Stretch.Fill, Child = layer });
        }
        root.Children.Add(wash);
    }
    void AttachNib(Canvas canvas)
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(255, 255, 255, 255), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(240, 255, 254, 239), .16));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(110, 208, 244, 255), .34));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 210, 233, 255), 1));
        pointLight.Fill = brush;
        canvas.Children.Add(pointLight);
    }
    void MoveNib(Ink pen, double p)
    {
        Canvas.SetLeft(pointLight, pen.tip.X - 15);
        Canvas.SetTop(pointLight, pen.tip.Y - 15);
        pointLight.Opacity = .85 * Ease(p / .11) * Ease((1 - p) / .12);
    }
    void Silk(double t, double drift)
    {
        offsets[0].X = 155 * Math.Sin(.37 * drift - .6);
        offsets[0].Y = 36 * Math.Cos(.48 * drift);
        offsets[1].X = 110 * Math.Cos(.42 * drift + .5);
        offsets[1].Y = 48 * Math.Sin(.34 * drift);
        pointLight.Opacity = 0;
        wash.Opacity = .55 * Ease((t - 6.58) / 1.72);
    }
    void Theme(IntPtr h)
    {
        int dark;
        if (ReadAttr(h, 20, out dark, 4) != 0)
        {
            dark = 0;
            try
            {
                if ((int)Registry.GetValue(
                        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                        "AppsUseLightTheme", 1) == 0)
                    dark = 1;
            }
            catch
            {
            }
        }
        wash.Background =
            new SolidColorBrush(dark != 0 ? Color.FromRgb(25, 25, 25) : Color.FromRgb(250, 250, 250));
    }
    // Display time advances monotonically even while the UI is loading.
    class Pacing
    {
        public const double Tail = 1.72, PreviewReady = 6.0;
        double at = -1, from, velocity, run;
        public readonly double Estimate = PerfData.Typical(PerfData.Samples());
        double Pending(double t)
        {
            if (t <= 1)
                return t;
            double u = (t - 1) / (Estimate - 1);
            if (u <= 1)
                return 1 + 4.30 * (u + .20 * u * (1 - u));
            return 5.30 + .50 * (1 - Math.Exp(-(t - Estimate) / 2.5));
        }
        public double Step(double t, bool ready, double age = 0)
        {
            if (at < 0)
            {
                if (!ready && t < 22)
                    return Pending(t);
                at = t;
                from = Pending(t);
                run = Math.Max(.86, Tail - Math.Max(0, age));
                // Match the pen velocity at the join, then finish through the normal fade.
                velocity = (Pending(t + .01) - from) * 100 * run / (9 - from);
            }
            double u = Math.Max(0, (t - at) / run);
            if (u >= 1)
                return 9;
            return from + (9 - from) * u * (velocity + (1 - velocity) * u * (2 - u));
        }
        public double Phase(double t, bool ready, int speed, double age = 0)
        {
            if (speed == 0)
                return Step(t, ready, age);
            double rate = 9.0 / (speed == 1 ? 6 : 12);
            if (t * rate < 6.75)
                return t * rate;
            if (at < 0)
            {
                if (!ready && t < 22)
                    return 6.75;
                at = t;
            }
            return 6.75 + (t - at) * rate;
        }
    }
    readonly Pacing pacing = new Pacing();
    static void CheckPace()
    {
        if (PerfData.Typical(new System.Collections.Generic.List<double> { 8, 9, 8, 20, 7 }) != 8)
            throw new Exception("median");
        int count = 0;
        foreach (double load in new[] { .5, 4, 6, 8, 10.921, 12, 18, 50 })
            foreach (int fps in new[] { 15, 30 })
                foreach (double lag in new[] { 0, .14, .44, .78 })
                {
                    var p = new Pacing();
                    double prev = 0, t = 0;
                    for (; t < 27; t += 1.0 / fps)
                    {
                        bool isReady = t >= load + lag;
                        double f = p.Step(t, isReady, isReady ? t - load : 0);
                        if (f < prev || f > 9)
                            throw new Exception("Invalid phase");
                        prev = f;
                        if (f >= 9)
                            break;
                    }
                    double tail = t - Math.Min(load, 22);
                    if (tail < 1.5 || tail > 2)
                        throw new Exception("Timing outside limits: " + tail);
                    if (load == 10.921)
                        Console.WriteLine("replay fps=" + fps + " lag=" + lag +
                                          " tail=" + tail.ToString("F3"));
                    count++;
                }
        foreach (int mode in new[] { 1, 2 })
        {
            var p = new Pacing();
            double t = 0;
            while (t < 18 && p.Phase(t, true, mode) < 9)
                t += .01;
            if (Math.Abs(t - (mode == 1 ? 6 : 12)) > .04)
                throw new Exception("Fixed speed");
        }
        Console.WriteLine(count + " adaptive cases + both fixed duration modes passed");
    }
}
