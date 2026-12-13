using System;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;
partial class Welcome
{
    sealed class Ink
    {
        public readonly System.Windows.Shapes.Path shape =
            new System.Windows.Shapes.Path { Fill = Brushes.White };
        sealed class Span
        {
            public Point a, b;
            public double start, len, r1, r2, weight, fadeA, fadeB;
        }
        readonly List<Span> parts = new List<Span>();
        public Point tip;
        public double Length, exit, contact;
        double previous = -1;
        public Ink(string data, bool joinLeft, bool joinRight)
        {
            int index = 0;
            foreach (var fig in Geometry.Parse(data)
                         .GetFlattenedPathGeometry(.085, ToleranceType.Absolute)
                         .Figures)
            {
                var points = new List<Point> { fig.StartPoint };
                var distance = new List<double> { 0 };
                double length = 0;
                foreach (var seg in fig.Segments)
                {
                    var poly = seg as PolyLineSegment;
                    var pts = poly == null ? new PointCollection { ((LineSegment)seg).Point } : poly.Points;
                    foreach (Point b in pts)
                    {
                        Point a = points[points.Count - 1];
                        Vector v = b - a;
                        if (v.Length < .001)
                            continue;
                        int n = (int)Math.Ceiling(v.Length / 2.5);
                        for (int k = 1; k <= n; k++)
                        {
                            points.Add(a + v * ((double)k / n));
                            length += v.Length / n;
                            distance.Add(length);
                        }
                    }
                }
                if (length <= 0)
                    continue;
                if (Math.Abs(points[points.Count - 1].Y - 52) < .001)
                    exit = points[points.Count - 1].X;
                if (index > 0)
                    Length += 9; // lift for a dot, crossbar, or a second stroke
                bool enter = index == 0 && joinLeft, leave = index == 0 && joinRight;
                double pressure = enter ? 1.04 : .30, alpha = enter ? 1 : 0;
                for (int j = 1; j < points.Count; j++)
                {
                    Point a = points[j - 1], b = points[j];
                    Vector v = b - a;
                    double len = v.Length, d = distance[j], tail = length - d;
                    double heavy = Ease((v.Y / len + .14) / 1.08);
                    double natural = .92 + 2.13 * heavy + .15 * Math.Sin(d * .17);
                    double r = pressure + (natural - pressure) * (1 - Math.Exp(-len / 1.7));
                    double fade = (enter ? 1 : Ease(d / 5)) * (leave ? 1 : Ease(tail / 6));
                    r = r * Ease(d / 6) + (enter ? 1.04 : .28) * (1 - Ease(d / 6));
                    r = r * Ease(tail / 9) + (leave ? 1.04 : .19) * (1 - Ease(tail / 9));
                    if (length < 5)
                    {
                        r = pressure = 2.62;
                        fade = 0;
                    }
                    double weight = len * (.87 + .24 * heavy + .18 * (1 - fade));
                    parts.Add(new Span { a = a, b = b, r1 = pressure, r2 = r, len = len, start = Length,
                                         weight = weight, fadeA = alpha, fadeB = fade });
                    Length += weight;
                    pressure = r;
                    alpha = fade;
                }
                index++;
            }
        }
        static void Dot(StreamGeometryContext g, Point p, double r)
        {
            g.BeginFigure(p - new Vector(r, 0), true, true);
            g.ArcTo(p + new Vector(r, 0), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
            g.ArcTo(p - new Vector(r, 0), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
        }
        public void Write(double fraction)
        {
            if (previous == fraction)
                return;
            previous = fraction;
            contact = 0;
            if (fraction <= 0)
            {
                shape.Data = null;
                return;
            }
            var geo = new StreamGeometry { FillRule = FillRule.Nonzero };
            using (var g = geo.Open())
            {
                foreach (var s in parts)
                {
                    double u = Math.Min(1, (fraction * Length - s.start) / s.weight);
                    if (u <= 0)
                        break;
                    var n = new Vector(s.a.Y - s.b.Y, s.b.X - s.a.X) / s.len;
                    Point b = s.a + (s.b - s.a) * u;
                    tip = b;
                    double r = s.r1 + (s.r2 - s.r1) * u;
                    contact = s.fadeA + u * (s.fadeB - s.fadeA);
                    g.BeginFigure(s.a + n * s.r1, true, true);
                    g.LineTo(s.a - n * s.r1, true, false);
                    g.LineTo(b - n * r, true, false);
                    g.LineTo(b + n * r, true, false);
                    Dot(g, s.a, s.r1);
                    if (u < 1)
                    {
                        Dot(g, b, r);
                        break;
                    }
                }
            }
            geo.Freeze();
            shape.Data = geo;
        }
    }
}
