using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>What a piece of open ground inside a block is used as.</summary>
    public enum GroundUse
    {
        /// <summary>An alley between lots (PlanBlock.Alleys).</summary>
        Alley,

        /// <summary>The narrow ground down a building's side or along its back: an alley in all but name.</summary>
        Passage,

        /// <summary>A paved court behind the buildings: a pedestrian place.</summary>
        Court,

        /// <summary>A car park: asphalt and painted bays.</summary>
        Parking,

        /// <summary>A service yard: bare concrete, bins, crates.</summary>
        Yard,

        /// <summary>A dead garden: dry earth, bare trees, a bench.</summary>
        Garden,

        /// <summary>Waste ground: earth and rubble.</summary>
        Vacant,

        /// <summary>The lane round the buildings in the middle of a big block.</summary>
        Lane,

        /// <summary>Land an expressway keeps clear of buildings, under its decks and beside them: a car park, a camp, a storage yard or waste ground.</summary>
        Underpass,
    }

    public enum FenceKind
    {
        /// <summary>Steel posts and rails with upright bars: seen through.</summary>
        Bars,

        /// <summary>Corrugated sheet on posts.</summary>
        Corrugated,

        /// <summary>A concrete panel wall.</summary>
        Concrete,

        /// <summary>Upright timber boards.</summary>
        Planks,
    }

    /// <summary>A straight run of fence from <see cref="A"/> to <see cref="B"/>, with a gap to walk through where it has a gate.</summary>
    public readonly struct FenceRun
    {
        /// <summary>A fence's height, and how wide the gap of a gate is, metres.</summary>
        public const double Height = 2.3;
        public const double GateWidth = 2.4;

        public readonly Vec2 A, B;
        public readonly FenceKind Kind;

        /// <summary>The middle of the gate's gap, metres from <see cref="A"/>; negative for a run with no gate.</summary>
        public readonly double GateAt;

        public readonly int Seed;

        public FenceRun(Vec2 a, Vec2 b, FenceKind kind, double gateAt, int seed)
        {
            A = a;
            B = b;
            Kind = kind;
            GateAt = gateAt;
            Seed = seed;
        }

        public double Length => (B - A).Length;

        /// <summary>Whether a point <paramref name="along"/> metres from A is in the gate's gap.</summary>
        public bool InGate(double along) => GateAt >= 0.0 && Math.Abs(along - GateAt) < GateWidth * 0.5;
    }

    /// <summary>One piece of open ground inside a block: its outline (convex, counter-clockwise), its use, and what stands on it.</summary>
    public sealed class GroundPatch
    {
        public Vec2[] Poly;
        public GroundUse Use;
        public int Seed;

        /// <summary>The lot it is part of, or -1 for an alley or a court.</summary>
        public int Lot = -1;

        public readonly List<FenceRun> Fences = new List<FenceRun>();
        public readonly List<OpenPiece> Pieces = new List<OpenPiece>();

        /// <summary>Painted lines on it (a car park's bays).</summary>
        public readonly List<(Vec2 A, Vec2 B)> Paint = new List<(Vec2 A, Vec2 B)>();

        /// <summary>
        /// The smaller patches of the block that lie over part of this one (BlockGrounds.SettleOverlaps): this one is drawn round them and
        /// stands nothing in them, so no ground is laid twice at one height.
        /// </summary>
        public readonly List<Vec2[]> Over = new List<Vec2[]>();

        /// <summary>A car park's ways in (and out), each onto a street or an alley (BlockGrounds.CarParks.cs).</summary>
        public readonly List<CarParkEntrance> Entrances = new List<CarParkEntrance>();

        /// <summary>A car park's bays, each a rectangle of its own (four corners).</summary>
        public readonly List<Vec2[]> Bays = new List<Vec2[]>();

        /// <summary>The use of the land by an expressway when it is not its dice's (a car park with no way in is a storage yard); -1 for the dice's.</summary>
        public int ForcedKind = -1;

        /// <summary>One yard of several a big piece by an expressway is let out in (BlockGrounds.Compounds): fenced on every side, when it is fenced.</summary>
        public bool Compound;
    }

    /// <summary>
    /// THE GROUND INSIDE A BLOCK, PUT TO USE (owner, 2026-11-30: "there is still a lot of empty space in between buildings this where alleyways
    /// or pedestrians zones or parking lots should be, start incorporating fences as well"). A block used to be one sheet of paving from its
    /// kerb to its walls; a fifth of the land inside the lot lines is ground round a building inside its own lot, and it all looked like
    /// leftover pavement. Here every such piece gets a use, from the plan alone (nothing stored, the same on every machine):
    ///
    /// - the block's alleys and the court in its middle (LotSubdivider, "the inside of a block");
    /// - round each building, the ground behind it and down each side of it: narrow, it is a passage; wide enough, a yard (a small car
    ///   park, a service yard, a dead garden or waste ground, by the district and the lot's dice);
    /// - a lot that got no building, whole;
    /// - FENCES along the lot lines of those yards and passages (one fence to a line: the lot with the lower number puts it up), with a
    ///   gate where a yard faces a street or an alley, and none where a neighbour's wall already stands on the line;
    /// - a few things on each by its use: dumpsters, bins, crates and pallets in the alleys and yards, bare trees and a bench in a garden,
    ///   rubble on waste ground, planters and seats in a court, painted bays in a car park.
    /// </summary>
    public static partial class BlockGrounds
    {
        /// <summary>Ground reaching less than this far from its building's wall is left as paving, metres.</summary>
        public const double LeastReach = 1.6;

        /// <summary>Behind a building, and down its side, ground narrower than these is a passage and not a yard, metres.</summary>
        public const double BackYardFrom = 5.5;
        public const double SideYardFrom = 7.5;

        /// <summary>A yard is a car park only when it is this big (square metres) and this wide.</summary>
        public const double ParkingYardArea = 160.0;
        public const double ParkingYardWidth = 9.0;

        /// <summary>A fence stands this far inside its own lot's line, and is not put up where a building stands within this of the line's far side, metres.</summary>
        public const double FenceInset = 0.12;
        public const double WallNear = 0.6;

        /// <summary>Nothing of a block's ground is laid within this of Old Guy's land, metres.</summary>
        public const double TutorialClearMetres = 3.0;

        /// <summary>Between two rows of bays in a car park, the lane cars turn in, metres.</summary>
        public const double BayAisle = 7.0;

        /// <summary>A painted bay: its width and its length, metres.</summary>
        public const double BayWidth = 2.9;
        public const double BayLength = 5.6;

        private static readonly ConditionalWeakTable<PlanWorld, Dictionary<int, List<GroundPatch>>> Cache =
            new ConditionalWeakTable<PlanWorld, Dictionary<int, List<GroundPatch>>>();

        /// <summary>The open ground of a block, piece by piece.</summary>
        public static List<GroundPatch> For(PlanWorld plan, int blockIndex)
        {
            Dictionary<int, List<GroundPatch>> known = Cache.GetValue(plan, _ => new Dictionary<int, List<GroundPatch>>());
            lock (known)
            {
                if (known.TryGetValue(blockIndex, out List<GroundPatch> have)) return have;
            }
            List<GroundPatch> built = Build(plan, blockIndex);
            lock (known)
            {
                known[blockIndex] = built;
            }
            return built;
        }

        private static List<GroundPatch> Build(PlanWorld plan, int blockIndex)
        {
            var patches = new List<GroundPatch>();
            PlanBlock block = plan.Data.Blocks[blockIndex];
            if (block.Outer == null || block.Plaza || block.Mall) return patches;
            uint seed = PlanNoise.Mix(unchecked((uint)plan.Seed), 0x67726E64U);   // "grnd"
            _keepClear = KeepClearOf(plan, blockIndex);
            if (block.Alleys != null)
            {
                for (int i = 0; i < block.Alleys.Count; i++)
                {
                    patches.Add(AlleyPatch(block.Alleys[i]));
                }
            }
            if (block.Courts != null)
            {
                foreach (BlockCourt court in block.Courts)
                {
                    if (!Convex(court.Poly)) continue;
                    patches.Add(new GroundPatch { Poly = court.Poly, Use = UseOf(court.Role), Seed = court.Seed });
                }
            }
            if (block.Leftovers != null)
            {
                for (int i = 0; i < block.Leftovers.Count; i++)
                {
                    if (!Convex(block.Leftovers[i])) continue;
                    // A big piece is let out in yards with lanes between them (BlockGrounds.Furnishing.cs), each a patch with a use of its own.
                    uint piece = PlanNoise.Mix(seed, (uint)(0x900000 + blockIndex * 131 + i));
                    List<Vec2[]> yards = Compounds(block.Leftovers[i], piece);
                    for (int y = 0; y < yards.Count; y++)
                    {
                        patches.Add(new GroundPatch
                        {
                            Poly = yards[y],
                            Use = GroundUse.Underpass,
                            Seed = unchecked((int)(y == 0 ? piece : PlanNoise.Mix(piece, (uint)(700 + y)))),
                            Compound = yards.Count > 1,
                        });
                    }
                }
            }
            // What the monorail keeps clear where it goes through the block: a strip of dead garden under the line.
            if (block.Strips != null)
            {
                for (int i = 0; i < block.Strips.Count; i++)
                {
                    if (!Convex(block.Strips[i])) continue;
                    patches.Add(new GroundPatch { Poly = block.Strips[i], Use = GroundUse.Garden, Seed = unchecked((int)PlanNoise.Mix(seed, (uint)(0xA00000 + blockIndex * 131 + i))) });
                }
            }
            foreach (PlanLot lot in plan.LotsOf(blockIndex))
            {
                LotPatches(plan, blockIndex, lot, PlanNoise.Mix(seed, unchecked((uint)lot.Id)), patches);
            }
            // Old Guy's land is his: no yard, fence or alley of the city's is laid on it or against it (the block's own paving stays there).
            if (plan.TutorialHouse.Found && plan.TutorialHouse.Block == blockIndex)
            {
                Vec2[] house = plan.TutorialHouse.Corners(TutorialClearMetres);
                patches.RemoveAll(patch => PlanMath.PolygonsIntersect(patch.Poly, house));
            }
            SettleOverlaps(patches);
            _patches = patches;
            foreach (GroundPatch patch in patches)
            {
                Furnish(plan, block, patch);
                // A car park's fence is open across its ways in, and nothing stands in its drives.
                if (patch.Entrances.Count > 0)
                {
                    OpenFences(patch);
                    patch.Pieces.RemoveAll(piece => InADrive(patch, piece.At, Math.Max(piece.HalfX, piece.HalfZ) + 0.5));
                }
                // Nothing of a bigger patch stands in a smaller one laid over it.
                if (patch.Over.Count > 0)
                {
                    patch.Pieces.RemoveAll(piece => InAny(patch.Over, piece.At));
                    patch.Paint.RemoveAll(line => InAny(patch.Over, (line.A + line.B) * 0.5) || InAny(patch.Over, line.A) || InAny(patch.Over, line.B));
                    patch.Fences.RemoveAll(run => InAny(patch.Over, (run.A + run.B) * 0.5));
                }
                // Nothing in a doorway or across an outside stair, whatever put it there.
                patch.Pieces.RemoveAll(piece => KeptClear(piece.At, Math.Max(piece.HalfX, piece.HalfZ) + 0.3));
                patch.Fences.RemoveAll(run =>
                {
                    Vec2 dir = (run.B - run.A).Normalized;
                    for (double t = 0.0; t <= run.Length; t += 0.6)
                    {
                        if (KeptClear(run.A + dir * t, 0.15)) return true;
                    }
                    return false;
                });
            }
            _keepClear = null;
            _patches = null;
            return patches;
        }

        /// <summary>
        /// Where two patches of a block overlap, the smaller is laid and the bigger is drawn round it (<see cref="GroundPatch.Over"/>). Both
        /// were laid, at one height, and flickered against each other: the lane round a block's middle is its whole court, and the lots,
        /// yards and camps inside it lay over it (owner, 2026-12-01, of a camp's floor: "keep glitching into the streets below and its
        /// leaving these weird fragments rapidly spazzing"). The same where one alley crosses another, or ends in a yard.
        /// </summary>
        private static void SettleOverlaps(List<GroundPatch> patches)
        {
            int n = patches.Count;
            var area = new double[n];
            var box = new double[n * 4];
            for (int i = 0; i < n; i++)
            {
                area[i] = Math.Abs(PlanMath.SignedArea(patches[i].Poly));
                Bounds(patches[i].Poly, out box[i * 4], out box[i * 4 + 1], out box[i * 4 + 2], out box[i * 4 + 3]);
            }
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    if (j == i || area[j] > area[i] || (area[j] == area[i] && j > i)) continue;   // only the smaller (the earlier of two alike)
                    if (box[j * 4] >= box[i * 4 + 2] || box[j * 4 + 2] <= box[i * 4] || box[j * 4 + 1] >= box[i * 4 + 3] || box[j * 4 + 3] <= box[i * 4 + 1]) continue;
                    if (Overlap(patches[i].Poly, patches[j].Poly)) patches[i].Over.Add(patches[j].Poly);
                }
            }
        }

        /// <summary>Whether two convex polygons share more than an edge: a corner of one inside the other by a few centimetres, or edges that cross.</summary>
        private static bool Overlap(Vec2[] a, Vec2[] b)
        {
            foreach (Vec2 p in a) if (Inside(b, p, 0.02)) return true;
            foreach (Vec2 p in b) if (Inside(a, p, 0.02)) return true;
            if (Inside(a, PlanMath.Centroid(b), 0.02) || Inside(b, PlanMath.Centroid(a), 0.02)) return true;
            for (int i = 0; i < a.Length; i++)
            {
                for (int k = 0; k < b.Length; k++)
                {
                    if (Crosses(a[i], a[(i + 1) % a.Length], b[k], b[(k + 1) % b.Length])) return true;
                }
            }
            return false;
        }

        /// <summary>Whether two segments cross properly, each one's ends clearly either side of the other.</summary>
        private static bool Crosses(Vec2 p, Vec2 q, Vec2 r, Vec2 s)
        {
            const double Eps = 1e-6;
            double d1 = Vec2.Cross(q - p, r - p), d2 = Vec2.Cross(q - p, s - p), d3 = Vec2.Cross(s - r, p - r), d4 = Vec2.Cross(s - r, q - r);
            return (d1 > Eps && d2 < -Eps || d1 < -Eps && d2 > Eps) && (d3 > Eps && d4 < -Eps || d3 < -Eps && d4 > Eps);
        }

        private static bool InAny(List<Vec2[]> polys, Vec2 p)
        {
            foreach (Vec2[] poly in polys) if (PlanMath.PointInPolygon(p, poly)) return true;
            return false;
        }

        private static GroundUse UseOf(CourtRole role)
        {
            switch (role)
            {
                case CourtRole.Parking: return GroundUse.Parking;
                case CourtRole.Yard: return GroundUse.Yard;
                case CourtRole.Vacant: return GroundUse.Vacant;
                case CourtRole.Lane: return GroundUse.Lane;
                default: return GroundUse.Court;
            }
        }

        private static double Roll(uint h, uint salt) => PlanNoise.Mix(h, salt) / 4294967296.0;

        // ---------------------------------------------------------------- what is kept clear

        /// <summary>Before every building's front door nothing is put down this far either side of its middle, and this far out from the wall, metres.</summary>
        public const double DoorClearHalf = 3.0;
        public const double DoorClearOut = 5.0;

        /// <summary>A door this far over the ground before it has a folded stair: the whole front is kept clear, this far out.</summary>
        public const double HighDoorMetres = 1.0;
        public const double HighDoorClearOut = 8.5;

        [ThreadStatic] private static List<Vec2[]> _keepClear;

        private static readonly ConditionalWeakTable<PlanWorld, Dictionary<int, List<Vec2[]>>> ZoneCache =
            new ConditionalWeakTable<PlanWorld, Dictionary<int, List<Vec2[]>>>();

        /// <summary>A block's <see cref="KeepClearOf"/>, worked out once: each of its buildings asks (WallFixtures).</summary>
        public static List<Vec2[]> KeepClearZones(PlanWorld plan, int blockIndex)
        {
            Dictionary<int, List<Vec2[]>> known = ZoneCache.GetValue(plan, _ => new Dictionary<int, List<Vec2[]>>());
            lock (known)
            {
                if (known.TryGetValue(blockIndex, out List<Vec2[]> have)) return have;
            }
            List<Vec2[]> zones = KeepClearOf(plan, blockIndex);
            lock (known)
            {
                known[blockIndex] = zones;
            }
            return zones;
        }

        /// <summary>
        /// The ground of a block nothing may stand on: before each building's door, and under and before each outside stair (a roof stair's
        /// tower, a footbridge's stair down to the street). A fence along a lot line ran through a stair's tower and a dumpster stood on its
        /// first flight (the first full test run, 2026-11-30: five walks up stairs stopped four metres in).
        /// </summary>
        public static List<Vec2[]> KeepClearOf(PlanWorld plan, int blockIndex)
        {
            var zones = new List<Vec2[]>();
            foreach (PlanLot lot in plan.LotsOf(blockIndex))
            {
                int main = plan.MainBuildingOf(lot.Id);
                if (main < 0) continue;
                BuildingSite site = plan.Buildings[main];
                double front = site.Params.Depth * 0.5;
                // A door well over its ground has a stair folded along the whole front (EntranceStairs): all of that is kept clear.
                bool stair = site.BaseHeight - site.DoorGroundHeight > HighDoorMetres;
                double half = stair ? Math.Max(DoorClearHalf, site.Params.Width * 0.5) : DoorClearHalf, reach = stair ? HighDoorClearOut : DoorClearOut;
                var zone = new Vec2[4];
                double[] xs = { -half, half, half, -half }, zs = { front - 0.3, front - 0.3, front + reach, front + reach };
                for (int i = 0; i < 4; i++)
                {
                    site.LocalToWorld(xs[i], zs[i], out double wx, out double wz);
                    zone[i] = new Vec2(wx, wz);
                }
                if (PlanMath.SignedArea(zone) < 0.0) Array.Reverse(zone);
                zones.Add(zone);
            }
            StairZones(plan, blockIndex, zones);
            return zones;
        }

        /// <summary>The outside stairs of a block's buildings, each as the ground it stands on and the room at its foot (BlockGrounds.Stairs.cs: it needs the bridges, which a bare plan has not).</summary>
        static partial void StairZones(PlanWorld plan, int blockIndex, List<Vec2[]> into);

        /// <summary>Whether a thing <paramref name="reach"/> metres across at a spot would stand on ground that is kept clear.</summary>
        private static bool KeptClear(Vec2 p, double reach)
        {
            if (_keepClear == null) return false;
            foreach (Vec2[] zone in _keepClear)
            {
                if (Inside(zone, p, -reach)) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- alleys

        /// <summary>How often an alley's mouth on a street has a gate across it, and bollards.</summary>
        public const double AlleyGateChance = 0.18;
        public const double AlleyBollardChance = 0.45;

        private static GroundPatch AlleyPatch(BlockAlley alley)
        {
            var patch = new GroundPatch { Poly = alley.Poly(), Use = GroundUse.Alley, Seed = alley.Seed };
            uint h = unchecked((uint)alley.Seed);
            Vec2 dir = alley.Dir, side = dir.Perp * (alley.Width * 0.5);
            double length = alley.Length;
            for (int end = 0; end < 2; end++)
            {
                if (end == 0 ? !alley.OpenA : !alley.OpenB) continue;
                if (length < 9.0) continue;
                Vec2 mouth = end == 0 ? alley.A + dir * 1.2 : alley.B - dir * 1.2;
                double roll = Roll(h, (uint)(10 + end));
                if (roll < AlleyGateChance)
                {
                    FenceKind kind = Roll(h, 12U) < 0.6 ? FenceKind.Bars : FenceKind.Corrugated;
                    patch.Fences.Add(new FenceRun(mouth - side, mouth + side, kind, alley.Width * 0.5, alley.Seed + end));
                }
                else if (roll < AlleyGateChance + AlleyBollardChance)
                {
                    int count = Math.Max(1, (int)(alley.Width / 1.7));
                    for (int k = 0; k < count; k++)
                    {
                        Vec2 at = mouth + dir.Perp * ((k + 0.5) / count - 0.5) * alley.Width;
                        patch.Pieces.Add(new OpenPiece(OpenProp.Bollard, at, dir, 0.0, 0.15, alley.Seed + k));
                    }
                }
            }
            return patch;
        }

        // ---------------------------------------------------------------- the ground round a building in its lot

        private static void LotPatches(PlanWorld plan, int blockIndex, PlanLot lot, uint h, List<GroundPatch> patches)
        {
            if (lot.Use != LotUse.Building || lot.Edges == null || lot.Lot.Length < 3 || !Convex(lot.Lot)) return;
            Vec2 middle = PlanMath.Centroid(lot.Lot);
            var whole = new List<Vec2>(lot.Lot);
            var tags = new List<int>(lot.Lot.Length);
            for (int i = 0; i < lot.Lot.Length; i++) tags.Add(i);

            int main = plan.MainBuildingOf(lot.Id);
            if (main < 0)
            {
                // No building: the whole lot is waste ground, a yard or a small car park.
                double area = PlanMath.SignedArea(whole);
                if (area < 30.0) return;
                double pick = Roll(h, 1U);
                GroundUse use = pick < 0.45 ? GroundUse.Vacant : pick < 0.75 && area >= ParkingYardArea ? GroundUse.Parking : GroundUse.Yard;
                AddLotPatch(plan, blockIndex, lot, whole, tags, use, h, patches);
                return;
            }

            BuildingSite site = plan.Buildings[main];
            if (site.IsOpenGround || site.IsParkingGarage || site.IsMall || site.IsMallAnchor) return;
            site.LocalToWorld(0.0, 0.0, out double cx, out double cz);
            site.LocalToWorld(1.0, 0.0, out double ax, out double az);
            site.LocalToWorld(0.0, 1.0, out double bx, out double bz);
            var c = new Vec2(cx, cz);
            Vec2 fx = new Vec2(ax - cx, az - cz), fz = new Vec2(bx - cx, bz - cz);   // the building's own right, and out of its front
            double halfW = site.Params.Width * 0.5, halfD = site.Params.Depth * 0.5;

            // Behind it: the lot past its back wall.
            var back = new List<Vec2>(whole);
            var backTags = new List<int>(tags);
            Clip(back, backTags, c - fz * halfD, -fz);
            Consider(plan, blockIndex, lot, site, back, backTags, Reach(back, c, -fz) - halfD, true, PlanNoise.Mix(h, 2U), patches);

            // Down each side: the lot beside it, from the street to the line of its back wall.
            foreach (double way in new[] { -1.0, 1.0 })
            {
                var beside = new List<Vec2>(whole);
                var besideTags = new List<int>(tags);
                Clip(beside, besideTags, c - fz * halfD, fz);
                Clip(beside, besideTags, c + fx * (way * halfW), fx * way);
                Consider(plan, blockIndex, lot, site, beside, besideTags, Reach(beside, c, fx * way) - halfW, false, PlanNoise.Mix(h, way < 0.0 ? 3U : 4U), patches);
            }
        }

        private static double Reach(List<Vec2> poly, Vec2 from, Vec2 way)
        {
            double reach = double.MinValue;
            foreach (Vec2 p in poly) reach = Math.Max(reach, Vec2.Dot(p - from, way));
            return reach;
        }

        private static void Consider(PlanWorld plan, int blockIndex, PlanLot lot, BuildingSite site, List<Vec2> poly, List<int> tags, double reach, bool back,
            uint h, List<GroundPatch> patches)
        {
            if (poly.Count < 3 || reach < LeastReach) return;
            double area = PlanMath.SignedArea(poly);
            if (area < 8.0) return;
            GroundUse use = reach < (back ? BackYardFrom : SideYardFrom) ? GroundUse.Passage : YardUse(site.Zone, Roll(h, 1U), area, reach);
            AddLotPatch(plan, blockIndex, lot, poly, tags, use, h, patches);
        }

        /// <summary>A yard's use by its district: gardens where people live, car parks and service yards where they work, sheds' yards in industry.</summary>
        public static GroundUse YardUse(ZoneKind zone, double roll, double area, double width)
        {
            double parking, service, garden;
            switch (zone)
            {
                case ZoneKind.Residential:
                case ZoneKind.OldTown:
                    parking = 0.25;
                    service = 0.22;
                    garden = 0.38;
                    break;
                case ZoneKind.Industrial:
                    parking = 0.25;
                    service = 0.55;
                    garden = 0.0;
                    break;
                default:
                    parking = 0.40;
                    service = 0.38;
                    garden = 0.10;
                    break;
            }
            GroundUse use = roll < parking ? GroundUse.Parking : roll < parking + service ? GroundUse.Yard : roll < parking + service + garden ? GroundUse.Garden : GroundUse.Vacant;
            if (use == GroundUse.Parking && (area < ParkingYardArea || width < ParkingYardWidth)) use = GroundUse.Yard;
            return use;
        }

        private static void AddLotPatch(PlanWorld plan, int blockIndex, PlanLot lot, List<Vec2> poly, List<int> tags, GroundUse use, uint h, List<GroundPatch> patches)
        {
            var patch = new GroundPatch { Poly = poly.ToArray(), Use = use, Seed = unchecked((int)h), Lot = lot.Id };
            patches.Add(patch);
            FenceKind kind = FenceFor(lot, h);
            bool yard = use != GroundUse.Passage;
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                if (tags[i] < 0) continue;   // the cut along its own building's wall, or between two of its own patches
                Vec2 a = poly[i], b = poly[(i + 1) % n];
                double length = (b - a).Length;
                if (length < 1.8) continue;
                Vec2 dir = (b - a) / length, outward = new Vec2(dir.Y, -dir.X);
                double roll = Roll(h, (uint)(20 + i));
                double gate = -1.0;
                switch (lot.Edges[tags[i]])
                {
                    case LotEdge.Party:
                        if (!OwnsLine(plan, blockIndex, lot, (a + b) * 0.5 + outward * 0.8)) continue;
                        break;
                    case LotEdge.Street:
                        if (roll > (yard ? 0.75 : 0.3) || length < FenceRun.GateWidth + 1.0) continue;
                        gate = GateSpot(length, Roll(h, (uint)(40 + i)));
                        break;
                    default:
                        if (!yard || roll > 0.6 || length < FenceRun.GateWidth + 1.0) continue;
                        gate = GateSpot(length, Roll(h, (uint)(40 + i)));
                        break;
                }
                AddFence(plan, patch, a - outward * FenceInset, b - outward * FenceInset, outward, kind, gate, unchecked((int)PlanNoise.Mix(h, (uint)(60 + i))));
            }
        }

        private static double GateSpot(double length, double roll)
        {
            double margin = FenceRun.GateWidth * 0.5 + 0.4;
            return margin + (length - margin * 2.0) * roll;
        }

        /// <summary>The fence a lot puts up: timber, concrete or bars where people live, bars or concrete in the business districts, sheet metal or bars in industry.</summary>
        private static FenceKind FenceFor(PlanLot lot, uint h)
        {
            double roll = Roll(h, 7U);
            if (lot.Population < 0.3) return roll < 0.6 ? FenceKind.Corrugated : FenceKind.Bars;
            if (lot.StreetWall) return roll < 0.5 ? FenceKind.Bars : roll < 0.8 ? FenceKind.Concrete : FenceKind.Corrugated;
            return roll < 0.35 ? FenceKind.Planks : roll < 0.65 ? FenceKind.Concrete : roll < 0.85 ? FenceKind.Bars : FenceKind.Corrugated;
        }

        /// <summary>Whether a lot puts up the fence on a line it shares: the lot across it (at <paramref name="across"/>) has a higher number, or there is none.</summary>
        private static bool OwnsLine(PlanWorld plan, int blockIndex, PlanLot lot, Vec2 across)
        {
            foreach (PlanLot other in plan.LotsOf(blockIndex))
            {
                if (other.Id != lot.Id && other.Use == LotUse.Building && PlanMath.PointInPolygon(across, other.Lot))
                {
                    return other.Id > lot.Id;
                }
            }
            return true;
        }

        /// <summary>
        /// A fence from a to b, in runs: left out wherever a building stands on the line's far side (<paramref name="outward"/>) or on the
        /// line itself, whose wall is the boundary there.
        /// </summary>
        private static void AddFence(PlanWorld plan, GroundPatch patch, Vec2 a, Vec2 b, Vec2 outward, FenceKind kind, double gateAt, int seed)
        {
            double length = (b - a).Length;
            int steps = Math.Max(1, (int)Math.Ceiling(length / 0.5));
            Vec2 dir = (b - a) / length;
            double from = -1.0;
            for (int i = 0; i <= steps; i++)
            {
                double t0 = length * i / steps;
                bool open = i < steps;
                if (open)
                {
                    Vec2 mid = a + dir * (length * (i + 0.5) / steps), end = a + dir * (length * (i + 1.0) / steps), start = a + dir * t0;
                    open = !KeptClear(mid, 0.3) && !KeptClear(start, 0.3) && !KeptClear(end, 0.3)
                        && plan.BuildingAt(mid.X + outward.X * WallNear, mid.Y + outward.Y * WallNear) < 0 && plan.BuildingAt(mid.X, mid.Y, 0.15) < 0
                        && plan.BuildingAt(start.X, start.Y, 0.15) < 0 && plan.BuildingAt(end.X, end.Y, 0.15) < 0;
                }
                if (open && from < 0.0) from = t0;
                if (!open && from >= 0.0)
                {
                    if (t0 - from >= 1.4)
                    {
                        double gate = gateAt >= from + FenceRun.GateWidth * 0.5 && gateAt <= t0 - FenceRun.GateWidth * 0.5 ? gateAt - from : -1.0;
                        patch.Fences.Add(new FenceRun(a + dir * from, a + dir * t0, kind, gate, seed));
                    }
                    from = -1.0;
                }
            }
        }

        // ---------------------------------------------------------------- what stands on a patch

        private static void Furnish(PlanWorld plan, PlanBlock block, GroundPatch patch)
        {
            uint h = unchecked((uint)patch.Seed);
            Vec2[] poly = patch.Poly;
            int longest = Longest(poly);
            switch (patch.Use)
            {
                case GroundUse.Alley:
                case GroundUse.Passage:
                case GroundUse.Lane:
                    AlongEdges(plan, patch, h, 6.0, 9.0, 9.0, true);
                    break;
                case GroundUse.Yard:
                    AlongEdges(plan, patch, h, 3.0, 7.0, 8.0, false);
                    break;
                case GroundUse.Garden:
                    Scatter(plan, patch, h, 7.5, 2.2, 0.4, 5, (at, k) => new OpenPiece(OpenProp.DeadTree, at, new Vec2(1.0, 0.0), 0.0, 0.35, patch.Seed + k));
                    SeatOn(plan, patch, longest, 0.5);
                    break;
                case GroundUse.Vacant:
                    Scatter(plan, patch, h, 9.0, 2.5, 0.35, 3,
                        (at, k) => new OpenPiece(OpenProp.Rubble, at, new Vec2(1.0, 0.0), 0.0, 1.2, patch.Seed + k, blocks: true, extra: 1.0 + Roll(h, (uint)(300 + k))));
                    break;
                case GroundUse.Court:
                    FurnishCourt(plan, patch, h);   // BlockGrounds.Furnishing.cs
                    break;
                case GroundUse.Underpass:
                    FurnishUnderpass(plan, block, patch, h);
                    break;
                case GroundUse.Parking:
                    // (A court's car park is a lot of its own: BuildParkingLot paints it.) One with no way a car can come in is a yard.
                    if (patch.Lot >= 0 && !LayOutCarPark(plan, block, patch, h))
                    {
                        patch.Use = GroundUse.Yard;
                        AlongEdges(plan, patch, h, 3.0, 7.0, 8.0, false);
                    }
                    break;
            }
        }

        /// <summary>
        /// Things against a patch's edges: every so far along each long edge one thing, a metre in from it. In an alley it is a dumpster, a bin,
        /// crates or pallets by the room there is; in a yard the same, closer together.
        /// </summary>
        private static void AlongEdges(PlanWorld plan, GroundPatch patch, uint h, double first, double step, double jitter, bool oneSide)
        {
            Vec2[] poly = patch.Poly;
            int n = poly.Length;
            int count = 0;
            for (int i = 0; i < n; i++)
            {
                Vec2 a = poly[i], b = poly[(i + 1) % n];
                double length = (b - a).Length;
                if (length < first + 3.0) continue;
                if (oneSide && Roll(h, (uint)(100 + i)) < 0.5) continue;
                Vec2 dir = (b - a) / length, inward = dir.Perp;
                for (double t = first + jitter * Roll(h, (uint)(110 + i)); t < length - 2.5; t += step + jitter * Roll(h, (uint)(120 + i * 37 + count)))
                {
                    double pick = Roll(h, (uint)(130 + i * 37 + count));
                    count++;
                    OpenProp kind = pick < 0.34 ? OpenProp.Dumpster : pick < 0.58 ? OpenProp.Bin : pick < 0.82 ? OpenProp.Crates : OpenProp.Pallets;
                    double halfX = kind == OpenProp.Dumpster ? 1.0 : kind == OpenProp.Bin ? 0.0 : 0.7;
                    double halfZ = kind == OpenProp.Dumpster ? 0.65 : kind == OpenProp.Bin ? 0.4 : 0.7;
                    Vec2 at = a + dir * t + inward * (halfZ + 0.25);
                    // Room to walk past it: the patch must be wide enough there, and nothing of a building in the way.
                    if (!Inside(poly, at + inward * (halfZ + 1.3), 0.0) || !Inside(poly, at, 0.2) || plan.BuildingAt(at.X, at.Y, halfZ + 0.2) >= 0) continue;
                    // ... and none in another (two rows meet at a corner): boxes in one another, their tops at one height, flickered.
                    double reach = Math.Max(halfX, halfZ);
                    if (patch.Pieces.Exists(other => (other.At - at).Length < Math.Max(other.HalfX, other.HalfZ) + reach + 0.2)) continue;
                    patch.Pieces.Add(new OpenPiece(kind, at, dir, halfX, halfZ, patch.Seed + count));
                }
            }
        }

        /// <summary>Things on a grid over a patch's middle, each kept by a roll, <paramref name="most"/> at the most.</summary>
        private static void Scatter(PlanWorld plan, GroundPatch patch, uint h, double spacing, double margin, double keep, int most, Func<Vec2, int, OpenPiece> make)
        {
            Bounds(patch.Poly, out double x0, out double z0, out double x1, out double z1);
            int made = 0, k = 0;
            for (double x = x0 + margin; x < x1 && made < most; x += spacing)
            {
                for (double z = z0 + margin; z < z1 && made < most; z += spacing)
                {
                    k++;
                    var at = new Vec2(x + (Roll(h, (uint)(200 + k)) - 0.5) * spacing * 0.6, z + (Roll(h, (uint)(260 + k)) - 0.5) * spacing * 0.6);
                    if (Roll(h, (uint)(230 + k)) > keep) continue;
                    if (TryPlace(plan, patch, make(at, k), margin)) made++;
                }
            }
        }

        /// <summary>A bench against an edge, facing in.</summary>
        private static void SeatOn(PlanWorld plan, GroundPatch patch, int edge, double along)
        {
            Vec2[] poly = patch.Poly;
            Vec2 a = poly[edge], b = poly[(edge + 1) % poly.Length];
            double length = (b - a).Length;
            if (length < 5.0) return;
            Vec2 dir = (b - a) / length, inward = dir.Perp;
            Vec2 at = a + dir * (length * along) + inward * 1.1;
            if (!Inside(poly, at, 0.6) || plan.BuildingAt(at.X, at.Y, 0.8) >= 0) return;
            patch.Pieces.Add(new OpenPiece(OpenProp.Bench, at, dir, 0.9, 0.35, patch.Seed + edge));
        }

        /// <summary>A yard's bays: lines out from its longest edge, and from the edge facing that one across the yard.</summary>
        // ---------------------------------------------------------------- polygons

        /// <summary>Clips a polygon to the side of the line through <paramref name="a"/> its normal <paramref name="n"/> points to, each edge keeping its tag; the cut's own edge is tagged -1.</summary>
        private static void Clip(List<Vec2> poly, List<int> tags, Vec2 a, Vec2 n)
        {
            int count = poly.Count;
            var outPoly = new List<Vec2>(count + 2);
            var outTags = new List<int>(count + 2);
            for (int i = 0; i < count; i++)
            {
                Vec2 p = poly[i], q = poly[(i + 1) % count];
                double hp = Vec2.Dot(p - a, n), hq = Vec2.Dot(q - a, n);
                bool pIn = hp >= 0.0, qIn = hq >= 0.0;
                if (pIn)
                {
                    outPoly.Add(p);
                    outTags.Add(tags[i]);
                }
                if (pIn == qIn) continue;
                outPoly.Add(p + (q - p) * (hp / (hp - hq)));
                outTags.Add(pIn ? -1 : tags[i]);
            }
            poly.Clear();
            poly.AddRange(outPoly);
            tags.Clear();
            tags.AddRange(outTags);
        }

        /// <summary>Whether a point is inside a convex counter-clockwise polygon by at least <paramref name="margin"/>.</summary>
        public static bool Inside(Vec2[] poly, Vec2 p, double margin)
        {
            for (int i = 0; i < poly.Length; i++)
            {
                Vec2 a = poly[i], e = poly[(i + 1) % poly.Length] - a;
                double length = e.Length;
                if (length < 1e-9) continue;
                if (Vec2.Cross(e, p - a) / length < margin) return false;
            }
            return true;
        }

        private static bool Convex(Vec2[] poly)
        {
            int n = poly.Length;
            if (n < 3 || PlanMath.SignedArea(poly) <= 0.0) return false;
            for (int i = 0; i < n; i++)
            {
                if (Vec2.Cross(poly[(i + 1) % n] - poly[i], poly[(i + 2) % n] - poly[(i + 1) % n]) < -1e-6) return false;
            }
            return true;
        }

        private static void Bounds(Vec2[] poly, out double x0, out double z0, out double x1, out double z1)
        {
            x0 = z0 = double.MaxValue;
            x1 = z1 = double.MinValue;
            foreach (Vec2 p in poly)
            {
                x0 = Math.Min(x0, p.X);
                z0 = Math.Min(z0, p.Y);
                x1 = Math.Max(x1, p.X);
                z1 = Math.Max(z1, p.Y);
            }
        }
    }
}
