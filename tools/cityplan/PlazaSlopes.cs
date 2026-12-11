using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;

/// <summary>
/// plazaslopes [seed]: how far the ground rises across each open block (a plaza, a court, a promenade, a park), measured round the edge
/// of its lots and over its inside. What levelling them is for (docs/OPEN_SPACE.md, "sloped blocks").
/// </summary>
public static class PlazaSlopes
{
    public static void Run(int seed)
    {
        PlanWorld w = PlanWorld.For(seed);
        var rises = new List<double>();
        var byRole = new Dictionary<OpenSpaceRole, List<double>>();
        int worst = -1;
        double worstRise = 0.0;
        foreach (int index in w.Data.PlazaBlocks)
        {
            PlanBlock block = w.Data.Blocks[index];
            OpenSpaceLayout layout = OpenSpace.LayoutFor(w, index);
            if (block.Outer == null || layout == null) continue;
            double lo = double.MaxValue, hi = double.MinValue;
            for (int i = 0; i < block.Outer.Count; i++)
            {
                Vec2 a = block.Outer[i], b = block.Outer[(i + 1) % block.Outer.Count];
                int steps = Math.Max(1, (int)((b - a).Length / 2.0));
                for (int k = 0; k < steps; k++)
                {
                    Vec2 p = a + (b - a) * ((double)k / steps);
                    double h = w.Fields.StreetHeight(p.X, p.Y);
                    lo = Math.Min(lo, h);
                    hi = Math.Max(hi, h);
                }
            }
            double rise = hi - lo;
            rises.Add(rise);
            if (!byRole.TryGetValue(layout.Role, out List<double> list)) byRole[layout.Role] = list = new List<double>();
            list.Add(rise);
            if (rise > worstRise)
            {
                worstRise = rise;
                worst = index;
            }
        }
        Report("all open blocks", rises);
        foreach (KeyValuePair<OpenSpaceRole, List<double>> pair in byRole) Report(pair.Key.ToString(), pair.Value);
        foreach (double over in new[] { 0.3, 0.6, 1.0, 2.0, 3.0, 5.0, 8.0 })
        {
            Console.WriteLine($"  rise over {over:0.0} m: {rises.FindAll(r => r > over).Count} of {rises.Count}");
        }
        OpenTerraces terraces = w.Fields.Terraces;
        if (terraces != null)
        {
            int one = 0, several = 0, most = 0;
            double tallest = 0.0;
            foreach (BlockTerraces block in terraces.Blocks)
            {
                if (block.Count == 1) one++;
                else several++;
                most = Math.Max(most, block.Count);
                for (int k = 1; k < block.Count; k++) tallest = Math.Max(tallest, block.Heights[k] - block.Heights[k - 1]);
            }
            Console.WriteLine($"  cut level: {terraces.Blocks.Count} of {rises.Count} ({one} on one level, {several} in terraces, {most} at the most; the tallest wall between two {tallest:0.0} m)");
        }
        if (worst >= 0)
        {
            Vec2 c = PlanMath.Centroid(w.Data.Blocks[worst].Outer);
            Console.WriteLine($"  steepest: block {worst} at ({c.X:0}, {c.Y:0}), {worstRise:0.0} m");
        }
    }

    private static void Report(string what, List<double> values)
    {
        if (values.Count == 0) return;
        values.Sort();
        double At(double share) => values[Math.Min(values.Count - 1, (int)(share * values.Count))];
        Console.WriteLine($"{what}: {values.Count}; rise median {At(0.5):0.00} m, p75 {At(0.75):0.00}, p90 {At(0.9):0.00}, p99 {At(0.99):0.00}, most {values[values.Count - 1]:0.00}");
    }
}
