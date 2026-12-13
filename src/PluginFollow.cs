using System;
using System.Windows.Media;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using System.Collections.Generic;
partial class Welcome
{
    [StructLayout(LayoutKind.Sequential)]
    struct R
    {
        public int x, y, r, b;
    }
    delegate void Callback(IntPtr hook, uint evt, IntPtr h, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")]
    static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, Callback cb, uint pid, uint tid,
                                         uint flags);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    static extern IntPtr GetAncestor(IntPtr h, int flag);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")]
    static extern int GetClassName(IntPtr h, StringBuilder s, int len);
    [DllImport("user32.dll")]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")]
    static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr z, int x, int y, int w, int height, uint flags);
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr h, int attribute, out R bounds, int size);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out R bounds);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")]
    static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    static extern int ReadAttr(IntPtr h, int attr, out int value, int size);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int index);
    static Callback callback;
    bool playing;
    int border, corner;
    uint lastDpi;
    static R memory = new R { r = 800, b = 450 };
    static bool flat;
    static uint density = 96;
    static int priorCorner = 2, priorBorder = 1;
    static void ReadFrame(IntPtr h, out bool square, out uint dpi, out int inset, out int pref)
    {
        square = IsZoomed(h);
        dpi = GetDpiForWindow(h);
        if (dpi == 0)
            dpi = 96;
        if (ReadAttr(h, 33, out pref, 4) != 0)
            pref = 2;
        if (ReadAttr(h, 37, out inset, 4) != 0 || inset < 0 || inset > 5)
            inset = 1;
        square = square || pref == 1;
        if (square)
            inset = 0;
    }
    static R Inset(R r, int n)
    {
        r.x += n;
        r.y += n;
        r.r -= n;
        r.b -= n;
        return r;
    }
    static void CacheFrame(IntPtr h, R r)
    {
        ReadFrame(h, out flat, out density, out priorBorder, out priorCorner);
        memory = Inset(r, priorBorder);
    }
    double radius;
    void ClipFrame()
    {
        if (root.ActualWidth <= 0 || root.ActualHeight <= 0)
            return;
        root.Clip =
            new RectangleGeometry(new Rect(0, 0, root.ActualWidth, root.ActualHeight), radius, radius);
    }
    void Fit(R r, bool square, uint dpi)
    {
        var transform =
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).CompositionTarget.TransformFromDevice;
        radius = square ? 0 : Math.Max(0, (corner == 3 ? 4 : 8) * (dpi / 96.0) - border) * transform.M11;
        double w = (r.r - r.x) * transform.M11, h = (r.b - r.y) * transform.M22;
        root.Measure(new Size(w, h));
        root.Arrange(new Rect(0, 0, w, h));
        ClipFrame();
    }
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr h, uint cmd);
    static bool MainFrame(IntPtr owner, int style, int extra)
    {
        const int child = 0x40000000, resize = 0x40000, tool = 0x80, noactivate = 0x08000000;
        return owner == IntPtr.Zero && (style & child) == 0 && (style & resize) != 0 &&
               (extra & (tool | noactivate)) == 0;
    }
    static void Audit()
    {
        IntPtr h = IntPtr.Zero;
        int n = 0;
        while ((h = FindWindowEx(IntPtr.Zero, h, "Chrome_WidgetWin_1", null)) != IntPtr.Zero)
        {
            if (!IsWindowVisible(h))
                continue;
            int pid;
            GetWindowThreadProcessId(h, out pid);
            try
            {
                using (var p = Process.GetProcessById(pid))
                {
                    if (p.ProcessName != "ChatGPT" ||
                        p.MainModule.FileName.IndexOf(@"\WindowsApps\OpenAI.Codex_",
                                                      StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    bool accepted = Match(h);
                    Console.WriteLine("window=" + h + " accepted=" + accepted +
                                      " main=" + (p.MainWindowHandle == h));
                    if (accepted != (p.MainWindowHandle == h))
                        Environment.Exit(7);
                    if (accepted)
                        n++;
                }
            }
            catch
            {
            }
        }
        if (n != 1)
            Environment.Exit(8);
    }
    static void CheckFrames()
    {
        CheckRecovery();
        if (!Claim(41, 100) || Claim(41, 100) || Claim(41, 100) || !Claim(41, 101) || !Claim(42, 102) ||
            Claim(42, 102))
            Environment.Exit(9);
        launches.Clear();
        int menu = unchecked((int)0x96000000);
        if (!MainFrame(IntPtr.Zero, 0x15070000, 0x00240100) ||
            MainFrame(new IntPtr(526246), menu, 0x08200088) || MainFrame(IntPtr.Zero, menu, 0x08200088) ||
            MainFrame(new IntPtr(1), 0x15070000, 0) || MainFrame(IntPtr.Zero, 0x15070000, 0x08000000) ||
            MainFrame(IntPtr.Zero, 0x15070000, 0x80))
            Environment.Exit(6);
    }
    static Welcome active;
    // Window handles can change while the same desktop process lives.
    static readonly Dictionary<int, long> launches = new Dictionary<int, long>();
    static bool Claim(int pid, long born)
    {
        long old;
        if (launches.TryGetValue(pid, out old) && old == born)
            return false;
        launches[pid] = born;
        return true;
    }
    static bool ClaimWindow(IntPtr h)
    {
        int pid;
        GetWindowThreadProcessId(h, out pid);
        try
        {
            using (var p = Process.GetProcessById(pid))
            {
                long born = p.StartTime.ToFileTimeUtc();
                if (primary == IntPtr.Zero || primaryPid != pid)
                    Remember(h, pid, born);
                return Claim(pid, born);
            }
        }
        catch
        {
            return false;
        }
    }
    static void TraceLaunch(string message)
    {
        try
        {
            string path = System.IO.Path.Combine(dir, "launch-status.log");
            if (System.IO.File.Exists(path) && new System.IO.FileInfo(path).Length > 32768)
                System.IO.File.WriteAllText(path, "");
            System.IO.File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " +
                                                   message + Environment.NewLine);
        }
        catch
        {
        }
    }
    static bool test;
    static IntPtr target;
    static bool Bounds(IntPtr h, out R r)
    {
        return (DwmGetWindowAttribute(h, 9, out r, 16) == 0 || GetWindowRect(h, out r)) && r.r - r.x > 250 &&
               r.b - r.y > 180;
    }
    static bool Match(IntPtr h)
    {
        if (h == IntPtr.Zero || GetAncestor(h, 2) != h)
            return false;
        if (!MainFrame(GetWindow(h, 4), GetWindowLong(h, -16), GetWindowLong(h, -20)))
            return false;
        var s = new StringBuilder(100);
        GetClassName(h, s, 100);
        if (s.ToString() != "Chrome_WidgetWin_1")
            return false;
        int pid;
        GetWindowThreadProcessId(h, out pid);
        try
        {
            using (var p = Process.GetProcessById(pid))
            {
                return p.ProcessName == "ChatGPT" &&
                       p.MainModule.FileName.IndexOf(@"\WindowsApps\OpenAI.Codex_",
                                                     StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }
        catch
        {
            return false;
        }
    }
    static void Event(IntPtr hook, uint evt, IntPtr h, int obj, int child, uint thread, uint time)
    {
        if (obj != 0 || child != 0 || h == IntPtr.Zero)
            return;
        if (evt == 0x8001 || evt == 0x8003)
        {
            if (active != null && active.playing && target == h)
                active.WaitForHost();
            return;
        }

        if (evt == 0x8000)
        {
            if (active != null && !active.playing && Match(h))
            {
                R initial;
                if (Bounds(h, out initial) && !IsIconic(h))
                {
                    CacheFrame(h, initial);
                    active.Park();
                    WatchFirstShow(h);
                }
            }
            return;
        }
        if (evt != 0x8002 || !IsWindowVisible(h) || !Match(h))
            return;
        if (active != null && active.playing)
        {
            if (active.missing.IsRunning || !IsWindowVisible(target))
                active.Reconnect(h);
            return;
        }
        Begin(h);
    }
    static void Begin(IntPtr h)
    {
        R r;
        if (!Bounds(h, out r) || IsIconic(h))
            return;
        if (active != null && active.playing)
            return;
        if (!test && (!Expected(h) || !ClaimWindow(h)))
            return;
        StopProbe();
        var cost = Stopwatch.StartNew();
        if (active != null && active.playing)
        {
            if (target == h)
                return;
            active.Finish();
        }
        target = h;
        if (active == null)
            Prepare();
        var w = active;
        var helper = new WindowInteropHelper(w);
        if (helper.Owner != h)
            helper.Owner = h;
        w.playing = true;
        w.Align();
        // Place only the overlay above the active host. Never activate the host or change its styles.
        var above = GetWindow(h, 3);
        if (above != helper.Handle)
        {
            if ((GetWindowLong(h, -20) & 8) != 0)
                SetWindowPos(helper.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
            else if (GetForegroundWindow() == h || above == IntPtr.Zero ||
                     (GetWindowLong(above, -20) & 8) != 0)
                SetWindowPos(helper.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x13);
            else
                SetWindowPos(helper.Handle, above, 0, 0, 0, 0, 0x13);
        }
        if (!w.IsVisible)
            w.Show();
        if (!IsWindowVisible(helper.Handle))
            SetWindowPos(helper.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x57);
        w.Theme(h);
        w.clock.Restart();
        w.UpdatePlayback(GetForegroundWindow() == h);
        w.paint.Tick += w.Tick;
        w.paint.Start();
        TraceLaunch("prepaint=" + w.parkWidth + "x" + w.parkHeight + " actual=" + (w.last.r - w.last.x) +
                    "x" + (w.last.b - w.last.y) +
                    " show request ms=" + cost.Elapsed.TotalMilliseconds.ToString("F2") +
                    " foreground=" + (GetForegroundWindow() == h) + " border=" + w.border +
                    " radius=" + w.radius + " dpi=" + w.lastDpi);
        ThreadPool.QueueUserWorkItem(delegate { w.AwaitUI(h); });
        ThreadPool.QueueUserWorkItem(delegate { w.Meter(h); });
    }
    static void Prepare()
    {
        active = new Welcome(prefs.Theme, false);
        active.root.SizeChanged += (sender, e) =>
        {
            var win = Window.GetWindow((DependencyObject)sender) as Welcome;
            if (win != null)
                win.ClipFrame();
        };
        active.ShowActivated = false;
        active.Topmost = false;
        var h = new WindowInteropHelper(active).EnsureHandle();
        SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x080000a0);
        int yes = 1;
        DwmSetWindowAttribute(h, 3, ref yes, 4);
        if (!checking)
        {
            active.Park();
            active.Prepaint();
            active.Show();
            active.Park();
        }
        active.Closed += (s, e) =>
        {
            var old = (Welcome)s;
            old.paint.Stop();
            if (!old.done && !test && !checking && old.playing && old.clock.Elapsed.TotalSeconds < 3 &&
                !Application.Current.Dispatcher.HasShutdownStarted)
            {
                old.done = true;
                active = null;
                Application.Current.Dispatcher.BeginInvoke(new Action(RecoverWindow));
                return;
            }
            old.done = true;
            if (active == old)
            {
                active = null;
                if (!test && !checking && !Application.Current.Dispatcher.HasShutdownStarted)
                    Application.Current.Shutdown();
            }
        };
    }
    volatile bool ready, done;

    R last;
    static bool checking;
    // Pre-render without activating a window or entering the visible desktop.
    int parkWidth, parkHeight;
    bool parkFlat;
    uint parkDpi;
    void Park()
    {
        if (playing)
            return;
        var h = new WindowInteropHelper(this).Handle;
        border = priorBorder;
        corner = priorCorner;
        int width = memory.r - memory.x, height = memory.b - memory.y;
        if (IsVisible && width == parkWidth && height == parkHeight && flat == parkFlat && density == parkDpi)
            return;
        if (still != null)
        {
            Live();
            cacheUsed = false;
        }
        parkWidth = width;
        parkHeight = height;
        parkFlat = flat;
        parkDpi = density;
        int x = GetSystemMetrics(76) - width - 128, y = GetSystemMetrics(77) - height - 128;
        var t = HwndSource.FromHwnd(h).CompositionTarget.TransformFromDevice;
        Left = x * t.M11;
        Top = y * t.M22;
        Width = width * t.M11;
        Height = height * t.M22;
        Fit(memory, flat, density);
        SetWindowPos(h, IntPtr.Zero, x, y, width, height, 0x14);
    }
    void Align()
    {
        R r;
        if (!Bounds(target, out r))
            return;
        bool square;
        uint dpi;
        int inset, pref;
        ReadFrame(target, out square, out dpi, out inset, out pref);
        r = Inset(r, inset);
        bool layout = r.r - r.x != last.r - last.x || r.b - r.y != last.b - last.y ||
                      square != (radius == 0) || dpi != lastDpi || border != inset || corner != pref;
        if (!layout && r.x == last.x && r.y == last.y)
            return;
        memory = last = r;
        priorBorder = border = inset;
        priorCorner = corner = pref;
        flat = square;
        density = lastDpi = dpi;
        if (layout)
        {
            if (still != null && (r.r - r.x != parkWidth || r.b - r.y != parkHeight || dpi != parkDpi))
            {
                Live();
                cacheUsed = false;
            }
            Fit(r, square, dpi);
            alignPasses = 0;
        }
        SetWindowPos(new WindowInteropHelper(this).Handle, IntPtr.Zero, r.x, r.y, r.r - r.x, r.b - r.y, 0x14);
    }
    void Finish()
    {
        if (done)
            return;
        done = true;
        paint.Stop();
        if (!test && prefs.Speed == 0 && ready && signal == "routes" && frames > 0 &&
            clock.Elapsed.TotalSeconds - readyAt >= 1.4 && markerUtc != DateTime.MinValue &&
            !missing.IsRunning && GetForegroundWindow() == target)
            PerfData.Record(readyAt);
        if (ready)
            TraceLaunch("tail after ready=" + (clock.Elapsed.TotalSeconds - readyAt).ToString("F3") +
                        "s speed=" + prefs.Speed + " timestamped=" + (markerUtc != DateTime.MinValue));
        TraceLaunch("overlay end fps=" + fps + " changes=" + changes + " frames=" + frames + " source=" +
                    signal + " ready=" + ready + " foreground=" + (GetForegroundWindow() == target) +
                    " seconds=" + clock.Elapsed.TotalSeconds.ToString("F2"));
        if (test)
        {
            R actual;
            GetWindowRect(new WindowInteropHelper(this).Handle, out actual);
            System.IO.File.WriteAllText(dir + "test-window.txt",
                                        "target=" + last.x + "," + last.y + "," + last.r + "," + last.b +
                                            " actual=" + actual.x + "," + actual.y + "," + actual.r + "," +
                                            actual.b + " ready=" + ready +
                                            " time=" + clock.Elapsed.TotalSeconds);
            Application.Current.Shutdown(ready ? 0 : 3);
        }
        else
        {
            if (!cacheUsed && ready && frames > 0 && CanCache(last.r - last.x, last.b - last.y))
            {
                Hide();
                MakeFrame(last.r - last.x, last.b - last.y, lastDpi);
            }
            Application.Current.Shutdown();
        }
    }
    void Tick(object sender, EventArgs e)
    {
        if (done)
            return;
        if (!IsWindowVisible(target) || missing.IsRunning)
        {
            WaitForHost();
            TryResume();
            return;
        }
        bool front = GetForegroundWindow() == target && !IsIconic(target);
        if (front && GetAsyncKeyState(27) < 0)
        {
            Finish();
            return;
        }
        if (!UpdatePlayback(front))
        {
            PrepareFocus(0);
            if (!IsIconic(target) && alignPasses < 2)
            {
                Align();
                VerifyPosition();
            }
            if (away.Elapsed.TotalSeconds >= 15)
            {
                Finish();
                return;
            }
            if (!IsIconic(target))
                Align();
            return;
        }
        Align();
        double t = clock.Elapsed.TotalSeconds;
        bool mounted = ready;
        double phase = pacing.Phase(t, mounted, prefs.Speed, mounted ? t - readyAt : 0);
        if (phase >= 9)
        {
            Finish();
            return;
        }

        if (frames == 0)
            Live();
        VerifyPosition();
        PrepareFocus(phase);
        frames++;
        Frame(phase);
    }
    static void Corners()
    {
        checking = true;
        CheckFrames();
        var app = new Application();
        VerifyAdaptive();
        Prepare();
        var testBounds = Inset(new R { x = 439, y = 173, r = 1766, b = 1258 }, 1);
        if (testBounds.x != 440 || testBounds.y != 174 || testBounds.r != 1765 || testBounds.b != 1257)
            throw new Exception("inset");
        active.border = 1;
        active.corner = 2;
        active.Fit(testBounds, false, 120);
        var matrix =
            HwndSource.FromHwnd(new WindowInteropHelper(active).Handle).CompositionTarget.TransformToDevice;
        if (Math.Abs(active.radius * matrix.M11 - 9) > 0.01)
            throw new Exception("dpi corner");
        active.Fit(testBounds, true, 120);
        if (active.radius != 0)
            throw new Exception("max corner");
        foreach (bool max in new[] { false, true })
        {
            active.radius = max ? 0 : 8;
            active.root.Measure(new Size(800, 450));
            active.root.Arrange(new Rect(0, 0, 800, 450));
            active.ClipFrame();
            var bmp =
                new System.Windows.Media.Imaging.RenderTargetBitmap(800, 450, 96, 96, PixelFormats.Pbgra32);
            active.root.UpdateLayout();
            bmp.Render(active.root);
            var pixels = new byte[800 * 450 * 4];
            bmp.CopyPixels(pixels, 3200, 0);
            foreach (int index in new[] { 0, 799, 800 * 449, 800 * 450 - 1 })
                if (pixels[index * 4 + 3] != (max ? 255 : 0))
                    throw new Exception("Corner mismatch " + index + " alpha=" + pixels[index * 4 + 3] +
                                        " max=" + max + " size=" + active.root.RenderSize +
                                        " rad=" + active.radius);
            if (pixels[(800 * 10 + 10) * 4 + 3] != 255)
                throw new Exception("Interior mismatch");
        }
    }
    static int expectedPid;
    static long expectedBorn;
    static bool Expected(IntPtr h)
    {
        int pid;
        GetWindowThreadProcessId(h, out pid);
        return pid == expectedPid && Running(pid, expectedBorn);
    }
    static void Watch(bool demo)
    {
        if (!demo)
        {
            var args = Environment.GetCommandLineArgs();
            if (args.Length != 4 || args[1] != "/pid" || !int.TryParse(args[2], out expectedPid) ||
                !long.TryParse(args[3], out expectedBorn) || !Running(expectedPid, expectedBorn))
                return;
        }
        try
        {
            using (var me = Process.GetCurrentProcess()) me.PriorityClass = ProcessPriorityClass.BelowNormal;
        }
        catch
        {
        }
        test = demo;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PrimeLayout();
        Prepare();
        callback = Event;
        if (!demo &&
            SetWinEventHook(0x8000, 0x8003, IntPtr.Zero, callback, (uint)expectedPid, 0, 2) == IntPtr.Zero)
            throw new Exception("Window hook failed");
        IntPtr h = IntPtr.Zero;
        R r;
        while ((h = FindWindowEx(IntPtr.Zero, h, "Chrome_WidgetWin_1", null)) != IntPtr.Zero)
        {
            if (!demo && !IsWindowVisible(h) && Expected(h) && Match(h) && Bounds(h, out r))
            {
                WatchFirstShow(h);
                continue;
            }
            if ((demo || Expected(h)) && IsWindowVisible(h) && Match(h) && Bounds(h, out r))
            {
                if (demo)
                {
                    CacheFrame(h, r);
                    active.Park();
                }
                if (demo)
                {
                    var selected = h;
                    var timer =
                        new System.Windows.Threading.DispatcherTimer { Interval =
                                                                           TimeSpan.FromMilliseconds(650) };
                    timer.Tick += (s, e) =>
                    {
                        timer.Stop();
                        Begin(selected);
                    };
                    timer.Start();
                    break;
                }
                Begin(h);
                break;
            }
        }
        if (demo && h == IntPtr.Zero)
        {
            Environment.Exit(2);
            return;
        }
        var ttl = Stopwatch.StartNew();
        var guard =
            new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        guard.Tick += (s, e) =>
        {
            if ((!demo && !WelcomeOptions.PluginOn()) || (active == null && !recovering) ||
                ttl.Elapsed.TotalSeconds > 55 || (!demo && !Running(expectedPid, expectedBorn)) ||
                (active != null && !active.playing && ttl.Elapsed.TotalSeconds > 26))
                app.Shutdown();
        };
        guard.Start();
        app.Run();
    }
}
