using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;
partial class Welcome
{
    public const double PreviewDuration = Pacing.PreviewReady + Pacing.Tail;
    public static Func<double, bool> AnimateIn(Border stage, WelcomeOptions o)
    {
        prefs = o;
        var art = new Welcome(o.Theme, true);
        var frame = art.root;
        art.Content = null;
        art.Close();
        art.wash.Background = Brushes.White;
        art.MockFocus();
        var g = new Grid { Width = 800, Height = 450 };
        g.Children.Add(new TextBlock { Text = "Codex", FontSize = 27, Foreground = Brushes.Black,
                                       HorizontalAlignment = HorizontalAlignment.Center,
                                       VerticalAlignment = VerticalAlignment.Center });
        g.Children.Add(frame);
        stage.Child = new Viewbox { Stretch = Stretch.UniformToFill, Child = g };
        var pacing = new Pacing();
        pacing.Phase(o.Speed == 0 ? Pacing.PreviewReady : (o.Speed == 1 ? 4.5 : 9), true, o.Speed);
        var intro = new Pacing();
        return delegate(double seconds)
        {
            double t = seconds < 0 ? 6.14
                                   : (seconds < (o.Speed == 0 ? Pacing.PreviewReady : .5)
                                          ? intro.Phase(seconds, false, o.Speed)
                                          : pacing.Phase(seconds, true, o.Speed));
            art.Frame(t, seconds);
            frame.Opacity = art.Opacity;
            return t < 9;
        };
    }
    public static IntPtr Host()
    {
        IntPtr h = IntPtr.Zero;
        while ((h = FindWindowEx(IntPtr.Zero, h, "Chrome_WidgetWin_1", null)) != IntPtr.Zero)
            if (IsWindowVisible(h) && !IsIconic(h) && Match(h))
                return h;
        return IntPtr.Zero;
    }
}
class PanelApp
{
    static Window win;
    static T Get<T>(string id)
        where T : class
    {
        return (T)win.FindName(id);
    }
    static DispatcherTimer ticker = new DispatcherTimer();
    static DispatcherTimer debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
    static Func<double, bool> draw;
    static Stopwatch elapsed = new Stopwatch();
    static bool editing, seeking, finished, previewing;
    static double position, duration;
    static void Seek(double t)
    {
        position = Math.Max(0, Math.Min(duration, t));
        seeking = true;
        Get<Slider>("Timeline").Value = position;
        Get<TextBlock>("Counter").Text = position.ToString("F1") + " / " + duration.ToString("F1") + " s";
        seeking = false;
        finished = !draw(position) || position >= duration;
        if (finished)
        {
            ticker.Stop();
            Get<Button>("Play").Content = "重新播放";
        }
    }
    static void Pause()
    {
        ticker.Stop();
        elapsed.Reset();
        Get<Button>("Play").Content = finished ? "重新播放" : "继续预览";
    }
    static void Toggle()
    {
        if (ticker.IsEnabled)
        {
            Pause();
            return;
        }
        if (!previewing || finished)
        {
            Refresh(true);
            return;
        }
        offset = position;
        elapsed.Restart();
        ticker.Start();
        Get<Button>("Play").Content = "暂停预览";
    }
    static double offset;
    static WelcomeOptions Read()
    {
        var o = new WelcomeOptions();
        o.Enabled = Get<CheckBox>("EnabledBox").IsChecked == true;
        o.Text = Get<TextBox>("Greeting").Text.Trim();
        if (o.Text.Length == 0)
            o.Text = "Welcome to Codex";
        o.Glow = Get<CheckBox>("GlowBox").IsChecked == true;
        o.Motion = Get<CheckBox>("MotionBox").IsChecked == true;
        o.Theme = Get<ComboBox>("ThemeBox").SelectedIndex;
        o.Font = Get<ComboBox>("FontBox").SelectedIndex;
        o.Speed = Get<ComboBox>("SpeedBox").SelectedIndex;
        o.Power = Get<ComboBox>("PowerBox").SelectedIndex;
        return o;
    }
    static void Fill(WelcomeOptions o)
    {
        editing = true;
        Get<TextBox>("Greeting").Text = o.Text;
        Get<CheckBox>("EnabledBox").IsChecked = o.Enabled;
        Get<CheckBox>("GlowBox").IsChecked = o.Glow;
        Get<CheckBox>("MotionBox").IsChecked = o.Motion;
        Get<ComboBox>("ThemeBox").SelectedIndex = o.Theme;
        Get<ComboBox>("FontBox").SelectedIndex = o.Font;
        Get<ComboBox>("SpeedBox").SelectedIndex = o.Speed;
        Get<ComboBox>("PowerBox").SelectedIndex = o.Power;
        editing = false;
    }
    static void Refresh(bool play)
    {
        debounce.Stop();
        ticker.Stop();
        var o = Read();
        Get<CheckBox>("GlowBox").IsEnabled = o.Signature;
        Get<TextBlock>("Hint").Text = o.Signature
                                          ? "英文字母连写，空格处提笔。中文、数字和标点逐字浮现。"
                                          : "文字逐字浮现。选择手写签名并输入英文，即可使用连写和笔尖微光。";
        var stage = Get<Border>("Stage");
        draw = Welcome.AnimateIn(stage, o);
        duration = o.Speed == 1 ? 6 : o.Speed == 2 ? 12 : Welcome.PreviewDuration;
        seeking = true;
        Get<Slider>("Timeline").Maximum = duration;
        Get<Slider>("Timeline").Value = 0;
        seeking = false;
        previewing = play;
        finished = false;
        position = offset = 0;
        if (play)
            Seek(0);
        else
        {
            draw(-1);
            Get<TextBlock>("Counter").Text = "0.0 / " + duration.ToString("F1") + " s";
        }
        Get<Button>("Play").Content = play ? "暂停预览" : "预览动画";
        if (play)
        {
            ticker.Interval = TimeSpan.FromMilliseconds(o.Power == 1 ? 67 : 33);
            elapsed.Restart();
            ticker.Start();
        }
    }
    static void Changed(object s, EventArgs e)
    {
        if (!editing)
        {
            debounce.Stop();
            debounce.Start();
        }
    }
    [STAThread]
    static void Main(string[] args)
    {
        bool check = Array.IndexOf(args, "/check") >= 0;
        bool first;
        using (var mutex = new System.Threading.Mutex(true, @"Local\WelcomeCodexPanelV1", out first))
        {
            if (!first)
                return;
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            var dir = WelcomeOptions.Folder;
            win = (Window)XamlReader.Parse(File.ReadAllText(Path.Combine(dir, "WelcomePanel.xaml")));
            app.MainWindow = win;
            win.MaxHeight = SystemParameters.WorkArea.Height - 22;
            var stage = Get<Border>("Stage");
            stage.SizeChanged += (s, e) => stage.Clip =
                new RectangleGeometry(new Rect(stage.RenderSize), 12, 12);
            Fill(WelcomeOptions.Load());
            var checkResult = PerfData.Read("compatibility.txt").Split('|');
            var samples = PerfData.Samples();
            string status = checkResult.Length != 2
                                ? "等待检测 Codex 窗口"
                                : ("Codex " + checkResult[0] +
                                   (checkResult[1] == "ok" ? " · 兼容性检查通过" : " · 兼容性需复查"));
            Get<TextBlock>("Status").Text = status;
            Get<TextBlock>("Learned").Text = samples.Count == 0
                                                 ? "自适应节奏 · 等待首次有效启动"
                                                 : ("自适应节奏 · 近 " + samples.Count + " 次加载中位数 " +
                                                    PerfData.Typical(samples).ToString("F1") + " 秒");
            Get<Button>("Rollback").IsEnabled = File.Exists(Path.Combine(dir, "previous", "sha256.txt"));
            Get<Button>("Rollback").Click += (s, e) =>
            {
                if (MessageBox.Show(
                        win,
                        "恢复上次更新前的版本？已保存的个人设置和窗口状态会保留，当前未保存的修改会丢失。",
                        "回滚启动动画", MessageBoxButton.YesNo, MessageBoxImage.Question,
                        MessageBoxResult.No) != MessageBoxResult.Yes)
                    return;
                try
                {
                    Process.Start(Path.Combine(dir, "RestoreWelcome.exe"), "/panel");
                    win.Close();
                }
                catch (Exception ex)
                {
                    Get<TextBlock>("Hint").Text = ex.Message;
                }
            };
            ticker.Tick += (s, e) => Seek(offset + elapsed.Elapsed.TotalSeconds);
            Get<Slider>("Timeline").ValueChanged += (s, e) =>
            {
                if (seeking || draw == null)
                    return;
                previewing = true;
                Seek(e.NewValue);
                Pause();
                ticker.Interval = TimeSpan.FromMilliseconds(Read().Power == 1 ? 67 : 33);
            };
            win.Deactivated += (s, e) =>
            {
                if (ticker.IsEnabled)
                    Pause();
            };
            win.Loaded += (s, e) =>
            {
                if (!Read().Motion)
                    return;
                var contents = (FrameworkElement)win.Content;
                var shift = new TranslateTransform();
                contents.RenderTransform = shift;
                var enter =
                    new System.Windows.Media.Animation.DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(245)) {
                        EasingFunction =
                            new System.Windows.Media.Animation.CubicEase {
                                EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut
                            }
                    };
                shift.BeginAnimation(TranslateTransform.YProperty, enter);
                contents.BeginAnimation(UIElement.OpacityProperty,
                                        new System.Windows.Media.Animation.DoubleAnimation(
                                            .55, 1, TimeSpan.FromMilliseconds(150)));
            };
            debounce.Tick += (s, e) => Refresh(ticker.IsEnabled);
            Get<Button>("Play").Click += (s, e) => Toggle();
            Get<Button>("Reset").Click += (s, e) =>
            {
                Fill(new WelcomeOptions());
                Refresh(false);
                Get<TextBlock>("Hint").Text = "已恢复默认值，点击保存设置后生效。";
            };
            Get<Button>("Save").Click += (s, e) =>
            {
                try
                {
                    Read().Save();
                    win.Close();
                }
                catch (Exception ex)
                {
                    Get<TextBlock>("Hint").Text = ex.Message;
                }
            };
            foreach (string name in new[] { "FontBox", "ThemeBox", "PowerBox", "SpeedBox" })
                Get<ComboBox>(name).SelectionChanged += Changed;
            foreach (string name in new[] { "EnabledBox", "GlowBox", "MotionBox" })
                Get<CheckBox>(name).Click += Changed;
            Get<TextBox>("Greeting").TextChanged += Changed;
            win.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Escape)
                    win.Close();
            };
            Refresh(Array.IndexOf(args, "/preview") >= 0);
            if (check)
            {
                var child = (UIElement)win.Content;
                win.Content = null;
                var surface =
                    new Border { Background = Brushes.White, Child = child, Width = 530, Height = 740 };
                surface.Resources.MergedDictionaries.Add(win.Resources);
                surface.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty, win.FontFamily);
                surface.SetValue(System.Windows.Documents.TextElement.FontSizeProperty, win.FontSize);
                surface.Measure(new Size(530, 740));
                surface.Arrange(new Rect(0, 0, 530, 740));
                surface.UpdateLayout();
                var bmp = new RenderTargetBitmap(530, 740, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(surface);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bmp));
                using (var stream = File.Create(dir + "panel-test.png")) png.Save(stream);
                surface.Child = null;
                win.Content = child;
                Fill(new WelcomeOptions { Text = "Hello World", Font = 2, Theme = 2, Power = 1, Speed = 2 });
                Refresh(true);
                draw(4);
                Get<Slider>("Timeline").Value = 5;
                if (ticker.IsEnabled || position != 5)
                    Environment.Exit(12);
                Toggle();
                if (!ticker.IsEnabled)
                    Environment.Exit(13);
                Seek(12);
                if (ticker.IsEnabled)
                    Environment.Exit(14);
                if (Read().Text != "Hello World" || Read().Theme != 2 || Read().Power != 1)
                    Environment.Exit(11);
                return;
            }
            if (!WelcomeOptions.PluginOn())
            {
                MessageBox.Show("请先在插件列表启用 Welcome Codex 启动动画。");
                return;
            }
            var owner = Welcome.Host();
            if (owner != IntPtr.Zero)
            {
                new WindowInteropHelper(win).Owner = owner;
                win.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                win.ShowInTaskbar = false;
            }
            app.Run(win);
        }
    }
}
