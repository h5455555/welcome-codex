using System;
using System.IO;
using System.Text;
class WelcomeOptions
{
    public string Text = "Welcome to Codex";
    public int Theme, Font, Speed, Power;
    public bool Enabled = true, Glow = true, Motion = true;
    public bool Signature
    {
        get {
            return Font == 0 && System.Text.RegularExpressions.Regex.IsMatch(Text, "[A-Za-z]");
        }
    }
    public static string Folder = AppDomain.CurrentDomain.BaseDirectory;
    public static string FileName = Path.Combine(Folder, "welcome-settings.ini");
    static int Choice(string input)
    {
        int n;
        return int.TryParse(input, out n) && n >= 0 && n <= 2 ? n : 0;
    }
    public static WelcomeOptions Load()
    {
        var o = new WelcomeOptions();
        try
        {
            foreach (string line in File.ReadAllLines(FileName))
            {
                int i = line.IndexOf('=');
                if (i < 0)
                    continue;
                string value = line.Substring(i + 1).Trim();
                switch (line.Substring(0, i))
                {
                case "text":
                    if (value.Length > 0 && value.Length <= 32)
                        o.Text = value;
                    break;
                case "theme":
                    o.Theme = Choice(value);
                    break;
                case "font":
                    o.Font = Choice(value);
                    break;
                case "speed":
                    o.Speed = Choice(value);
                    break;
                case "power":
                    o.Power = Choice(value);
                    break;
                case "enabled":
                    o.Enabled = value == "1";
                    break;
                case "glow":
                    o.Glow = value == "1";
                    break;
                case "motion":
                    o.Motion = value == "1";
                    break;
                }
            }
        }
        catch (IOException)
        {
        }
        return o;
    }
    public void Save()
    {
        var tmp = FileName + ".new";
        File.WriteAllLines(tmp,
                           new[] { "text=" + Text, "theme=" + Theme, "font=" + Font, "speed=" + Speed,
                                   "power=" + Power, "enabled=" + (Enabled ? 1 : 0), "glow=" + (Glow ? 1 : 0),
                                   "motion=" + (Motion ? 1 : 0) },
                           Encoding.UTF8);
        if (File.Exists(FileName))
            File.Replace(tmp, FileName, null);
        else
            File.Move(tmp, FileName);
    }
    static string config = Path.Combine(
        Environment.GetEnvironmentVariable("CODEX_HOME") ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex"),
        "config.toml");
    static DateTime modified;
    static bool last;
    internal static bool ParseSwitch(string[] lines)
    {
        bool here = false;
        foreach (string raw in lines)
        {
            var l = raw.Trim();
            if (l.StartsWith("["))
                here = l == "[plugins.\"welcome-codex@welcome-codex-local\"]" ||
                       l == "[plugins.'welcome-codex@welcome-codex-local']";
            if (here && l.StartsWith("enabled"))
                return l.Split('#') [0].Replace(" ", "").Replace("\t", "") == "enabled=true";
        }
        return false;
    }
    public static bool PluginOn()
    {
        try
        {
            DateTime at = File.GetLastWriteTimeUtc(config);
            if (at != modified)
            {
                last = ParseSwitch(File.ReadAllLines(config));
                modified = at;
            }
            return last;
        }
        catch (IOException)
        {
            return last;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
