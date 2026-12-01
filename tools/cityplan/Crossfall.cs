using System;
using System.Collections.Generic;
using CityX.World.Plan;

/// <summary>
/// crossfall [seed]: how far the roads tilt sideways. Every 5 m of every road's ribbon, the fall across its carriageway; every junction plate,
/// how far its outline's heights are from one plane. What RoadGrading is for (docs/SUBVERSION_CITY.md, "graded roads").
/// </summary>
public static class Crossfall
{
    public static void Run(int seed)
    {
        PlanWorld w = PlanWorld.For(seed);
        var falls = new List<double>();
        var grades = new List<double>();
        foreach (EdgeGeometry g in w.Geometry.Edges)
        {
            if (g == null || g.Edge.Bridge) continue;
            double t0 = g.TrimA, t1 = g.Length - g.TrimB;
            for (double t = t0 + 2.5; t < t1; t += 5.0)
            {
                Vec2 c = g.A + g.Dir * t, perp = g.Dir.Perp * g.HalfWidth;
                double across = Math.Abs(w.GroundHeight(c.X + perp.X, c.Y + perp.Y) - w.GroundHeight(c.X - perp.X, c.Y - perp.Y));
                falls.Add(across / (2.0 * g.HalfWidth));
                Vec2 a = g.A + g.Dir * (t - 2.5), b = g.A + g.Dir * (t + 2.5);
                grades.Add(Math.Abs(w.GroundHeight(b.X, b.Y) - w.GroundHeight(a.X, a.Y)) / 5.0);
            }
        }
        Report("crossfall of road pieces", falls);
        Report("grade along road pieces", grades);
        var plates = new List<double>();
        foreach (JunctionGeometry j in w.Geometry.Junctions)
        {
            if (j?.Plate == null) continue;
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (Vec2 p in j.Plate)
            {
                double h = w.GroundHeight(p.X, p.Y);
                lo = Math.Min(lo, h);
                hi = Math.Max(hi, h);
            }
            plates.Add(hi - lo);
        }
        Report("height range over a junction plate, m", plates, 1.0);
    }

    private static void Report(string what, List<double> values, double scale = 100.0)
    {
        values.Sort();
        double At(double q) => values[(int)Math.Min(values.Count - 1, q * values.Count)] * scale;
        Console.WriteLine($"{what}: {values.Count}; median {At(0.5):F1}, 75 % {At(0.75):F1}, 90 % {At(0.9):F1}, 99 % {At(0.99):F1}, most {At(1.0):F1}");
    }
}
