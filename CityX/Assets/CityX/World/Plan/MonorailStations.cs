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
    /// a canopy. The line runs on a strip of ground of its own behind the pavement of one side of its street, and the strip is wide
    /// enough through a station for all of it to stand there: frames of two columns, one under each platform, and each platform's
    /// stair beyond one of its ends, where the platform runs straight on onto it.
    ///
    /// THE STAIRS ARE FOR RUNNING (owner, 2026-12-04: "some of those outdoor ones that lead up to the monorail are way too small and you
    /// cant run up and down them properly"): flights two metres wide, the fewest that leave a body's headroom under each, a long
    /// landing at each turn. Flight after flight, each back beside the one before, down to the strip.
    /// Pure: from the plan and the line.
    /// </summary>
    public sealed class StationShape
    {
        /// <summary>A car's floor over the top of the beam (a straddle car sits over its beam), and so the platforms'.</summary>
        public const double CarFloor = 1.15;

        /// <summary>From a beam's middle to its platform's edge, a platform's width and thickness, and how high over it its canopy is.</summary>
        public const double PlatformEdge = 2.05, PlatformWidth = 3.6, PlatformThickness = 0.35, CanopyHeight = 4.6;

        /// <summary>The stair: a flight's width, a step's rise at most and its tread, the length of a landing.</summary>
        public const double StairWidth = 2.0, MaxRiser = 0.19, Tread = 0.40, Landing = 2.6;

        /// <summary>
        /// Every landing stands this high over what is under it at the least (a 2.6 m body walks under it), and no flight rises more
        /// than the second: a stair has as few flights as that allows.
        /// </summary>
        public const double Headroom = 3.0, MostFlightRise = 5.8;

        /// <summary>The line's strip reaches this far past a station's outermost part (a stair's outer lane).</summary>
        public const double StripMargin = 0.35;

        /// <summary>
        /// A platform's outside is built in panels about this long (a canopy's post at each panel's start, a hall's pier at each end
        /// of one): what opens onto a platform from outside it keeps clear of those (StationJoins).
        /// </summary>
        public const double PlatformPanel = 8.0;

        /// <summary>The frames under a station: the outermost this far in from the platforms' ends, the rest evenly between.</summary>
        public const double EndFrame = 2.0;
        public const int Frames = 5;

        /// <summary>
        /// Half the width of the strip of ground a station stands on, where each beam's middle is <paramref name="beamOut"/> from the
        /// line's: out to the outside of its stairs' outer lanes.
        /// </summary>
        public static double StripHalf(double beamOut) => beamOut + PlatformEdge + Math.Max(PlatformWidth, 2.0 * StairWidth) + StripMargin;

        public MonorailStation Station;

        /// <summary>From the line's middle to each platform's edge (beyond the beam on that side), how wide the platforms are, and to their outer edge.</summary>
        public double Edge, Width;
        public double Outer => Edge + Width;

        /// <summary>The top of its platforms.</summary>
        public double PlatformTop;

        /// <summary>
        /// For each platform (0: left of the way the line runs; 1: right): from the line's middle to the middle of its stair (a
        /// flight's width either side of that: the lane by the cars, which the platform runs on into, and the outer one); to the
        /// frames' column under it; from where to where along the line (from the station's middle) the stair stands, beyond one end of
        /// the platform; and which way its first flight goes down (1: on along the line, -1: back).
        /// </summary>
        public readonly double[] StairOut = new double[2];
        public readonly double[] ColumnOut = new double[2];
        public readonly double[] TowerFrom = new double[2], TowerTo = new double[2];
        public readonly double[] Way = new double[2];

        /// <summary>How many flights each platform's stair has, and how many steps each of its flights.</summary>
        public readonly int[] Flights = new int[2], Risers = new int[2];

        /// <summary>The stairs, one for each platform (0: to the left of the way the line runs; 1: to the right), from the head down.</summary>
        public readonly List<StationStair>[] Stairs = { new List<StationStair>(), new List<StationStair>() };

        /// <summary>The posts at the corners of the stairs' landings: where each stands and how high it reaches.</summary>
        public readonly List<(Vec2 P, double Top)> Posts = new List<(Vec2, double)>();

        /// <summary>Where along the line (from the station's middle) each frame stands.</summary>
        public readonly List<double> Columns = new List<double>();

        /// <summary>A point of the station: so far along the line from its middle, so far to the left of it.</summary>
        public Vec2 At(double along, double left) => Station.P + Station.Along * along + Station.Along.Perp * left;

        /// <summary>The half of its length the platforms take.</summary>
        public static double HalfLength => MonorailPlanner.StationLength * 0.5;

        /// <summary>
        /// A HALL, not open platforms under canopies: the station of a district centre is enclosed, as the ordinary stations of
        /// Chongqing's Line 2 are (a box on its frames: walls with long window openings either side, a roof over platforms and beams,
        /// the trains in and out through a portal at either end). The owner, 2026-12-04: "variation is good".
        /// </summary>
        public bool Hall => Station.Centre >= 0;

        /// <summary>
        /// A hall's measures: its roof's underside over the platforms, its walls' and roof's thickness, how high its windows' sills
        /// and heads are over the platforms, how wide the piers between two windows, how high a portal is over the platforms (a car's
        /// roof is 3.9 m over them), and a doorway's height.
        /// </summary>
        public const double HallHeight = 5.4, HallWall = 0.25, HallRoof = 0.3, HallSill = 1.15, HallHead = 3.5, HallPier = 0.5, HallPortal = 4.5, HallDoor = 3.3;

        /// <summary>The end of a platform its stair leaves from (1: its front end, the way the line runs; -1: its back end).</summary>
        public int StairEnd(int side) => Way[side] > 0.0 ? 1 : -1;

        /// <summary>
        /// A PLATFORM'S LIFT (World.LiftPlan.ForStation): a shaft of its own on the strip beyond the end of the platform its stair
        /// does not leave from, its doorway toward the platform on both levels (the street's opens toward the platform's end). The
        /// shaft is so wide (across the platform: between the cars' way and the platform's outside there is no more) and so long
        /// (ApartmentLayout.LiftShaft, a building's), wall middle to wall middle, its walls so thick (a building's: FloorPlan.WallThickness) and
        /// its doorway so wide; its door wall's face stands a gangway's length beyond the platform's end, so the frame under that
        /// end is not before its doorway at the street.
        /// </summary>
        public const double LiftShaft = 3.0, LiftLength = 3.7, LiftWall = 0.16, LiftDoor = 1.4, LiftGangway = 1.6;

        /// <summary>
        /// At the street the lift's floor is the highest of the strip's paving under its shaft and before its doorway and this much
        /// more (paving showing through a cabin's floor is the worst of it), which on a strip that falls across leaves it a step or
        /// two over the paving on the low side:
        /// an apron slopes from the doorway down to the ground, as long as keeps it no steeper than the grade, within these lengths.
        /// </summary>
        public const double LiftSill = 0.03, LiftApron = 1.6, LiftApronMost = 2.8, LiftApronGrade = 0.2;

        /// <summary>
        /// For each platform: whether it has a lift (the strip is free beyond that end), where along the station the middle of its
        /// shaft is (it stands <see cref="ColumnOut"/> from the line, under the platform's middle), its floor at the street, how
        /// long the apron before its doorway is, and the heights of the apron's foot at its two corners (the one nearer the line,
        /// then the outer one): the ground's there.
        /// </summary>
        public readonly bool[] HasLift = new bool[2];
        public readonly double[] LiftAlong = new double[2], LiftGround = new double[2], LiftApronLength = new double[2];
        public readonly double[][] LiftApronFoot = { new double[2], new double[2] };

        /// <summary>The end of a platform its lift stands beyond: the one its stair does not leave from.</summary>
        public int LiftEnd(int side) => -StairEnd(side);

        /// <summary>Half the shaft's outside, wall face to wall face: across the platform, and along it.</summary>
        public static double LiftOuterHalf => (LiftShaft + LiftWall) * 0.5;

        public static double LiftOuterHalfLong => (LiftLength + LiftWall) * 0.5;

        /// <summary>From the line's middle to where the lane a platform runs on into ends, and its outer lane begins.</summary>
        public double LaneEdge(int side) => StairOut[side];

        public static StationShape Of(PlanWorld world, MonorailStation station)
        {
            var shape = new StationShape { Station = station, PlatformTop = station.Top + CarFloor };
            shape.Edge = station.BeamOut + PlatformEdge;
            shape.Width = PlatformWidth;
            for (int side = 0; side < 2; side++)
            {
                shape.StairOut[side] = shape.Edge + StairWidth;
                shape.ColumnOut[side] = shape.Edge + PlatformWidth * 0.5;
            }

            // The frames, evenly along it; one whose column would not stand on the strip (a side street's mouth) is moved along to the
            // nearest place it does, or left out.
            double clear = MonorailPlanner.ColumnSize * 0.5 + 0.15, first = -HalfLength + EndFrame, each = 2.0 * (HalfLength - EndFrame) / (Frames - 1);
            for (int frame = 0; frame < Frames; frame++)
            {
                double along = first + frame * each;
                for (int k = 0; k <= 4; k++)
                {
                    double at = along + ((k & 1) == 0 ? 1.0 : -1.0) * ((k + 1) / 2) * 1.5;
                    if (Math.Abs(at) <= HalfLength - 1.0 && (shape.Columns.Count == 0 || at > shape.Columns[shape.Columns.Count - 1] + 6.0)
                        && Stands(world, shape.At(at, shape.ColumnOut[0]), clear) && Stands(world, shape.At(at, -shape.ColumnOut[1]), clear))
                    {
                        shape.Columns.Add(at);
                        break;
                    }
                }
            }

            // The stairs, each beyond an end of its platform: the left platform's beyond the station's back end by rule, the right
            // one's beyond its front (so each end has one); beyond the other end where a street or a building is in its way there.
            for (int side = 0; side < 2; side++)
            {
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    // (The last time round: neither end is free, so where the rule says, as it is. tools/cityplan's monorail report says so.)
                    bool anyway = attempt == 2;
                    double way = (side == 0) == (attempt == 1) ? 1.0 : -1.0, inner = way * HalfLength;
                    shape.Measure(world, side, inner, way, out int risers, out int flights);
                    double end = inner + way * (Landing + risers * Tread + (flights > 1 ? Landing : 0.0));
                    if (anyway || shape.TowerStands(world, side, Math.Min(inner, end), Math.Max(inner, end)))
                    {
                        shape.TowerFrom[side] = Math.Min(inner, end);
                        shape.TowerTo[side] = Math.Max(inner, end);
                        shape.Way[side] = way;
                        shape.Risers[side] = risers;
                        shape.Flights[side] = flights;
                        break;
                    }
                }
                shape.BuildTower(world, side);
            }
            for (int side = 0; side < 2; side++)
            {
                shape.PlaceLift(world, side);
            }
            return shape;
        }

        /// <summary>
        /// A platform's lift, beyond the end its stair does not leave from: there where all of its shaft stands on the strip. Its
        /// floor at the street is over all the ground under it, and an apron slopes from its doorway down to the ground.
        /// </summary>
        private void PlaceLift(PlanWorld world, int side)
        {
            double sign = side == 0 ? 1.0 : -1.0, end = LiftEnd(side), half = LiftOuterHalf, halfLong = LiftOuterHalfLong;
            double middle = end * (HalfLength + LiftGangway + halfLong), left = sign * ColumnOut[side];
            bool stands = true;
            for (int a = -1; a <= 1 && stands; a++)
            {
                for (int b = -1; b <= 1 && stands; b++)
                {
                    stands = Stands(world, At(middle + a * halfLong, left + b * half), 0.2);
                }
            }
            HasLift[side] = stands;
            LiftAlong[side] = middle;
            if (!stands)
            {
                return;
            }
            // (From where the shortest apron's foot is to the shaft's back wall, across all its width: the doorway is never in a dip.)
            double ground = double.MinValue, face = end * (HalfLength + LiftGangway);
            for (int a = -2; a <= 4; a++)
            {
                for (int b = -2; b <= 2; b++)
                {
                    Vec2 p = At(face + end * (a < 0 ? a * LiftApron * 0.5 : a * halfLong * 0.5), left + b * half * 0.5);
                    ground = Math.Max(ground, Paving(world, p));
                }
            }
            LiftGround[side] = ground + LiftSill;

            // The apron: as long as its fall to the lower of its foot's two corners asks (how long decides where the foot is).
            double length = LiftApron;
            for (int again = 0; again < 4; again++)
            {
                double fall = 0.0;
                for (int corner = 0; corner < 2; corner++)
                {
                    Vec2 p = At(face - end * length, left + sign * (corner == 0 ? -half : half));
                    LiftApronFoot[side][corner] = Paving(world, p) + LiftSill;
                    fall = Math.Max(fall, LiftGround[side] - LiftApronFoot[side][corner]);
                }
                double wanted = Math.Max(LiftApron, Math.Min(LiftApronMost, fall / LiftApronGrade));
                if (Math.Abs(wanted - length) < 0.05)
                {
                    break;
                }
                length = wanted;
            }
            LiftApronLength[side] = length;
            for (int corner = 0; corner < 2; corner++)
            {
                Vec2 p = At(face - end * length, left + sign * (corner == 0 ? -half : half));
                LiftApronFoot[side][corner] = Paving(world, p) + LiftSill;
            }
        }

        /// <summary>The top of the strip's paving at a point: the ground as built, and the kerb's rise the paving is laid at.</summary>
        private static double Paving(PlanWorld world, Vec2 p) => world.GroundHeight(p.X, p.Y) + PlanBuildings.PavingRise;

        /// <summary>Whether something so thick about its middle stands on the line's own strip at a point: off every street and its pavements, in no building.</summary>
        private static bool Stands(PlanWorld world, Vec2 p, double radius) =>
            MonorailPlanner.OwnGround(world, p, radius) && world.BuildingAt(p.X, p.Y, radius) < 0;

        /// <summary>Whether a platform's stair would stand on the strip, from one place along the station to another: both its lanes, all the way.</summary>
        private bool TowerStands(PlanWorld world, int side, double from, double to)
        {
            double sign = side == 0 ? 1.0 : -1.0;
            int steps = Math.Max(1, (int)Math.Ceiling((to - from) / 0.5));
            for (int step = 0; step <= steps; step++)
            {
                double along = from + (to - from) * step / steps;
                for (int lane = -1; lane <= 1; lane += 2)
                {
                    if (!Stands(world, At(along, sign * (StairOut[side] + lane * StairWidth * 0.5)), StairWidth * 0.5 - 0.05))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// Where a stair's first flight starts and ends along the station, and the lanes its odd and its even flights are in (to the
        /// left of the line): the odd ones in the lane by the cars, which the platform runs on into.
        /// </summary>
        private void Lanes(int side, double inner, double way, int risers, out double start, out double far, out double firstLane, out double secondLane)
        {
            double sign = side == 0 ? 1.0 : -1.0;
            start = inner + way * Landing;
            far = start + way * risers * Tread;
            firstLane = sign * (StairOut[side] - StairWidth * 0.5);
            secondLane = sign * (StairOut[side] + StairWidth * 0.5);
        }

        /// <summary>Where a stair of so many flights of so many steps comes down: an odd flight ends at its far end in the first lane, an even one back at its start in the other.</summary>
        private Vec2 Foot(int side, double inner, double way, int risers, int flights)
        {
            Lanes(side, inner, way, risers, out double start, out double far, out double firstLane, out double secondLane);
            return (flights & 1) == 1 ? At(far, firstLane) : At(start, secondLane);
        }

        /// <summary>
        /// How many flights a stair with its head at <paramref name="inner"/> has, and how many steps in each: as few flights as rise
        /// no more than <see cref="MostFlightRise"/> each (but none so low that the landing over it lacks <see cref="Headroom"/>), and
        /// then as many steps as keep each no higher than <see cref="MaxRiser"/>. The ground's height is taken where the last flight
        /// ends, and that depends on how long the flights are: a few times round settles it.
        /// </summary>
        private void Measure(PlanWorld world, int side, double inner, double way, out int risers, out int flights)
        {
            risers = 28;
            flights = 3;
            int fewest = int.MaxValue;
            for (int again = 0; again < 6; again++)
            {
                Vec2 foot = Foot(side, inner, way, risers, flights);
                double height = Math.Max(Headroom, PlatformTop - world.GroundHeight(foot.X, foot.Y));
                int wantFlights = Math.Max(1, Math.Min((int)Math.Floor(height / Headroom), (int)Math.Ceiling(height / MostFlightRise - 1e-9)));
                // (On a slope an odd count's foot and an even count's stand at different heights, and each can ask for the other: never
                // more flights than a round before asked for, each then a little higher than the rule.)
                fewest = Math.Min(fewest, wantFlights);
                wantFlights = fewest;
                int wantRisers = Math.Max(1, (int)Math.Ceiling(height / (wantFlights * MaxRiser) - 1e-9));
                if (wantFlights == flights && wantRisers == risers)
                {
                    break;
                }
                // (Never fewer steps on a later round with as many flights: on a slope the foot's ground would go back and forth for ever.)
                risers = wantFlights == flights ? Math.Max(risers, wantRisers) : wantRisers;
                flights = wantFlights;
            }
        }

        /// <summary>
        /// A platform's stair, between <see cref="TowerFrom"/> and <see cref="TowerTo"/>: the platform runs on past its end onto a head
        /// landing in the lane by the cars; from there flight after flight, each back beside the one before in the other lane, a
        /// landing across both lanes at each turn, down to the strip.
        /// </summary>
        private void BuildTower(PlanWorld world, int side)
        {
            double sign = side == 0 ? 1.0 : -1.0, way = Way[side];
            int flights = Flights[side], risers = Risers[side];
            double inner = way > 0.0 ? TowerFrom[side] : TowerTo[side];
            Lanes(side, inner, way, risers, out double start, out double far, out double firstLane, out double secondLane);
            Vec2 foot = Foot(side, inner, way, risers, flights);
            double height = PlatformTop - world.GroundHeight(foot.X, foot.Y);

            // (The first lane is the one nearer the line: to the right of the other on the left platform's side.)
            bool firstLeft = side != 0;
            List<StationStair> stair = Stairs[side];
            double y = PlatformTop;
            // The head: the platform's own level, on past its end, railed either side (the cars one side, the drop to the turn under it the other).
            stair.Add(new StationStair { From = At(inner, firstLane), To = At(start, firstLane), FromY = y, ToY = y, RailLeft = true, RailRight = true });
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

            // A post at each outer corner of the landings at either end, up to the highest landing there: at the head's end the lane by
            // the cars carries the head itself, the outer lane the turn under it.
            const double In = 0.14;
            double headTop = PlatformTop, nearTop = flights > 2 ? PlatformTop - 2.0 * height / flights : double.NaN;
            double farTop = flights > 1 ? PlatformTop - height / flights : double.NaN;
            for (int k = 0; k < 2; k++)
            {
                double lane = sign * (k == 0 ? StairOut[side] - StairWidth + In : StairOut[side] + StairWidth - In);
                double near = k == 0 ? headTop : nearTop;
                if (!double.IsNaN(near))
                {
                    Posts.Add((At(start - way * In, lane), near));
                    Posts.Add((At(start - way * (Landing - In), lane), near));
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
