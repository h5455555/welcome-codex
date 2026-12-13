using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Welcome
{
    static void SaveArt(FrameworkElement node, int w, int h, string file)
    {
        node.Measure(new Size(w, h));
        node.Arrange(new Rect(0, 0, w, h));
        node.UpdateLayout();
        var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(node);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using (var output = File.Create(file)) png.Save(output);
    }
    public static void PublishAssets()
    {
        // Deterministic default artwork. Never use a user's greeting or window contents.
        prefs = new WelcomeOptions();
        var app = new Welcome(0, true);
        app.Frame(5.8);
        SaveArt(app.root, 800, 450, "welcome.png");
        var icon = new Viewbox { Child = app.Glass(), Margin = new Thickness(11) };
        SaveArt(new Grid { Children = { icon } }, 192, 192, "icon.png");
    }
}
class Assets
{
    [STAThread]
    public static void Main()
    {
        Welcome.PublishAssets();
    }
}
