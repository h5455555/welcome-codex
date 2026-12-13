using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows.Forms;
partial class Welcome
{
    [StructLayout(LayoutKind.Sequential)]
    struct Place
    {
        public int size, flags, show, minX, minY, maxX, maxY;
        public R box;
    }
    [DllImport("user32.dll")]
    static extern bool GetWindowPlacement(IntPtr h, ref Place data);
    [DllImport("user32.dll")]
    static extern bool SetWindowPlacement(IntPtr h, ref Place data);
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromRect(ref R box, uint flags);
    static string LayoutFile
    {
        get {
            return Path.Combine(dir, "last-window.txt");
        }
    }
    static string saved;
    static bool maxState;
    static R normal;
    static IntPtr tracking;
    [StructLayout(LayoutKind.Sequential)]
    struct LastInput
    {
        public uint size, time;
    }
    [DllImport("user32.dll")]
    static extern bool GetLastInputInfo(ref LastInput last);
    static uint InputTime()
    {
        var li = new LastInput { size = 8 };
        return GetLastInputInfo(ref li) ? li.time : 0;
    }
    static uint openedInput;
    static long startedAt, pendingAt;
    static string observed, pending;
    static bool trackingCold;
    static string Format(Place p)
    {
        return (Zoom(p) ? "max" : "normal") + " " + p.box.x + " " + p.box.y + " " + p.box.r + " " + p.box.b;
    }
    static bool CanRecord(bool foreground, bool visible, bool minimized, bool startup, bool newer, uint age)
    {
        return foreground && visible && !minimized && !startup && newer && age <= 700;
    }
    static void VerifyGuard()
    {
        if (CanRecord(true, true, false, true, true, 30) || CanRecord(true, true, false, false, false, 30) ||
            CanRecord(false, true, false, false, true, 10) ||
            CanRecord(true, false, false, false, true, 10) || CanRecord(true, true, true, false, true, 20) ||
            CanRecord(true, true, false, false, true, 701) || !CanRecord(true, true, false, false, true, 170))
            Environment.Exit(9);
    }
    static System.Windows.Forms.Timer sampler;
    static readonly Stopwatch timer = Stopwatch.StartNew();
    static bool Valid(R r)
    {
        return r.r - r.x > 250 && r.b - r.y > 180 && r.r - r.x < 32000 && r.b - r.y < 32000;
    }
    static bool Zoom(Place p)
    {
        return p.show == 3 || ((p.show == 2 || p.show == 6 || p.show == 7) && (p.flags & 2) != 0);
    }
    static bool ReadPlace(IntPtr h, out Place p)
    {
        p = new Place { size = Marshal.SizeOf(typeof(Place)) };
        return h != IntPtr.Zero && GetWindowPlacement(h, ref p) && Valid(p.box);
    }
    static void Commit(Place p)
    {
        string value = Format(p);
        if (value == saved)
            return;
        try
        {
            File.WriteAllText(LayoutFile, value);
            saved = value;
            maxState = Zoom(p);
            normal = p.box;
        }
        catch (IOException)
        {
        }
    }
    static void SaveLayout(IntPtr h)
    {
        if (h != tracking)
            return;
        Place p;
        if (!ReadPlace(h, out p) || IsIconic(h) || !IsWindowVisible(h))
            return;
        string value = Format(p);
        var now = timer.ElapsedMilliseconds;
        if (observed != value)
        {
            observed = value;
            pending = null;
            uint last = InputTime();
            if (!CanRecord(GetForegroundWindow() == h, true, false, trackingCold && now - startedAt < 1200,
                           last != 0 && last != openedInput, unchecked((uint)Environment.TickCount - last)))
                return;
            pending = value;
            pendingAt = now;
        }
        if (pending == value && now - pendingAt >= 370 && GetAsyncKeyState(1) >= 0)
        {
            Commit(p);
            pending = null;
        }
    }
    static void LoadLayout()
    {
        try
        {
            string value = File.ReadAllText(LayoutFile).Trim();
            string[] a = value.Split(' ');
            if (a.Length != 5 || (a[0] != "normal" && a[0] != "max"))
                return;
            R box =
                new R { x = int.Parse(a[1]), y = int.Parse(a[2]), r = int.Parse(a[3]), b = int.Parse(a[4]) };
            if (Valid(box))
            {
                normal = box;
                maxState = a[0] == "max";
                saved = value;
            }
        }
        catch
        {
        }
    }
    static void RestoreLayout(IntPtr h)
    {
        Place p;
        if (saved == null || IsIconic(h) || !ReadPlace(h, out p) || GetAsyncKeyState(1) < 0)
            return;
        bool same = p.box.x == normal.x && p.box.y == normal.y && p.box.r == normal.r && p.box.b == normal.b;
        bool old = Zoom(p);
        if (old == maxState)
        {
            // Moving a restored window must not change its show state or activation.
            if (same || old || MonitorFromRect(ref normal, 0) == IntPtr.Zero)
                return;
            int dx = normal.x - p.box.x, dy = normal.y - p.box.y;
            int dw = (normal.r - normal.x) - (p.box.r - p.box.x),
                dh = (normal.b - normal.y) - (p.box.b - p.box.y);
            if (Math.Abs(dx) <= 3 && Math.Abs(dy) <= 3 && Math.Abs(dw) <= 3 && Math.Abs(dh) <= 3)
                return;
            R actual;
            if (GetWindowRect(h, out actual))
                SetWindowPos(h, IntPtr.Zero, actual.x + dx, actual.y + dy, actual.r - actual.x + dw,
                             actual.b - actual.y + dh, 0x14);
            return;
        }
        if (MonitorFromRect(ref normal, 0) != IntPtr.Zero)
            p.box = normal;
        p.flags = 0;
        p.show = maxState ? 3 : 1;
        bool ok = SetWindowPlacement(h, ref p);
        TraceLaunch("restore previous window max=" + maxState + " initialMax=" + old + " ok=" + ok);
    }
    static void Track(IntPtr h, bool cold)
    {
        if (h == IntPtr.Zero || tracking == h)
            return;
        if (tracking != IntPtr.Zero && tracking != h && IsWindowVisible(tracking) && !cold)
            return;
        tracking = h;
        startedAt = timer.ElapsedMilliseconds;
        trackingCold = cold;
        openedInput = InputTime();
        pending = null;
        observed = null;
        if (cold)
            RestoreLayout(h);
        Place first;
        if (ReadPlace(h, out first))
        {
            observed = Format(first);
            if (saved == null && !IsIconic(h))
                Commit(first);
        }
        sampler.Start();
    }
    static void ForgetWindow(IntPtr h)
    {
        if (tracking != h)
            return;
        tracking = IntPtr.Zero;
        pending = null;
        sampler.Stop();
    }
    static void TrackStart()
    {
        SetProcessDPIAware();
        LoadLayout();
        sampler = new System.Windows.Forms.Timer { Interval = 240 };
        sampler.Tick += (s, e) =>
        {
            if (tracking != IntPtr.Zero && IsWindowVisible(tracking))
                SaveLayout(tracking);
        };
    }
    static void LayoutTest()
    {
        VerifyGuard();
        saved = "simulation";
        using (var host = new Form())
        {
            host.ShowInTaskbar = false;
            host.StartPosition = FormStartPosition.Manual;
            host.SetBounds(200, 200, 680, 440);
            host.Show();
            var h = host.Handle;
            Place p;
            if (!ReadPlace(h, out p))
                Environment.Exit(5);
            normal = p.box;
            maxState = true;
            RestoreLayout(h);
            if (!ReadPlace(h, out p) || !Zoom(p))
                Environment.Exit(6);
            maxState = false;
            RestoreLayout(h);
            if (!ReadPlace(h, out p) || Zoom(p) || p.box.x != normal.x || p.box.y != normal.y ||
                p.box.r != normal.r || p.box.b != normal.b)
                Environment.Exit(7);
            if (!Zoom(new Place { show = 2, flags = 2 }) || Zoom(new Place { show = 2 }))
                Environment.Exit(8);
            host.Close();
        }
    }
}
