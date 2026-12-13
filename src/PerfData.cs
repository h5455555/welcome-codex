using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
class PerfData
{
    public static readonly string Base = AppDomain.CurrentDomain.BaseDirectory;
    public static string PathOf(string name)
    {
        return Path.Combine(Base, name);
    }
    public static string Read(string name)
    {
        try
        {
            return File.ReadAllText(PathOf(name)).Trim();
        }
        catch
        {
            return "";
        }
    }
    public static void Write(string name, string value)
    {
        string path = PathOf(name), tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, value);
            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
        }
        catch
        {
            try
            {
                File.Delete(tmp);
            }
            catch
            {
            }
        }
    }
    public static List<double> Samples()
    {
        var numbers = new List<double>();
        foreach (var part in Read("startup-times.txt").Split(' '))
        {
            double x;
            if (double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out x) && x >= 2 &&
                x <= 20)
                numbers.Add(x);
        }
        while (numbers.Count > 7)
            numbers.RemoveAt(0);
        return numbers;
    }
    public static double Typical(List<double> a)
    {
        if (a.Count == 0)
            return 9;
        var b = a.ToArray();
        Array.Sort(b);
        int mid = b.Length / 2;
        double median = (b[mid] + b[(b.Length - 1) / 2]) * .5;
        return Math.Max(5, Math.Min(15, median));
    }
    public static void Record(double x)
    {
        if (x < 2 || x > 20 || Double.IsNaN(x))
            return;
        var a = Samples();
        a.Add(x);
        if (a.Count > 7)
            a.RemoveAt(0);
        Write("startup-times.txt",
              String.Join(" ", a.ConvertAll(v => v.ToString("F3", CultureInfo.InvariantCulture))));
    }
    public static string FileHash(string path)
    {
        using (var hash = SHA256.Create()) using (var f = File.OpenRead(path)) return BitConverter
            .ToString(hash.ComputeHash(f))
            .Replace("-", "");
    }
    public static string Fingerprint(string version, int w, int h, uint dpi, WelcomeOptions o)
    {
        string source = version + "|" + w + "|" + h + "|" + dpi + "|" + o.Text + "|" + o.Theme + "|" +
                        o.Motion + "|" + o.Font + "|" +
                        File.GetLastWriteTimeUtc(PathOf("sky" + o.Theme + ".png")).Ticks;
        using (var hash = SHA256.Create()) return BitConverter
            .ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(source)))
            .Replace("-", "");
    }
}
