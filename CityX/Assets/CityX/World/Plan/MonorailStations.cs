using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>A stretch of a station's stair: a flight of steps (it falls from its start to its end) or a level landing.</summary>
    public struct StationStair
    {
        /// <summary>The middle of its start and of its end, and the height of each.</summary>
        public Vec2 From, To;
        public double FromY, ToY;

        /// <summary>How many steps; 0 for a landing.</summary>
        public int Risers;

        public bool IsLanding => Risers == 0;
    }

    /// <summary>
    /// A MONORAIL STATION AS IT IS BUILT (docs/LAYERED_CITY_PLAN.md): a platform either side of the beams, level with a car's floor, under
    /// a canopy; from the end of each a gangway out over the carriageway to a stair that comes down along the pavement, flight and
    /// landing, to the street. Columns under the beam carry it all on wide caps, so nothing of it stands in the carriageway but them.
    /// Pure: from the plan and the line.
    /// </summary>
    public sealed class StationShape
    {
        /// <summary>A car's floor over the top of the beam (a straddle car sits over its beam), and so the platforms'.</summary>
        public const double CarFloor = 1.15;

        /// <summary>
        /// From a beam's middle to its platform's edge, a platform's width (and the least, where the street is narrow: the stair beside
        /// it has to come down on the pavement) and thickness, and how high over it its canopy is.
        /// </summary>
        public const double PlatformEdge = MonorailNetwork.CarHalfWidth + 0.25, PlatformWidth = 3.6, NarrowPlatform = 2.2, PlatformThickness = 0.35, CanopyHeight = 4.6;

        /// <summary>The stair: its width, a step's rise at most and its tread, the most steps in a flight, a landing's length.</summary>
        public const double StairWidth = 2.2, MaxRiser = 0.2, Tread = 0.36, FlightRisers = 16, Landing = 1.8;

        /// <summary>The gangway from a platform to its stair's head: how long along the platform.</summary>
        public const double GangwayLength = 2.6;

        /// <summary>The columns under a station: this far apart (their caps reach out under both platforms).</summary>
        public const double ColumnSpacing = 14.0;

        public MonorailStation Station;

        /// <summary>From the line's middle to each platform's edge (beyond the beam on that side), how wide the platforms are, and to their outer edge.</summary>
        public double Edge, Width;
        public double Outer => Edge + Width;

        /// <summary>The top of its platforms.</summary>
        public double PlatformTop;

        /// <summary>From the line's middle to the middle of each stair: on the pavement, or as far out as the platform's edge allows.</summary>
        public double StairOut;

        /// <summary>The stairs, one for each platform (0: to the left of the way the line runs; 1: to the right), from the head down.</summary>
        public readonly List<StationStair>[] Stairs = { new List<StationStair>(), new List<StationStair>() };

        /// <summary>Where along the line (from the station's middle) each column stands.</summary>
        public readonly List<double> Columns = new List<double>();

        /// <summary>A point of the station: so far along the line from its middle, so far to the left of it.</summary>
        public Vec2 At(double along, double left) => Station.P + Station.Along * along + Station.Along.Perp * left;

        /// <summary>The half of its length the platforms take.</summary>
        public static double HalfLength => MonorailPlanner.StationLength * 0.5;

        public static StationShape Of(PlanWorld world, MonorailStation station)
        {
            var shape = new StationShape { Station = station, PlatformTop = station.Top + CarFloor };
            PlanConfig config = world.Data.Config;

            // The street it stands over: the widest road at the nearest junction decides where the pavement is.
            double roadHalf = RoadHalfAt(world, station.P);
            // As wide as a platform is, or as the street leaves between the beams and a stair that still comes down on the pavement.
            const double StairGap = 0.3, OffTheFronts = 0.1;
            shape.Edge = station.BeamOut + PlatformEdge;
            shape.Width = Math.Min(PlatformWidth, Math.Max(NarrowPlatform, roadHalf + config.SidewalkWidth - OffTheFronts - StairWidth - StairGap - shape.Edge));
            shape.StairOut = Math.Max(shape.Outer + StairGap + StairWidth * 0.5, roadHalf + config.SidewalkWidth * 0.5);
            if (shape.HasBlock)
            {
                // (Beside a block's wall, not in it.)
                shape.StairOut = Math.Max(shape.StairOut, shape.BlockHalf + StairGap + StairWidth * 0.5);
            }

            for (double along = -HalfLength + 3.0; along <= HalfLength - 3.0 + 1e-6; along += ColumnSpacing)
            {
                shape.Columns.Add(along);
            }

            // Each stair: from a gangway at one end of the platform, down along the street toward the other end and on past it as far as
            // the street is below; the left one from one end, the right one from the other, so each pavement is reached from each way.
            for (int side = 0; side < 2; side++)
            {
                double left = side == 0 ? shape.StairOut : -shape.StairOut;
                double direction = side == 0 ? 1.0 : -1.0;
                double along = -direction * (HalfLength - GangwayLength * 0.5);
                double y = shape.PlatformTop;
                List<StationStair> stair = shape.Stairs[side];
                // The head: a landing beside the gangway.
                Vec2 head0 = shape.At(along - direction * GangwayLength * 0.5, left), head1 = shape.At(along + direction * GangwayLength * 0.5, left);
                stair.Add(new StationStair { From = head0, To = head1, FromY = y, ToY = y });
                along += direction * GangwayLength * 0.5;
                for (int flight = 0; flight < 40; flight++)
                {
                    // As many steps as a flight has, or as few as reach the street: the street's own height where the flight would end.
                    Vec2 from = shape.At(along, left);
                    int risers = (int)FlightRisers;
                    for (int tryRisers = 1; tryRisers <= (int)FlightRisers; tryRisers++)
                    {
                        Vec2 end = shape.At(along + direction * tryRisers * Tread, left);
                        double ground = world.GroundHeight(end.X, end.Y);
                        if (y - tryRisers * MaxRiser <= ground + 0.02)
                        {
                            risers = tryRisers;
                            break;
                        }
                    }
                    Vec2 to = shape.At(along + direction * risers * Tread, left);
                    double foot = world.GroundHeight(to.X, to.Y);
                    double toY = Math.Max(foot, y - risers * MaxRiser);
                    stair.Add(new StationStair { From = from, To = to, FromY = y, ToY = toY, Risers = risers });
                    along += direction * risers * Tread;
                    y = toY;
                    if (y <= foot + 0.03)
                    {
                        break;
                    }
                    Vec2 landing = shape.At(along + direction * Landing, left);
                    stair.Add(new StationStair { From = to, To = landing, FromY = y, ToY = y });
                    along += direction * Landing;
                    if (world.GroundHeight(landing.X, landing.Y) >= y - MaxRiser * 0.5)
                    {
                        break;   // the street has come up to the landing: that is the stair's foot
                    }
                }
            }
            return shape;
        }

        // ---- a block over the station (MonorailStation.BlockStoreys) ----

        /// <summary>A block's walls are this thick, each of its storeys this high, the floor between its hall and its storeys this deep.</summary>
        public const double BlockWall = 0.4, BlockStorey = 3.2, BlockFloor = 0.4;

        /// <summary>How many looks a block can wear, how many storeys it has at least and at most, and the share of the stations that could carry one that do.</summary>
        public const int BlockLooks = 4, FewestBlockStoreys = 5, MostBlockStoreys = 12;
        public const double BlockShare = 0.45;

        /// <summary>A block stands only where the beam is no higher over the street than this, and keeps this far off the buildings either side.</summary>
        public const double BlockHighest = 24.0, BlockOffTheFronts = 1.5;

        /// <summary>The trains' doorway in each end of a block: this far either side of the outer edge of a car, and over its roof.</summary>
        public const double PortalBeside = 0.55, PortalOver = 0.45;

        public bool HasBlock => Station.BlockStoreys > 0;

        /// <summary>From the line's middle to the outside of a block's long walls.</summary>
        public double BlockHalf => Outer + BlockWall;

        /// <summary>The hall's ceiling (where an open station's canopy is), and the top of the block's roof.</summary>
        public double HallCeiling => PlatformTop + CanopyHeight;
        public double BlockTop => HallCeiling + BlockFloor + Station.BlockStoreys * BlockStorey;

        /// <summary>Half the width of the trains' doorway in a block's ends.</summary>
        public double PortalHalf => Station.BeamOut + MonorailNetwork.CarHalfWidth + PortalBeside;

        /// <summary>Half the widest road at a place on the line: the road the station stands over.</summary>
        public static double RoadHalfAt(PlanWorld world, Vec2 p)
        {
            PlanConfig config = world.Data.Config;
            RoadNode node = RouteFinder.Nearest(world.Data, p);
            double roadHalf = config.StreetHalfWidth;
            if (node != null)
            {
                foreach (RoadEdge edge in node.Edges)
                {
                    if (edge.Alive && RoadNetwork.SegmentDistance(edge.A.P, edge.B.P, p, p) < 3.0)
                    {
                        roadHalf = Math.Max(roadHalf, CityPlan.HalfWidth(config, edge.Class));
                    }
                }
            }
            return roadHalf;
        }

        /// <summary>
        /// Whether a block can stand over a station on the way (two beams): the beam near enough the street, the street wide enough for
        /// the block between its buildings' fronts, and nothing built where its walls would be.
        /// </summary>
        public static bool CanCarryABlock(PlanWorld world, MonorailStation station)
        {
            if (station.End || station.BeamOut < MonorailNetwork.BeamOut - 1e-9 || station.Top - station.Ground > BlockHighest)
            {
                return false;
            }
            double half = station.BeamOut + PlatformEdge + PlatformWidth + BlockWall;
            if (RoadHalfAt(world, station.P) + world.Data.Config.SidewalkWidth < half + BlockOffTheFronts)
            {
                return false;
            }
            for (double along = -HalfLength - 2.0; along <= HalfLength + 2.0; along += 4.0)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vec2 p = station.P + station.Along * along + station.Along.Perp * (side * (half + 0.8));
                    if (world.BuildingAt(p.X, p.Y, 0.5) >= 0)
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
