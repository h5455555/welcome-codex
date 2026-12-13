using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Interop;
partial class Welcome
{
    // Observe only the startup PID and only until the first visible main frame.
    static DispatcherTimer probe;
    static int rebuilds;
    static bool recovering;
    readonly Stopwatch missing = new Stopwatch();
    static void StopProbe()
    {
        if (probe != null)
        {
            probe.Stop();
            probe = null;
        }
    }
    static void WatchFirstShow(IntPtr candidate)
    {
        if (test || active == null || active.playing || !Expected(candidate))
            return;
        StopProbe();
        var since = Stopwatch.StartNew();
        probe = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(12) };
        probe.Tick += (s, e) =>
        {
            if (active == null || active.playing || since.ElapsedMilliseconds > 3500)
            {
                StopProbe();
                return;
            }
            if (IsWindowVisible(candidate) && !IsIconic(candidate) && Match(candidate))
                Begin(candidate);
        };
        probe.Start();
    }
    static IntPtr VisibleHost()
    {
        IntPtr h = IntPtr.Zero;
        R r;
        while ((h = FindWindowEx(IntPtr.Zero, h, "Chrome_WidgetWin_1", null)) != IntPtr.Zero)
        {
            if (IsWindowVisible(h) && !IsIconic(h) && Expected(h) && Match(h) && Bounds(h, out r))
                return h;
        }
        return IntPtr.Zero;
    }
    void WaitForHost()
    {
        if (done || missing.IsRunning)
            return;
        missing.Restart();
        UpdatePlayback(false);
        SetDelay(32);
        SetWindowPos(new WindowInteropHelper(this).Handle, IntPtr.Zero, 0, 0, 0, 0, 0x97);
    }
    void Reconnect(IntPtr h)
    {
        R r;
        if (done || !IsWindowVisible(h) || IsIconic(h) || !Bounds(h, out r) ||
            (!test && (!Expected(h) || !Match(h))))
            return;
        var helper = new WindowInteropHelper(this);
        if (h != target)
        {
            helper.Owner = h;
            target = h;
        }
        last = new R();
        Align();
        SetWindowPos(helper.Handle, IntPtr.Zero, 0, 0, 0, 0, GetForegroundWindow() == h ? 0x53u : 0x57u);
        TraceLaunch("window reattached after " + missing.ElapsedMilliseconds + "ms frames=" + frames);
        missing.Reset();
        UpdatePlayback(GetForegroundWindow() == h);
    }
    void TryResume()
    {
        if (missing.ElapsedMilliseconds > 2400)
        {
            signal = "window gone";
            Finish();
            return;
        }
        if (IsWindowVisible(target))
        {
            Reconnect(target);
            return;
        }
        if (!test)
        {
            var replacement = VisibleHost();
            if (replacement != IntPtr.Zero)
                Reconnect(replacement);
        }
    }
    static void RecoverWindow()
    {
        if (++rebuilds > 1 || !Running(expectedPid, expectedBorn))
        {
            Application.Current.Shutdown();
            return;
        }
        recovering = true;
        Prepare();
        launches.Remove(expectedPid);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
        var since = Stopwatch.StartNew();
        timer.Tick += (s, e) =>
        {
            if (active != null && active.playing)
            {
                timer.Stop();
                recovering = false;
                return;
            }
            if (since.ElapsedMilliseconds > 2400)
            {
                timer.Stop();
                Application.Current.Shutdown();
                return;
            }
            var h = VisibleHost();
            if (h != IntPtr.Zero)
            {
                timer.Stop();
                recovering = false;
                Begin(h);
            }
        };
        timer.Start();
    }
}
