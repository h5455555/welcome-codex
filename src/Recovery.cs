using System;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Threading;
using System.Globalization;
partial class Welcome
{
    const string AppId = "OpenAI.Codex_2p2nqsd0c76g0!App";
    static IntPtr primary;
    static int primaryPid;
    static long primaryBorn;
    static int generation;
    static void Remember(IntPtr h, int pid, long born)
    {
        primary = h;
        primaryPid = pid;
        primaryBorn = born;
        Interlocked.Increment(ref generation);
    }
    static bool RetryAllowed(bool requested, bool exited, bool fresh, bool live, bool cancelled)
    {
        return requested && exited && fresh && !live && !cancelled;
    }
    static bool Running(int pid, long born)
    {
        try
        {
            using (var p = Process.GetProcessById(pid))
            {
                return !p.HasExited && p.StartTime.ToFileTimeUtc() == born;
            }
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch
        {
            return true;
        }
    }
    static bool OtherCodex()
    {
        foreach (var p in Process.GetProcessesByName("ChatGPT"))
        {
            using (p)
            {
                try
                {
                    if (!p.HasExited &&
                        p.MainModule.FileName.IndexOf(@"\WindowsApps\OpenAI.Codex_",
                                                      StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
                catch
                {
                }
            }
        }
        return false;
    }
    static bool Requested(DateTime after, DateTime before, int oldPid, int lookback = 30000)
    {
        var q =
            new EventLogQuery("Microsoft-Windows-AppModel-Runtime/Admin", PathType.LogName,
                              "*[System[EventID=201 and TimeCreated[timediff(@SystemTime) <= " +
                                  lookback.ToString(CultureInfo.InvariantCulture) +
                                  "]]] and *[EventData[Data[@Name='ApplicationName']='" + AppId + "']]");
        q.ReverseDirection = true;
        using (var reader = new EventLogReader(q))
        {
            for (;;)
            {
                using (var ev = reader.ReadEvent())
                {
                    if (ev == null)
                        break;
                    DateTime at = ev.TimeCreated.GetValueOrDefault().ToUniversalTime();
                    if (at >= after && at <= before && Convert.ToInt32(ev.Properties[0].Value) != oldPid)
                        return true;
                }
            }
        }
        return false;
    }
    static void ClosedMain(IntPtr h)
    {
        if (h != primary || h == IntPtr.Zero || test)
            return;
        primary = IntPtr.Zero;
        int pid = primaryPid, token = Interlocked.Increment(ref generation);
        long born = primaryBorn;
        var closed = DateTime.UtcNow;
        ThreadPool.QueueUserWorkItem(delegate {
            try
            {
                for (int i = 0; i < 65 && Running(pid, born); i++)
                {
                    if (token != generation)
                        return;
                    Thread.Sleep(200);
                }
                if (token != generation || Running(pid, born))
                    return;
                var end = DateTime.UtcNow;
                Thread.Sleep(1700);
                if (token != generation || !Requested(closed, end, pid))
                    return;
                if (!RetryAllowed(true, !Running(pid, born), (DateTime.UtcNow - closed).TotalSeconds < 16,
                                  OtherCodex(), token != generation))
                    return;
                TraceLaunch("activation during shutdown; single retry");
                Process.Start("explorer.exe", @"shell:AppsFolder\" + AppId);
            }
            catch (Exception e)
            {
                TraceLaunch("retry skipped " + e.GetType().Name);
            }
        });
    }
    static void CheckRecovery()
    {
        if (!RetryAllowed(true, true, true, false, false) || RetryAllowed(false, true, true, false, false) ||
            RetryAllowed(true, false, true, false, false) || RetryAllowed(true, true, false, false, false) ||
            RetryAllowed(true, true, true, true, false) || RetryAllowed(true, true, true, false, true))
            Environment.Exit(10);
    }
}
