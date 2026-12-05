using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// A station's join to the building beside one of its platforms (StationJoins). Along the station in its own measures
    /// (StationShape.At: metres on along the line from the station's middle), out from the line's middle on the platform's side.
    /// </summary>
    public sealed class StationJoin
    {
        /// <summary>The station and its platform (0: left of the way the line runs).</summary>
        public int Station, Platform;

        /// <summary>The building, its wall, the storey the doorway is on, the window column it takes, and its middle along the wall from the wall's start.</summary>
        public int Site;
        public WindowGrid.Wall Wall;
        public int Floor, Column;
        public float U;

        /// <summary>The stretch of that wall the whole join stands before, along it from its start.</summary>
        public float WallFrom, WallTo;

        /// <summary>The join's two edges, out from the line's middle: the platform's outside (a hall's wall's) and the building's wall.</summary>
        public double Inner, Outer;

        /// <summary>The landing before the doorway, at the storey's floor: from where to where along the station.</summary>
        public double DoorFrom, DoorTo;

        /// <summary>The landing at the platform's own level, open to the platform along its inner edge; the flight runs between the two.</summary>
        public double PlatformFrom, PlatformTo;

        /// <summary>The storey's floor and the platform's, and the steps between them (0: one landing, level with both).</summary>
        public double FloorY, PlatformY;
        public int Risers;

        /// <summary>The whole of it along the station.</summary>
        public double From => Math.Min(DoorFrom, PlatformFrom);
        public double To => Math.Max(DoorTo, PlatformTo);

        /// <summary>The flight: from the door landing's end to the platform landing's start (either may be the higher).</summary>
        public double FlightFrom => DoorTo <= PlatformFrom ? DoorTo : DoorFrom;
        public double FlightTo => DoorTo <= PlatformFrom ? PlatformFrom : PlatformTo;
    }

    /// <summary>
    /// A STATION JOINED TO THE BUILDING BESIDE IT (docs/LAYERED_CITY_PLAN.md, "A station joined to the building beside it"): where a
    /// building's wall runs along a platform a few metres off, a doorway on the storey nearest the platform's height, a landing before
    /// it, a flight of steps along the wall up or down to the platform's level (a platform is about half a storey off the floors
    /// beside it, as a rule), and a landing there that the platform's parapet opens onto. One for each platform at the most.
    /// Pure: from the plan, the line and the buildings.
    /// </summary>
    public static class StationJoins
    {
        /// <summary>The doorway's unit among its building's doors (BalconyDoor.Unit; the footbridges' are from Footbridges.DoorUnitBase).</summary>
        public const int DoorUnit = Footbridges.DoorUnitBase + 1000;

        /// <summary>The wall is this far beyond the platform's outside at the least and at the most, metres.</summary>
        public const double LeastGap = 1.5, MostGap = 4.5;

        /// <summary>A landing's length along the wall, a step's tread and its rise at the most, and the most a join climbs.</summary>
        public const double Landing = 2.4, Tread = 0.36, MaxRiser = 0.19, MostRise = 3.6;

        /// <summary>Under this, floor and platform are one level: a single landing.</summary>
        public const double Level = 0.04;

        /// <summary>The join keeps this far inside the platform's ends and the wall's, and its platform landing this far from a canopy's post or a hall's pier.</summary>
        public const double FromTheEnds = 0.6, FromAPost = 0.5;

        /// <summary>The join's deck goes this far into the building's wall, so the threshold has no gap; and it is so thick.</summary>
        public const double IntoTheWall = 0.04;

        public const float DeckThickness = 0.28f, UnderTheDeck = 0.6f;

        private sealed class Joins
        {
            public readonly Dictionary<int, StationJoin> ByPlatform = new Dictionary<int, StationJoin>();
            public readonly Dictionary<int, StationJoin> BySite = new Dictionary<int, StationJoin>();
        }

        private static readonly ConditionalWeakTable<PlanWorld, Joins> Kept = new ConditionalWeakTable<PlanWorld, Joins>();

        private static Joins Of(PlanWorld plan) => Kept.GetValue(plan, Decide);

        // What a building's own builders ask by the building alone (its walls, its doors, its glass: they are handed no world), as
        // they ask for its footbridges: noted when the building's bridges are worked out (Footbridges.For), forgotten with them.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<long, StationJoin> Noted =
            new System.Collections.Concurrent.ConcurrentDictionary<long, StationJoin>();

        private const int NotedLimit = 4096;

        private static long Key(BuildingSite site) => ((long)site.Seed << 32) ^ (uint)site.Id;

        public static void Reset() => Noted.Clear();

        /// <summary>Works out whether a building has a join (once).</summary>
        public static void Note(CityWorld world, BuildingSite site)
        {
            long key = Key(site);
            if (Noted.ContainsKey(key))
            {
                return;
            }
            if (Noted.Count >= NotedLimit)
            {
                Noted.Clear();
            }
            Noted[key] = On(world.Plan, site);
        }

        /// <summary>A building's join, if it has been worked out and there is one; null otherwise.</summary>
        public static StationJoin Cached(BuildingSite site) => Noted.TryGetValue(Key(site), out StationJoin join) ? join : null;

        /// <summary>The join of a station's platform, or null.</summary>
        public static StationJoin For(PlanWorld plan, int station, int platform)
        {
            return plan != null && Of(plan).ByPlatform.TryGetValue(station * 2 + platform, out StationJoin join) ? join : null;
        }

        /// <summary>The join a building has a doorway of, or null.</summary>
        public static StationJoin On(PlanWorld plan, BuildingSite site)
        {
            return plan != null && Of(plan).BySite.TryGetValue(site.Id, out StationJoin join) ? join : null;
        }

        /// <summary>Every join of a world.</summary>
        public static IEnumerable<StationJoin> All(PlanWorld plan) => Of(plan).ByPlatform.Values;

        private static Joins Decide(PlanWorld plan)
        {
            var joins = new Joins();
            MonorailNetwork monorail = MonorailPlan.For(plan);
            foreach (MonorailStation station in monorail.Stations)
            {
                StationShape shape = monorail.ShapeOf(plan, station.Id);
                for (int side = 0; side < 2; side++)
                {
                    StationJoin join = Decide(plan, shape, side, joins.BySite);
                    if (join != null)
                    {
                        joins.ByPlatform[station.Id * 2 + side] = join;
                        joins.BySite[join.Site] = join;
                    }
                }
            }
            return joins;
        }

        /// <summary>How far a hall's wall stands outside its platform's edge (an open station's parapet is inside it).</summary>
        public static double InnerOf(StationShape shape) => shape.Outer + (shape.Hall ? StationShape.HallWall : 0.0);

        private static StationJoin Decide(PlanWorld plan, StationShape shape, int side, Dictionary<int, StationJoin> taken)
        {
            double sign = side == 0 ? 1.0 : -1.0, inner = InnerOf(shape), half = StationShape.HalfLength;
            // The buildings whose walls stand beyond the platform's outside, in the order they are met along it.
            var beside = new List<int>();
            for (double along = -half + 1.0; along <= half - 1.0; along += 1.0)
            {
                for (double gap = 0.2; gap <= MostGap + 0.3; gap += 0.2)
                {
                    Vec2 p = shape.At(along, sign * (inner + gap));
                    int id = plan.BuildingAt(p.X, p.Y);
                    if (id >= 0)
                    {
                        if (!beside.Contains(id)) beside.Add(id);
                        break;
                    }
                }
            }
            foreach (int id in beside)
            {
                if (taken.ContainsKey(id))
                {
                    continue;   // one doorway of this kind to a building
                }
                StationJoin join = Decide(plan, shape, side, plan.Buildings[id]);
                if (join != null)
                {
                    return join;
                }
            }
            return null;
        }

        /// <summary>A place in the world as the station has it: along the line from its middle, and out from the line on a platform's side.</summary>
        private static void InStation(StationShape shape, double sign, Vector2 world, out double along, out double outOf)
        {
            Vec2 from = new Vec2(world.x, world.y) - shape.Station.P;
            Vec2 way = shape.Station.Along, perp = way.Perp;
            along = from.X * way.X + from.Y * way.Y;
            outOf = sign * (from.X * perp.X + from.Y * perp.Y);
        }

        private static Vector2 ToWorld(BuildingSite site, Vector2 local)
        {
            site.LocalToWorld(local.x, local.y, out double x, out double z);
            return new Vector2((float)x, (float)z);
        }

        private static StationJoin Decide(PlanWorld plan, StationShape shape, int side, BuildingSite site)
        {
            if (!Footbridges.Eligible(site))
            {
                return null;
            }
            double sign = side == 0 ? 1.0 : -1.0, inner = InnerOf(shape), half = StationShape.HalfLength;
            WindowPlan windows = WindowPlan.For(site);
            ApartmentFront front = ApartmentFront.For(site, windows);
            float storey = BuildingInterior.StoreyHeight(site.Params.Height);
            int floors = BuildingInterior.FloorCountFor(site.Params.Height);
            int floor = Mathf.Clamp(Mathf.RoundToInt((float)(shape.PlatformTop - site.BaseHeight) / storey), Footbridges.LowestFloor, floors - 1);
            double floorY = site.BaseHeight + floor * storey, rise = Math.Abs(floorY - shape.PlatformTop);
            if (rise > MostRise)
            {
                return null;
            }
            int risers = rise < Level ? 0 : Math.Max(1, (int)Math.Ceiling(rise / MaxRiser - 1e-9));
            double run = risers * Tread;

            foreach (WindowGrid.Wall wall in new[] { WindowGrid.Wall.North, WindowGrid.Wall.East, WindowGrid.Wall.South, WindowGrid.Wall.West })
            {
                if (windows.IsBlankWall(wall) || front.Covers(wall))
                {
                    continue;
                }
                // The wall as the station has it: it runs along the platform, a steady few metres beyond its outside.
                Footbridges.WallFrame(site, wall, out Vector2 start, out Vector2 alongWall, out Vector2 outward, out float length);
                InStation(shape, sign, ToWorld(site, start), out double a0, out double o0);
                InStation(shape, sign, ToWorld(site, start + alongWall * length), out double a1, out double o1);
                InStation(shape, sign, ToWorld(site, start + alongWall * (length * 0.5f) + outward), out _, out double before);
                double wallOut = (o0 + o1) * 0.5, gap = wallOut - inner;
                if (Math.Abs(o1 - o0) > 0.12 || before > wallOut || gap < LeastGap || gap > MostGap)
                {
                    continue;   // not along the platform, or facing away from it, or too near or too far
                }
                double perMetre = (a1 - a0) / length;   // +1 or -1: the wall's own way against the line's
                CellLayout columns = windows.ColumnsFor(length);
                double low = Math.Max(Math.Min(a0, a1), -half) + FromTheEnds, high = Math.Min(Math.Max(a0, a1), half) - FromTheEnds;
                double whole = risers == 0 ? Landing : Landing + run + Landing;
                if (high - low < whole)
                {
                    continue;
                }

                // The doorway's column: the nearest to the middle of the stretch that leaves room; the flight on toward the middle.
                double middle = (low + high) * 0.5;
                StationJoin best = null;
                double bestOff = double.MaxValue;
                for (int column = Footbridges.CornerColumns; column <= columns.Count - 1 - Footbridges.CornerColumns; column++)
                {
                    float u = (column + 0.5f) * columns.Size;
                    double door = a0 + u * perMetre;
                    for (int way = -1; way <= 1; way += 2)
                    {
                        double doorFrom = door - Landing * 0.5, doorTo = door + Landing * 0.5;
                        double platformFrom = risers == 0 ? doorFrom : way > 0 ? doorTo + run : doorFrom - run - Landing;
                        double platformTo = platformFrom + Landing;
                        double from = Math.Min(doorFrom, platformFrom), to = Math.Max(doorTo, platformTo);
                        double off = Math.Abs((from + to) * 0.5 - middle);
                        if (from < low || to > high || off >= bestOff || NearAPost(shape, platformFrom, platformTo)
                            || !Free(plan, shape, sign, from, to, inner, wallOut, site.Id))
                        {
                            continue;
                        }
                        bestOff = off;
                        float wallFrom = (float)((from - a0) / perMetre), wallTo = (float)((to - a0) / perMetre);
                        best = new StationJoin
                        {
                            Station = shape.Station.Id, Platform = side, Site = site.Id, Wall = wall, Floor = floor, Column = column, U = u,
                            WallFrom = Mathf.Min(wallFrom, wallTo), WallTo = Mathf.Max(wallFrom, wallTo),
                            Inner = inner, Outer = wallOut, DoorFrom = doorFrom, DoorTo = doorTo, PlatformFrom = platformFrom, PlatformTo = platformTo,
                            FloorY = floorY, PlatformY = shape.PlatformTop, Risers = risers,
                        };
                        if (risers == 0)
                        {
                            break;
                        }
                    }
                }
                if (best != null)
                {
                    return best;
                }
            }
            return null;
        }

        /// <summary>
        /// Where a platform's outside is drawn in panels (CitySurfaceBuilder.BuildStation: a canopy's post at each panel's start, a
        /// hall's pier at each end of one): whether an opening from one place along the station to another would take one out.
        /// </summary>
        public static bool NearAPost(StationShape shape, double from, double to)
        {
            double half = StationShape.HalfLength;
            int panels = (int)Math.Ceiling(2.0 * half / StationShape.PlatformPanel);
            double each = 2.0 * half / panels;
            for (int k = 0; k <= panels; k++)
            {
                double post = -half + k * each;
                if (post > from - FromAPost && post < to + FromAPost)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether the air the join takes is free: no building in it but the one it joins (which only its far edge touches), and it over the line's own strip.</summary>
        private static bool Free(PlanWorld plan, StationShape shape, double sign, double from, double to, double inner, double outer, int site)
        {
            for (double along = from; along <= to + 1e-6; along += 0.6)
            {
                for (double outOf = inner + 0.2; outOf <= outer - 0.2; outOf += 0.4)
                {
                    Vec2 p = shape.At(along, sign * outOf);
                    if (plan.BuildingAt(p.X, p.Y) >= 0)
                    {
                        return false;
                    }
                }
                // And the wall is there all the way: the building, just inside it.
                Vec2 inside = shape.At(along, sign * (outer + 0.3));
                if (plan.BuildingAt(inside.X, inside.Y) != site)
                {
                    return false;
                }
            }
            return true;
        }

        // ---- the doorway, as its building has it ----

        /// <summary>Whether a window cell of a building is its join's doorway (it gets no window).</summary>
        public static bool IsDoorCell(BuildingSite site, WindowGrid.Wall wall, int column, int row)
        {
            StationJoin join = Cached(site);
            return join != null && join.Wall == wall && join.Column == column && join.Floor * BuildingInterior.StoreyHeightRows == row;
        }

        /// <summary>A building's join's doorway as a balcony door (a pair of glazed doors, or one where the column is narrow), if it has one.</summary>
        public static void DoorsOf(BuildingSite site, in WindowPlan windows, List<BalconyDoor> into)
        {
            DoorOf(Cached(site), site, windows, into);
        }

        /// <summary>A join's doorway as its building's door.</summary>
        public static void DoorOf(StationJoin join, BuildingSite site, in WindowPlan windows, List<BalconyDoor> into)
        {
            if (join == null)
            {
                return;
            }
            Footbridges.WallFrame(site, join.Wall, out _, out _, out _, out float length);
            CellLayout rows = WindowGrid.RowsFor(site.Params.Height), columns = windows.ColumnsFor(length);
            int row = join.Floor * BuildingInterior.StoreyHeightRows;
            float y0 = row * rows.Size, height = Mathf.Min(BalconyDoors.MaxHeight, rows.Size - BalconyDoors.HeadBar);
            float width = Mathf.Min(BalconyDoors.MaxDoubleWidth, columns.Size - 2.0f * BalconyDoors.Jamb - 0.1f);
            if (width < BalconyDoors.MinSingleWidth)
            {
                return;
            }
            float u0 = join.U - length * 0.5f - width * 0.5f;
            into.Add(new BalconyDoor(DoorUnit, row, join.Column, 1, u0, u0 + width, y0, y0 + height,
                width >= BalconyDoors.MinDoubleWidth ? BalconyDoorKind.Double : BalconyDoorKind.Single, true, join.Wall));
        }

        /// <summary>The stretch of a building's wall its join stands before (the facade keeps it clear, as for a footbridge's landing): along the wall from the building's centre, heights above its floor.</summary>
        public static void ClearingsOn(BuildingSite site, WindowGrid.Wall wall, List<FacadeClearing> into, float margin)
        {
            StationJoin join = Cached(site);
            if (join == null || join.Wall != wall)
            {
                return;
            }
            Footbridges.WallFrame(site, wall, out _, out _, out _, out float length);
            float low = (float)(Math.Min(join.FloorY, join.PlatformY) - site.BaseHeight), high = (float)(Math.Max(join.FloorY, join.PlatformY) - site.BaseHeight);
            into.Add(new FacadeClearing(join.WallFrom - length * 0.5f - margin, join.WallTo - length * 0.5f + margin, low - UnderTheDeck - margin,
                high + BalconyDoors.MaxHeight + margin));
        }
    }
}
