using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>
    /// THE INSIDE OF A BLOCK (owner, 2026-11-30: "there is still a lot of empty space in between buildings this where alleyways or pedestrians
    /// zones or parking lots should be"). Cutting a block into lots used to drop every piece that touched no street, so a big block had a bare
    /// paved middle a hundred metres across. Now:
    ///
    /// - A BIG BLOCK IS A RING OF LOTS ROUND A COURT (<see cref="TryRing"/>): its lots are cut from strips one lot deep along each street, a
    ///   passage or two is left open through the ring, and the middle is given a use: more buildings with a lane round them, a car park, a
    ///   paved court, a fenced yard or waste ground.
    /// - A CUT BETWEEN LOTS CAN BE AN ALLEY (<see cref="AlleyWidth"/>): the cut through the middle of a deep block is a service alley more often
    ///   than not, a cut between two neighbours now and then a narrow passage, and a lot cut off behind another is reached by one. An alley is
    ///   only made where it joins a street or another alley, so every one can be walked into.
    /// - A LOT ON AN ALLEY IS A LOT: a piece with no street but an alley along it is built on, its front to the alley.
    /// </summary>
    public static partial class LotSubdivider
    {
        /// <summary>How deep the ring of lots round a big block's court is, classic metres (times the block's scale, a little either way by the block).</summary>
        public const double RingDepth = 30.0;

        /// <summary>The least a court may be: its area (classic square metres) and how far in from its edge its middle must be, metres.</summary>
        public const double MinCourtArea = 320.0;
        public const double MinCourtInset = 5.0;

        /// <summary>A block with more corners than this, or one that is not convex, is cut the old way.</summary>
        private const int MostRingCorners = 8;

        /// <summary>Alley widths, classic metres (times the root of the block's scale): the service alley through a block's middle, the passages between neighbours, the lane to a lot behind another.</summary>
        public const double ServiceAlleyWidth = 6.0;
        public static readonly double[] PassageWidths = { 3.4, 4.2, 5.0 };
        public const double BackLaneWidth = 4.2;

        /// <summary>No alley along a cut shorter than this, classic metres.</summary>
        public const double ShortestAlley = 3.0;

        /// <summary>The lane round the buildings in the middle of a big block, classic metres.</summary>
        public const double CourtLaneWidth = 5.5;

        /// <summary>How often a cut is an alley: through a deep block's middle, and between two neighbours.</summary>
        public const double ServiceAlleyChance = 0.6;
        public const double PassageChance = 0.16;

        /// <summary>How often a court big enough for buildings of its own gets them.</summary>
        public const double CourtBuildingsChance = 0.55;

        /// <summary>A court over this size (classic square metres) always gets buildings of its own; and how many rings of lots may stand one inside another.</summary>
        public const double BigCourtArea = 1500.0;
        private const int MostRingsDeep = 2;

        private enum CutKind
        {
            Middle,
            Between,
            Behind,
        }

        private static double Root => Math.Sqrt(_s <= 0.0 ? 1.0 : _s);

        private static bool AlleyAt(Piece p, int i) => p.Alley != null && p.Alley[i];

        /// <summary>
        /// How wide an alley the cut from <paramref name="pi"/> to <paramref name="pj"/> across <paramref name="p"/> (crossing its edges
        /// <paramref name="ci"/> and <paramref name="cj"/>) is to be, 0 for none: only where an end of it is on a street or an alley.
        /// </summary>
        private static double AlleyWidth(Piece p, int ci, int cj, CutKind kind, uint seed, int salt)
        {
            bool joined = p.Front[ci] || p.Front[cj] || AlleyAt(p, ci) || AlleyAt(p, cj);
            if (!joined || !Gentle(p.V)) return 0.0;
            double roll = PlanNoise.Mix(seed, unchecked((uint)(salt * 31 + 17))) / 4294967296.0;
            double pick = PlanNoise.Mix(seed, unchecked((uint)(salt * 31 + 23))) / 4294967296.0;
            switch (kind)
            {
                case CutKind.Middle: return roll < ServiceAlleyChance ? ServiceAlleyWidth * Root : 0.0;
                case CutKind.Behind: return BackLaneWidth * Root;
                default: return roll < PassageChance ? PassageWidths[Math.Min(PassageWidths.Length - 1, (int)(pick * PassageWidths.Length))] * Root : 0.0;
            }
        }

        /// <summary>
        /// Clips a piece to the points at least <paramref name="distance"/> from the line through <paramref name="a"/> on the side of the unit
        /// normal <paramref name="n"/>, carrying each edge's street and alley flags; the edge the cut makes is no street, and an alley if
        /// <paramref name="alley"/>. Null when nothing is left.
        /// </summary>
        private static Piece Keep(Piece p, Vec2 a, Vec2 n, double distance, bool alley)
        {
            int count = p.V.Count;
            var v = new List<Vec2>(count + 2);
            var front = new List<bool>(count + 2);
            var lane = new List<bool>(count + 2);
            for (int i = 0; i < count; i++)
            {
                Vec2 s = p.V[i], e = p.V[(i + 1) % count];
                double hs = Vec2.Dot(s - a, n) - distance, he = Vec2.Dot(e - a, n) - distance;
                bool sIn = hs >= 0.0, eIn = he >= 0.0;
                if (sIn)
                {
                    v.Add(s);
                    front.Add(p.Front[i]);
                    lane.Add(AlleyAt(p, i));
                }
                if (sIn == eIn) continue;
                v.Add(s + (e - s) * (hs / (hs - he)));
                front.Add(sIn ? false : p.Front[i]);   // leaving: along the cut to where it comes back in; entering: on along the old edge
                lane.Add(sIn ? alley : AlleyAt(p, i));
            }
            return v.Count >= 3 ? new Piece { V = v, Front = front, Alley = lane } : null;
        }

        /// <summary>
        /// A big block as a ring of lots round a court: the strips along its streets pushed onto <paramref name="stack"/> to be cut into lots,
        /// a passage or two left through them, and the middle given its use. False (and nothing done) for a block too small, too thin or of
        /// the wrong shape, which is cut the old way.
        /// </summary>
        private static bool TryRing(CityPlanData data, PlanBlock block, int blockIndex, List<Vec2> outer, double pop, uint seed, Stack<Piece> stack,
            int within = 0)
        {
            outer = WithoutDoubledCorners(outer);
            int n = outer.Count;
            if (n < 3 || n > MostRingCorners || !Convex(outer) || !Gentle(outer)) return false;
            bool lanes = within > 0;   // a ring inside a court: a lane runs round it, not streets
            uint h = PlanNoise.Mix(seed, unchecked((uint)(blockIndex * 13 + 7 + within * 101)));
            double Roll(uint salt) => PlanNoise.Mix(h, salt) / 4294967296.0;
            double depth = RingDepth * _s * (0.85 + 0.3 * Roll(1U));
            var distances = new double[n];
            for (int i = 0; i < n; i++) distances[i] = depth;
            var court = new List<Vec2>();
            if (!PlanMath.InsetPolygon(outer, distances, court, out _) || PlanMath.SignedArea(court) < MinCourtArea * _s * _s) return false;
            court = WithoutDoubledCorners(court);
            if (court.Count < 3) return false;
            var middle = new List<Vec2>();
            var inset = new double[court.Count];
            for (int i = 0; i < inset.Length; i++) inset[i] = MinCourtInset * Root;
            if (!PlanMath.InsetPolygon(court, inset, middle, out _)) return false;

            // The strips, peeled off the block one street at a time: each takes what is within the ring's depth of its street and has not gone
            // to a strip before it, so every corner belongs to one strip, which has both its streets.
            var all = new List<bool>(n);
            var round = new List<bool>(n);
            for (int i = 0; i < n; i++)
            {
                all.Add(!lanes);
                round.Add(lanes);
            }
            var left = new Piece { V = new List<Vec2>(outer), Front = all, Alley = round };
            var strips = new List<(Piece piece, int edge)>(n);
            int first = (int)(Roll(2U) * n) % n;
            for (int k = 0; k < n && left != null; k++)
            {
                int i = (first + k) % n;
                Vec2 a = outer[i], inward = (outer[(i + 1) % n] - a).Normalized.Perp;
                Piece strip = Keep(left, a, -inward, -depth, false);
                left = Keep(left, a, inward, depth, false);
                if (strip != null && PlanMath.SignedArea(strip.V) > 20.0 * _s * _s) strips.Add((strip, i));
            }
            if (left == null || strips.Count == 0) return false;
            // What the strips leave is the court, or the block is not the shape this was worked out for (a side so short its strip is askew).
            if (Math.Abs(PlanMath.SignedArea(left.V) - PlanMath.SignedArea(court)) > 0.02 * PlanMath.SignedArea(court) + 1.0) return false;

            // The passages through the ring: one always, more round a long block.
            double perimeter = 0.0;
            for (int i = 0; i < n; i++) perimeter += (outer[(i + 1) % n] - outer[i]).Length;
            int wanted = 1 + (perimeter > 420.0 * _s ? 1 : 0) + (Roll(3U) < 0.4 ? 1 : 0);
            int made = 0;
            int from = (int)(Roll(4U) * strips.Count) % strips.Count;
            Vec2 gate = PlanMath.Centroid(court);
            for (int k = 0; k < strips.Count; k++)
            {
                (Piece strip, int edge) = strips[(from + k) % strips.Count];
                if (made < wanted && TryPassage(block, strip, outer, court, edge, depth, PlanNoise.Mix(h, unchecked((uint)(40 + k))), stack, !lanes, out Vec2 mouth))
                {
                    if (made == 0) gate = mouth;
                    made++;
                    continue;
                }
                stack.Push(strip);
            }
            if (made == 0)
            {
                return true;   // no strip long enough for a passage: a closed court behind its buildings, as the dropped pieces were
            }

            AddCourt(data, block, blockIndex, court, gate, pop, seed, h, stack, within);
            return true;
        }

        /// <summary>
        /// A passage through a strip of the ring, from the street to the court, the strip's two parts either side of it pushed onto the stack.
        /// False (and nothing pushed) when the strip is too short for two lots and a passage. <paramref name="mouth"/>: where it opens into the court.
        /// </summary>
        private static bool TryPassage(PlanBlock block, Piece strip, List<Vec2> outer, List<Vec2> court, int edge, double depth, uint h, Stack<Piece> stack, bool fromStreet,
            out Vec2 mouth)
        {
            int n = outer.Count;
            Vec2 a = outer[edge], u = (outer[(edge + 1) % n] - a).Normalized, inward = u.Perp;
            mouth = a;
            double width = PassageWidths[(int)(PlanNoise.Mix(h, 1U) % (uint)PassageWidths.Length)] * Root;
            // Where along its street the strip is a full strip (at its back, where a strip before it may have taken its corner).
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (Vec2 p in strip.V)
            {
                if (Vec2.Dot(p - a, inward) < depth - 0.5) continue;
                double t = Vec2.Dot(p - a, u);
                lo = Math.Min(lo, t);
                hi = Math.Max(hi, t);
            }
            // ... and where the court is behind it: past the court's corner the strip backs onto another strip, and a passage there would end at a wall.
            double courtLo = double.MaxValue, courtHi = double.MinValue;
            foreach (Vec2 p in court)
            {
                if (Math.Abs(Vec2.Dot(p - a, inward) - depth) > 0.5) continue;
                double t = Vec2.Dot(p - a, u);
                courtLo = Math.Min(courtLo, t);
                courtHi = Math.Max(courtHi, t);
            }
            double room = MinWidth * 1.3 + width * 0.5;
            if (hi - lo < room * 2.0) return false;
            double from = Math.Max(lo + room, courtLo + width * 0.5 + 0.5), to = Math.Min(hi - room, courtHi - width * 0.5 - 0.5);
            if (to < from) return false;
            double at = from + (to - from) * (PlanNoise.Mix(h, 2U) / 4294967296.0);
            Vec2 c = a + u * at;
            // The strip must be whole there, from the street to the court: a late strip can be a sliver at the back of ground an earlier
            // one took, and a passage through the sliver alone would be drawn across the other's lots.
            foreach (double side in new[] { -width * 0.5, width * 0.5 })
            {
                foreach (double into in new[] { 0.3, depth * 0.5, depth - 0.3 })
                {
                    if (!PlanMath.PointInPolygon(c + u * side + inward * into, strip.V)) return false;
                }
            }
            Piece before = Keep(strip, c, -u, width * 0.5, true), after = Keep(strip, c, u, width * 0.5, true);
            if (before == null || after == null) return false;
            stack.Push(before);
            stack.Push(after);
            mouth = c + inward * depth;
            (block.Alleys ?? (block.Alleys = new List<BlockAlley>())).Add(new BlockAlley
            {
                A = c,
                B = mouth,
                Width = width,
                OpenA = fromStreet,
                Seed = unchecked((int)h),
            });
            return true;
        }

        /// <summary>The use of a ring's court, by the block's dice and how built-up the place is; a court big enough can hold buildings of its own.</summary>
        private static void AddCourt(CityPlanData data, PlanBlock block, int blockIndex, List<Vec2> court, Vec2 gate, double pop, uint seed, uint h, Stack<Piece> stack,
            int within)
        {
            double roll = PlanNoise.Mix(h, 60U) / 4294967296.0, pick = PlanNoise.Mix(h, 61U) / 4294967296.0;
            var record = new BlockCourt { Poly = court.ToArray(), Seed = unchecked((int)h) };
            (block.Courts ?? (block.Courts = new List<BlockCourt>())).Add(record);

            // Buildings of its own, a lane round them: where what is left inside the lane is still a block worth cutting.
            double lane = CourtLaneWidth * Root;
            var inside = new List<Vec2>();
            var distances = new double[court.Count];
            for (int i = 0; i < distances.Length; i++) distances[i] = lane;
            // A big court always: left open it was a bare square a hundred and forty metres across (the first pictures, 2026-11-30).
            bool big = PlanMath.SignedArea(court) > BigCourtArea * _s * _s;
            if ((big || roll < CourtBuildingsChance) && PlanMath.InsetPolygon(court, distances, inside, out _) && PlanMath.SignedArea(inside) >= 420.0 * _s * _s
                && Thick(inside, MinWidth * 0.75))
            {
                record.Role = CourtRole.Lane;
                // What stands in the middle is a block of its own, with a court of its own if it is big enough for one.
                if (within < MostRingsDeep && TryRing(data, block, blockIndex, inside, pop, seed, stack, within + 1))
                {
                    return;
                }
                var none = new List<bool>(inside.Count);
                var lanes = new List<bool>(inside.Count);
                for (int i = 0; i < inside.Count; i++)
                {
                    none.Add(false);
                    lanes.Add(true);
                }
                stack.Push(new Piece { V = inside, Front = none, Alley = lanes });
                return;
            }

            // More car parks and yards where the city is thinner, more paved courts where it is dense.
            double dense = PlanMath.Clamp01((pop - 0.35) / 0.4);
            double parking = 0.38 - 0.10 * dense, paved = 0.22 + 0.26 * dense, yard = 0.22 - 0.08 * dense;
            record.Role = pick < parking ? CourtRole.Parking : pick < parking + paved ? CourtRole.Court : pick < parking + paved + yard ? CourtRole.Yard : CourtRole.Vacant;
            if (record.Role == CourtRole.Parking && !EmitCourtCarPark(data, blockIndex, court, gate, pop))
            {
                record.Role = CourtRole.Yard;
            }
        }

        /// <summary>The court's car park as a lot of its own, its entrance on the side its passage comes in by.</summary>
        private static bool EmitCourtCarPark(CityPlanData data, int blockIndex, List<Vec2> court, Vec2 gate, double pop)
        {
            var footprint = new List<Vec2>();
            var distances = new double[court.Count];
            for (int i = 0; i < distances.Length; i++) distances[i] = 1.0 * Root;
            if (!PlanMath.InsetPolygon(court, distances, footprint, out _)) return false;
            // Not under an expressway, nor beside one: nothing is built there, a car park neither.
            var open = new List<bool>(court.Count);
            for (int i = 0; i < court.Count; i++) open.Add(true);
            if (!data.Expressways.CutBack(court, open, out List<Vec2> clear, out _) || !ReferenceEquals(clear, court)) return false;
            int front = 0;
            double nearest = double.MaxValue;
            for (int i = 0; i < court.Count; i++)
            {
                double d = PlanMath.DistanceToSegment(gate, court[i], court[(i + 1) % court.Count], out _);
                if (d < nearest)
                {
                    nearest = d;
                    front = i;
                }
            }
            // ... and only where its rectangle fits: a lot marked a car park that then gets none would still count as the block's one.
            if (!PlanBuildings.FitRectangle(footprint.ToArray(), front, out _, out _, out _, out _, _s, PlanBuildings.FitMargin)) return false;
            data.Lots.Add(new PlanLot
            {
                Id = data.Lots.Count,
                BlockIndex = blockIndex,
                Lot = court.ToArray(),
                Footprint = footprint.ToArray(),
                FrontEdge = front,
                Area = PlanMath.SignedArea(footprint),
                Population = pop,
                Height = Amenities.ParkingLotHeight,
                Scale = _s,
                HeightScale = _h,
                FrontClass = RoadClass.Street,
                StreetWall = false,
                Use = LotUse.ParkingLot,
            });
            return true;
        }

        /// <summary>A polygon without the corners that sit on the one before (an inset can bring two together): an edge of no length has no direction to peel a strip along.</summary>
        private static List<Vec2> WithoutDoubledCorners(List<Vec2> poly)
        {
            var clean = new List<Vec2>(poly.Count);
            for (int i = 0; i < poly.Count; i++)
            {
                if ((poly[(i + 1) % poly.Count] - poly[i]).SqrLength > 0.05 * 0.05) clean.Add(poly[i]);
            }
            return clean;
        }

        /// <summary>
        /// Alleys, lanes and courts are for ground that is nearly level: no more than this much fall across a piece (over the square root of
        /// its area). On a steep block a building's floor stands storeys over the low side of its lot, and a lot reached only by an alley had
        /// its entrance stair folded three lanes deep across the whole alley (seed 88224972, building 8495: a door 20 m over the paving).
        /// Steep blocks keep their streets' own lots, and their stairways (StairLanes).
        /// </summary>
        public const double MostInteriorSlope = 0.08;

        private static bool Gentle(List<Vec2> poly)
        {
            if (_fields == null) return true;
            Vec2 middle = PlanMath.Centroid(poly);
            double low = _fields.Height(middle.X, middle.Y), high = low;
            foreach (Vec2 p in poly)
            {
                double h = _fields.Height(p.X, p.Y);
                low = Math.Min(low, h);
                high = Math.Max(high, h);
            }
            return high - low <= MostInteriorSlope * Math.Sqrt(Math.Max(1.0, PlanMath.SignedArea(poly)));
        }

        /// <summary>A leftover smaller than this is not kept, classic square metres.</summary>
        private const double LeastLeftover = 40.0;

        /// <summary>
        /// What an expressway takes of a piece is kept as the block's leftover ground (PlanBlock.Leftovers): the whole piece when no lot is
        /// left of it (<paramref name="kept"/> null), else the piece outside the lot that is, peeled off it side by side so each is convex.
        /// What the monorail takes where it goes through the block (<paramref name="strip"/>) is kept apart (PlanBlock.Strips).
        /// </summary>
        private static void KeepLeftover(List<Vec2> whole, List<Vec2> kept, bool strip = false)
        {
            if (_block == null || whole.Count < 3 || !Convex(whole)) return;
            var none = new List<bool>(whole.Count);
            for (int i = 0; i < whole.Count; i++) none.Add(false);
            var left = new Piece { V = new List<Vec2>(whole), Front = none };
            if (kept == null)
            {
                AddLeftover(left.V, strip);
                return;
            }
            for (int i = 0; i < kept.Count && left != null; i++)
            {
                Vec2 a = kept[i], side = kept[(i + 1) % kept.Count] - a;
                if (side.SqrLength < 1e-6) continue;
                Vec2 inward = side.Normalized.Perp;
                Piece outside = Keep(left, a, -inward, 0.0, false);
                left = Keep(left, a, inward, 0.0, false);
                if (outside != null) AddLeftover(outside.V, strip);
            }
        }

        private static void AddLeftover(List<Vec2> poly, bool strip)
        {
            List<Vec2> clean = WithoutDoubledCorners(poly);
            if (clean.Count < 3 || PlanMath.SignedArea(clean) < LeastLeftover * _s * _s) return;
            if (strip)
            {
                (_block.Strips ?? (_block.Strips = new List<Vec2[]>())).Add(clean.ToArray());
                return;
            }
            (_block.Leftovers ?? (_block.Leftovers = new List<Vec2[]>())).Add(clean.ToArray());
        }

        private static bool Convex(List<Vec2> poly)
        {
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                if (Vec2.Cross(poly[(i + 1) % n] - poly[i], poly[(i + 2) % n] - poly[(i + 1) % n]) < -1e-9) return false;
            }
            return true;
        }

        /// <summary>Whether a polygon is at least <paramref name="half"/> thick everywhere about its middle: it survives being moved in that far.</summary>
        private static bool Thick(List<Vec2> poly, double half)
        {
            var distances = new double[poly.Count];
            for (int i = 0; i < distances.Length; i++) distances[i] = half;
            return PlanMath.InsetPolygon(poly, distances, new List<Vec2>(), out _);
        }
    }
}
