using System.Collections.Generic;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// WHERE THE MONORAIL STANDS AGAINST A BUILDING'S FRONT (docs/LAYERED_CITY_PLAN.md): a station's platform is a step off the fronts of
    /// one side of its street, its stair towers stand on the pavements, and along a narrow street its cars pass close by the walls. The
    /// facade keeps those stretches of its walls clear of what stands out from them (balconies, fixtures, ornament), as it does for a
    /// footbridge's landing: <see cref="Footbridges.ClearingsOn"/> gives these with its own.
    /// Worked out when the building's bridges are (<see cref="Footbridges.For"/>), from the plan alone.
    /// </summary>
    public static class MonorailFronts
    {
        /// <summary>What stands out from a wall reaches this far at the most (a balcony, a fire escape's landing), metres.</summary>
        public const double Reach = 1.8;

        /// <summary>A car's half width, how far under the top of its beam the piers' heads are and how far over it a car's roof is, metres.</summary>
        private const double CarHalf = 1.8, UnderTheBeam = 4.2, OverTheBeam = 5.6;

        private const double Sample = 0.5;

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<long, (WindowGrid.Wall Wall, FacadeClearing Clearing)[]> Cache =
            new System.Collections.Concurrent.ConcurrentDictionary<long, (WindowGrid.Wall, FacadeClearing)[]>();

        private static readonly (WindowGrid.Wall, FacadeClearing)[] None = new (WindowGrid.Wall, FacadeClearing)[0];

        private const int CacheLimit = 4096;

        private static long Key(BuildingSite site) => ((long)site.Seed << 32) ^ (uint)site.Id;

        public static void Reset() => Cache.Clear();

        /// <summary>The stretches of a building's wall the monorail stands against, if they have been worked out; with a margin round each.</summary>
        public static void ClearingsOn(BuildingSite site, WindowGrid.Wall wall, List<FacadeClearing> into, float margin)
        {
            if (!Cache.TryGetValue(Key(site), out (WindowGrid.Wall Wall, FacadeClearing Clearing)[] found))
            {
                return;
            }
            foreach ((WindowGrid.Wall on, FacadeClearing c) in found)
            {
                if (on == wall)
                {
                    into.Add(new FacadeClearing(c.U0 - margin, c.U1 + margin, c.Y0 - margin, c.Y1 + margin));
                }
            }
        }

        /// <summary>Works out a building's stretches (once).</summary>
        public static void Note(CityWorld world, BuildingSite site)
        {
            long key = Key(site);
            if (Cache.ContainsKey(key))
            {
                return;
            }
            if (Cache.Count >= CacheLimit)
            {
                Cache.Clear();
            }
            Cache[key] = For(world.Plan, site);
        }

        /// <summary>
        /// The stretches of each of a building's walls with something of the monorail within <see cref="Reach"/> of them, and from what
        /// height to what (above the building's floor): a platform under its canopy, a stair tower, the beams and the cars on them.
        /// </summary>
        public static (WindowGrid.Wall Wall, FacadeClearing Clearing)[] For(PlanWorld plan, BuildingSite site)
        {
            MonorailNetwork monorail = MonorailPlan.For(plan);
            if (monorail.Lines.Count == 0)
            {
                return None;
            }
            // (Most buildings are nowhere near the line: no beam within a building's reach of its middle, nothing to work out.)
            int cx = PlanWorld.ChunkOf(site.CentreX), cy = PlanWorld.ChunkOf(site.CentreZ);
            int reach = 1 + (int)System.Math.Ceiling((System.Math.Max(site.Params.Width, site.Params.Depth) * 0.75 + CarHalf + Reach) / PlanWorld.ChunkSize);
            bool near = false;
            for (int x = cx - reach; x <= cx + reach && !near; x++)
            {
                for (int y = cy - reach; y <= cy + reach && !near; y++)
                {
                    near = monorail.BeamsIn(x, y).Count > 0;
                }
            }
            if (!near)
            {
                return None;
            }
            var stations = new List<int>();
            monorail.StationsNear(cx, cy, 4, stations);
            List<(WindowGrid.Wall, FacadeClearing)> found = null;
            for (int w = 0; w < 4; w++)
            {
                var wall = (WindowGrid.Wall)w;
                Footbridges.WallFrame(site, wall, out Vector2 start, out Vector2 along, out _, out float length);
                // Along the wall, the run of it that has something beside it and the heights that something spans.
                double from = double.NaN, low = 0.0, high = 0.0;
                for (double u = 0.0; ; u += Sample)
                {
                    bool beside = false;
                    double y0 = 0.0, y1 = 0.0;
                    if (u <= length)
                    {
                        Vector2 local = start + along * (float)u;
                        site.LocalToWorld(local.x, local.y, out double wx, out double wz);
                        beside = Beside(plan, monorail, stations, new Vec2(wx, wz), out y0, out y1);
                    }
                    if (beside)
                    {
                        if (double.IsNaN(from))
                        {
                            from = u;
                            low = y0;
                            high = y1;
                        }
                        low = System.Math.Min(low, y0);
                        high = System.Math.Max(high, y1);
                    }
                    else if (!double.IsNaN(from))
                    {
                        if (found == null) found = new List<(WindowGrid.Wall, FacadeClearing)>();
                        found.Add((wall, new FacadeClearing((float)(from - Sample - length * 0.5), (float)(u - length * 0.5), (float)(low - site.BaseHeight), (float)(high - site.BaseHeight))));
                        from = double.NaN;
                    }
                    if (u > length)
                    {
                        break;
                    }
                }
            }
            return found == null ? None : found.ToArray();
        }

        /// <summary>Whether something of the monorail is within reach of a point of a wall, and the heights it spans there.</summary>
        private static bool Beside(PlanWorld plan, MonorailNetwork monorail, List<int> stations, Vec2 p, out double low, out double high)
        {
            low = double.MaxValue;
            high = double.MinValue;
            foreach (int id in stations)
            {
                MonorailStation station = monorail.Stations[id];
                StationShape shape = monorail.ShapeOf(plan, id);
                double dx = p.X - station.P.X, dy = p.Y - station.P.Y;
                double along = dx * station.Along.X + dy * station.Along.Y, left = dy * station.Along.X - dx * station.Along.Y;
                // A platform under its canopy (the canopy stands out a little past the platform's edge).
                if (System.Math.Abs(along) < StationShape.HalfLength + Reach && System.Math.Abs(left) < shape.Outer + 0.3 + Reach)
                {
                    low = System.Math.Min(low, shape.PlatformTop - StationShape.PlatformThickness - 0.6);
                    high = System.Math.Max(high, shape.PlatformTop + StationShape.CanopyHeight + 0.4);
                }
                // A stair tower, from the pavement to the rail round its head.
                for (int side = 0; side < 2; side++)
                {
                    double out_ = (side == 0 ? left : -left) - shape.StairOut[side];
                    if (along > shape.TowerFrom[side] - Reach && along < shape.TowerTo[side] + Reach && System.Math.Abs(out_) < StationShape.StairWidth + Reach)
                    {
                        low = System.Math.Min(low, plan.GroundHeight(p.X, p.Y) - 0.5);
                        high = System.Math.Max(high, shape.PlatformTop + 1.5);
                    }
                }
            }
            if (monorail.BeamOver(p, CarHalf + Reach, out double top))
            {
                low = System.Math.Min(low, top - UnderTheBeam);
                high = System.Math.Max(high, top + OverTheBeam);
            }
            return high > low;
        }
    }
}
