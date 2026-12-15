using System.Collections.Generic;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// A MONORAIL STATION'S LIFTS (docs/LAYERED_CITY_PLAN.md, "A station's lifts"): one for each platform, in a shaft of its own on the
    /// strip beyond the end of the platform its stair does not leave from (StationShape.PlaceLift). The same lift as a building's
    /// (the same cabin, doors, buttons, music and the same shared state), with two storeys, the street and the platform, in a frame of
    /// its own: the middle of its shaft, +Z on along the station away from the platform, so its doorways are in its wall at the
    /// least z and open toward the platform on both levels. It always has power, as the trains have.
    /// Pure: from the plan and the line.
    /// </summary>
    public sealed partial class LiftPlan
    {
        /// <summary>Station lifts are numbered from here (no world has so many buildings): this, and two for each station, its left platform's first.</summary>
        public const int FirstStationId = 1 << 24;

        /// <summary>A body within this of a station lift's shaft, level, may have its hand at it.</summary>
        private const float StationReach = 3.5f;

        /// <summary>The station and the platform (0: left of the way the line runs) a station's lift serves; -1 for a building's.</summary>
        public int Station = -1, Platform = -1;

        private float[] _levels;
        private double _originX, _originZ, _axisX = 1.0, _axisZ;

        private static readonly Dictionary<int, LiftPlan> StationKept = new Dictionary<int, LiftPlan>();
        private static PlanWorld _stationsOf;

        public static int StationId(int station, int side) => FirstStationId + station * 2 + side;

        /// <summary>The storey nearest a height.</summary>
        public int NearestFloor(float y)
        {
            int nearest = 0;
            for (int floor = 1; floor < Floors; floor++)
            {
                if (Mathf.Abs(y - FloorY(floor)) < Mathf.Abs(y - FloorY(nearest)))
                {
                    nearest = floor;
                }
            }
            return nearest;
        }

        /// <summary>A storey's name on its button: the street's is G, a station's platform P.</summary>
        public string NameOf(int floor) => floor == 0 ? "G" : Station >= 0 ? "P" : floor.ToString();

        /// <summary>The lift of a station's platform, or null where it has none (no such station, no room on the strip beyond that end).</summary>
        public static LiftPlan ForStation(PlanWorld plan, int station, int side)
        {
            if (plan == null || station < 0 || side < 0 || side > 1)
            {
                return null;
            }
            MonorailNetwork monorail = MonorailPlan.For(plan);
            if (station >= monorail.Stations.Count)
            {
                return null;   // (and nothing kept of it: a number off the wire can be any)
            }
            int id = StationId(station, side);
            lock (StationKept)
            {
                if (!ReferenceEquals(_stationsOf, plan))
                {
                    _stationsOf = plan;
                    StationKept.Clear();
                }
                if (StationKept.TryGetValue(id, out LiftPlan known))
                {
                    return known;
                }
            }
            LiftPlan lift = Make(monorail.ShapeOf(plan, station), side, id);
            lock (StationKept)
            {
                if (ReferenceEquals(_stationsOf, plan))
                {
                    StationKept[id] = lift;
                }
            }
            return lift;
        }

        private static LiftPlan Make(StationShape shape, int side, int id)
        {
            if (!shape.HasLift[side])
            {
                return null;
            }
            Vec2 middle = shape.At(shape.LiftAlong[side], (side == 0 ? 1.0 : -1.0) * shape.ColumnOut[side]);
            Vec2 away = shape.Station.Along * shape.LiftEnd(side);
            float half = (float)StationShape.LiftShaft * 0.5f, halfLong = (float)StationShape.LiftLength * 0.5f, wall = (float)StationShape.LiftWall * 0.5f, door = (float)StationShape.LiftDoor * 0.5f;
            return new LiftPlan
            {
                Id = id, Station = shape.Station.Id, Platform = side,
                Shaft = Rect.MinMaxRect(-half, -halfLong, half, halfLong),
                Inside = Rect.MinMaxRect(-half + wall, -halfLong + wall, half - wall, halfLong - wall),
                DoorSide = 2, DoorFrom = -door, DoorTo = door,
                _levels = new[] { (float)shape.LiftGround[side], (float)shape.PlatformTop },
                // (+Z is away from the platform: +X is that turned a quarter clockwise.)
                _originX = middle.X, _originZ = middle.Y, _axisX = away.Y, _axisZ = -away.X,
            };
        }

        /// <summary>The lift the shared state knows by a number: a building's, or a station's. Null where there is none.</summary>
        public static LiftPlan ById(CityWorld world, int id)
        {
            if (world == null || id < 0)
            {
                return null;
            }
            if (id >= FirstStationId)
            {
                return ForStation(world.Plan, (id - FirstStationId) / 2, (id - FirstStationId) & 1);
            }
            return id < world.BuildingCount ? For(world.Building(id)) : null;
        }

        /// <summary>The station lift a body with its feet at <paramref name="feet"/> is in or before, if any: the nearest whose shaft is in reach.</summary>
        public static LiftPlan StationLiftAt(PlanWorld plan, Vector3 feet)
        {
            MonorailNetwork monorail = MonorailPlan.For(plan);
            // (A shaft's middle is within a few metres of its platform's end, and the platform's middle some metres from the line's.)
            double within = StationShape.HalfLength + StationShape.LiftLength + StationReach + 12.0;
            LiftPlan found = null;
            float best = float.MaxValue;
            foreach (MonorailStation station in monorail.Stations)
            {
                double dx = feet.x - station.P.X, dz = feet.z - station.P.Y;
                if (dx * dx + dz * dz > within * within)
                {
                    continue;
                }
                for (int side = 0; side < 2; side++)
                {
                    LiftPlan lift = ForStation(plan, station.Id, side);
                    if (lift == null || feet.y < lift.FloorY(0) - 1.0f || feet.y > lift.FloorY(lift.Floors - 1) + CabinHeight)
                    {
                        continue;
                    }
                    lift.WorldToLocal(feet.x, feet.z, out double x, out double z);
                    float away = Mathf.Max(Mathf.Abs((float)x), Mathf.Abs((float)z)) - lift.Shaft.width * 0.5f;
                    if (away < StationReach && away < best)
                    {
                        best = away;
                        found = lift;
                    }
                }
            }
            return found;
        }
    }
}
