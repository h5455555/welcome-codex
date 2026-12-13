using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
partial class Welcome
{
    static string verified = "";
    static int monitored;
    static long started;
    static bool checkPending;
    static long nextMetric;
    static string metric = "";
    static string Package(int pid)
    {
        try
        {
            using (var p = Process.GetProcessById(pid))
            {
                var path = p.MainModule.FileName;
                var parts = path.Split('\\');
                foreach (var part in parts)
                    if (part.StartsWith("OpenAI.Codex_", StringComparison.OrdinalIgnoreCase))
                        return part.Split('_')[1];
            }
        }
        catch
        {
        }
        return "";
    }
    static void NoteLaunch(int pid)
    {
        if (pid <= 0 || monitored == pid)
            return;
        if (tracking != IntPtr.Zero && IsWindowVisible(tracking) && primaryPid != pid)
            return;
        monitored = pid;
        started = timer.ElapsedMilliseconds;
        checkPending = true;
    }
    static void ObserveFrame(IntPtr h)
    {
        if (h == IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h))
            return;
        Place p;
        R actual;
        int inset, pref;
        if (!ReadPlace(h, out p) || DwmGetWindowAttribute(h, 9, out actual, 16) != 0)
            return;
        if (ReadAttr(h, 37, out inset, 4) != 0 || inset < 0 || inset > 5)
            inset = 1;
        if (ReadAttr(h, 33, out pref, 4) != 0)
            pref = 2;
        bool max = IsZoomed(h);
        if (max || pref == 1)
            inset = 0;
        int w = actual.r - actual.x, ht = actual.b - actual.y;
        int bw = max ? w : p.box.r - p.box.x, bh = max ? ht : p.box.b - p.box.y;
        int cw = w - 2 * inset, ch = ht - 2 * inset;
        if (cw < 250 || ch < 180 || Math.Abs(cw - bw) > 64 || Math.Abs(ch - bh) > 64)
            return;
        string key = (max ? "max" : "normal") + " " + bw + " " + bh + " " + GetDpiForWindow(h) + " " + cw +
                     " " + ch + " " + inset + " " + pref;
        if (key != metric)
        {
            metric = key;
            PerfData.Write("frame-metrics.txt", key);
        }
    }
    static void CheckStack(IntPtr h, int pid)
    {
        var version = Package(pid);
        if (version == "")
            return;
        R r;
        bool match = h != IntPtr.Zero && Match(h) && Bounds(h, out r);
        bool border =
            h != IntPtr.Zero && DwmGetWindowAttribute(h, 9, out r, 16) == 0 && GetDpiForWindow(h) > 0;
        bool files = true;
        foreach (string file in new[] { "WelcomePanel.exe", "WelcomePanel.xaml", "WelcomePlayer.exe",
                                        "sky0.png", "sky1.png", "sky2.png", "RestoreWelcome.exe" })
            if (!File.Exists(PerfData.PathOf(file)))
                files = false;
        string result = version + "|" +
                        (match && border && files ? "ok"
                         : !match                 ? "window"
                         : !border                ? "bounds"
                                                  : "files");
        if (verified != result)
        {
            verified = result;
            PerfData.Write("compatibility.txt", result);
            TraceLaunch("compatibility " + result);
        }
        checkPending = false;
    }
    static void Inspect()
    {
        if (!pluginActive)
            return;
        if (tracking != IntPtr.Zero && IsWindowVisible(tracking) && !IsIconic(tracking))
        {
            int pid;
            GetWindowThreadProcessId(tracking, out pid);
            if (pid != monitored || checkPending || verified == "")
            {
                monitored = pid;
                CheckStack(tracking, pid);
            }
            if (timer.ElapsedMilliseconds >= nextMetric)
            {
                nextMetric = timer.ElapsedMilliseconds + 1500;
                if (GetAsyncKeyState(1) >= 0)
                    ObserveFrame(tracking);
            }
        }
        else if (checkPending && timer.ElapsedMilliseconds - started > 21000)
        {
            try
            {
                using (var p = Process.GetProcessById(monitored))
                {
                    if (!p.HasExited)
                        CheckStack(p.MainWindowHandle, monitored);
                }
            }
            catch
            {
            }
            checkPending = false;
        }
    }
}
