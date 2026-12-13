using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
partial class Welcome
{
    [DllImport("kernel32.dll")]
    static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromRect(ref R rect, uint flags);
    [StructLayout(LayoutKind.Sequential)]
    struct ScreenInfo
    {
        public int length;
        public R full, work;
        public uint flags;
    }
    [DllImport("user32.dll")]
    static extern bool GetMonitorInfo(IntPtr mon, ref ScreenInfo info);
    [DllImport("user32.dll")]
    static extern uint GetDpiForSystem();
    // A saved rectangle is only a sizing hint for off-screen rendering.
    static void PrimeLayout()
    {
        try
        {
            var a = File.ReadAllText(Path.Combine(dir, "last-window.txt")).Trim().Split(' ');
            if (a.Length != 5)
                return;
            var box =
                new R { x = int.Parse(a[1]), y = int.Parse(a[2]), r = int.Parse(a[3]), b = int.Parse(a[4]) };
            var info = new ScreenInfo { length = Marshal.SizeOf(typeof(ScreenInfo)) };
            if (!GetMonitorInfo(MonitorFromRect(ref box, 0), ref info))
                return;
            bool max = a[0] == "max";
            if (max)
                box = info.work;
            int w = box.r - box.x, h = box.b - box.y;
            if (w < 250 || h < 180 || w > 8192 || h > 8192)
                return;
            density = GetDpiForSystem();
            flat = max;
            priorBorder = max ? 0 : 1;
            memory = Inset(box, priorBorder);
            MetricHint(max, w, h);
        }
        catch
        {
        }
    }
    // 30 Hz under light load, 15 Hz while busy, with a dead band.
    static int Rate(int old, double load)
    {
        if (load >= .75)
            return 15;
        if (load <= .55)
            return 30;
        return old;
    }
    long idle0, total0;
    double sampled = -1, nextDue;
    int fps = prefs.Power == 1 ? 15 : 30, changes;
    volatile bool paused;
    readonly Stopwatch away = new Stopwatch();
    void SampleLoad(double t)
    {
        if (t - sampled < .55)
            return;
        sampled = t;
        long idle, kernel, user;
        if (!GetSystemTimes(out idle, out kernel, out user))
            return;
        long total = kernel + user;
        if (total0 != 0 && total > total0 && idle >= idle0)
        {
            int next = prefs.Power == 1   ? 15
                       : prefs.Power == 2 ? 30
                                          : Rate(fps, 1.0 - (idle - idle0) / (double)(total - total0));
            if (next != fps)
            {
                fps = next;
                changes++;
            }
        }
        total0 = total;
        idle0 = idle;
    }
    void SetDelay(int ms)
    {
        if (paint.Interval.TotalMilliseconds != ms)
            paint.Interval = TimeSpan.FromMilliseconds(ms);
    }
    bool UpdatePlayback(bool front)
    {
        if (!front)
        {
            if (!paused)
            {
                clock.Stop();
                away.Restart();
                paused = true;
                nextDue = 0;
            }
            SetDelay(180);
            return false;
        }
        if (paused)
        {
            away.Stop();
            paused = false;
            clock.Start();
            sampled = -1;
            total0 = 0;
        }
        SampleLoad(clock.Elapsed.TotalSeconds);
        // Schedule against elapsed time so timer rounding doesn't accumulate.
        double ms = clock.Elapsed.TotalMilliseconds;
        double period = 1000.0 / fps;
        if (nextDue == 0 || ms - nextDue > period || nextDue - ms > period)
            nextDue = ms;
        nextDue += period;
        SetDelay(Math.Max(8, (int)Math.Round(nextDue - ms)));
        return true;
    }
    static void VerifyAdaptive()
    {
        if (Rate(30, .78) != 15 || Rate(15, .66) != 15 || Rate(15, .45) != 30 || Rate(30, .63) != 30)
            throw new Exception("rate");
        var win = new Welcome(0, true);
        win.clock.Start();
        if (win.UpdatePlayback(false) || win.clock.IsRunning || win.paint.Interval.TotalMilliseconds != 180)
            throw new Exception("pause");
        long frozen = win.clock.ElapsedTicks;
        System.Threading.Thread.Sleep(75);
        if (win.UpdatePlayback(false) || win.clock.ElapsedTicks != frozen || win.frames != 0)
            throw new Exception("background time");
        if (!win.UpdatePlayback(true) || !win.clock.IsRunning || win.paint.Interval.TotalMilliseconds != 33)
            throw new Exception("resume");
        PrimeLayout();
        if (memory.r - memory.x < 250 || memory.b - memory.y < 180)
            throw new Exception("prepaint");
        TraceLaunch("adaptive self-test passed; planned frame " + (memory.r - memory.x) + "x" +
                    (memory.b - memory.y));
    }
}
