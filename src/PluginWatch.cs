using System;
using System.Windows.Forms;
using System.Diagnostics.Eventing.Reader;
using System.IO;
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
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr h, uint cmd);
    static bool MainFrame(IntPtr owner, int style, int extra)
    {
        const int child = 0x40000000, resize = 0x40000, tool = 0x80, noactivate = 0x08000000;
        return owner == IntPtr.Zero && (style & child) == 0 && (style & resize) != 0 &&
               (extra & (tool | noactivate)) == 0;
    }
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
    static bool test = false;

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
    static string dir = AppDomain.CurrentDomain.BaseDirectory;
    static readonly HashSet<string> sent = new HashSet<string>();
    static EventLogWatcher watcher;
    static Control dispatcher;
    static int session;
    static void Warm(int pid)
    {
        if (!pluginActive || !WelcomeOptions.PluginOn())
            return;
        NoteLaunch(pid);
        if (!WelcomeOptions.Load().Enabled)
            return;
        try
        {
            using (var p = Process.GetProcessById(pid))
            {
                if (p.SessionId != session || p.ProcessName != "ChatGPT" ||
                    p.MainModule.FileName.IndexOf(@"\WindowsApps\OpenAI.Codex_",
                                                  StringComparison.OrdinalIgnoreCase) < 0)
                    return;
                long born = p.StartTime.ToFileTimeUtc();
                long existing;
                if (launches.TryGetValue(pid, out existing) && existing == born)
                    return;
                string key = pid + "-" + born;
                if (!sent.Add(key))
                    return;
                try
                {
                    var info = new ProcessStartInfo(Path.Combine(dir, "WelcomePlayer.exe"),
                                                    "/pid " + pid + " " + born) { UseShellExecute = false,
                                                                                  WorkingDirectory = dir };
                    using (var child = Process.Start(info))
                    {
                        TraceLaunch("animation prepared for pid=" + pid);
                    }
                }
                catch
                {
                    sent.Remove(key);
                    throw;
                }
            }
        }
        catch (ArgumentException)
        {
        }
        catch (Exception e)
        {
            TraceLaunch("prepare skipped " + e.GetType().Name);
        }
    }
    static void Event(IntPtr hook, uint evt, IntPtr h, int obj, int child, uint thread, uint time)
    {
        if (!pluginActive || obj != 0 || child != 0 || h == IntPtr.Zero)
            return;
        if (evt == 0x8001 || evt == 0x8003)
        {
            ForgetWindow(h);
            ClosedMain(h);
            return;
        }
        R r;
        if (!Match(h) || !Bounds(h, out r))
            return;
        int pid;
        GetWindowThreadProcessId(h, out pid);
        Warm(pid);
        if (evt == 0x8002 && IsWindowVisible(h))
            Track(h, ClaimWindow(h));
    }
    static void OnLaunch(object sender, EventRecordWrittenEventArgs args)
    {
        try
        {
            using (var ev = args.EventRecord)
            {
                if (ev == null)
                    return;
                int pid = Convert.ToInt32(ev.Properties[0].Value);
                dispatcher.BeginInvoke(new Action(delegate { Warm(pid); }));
            }
        }
        catch (Exception ex)
        {
            TraceLaunch("preload event skipped " + ex.GetType().Name);
        }
    }
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "/measure")
        {
            SetProcessDPIAware();
            IntPtr candidate = IntPtr.Zero;
            while ((candidate = FindWindowEx(IntPtr.Zero, candidate, "Chrome_WidgetWin_1", null)) !=
                   IntPtr.Zero)
            {
                if (!IsWindowVisible(candidate) || !Match(candidate) || IsIconic(candidate))
                    continue;
                int id;
                GetWindowThreadProcessId(candidate, out id);
                ObserveFrame(candidate);
                CheckStack(candidate, id);
                return;
            }
            Environment.Exit(12);
            return;
        }
        if (args.Length == 1 && args[0] == "/layout-test")
        {
            SetProcessDPIAware();
            LayoutTest();
            return;
        }
        if (args.Length == 1 && args[0] == "/check-plugin")
        {
            CheckPlugin();
            return;
        }
        bool first;
        using (var mutex = new Mutex(true, @"Local\WelcomeCodexPluginWatcher", out first))
        {
            if (!first)
                return;
            TrackStart();
            session = Process.GetCurrentProcess().SessionId;
            dispatcher = new Control();
            var handle = dispatcher.Handle;
            callback = Event;
            if (SetWinEventHook(0x8000, 0x8003, IntPtr.Zero, callback, 0, 0, 2) == IntPtr.Zero)
                Environment.Exit(3);
            BindPlugin();
            try
            {
                var filter = new EventLogQuery(
                    "Microsoft-Windows-AppModel-Runtime/Admin", PathType.LogName,
                    "*[System[EventID=201]] and *[EventData[Data[@Name='ApplicationName']='" + AppId + "']]");
                watcher = new EventLogWatcher(filter);
                watcher.EventRecordWritten += OnLaunch;
                watcher.Enabled = true;
                TraceLaunch("watching window and launch events");
            }
            catch (Exception ex)
            {
                TraceLaunch("window monitoring only: " + ex.GetType().Name);
            }
            using (var stop = new EventWaitHandle(false, EventResetMode.AutoReset,
                                                  @"Local\WelcomeCodexRollbackSignal"))
            {
                sync.Tick += (s, e) =>
                {
                    if (stop.WaitOne(0))
                        Application.ExitThread();
                };
                Application.Run();
            }
        }
    }
}
