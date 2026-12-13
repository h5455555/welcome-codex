using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
class RestoreWelcome
{
    static readonly string[] names = { "WelcomePanel.xaml", "WelcomePlayer.exe", "WelcomePanel.exe",
                                       "WelcomeHost.exe",   "sky0.png",          "sky1.png",
                                       "sky2.png" };
    static string[] expected;
    static string root = PerfData.Base;
    static string source = Path.Combine(root, "previous");
    static void Verify(string folder)
    {
        for (int i = 0; i < names.Length; i++)
        {
            if (PerfData.FileHash(Path.Combine(folder, names[i])) != expected[i])
                throw new IOException("上版文件缺失或校验失败，已取消回滚。");
        }
    }
    static Process Local(string name)
    {
        var path = Path.Combine(root, name + ".exe");
        foreach (var proc in Process.GetProcessesByName(name))
        {
            try
            {
                if (String.Equals(proc.MainModule.FileName, path, StringComparison.OrdinalIgnoreCase))
                    return proc;
            }
            catch
            {
            }
            proc.Dispose();
        }
        return null;
    }
    static void Revert(string destination, string keep)
    {
        Directory.CreateDirectory(keep);
        int written = 0;
        try
        {
            foreach (var f in names)
            {
                var tmp = Path.Combine(keep, f + ".new");
                File.Copy(Path.Combine(source, f), tmp);
                File.Replace(tmp, Path.Combine(destination, f), Path.Combine(keep, f));
                written++;
            }
            Verify(destination);
        }
        catch
        {
            for (int i = written - 1; i >= 0; i--)
                File.Copy(Path.Combine(keep, names[i]), Path.Combine(destination, names[i]), true);
            throw;
        }
    }
    [STAThread]
    static int Main(string[] args)
    {
        bool check = args.Length == 1 && args[0] == "/verify";
        bool simulation = args.Length == 1 && args[0] == "/rehearse";
        bool fromPanel = args.Length == 1 && args[0] == "/panel";
        try
        {
            expected = File.ReadAllLines(Path.Combine(source, "sha256.txt"));
            if (expected.Length != names.Length)
                throw new IOException("无效的备份清单。");
            Verify(source);
            if (check)
                return 0;
            if (simulation)
            {
                string temp = Path.Combine(root, "rollback-simulation-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(temp);
                foreach (var f in names)
                    File.Copy(Path.Combine(root, f), Path.Combine(temp, f));
                Revert(temp, Path.Combine(temp, "saved"));
                Verify(temp);
                return 0;
            }
            if (!fromPanel &&
                MessageBox.Show("回滚到上次更新前的版本？已保存的个人设置和窗口记录会保留。",
                                "Welcome Codex 启动动画", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return 0;
            using (var panel =
                       Local("WelcomePanel")) if (panel != null &&
                                                  !panel.WaitForExit(
                                                      3000)) throw new IOException("请关闭设置面板后重试。");
            using (var player = Local(
                       "WelcomePlayer")) if (player != null &&
                                             !player.WaitForExit(
                                                 30000)) throw new IOException("动画仍在播放，请稍后重试。");
            using (var host = Local("WelcomeHost"))
            {
                if (host != null)
                {
                    using (var stop = EventWaitHandle.OpenExisting(@"Local\WelcomeCodexRollbackSignal"))
                        stop.Set();
                    if (!host.WaitForExit(5000))
                        throw new IOException("助手未退出，本次未替换文件。");
                }
            }
            try
            {
                Revert(root,
                       Path.Combine(root, "before-rollback-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")));
            }
            finally
            {
                using (var child = Process.Start(Path.Combine(root, "WelcomeHost.exe"), "/login")) {}
            }
            MessageBox.Show("已恢复上一版启动动画，个人设置已保留。", "Welcome Codex 启动动画");
            return 0;
        }
        catch (Exception e)
        {
            if (!simulation && !check)
                MessageBox.Show(e.Message, "Welcome Codex · 回滚未完成");
            return 1;
        }
    }
}
