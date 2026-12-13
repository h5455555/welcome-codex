using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.IO;
using System.Windows.Threading;
partial class Welcome
{
    public static int TestRecovery()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        test = true;
        var host = new Window { Title = "Welcome Codex · 窗口校准",
                                Width = 680,
                                Height = 438,
                                ShowInTaskbar = false,
                                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                                ResizeMode = ResizeMode.CanResize,
                                WindowStyle = WindowStyle.SingleBorderWindow };
        host.Show();
        var hwnd = new WindowInteropHelper(host).Handle;
        R rect;
        Bounds(hwnd, out rect);
        CacheFrame(hwnd, rect);
        memory.r -= 2;
        memory.b -= 2;
        int w = memory.r - memory.x, ht = memory.b - memory.y;
        MakeFrame(w, ht, density);
        if (LoadFrame(w, ht, density) == null)
            return 22;
        using (var f = File.OpenWrite(CachePath))
        {
            f.Position = 140;
            f.WriteByte(11);
            f.WriteByte(12);
        }
        if (LoadFrame(w, ht, density) != null)
            return 23;
        Prepare();
        if (active.still != null)
            return 24;
        var stage = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        timer.Tick += (s, e) =>
        {
            if (stage == 0)
            {
                Begin(hwnd);
                active.ready = true;
                var handle = new WindowInteropHelper(active).Handle;
                var r = active.last;
                SetWindowPos(handle, IntPtr.Zero, r.x + 1, r.y + 1, r.r - r.x - 2, r.b - r.y - 2, 0x14);
            }
            else if (stage == 1)
            {
                var r = active.last;
                R actual;
                GetWindowRect(new WindowInteropHelper(active).Handle, out actual);
                bool same = actual.x == r.x && actual.y == r.y && actual.r == r.r && actual.b == r.b;
                Console.WriteLine("2px drift corrected=" + same + " radius=" + active.radius +
                                  " cached=" + active.cacheUsed);
                if (!same || active.radius <= 0)
                    Environment.Exit(25);
                timer.Stop();
                active.done = true;
                app.Shutdown();
            }
            stage++;
        };
        timer.Start();
        return app.Run();
    }
}
class PerfTest
{
    [STAThread]
    static int Main()
    {
        var a = Welcome.TestRecovery();
        if (a != 0)
            return a;
        foreach (double val in new[] { 2, 4, 5, 6, 7, 8, 9, 10, 200 })
            PerfData.Record(val);
        var recent = PerfData.Samples();
        Console.WriteLine("samples=" + recent.Count + " median=" + PerfData.Typical(recent));
        return recent.Count == 7 && PerfData.Typical(recent) == 7 ? 0 : 31;
    }
}
