using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;

/// <summary>
/// groundoverlap [seed] [half]: ground laid twice at one height, which flickers (z-fighting): two patches of a block's ground over the same
/// place, a patch over a car park lot's own asphalt (an open-ground site), or a patch out past the block's kerb onto a street.
/// </summary>
public static class GroundOverlap
{
    public static void Run(int seed, double half)
    {
        PlanWorld w = PlanWorld.For(seed);
        CityPlanData plan = w.Data;
        const double Step = 1.0;
        var count = new Dictionary<string, int>();
        var examples = new Dictionary<string, string>();
        void Add(string what, string where)
        {
            count.TryGetValue(what, out int n);
            count[what] = n + 1;
            if (!examples.ContainsKey(what)) examples[what] = where;
        }
        for (int b = 0; b < plan.Blocks.Count; b++)
        {
            PlanBlock block = plan.Blocks[b];
            if (block.Outer == null || block.Inner == null) continue;
            List<GroundPatch> patches = BlockGrounds.For(w, b);
            if (patches.Count == 0) continue;
            double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
            foreach (GroundPatch p in patches) foreach (Vec2 v in p.Poly) { x0 = Math.Min(x0, v.X); z0 = Math.Min(z0, v.Y); x1 = Math.Max(x1, v.X); z1 = Math.Max(z1, v.Y); }
            if (x1 < -half || x0 > half || z1 < -half || z0 > half) continue;
            for (double x = Math.Floor(x0) + 0.5; x < x1; x += Step)
            {
                for (double z = Math.Floor(z0) + 0.5; z < z1; z += Step)
                {
                    var p = new Vec2(x, z);
                    GroundPatch first = null;
                    foreach (GroundPatch patch in patches)
                    {
                        if (!PlanMath.PointInPolygon(p, patch.Poly)) continue;
                        bool under = false;
                        foreach (Vec2[] over in patch.Over) under |= PlanMath.PointInPolygon(p, over);
                        if (under) continue;   // drawn round a smaller patch laid over it
                        string at = $"block {b} at ({x:F1}, {z:F1})";
                        if (first != null) Add($"two patches: {first.Use}{(first.Compound ? " yard" : "")} + {patch.Use}{(patch.Compound ? " yard" : "")}", at);
                        else first = patch;
                        if (!PlanMath.PointInPolygon(p, block.Inner)) Add($"{patch.Use} past the kerb", at);
                        int site = w.BuildingAt(x, z, -0.3);
                        if (site >= 0 && w.Buildings[site].IsOpenGround) Add($"{patch.Use} over a car park lot", at + $" site {site}");
                    }
                }
            }
        }
        Console.WriteLine($"seed {seed}, within {half:0} m of the middle, square metres of ground laid twice:");
        var keys = new List<string>(count.Keys);
        keys.Sort((a, b) => count[b].CompareTo(count[a]));
        foreach (string k in keys) Console.WriteLine($"  {count[k],8}  {k}   e.g. {examples[k]}");
    }
}
