using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;

/// <summary>carparks [seed] [half]: the car parks of the blocks' grounds: their ways in (onto a street or an alley) and out, their bays, and any two bays that overlap.</summary>
public static class CarParkSurvey
{
    public static void Run(int seed, double half)
    {
        PlanWorld w = PlanWorld.For(seed);
        int parks = 0, street = 0, alley = 0, exits = 0, bays = 0, overlapping = 0, noWay = 0;
        string example = null;
        for (int b = 0; b < w.Data.Blocks.Count; b++)
        {
            PlanBlock block = w.Data.Blocks[b];
            if (block.Outer == null) continue;
            Vec2 c = PlanMath.Centroid(block.Outer);
            if (Math.Abs(c.X) > half || Math.Abs(c.Y) > half) continue;
            var all = new List<Vec2[]>();
            foreach (GroundPatch p in BlockGrounds.For(w, b))
            {
                bool park = p.Use == GroundUse.Parking && p.Lot >= 0 || p.Use == GroundUse.Underpass && BlockGrounds.UnderpassKindOf(p) == BlockGrounds.UnderpassKind.Parking;
                if (!park) continue;
                parks++;
                if (p.Entrances.Count == 0) noWay++;
                if (p.Entrances.Count > 1) exits++;
                foreach (CarParkEntrance e in p.Entrances) { if (e.OntoStreet) street++; else alley++; }
                bays += p.Bays.Count;
                all.AddRange(p.Bays);
            }
            for (int i = 0; i < all.Count; i++)
            {
                for (int j = i + 1; j < all.Count; j++)
                {
                    Vec2 mj = (all[j][0] + all[j][2]) * 0.5, mi = (all[i][0] + all[i][2]) * 0.5;
                    if ((mi - mj).Length > 8.0) continue;
                    bool hit = BlockGrounds.Inside(all[i], mj, 0.05) || BlockGrounds.Inside(all[j], mi, 0.05);
                    foreach (Vec2 p in all[j]) hit |= BlockGrounds.Inside(all[i], p, 0.05);
                    foreach (Vec2 p in all[i]) hit |= BlockGrounds.Inside(all[j], p, 0.05);
                    if (hit) { overlapping++; example ??= $"block {b} near ({mi.X:F0}, {mi.Y:F0})"; }
                }
            }
        }
        Console.WriteLine($"seed {seed}: {parks} car parks within {half:0} m, {noWay} with no way in; ways in onto a street {street}, onto an alley or passage {alley}; {exits} with a way out too; {bays} bays, {overlapping} pairs overlapping {example}");
    }
}
