using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
partial class Welcome
{
    // Each lowercase stroke starts at (0,52). Its exit is the next letter's origin.
    // Capitals have a free entry and a connecting exit. Second figures are pen lifts.
    static readonly Dictionary<char, string> alphabet = new Dictionary<char, string> {
        { 'a', "M0 52 Q10 38 23 39 C9 34 -7 80 10 66 Q12 65 16 62 L30 37 C14 75 29 73 44 52" },
        { 'b', "M0 52 C37 15 28 -13 15 18 C-12 80 12 79 25 53 C37 29 9 34 14 51 Q17 64 39 52" },
        { 'c', "M0 52 C18 23 28 48 17 46 C16 33 -4 53 0 64 Q6 78 34 52" },
        { 'd', "M0 52 Q10 38 23 39 C9 34 -7 80 10 66 Q12 65 16 62 C57 7 46 -9 35 17 C9 80 30 75 49 52" },
        { 'e', "M0 52 C27 44 16 26 5 41 C-12 64 6 82 29 52" },
        { 'f', "M0 52 C43 12 30 -13 16 17 C5 40 -4 94 -14 94 C-27 94 -10 64 9 52 Q19 61 32 52" },
        { 'g',
          "M0 52 Q10 38 23 39 C9 34 -7 80 10 66 Q12 65 16 62 L30 37 C18 74 5 103 -9 95 C-19 86 22 70 42 52" },
        { 'h', "M0 52 C37 15 28 -12 16 16 L-4 68 C25 20 32 37 22 56 Q13 81 43 52" },
        { 'i', "M0 52 L11 38 C-8 80 11 72 28 52 M17 22 L16 24" },
        { 'j', "M0 52 L12 38 C-1 81 -13 100 -23 93 C-32 84 4 69 26 52 M18 22 L17 24" },
        { 'k', "M0 52 C37 15 28 -12 16 16 L-4 68 C30 17 38 47 9 53 Q16 82 40 52" },
        { 'l', "M0 52 C35 13 26 -8 13 13 C0 34 -20 96 21 52" },
        { 'm', "M0 52 L7 39 L-3 68 C17 30 30 29 19 57 L15 68 C40 22 46 39 37 57 Q30 82 58 52" },
        { 'n', "M0 52 L9 38 L-2 68 C28 19 34 39 24 57 Q17 82 45 52" },
        { 'o', "M0 52 C-14 82 13 70 18 49 C21 31 2 36 0 52 C-2 61 15 63 32 52" },
        { 'p', "M0 52 L10 37 L-10 93 C4 51 20 31 29 40 C39 55 8 83 8 61 Q24 69 45 52" },
        { 'q', "M0 52 Q10 38 23 39 C9 34 -7 80 10 66 Q12 65 16 62 L30 37 Q4 117 17 89 Q21 67 43 52" },
        { 'r', "M0 52 C24 27 3 29 9 41 Q11 45 23 40 C8 75 22 74 39 52" },
        { 's', "M0 52 Q9 44 16 33 C9 49 32 63 8 68 C-1 70 -5 62 4 62 Q16 74 35 52" },
        { 't', "M0 52 L22 14 C2 56 -9 94 32 52 M-1 34 Q14 36 30 32" },
        { 'u', "M0 52 L12 38 C-10 85 14 72 30 38 Q10 90 45 52" },
        { 'v', "M0 52 L10 38 C0 84 21 71 33 43 Q34 31 29 39 Q25 54 45 52" },
        { 'w',
          "M0 52 Q10 45 16 33 C12 51 5 68 14 68 Q22 68 32 43 C20 83 46 70 50 42 Q50 31 46 39 Q42 53 60 52" },
        { 'x', "M0 52 Q11 24 18 54 Q23 80 38 52 M35 37 Q13 60 -1 70" },
        { 'y', "M0 52 L12 38 C-10 85 14 72 30 38 C17 80 6 102 -10 95 C-20 86 22 70 44 52" },
        { 'z', "M0 52 Q15 31 28 40 L2 65 C34 46 16 99 -4 96 C-25 93 25 67 42 52" },
        { 'A', "M0 61 C-16 72 -9 82 10 59 Q33 20 52 8 C38 45 23 93 64 52 M5 49 L53 43" },
        { 'B', "M4 31 C-5 15 32 3 46 12 C69 25 27 42 16 39 C62 26 51 76 10 67 Q-1 64 9 57 L29 12 M12 66 " +
               "Q39 78 61 52" },
        { 'C', "M43 25 C66 -6 23 6 7 37 C-14 79 20 79 53 52" },
        { 'D', "M7 29 C-12 11 44 -3 51 25 C61 64 1 82 4 59 L24 13 M8 66 Q39 75 65 52" },
        { 'E', "M41 22 C60 -5 1 12 15 32 Q20 38 31 33 C-23 45 -1 93 50 52" },
        { 'F', "M-2 26 C-7 4 37 20 57 8 M31 15 C19 44 3 89 -9 66 Q-14 55 4 52 Q25 60 46 52 M3 40 L39 35" },
        { 'G', "M44 25 C68 -6 22 5 6 39 C-11 78 14 79 39 41 C25 93 3 106 -5 91 Q-10 81 54 52" },
        { 'H', "M-2 29 C9 12 31 -8 18 25 L0 69 M1 47 Q26 38 46 38 M54 9 C28 65 28 88 65 52" },
        { 'I', "M5 23 Q15 11 45 10 M31 12 C16 36 12 78 -3 68 Q-11 60 4 60 Q21 74 40 52" },
        { 'J', "M13 23 Q26 8 53 11 M40 12 C22 56 15 96 -7 83 C-23 70 24 67 50 52" },
        { 'K', "M-2 29 C9 12 31 -8 18 25 L0 69 M55 10 Q25 37 11 42 C33 36 27 95 58 52" },
        { 'L', "M1 46 C49 14 39 -8 22 16 C11 32 9 72 -6 69 C-14 66 -3 57 11 62 Q37 76 54 52" },
        { 'M', "M-4 31 C26 -2 28 1 2 68 Q27 26 49 10 L29 66 Q60 17 76 10 C56 53 50 91 86 52" },
        { 'N', "M-3 30 Q32 -11 16 26 L0 68 M22 11 L33 65 Q46 17 61 9 C41 44 38 81 68 52" },
        { 'O', "M37 17 C15 -3 -19 69 11 69 C41 69 61 9 35 10 C13 11 18 68 58 52" },
        { 'P', "M-2 30 C-12 11 41 0 49 18 C61 45 6 54 15 39 M25 13 L2 68 Q21 56 48 52" },
        { 'Q', "M37 17 C15 -3 -19 69 11 69 C41 69 61 9 35 10 Q22 12 21 23 M5 56 C23 42 32 92 59 52" },
        { 'R', "M-3 30 C-12 11 41 0 49 18 C61 45 6 54 15 39 M25 13 L2 68 M14 41 C35 32 27 96 58 52" },
        { 'S', "M40 25 C62 -7 0 12 13 31 C20 42 41 44 29 60 C13 82 -17 61 2 56 Q24 79 49 52" },
        { 'T', "M-3 29 C0 5 38 18 62 8 M34 15 C17 52 3 96 51 52" },
        { 'U', "M-4 26 C28 -3 18 14 5 44 C-13 92 26 67 51 12 C30 62 29 88 64 52" },
        { 'V', "M-3 24 C29 -5 12 15 5 67 Q22 62 51 16 C62 -3 27 38 55 52" },
        { 'W', "M-4 25 C23 -2 18 13 6 51 C-4 92 24 56 39 22 C17 99 61 65 71 18 C76 -1 51 51 82 52" },
        { 'X', "M-2 25 C24 -7 17 24 24 49 Q32 85 59 52 M56 9 L-2 69" },
        { 'Y', "M-2 24 C27 -6 11 19 2 45 C-5 74 26 56 49 11 C32 64 10 111 -9 91 Q-17 81 57 52" },
        { 'Z', "M-1 27 Q8 11 53 11 L-2 67 C17 55 37 83 58 52 M9 41 L42 37" }
    };
    sealed class Segment
    {
        public Ink pen;
        public TextBlock type;
        public double start, length, x;
    }
    readonly List<Segment> run = new List<Segment>();
    double extent;
    void Script()
    {
        var canvas = new Canvas { Height = 108 };
        double x = 26;
        var it = StringInfo.GetTextElementEnumerator(prefs.Text);
        var tokens = new List<string>();
        while (it.MoveNext())
            tokens.Add(it.GetTextElement());
        for (int i = 0; i < tokens.Count; i++)
        {
            string ch = tokens[i], path;
            if (string.IsNullOrWhiteSpace(ch))
            {
                if (i == 0 || !string.IsNullOrWhiteSpace(tokens[i - 1]))
                {
                    x += 27;
                    extent += 44;
                }
                else
                {
                    x += 10;
                }
                continue;
            }
            var piece = new Segment { x = x, start = extent };
            if (ch.Length == 1 && alphabet.TryGetValue(ch[0], out path))
            {
                bool linked = i > 0 && IsLatin(tokens[i - 1]) && char.IsLower(ch[0]);
                bool more = i + 1 < tokens.Count && IsLatin(tokens[i + 1]) && char.IsLower(tokens[i + 1][0]);
                var pen = new Ink(path, linked, more);
                piece.pen = pen;
                piece.length = 26 + .72 * pen.Length;
                Canvas.SetLeft(pen.shape, x);
                canvas.Children.Add(pen.shape);
                x += pen.exit + (more ? 0 : 5);
            }
            else
            {
                var text =
                    new TextBlock { Text = ch, Foreground = Brushes.White,
                                    FontFamily = new FontFamily("Segoe Script, KaiTi, Microsoft YaHei UI"),
                                    FontSize = 47 };
                text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                bool punctuation = char.IsPunctuation(ch, 0);
                if (punctuation)
                    x -= 5;
                Canvas.SetLeft(text, x);
                Canvas.SetTop(text, (punctuation ? 52 : 47) - text.DesiredSize.Height * .5);
                canvas.Children.Add(text);
                piece.type = text;
                piece.length = 68;
                x += text.DesiredSize.Width + 3;
            }
            extent += piece.length;
            run.Add(piece);
        }
        canvas.Width = x + 19;
        canvas.RenderTransform =
            new RotateTransform(-Math.Min(3, 1650 / canvas.Width), canvas.Width * .5, 53);
        var box =
            new Viewbox { Child = canvas, Width = Math.Min(678, canvas.Width * .84),
                          Margin = new Thickness(0, unit * .10, 0, 0),
                          Effect = new DropShadowEffect { BlurRadius = 9, Opacity = .23, ShadowDepth = 2 } };
        box.RenderTransform = lift;
        group.Children.Add(box);
        AttachNib(canvas);
    }
    static bool IsLatin(string s)
    {
        return s.Length == 1 && alphabet.ContainsKey(s[0]);
    }
    void WriteScript(double t)
    {
        double now = extent * (t - .78) / 4.78;
        foreach (var piece in run)
        {
            double p = Math.Max(0, Math.Min(1, (now - piece.start) / piece.length));
            if (piece.pen == null)
            {
                piece.type.Opacity = Ease(p);
                continue;
            }
            var pen = piece.pen;
            pen.Write(p);
            if (prefs.Glow && p > 0 && p < 1)
            {
                Canvas.SetLeft(pointLight, piece.x + pen.tip.X - 15);
                Canvas.SetTop(pointLight, pen.tip.Y - 15);
                pointLight.Opacity = .82 * pen.contact;
            }
        }
    }
}
