using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;

/// <summary>
/// What stands beside each monorail station that it could be joined to (docs/LAYERED_CITY_PLAN.md, stage 2): for each platform and each
/// landing of its stair, the building whose wall is nearest beyond its outer edge, how far off, and how far the nearest of that
/// building's storeys is from its height.
/// </summary>
internal static class StationJoinSurvey
{
    private static double Storey(BuildingSite b)
    {
        int rows = Math.Max(1, (int)Math.Round(b.Params.Height / 3.2));
        return 2.0 * b.Params.Height / rows;
    }

    /// <summary>The nearest storey's floor to a height (not the street's, not the roof), and how far the height is over it.</summary>
    private static bool NearestFloor(BuildingSite b, double y, out int floor, out double over)
    {
        double storey = Storey(b);
        int floors = (int)Math.Floor(b.Params.Height / storey + 1e-6);
        floor = (int)Math.Round((y - b.BaseHeight) / storey);
        floor = Math.Max(1, Math.Min(floors - 1, floor));
        over = y - (b.BaseHeight + floor * storey);
        return floors >= 2;
    }

    private static int WallBeyond(PlanWorld plan, StationShape shape, double along, double left, double sign, out double gap)
    {
        for (gap = 0.1; gap <= 4.0; gap += 0.1)
        {
            Vec2 p = shape.At(along, left + sign * gap);
            int id = plan.BuildingAt(p.X, p.Y);
            if (id >= 0)
            {
                return id;
            }
        }
        return -1;
    }

    public static void Run(int seed)
    {
        PlanWorld plan = PlanWorld.Create(seed, PlanConfig.For(CityScale.Active));
        MonorailNetwork monorail = MonorailPlan.For(plan);
        int platforms = 0, platformsWithWall = 0, platformsLevel = 0, stairs = 0, stairsWithWall = 0, stairsNear = 0;
        foreach (MonorailStation station in monorail.Stations)
        {
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            for (int side = 0; side < 2; side++)
            {
                double sign = side == 0 ? 1.0 : -1.0;
                platforms++;
                // The platform: the walls within 4 m beyond its outer edge, building by building.
                var seen = new Dictionary<int, (double From, double To, double Gap)>();
                for (double along = -StationShape.HalfLength + 1.0; along <= StationShape.HalfLength - 1.0; along += 1.0)
                {
                    int id = WallBeyond(plan, shape, along, sign * shape.Outer, sign, out double gap);
                    if (id < 0) continue;
                    seen[id] = seen.TryGetValue(id, out var was) ? (was.From, along, Math.Min(was.Gap, gap)) : (along, along, gap);
                }
                var said = new List<string>();
                bool level = false;
                foreach (KeyValuePair<int, (double From, double To, double Gap)> wall in seen)
                {
                    BuildingSite b = plan.Buildings[wall.Key];
                    if (!NearestFloor(b, shape.PlatformTop, out int floor, out double over)) continue;
                    said.Add($"b{wall.Key} {wall.Value.From:F0}..{wall.Value.To:F0} m gap {wall.Value.Gap:F1} floor {floor} platform {over:+0.0;-0.0} over it (storey {Storey(b):F1})");
                    level |= Math.Abs(over) < 0.6 && wall.Value.Gap < 2.5 && wall.Value.To - wall.Value.From >= 3.0;
                }
                platformsWithWall += said.Count > 0 ? 1 : 0;
                platformsLevel += level ? 1 : 0;
                Console.WriteLine($"station {station.Id} {(side == 0 ? "left " : "right")} platform at {shape.PlatformTop - station.Ground:F1} m: {(said.Count == 0 ? "no wall within 4 m" : string.Join("; ", said))}");

                // Its stair's landings where it turns (level stretches below the head).
                stairs++;
                bool anyWall = false, anyNear = false;
                var landings = new List<string>();
                foreach (StationStair part in shape.Stairs[side])
                {
                    if (!part.IsLanding || part.FromY > shape.PlatformTop - 0.5) continue;
                    Vec2 middle = (part.From + part.To) * 0.5;
                    Vec2 off = middle - station.P;
                    double along = off.X * station.Along.X + off.Y * station.Along.Y;
                    double outer = shape.StairOut[side] + StationShape.StairWidth;
                    int id = WallBeyond(plan, shape, along, sign * outer, sign, out double gap);
                    if (id < 0) continue;
                    BuildingSite b = plan.Buildings[id];
                    if (!NearestFloor(b, part.FromY, out int floor, out double over)) continue;
                    anyWall = true;
                    anyNear |= Math.Abs(over) < 1.6 && gap < 2.5;
                    landings.Add($"landing at {part.FromY - station.Ground:F1} m: b{id} gap {gap:F1} floor {floor} {over:+0.0;-0.0}");
                }
                stairsWithWall += anyWall ? 1 : 0;
                stairsNear += anyNear ? 1 : 0;
                if (landings.Count > 0)
                {
                    Console.WriteLine($"    its stair ({shape.Flights[side]} flights): {string.Join("; ", landings)}");
                }
            }
        }
        Console.WriteLine($"{platforms} platforms: {platformsWithWall} have a wall within 4 m beyond their outer edge, {platformsLevel} have a storey within 0.6 m of level across less than 2.5 m; "
            + $"{stairs} stairs: {stairsWithWall} have a landing with a wall beside it, {stairsNear} within 1.6 m of a storey across less than 2.5 m");
    }
}
