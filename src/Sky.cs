using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

class Sky
{
    static double G(double a)
    {
        return Math.Exp(-a * a);
    }
    static int B(double c)
    {
        return (int)Math.Max(0, Math.Min(255, c));
    }
    static void Main()
    {
        int w = 1920, h = 1080;
        for (int k = 0; k < 3; k++)
        {
            var data = new int[w * h];
            var rand = new Random(42);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    double x = i / (double)w, y = j / (double)h;
                    double u = x + .43 * y + .045 * Math.Sin(y * 6 + x * 4), v = y - .12 * Math.Sin(x * 6);
                    double a = G((u - .39) / .275) * G((y + .075) / .72),
                           b = G((x - 1.1) / .23) * G((y - 1) / .45);
                    double f = y - .71 - .27 * Math.Sin(5 * x + .08) + .18 * x;
                    double t = G(f / .19) * (.45 + .55 * Math.Cos(f * 16)) + .27 * G(f / .015);
                    double s = G((v + .06) / .085) * G((x - .83) / .23);
                    double haze = G((u - .37) / .35) * G((y - .33) / .7);
                    double noise = (rand.NextDouble() - .5) * 5 +
                                   (.8 * Math.Sin(160 * u + 5 * v) + Math.Sin(240 * u + 12 * v) +
                                    Math.Sin(460 * u + 7 * v)) *
                                       haze * 1.6;
                    double r = 9 + 49 * x + 210 * a + 136 * b + 47 * t + 75 * s + 35 * haze;
                    double g = 64 + 17 * y - 39 * x + 142 * a + 112 * b + 39 * t + 63 * s + 48 * haze;
                    double z = 207 + 36 * a + 47 * b + 35 * t + 42 * s + 28 * haze;
                    if (k == 1)
                    {
                        double d = y - .66 - .23 * Math.Cos(x * 5.1 + .4), l = G(d / .15) + .45 * G(d / .008);
                        r = 5 + 23 * l + 40 * b;
                        g = 12 + 80 * l + 40 * a + 50 * b;
                        z = 34 + 105 * l + 68 * a + 101 * b;
                        if (rand.NextDouble() < .0005)
                            noise += rand.NextDouble() * 155;
                    }
                    if (k == 2)
                    {
                        double d = y - .93 + .77 * x + .13 * Math.Sin(5 * x),
                               l = G(d / .23) + .25 * G(d / .025);
                        r = 78 + 96 * x + 84 * l + 98 * a;
                        g = 37 + 67 * x + 71 * l + 73 * a;
                        z = 154 + 60 * a + 46 * l - 46 * x;
                    }
                    data[j * w + i] = (B(r + noise) << 16) | (B(g + noise) << 8) | B(z + noise);
                }
            using (var im = new Bitmap(w, h, PixelFormat.Format32bppRgb))
            {
                var bits = im.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, im.PixelFormat);
                Marshal.Copy(data, 0, bits.Scan0, data.Length);
                im.UnlockBits(bits);
                im.Save("sky" + k + ".png", ImageFormat.Png);
            }
        }
    }
}
