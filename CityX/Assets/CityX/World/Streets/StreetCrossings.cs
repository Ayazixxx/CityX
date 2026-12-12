using System;
using System.Collections.Generic;
using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>A number from 0 to 1 for a pair of whole numbers and a salt: the same on every machine, for the streets' small choices.</summary>
    public static class LatticeHash
    {
        public static float Of(int x, int z, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393) + (uint)(z * 668265263) + (uint)(salt * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFu) / 65536.0f;
            }
        }
    }

    /// <summary>One painted crossing as somebody on foot uses it: where it is stepped off and reached, what governs it, and the pavement on its far side.</summary>
    public struct StreetCrossing
    {
        /// <summary>On the near pavement, and on the far one, a step behind each kerb.</summary>
        public Vec2 From, To;

        public RoadNode Node;

        /// <summary>The junction whose lights or signs it is at, and which of its legs it crosses; null where nothing governs it.</summary>
        public TrafficJunction Junction;

        public int Leg;

        /// <summary>The block on the far side, and which of its sides runs along the street crossed.</summary>
        public int ToBlock, ToSide;

        public bool HasLights => Junction != null && Junction.Signalled(Leg);

        /// <summary>
        /// Whether a walker may step off now: at lights only on the white walking figure; while they flash late at night, or where there are none, whenever
        /// the way has been looked at.
        /// </summary>
        public bool MayStepOff(double clock, bool flashingLate) =>
            !HasLights || (flashingLate && Junction.Timing.NightFlash) || Junction.Timing.PedestrianAt(Junction.Major[Leg], clock) == WalkLamp.Walk;
    }

    /// <summary>
    /// WHERE PEOPLE WALK (docs/HOBO.md, "Down the street"): the middle of each block's pavement, side by side round the block, and the painted crossings
    /// from one block to the next. A pure function of the plan: the pavements are PlanBlock's own kerb and lot lines, the crossings the zebras
    /// CitySurfaceBuilder paints (<see cref="HasZebra"/> decides them for both).
    /// </summary>
    public static class StreetCrossings
    {
        /// <summary>The zebra's near and far edge from the junction's plate, along the road, metres.</summary>
        public const double ZebraFrom = 0.6, ZebraTo = 3.9;

        /// <summary>A walker waits and arrives this far behind the kerb, metres.</summary>
        public const double BehindKerb = 1.1;

        private const int ZebraSalt = 41;
        private const float ZebraShare = 0.7f;

        /// <summary>
        /// Whether a road's end (0: at its A, 1: at its B) has a zebra painted across it. At lights, always. Where the side street stops for a main street,
        /// never across the main street (nothing there stops for a walker). Elsewhere at most of the corners, as before there were signs.
        /// </summary>
        public static bool HasZebra(PlanWorld plan, EdgeGeometry g, int end)
        {
            double trim = end == 0 ? g.TrimA : g.TrimB;
            if (trim < 1.0 || g.Length - trim - ZebraTo < 0.5)
            {
                return false;
            }
            if (plan.Traffic.TryApproach(g.Edge, end == 0, out TrafficJunction junction, out int leg))
            {
                if (junction.Signalled(leg))
                {
                    return true;
                }
                if (junction.Control == JunctionControl.StopMinor && !junction.Stops(leg))
                {
                    return false;
                }
            }
            return LatticeHash.Of(g.Edge.Id, end, ZebraSalt) <= ZebraShare;
        }

        /// <summary>The walking line's corner <paramref name="corner"/> of a block: <paramref name="share"/> of the way from the kerb to the lots.</summary>
        public static Vec2 PavementCorner(PlanBlock block, int corner, double share) =>
            block.Inner[corner] + (block.Outer[corner] - block.Inner[corner]) * share;

        /// <summary>Whether a block has a pavement to walk along its side <paramref name="side"/>.</summary>
        public static bool Walkable(PlanBlock block, int side) => Sidewalks.TryAlong(block, side, out _, out _);

        private static bool HasPavements(PlanBlock block) =>
            block.Inner != null && block.Outer != null && block.Inner.Count == block.Outer.Count && block.Inner.Count == block.Poly.Count;

        /// <summary>The pavement nearest to a point, within <paramref name="within"/> metres: the block, its side, and the nearest point of the walking line there.</summary>
        public static bool TryNearestPavement(PlanWorld plan, Vec2 p, double within, double share, out int block, out int side, out Vec2 at)
        {
            block = side = -1;
            at = p;
            double best = within;
            int reach = (int)Math.Ceiling(within / PlanWorld.ChunkSize);
            int cx = PlanWorld.ChunkOf(p.X), cy = PlanWorld.ChunkOf(p.Y);
            var seen = new HashSet<int>();
            for (int dx = -reach; dx <= reach; dx++)
            {
                for (int dy = -reach; dy <= reach; dy++)
                {
                    foreach (int b in plan.BlocksIn(cx + dx, cy + dy))
                    {
                        PlanBlock candidate = plan.Data.Blocks[b];
                        if (!seen.Add(b) || !HasPavements(candidate))
                        {
                            continue;
                        }
                        for (int s = 0; s < candidate.Inner.Count; s++)
                        {
                            Vec2 from = PavementCorner(candidate, s, share), to = PavementCorner(candidate, (s + 1) % candidate.Inner.Count, share);
                            Vec2 nearest = NearestOn(from, to, p);
                            double away = (nearest - p).Length;
                            if (away < best && Walkable(candidate, s))
                            {
                                best = away;
                                block = b;
                                side = s;
                                at = nearest;
                            }
                        }
                    }
                }
            }
            return block >= 0;
        }

        /// <summary>How far in from the kerb on a road's tarmac a point is, metres (below 0: off every road). Junctions' plates are not counted.</summary>
        public static double OntoARoad(PlanWorld plan, Vec2 p)
        {
            double deepest = double.MinValue;
            foreach (int id in plan.EdgesIn(PlanWorld.ChunkOf(p.X), PlanWorld.ChunkOf(p.Y)))
            {
                EdgeGeometry g = plan.Geometry.Edges[id];
                if (g == null || PedestrianStreets.Is(plan, g.Edge) || StepStreets.Is(plan, g.Edge))
                {
                    continue;
                }
                double along = Vec2.Dot(p - g.A, g.Dir);
                if (along > g.TrimA && along < g.Length - g.TrimB)
                {
                    deepest = Math.Max(deepest, g.HalfWidth - Math.Abs(Vec2.Dot(p - g.A, g.Dir.Perp)));
                }
            }
            return deepest;
        }

        /// <summary>The point of the stretch from a to b nearest to p.</summary>
        public static Vec2 NearestOn(Vec2 a, Vec2 b, Vec2 p)
        {
            Vec2 along = b - a;
            double squared = Vec2.Dot(along, along);
            double t = squared > 1e-9 ? Math.Max(0.0, Math.Min(1.0, Vec2.Dot(p - a, along) / squared)) : 0.0;
            return a + along * t;
        }

        /// <summary>The crossings that start at corner <paramref name="corner"/> of a block: over each of the two streets that meet there, where a zebra is painted.</summary>
        public static void At(PlanWorld plan, int blockIndex, int corner, List<StreetCrossing> into)
        {
            into.Clear();
            PlanBlock block = plan.Data.Blocks[blockIndex];
            int n = block.Poly.Count;
            AddOver(plan, blockIndex, (corner + n - 1) % n, block.Poly[corner], into);
            AddOver(plan, blockIndex, corner, block.Poly[corner], into);
        }

        private static void AddOver(PlanWorld plan, int blockIndex, int side, Vec2 nodeAt, List<StreetCrossing> into)
        {
            PlanBlock block = plan.Data.Blocks[blockIndex];
            int next = (side + 1) % block.Poly.Count;
            RoadEdge edge = plan.EdgeBetween(block.Poly[side], block.Poly[next]);
            EdgeGeometry g = edge != null ? plan.Geometry.Edges[edge.Id] : null;
            if (g == null || edge.Bridge || PedestrianStreets.Is(plan, edge) || StepStreets.Is(plan, edge))
            {
                return;
            }
            int end = (edge.A.P - nodeAt).Length <= (edge.B.P - nodeAt).Length ? 0 : 1;
            if (!HasZebra(plan, g, end))
            {
                return;
            }
            Vec2 away = end == 0 ? g.Dir : g.Dir * -1.0;
            Vec2 middle = (end == 0 ? g.A : g.B) + away * ((end == 0 ? g.TrimA : g.TrimB) + (ZebraFrom + ZebraTo) * 0.5);
            // The near end is the one on this block's side of the road.
            Vec2 kerbMiddle = (block.Inner[side] + block.Inner[next]) * 0.5;
            Vec2 toFar = away.Perp * (Vec2.Dot(kerbMiddle - middle, away.Perp) > 0.0 ? -(g.HalfWidth + BehindKerb) : g.HalfWidth + BehindKerb);
            if (OntoARoad(plan, middle - toFar) > 0.1 || OntoARoad(plan, middle + toFar) > 0.1)
            {
                return;   // at a sharp corner its end is on the next street: he would wait for the lights in the road
            }
            foreach (int other in plan.BlocksBeside(edge))
            {
                PlanBlock far = plan.Data.Blocks[other];
                if (other == blockIndex || !HasPavements(far))
                {
                    continue;
                }
                for (int s = 0; s < far.Poly.Count; s++)
                {
                    if (plan.EdgeBetween(far.Poly[s], far.Poly[(s + 1) % far.Poly.Count]) != edge || !Walkable(far, s))
                    {
                        continue;
                    }
                    bool governed = plan.Traffic.TryApproach(edge, end == 0, out TrafficJunction junction, out int leg);
                    into.Add(new StreetCrossing
                    {
                        From = middle - toFar,
                        To = middle + toFar,
                        Node = end == 0 ? edge.A : edge.B,
                        Junction = governed ? junction : null,
                        Leg = leg,
                        ToBlock = other,
                        ToSide = s,
                    });
                    return;
                }
            }
        }
    }
}
