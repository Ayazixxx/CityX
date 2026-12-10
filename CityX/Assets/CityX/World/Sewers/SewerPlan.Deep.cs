using System;
using System.Collections.Generic;
using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>
    /// A hall of the old works (docs/SEWERS.md): a round pillared cistern far under the drains, a basin of water in its middle and a dry
    /// floor round it, big enough for a camp. Its wall is a ring of sides, as a room's is, with a tunnel's mouth in some of them and a
    /// door for a room to be built behind in others.
    /// </summary>
    public sealed class SewerHall
    {
        public int QuarterX, QuarterY;
        public Vec2 Centre;

        /// <summary>To the corners of its wall.</summary>
        public double Radius;

        /// <summary>Level, both of them.</summary>
        public double Floor;
        public double Height;

        public double Ceiling => Floor + Height;

        /// <summary>The basin in its middle, and the ring its pillars stand on round it.</summary>
        public double BasinRadius;
        public double PillarRing;
        public int Pillars;

        /// <summary>The room of the drains the way down comes from, and the way down: its ring through that room's floor and this hall's ceiling, its ladder from this floor to that one.</summary>
        public SewerRoom Above;
        public SewerShaft Drop;

        /// <summary>The wall's corners, anticlockwise; side i runs from corner i to the next.</summary>
        public Vec2[] Plate;

        /// <summary>The section of the tunnel that opens in each side; null where the side is wall.</summary>
        public SewerSection[] Opening;

        /// <summary>The sides with a door in them (for a room behind, to come).</summary>
        public bool[] Door;

        /// <summary>The old tunnels that leave it, east, north, west, south; null where none does.</summary>
        public readonly SewerTube[] Links = new SewerTube[4];

        /// <summary>Whether its lamps burn (its quarter has power).</summary>
        public bool Lit;

        public SewerStyle Style;
        public int Tone;
    }

    /// <summary>
    /// THE OLD WORKS (docs/SEWERS.md, "How the sewers are organised"; owner, 2026-12-09: "it shouldnt just be a giant round walkway right
    /// beneath the street it should go deeper at some point ... start making it so we can later have people living down here with their
    /// own sewer people societies"). Under the drains, about 25 m down: a hall in most quarters, under one of the quarter's junction
    /// rooms, whose floor has the way down in it (a hole, a ladder, and the room's water running down it); and old tunnels straight
    /// from hall to hall, on a layout that pays no heed to the streets. A pure function of the plan, as the drains are.
    /// </summary>
    public sealed partial class SewerPlan
    {
        /// <summary>How far under the lowest ground over it a hall's floor is, metres.</summary>
        public const double DeepDepth = 25.0;

        /// <summary>The share of quarters with a hall (where one can be laid).</summary>
        public const double HallShare = 0.75;

        public const double HallRadiusLeast = 15.0, HallRadiusMost = 21.0;
        public const double HallHeightLeast = 9.0, HallHeightMost = 12.0;

        /// <summary>A hall's basin: so much of its radius, so deep, its water so far under the floor.</summary>
        public const double BasinShare = 0.4;
        public const double BasinDepth = 1.5;
        public const double BasinWaterUnder = 0.4;

        /// <summary>The pillars stand this far outside the basin's edge.</summary>
        public const double PillarsOut = 1.3;

        /// <summary>How far from a room's middle the way down is, and the least clear floor round its ring.</summary>
        public const double DropOut = 2.0;
        public const double DropClear = 0.6;

        /// <summary>An old tunnel's water stands this far under its walkways (they are dry: ground to live on).</summary>
        public const double OldWater = -0.35;

        /// <summary>The least rock between an old tunnel's crown and the ground, metres (the drains' beds are under 10 m down).</summary>
        public const double OldCover = 12.0;

        /// <summary>Two tunnels leave a hall no nearer each other than this, degrees round it.</summary>
        public const double LeastBetweenMouths = 40.0;

        /// <summary>The share of a hall's free sides with a door in them.</summary>
        public const double DoorShare = 0.5;

        private readonly Dictionary<(int, int), SewerHall> _halls = new Dictionary<(int, int), SewerHall>();
        private readonly List<SewerTube> _oldTubes = new List<SewerTube>();
        private readonly Dictionary<(int, int), List<SewerHall>> _hallsByChunk = new Dictionary<(int, int), List<SewerHall>>();
        private readonly Dictionary<(int, int), List<SewerTube>> _oldTubesByChunk = new Dictionary<(int, int), List<SewerTube>>();

        private static readonly List<SewerHall> NoHalls = new List<SewerHall>();
        private static readonly List<SewerTube> NoTubes = new List<SewerTube>();

        /// <summary>Every hall, in no order.</summary>
        public IEnumerable<SewerHall> Halls => _halls.Values;

        /// <summary>Every old tunnel.</summary>
        public IReadOnlyList<SewerTube> OldTubes => _oldTubes;

        /// <summary>The hall of a quarter, or null.</summary>
        public SewerHall Hall(int quarterX, int quarterY) => _halls.TryGetValue((quarterX, quarterY), out SewerHall hall) ? hall : null;

        /// <summary>The halls any part of which is in a chunk.</summary>
        public List<SewerHall> HallsIn(int chunkX, int chunkY) => _hallsByChunk.TryGetValue((chunkX, chunkY), out List<SewerHall> halls) ? halls : NoHalls;

        /// <summary>The old tunnels any part of which is in a chunk.</summary>
        public List<SewerTube> OldTubesIn(int chunkX, int chunkY) => _oldTubesByChunk.TryGetValue((chunkX, chunkY), out List<SewerTube> tubes) ? tubes : NoTubes;

        private double QuarterUnit(int x, int y, ulong what) => WorldHash.Unit01(x, y, Salt + what, unchecked((ulong)(long)_plan.Seed));

        /// <summary>Lays the halls, their ways down and the tunnels between them. After the rooms, before the water is poured.</summary>
        private void LayTheOldWorks()
        {
            // The room each quarter's hall hangs under: the one nearest the quarter's middle that has floor for the hole.
            double cell = QuarterSize * _plan.Data.Config.Scale;
            var best = new Dictionary<(int, int), (SewerRoom Room, double Distance)>();
            foreach (SewerRoom room in _rooms)
            {
                if (room == null || WaterDepthAt(room.Node.P) > AnkleDeep) continue;   // (a flooded room would stand over its own drain)
                (int qx, int qy) = QuarterAt(room.Node.P);
                if (QuarterUnit(qx, qy, 41UL) >= HallShare) continue;
                double distance = (room.Node.P - new Vec2((qx + 0.5) * cell, (qy + 0.5) * cell)).Length;
                if (best.TryGetValue((qx, qy), out var held) && held.Distance <= distance) continue;
                if (TryDrop(room, 0.0, out _)) best[(qx, qy)] = (room, distance);
            }
            foreach (KeyValuePair<(int, int), (SewerRoom Room, double Distance)> pick in best)
            {
                SewerHall hall = LayHall(pick.Key.Item1, pick.Key.Item2, pick.Value.Room);
                if (hall != null) _halls[pick.Key] = hall;
            }

            // The tunnels: east and north of each hall, where both halls want the other's way.
            var keys = new List<(int, int)>(_halls.Keys);
            keys.Sort();
            foreach ((int x, int y) in keys)
            {
                LayOldTube(_halls[(x, y)], Hall(x + 1, y), 0);
                LayOldTube(_halls[(x, y)], Hall(x, y + 1), 1);
            }
            foreach ((int x, int y) in keys)
            {
                SewerHall hall = _halls[(x, y)];
                WallIn(hall);
                Index(_hallsByChunk, hall, hall.Centre.X - hall.Radius, hall.Centre.Y - hall.Radius, hall.Centre.X + hall.Radius, hall.Centre.Y + hall.Radius);
            }
            foreach (SewerTube tube in _oldTubes)
            {
                Vec2 a = tube.At(tube.Start), b = tube.At(tube.End);
                double reach = tube.Section.HalfWidth + 1.0;
                Index(_oldTubesByChunk, tube, Math.Min(a.X, b.X) - reach, Math.Min(a.Y, b.Y) - reach, Math.Max(a.X, b.X) + reach, Math.Max(a.Y, b.Y) + reach);
            }
        }

        private static void Index<T>(Dictionary<(int, int), List<T>> byChunk, T thing, double minX, double minZ, double maxX, double maxZ)
        {
            for (int cx = PlanWorld.ChunkOf(minX); cx <= PlanWorld.ChunkOf(maxX); cx++)
            {
                for (int cy = PlanWorld.ChunkOf(minZ); cy <= PlanWorld.ChunkOf(maxZ); cy++)
                {
                    if (!byChunk.TryGetValue((cx, cy), out List<T> list)) byChunk[(cx, cy)] = list = new List<T>();
                    list.Add(thing);
                }
            }
        }

        /// <summary>
        /// The way down out of a room, if it has floor for one: its ring <see cref="DropOut"/> from the room's middle, on the side
        /// furthest from the tunnels' mouths, clear of the walls; the ladder on the side of it that leaves somewhere to stand.
        /// </summary>
        private bool TryDrop(SewerRoom room, double bottom, out SewerShaft drop)
        {
            drop = null;
            Vec2 centre = room.Node.P;
            int n = room.Plate.Length;
            double bestScore = -1.0;
            Vec2 bestAt = centre, bestOut = new Vec2(1.0, 0.0);
            for (int i = 0; i < 8; i++)
            {
                var outward = new Vec2(RingCos[i], RingSin[i]);
                Vec2 at = centre + outward * DropOut;
                if (!PlanMath.PointInPolygon(at, room.Plate)) continue;
                double wall = double.MaxValue, mouth = double.MaxValue;
                for (int k = 0; k < n; k++)
                {
                    double d = PlanMath.DistanceToSegment(at, room.Plate[k], room.Plate[(k + 1) % n], out _);
                    wall = Math.Min(wall, d);
                    if (room.Opening[k] != null) mouth = Math.Min(mouth, d);
                }
                if (wall < NeckHalfWidth + DropClear) continue;
                double score = Math.Min(mouth, 50.0);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestAt = at;
                    bestOut = outward;
                }
            }
            if (bestScore < 0.0 || !TryRoomFloor(room, bestAt, out double top)) return false;

            // The ladder's back to whichever side leaves a place to stand at its top: toward the wall, to either side, toward the middle.
            foreach (Vec2 normal in new[] { -bestOut, bestOut.Perp, -bestOut.Perp, bestOut })
            {
                Vec2 stand = bestAt - normal * (NeckHalfWidth + 0.75);
                if (!PlanMath.PointInPolygon(stand, room.Plate)) continue;
                double wall = double.MaxValue;
                for (int k = 0; k < n; k++)
                {
                    wall = Math.Min(wall, PlanMath.DistanceToSegment(stand, room.Plate[k], room.Plate[(k + 1) % n], out _));
                }
                if (wall < 0.45 || (room.Shaft != null && (stand - room.Shaft.Centre).Length < NeckHalfWidth + 0.5)) continue;
                var ring = new Vec2[8];
                double corner = NeckHalfWidth / 0.9238795325112867;   // cos 22.5 degrees
                for (int i = 0; i < 8; i++)
                {
                    ring[i] = bestAt + (-normal).Rotated(RingCos[i], RingSin[i]) * corner;
                }
                drop = new SewerShaft { Centre = bestAt, Normal = normal, Ring = ring, Open = true, Bottom = bottom, Top = top };
                return true;
            }
            return false;
        }

        /// <summary>A quarter's hall under a room: placed so the way down lands on its dry floor, its floor <see cref="DeepDepth"/> under the lowest ground over it.</summary>
        private SewerHall LayHall(int qx, int qy, SewerRoom room)
        {
            if (!TryDrop(room, 0.0, out SewerShaft drop)) return null;
            double radius = HallRadiusLeast + (HallRadiusMost - HallRadiusLeast) * QuarterUnit(qx, qy, 42UL);
            double basin = radius * BasinShare;
            double pillarRing = basin + PillarsOut;
            double landing = (pillarRing + 0.8 + radius) * 0.5;
            double angle = QuarterUnit(qx, qy, 43UL) * Math.PI * 2.0;
            Vec2 centre = drop.Centre - new Vec2(Math.Cos(angle), Math.Sin(angle)) * landing;

            double lowest = Ground(centre);
            for (int ring = 1; ring <= 2; ring++)
            {
                for (int i = 0; i < 8; i++)
                {
                    lowest = Math.Min(lowest, Ground(centre + new Vec2(RingCos[i], RingSin[i]) * ((radius + 2.0) * ring * 0.5)));
                }
            }
            double height = HallHeightLeast + (HallHeightMost - HallHeightLeast) * QuarterUnit(qx, qy, 44UL);
            double floor = lowest - DeepDepth;
            if (drop.Top - (floor + height) < 3.0) return null;   // (the room's floor must be well over the hall's ceiling)

            drop.Bottom = floor;
            room.Drop = drop;
            return new SewerHall
            {
                QuarterX = qx,
                QuarterY = qy,
                Centre = centre,
                Radius = radius,
                Floor = floor,
                Height = height,
                BasinRadius = basin,
                PillarRing = pillarRing,
                Pillars = Math.Max(6, (int)Math.Round(pillarRing * Math.PI * 2.0 / 6.5)),
                Above = room,
                Drop = drop,
                Lit = PoweredAt(centre),
                // The old works are brick or stone: built before the concrete.
                Style = QuarterUnit(qx, qy, 45UL) < 0.5 ? SewerStyle.BrickVault : SewerStyle.StoneArch,
                Tone = ToneAt(centre),
            };
        }

        /// <summary>The way a hall's neighbour lies from it, 0 east, 1 north, 2 west, 3 south: the quarter that way.</summary>
        private static (int X, int Y) Step(int way) => way == 0 ? (1, 0) : way == 1 ? (0, 1) : way == 2 ? (-1, 0) : (0, -1);

        /// <summary>
        /// Whether a hall wants the tunnel to its neighbour <paramref name="way"/>: that neighbour has a hall, and no neighbour before it
        /// (east, north, west, south) lies within <see cref="LeastBetweenMouths"/> of the same bearing. By the halls' places alone, so
        /// both ends can be asked.
        /// </summary>
        private bool Wants(SewerHall hall, int way)
        {
            (int sx, int sy) = Step(way);
            SewerHall to = Hall(hall.QuarterX + sx, hall.QuarterY + sy);
            if (to == null) return false;
            double bearing = Bearing(hall, to);
            for (int earlier = 0; earlier < way; earlier++)
            {
                (int ex, int ey) = Step(earlier);
                SewerHall other = Hall(hall.QuarterX + ex, hall.QuarterY + ey);
                if (other == null) continue;
                double between = Math.Abs(bearing - Bearing(hall, other));
                if (between > 180.0) between = 360.0 - between;
                if (between < LeastBetweenMouths) return false;
            }
            return true;
        }

        private static double Bearing(SewerHall from, SewerHall to)
        {
            Vec2 d = to.Centre - from.Centre;
            return Math.Atan2(d.Y, d.X) * 180.0 / Math.PI;
        }

        /// <summary>How far from a hall's middle the mouth of a tunnel this wide stands (its two corners on the wall's circle).</summary>
        private static double MouthOut(SewerHall hall, SewerSection section) =>
            Math.Sqrt(hall.Radius * hall.Radius - section.HalfWidth * section.HalfWidth);

        /// <summary>The old tunnel from a hall to its neighbour east (way 0) or north (way 1), straight from wall to wall.</summary>
        private void LayOldTube(SewerHall from, SewerHall to, int way)
        {
            if (to == null || !Wants(from, way) || !Wants(to, way + 2)) return;
            Vec2 span = to.Centre - from.Centre;
            double length = span.Length;
            SewerStyle style = QuarterUnit(from.QuarterX * 2 + way, from.QuarterY, 46UL) < 0.5 ? SewerStyle.BrickVault : SewerStyle.StoneArch;
            SewerSection section = SewerSection.For(SewerKind.Trunk, style);
            double start = MouthOut(from, section), end = length - MouthOut(to, section);
            if (end - start < 12.0) return;

            int pieces = Math.Max(2, (int)Math.Round((end - start) / RingSpacing));
            var tube = new SewerTube
            {
                Section = section,
                Origin = from.Centre,
                Dir = span / length,
                Stations = new double[pieces + 1],
                Floors = new double[pieces + 1],
                WaterStart = OldWater,
                WaterEnd = OldWater,
                Tone = from.Tone,
                Old = true,
            };
            for (int i = 0; i <= pieces; i++)
            {
                double t = (double)i / pieces;
                tube.Stations[i] = start + (end - start) * t;
                tube.Floors[i] = from.Floor + (to.Floor - from.Floor) * t;
                if (i > 0 && i < pieces)
                {
                    // Under a dip in the ground (a dry channel) it goes down with it.
                    tube.Floors[i] = Math.Min(tube.Floors[i], Ground(tube.At(tube.Stations[i])) - OldCover - section.Crown);
                }
            }
            tube.Fittings = FittingsOf(tube, 1000003 + from.QuarterX * 7919 + from.QuarterY * 104729 + way);
            from.Links[way] = tube;
            to.Links[way + 2] = tube;
            _oldTubes.Add(tube);
        }

        /// <summary>
        /// A hall's wall: a side square across each tunnel that leaves it, its corners on the wall's circle, and the circle between
        /// them in sides of 22.5 degrees or less; a door in a share of the sides that are whole.
        /// </summary>
        private void WallIn(SewerHall hall)
        {
            var mouths = new List<(double Bearing, double Half, SewerSection Section)>();
            for (int way = 0; way < 4; way++)
            {
                SewerTube tube = hall.Links[way];
                if (tube == null) continue;
                Vec2 d = way < 2 ? tube.Dir : -tube.Dir;
                mouths.Add((Math.Atan2(d.Y, d.X), Math.Asin(tube.Section.HalfWidth / hall.Radius), tube.Section));
            }
            mouths.Sort((a, b) => a.Bearing.CompareTo(b.Bearing));

            var plate = new List<Vec2>();
            var opening = new List<SewerSection>();
            Vec2 On(double bearing) => hall.Centre + new Vec2(Math.Cos(bearing), Math.Sin(bearing)) * hall.Radius;
            void Arc(double fromBearing, double toBearing)
            {
                // From the corner already laid to the one before toBearing's: the circle between, the last corner left to whoever comes next.
                int sides = Math.Max(1, (int)Math.Ceiling((toBearing - fromBearing) / (Math.PI / 8.0) - 1e-9));
                for (int i = 0; i < sides; i++)
                {
                    plate.Add(On(fromBearing + (toBearing - fromBearing) * i / sides));
                    opening.Add(null);
                }
            }
            if (mouths.Count == 0)
            {
                Arc(0.0, Math.PI * 2.0);
            }
            for (int i = 0; i < mouths.Count; i++)
            {
                (double bearing, double half, SewerSection section) = mouths[i];
                plate.Add(On(bearing - half));
                opening.Add(section);
                double next = i + 1 < mouths.Count ? mouths[i + 1].Bearing - mouths[i + 1].Half : mouths[0].Bearing - mouths[0].Half + Math.PI * 2.0;
                Arc(bearing + half, next);
            }
            hall.Plate = plate.ToArray();
            hall.Opening = opening.ToArray();
            hall.Door = new bool[hall.Plate.Length];
            for (int i = 0; i < hall.Plate.Length; i++)
            {
                int next = (i + 1) % hall.Plate.Length;
                bool whole = hall.Opening[i] == null && (hall.Plate[next] - hall.Plate[i]).Length >= 3.2;
                hall.Door[i] = whole && WorldHash.Unit01(hall.QuarterX * 64 + i, hall.QuarterY, Salt + 47UL, unchecked((ulong)(long)_plan.Seed)) < DoorShare;
            }
        }

        /// <summary>The hall a point is in (anywhere from its basin's bed to its ceiling), or null.</summary>
        public SewerHall HallAt(double x, double y, double z)
        {
            foreach (SewerHall hall in HallsIn(PlanWorld.ChunkOf(x), PlanWorld.ChunkOf(z)))
            {
                if (y < hall.Floor - BasinDepth - 1.5 || y > hall.Ceiling + 1.0) continue;
                if ((new Vec2(x, z) - hall.Centre).Length <= hall.Radius + 0.6) return hall;
            }
            return null;
        }

        /// <summary>Whether a point is in the old works: a hall, an old tunnel, or the neck of a way down.</summary>
        public bool InTheOldWorksAt(double x, double y, double z) => InTheOldWorks(new Vec2(x, z), y);

        private bool InTheOldWorks(Vec2 p, double y)
        {
            int cx = PlanWorld.ChunkOf(p.X), cy = PlanWorld.ChunkOf(p.Y);
            foreach (SewerHall hall in HallsIn(cx, cy))
            {
                if (y >= hall.Floor - BasinDepth - 1.5 && y <= hall.Ceiling + 1.0 && (p - hall.Centre).Length <= hall.Radius + 0.6) return true;
                if (y > hall.Ceiling && y <= hall.Drop.Top + 0.2 && (p - hall.Drop.Centre).Length <= NeckHalfWidth + 0.4) return true;
            }
            foreach (SewerTube tube in OldTubesIn(cx, cy))
            {
                if (InTube(tube, p, y, out _)) return true;
            }
            return false;
        }
    }
}
