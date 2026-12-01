using System;
using System.Collections.Generic;
using CityX.World.Plan;

/// <summary>blockoverlap [seed] [half]: places two blocks' paving covers (their Inner polygons overlap): ground laid twice.</summary>
public static class BlockOverlap
{
    public static void Run(int seed, double half)
    {
        PlanWorld w = PlanWorld.For(seed);
        var blocks = w.Data.Blocks;
        var boxes = new List<(int b, double x0, double z0, double x1, double z1)>();
        for (int b = 0; b < blocks.Count; b++)
        {
            if (blocks[b].Inner == null || !blocks[b].Paved) continue;
            double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
            foreach (Vec2 v in blocks[b].Inner) { x0 = Math.Min(x0, v.X); z0 = Math.Min(z0, v.Y); x1 = Math.Max(x1, v.X); z1 = Math.Max(z1, v.Y); }
            if (x1 < -half || x0 > half || z1 < -half || z0 > half) continue;
            boxes.Add((b, x0, z0, x1, z1));
        }
        int pairs = 0; double total = 0;
        for (int i = 0; i < boxes.Count; i++)
        for (int j = i + 1; j < boxes.Count; j++)
        {
            var a = boxes[i]; var c = boxes[j];
            double ox0 = Math.Max(a.x0, c.x0), oz0 = Math.Max(a.z0, c.z0), ox1 = Math.Min(a.x1, c.x1), oz1 = Math.Min(a.z1, c.z1);
            if (ox0 >= ox1 || oz0 >= oz1) continue;
            int n = 0;
            for (double x = ox0 + 0.5; x < ox1; x += 1.0)
            for (double z = oz0 + 0.5; z < oz1; z += 1.0)
            {
                var p = new Vec2(x, z);
                if (PlanMath.PointInPolygon(p, blocks[a.b].Inner) && PlanMath.PointInPolygon(p, blocks[c.b].Inner)) n++;
            }
            if (n == 0) continue;
            pairs++; total += n;
            if (pairs <= 12) Console.WriteLine($"  blocks {a.b} ({(blocks[a.b].Encloses ? "encloses" : "")}{(blocks[a.b].Plaza ? " plaza" : "")}) and {c.b} ({(blocks[c.b].Encloses ? "encloses" : "")}{(blocks[c.b].Plaza ? " plaza" : "")}): {n} m2, near ({(ox0 + ox1) / 2:F0}, {(oz0 + oz1) / 2:F0})");
        }
        Console.WriteLine($"seed {seed}: {pairs} pairs of paved blocks overlapping, {total:F0} m2 in all");
    }
}
