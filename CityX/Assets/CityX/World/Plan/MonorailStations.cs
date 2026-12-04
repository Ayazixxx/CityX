using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>
    /// A stretch of a station's stair: a flight of steps (it falls from its start to its end) or a level landing. Every stretch runs
    /// along the station; a landing where the stair turns is two of them side by side.
    /// </summary>
    public struct StationStair
    {
        /// <summary>The middle of its start and of its end, and the height of each.</summary>
        public Vec2 From, To;
        public double FromY, ToY;

        /// <summary>How many steps; 0 for a landing.</summary>
        public int Risers;

        /// <summary>
        /// Which of its edges are railed: the one to the left of the way the LINE runs and the one to its right (whichever way the
        /// stretch itself runs), and the ones across its start and its end.
        /// </summary>
        public bool RailLeft, RailRight, RailFrom, RailTo;

        public bool IsLanding => Risers == 0;
    }

    /// <summary>
    /// A MONORAIL STATION AS IT IS BUILT (docs/LAYERED_CITY_PLAN.md): a platform either side of the beams, level with a car's floor, under
    /// a canopy. The line runs along one side of the street, so one platform stands over that side's pavement, against the buildings'
    /// fronts, and the other is out over the road. It is carried on frames: a column on each pavement and a beam across the street
    /// between them, so nothing of it stands in the carriageway. Each platform has a stair tower on its own side's pavement, by the
    /// kerb, between two of the frames: flights that double back over each other, two abreast, so the tower takes a few metres of the
    /// pavement and a body walks through under it. The tower under its own platform comes up through an opening in the platform's
    /// floor; the other platform's is across the road from it, at the end of a gangway.
    /// Pure: from the plan and the line.
    /// </summary>
    public sealed class StationShape
    {
        /// <summary>A car's floor over the top of the beam (a straddle car sits over its beam), and so the platforms'.</summary>
        public const double CarFloor = 1.15;

        /// <summary>From a beam's middle to its platform's edge, a platform's width and thickness, and how high over it its canopy is.</summary>
        public const double PlatformEdge = 2.05, PlatformWidth = 3.6, PlatformThickness = 0.35, CanopyHeight = 4.6;

        /// <summary>The stair: a flight's width, a step's rise at most and its tread, the length of a landing where it turns.</summary>
        public const double StairWidth = 1.4, MaxRiser = 0.2, Tread = 0.36, Landing = StairWidth;

        /// <summary>
        /// Every landing of a tower stands this high over the one under it, and the lowest over the street: a body (2.6 m) walks
        /// under it along the pavement. A flight has this many steps at the least; more where that keeps each no higher than a step is.
        /// </summary>
        public const double Headroom = 3.0;
        public const int LeastRisers = 16;

        /// <summary>The landing at the head of a stair across the road, and the gangway that comes onto it: how long along the station.</summary>
        public const double GangwayLength = 2.0;

        /// <summary>A stair tower stands this far in from the kerb, this much further from the cars than its platform's edge, and this far off the frames either side of it (a body steps round a column there).</summary>
        public const double KerbGap = 0.1, OffTheCars = 0.4, OffAFrame = 0.9;

        /// <summary>The frames under a station: the outermost this far in from the platforms' ends, the rest evenly between.</summary>
        public const double EndFrame = 2.0;
        public const int Frames = 5;

        public MonorailStation Station;

        /// <summary>From the line's middle to each platform's edge (beyond the beam on that side), how wide the platforms are, and to their outer edge.</summary>
        public double Edge, Width;
        public double Outer => Edge + Width;

        /// <summary>The top of its platforms.</summary>
        public double PlatformTop;

        /// <summary>
        /// For each platform (0: left of the way the line runs; 1: right): from the line's middle to the middle of its stair tower (a
        /// flight's width either side of that), on that side's pavement by the kerb; whether the tower is across the road from the
        /// platform, at the end of a gangway (else it is under the platform, which stands over the pavement); from the line's middle to
        /// the frames' column there; from where to where along the line (from the station's middle) the tower stands; and which way
        /// its first flight goes down (1: on along the line, -1: back).
        /// </summary>
        public readonly double[] StairOut = new double[2];
        public readonly bool[] Gangway = new bool[2];
        public readonly double[] ColumnOut = new double[2];
        public readonly double[] TowerFrom = new double[2], TowerTo = new double[2];
        public readonly double[] Way = new double[2];

        /// <summary>How many flights each platform's tower has, and how many steps each of its flights.</summary>
        public readonly int[] Flights = new int[2], Risers = new int[2];

        /// <summary>
        /// The opening in a platform's floor over the first flight of the tower under it: from where to where along the station (NaN:
        /// none), across the lane by the kerb (<see cref="OpenIn"/> to <see cref="OpenOut"/> from the line's middle).
        /// </summary>
        public readonly double[] OpenFrom = new double[2], OpenTo = new double[2];

        public double OpenIn(int side) => StairOut[side] - StairWidth;

        public double OpenOut(int side) => StairOut[side];

        /// <summary>Where along the station the middle of a platform's gangway is: over the inner end of its tower.</summary>
        public double GangwayAt(int side) => Way[side] > 0.0 ? TowerFrom[side] + GangwayLength * 0.5 : TowerTo[side] - GangwayLength * 0.5;

        /// <summary>The stairs, one for each platform (0: to the left of the way the line runs; 1: to the right), from the head down.</summary>
        public readonly List<StationStair>[] Stairs = { new List<StationStair>(), new List<StationStair>() };

        /// <summary>The posts at the corners of the stair towers: where each stands and how high it reaches.</summary>
        public readonly List<(Vec2 P, double Top)> Posts = new List<(Vec2, double)>();

        /// <summary>Where along the line (from the station's middle) each frame stands.</summary>
        public readonly List<double> Columns = new List<double>();

        /// <summary>A point of the station: so far along the line from its middle, so far to the left of it.</summary>
        public Vec2 At(double along, double left) => Station.P + Station.Along * along + Station.Along.Perp * left;

        /// <summary>The half of its length the platforms take.</summary>
        public static double HalfLength => MonorailPlanner.StationLength * 0.5;

        public static StationShape Of(PlanWorld world, MonorailStation station)
        {
            var shape = new StationShape { Station = station, PlatformTop = station.Top + CarFloor };
            shape.Edge = station.BeamOut + PlatformEdge;
            shape.Width = PlatformWidth;
            for (int side = 0; side < 2; side++)
            {
                // That side's kerb, from the line's middle; the tower is on the pavement beside it.
                double sign = side == 0 ? 1.0 : -1.0;
                double kerb = station.RoadHalf - sign * station.Off;
                shape.StairOut[side] = kerb + KerbGap + StairWidth;
                shape.Gangway[side] = shape.Outer < shape.StairOut[side];
                if (!shape.Gangway[side])
                {
                    // (Under its own platform: no nearer the cars than a little in from the platform's edge.)
                    shape.StairOut[side] = Math.Max(shape.StairOut[side], shape.Edge + OffTheCars + StairWidth);
                }
                shape.ColumnOut[side] = kerb + MonorailPlanner.ColumnIn;
                shape.OpenFrom[side] = shape.OpenTo[side] = double.NaN;
            }

            // The frames, evenly along it; one whose column would stand at a corner or in a side street's mouth is moved along to the
            // nearest free pavement, or left out.
            double clear = MonorailPlanner.ColumnSize * 0.5 + 0.15, first = -HalfLength + EndFrame, each = 2.0 * (HalfLength - EndFrame) / (Frames - 1);
            for (int frame = 0; frame < Frames; frame++)
            {
                double along = first + frame * each;
                for (int k = 0; k <= 4; k++)
                {
                    double at = along + ((k & 1) == 0 ? 1.0 : -1.0) * ((k + 1) / 2) * 1.5;
                    if (Math.Abs(at) <= HalfLength - 1.0 && (shape.Columns.Count == 0 || at > shape.Columns[shape.Columns.Count - 1] + 6.0)
                        && MonorailPlanner.FreeGround(world, shape.At(at, shape.ColumnOut[0]), clear) && MonorailPlanner.FreeGround(world, shape.At(at, -shape.ColumnOut[1]), clear))
                    {
                        shape.Columns.Add(at);
                        break;
                    }
                }
            }

            // The towers, each between two frames: the left platform's toward the station's back end by rule, the right one's toward
            // its front (so each end has one); in another gap where a building or a corner is in its way there.
            for (int side = 0; side < 2; side++)
            {
                double head = shape.Gangway[side] ? GangwayLength : Landing;
                bool placed = false;
                int gaps = Math.Max(1, shape.Columns.Count - 1);
                for (int k = 0; k <= gaps && !placed; k++)
                {
                    // (The last time round: nowhere is free, so where the rule says, as it is. tools/cityplan's monorail report says so.)
                    bool anyway = k == gaps;
                    int gap = anyway ? (side == 0 ? 0 : gaps - 1) : side == 0 ? k : gaps - 1 - k;
                    double from = shape.Columns.Count < 2 ? -HalfLength + 1.0 : shape.Columns[gap] + MonorailPlanner.ColumnSize * 0.5 + OffAFrame;
                    double to = shape.Columns.Count < 2 ? HalfLength - 1.0 : shape.Columns[gap + 1] - MonorailPlanner.ColumnSize * 0.5 - OffAFrame;
                    double way = from + to >= 0.0 ? 1.0 : -1.0, length = 0.0, at = 0.0;
                    int risers = LeastRisers, flights = 1;
                    // (How long its flights are depends on the street where its foot comes down, and that on how long they are: twice round settles it.)
                    for (int again = 0; again < 3; again++)
                    {
                        length = head + risers * Tread + Landing;
                        at = (from + to - length) * 0.5;
                        int before = risers;
                        shape.Measure(world, side, way > 0.0 ? at : at + length, way, ref risers, out flights);
                        if (risers == before)
                        {
                            break;
                        }
                    }
                    length = head + risers * Tread + Landing;
                    at = (from + to - length) * 0.5;
                    if (anyway || to - from >= length && shape.TowerStands(world, side, at, at + length))
                    {
                        shape.TowerFrom[side] = at;
                        shape.TowerTo[side] = at + length;
                        shape.Way[side] = way;
                        shape.Risers[side] = risers;
                        shape.Flights[side] = flights;
                        placed = true;
                    }
                }
                shape.BuildTower(world, side);
            }
            return shape;
        }

        /// <summary>Whether the pavement is free where a platform's tower would stand, from one place along the station to another: on a pavement, off the corners, no building in it.</summary>
        private bool TowerStands(PlanWorld world, int side, double from, double to)
        {
            double sign = side == 0 ? 1.0 : -1.0;
            for (double along = from; along <= to + 1e-6; along += 1.0)
            {
                for (int lane = -1; lane <= 1; lane += 2)
                {
                    Vec2 p = At(along, sign * (StairOut[side] + lane * StairWidth * 0.5));
                    if (!MonorailPlanner.FreeGround(world, p, StairWidth * 0.5 - 0.05) || world.BuildingAt(p.X, p.Y, StairWidth * 0.5 - 0.1) >= 0)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>Where a tower's first flight starts and ends along the station, and the lanes its odd and its even flights are in (to the left of the line).</summary>
        private void Lanes(int side, double inner, double way, int risers, out double start, out double far, out double firstLane, out double secondLane)
        {
            double sign = side == 0 ? 1.0 : -1.0;
            double kerbLane = sign * (StairOut[side] - StairWidth * 0.5), frontLane = sign * (StairOut[side] + StairWidth * 0.5);
            start = inner + way * (Gangway[side] ? GangwayLength : Landing);
            far = start + way * risers * Tread;
            firstLane = Gangway[side] ? frontLane : kerbLane;
            secondLane = Gangway[side] ? kerbLane : frontLane;
        }

        /// <summary>
        /// How many flights a tower with its inner end at <paramref name="inner"/> has, and how many steps in each: as many flights as
        /// leave every landing <see cref="Headroom"/> over the one under it (and the lowest over the street: a body walks under it), and
        /// then as many steps as keep each no higher than <see cref="MaxRiser"/>. An odd flight ends at the tower's far end in the
        /// first flight's lane, an even one back at its start in the other; the street's height is taken where the last one ends.
        /// </summary>
        private void Measure(PlanWorld world, int side, double inner, double way, ref int risers, out int flights)
        {
            Lanes(side, inner, way, risers, out double start, out double far, out double firstLane, out double secondLane);
            Vec2 footFar = At(far, firstLane), footNear = At(start, secondLane);
            double toFar = PlatformTop - world.GroundHeight(footFar.X, footFar.Y), toNear = PlatformTop - world.GroundHeight(footNear.X, footNear.Y);
            int odd = (int)Math.Floor(toFar / Headroom), even = (int)Math.Floor(toNear / Headroom);
            double height;
            if ((odd & 1) == 1)
            {
                flights = odd;
                height = toFar;
            }
            else if (even >= 2 && (even & 1) == 0)
            {
                flights = even;
                height = toNear;
            }
            else
            {
                flights = Math.Max(1, odd - 1);
                height = toFar;
            }
            risers = Math.Max(LeastRisers, (int)Math.Ceiling(height / (flights * MaxRiser) - 1e-9));
        }

        /// <summary>
        /// A platform's stair tower, between <see cref="TowerFrom"/> and <see cref="TowerTo"/>: flight after flight, each back under the
        /// one before in the lane beside it, a landing at each turn, down to the street. Under its own platform the first flight goes
        /// down through an opening in the platform's floor, in the lane by the kerb (the platform's walk goes round it on the side of
        /// the buildings). Across the road from its platform it has a head landing two flights wide, where the gangway arrives, and
        /// its first flight is in the lane by the buildings' fronts.
        /// </summary>
        private void BuildTower(PlanWorld world, int side)
        {
            double sign = side == 0 ? 1.0 : -1.0, way = Way[side];
            bool gangway = Gangway[side];
            int flights = Flights[side], risers = Risers[side];
            double inner = way > 0.0 ? TowerFrom[side] : TowerTo[side];
            Lanes(side, inner, way, risers, out double start, out double far, out double firstLane, out double secondLane);
            Vec2 foot = (flights & 1) == 1 ? At(far, firstLane) : At(start, secondLane);
            double height = PlatformTop - world.GroundHeight(foot.X, foot.Y);

            // (The edge by the buildings is the line's left on the left platform's side; the kerb's is toward the line.)
            bool frontsLeft = side == 0, firstLeft = gangway == frontsLeft;
            List<StationStair> stair = Stairs[side];
            double y = PlatformTop;
            if (gangway)
            {
                // The head: the kerb's lane, open to the gangway, then the fronts' lane, which the first flight leaves.
                stair.Add(new StationStair { From = At(start, secondLane), To = At(inner, secondLane), FromY = y, ToY = y, RailFrom = true, RailTo = true });
                stair.Add(new StationStair { From = At(inner, firstLane), To = At(start, firstLane), FromY = y, ToY = y, RailLeft = frontsLeft, RailRight = !frontsLeft, RailFrom = true });
            }
            else
            {
                // The opening in the platform's floor over the first flight.
                OpenFrom[side] = Math.Min(start, far);
                OpenTo[side] = Math.Max(start, far);
            }
            for (int flight = 1; flight <= flights; flight++)
            {
                bool odd = (flight & 1) == 1;
                double lane = odd ? firstLane : secondLane, other = odd ? secondLane : firstLane;
                double from = odd ? start : far, to = odd ? far : start, on = odd ? way : -way;
                double toY = flight == flights ? PlatformTop - height : y - height / flights;
                stair.Add(new StationStair { From = At(from, lane), To = At(to, lane), FromY = y, ToY = toY, Risers = risers, RailLeft = true, RailRight = true });
                y = toY;
                if (flight == flights)
                {
                    break;
                }
                // The turn: a landing beyond the flight's end in its own lane, and beside it in the other, which the next flight leaves.
                bool laneLeft = odd == firstLeft;
                stair.Add(new StationStair { From = At(to, lane), To = At(to + on * Landing, lane), FromY = y, ToY = y, RailLeft = laneLeft, RailRight = !laneLeft, RailTo = true });
                stair.Add(new StationStair { From = At(to + on * Landing, other), To = At(to, other), FromY = y, ToY = y, RailLeft = !laneLeft, RailRight = laneLeft, RailFrom = true });
            }

            // A post at each outer corner of the landings at either end, up to the highest landing there (the head, or the platform itself).
            const double In = 0.14;
            double nearTop = gangway ? PlatformTop : flights > 2 ? PlatformTop - 2.0 * height / flights : double.NaN;
            double farTop = flights > 1 ? PlatformTop - height / flights : double.NaN;
            foreach (double lane in new[] { sign * (StairOut[side] - StairWidth + In), sign * (StairOut[side] + StairWidth - In) })
            {
                if (!double.IsNaN(nearTop))
                {
                    Posts.Add((At(start - way * In, lane), nearTop));
                    Posts.Add((At(start - way * (Landing - In), lane), nearTop));
                }
                if (!double.IsNaN(farTop))
                {
                    Posts.Add((At(far + way * In, lane), farTop));
                    Posts.Add((At(far + way * (Landing - In), lane), farTop));
                }
            }
        }
    }
}
