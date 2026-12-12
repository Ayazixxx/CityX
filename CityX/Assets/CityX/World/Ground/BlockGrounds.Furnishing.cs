using System;
using System.Collections.Generic;
using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>
    /// What stands on a paved court and on the land beside an expressway (BlockGrounds; owner, 2026-11-30: "we need much more variation
    /// all around"). A court is one of four kinds by its dice, so no two courts in a street are alike: a GROVE of dead trees in planters, a
    /// MARKET of shuttered kiosks with tables under umbrellas, a SEATING court of blocks round a dry fountain under sails, or a PLAY court
    /// with a chessboard, cube seats and bicycle racks. The land an expressway keeps clear of buildings is a car park under the deck, a
    /// CAMP of tents round burn barrels, a storage yard or waste ground, fenced off from its street more often than not; nothing stands
    /// where the deck is too low to walk under, or against a pier.
    /// </summary>
    public static partial class BlockGrounds
    {
        public enum CourtKind
        {
            Grove,
            Market,
            Seating,
            Play,
        }

        public enum UnderpassKind
        {
            Parking,
            Camp,
            Storage,
            Waste,
        }

        /// <summary>A body walks under a deck this far over the ground; under a lower one nothing is put down, metres.</summary>
        public const double DeckHeadroom = 3.6;

        /// <summary>Nothing stands within this of a pier's column, metres.</summary>
        public const double PierClearMetres = 2.6;

        public static CourtKind CourtKindOf(GroundPatch patch) => (CourtKind)(int)(PlanNoise.Mix(unchecked((uint)patch.Seed), 0x636F7572U) % 4U);   // "cour"

        public static UnderpassKind UnderpassKindOf(GroundPatch patch)
        {
            if (patch.ForcedKind >= 0) return (UnderpassKind)patch.ForcedKind;
            double pick = Roll(unchecked((uint)patch.Seed), 500U);
            return pick < 0.40 ? UnderpassKind.Parking : pick < 0.65 ? UnderpassKind.Camp : pick < 0.85 ? UnderpassKind.Storage : UnderpassKind.Waste;
        }

        /// <summary>
        /// Puts a thing on a patch if it is wholly on it by <paramref name="margin"/>, clear of every building, and a body's width clear of
        /// what stands there already.
        /// </summary>
        private static bool TryPlace(PlanWorld plan, GroundPatch patch, OpenPiece piece, double margin)
        {
            double reach = Math.Max(piece.HalfX, piece.HalfZ);
            if (!Inside(patch.Poly, piece.At, margin + reach) || plan.BuildingAt(piece.At.X, piece.At.Y, reach + 0.3) >= 0) return false;
            foreach (OpenPiece other in patch.Pieces)
            {
                if (!other.Blocks && !piece.Blocks) continue;
                double apart = Math.Max(other.HalfX, other.HalfZ) + reach + 0.9;
                if ((other.At - piece.At).SqrLength < apart * apart) return false;
            }
            patch.Pieces.Add(piece);
            return true;
        }

        /// <summary>Things in a row along an edge, <paramref name="inset"/> in from it, every <paramref name="step"/> metres, facing in.</summary>
        private static void EdgeRow(PlanWorld plan, GroundPatch patch, int edge, double first, double step, double inset, Func<Vec2, Vec2, int, OpenPiece> make)
        {
            Vec2[] poly = patch.Poly;
            Vec2 a = poly[edge], b = poly[(edge + 1) % poly.Length];
            double length = (b - a).Length;
            if (length < first * 2.0) return;
            Vec2 dir = (b - a) / length, inward = dir.Perp;
            int k = 0;
            for (double t = first; t < length - first + 1e-6; t += step)
            {
                TryPlace(plan, patch, make(a + dir * t + inward * inset, dir, edge * 31 + k++), 0.0);
            }
        }

        private static int Longest(Vec2[] poly)
        {
            int longest = 0;
            for (int i = 1; i < poly.Length; i++)
            {
                if ((poly[(i + 1) % poly.Length] - poly[i]).SqrLength > (poly[(longest + 1) % poly.Length] - poly[longest]).SqrLength) longest = i;
            }
            return longest;
        }

        private static void FurnishCourt(PlanWorld plan, GroundPatch patch, uint h)
        {
            Vec2[] poly = patch.Poly;
            int n = poly.Length, longest = Longest(poly);
            Vec2 middle = PlanMath.Centroid(poly);
            Vec2 along = (poly[(longest + 1) % n] - poly[longest]).Normalized;
            switch (CourtKindOf(patch))
            {
                case CourtKind.Market:
                    EdgeRow(plan, patch, longest, 3.5, 7.5, 2.4, (at, dir, k) => new OpenPiece(OpenProp.Kiosk, at, dir, 1.6, 1.2, patch.Seed + k));
                    Scatter(plan, patch, h, 6.5, 2.0, 0.6, 10,
                        (at, k) => new OpenPiece(OpenProp.UmbrellaTable, at, along, 1.1, 1.1, patch.Seed + k, fallen: Roll(h, (uint)(400 + k)) < 0.3));
                    break;
                case CourtKind.Seating:
                    TryPlace(plan, patch, new OpenPiece(OpenProp.Fountain, middle, along, 2.4, 2.4, patch.Seed, fallen: Roll(h, 401U) < 0.5, extra: 2.4), 1.5);
                    Scatter(plan, patch, h, 5.0, 1.5, 0.55, 14,
                        (at, k) => new OpenPiece(OpenProp.SeatBlock, at, k % 2 == 0 ? along : along.Perp, 0.6, 0.3, patch.Seed + k));
                    Scatter(plan, patch, PlanNoise.Mix(h, 3U), 13.0, 2.0, 0.6, 4,
                        (at, k) => new OpenPiece(OpenProp.ShadeSail, at, along, 2.6, 2.6, patch.Seed + 50 + k, fallen: Roll(h, (uint)(420 + k)) < 0.2, blocks: false));
                    break;
                case CourtKind.Play:
                    if (TryPlace(plan, patch, new OpenPiece(OpenProp.Chessboard, middle, along, 2.4, 2.4, patch.Seed, blocks: false), 1.0))
                    {
                        for (int k = 0; k < 4; k++)
                        {
                            Vec2 square = middle + along * ((Roll(h, (uint)(430 + k)) - 0.5) * 4.2) + along.Perp * ((Roll(h, (uint)(440 + k)) - 0.5) * 4.2);
                            patch.Pieces.Add(new OpenPiece(OpenProp.ChessPiece, square, along, 0.18, 0.18, patch.Seed + k, fallen: Roll(h, (uint)(450 + k)) < 0.4, blocks: false));
                        }
                    }
                    Scatter(plan, patch, h, 6.0, 1.5, 0.5, 9, (at, k) => new OpenPiece(OpenProp.CubeSeat, at, along, 0.25, 0.25, patch.Seed + k));
                    EdgeRow(plan, patch, longest, 4.0, 9.0, 1.2, (at, dir, k) => new OpenPiece(OpenProp.BikeRack, at, dir, 1.0, 0.3, patch.Seed + k));
                    break;
                default:
                    Scatter(plan, patch, h, 11.0, 2.5, 0.55, 12, (at, k) => new OpenPiece(OpenProp.TreePlanter, at, along, 0.0, 0.9, patch.Seed + k));
                    break;
            }
            // Every court: a bench on each long side that has room left, and a bin.
            for (int i = 0; i < n; i++)
            {
                if ((poly[(i + 1) % n] - poly[i]).Length >= 14.0) SeatOn(plan, patch, i, 0.25 + 0.5 * Roll(h, (uint)(320 + i)));
            }
            EdgeRow(plan, patch, (longest + 1) % n, 2.5, 30.0, 0.8, (at, dir, k) => new OpenPiece(OpenProp.Bin, at, dir, 0.0, 0.4, patch.Seed + k));
        }

        /// <summary>A piece of the land by an expressway bigger than this is several yards with lanes between them, square metres.</summary>
        public const double BigLeftover = 1400.0;

        /// <summary>A yard's side at the most (by its piece's dice, this and up to ten metres more), the lane between two yards, and the smallest piece that is still a yard.</summary>
        public const double CompoundSide = 30.0, CompoundLane = 5.0, SmallestCompound = 140.0;

        /// <summary>
        /// A big piece of the land an expressway keeps clear, as the yards it is let out in: a grid along its longest side, lanes of the
        /// block's own paving between the yards, each yard a patch with a use, a fence and things of its own. One piece beside an
        /// interchange's loop was 12,600 m2 of bare slabs with 43 things round its rim (seed 88522927): the emptiest ground in the city.
        /// A piece no bigger than <see cref="BigLeftover"/> is one yard, itself.
        /// </summary>
        public static List<Vec2[]> Compounds(Vec2[] poly, uint h)
        {
            var yards = new List<Vec2[]>();
            if (PlanMath.SignedArea(poly) <= BigLeftover)
            {
                yards.Add(poly);
                return yards;
            }
            int longest = Longest(poly);
            Vec2 origin = poly[longest], u = (poly[(longest + 1) % poly.Length] - origin).Normalized, v = u.Perp;
            if (Vec2.Dot(PlanMath.Centroid(poly) - origin, v) < 0.0) v = v * -1.0;
            double u0 = double.MaxValue, u1 = double.MinValue, v0 = double.MaxValue, v1 = double.MinValue;
            foreach (Vec2 p in poly)
            {
                double a = Vec2.Dot(p - origin, u), b = Vec2.Dot(p - origin, v);
                u0 = Math.Min(u0, a);
                u1 = Math.Max(u1, a);
                v0 = Math.Min(v0, b);
                v1 = Math.Max(v1, b);
            }
            double most = CompoundSide + 10.0 * Roll(h, 601U);
            int nu = Math.Max(1, (int)Math.Ceiling((u1 - u0 + CompoundLane) / (most + CompoundLane)));
            int nv = Math.Max(1, (int)Math.Ceiling((v1 - v0 + CompoundLane) / (most + CompoundLane)));
            double cu = (u1 - u0 - (nu - 1) * CompoundLane) / nu, cv = (v1 - v0 - (nv - 1) * CompoundLane) / nv;
            var tags = new List<int>();
            for (int j = 0; j < nv; j++)
            {
                for (int i = 0; i < nu; i++)
                {
                    double a0 = u0 + i * (cu + CompoundLane), b0 = v0 + j * (cv + CompoundLane);
                    var cell = new List<Vec2>(poly);
                    tags.Clear();
                    for (int k = 0; k < cell.Count; k++) tags.Add(0);
                    Clip(cell, tags, origin + u * a0, u);
                    Clip(cell, tags, origin + u * (a0 + cu), u * -1.0);
                    Clip(cell, tags, origin + v * b0, v);
                    Clip(cell, tags, origin + v * (b0 + cv), v * -1.0);
                    if (cell.Count >= 3 && PlanMath.SignedArea(cell) >= SmallestCompound)
                    {
                        yards.Add(cell.ToArray());
                    }
                }
            }
            if (yards.Count == 0) yards.Add(poly);
            return yards;
        }

        private static void FurnishUnderpass(PlanWorld plan, PlanBlock block, GroundPatch patch, uint h)
        {
            Vec2[] poly = patch.Poly;
            int n = poly.Length, longest = Longest(poly);
            UnderpassKind kind = UnderpassKindOf(patch);
            // A car park no car can come into is a storage yard.
            if (kind == UnderpassKind.Parking && !LayOutCarPark(plan, block, patch, h))
            {
                patch.ForcedKind = (int)UnderpassKind.Storage;
                kind = UnderpassKind.Storage;
            }
            switch (kind)
            {
                case UnderpassKind.Parking:
                    break;
                case UnderpassKind.Camp:
                    Scatter(plan, patch, h, 8.0, 1.5, 0.55, 8,
                        (at, k) => new OpenPiece(OpenProp.Tent, at, Turned(Roll(h, (uint)(520 + k))), 1.3, 1.0, patch.Seed + k));
                    Scatter(plan, patch, PlanNoise.Mix(h, 5U), 11.0, 1.5, 0.5, 4, (at, k) => new OpenPiece(OpenProp.Barrel, at, new Vec2(1.0, 0.0), 0.0, 0.35, patch.Seed + 90 + k));
                    AlongEdges(plan, patch, h, 3.0, 9.0, 8.0, false);
                    break;
                case UnderpassKind.Storage:
                    AlongEdges(plan, patch, h, 3.0, 5.0, 6.0, false);
                    // ... and stacks down its middle, with room to walk between.
                    Scatter(plan, patch, PlanNoise.Mix(h, 7U), 6.5, 3.0, 0.6, 14, (at, k) => new OpenPiece(k % 2 == 0 ? OpenProp.Crates : OpenProp.Pallets, at,
                        Turned(Roll(h, (uint)(580 + k)) * 0.25), 0.7, 0.7, patch.Seed + 200 + k));
                    break;
                default:
                    // Waste ground: heaps of rubble and a dead tree or two over the whole of it (three heaps at the most left a yard of a
                    // thousand square metres bare).
                    Scatter(plan, patch, h, 7.0, 2.5, 0.5, 9,
                        (at, k) => new OpenPiece(OpenProp.Rubble, at, new Vec2(1.0, 0.0), 0.0, 1.2, patch.Seed + k, blocks: true, extra: 1.0 + Roll(h, (uint)(300 + k))));
                    Scatter(plan, patch, PlanNoise.Mix(h, 9U), 12.0, 3.0, 0.5, 3, (at, k) => new OpenPiece(OpenProp.DeadTree, at, new Vec2(1.0, 0.0), 0.0, 0.35, patch.Seed + 60 + k));
                    break;
            }

            // Fenced off from the street more often than not, with a gate: a storage yard always, waste ground seldom. One of a big piece's
            // yards (Compounds) is fenced on every side, a gate in each onto the lanes between them.
            double fenced = kind == UnderpassKind.Storage ? 1.0 : kind == UnderpassKind.Waste ? 0.25 : 0.55;
            if (Roll(h, 501U) < fenced && block.Outer != null)
            {
                FenceKind fence = Roll(h, 502U) < 0.45 ? FenceKind.Bars : Roll(h, 502U) < 0.8 ? FenceKind.Corrugated : FenceKind.Concrete;
                for (int i = 0; i < n; i++)
                {
                    Vec2 a = poly[i], b = poly[(i + 1) % n];
                    double length = (b - a).Length;
                    if (length < FenceRun.GateWidth + 2.0 || (!patch.Compound && RingDistance(block.Outer, (a + b) * 0.5) > 0.4)) continue;   // only along the street's lot line
                    Vec2 dir = (b - a) / length, outward = new Vec2(dir.Y, -dir.X);
                    AddFence(plan, patch, a - outward * FenceInset, b - outward * FenceInset, outward, fence, GateSpot(length, Roll(h, (uint)(540 + i))),
                        unchecked((int)PlanNoise.Mix(h, (uint)(560 + i))));
                }
            }

            // Nothing where the deck is too low to stand under (a ramp coming down to its street), nor against a pier.
            patch.Pieces.RemoveAll(piece => !ClearOfTheExpressway(plan, piece.At, Math.Max(piece.HalfX, piece.HalfZ) + 0.5));
            patch.Paint.RemoveAll(line => !ClearOfTheExpressway(plan, line.A, 0.3) || !ClearOfTheExpressway(plan, line.B, 0.3));
            patch.Fences.RemoveAll(run =>
            {
                Vec2 dir = (run.B - run.A).Normalized;
                for (double t = 0.0; t <= run.Length; t += 1.2)
                {
                    if (!ClearOfTheExpressway(plan, run.A + dir * t, 0.4)) return true;
                }
                return false;
            });
        }

        private static Vec2 Turned(double roll)
        {
            double angle = roll * Math.PI * 2.0;
            return new Vec2(Math.Cos(angle), Math.Sin(angle));
        }

        private static double RingDistance(List<Vec2> ring, Vec2 p)
        {
            double best = double.MaxValue;
            for (int i = 0; i < ring.Count; i++)
            {
                best = Math.Min(best, PlanMath.DistanceToSegment(p, ring[i], ring[(i + 1) % ring.Count], out _));
            }
            return best;
        }

        /// <summary>
        /// Whether a thing <paramref name="reach"/> metres across can stand at a spot by an expressway: no deck over it lower than
        /// <see cref="DeckHeadroom"/>, and no pier's column within <see cref="PierClearMetres"/>.
        /// </summary>
        public static bool ClearOfTheExpressway(PlanWorld plan, Vec2 p, double reach)
        {
            if (UnderALowDeck(plan, p, reach)) return false;
            // (Nor in a column of the monorail, which stands on a block's ground where the line goes through the block.)
            if (MonorailPlan.For(plan).Takes(p, Math.Min(MonorailNetwork.FootingReach, reach + 0.4))) return false;
            ExpresswayNetwork roads = plan.Data.Expressways;
            int cx = PlanWorld.ChunkOf(p.X), cy = PlanWorld.ChunkOf(p.Y);
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    foreach (int i in plan.PiersIn(cx + dx, cy + dy))
                    {
                        ViaductPier pier = roads.Piers[i];
                        Vec2 across = pier.Along.Perp;
                        double clear = PierClearMetres + reach;
                        if (pier.Twin)
                        {
                            if ((pier.P + across * pier.ColumnLeft - p).Length < clear || (pier.P - across * pier.ColumnRight - p).Length < clear) return false;
                        }
                        else if ((pier.P - p).Length < clear)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        /// <summary>Whether a deck lower than <see cref="DeckHeadroom"/> lies over a spot or within <paramref name="reach"/> metres beside it: a ramp near its foot.</summary>
        public static bool UnderALowDeck(PlanWorld plan, Vec2 p, double reach)
        {
            foreach (int id in plan.ViaductSegmentsIn(PlanWorld.ChunkOf(p.X), PlanWorld.ChunkOf(p.Y)))
            {
                (int pathId, int seg) = plan.ViaductSegments[id];
                ViaductPath path = plan.Data.Expressways.Paths[pathId];
                if (path.FootprintContains(seg, reach, p) && path.TopAt(seg, p) - path.Slab - plan.GroundHeight(p.X, p.Y) < DeckHeadroom) return true;
            }
            return false;
        }
    }
}
