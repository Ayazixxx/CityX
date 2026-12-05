using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    public static partial class CitySurfaceBuilder
    {
        // ---------------------------------------------------------------- the expressways (World/Plan/ExpresswayPlanner)

        /// <summary>The parapet along a deck's edges, and its thickness.</summary>
        public const float DeckParapet = 1.1f;
        public const float DeckParapetThickness = 0.3f;

        /// <summary>The concrete barrier down the middle of a main line, between the two directions.</summary>
        public const float MedianHeight = 0.95f;
        public const float MedianHalfWidth = 0.3f;

        /// <summary>Under a deck less than this over the ground it is an embankment (its sides go down to the ground), not a viaduct.</summary>
        public const float EmbankmentBelow = 1.6f;

        /// <summary>A main line's shoulder: the white edge line is this far in from the deck's edge.</summary>
        public const double Shoulder = 1.4;

        private static Color32 DeckConcrete => SurfaceLook.Pack(new Color32(198, 196, 190, 255), (int)WallMaterial.Concrete, 0.6f);

        /// <summary>An expressway's carriageway: clean, dark, a little different from one deck to the next.</summary>
        private static Color32 ExpresswayAsphalt(int id)
        {
            float h = LatticeHash(id, 23, 5);
            float tone = 0.74f + 0.14f * h;
            return SurfaceLook.Pack(new Color(tone, tone, tone), SurfaceLook.Asphalt, 0.10f + 0.12f * h);
        }

        /// <summary>
        /// This chunk's part of the expressways: every deck segment whose footprint touches it (clipped to the square, so neighbours meet exactly),
        /// the piers, signs and barriers that stand in it. A distant chunk builds the decks and piers only: no paint, parapets or signs.
        /// </summary>
        private static void BuildExpressways(Context ctx, int chunkX, int chunkY, MeshBuffer ground, MeshBuffer pavement, MeshBuffer structures,
            MeshBuffer yellow, MeshBuffer white, MeshBuffer guardRail, bool far)
        {
            PlanWorld plan = ctx.Plan;
            ExpresswayNetwork xw = plan.Data.Expressways;
            float step = far ? FarTerrainStep : TerrainStep;
            foreach (int id in plan.ViaductSegmentsIn(chunkX, chunkY))
            {
                (int pathId, int seg) = plan.ViaductSegments[id];
                BuildDeckSegment(ctx, xw.Paths[pathId], seg, ground, pavement, far ? null : guardRail, far ? null : yellow, far ? null : white, step);
            }
            structures.Look = DeckConcrete;
            foreach (int i in plan.PiersIn(chunkX, chunkY))
            {
                BuildPier(ctx, xw.Piers[i], structures);
            }
            if (far) return;
            foreach (int i in plan.SignsIn(chunkX, chunkY))
            {
                ExpresswaySign sign = xw.Signs[i];
                Vector3 at = ctx.Local(sign.P.X, 0.0, sign.P.Y);
                CityProps.AddGantrySign(structures, at.x, at.z, ctx.LocalY(sign.Top), (float)sign.Across.X, (float)sign.Across.Y,
                    (float)sign.HalfWidth, (float)sign.Offset, sign.Seed);
            }
            foreach (int i in plan.BarriersIn(chunkX, chunkY))
            {
                ExpresswayBarrier row = xw.Barriers[i];
                int count = Math.Max(1, (int)((2.0 * row.HalfWidth - 1.0) / 3.2));
                for (int k = 0; k < count; k++)
                {
                    Vec2 pos = row.P + row.Across * (-row.HalfWidth + 1.0 + 1.6 + k * 3.2);
                    Vector3 at = ctx.Local(pos.X, 0.0, pos.Y);
                    CityProps.AddBarrier(structures, at.x, at.z, ctx.LocalY(row.Top), (float)row.Across.X, (float)row.Across.Y);
                }
            }
        }

        /// <summary>The height on the plane through a triangle's three corners, anywhere (outside it too): so a clipped piece lies exactly in its triangle's plane.</summary>
        private static Func<double, double, double> PlaneThrough(Vec2 a, Vec2 b, Vec2 c, double ha, double hb, double hc)
        {
            double det = (b.Y - c.Y) * (a.X - c.X) + (c.X - b.X) * (a.Y - c.Y);
            if (Math.Abs(det) < 1e-12)
            {
                double mean = (ha + hb + hc) / 3.0;
                return (x, z) => mean;
            }
            return (x, z) =>
            {
                double wa = ((b.Y - c.Y) * (x - c.X) + (c.X - b.X) * (z - c.Y)) / det;
                double wb = ((c.Y - a.Y) * (x - c.X) + (a.X - c.X) * (z - c.Y)) / det;
                return wa * ha + wb * hb + (1.0 - wa - wb) * hc;
            };
        }

        /// <summary>
        /// One segment of a deck, sample <paramref name="i"/> to the next: the running surface as two planar triangles (so a curved deck's pieces
        /// share their edges exactly), the slab's underside and sides on a viaduct -- or sides straight down to the ground on an embankment -- a
        /// parapet on each edge that has one, and the paint. A ramp's segment by its foot is laid on the heights the foot sets
        /// (CitySurfaceBuilder.RampFeet.cs), and one eased into its street by BuildRampMouth.
        /// </summary>
        private static void BuildDeckSegment(Context ctx, ViaductPath path, int i, MeshBuffer ground, MeshBuffer pavement, MeshBuffer guardRail,
            MeshBuffer yellow, MeshBuffer white, float step)
        {
            Vec2 l0 = path.Left(i), r0 = path.Right(i), l1 = path.Left(i + 1), r1 = path.Right(i + 1);
            var quad = new List<Vec2> { l0, r0, r1, l1 };
            Bounds(quad, out double mx, out double mz, out double Mx, out double Mz);
            if (!ctx.Rect.Overlaps(mx - 1.5, mz - 1.5, Mx + 1.5, Mz + 1.5)) return;
            RampFoot foot = ctx.FootOf(path);
            if (foot != null && foot.Eased(i))
            {
                BuildRampMouth(ctx, foot, i, ground, pavement, guardRail, white, step);
                return;
            }
            DeckHeights(path, i, out double left0, out double right0, out double left1, out double right1);
            double h0 = path.Top[i], h1 = path.Top[i + 1];
            float slab = (float)path.Slab;
            bool viaduct = IsViaduct(ctx, path, i);

            ground.Look = ExpresswayAsphalt(path.Id);
            pavement.Look = DeckConcrete;
            var triangles = new[]
            {
                (new List<Vec2> { l0, r0, r1 }, PlaneThrough(l0, r0, r1, left0, right0, right1)),
                (new List<Vec2> { l0, r1, l1 }, PlaneThrough(l0, r1, l1, left0, right1, left1)),
            };
            foreach ((List<Vec2> tri, Func<double, double, double> plane) in triangles)
            {
                // The running surface winds counter-clockwise seen from above; flip a triangle the other way round.
                if (PlanMath.SignedArea(tri) < 0.0) tri.Reverse();
                Bounds(tri, out double tx, out double tz, out double Tx, out double Tz);
                if (!ctx.Rect.Overlaps(tx, tz, Tx, Tz)) continue;
                List<Vec2> clipped = Clip(tri, ctx.Rect);
                Fan(ctx, ground, clipped, plane);
                if (viaduct)
                {
                    Fan(ctx, pavement, clipped, (x, z) => plane(x, z) - slab, up: false);
                }
            }

            // The two edges: the slab's side face, and a parapet where nothing abuts it. Lying low, a face up to the bank where it stands over the
            // deck, or over its parapet.
            Vec2 nl = (path.N[i] + path.N[i + 1]).Normalized;
            var outLeft = new Vector3((float)nl.X, 0.0f, (float)nl.Y);
            bool parapetLeft = guardRail != null && path.ParapetLeft[i], parapetRight = guardRail != null && path.ParapetRight[i];
            AddSlabEdge(ctx, pavement, parapetLeft ? guardRail : null, l0, l1, outLeft, AlongEdge(l0, l1, left0, left1), slab, DeckParapet,
                ParapetInset(path, i, true), ParapetInset(path, i + 1, true), !viaduct);
            AddSlabEdge(ctx, pavement, parapetRight ? guardRail : null, r0, r1, -outLeft, AlongEdge(r0, r1, right0, right1), slab, DeckParapet,
                ParapetInset(path, i, false), ParapetInset(path, i + 1, false), !viaduct);
            if (!viaduct)
            {
                EmbankmentEnds(ctx, path, i, pavement, (x, z) => foot != null ? foot.Surface(i, new Vec2(x, z)) : path.TopAt(i, new Vec2(x, z)));
            }
            if (LyingLow(ctx.Plan, l0, left0) || LyingLow(ctx.Plan, r0, right0) || LyingLow(ctx.Plan, l1, left1) || LyingLow(ctx.Plan, r1, right1))
            {
                double overLeft = parapetLeft ? DeckParapet : 0.0, overRight = parapetRight ? DeckParapet : 0.0;
                int pieces = MouthCellsAlong(l0, r0, l1, r1);
                for (int k = 0; k < pieces; k++)
                {
                    double ta = (double)k / pieces, tb = (double)(k + 1) / pieces;
                    RetainingFace(ctx, pavement, l0 + (l1 - l0) * ta, l0 + (l1 - l0) * tb, left0 + (left1 - left0) * ta + overLeft, left0 + (left1 - left0) * tb + overLeft, -outLeft, step);
                    RetainingFace(ctx, pavement, r0 + (r1 - r0) * ta, r0 + (r1 - r0) * tb, right0 + (right1 - right0) * ta + overRight, right0 + (right1 - right0) * tb + overRight, outLeft, step);
                }
            }

            if (white == null && yellow == null) return;
            Func<Vec2, double> top = foot != null ? (Func<Vec2, double>)(p => foot.Surface(i, p) + PaintLift) : p => path.TopAt(i, p) + PaintLift;
            if (path.Kind == ViaductKind.Mainline)
            {
                double w = Math.Min(path.HalfLeft[i], path.HalfRight[i]);
                // The median barrier down the middle, a yellow line either side of it, white lane lines, a white edge line in from each edge --
                // dashed where a ramp runs alongside (the lane it leaves from, or joins).
                if (guardRail != null)
                {
                    AddMedian(ctx, guardRail, path.P[i], path.P[i + 1], AlongEdge(path.P[i], path.P[i + 1], h0, h1));
                }
                double lanes = (w - Shoulder - MedianHalfWidth - 0.5) / 3.0;
                foreach (int side in new[] { 1, -1 })
                {
                    StripeOnPath(ctx, yellow, path, i, side * (MedianHalfWidth + 0.35), 0.08, top, false);
                    for (int k = 1; k <= 2; k++)
                    {
                        StripeOnPath(ctx, white, path, i, side * (MedianHalfWidth + 0.5 + lanes * k), LineWidth * 0.5, top, true);
                    }
                    bool open = side > 0 ? !path.ParapetLeft[i] : !path.ParapetRight[i];
                    StripeOnPath(ctx, white, path, i, side * (w - Shoulder), open ? 0.18 : 0.1, top, open);
                }
            }
            else
            {
                RampLines(ctx, white, path, i, top, null);
            }
        }

        /// <summary>
        /// Whether a deck's segment stands as a viaduct, with an underside and the ground on under it, or is an embankment, solid down to the
        /// ground along both edges: a viaduct where its slab is clear over the ground under its middle (<see cref="EmbankmentBelow"/>) and no
        /// corner of it lies low (<see cref="LyingLow"/>). The ground is cut away under a deck lying low, so a ramp along a hillside, on the
        /// ground at its upper edge and metres over it at its lower one, stood over a hole in the ground with nothing down its lower side
        /// (ramp 54 of seed 33294469, across a street climbing at 60 in 100).
        /// </summary>
        private static bool IsViaduct(Context ctx, ViaductPath path, int i)
        {
            Vec2 mid = (path.P[i] + path.P[i + 1]) * 0.5;
            if (Math.Min(path.Top[i], path.Top[i + 1]) - path.Slab - ctx.Plan.GroundHeight(mid.X, mid.Y) <= EmbankmentBelow) return false;
            DeckHeights(path, i, out double left0, out double right0, out double left1, out double right1);
            return !LyingLow(ctx.Plan, path.Left(i), left0) && !LyingLow(ctx.Plan, path.Right(i), right0)
                && !LyingLow(ctx.Plan, path.Left(i + 1), left1) && !LyingLow(ctx.Plan, path.Right(i + 1), right1);
        }

        /// <summary>An embankment's end is closed in pieces this many across, each down to the ground at its own ends.</summary>
        private const int EmbankmentEndPieces = 4;

        /// <summary>
        /// The ends of an embankment's segment where the deck goes on as a viaduct: a face across the deck from its surface down to the ground,
        /// toward the viaduct. An embankment has no underside, so from under the viaduct beside it one looked in between its two sides and out
        /// through the back of its roadway.
        /// </summary>
        private static void EmbankmentEnds(Context ctx, ViaductPath path, int i, MeshBuffer pavement, Func<double, double, double> surface)
        {
            Vec2 along = path.SegmentDir(i);
            for (int end = 0; end < 2; end++)
            {
                int sample = i + end, beside = end == 0 ? i - 1 : i + 1;
                if (beside < 0 || beside >= path.Segments || !IsViaduct(ctx, path, beside)) continue;
                Vec2 left = path.Left(sample), right = path.Right(sample), facing = end == 0 ? -along : along;
                var outward = new Vector3((float)facing.X, 0.0f, (float)facing.Y);
                for (int k = 0; k < EmbankmentEndPieces; k++)
                {
                    Vec2 pa = left + (right - left) * ((double)k / EmbankmentEndPieces), pb = left + (right - left) * ((double)(k + 1) / EmbankmentEndPieces);
                    AddSlabEdge(ctx, pavement, null, pa, pb, outward, AlongEdge(pa, pb, surface(pa.X, pa.Y), surface(pb.X, pb.Y)), (float)path.Slab, 0.0f, default, default, true);
                }
            }
        }

        /// <summary>
        /// A ramp's one lane: a white line along its outer edge, following a taper in to its tip; and along its inner edge where it has left its
        /// main line (a parapet there) or a gore lies between them -- not where the lane is still part of the main carriageway. Where it is eased
        /// into its street, only beyond the kerb line (<paramref name="mouth"/>).
        /// </summary>
        private static void RampLines(Context ctx, MeshBuffer white, ViaductPath path, int i, Func<Vec2, double> top, RampFoot mouth)
        {
            double outer0 = path.HalfRight[i] - 0.5, outer1 = path.HalfRight[i + 1] - 0.5;
            if (white == null || outer0 <= 0.3 || outer1 <= 0.3) return;
            StripeOnPath(ctx, white, path, i, -outer0, -outer1, 0.08, top, false, mouth);
            bool gore = path.HalfLeft[i] > path.HalfRight[i] + 0.3 || path.HalfLeft[i + 1] > path.HalfRight[i + 1] + 0.3;
            if (path.ParapetLeft[i] || gore)
            {
                StripeOnPath(ctx, white, path, i, outer0, outer1, 0.08, top, false, mouth);
            }
        }

        /// <summary>The height along a straight edge from one end's to the other's, at the point of the edge nearest any point.</summary>
        private static Func<double, double, double> AlongEdge(Vec2 a, Vec2 b, double ha, double hb)
        {
            Vec2 d = b - a;
            double len2 = Math.Max(1e-12, d.SqrLength);
            return (x, z) =>
            {
                double t = ((x - a.X) * d.X + (z - a.Y) * d.Y) / len2;
                t = t < 0.0 ? 0.0 : (t > 1.0 ? 1.0 : t);
                return ha + (hb - ha) * t;
            };
        }

        /// <summary>
        /// A stripe of paint along a deck segment at an offset from its centreline (positive: to the left), solid or dashed. Dashes are laid by the
        /// distance along the whole path, so they run on unbroken from one segment and one chunk to the next.
        /// </summary>
        private static void StripeOnPath(Context ctx, MeshBuffer buffer, ViaductPath path, int i, double offset, double halfWidth, Func<Vec2, double> top, bool dashed)
        {
            StripeOnPath(ctx, buffer, path, i, offset, offset, halfWidth, top, dashed);
        }

        /// <summary>
        /// ...with the offset changing along the segment, from <paramref name="offset0"/> at its start to <paramref name="offset1"/> at its end (a taper's
        /// edge); only beyond the kerb line of a ramp's <paramref name="mouth"/> where one is given.
        /// </summary>
        private static void StripeOnPath(Context ctx, MeshBuffer buffer, ViaductPath path, int i, double offset0, double offset1, double halfWidth, Func<Vec2, double> top, bool dashed,
            RampFoot mouth = null)
        {
            if (buffer == null) return;
            Vec2 a = path.P[i] + path.N[i] * offset0, b = path.P[i + 1] + path.N[i + 1] * offset1;
            double s0 = path.S[i], s1 = path.S[i + 1];
            if (s1 - s0 < 1e-6) return;
            Vec2 perp = (path.N[i] + path.N[i + 1]).Normalized;
            if (!dashed)
            {
                StripeAlong(ctx, buffer, a, b, perp, halfWidth, (x, z) => top(new Vec2(x, z)), mouth);
                return;
            }
            double period = DashLength + DashGap;
            for (double d = Math.Floor(s0 / period) * period; d < s1; d += period)
            {
                double u0 = Math.Max(s0, d), u1 = Math.Min(s1, d + DashLength);
                if (u1 - u0 < 0.05) continue;
                Vec2 pa = a + (b - a) * ((u0 - s0) / (s1 - s0));
                Vec2 pb = a + (b - a) * ((u1 - s0) / (s1 - s0));
                StripeAlong(ctx, buffer, pa, pb, perp, halfWidth, (x, z) => top(new Vec2(x, z)), mouth);
            }
        }

        /// <summary>A concrete barrier down a main line's centre: two faces and a top, clipped to the chunk.</summary>
        private static void AddMedian(Context ctx, MeshBuffer buffer, Vec2 a, Vec2 b, Func<double, double, double> height)
        {
            if (!ClipSegment(a, b, ctx.Rect, out Vec2 ka, out Vec2 kb) || (kb - ka).Length < 1e-6) return;
            Vec2 d = (kb - ka).Normalized;
            Vec2 n = d.Perp * MedianHalfWidth;
            double ya = height(ka.X, ka.Y), yb = height(kb.X, kb.Y);
            float len = (float)(kb - ka).Length;
            Color32 saved = buffer.Look;
            buffer.Look = DeckConcrete;
            foreach (int side in new[] { 1, -1 })
            {
                Vec2 pa = ka + n * side, pb = kb + n * side;
                var outward = new Vector3((float)(d.Perp.X * side), 0.0f, (float)(d.Perp.Y * side));
                buffer.AddQuad(ctx.Local(pa.X, ya, pa.Y), ctx.Local(pb.X, yb, pb.Y), ctx.Local(pb.X, yb + MedianHeight, pb.Y), ctx.Local(pa.X, ya + MedianHeight, pa.Y),
                    outward, new Vector2(0, 0), new Vector2(len, 0), new Vector2(len, MedianHeight), new Vector2(0, MedianHeight));
            }
            buffer.AddQuad(ctx.Local((ka + n).X, ya + MedianHeight, (ka + n).Y), ctx.Local((kb + n).X, yb + MedianHeight, (kb + n).Y),
                ctx.Local((kb - n).X, yb + MedianHeight, (kb - n).Y), ctx.Local((ka - n).X, ya + MedianHeight, (ka - n).Y), Vector3.up,
                new Vector2(0, 0), new Vector2(len, 0), new Vector2(len, 1), new Vector2(0, 1));
            buffer.Look = saved;
        }

        /// <summary>
        /// A pier, built whole by the chunk it stands in: a column (or two, under a wide main line) from below the ground up to a cap that carries
        /// the slab across its width.
        /// </summary>
        private static void BuildPier(Context ctx, ViaductPier pier, MeshBuffer structures)
        {
            structures.SetFrame(ctx.Local(pier.P.X, 0.0, pier.P.Y), pier.Along.X, pier.Along.Y);
            float underside = ctx.LocalY(pier.Underside);
            float groundY = ctx.LocalY(pier.Ground);
            bool main = pier.HalfSpan > 6.0;
            float capDepth = main ? 1.3f : 0.6f;
            float capBottom = underside - capDepth;
            float col = main ? 1.0f : 0.6f;
            if (pier.Twin)
            {
                foreach (float z in new[] { (float)pier.ColumnLeft, -(float)pier.ColumnRight })
                {
                    structures.AddBox(new Vector3(-col, groundY - 0.6f, z - col), new Vector3(col, capBottom, z + col));
                }
            }
            else
            {
                structures.AddBox(new Vector3(-col, groundY - 0.6f, -col), new Vector3(col, capBottom, col));
            }
            float half = (float)pier.HalfSpan;
            structures.AddBox(new Vector3(-col * 0.9f, capBottom, -half), new Vector3(col * 0.9f, underside + 0.02f, half), includeBottom: true);
            structures.ClearFrame();
        }

        // ---------------------------------------------------------------- kerb cuts: where a ramp meets a street

        /// <summary>The plan's kerb cuts that touch this chunk, as polygons: a ramp's landing, a little wider and longer than the ramp.</summary>
        private static List<Vec2[]> KerbCuts(Context ctx, int chunkX, int chunkY)
        {
            List<int> ids = ctx.Plan.KerbCutsIn(chunkX, chunkY);
            var cuts = new List<Vec2[]>(ids.Count);
            foreach (int id in ids) cuts.Add(ctx.Plan.Data.Expressways.KerbCuts[id].Poly);
            return cuts;
        }

        /// <summary>A convex piece of pavement with every kerb cut taken out of it: the pieces left, each convex. Each cut is convex (Split).</summary>
        private static List<List<Vec2>> Subtract(List<Vec2> piece, List<Vec2[]> cuts)
        {
            var pieces = new List<List<Vec2>> { piece };
            if (cuts == null || cuts.Count == 0) return pieces;
            foreach (Vec2[] cut in cuts)
            {
                Bounds(cut, out double cx, out double cz, out double Cx, out double Cz);
                // A new list only for a cut that reaches a piece: most cuts of a chunk are nowhere near the piece in hand, and a list made
                // for each of them, for every piece, was a third of what a streamed chunk threw away.
                List<List<Vec2>> next = null;
                for (int i = 0; i < pieces.Count; i++)
                {
                    List<Vec2> p = pieces[i];
                    Bounds(p, out double px, out double pz, out double Px, out double Pz);
                    if (Px < cx || px > Cx || Pz < cz || pz > Cz)
                    {
                        next?.Add(p);
                        continue;
                    }
                    if (next == null)
                    {
                        next = new List<List<Vec2>>(pieces.Count + 2);
                        for (int k = 0; k < i; k++)
                        {
                            next.Add(pieces[k]);
                        }
                    }
                    Split(p, cut, next);   // what is inside the cut is dropped
                }
                if (next != null)
                {
                    pieces = next;
                }
            }
            return pieces;
        }

        /// <summary>The part of a convex polygon on the side of the line through <paramref name="a"/> that <paramref name="toward"/> points to.</summary>
        private static List<Vec2> ClipHalf(List<Vec2> poly, Vec2 a, Vec2 toward)
        {
            var result = new List<Vec2>(poly.Count + 2);
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                Vec2 p = poly[i], q = poly[(i + 1) % n];
                double dp = Vec2.Dot(p - a, toward), dq = Vec2.Dot(q - a, toward);
                if (dp >= 0.0) result.Add(p);
                if ((dp >= 0.0) != (dq >= 0.0))
                {
                    double t = dp / (dp - dq);
                    result.Add(p + (q - p) * t);
                }
            }
            return result;
        }

        /// <summary>The parts of a segment outside every cut (each cut convex, so it takes out at most one stretch).</summary>
        private static List<(Vec2 a, Vec2 b)> OutsideCuts(Vec2 a, Vec2 b, List<Vec2[]> cuts)
        {
            var parts = new List<(Vec2 a, Vec2 b)> { (a, b) };
            if (cuts == null) return parts;
            foreach (Vec2[] cut in cuts)
            {
                var next = new List<(Vec2 a, Vec2 b)>();
                foreach ((Vec2 pa, Vec2 pb) in parts)
                {
                    if (!SpanIn(pa, pb, cut, out double t0, out double t1))
                    {
                        next.Add((pa, pb));
                        continue;
                    }
                    Vec2 d = pb - pa;
                    if (t0 > 1e-6) next.Add((pa, pa + d * t0));
                    if (t1 < 1.0 - 1e-6) next.Add((pa + d * t1, pb));
                }
                parts = next;
            }
            return parts;
        }

        /// <summary>The stretches of a segment inside any cut, as fractions along it (they may overlap); null if none.</summary>
        private static List<(double From, double To)> InsideSpans(Vec2 a, Vec2 b, List<Vec2[]> cuts)
        {
            List<(double From, double To)> spans = null;
            foreach (Vec2[] cut in cuts)
            {
                if (SpanIn(a, b, cut, out double t0, out double t1)) (spans ?? (spans = new List<(double From, double To)>())).Add((t0, t1));
            }
            return spans;
        }

        /// <summary>The stretch of <paramref name="pa"/>-<paramref name="pb"/> inside a convex cut, as fractions along it: its parameter range clipped by each edge's half plane.</summary>
        private static bool SpanIn(Vec2 pa, Vec2 pb, Vec2[] cut, out double t0, out double t1)
        {
            bool ccw = PlanMath.SignedArea(cut) > 0.0;
            t0 = 0.0;
            t1 = 1.0;
            Vec2 d = pb - pa;
            for (int e = 0; e < cut.Length; e++)
            {
                Vec2 ea = cut[e], eb = cut[(e + 1) % cut.Length];
                Vec2 inward = (eb - ea).Perp * (ccw ? 1.0 : -1.0);
                double num = Vec2.Dot(pa - ea, inward), den = Vec2.Dot(d, inward);
                if (Math.Abs(den) < 1e-12)
                {
                    if (num < 0.0) return false;
                    continue;
                }
                double t = -num / den;
                if (den > 0.0) t0 = Math.Max(t0, t); else t1 = Math.Min(t1, t);
                if (t0 >= t1) return false;
            }
            return true;
        }

        /// <summary>Whether a point lies in any kerb cut.</summary>
        private static bool InCut(Vec2 p, List<Vec2[]> cuts)
        {
            if (cuts == null) return false;
            foreach (Vec2[] cut in cuts)
            {
                if (PlanMath.PointInPolygon(p, cut)) return true;
            }
            return false;
        }
    }
}
