using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Path = System.Windows.Shapes.Path;
partial class Welcome
{
    static Color Tint(string s)
    {
        return (Color)ColorConverter.ConvertFromString("#" + s);
    }
    static LinearGradientBrush Gradient(double angle, params string[] stops)
    {
        var b = new LinearGradientBrush {
            StartPoint = new Point(.5 - .5 * Math.Cos(angle), .5 - .5 * Math.Sin(angle)),
            EndPoint = new Point(.5 + .5 * Math.Cos(angle), .5 + .5 * Math.Sin(angle))
        };
        for (int i = 0; i < stops.Length; i++)
            b.GradientStops.Add(new GradientStop(Tint(stops[i]), i / (stops.Length - 1.0)));
        b.Freeze();
        return b;
    }
    static Path Lens(string path, Brush fill)
    {
        return new Path { Data = Geometry.Parse(path), Fill = fill };
    }
    readonly TranslateTransform gleam = new TranslateTransform();
    Grid Glass()
    {
        var badge = new Grid { Width = 100, Height = 100 };
        var tile =
            new Grid { CacheMode = new BitmapCache(2.6),
                       Effect = new DropShadowEffect { BlurRadius = 10, ShadowDepth = 4, Direction = 270,
                                                       Color = Tint("142069"), Opacity = .34 } };
        badge.Children.Add(tile);
        var ice = new Grid { Clip = new RectangleGeometry(new Rect(0, 0, 100, 100), 25, 25),
                             Background = new ImageBrush(
                                 sky.Source) { Viewbox = new Rect(.18, .15, .69, .68), Stretch = Stretch.Fill,
                                               RelativeTransform = new ScaleTransform(-1, -1, .5, .5) } };
        tile.Children.Add(ice);
        ice.Children.Add(new Border { Background = Gradient(1.17, "FDFFFFFF", "DBF1FAFF", "93E5E3FF",
                                                            "CEF4FFFF", "F9FFFFFF") });
        ice.Children.Add(Lens("M-6 71 Q32 76 64 34 Q92 -2 111 9 L103 103 L-3 103Z",
                              Gradient(.9, "02FFFFFF", "81B7CCFF", "9AE2DDFF", "EAFFFFFF")));
        ice.Children.Add(Lens("M0 83 Q8 96 31 94 Q89 93 99 46 L101 100 L0 100Z",
                              Gradient(1.2, "00A9DAFF", "82B3E6FF", "FFFFFFFF")));
        ice.Children.Add(
            Lens("M0 63 C12 16 53 29 100 9 L100 0 L0 0Z", Gradient(1.7, "FFFFFFFF", "48FFFFFF", "00FFFFFF")));
        ice.Children.Add(
            new Border { CornerRadius = new CornerRadius(25),
                         BorderBrush = Gradient(.85, "FFFFFFFF", "BFFFFFFF", "D398BFFF", "FFFFFFFF"),
                         BorderThickness = new Thickness(2.1) });
        ice.Children.Add(new Border { Margin = new Thickness(3), CornerRadius = new CornerRadius(22),
                                      BorderBrush = Gradient(1.67, "B2FFFFFF", "15FFFFFF", "7FFFFFFF"),
                                      BorderThickness = new Thickness(.95) });
        const string shape = "M24 44 C19 30 32 20 43 23 C52 11 73 20 73 34 C88 39 87 60 76 65 C75 81 56 87 " +
                             "46 78 C32 83 19 70 23 59 C16 55 17 47 24 44Z";
        var core = Lens(shape, Gradient(1.23, "8BCBFF", "AC9BFF", "5369FB", "3635DA", "74BEFF"));
        core.Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 2, Opacity = .37, Direction = 278,
                                             Color = Tint("2A2B91") };
        ice.Children.Add(core);
        var inner = new Grid { Clip = Geometry.Parse(shape) };
        inner.Children.Add(Lens("M10 50 C40 22 61 65 86 31 L80 6 L20 8Z",
                                Gradient(1.5, "BCFFFFFF", "15FFFFFF", "49FFF8FF")));
        inner.Children.Add(Lens("M21 73 C47 70 56 57 87 57 C68 54 50 87 33 84Z",
                                Gradient(.3, "005184FF", "834386FF", "88BAF6FF")));
        inner.Children.Add(new Path { Data = Geometry.Parse(shape),
                                      Stroke = Gradient(1.75, "FFFFFFFF", "45EAFFFF", "00455DDE", "7DACECFF"),
                                      StrokeThickness = 2.2 });
        ice.Children.Add(inner);
        ice.Children.Add(
            new Path { Data = Geometry.Parse("M37 40 L44 51 37 62 M54 61 L65 61"), Stroke = Brushes.White,
                       StrokeThickness = 5.4, StrokeLineJoin = PenLineJoin.Round,
                       StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                       Effect = new DropShadowEffect { BlurRadius = 2.2, ShadowDepth = 1,
                                                       Color = Tint("304CCA"), Opacity = .72 } });
        if (prefs.Motion)
        {
            var layer = new Grid { Clip = ice.Clip };
            var beam = Lens("M-55 0 L-9 0 L-60 100 L-106 100Z",
                            Gradient(.45, "00FFFFFF", "00FFFFFF", "4AFFFFFF", "09FFFFFF", "00FFFFFF"));
            beam.RenderTransform = gleam;
            layer.Children.Add(beam);
            badge.Children.Add(layer);
        }
        return badge;
    }
}
