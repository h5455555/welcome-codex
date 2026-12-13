using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Collections.Generic;
using System.Windows.Automation;
partial class Welcome
{
    readonly System.Windows.Threading.DispatcherTimer paint = new System.Windows.Threading.DispatcherTimer();
    int frames;

    volatile string signal = "timeout";
    double readyAt;
    DateTime markerUtc;
    // Read newly appended bytes only. Keep a small overlap for split log lines.
    sealed class LaunchMarker : IDisposable
    {
        readonly int pid;
        readonly DateTime born;
        readonly byte[] bytes = new byte[16384];
        FileStream fs;
        string tail = "";
        public LaunchMarker(int id, DateTime start)
        {
            pid = id;
            born = start;
        }
        bool Open()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var date = born.ToString("yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
            foreach (string basePath in new[] {
                         @"Packages\OpenAI.Codex_2p2nqsd0c76g0\LocalCache\Local\Codex\Logs", @"Codex\Logs"
                     })
            {
                var folder = Path.Combine(local, basePath, date);
                if (!Directory.Exists(folder))
                    continue;
                foreach (string file in Directory.GetFiles(folder, "codex-desktop-*-" + pid + "-t0-*.log"))
                {
                    if (File.GetLastWriteTimeUtc(file) < born.AddSeconds(-2))
                        continue;
                    fs = new FileStream(file, FileMode.Open, FileAccess.Read,
                                        FileShare.ReadWrite | FileShare.Delete);
                    return true;
                }
            }
            return false;
        }
        public bool Poll(out DateTime stamp)
        {
            stamp = DateTime.MinValue;
            try
            {
                if (fs == null && !Open())
                    return false;
                if (fs.Length < fs.Position)
                {
                    fs.Position = 0;
                    tail = "";
                }
                for (int i = 0; i < 32; i++)
                {
                    int n = fs.Read(bytes, 0, bytes.Length);
                    if (n == 0)
                        break;
                    string data = tail + System.Text.Encoding.ASCII.GetString(bytes, 0, n);
                    int idx =
                        data.IndexOf("[startup][renderer] app routes mounted", StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        int start = data.LastIndexOf('\n', idx) + 1;
                        if (idx - start >= 24)
                            DateTime.TryParse(data.Substring(start, 24),
                                              System.Globalization.CultureInfo.InvariantCulture,
                                              System.Globalization.DateTimeStyles.AdjustToUniversal |
                                                  System.Globalization.DateTimeStyles.AssumeUniversal,
                                              out stamp);
                        return true;
                    }
                    tail = data.Substring(Math.Max(0, data.Length - 384));
                }
            }
            catch (IOException)
            {
                Dispose();
            }
            catch (UnauthorizedAccessException)
            {
                Dispose();
            }
            return false;
        }
        public void Dispose()
        {
            if (fs != null)
                fs.Dispose();
            fs = null;
            tail = "";
        }
    }
    void MarkReady(string source, DateTime stamp)
    {
        double now = clock.Elapsed.TotalSeconds;
        double delay = stamp == DateTime.MinValue ? 0 : (DateTime.UtcNow - stamp).TotalSeconds;
        if (delay < 0 || delay > now + .25)
        {
            delay = 0;
            stamp = DateTime.MinValue;
        }
        readyAt = now - delay;
        markerUtc = stamp;
        signal = source;
        ready = true;
    }
    void AwaitUI(IntPtr h)
    {
        int pid;
        GetWindowThreadProcessId(h, out pid);
        DateTime born;
        try
        {
            using (var p = Process.GetProcessById(pid)) born = p.StartTime.ToUniversalTime();
        }
        catch
        {
            return;
        }
        using (var marker = new LaunchMarker(pid, born))
        {
            int fallback = 10;
            while (!done && clock.Elapsed.TotalSeconds < 22)
            {
                Thread.Sleep(paused ? 430 : 135);
                if (done)
                    return;
                if (paused)
                    continue;
                DateTime stamp;
                if (marker.Poll(out stamp))
                {
                    MarkReady("routes", stamp);
                    return;
                }
                if (clock.Elapsed.TotalSeconds >= fallback)
                {
                    fallback += 5;
                    ThreadPool.QueueUserWorkItem(delegate {
                        try
                        {
                            var el = AutomationElement.FromHandle(h);
                            var editor = new PropertyCondition(AutomationElement.ControlTypeProperty,
                                                               ControlType.Edit);
                            if (el.FindFirst(TreeScope.Descendants, editor) != null && !ready && !done &&
                                !paused)
                                MarkReady("editor", DateTime.MinValue);
                        }
                        catch
                        {
                        }
                    });
                }
                if (ready)
                    return;
            }
        }
    }
    static double Seconds(Process p)
    {
        try
        {
            return p.TotalProcessorTime.TotalSeconds;
        }
        catch
        {
            return 0;
        }
    }
    void Meter(IntPtr h)
    {
        int pid;
        GetWindowThreadProcessId(h, out pid);
        using (var me = Process.GetCurrentProcess())
        {
            double start = clock.Elapsed.TotalSeconds, prev = start;
            double self0 = Seconds(me), lastSelf = self0;
            double peak = 0, hostPeak = 0, sum = 0;
            var old = new Dictionary<int, double>();
            bool initial = true;
            while (true)
            {
                if (done)
                    return;
                if (paused)
                {
                    Thread.Sleep(500);
                    continue;
                }
                double now = clock.Elapsed.TotalSeconds;
                double self = Seconds(me);
                double app = 0;
                foreach (var p in Process.GetProcessesByName("ChatGPT"))
                {
                    using (p)
                    {
                        try
                        {
                            if (p.SessionId != me.SessionId ||
                                p.MainModule.FileName.IndexOf(@"\WindowsApps\OpenAI.Codex_",
                                                              StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                            double value = Seconds(p), before;
                            if (old.TryGetValue(p.Id, out before))
                                app += Math.Max(0, value - before);
                            old[p.Id] = value;
                        }
                        catch
                        {
                        }
                    }
                }
                if (!initial && now - prev > .3)
                {
                    double factor = 100.0 / ((now - prev) * Environment.ProcessorCount);
                    peak = Math.Max(peak, (self - lastSelf) * factor);
                    hostPeak = Math.Max(hostPeak, app * factor);
                    sum += app;
                }
                if (done || now >= 7.5)
                {
                    double f = 100.0 / (Math.Max(.1, now - start) * Environment.ProcessorCount);
                    TraceLaunch(String.Format("sample {0:F1}s animation avg={1:F2}% peak={2:F2}% Codex " +
                                              "readable processes avg={3:F2}% peak={4:F2}%",
                                              now - start, (self - self0) * f, peak, sum * f, hostPeak));
                    break;
                }
                initial = false;
                prev = now;
                lastSelf = self;
                Thread.Sleep(1000);
            }
        }
    }
}
