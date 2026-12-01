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

    /// <summary>graded [seed]: the graded ground against the land: how far it is cut and filled, and how steep the banks beside the roads are.</summary>
    public static void Graded(int seed)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        PlanWorld w = PlanWorld.For(seed);
        Console.WriteLine($"plan in {clock.Elapsed.TotalSeconds:F1} s");
        var cut = new List<double>();
        var bank = new List<double>();
        var grades = new List<double>();
        foreach (EdgeGeometry g in w.Geometry.Edges)
        {
            if (g == null || g.Edge.Bridge) continue;
            double t0 = g.TrimA, t1 = g.Length - g.TrimB;
            for (double t = t0 + 2.5; t < t1; t += 5.0)
            {
                Vec2 c = g.A + g.Dir * t;
                cut.Add(Math.Abs(w.GroundHeight(c.X, c.Y) - w.Fields.RawHeight(c.X, c.Y)));
                Vec2 a = g.A + g.Dir * (t - 2.5), b = g.A + g.Dir * (t + 2.5);
                grades.Add(Math.Abs(w.GroundHeight(b.X, b.Y) - w.GroundHeight(a.X, a.Y)) / 5.0);
                double lot = g.HalfWidth + w.Data.Config.SidewalkWidth;
                foreach (double side in new[] { -1.0, 1.0 })
                {
                    Vec2 p = c + g.Dir.Perp * (side * (lot + 1.0)), q = c + g.Dir.Perp * (side * (lot + 6.0));
                    bank.Add(Math.Abs(w.GroundHeight(q.X, q.Y) - w.GroundHeight(p.X, p.Y)) / 5.0);
                }
            }
        }
        Report("the road's middle off the land, m", cut, 1.0);
        Report("grade along graded road pieces", grades);
        Report("slope of the bank past the lot line", bank);
        // Steps in the ground: two points a metre apart, over the middle of the city.
        var steps = new List<(double step, double x, double z)>();
        for (double x = -1500.0; x < 1500.0; x += 1.7)
        {
            for (double z = -1500.0; z < 1500.0; z += 2.3)
            {
                double step = Math.Max(Math.Abs(w.GroundHeight(x + 1.0, z) - w.GroundHeight(x, z)), Math.Abs(w.GroundHeight(x, z + 1.0) - w.GroundHeight(x, z)));
                if (step > 1.2) steps.Add((step, x, z));
            }
        }
        steps.Sort((a, b) => b.step.CompareTo(a.step));
        Console.WriteLine($"{steps.Count} places within 1.5 km of the middle where the ground steps more than 1.2 m in a metre");
        for (int i = 0; i < Math.Min(8, steps.Count); i++) Console.WriteLine($"  {steps[i].step:F2} m at ({steps[i].x:F1}, {steps[i].z:F1}), the land there steps {Math.Abs(w.Fields.RawHeight(steps[i].x + 1.0, steps[i].z) - w.Fields.RawHeight(steps[i].x, steps[i].z)):F2}");
        clock.Restart();
        double sum = 0.0;
        int n = 0;
        for (double x = -1500.0; x < 1500.0; x += 3.0) for (double z = -1500.0; z < 1500.0; z += 3.0) { sum += w.GroundHeight(x, z); n++; }
        double graded = clock.Elapsed.TotalMilliseconds;
        clock.Restart();
        for (double x = -1500.0; x < 1500.0; x += 3.0) for (double z = -1500.0; z < 1500.0; z += 3.0) { sum += w.Fields.RawHeight(x, z); }
        Console.WriteLine($"{n} heights: graded {graded * 1e6 / n:F0} ns each, the land alone {clock.Elapsed.TotalMilliseconds * 1e6 / n:F0} ns");
    }

    private static void Report(string what, List<double> values, double scale = 100.0)
    {
        values.Sort();
        double At(double q) => values[(int)Math.Min(values.Count - 1, q * values.Count)] * scale;
        Console.WriteLine($"{what}: {values.Count}; median {At(0.5):F1}, 75 % {At(0.75):F1}, 90 % {At(0.9):F1}, 99 % {At(0.99):F1}, most {At(1.0):F1}");
    }
}
