using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
partial class Welcome
{
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr h, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);
    class Shortcut : NativeWindow
    {
        public bool registered;
        public void Change(bool use)
        {
            if (use == registered)
                return;
            if (use)
            {
                registered = RegisterHotKey(Handle, 4861, 0x4003, 0x53);
                if (!registered)
                    TraceLaunch("Ctrl Alt S unavailable " + Marshal.GetLastWin32Error());
            }
            else
            {
                UnregisterHotKey(Handle, 4861);
                registered = false;
            }
        }
        protected override void WndProc(ref Message msg)
        {
            if (msg.Msg == 0x312 && msg.WParam.ToInt32() == 4861 && WelcomeOptions.PluginOn() &&
                Match(GetForegroundWindow()))
            {
                try
                {
                    using (var proc = Process.Start(Path.Combine(dir, "WelcomePanel.exe"))) {}
                }
                catch (Exception ex)
                {
                    TraceLaunch(ex.GetType().Name);
                }
            }
            base.WndProc(ref msg);
        }
    }
    static Shortcut shortcut;
    static Callback focusCallback;
    static bool pluginActive;
    static System.Windows.Forms.Timer sync;
    static IntPtr focused;
    static void RefreshShortcut()
    {
        var h = GetForegroundWindow();
        if (focused == h)
            return;
        focused = h;
        shortcut.Change(pluginActive && Match(h));
    }
    static void SyncPlugin()
    {
        bool use = WelcomeOptions.PluginOn();
        if (use != pluginActive)
        {
            pluginActive = use;
            focused = new IntPtr(-1);
            if (!use)
            {
                sampler.Stop();
                tracking = IntPtr.Zero;
                primary = IntPtr.Zero;
                System.Threading.Interlocked.Increment(ref generation);
            }
            else
            {
                IntPtr h = IntPtr.Zero;
                while ((h = FindWindowEx(IntPtr.Zero, h, "Chrome_WidgetWin_1", null)) != IntPtr.Zero)
                    if (IsWindowVisible(h) && Match(h))
                    {
                        ClaimWindow(h);
                        Track(h, false);
                    }
            }
            TraceLaunch("plugin enabled=" + use);
        }
        RefreshShortcut();
        Inspect();
    }
    static void BindPlugin()
    {
        shortcut = new Shortcut();
        shortcut.AssignHandle(dispatcher.Handle);
        focusCallback = delegate(IntPtr hook, uint evt, IntPtr h, int obj, int child, uint thread, uint time)
        {
            RefreshShortcut();
        };
        SetWinEventHook(3, 3, IntPtr.Zero, focusCallback, 0, 0, 0);
        sync = new System.Windows.Forms.Timer { Interval = 950 };
        sync.Tick += (s, e) => SyncPlugin();
        SyncPlugin();
        sync.Start();
    }
    static void CheckPlugin()
    {
        string[] yes = { "[plugins.\"welcome-codex@welcome-codex-local\"]", "enabled = true" };
        string[] no = { "[plugins.\"welcome-codex@welcome-codex-local\"]", "enabled = false",
                        "[plugins.other]", "enabled = true" };
        if (!WelcomeOptions.ParseSwitch(yes) || WelcomeOptions.ParseSwitch(no) ||
            WelcomeOptions.ParseSwitch(new string[0]))
            Environment.Exit(4);
        if (!WelcomeOptions.PluginOn())
            Environment.Exit(5);
        var host = new Control();
        var testkey = new Shortcut();
        testkey.AssignHandle(host.Handle);
        testkey.Change(true);
        if (!testkey.registered)
            Environment.Exit(6);
        testkey.Change(false);
        var copy = WelcomeOptions.FileName;
        try
        {
            WelcomeOptions.FileName = Path.Combine(dir, "panel-" + Guid.NewGuid().ToString("N") + ".tmp");
            var opts = new WelcomeOptions { Text = "你好 Codex", Theme = 1,       Speed = 2,     Font = 1,
                                            Power = 1,           Enabled = false, Motion = false };
            opts.Save();
            var read = WelcomeOptions.Load();
            if (read.Text != opts.Text || read.Enabled || read.Motion || read.Power != 1 || read.Speed != 2 ||
                read.Theme != 1)
                Environment.Exit(7);
        }
        finally
        {
            File.Delete(WelcomeOptions.FileName);
            WelcomeOptions.FileName = copy;
        }
    }
}
