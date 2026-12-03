using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// Where an expressway lies low on the ground, and where a ramp comes down to its street (docs/HIGHWAYS.md, "A ramp's foot"). The ground, the
    /// paving and every yard's ground, things and fences are cut away under a deck lying low, exactly along its edges; a ramp's first metres are
    /// set down on the ground as built; its surface begins at the street's kerb line, eased onto the road's edge there, and its parapets begin
    /// where it leaves the carriageway. Drawn from the plan alone, the same from every chunk.
    /// </summary>
    public static partial class CitySurfaceBuilder
    {
        /// <summary>A deck whose running surface comes within this of the paving under it is lying low: the ground and the paving are cut away under it, metres.</summary>
        private const double LowDeckOverPaving = 0.6;

        /// <summary>Over this far out from the kerb line a ramp's surface eases from the road's edge onto its own heights, metres.</summary>
        private const double MouthEase = 4.0;

        /// <summary>Where it eases, the surface is laid in cells about this long, and this many across the ramp, so it bends with the ease.</summary>
        private const double MouthCell = 2.4;

        private const int MouthCellsAcross = 4;

        /// <summary>The ease reaches no further up a ramp than this from its foot, metres.</summary>
        private const double MouthReach = 80.0;

        /// <summary>A ramp clear of its foot lies this much higher over the ground than a road does (ExpresswayFooting's own figure), metres.</summary>
        private const double RampOverRoad = 0.05;

        /// <summary>The kerb across a ramp's mouth is taken out over a strip from this far into the street to this far onto the ramp, metres.</summary>
        private const double MouthStripIn = 0.3, MouthStripOut = 0.05;

        /// <summary>An end of a ramp no further than this from the kerb line lies along it: its mouth, open to the road, metres.</summary>
        private const double OnTheKerbLine = 0.05;

        /// <summary>Nothing stands within this of a deck lying low: a street's lights and furniture, a yard's things, metres.</summary>
        private const double StandClear = 1.0;

        /// <summary>... nor a fence's span or a bay's line within this, metres.</summary>
        private const double LineClear = 0.1;

        /// <summary>
        /// A ramp that meets a street, as it is drawn. The plan's ramp runs its first <see cref="ExpresswayFooting.FootRunMetres"/> on the heights it
        /// was laid out with, and the ground graded to the roads can stand over them there by most of a metre (ramp 65 of the game's city: half a
        /// metre at 24 m up, then 0.77 m up in the next 6 m where the footing lifts it). Drawn, the middle of every sample there is lifted as the
        /// footing lifts the rest of the ramp, onto the ground, so it neither dips nor kicks up; the tilt that sets its foot on a sloping street
        /// stays. And its surface is laid only beyond the kerb line, eased there onto the road's edge as drawn, so a ramp that comes in at a slant
        /// leaves the road at its very edge, whatever the two heights, and no part of it lies over the carriageway.
        /// </summary>
        private sealed class RampFoot
        {
            public readonly ViaductPath Path;

            /// <summary>Out of the street across its kerb line on the ramp's side, and a point on that line.</summary>
            public readonly Vec2 Out, Kerb;

            /// <summary>The foot's sample, and the segment it ends.</summary>
            public readonly int End, FootSegment;

            /// <summary>Down the ramp at its foot, out of its end.</summary>
            public readonly Vec2 DownRamp;

            /// <summary>The strip along the kerb line across its mouth (<see cref="MouthStripIn"/>), counter-clockwise; null if it has none.</summary>
            public readonly Vec2[] Mouth;

            private readonly PlanWorld _plan;
            private readonly EdgeGeometry _street;
            private readonly double[] _top;

            /// <summary>Square out of the foot's end line, down the ramp.</summary>
            private readonly Vec2 _endOut;

            /// <summary>The segments eased into the street (<see cref="MouthEase"/>), lowest index first; none when the last is under the first.</summary>
            private readonly int _easedFrom, _easedTo;

            /// <summary>Where each parapet begins, walking up from the foot: its segment (-1: nowhere eased), the point, and the way back down it.</summary>
            private readonly int _leftStartSegment, _rightStartSegment;

            private readonly Vec2 _leftStart, _rightStart, _leftDown, _rightDown;

            public RampFoot(PlanWorld plan, ViaductPath path, EdgeGeometry street)
            {
                Path = path;
                _plan = plan;
                _street = street;
                End = path.StreetAtEnd ? path.Count - 1 : 0;
                int up = path.StreetAtEnd ? -1 : 1;
                FootSegment = path.StreetAtEnd ? path.Count - 2 : 0;
                DownRamp = (path.P[End] - path.P[End + up]).Normalized;
                _endOut = Vec2.Dot(path.N[End].Perp, DownRamp) < 0.0 ? -path.N[End].Perp : path.N[End].Perp;
                Out = street.Dir.Perp * (Vec2.Dot(path.P[End + up] - street.A, street.Dir.Perp) < 0.0 ? -1.0 : 1.0);
                Kerb = street.A + Out * street.HalfWidth;

                _top = new double[path.Count];
                for (int i = 0; i < path.Count; i++)
                {
                    double from = Math.Abs(path.S[i] - path.S[End]);
                    _top[i] = path.Top[i];
                    if (from < ExpresswayFooting.FootRunMetres)
                    {
                        double over = RoadLift + RampOverRoad * (1.0 - RoadGrading.Fade(from / ExpresswayFooting.FootRunMetres));
                        _top[i] = Math.Max(path.Top[i], plan.GroundHeight(path.P[i].X, path.P[i].Y) + over);
                    }
                }

                // The segments from the foot up while any corner of one is within the ease of the kerb line; where each parapet begins on them; the
                // stretch of the kerb line they lie over.
                _easedFrom = path.Segments;
                _easedTo = -1;
                _leftStartSegment = _rightStartSegment = -1;
                double alongFrom = double.MaxValue, alongTo = double.MinValue;
                for (int k = 0; k < path.Segments; k++)
                {
                    int seg = up > 0 ? k : path.Segments - 1 - k;
                    int low = up > 0 ? seg : seg + 1, high = up > 0 ? seg + 1 : seg;
                    if (Math.Abs(path.S[low] - path.S[End]) > MouthReach) break;
                    Vec2 l0 = path.Left(seg), r0 = path.Right(seg), l1 = path.Left(seg + 1), r1 = path.Right(seg + 1);
                    if (Math.Min(Math.Min(Off(l0), Off(r0)), Math.Min(Off(l1), Off(r1))) >= MouthEase) break;
                    _easedFrom = Math.Min(_easedFrom, seg);
                    _easedTo = Math.Max(_easedTo, seg);
                    if (_leftStartSegment < 0 && FirstBeyond(path.Left(low), path.Left(high), out _leftStart, out _leftDown)) _leftStartSegment = seg;
                    if (_rightStartSegment < 0 && FirstBeyond(path.Right(low), path.Right(high), out _rightStart, out _rightDown)) _rightStartSegment = seg;
                    Vec2[] corners = { l0, r0, r1, l1 };
                    for (int e = 0; e < 4; e++)
                    {
                        Vec2 p = corners[e], q = corners[(e + 1) % 4];
                        double op = Off(p), oq = Off(q);
                        if (Math.Abs(op) < 1e-6) Reach(p, ref alongFrom, ref alongTo);
                        if ((op < 0.0) != (oq < 0.0) && Math.Abs(op - oq) > 1e-12) Reach(p + (q - p) * (op / (op - oq)), ref alongFrom, ref alongTo);
                    }
                }
                if (alongTo - alongFrom > OnTheKerbLine)
                {
                    Vec2 a = Kerb + street.Dir * alongFrom, b = Kerb + street.Dir * alongTo;
                    Mouth = new[] { a - Out * MouthStripIn, b - Out * MouthStripIn, b + Out * MouthStripOut, a + Out * MouthStripOut };
                    if (PlanMath.SignedArea(Mouth) < 0.0) Array.Reverse(Mouth);
                }
            }

            /// <summary>How far a point is out beyond the kerb line on the ramp's side, metres (less than 0: over the carriageway).</summary>
            public double Off(Vec2 p) => Vec2.Dot(p - Kerb, Out);

            /// <summary>Whether a segment is eased into the street: laid by <see cref="BuildRampMouth"/>.</summary>
            public bool Eased(int seg) => seg >= _easedFrom && seg <= _easedTo;

            /// <summary>The running surface's height as drawn, at the middle of a sample and at its edges.</summary>
            public double Top(int i) => _top[i];

            public double TopLeft(int i) => Path.Tilt == null ? _top[i] : _top[i] + Path.Tilt[i] * Path.HalfLeft[i];

            public double TopRight(int i) => Path.Tilt == null ? _top[i] : _top[i] - Path.Tilt[i] * Path.HalfRight[i];

            /// <summary>
            /// The running surface as drawn at a point of segment <paramref name="seg"/>: the plane of whichever of its two triangles the point is
            /// over (as ViaductPath.TopAt), eased where it is near the kerb line onto the road's edge as drawn opposite the point.
            /// </summary>
            public double Surface(int seg, Vec2 p)
            {
                Vec2 l0 = Path.Left(seg), r0 = Path.Right(seg), l1 = Path.Left(seg + 1), r1 = Path.Right(seg + 1);
                double first = PlaneAt(l0, r0, r1, TopLeft(seg), TopRight(seg), TopRight(seg + 1), p, out double inFirst);
                double second = PlaneAt(l0, r1, l1, TopLeft(seg), TopRight(seg + 1), TopLeft(seg + 1), p, out double inSecond);
                double deck = inFirst >= inSecond ? first : second;
                if (!Eased(seg)) return deck;
                double off = Off(p);
                double ease = RoadGrading.Fade(off / MouthEase);
                if (ease <= 0.0) return deck;
                double road = DrawnRoadAt(_plan, _street.Edge.Id, p - Out * off);
                return deck + (road - deck) * ease;
            }

            /// <summary>
            /// The part of a convex polygon beyond the kerb line, without a corner on the straight line between its neighbours: the end of a
            /// ramp that meets its street square lies along the kerb line, a hair's breadth across it, so the cut adds a corner on the end between
            /// its own two, and a cell's fan stood a triangle of no width upright along the road's edge (ramp 77 of the game's city).
            /// </summary>
            public List<Vec2> Beyond(List<Vec2> poly) => Straightened(ClipHalf(poly, Kerb, Out));

            /// <summary>The stretch of a straight edge beyond the kerb line, as fractions along it; false if none.</summary>
            public bool KeptAlong(Vec2 a, Vec2 b, out double from, out double to)
            {
                double oa = Off(a), ob = Off(b);
                from = 0.0;
                to = 1.0;
                if (oa < 0.0 && ob < 0.0) return false;
                if (oa < 0.0) from = oa / (oa - ob);
                else if (ob < 0.0) to = oa / (oa - ob);
                return to - from > 1e-9;
            }

            /// <summary>
            /// Whether a point lies past the foot's end line by no more than <paramref name="reach"/>, across it no wider than the ramp and that
            /// again: where a ramp meets its street at a slant, the pavement beside its end, which the footprint grown sideways does not reach.
            /// </summary>
            public bool PastTheEnd(Vec2 p, double reach)
            {
                Vec2 d = p - Path.P[End];
                double beyond = Vec2.Dot(d, _endOut), across = Vec2.Dot(d, Path.N[End]);
                return beyond >= 0.0 && beyond <= reach && across <= Path.HalfLeft[End] + reach && across >= -(Path.HalfRight[End] + reach);
            }

            /// <summary>The same place as <see cref="PastTheEnd(Vec2, double)"/>, as a polygon.</summary>
            public Vec2[] PastTheEnd(double reach)
            {
                Vec2 left = Path.P[End] + Path.N[End] * (Path.HalfLeft[End] + reach), right = Path.P[End] - Path.N[End] * (Path.HalfRight[End] + reach);
                return new[] { left, right, right + _endOut * reach, left + _endOut * reach };
            }

            /// <summary>Where the parapet on one side begins: on segment <paramref name="seg"/>, false if it begins on another.</summary>
            public bool ParapetStartsOn(int seg, bool left, out Vec2 at, out Vec2 down)
            {
                at = left ? _leftStart : _rightStart;
                down = left ? _leftDown : _rightDown;
                return seg == (left ? _leftStartSegment : _rightStartSegment);
            }

            /// <summary>The first point of an edge walked up the ramp (from <paramref name="low"/>) that is beyond the kerb line, and the way back down.</summary>
            private bool FirstBeyond(Vec2 low, Vec2 high, out Vec2 at, out Vec2 down)
            {
                double ol = Off(low), oh = Off(high);
                down = (low - high).Normalized;
                at = low;
                if (ol >= 0.0) return true;
                if (oh < 0.0) return false;
                at = low + (high - low) * (ol / (ol - oh));
                return true;
            }

            private void Reach(Vec2 p, ref double from, ref double to)
            {
                double along = Vec2.Dot(p - Kerb, _street.Dir);
                from = Math.Min(from, along);
                to = Math.Max(to, along);
            }
        }

        /// <summary>A corner of a polygon this near the straight line between its neighbours is none, metres.</summary>
        private const double NoCorner = 1e-4;

        /// <summary>A convex polygon without its corners that lie on the straight line between their neighbours; fewer than three when it has no width.</summary>
        private static List<Vec2> Straightened(List<Vec2> poly)
        {
            bool removed = true;
            while (removed && poly.Count >= 3)
            {
                removed = false;
                for (int i = 0; i < poly.Count; i++)
                {
                    Vec2 previous = poly[(i + poly.Count - 1) % poly.Count], next = poly[(i + 1) % poly.Count];
                    Vec2 span = next - previous;
                    double length = span.Length;
                    double off = length < NoCorner ? (poly[i] - previous).Length : Math.Abs(Vec2.Cross(span, poly[i] - previous)) / length;
                    if (off >= NoCorner) continue;
                    poly.RemoveAt(i);
                    removed = true;
                    break;
                }
            }
            return poly;
        }

        /// <summary>The height on the plane through a triangle's corners at a point, and how far inside the triangle the point is (its least barycentric weight).</summary>
        private static double PlaneAt(Vec2 a, Vec2 b, Vec2 c, double ha, double hb, double hc, Vec2 p, out double inside)
        {
            double det = (b.Y - c.Y) * (a.X - c.X) + (c.X - b.X) * (a.Y - c.Y);
            if (Math.Abs(det) < 1e-12)
            {
                inside = double.NegativeInfinity;
                return (ha + hb + hc) / 3.0;
            }
            double wa = ((b.Y - c.Y) * (p.X - c.X) + (c.X - b.X) * (p.Y - c.Y)) / det;
            double wb = ((c.Y - a.Y) * (p.X - c.X) + (a.X - c.X) * (p.Y - c.Y)) / det;
            double wc = 1.0 - wa - wb;
            inside = Math.Min(wa, Math.Min(wb, wc));
            return wa * ha + wb * hb + wc * hc;
        }

        private sealed partial class Context
        {
            /// <summary>The decks lying low in this chunk (<see cref="LowDeckOverPaving"/>), each segment's footprint counter-clockwise: the ground is cut from them.</summary>
            public readonly List<Vec2[]> LowDecks = new List<Vec2[]>();

            /// <summary>
            /// The cells of ramps' mouths whose eased surface lies low though their deck does not (<see cref="LowMouthCells"/>): the paving is cut
            /// from them, the ground under them not, being lower than the surface there.
            /// </summary>
            public readonly List<Vec2[]> LowMouths = new List<Vec2[]>();

            /// <summary>The paving, the kerb and the drives are cut from these: <see cref="LowDecks"/> and <see cref="LowMouths"/>, once both are found.</summary>
            public List<Vec2[]> UnderTheDecks
            {
                get
                {
                    if (LowMouths.Count == 0) return LowDecks;
                    if (_underTheDecks == null)
                    {
                        _underTheDecks = new List<Vec2[]>(LowDecks);
                        _underTheDecks.AddRange(LowMouths);
                    }
                    return _underTheDecks;
                }
            }

            private List<Vec2[]> _underTheDecks;

            /// <summary>The segments things are kept off: those lying low, and a ramp's segments eased into its street.</summary>
            public readonly List<(ViaductPath Path, int Seg)> LowSegments = new List<(ViaductPath Path, int Seg)>();

            /// <summary>The strips across the ramps' mouths here (<see cref="RampFoot.Mouth"/>): the kerb is not drawn in them.</summary>
            public readonly List<Vec2[]> Mouths = new List<Vec2[]>();

            /// <summary>The ramps' feet whose end lies within <see cref="StandClear"/> of this chunk, wherever their segments are filed.</summary>
            public readonly List<RampFoot> FootEnds = new List<RampFoot>();

            private Dictionary<int, RampFoot> _feet;

            /// <summary>The foot of a ramp that meets a street; null for any other deck.</summary>
            public RampFoot FootOf(ViaductPath path)
            {
                if (path.StreetEdge < 0 || path.Kind == ViaductKind.Mainline) return null;
                if (_feet != null && _feet.TryGetValue(path.Id, out RampFoot known)) return known;
                EdgeGeometry street = Plan.Geometry.Edges[path.StreetEdge];
                RampFoot foot = street == null || path.Count < 2 ? null : new RampFoot(Plan, path, street);
                (_feet ?? (_feet = new Dictionary<int, RampFoot>())).Add(path.Id, foot);
                if (foot?.Mouth != null)
                {
                    Bounds(foot.Mouth, out double x0, out double z0, out double x1, out double z1);
                    if (Rect.Overlaps(x0, z0, x1, z1)) Mouths.Add(foot.Mouth);
                }
                return foot;
            }

            /// <summary>Whether a point lies on a deck lying low here or a ramp's mouth, or within <paramref name="reach"/> of one.</summary>
            public bool OnALowDeck(Vec2 p, double reach)
            {
                for (int i = 0; i < LowSegments.Count; i++)
                {
                    if (LowSegments[i].Path.FootprintContains(LowSegments[i].Seg, reach, p)) return true;
                }
                for (int i = 0; i < FootEnds.Count; i++)
                {
                    if (FootEnds[i].PastTheEnd(p, reach)) return true;
                }
                return false;
            }
        }

        /// <summary>The running surface's heights as drawn at a deck segment's four corners: a ramp's as its foot sets them (<see cref="RampFoot"/>).</summary>
        private static void DeckHeights(Context ctx, ViaductPath path, int i, out double left0, out double right0, out double left1, out double right1)
        {
            RampFoot foot = ctx.FootOf(path);
            left0 = foot != null ? foot.TopLeft(i) : path.TopLeft(i);
            right0 = foot != null ? foot.TopRight(i) : path.TopRight(i);
            left1 = foot != null ? foot.TopLeft(i + 1) : path.TopLeft(i + 1);
            right1 = foot != null ? foot.TopRight(i + 1) : path.TopRight(i + 1);
        }

        /// <summary>Whether a deck's surface at a point of it is within <see cref="LowDeckOverPaving"/> of the paving's height there.</summary>
        private static bool LyingLow(PlanWorld plan, Vec2 p, double top) => top - (plan.GroundHeight(p.X, p.Y) + RoadLift + KerbHeight) < LowDeckOverPaving;

        /// <summary>
        /// The decks lying low in this chunk, and the feet of the ramps here (<see cref="Context.LowDecks"/>, <see cref="Context.FootOf"/>): the ground,
        /// the paving and the yards are cut away under each such segment, exactly along its edges, and the paving under the low part of a ramp's
        /// mouth (<see cref="Context.LowMouths"/>). The paving lay within a few centimetres of a ramp beside its street and flickered (owner,
        /// 2026-12-01: "still seeing floor textures clipping on eachother"); the ground was left under the ramps, and inside a block it is laid in
        /// its paving's looks, so where a ramp dipped under it the block's slabs and earth lay over the roadway (owner, 2026-12-03, ramp 65 of the
        /// game's city).
        /// </summary>
        private static void RampDecksHere(Context ctx, int chunkX, int chunkY)
        {
            PlanWorld plan = ctx.Plan;
            ExpresswayNetwork xw = plan.Data.Expressways;
            foreach (int id in plan.ViaductSegmentsIn(chunkX, chunkY))
            {
                (int pathId, int seg) = plan.ViaductSegments[id];
                ViaductPath path = xw.Paths[pathId];
                DeckHeights(ctx, path, seg, out double left0, out double right0, out double left1, out double right1);
                Vec2 l0 = path.Left(seg), r0 = path.Right(seg), l1 = path.Left(seg + 1), r1 = path.Right(seg + 1);
                if (!LyingLow(plan, l0, left0) && !LyingLow(plan, r0, right0) && !LyingLow(plan, l1, left1) && !LyingLow(plan, r1, right1))
                {
                    // A ramp's mouth comes down to the road's edge however high its deck stands over the ground beside it.
                    RampFoot foot = ctx.FootOf(path);
                    if (foot == null || !foot.Eased(seg)) continue;
                    ctx.LowSegments.Add((path, seg));
                    LowMouthCells(ctx, foot, seg);
                    continue;
                }
                var quad = new[] { l0, r0, r1, l1 };
                if (PlanMath.SignedArea(quad) < 0.0) Array.Reverse(quad);
                if (!Convex(quad)) continue;
                ctx.LowDecks.Add(quad);
                ctx.LowSegments.Add((path, seg));
            }

            // The plan files a segment by its footprint grown sideways only, so the pavement past a foot's end can lie in a chunk that does not
            // list it: the neighbours' lists too, so whichever chunk draws a thing there clears it alike.
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    foreach (int id in plan.ViaductSegmentsIn(chunkX + dx, chunkY + dy))
                    {
                        (int pathId, int seg) = plan.ViaductSegments[id];
                        ViaductPath path = xw.Paths[pathId];
                        if (path.StreetEdge < 0 || seg != (path.StreetAtEnd ? path.Count - 2 : 0)) continue;
                        RampFoot foot = ctx.FootOf(path);
                        if (foot == null || ctx.FootEnds.Contains(foot)) continue;
                        Bounds(foot.PastTheEnd(StandClear), out double x0, out double z0, out double x1, out double z1);
                        if (ctx.Rect.Overlaps(x0, z0, x1, z1)) ctx.FootEnds.Add(foot);
                    }
                }
            }
        }

        /// <summary>
        /// The cells of a ramp's mouth, segment <paramref name="i"/>, whose eased surface lies low though the deck does not, into
        /// <see cref="Context.LowMouths"/>: a slanted ramp whose street falls away under its mouth is eased down onto the road's edge, below the
        /// paving beside it, which lay over its roadway (ramp 88 of seed 45678679). The surface rises from the road's edge, so a cell lies low
        /// wherever a corner of it does.
        /// </summary>
        private static void LowMouthCells(Context ctx, RampFoot foot, int i)
        {
            ViaductPath path = foot.Path;
            Vec2 l0 = path.Left(i), r0 = path.Right(i), l1 = path.Left(i + 1), r1 = path.Right(i + 1);
            int along = MouthCellsAlong(l0, r0, l1, r1);
            for (int a = 0; a < along; a++)
            {
                for (int b = 0; b < MouthCellsAcross; b++)
                {
                    List<Vec2> cell = MouthCellAt(l0, r0, l1, r1, along, a, b);
                    Bounds(cell, out double mx, out double mz, out double Mx, out double Mz);
                    if (!ctx.Rect.Overlaps(mx, mz, Mx, Mz)) continue;
                    List<Vec2> beyond = foot.Beyond(cell);
                    if (beyond.Count < 3) continue;
                    bool low = false;
                    foreach (Vec2 p in beyond) low |= LyingLow(ctx.Plan, p, foot.Surface(i, p));
                    if (!low) continue;
                    Vec2[] poly = beyond.ToArray();
                    if (PlanMath.SignedArea(poly) < 0.0) Array.Reverse(poly);
                    if (Convex(poly)) ctx.LowMouths.Add(poly);
                }
            }
        }

        /// <summary>How many cells long a segment of a ramp's mouth is laid in (<see cref="MouthCell"/>).</summary>
        private static int MouthCellsAlong(Vec2 l0, Vec2 r0, Vec2 l1, Vec2 r1) =>
            Math.Max(1, (int)Math.Ceiling(Math.Max((l1 - l0).Length, (r1 - r0).Length) / MouthCell));

        /// <summary>Cell <paramref name="a"/> of <paramref name="along"/> along a segment of a ramp's mouth, <paramref name="b"/> across from its left edge.</summary>
        private static List<Vec2> MouthCellAt(Vec2 l0, Vec2 r0, Vec2 l1, Vec2 r1, int along, int a, int b)
        {
            double u0 = (double)a / along, u1 = (double)(a + 1) / along;
            double v0 = (double)b / MouthCellsAcross, v1 = (double)(b + 1) / MouthCellsAcross;
            return new List<Vec2> { InSegment(l0, r0, l1, r1, u0, v0), InSegment(l0, r0, l1, r1, u1, v0), InSegment(l0, r0, l1, r1, u1, v1), InSegment(l0, r0, l1, r1, u0, v1) };
        }

        private static bool Convex(Vec2[] poly)
        {
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                if (Vec2.Cross(poly[(i + 1) % n] - poly[i], poly[(i + 2) % n] - poly[(i + 1) % n]) < -1e-9) return false;
            }
            return true;
        }

        /// <summary>
        /// Where the street's lights and furniture may not stand: wherever the paving is cut, the plan's kerb cut at each ramp's foot, near any
        /// deck lying low or a ramp's mouth, and on the pavement past a ramp's end (a tree's grate stood a third of a metre over ramp 49's
        /// roadway, at its end).
        /// </summary>
        private static List<Vec2[]> StandClearOf(Context ctx, int chunkX, int chunkY, List<Vec2[]> pavingCuts)
        {
            List<Vec2[]> kerbCuts = KerbCuts(ctx, chunkX, chunkY);
            if (kerbCuts.Count == 0 && ctx.LowSegments.Count == 0 && ctx.FootEnds.Count == 0) return pavingCuts;
            var clear = new List<Vec2[]>(pavingCuts.Count + kerbCuts.Count + ctx.LowSegments.Count + ctx.FootEnds.Count);
            clear.AddRange(pavingCuts);
            clear.AddRange(kerbCuts);
            foreach ((ViaductPath path, int seg) in ctx.LowSegments)
            {
                clear.Add(path.Footprint(seg, StandClear));
            }
            foreach (RampFoot foot in ctx.FootEnds)
            {
                clear.Add(foot.PastTheEnd(StandClear));
            }
            return clear;
        }

        /// <summary>
        /// A segment of a ramp eased into its street (<see cref="RampFoot.Eased"/>): its surface in cells beyond the kerb line, each corner on the
        /// eased surface; its edges' sides and parapets beyond the kerb line, a parapet's end closed where it begins; across its foot's end where
        /// that lies off the kerb line, a side down to the ground; its lines. The kerb line itself is the road's edge: the two surfaces meet there.
        /// </summary>
        private static void BuildRampMouth(Context ctx, RampFoot foot, int i, MeshBuffer ground, MeshBuffer pavement, MeshBuffer guardRail,
            MeshBuffer white, float step)
        {
            ViaductPath path = foot.Path;
            Vec2 l0 = path.Left(i), r0 = path.Right(i), l1 = path.Left(i + 1), r1 = path.Right(i + 1);
            float slab = (float)path.Slab;
            Vec2 mid = (path.P[i] + path.P[i + 1]) * 0.5;
            bool viaduct = Math.Min(foot.Top(i), foot.Top(i + 1)) - slab - ctx.Plan.GroundHeight(mid.X, mid.Y) > EmbankmentBelow;
            Func<double, double, double> surface = (x, z) => foot.Surface(i, new Vec2(x, z));
            Func<double, double, double> underside = (x, z) => foot.Surface(i, new Vec2(x, z)) - slab;

            ground.Look = ExpresswayAsphalt(path.Id);
            pavement.Look = DeckConcrete;
            int along = MouthCellsAlong(l0, r0, l1, r1);
            for (int a = 0; a < along; a++)
            {
                for (int b = 0; b < MouthCellsAcross; b++)
                {
                    List<Vec2> cell = MouthCellAt(l0, r0, l1, r1, along, a, b);
                    Bounds(cell, out double mx, out double mz, out double Mx, out double Mz);
                    if (!ctx.Rect.Overlaps(mx, mz, Mx, Mz)) continue;
                    List<Vec2> beyond = foot.Beyond(cell);
                    if (beyond.Count < 3) continue;
                    List<Vec2> clipped = Clip(beyond, ctx.Rect);
                    Fan(ctx, ground, clipped, surface);
                    if (viaduct)
                    {
                        Fan(ctx, pavement, clipped, underside, up: false);
                    }
                }
            }

            // Each edge in the pieces the cells meet it in, from where it leaves the carriageway.
            Vec2 nl = (path.N[i] + path.N[i + 1]).Normalized;
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                Vec2 e0 = left ? l0 : r0, e1 = left ? l1 : r1;
                var outward = new Vector3((float)(left ? nl.X : -nl.X), 0.0f, (float)(left ? nl.Y : -nl.Y));
                bool parapet = guardRail != null && (left ? path.ParapetLeft[i] : path.ParapetRight[i]);
                if (!foot.KeptAlong(e0, e1, out double from, out double to)) continue;
                double start = from;
                for (int k = 1; k <= along && start < to - 1e-9; k++)
                {
                    double end = Math.Min(to, (double)k / along);
                    if (end <= start + 1e-9) continue;
                    Vec2 pa = e0 + (e1 - e0) * start, pb = e0 + (e1 - e0) * end;
                    double ha = foot.Surface(i, pa), hb = foot.Surface(i, pb);
                    AddSlabEdge(ctx, pavement, parapet ? guardRail : null, pa, pb, outward, AlongEdge(pa, pb, ha, hb), slab, DeckParapet, DeckParapetThickness, !viaduct);
                    double over = parapet ? DeckParapet : 0.0;
                    RetainingFace(ctx, pavement, pa, pb, ha + over, hb + over, -outward, step);
                    start = end;
                }
                if (parapet && foot.ParapetStartsOn(i, left, out Vec2 at, out Vec2 down))
                {
                    ParapetEnd(ctx, guardRail, at, outward, down, foot.Surface(i, at));
                }
            }

            // The foot's end, where it lies off the kerb line (a ramp that meets its street at a slant ends across the pavement).
            if (i == foot.FootSegment)
            {
                Vec2 el = path.Left(foot.End), er = path.Right(foot.End);
                if (foot.KeptAlong(el, er, out double from, out double to)
                    && Math.Max(foot.Off(el + (er - el) * from), foot.Off(el + (er - el) * to)) > OnTheKerbLine)
                {
                    var outward = new Vector3((float)foot.DownRamp.X, 0.0f, (float)foot.DownRamp.Y);
                    double start = from;
                    for (int k = 1; k <= MouthCellsAcross && start < to - 1e-9; k++)
                    {
                        double end = Math.Min(to, (double)k / MouthCellsAcross);
                        if (end <= start + 1e-9) continue;
                        Vec2 pa = el + (er - el) * start, pb = el + (er - el) * end;
                        double ha = foot.Surface(i, pa), hb = foot.Surface(i, pb);
                        AddSlabEdge(ctx, pavement, null, pa, pb, outward, AlongEdge(pa, pb, ha, hb), slab, 0.0f, 0.0f, true);
                        RetainingFace(ctx, pavement, pa, pb, ha, hb, -outward, step);
                        start = end;
                    }
                }
            }

            RampLines(ctx, white, path, i, p => foot.Surface(i, p) + PaintLift, foot);
        }

        /// <summary>A point of a deck segment's quadrilateral: <paramref name="u"/> along it from sample i to i + 1, <paramref name="v"/> across from its left edge.</summary>
        private static Vec2 InSegment(Vec2 l0, Vec2 r0, Vec2 l1, Vec2 r1, double u, double v)
        {
            Vec2 left = l0 + (l1 - l0) * u, right = r0 + (r1 - r0) * u;
            return left + (right - left) * v;
        }

        /// <summary>
        /// A face up from a deck's edge to what is laid beside it where that stands over the deck (a ramp cut into a slope, the pavement beside a
        /// ramp's mouth), facing the deck: in pieces, one for each thing laid along the edge (<see cref="LaidAt"/>), each up to its own height.
        /// Over a parapet it rises from the parapet's top: a bank can stand higher than that, and showed the sky under the ground between them
        /// (ramp 56 of seed 45678679, in a cutting 2.7 m deep at one edge).
        /// </summary>
        private static void RetainingFace(Context ctx, MeshBuffer buffer, Vec2 a, Vec2 b, double ha, double hb, Vector3 facing, float step)
        {
            List<double> changes = LaidChanges(ctx.Plan, a, b);
            for (int k = 0; k + 1 < changes.Count; k++)
            {
                double t0 = changes[k], t1 = changes[k + 1];
                if (t1 - t0 < 1e-9) continue;
                Vec2 p = a + (b - a) * t0, q = a + (b - a) * t1;
                Beside laid = LaidAt(ctx.Plan, a + (b - a) * ((t0 + t1) * 0.5), out CarParkEntrance drive);
                RetainingPiece(ctx, buffer, p, q, ha + (hb - ha) * t0, ha + (hb - ha) * t1, LaidHeight(ctx, laid, drive, p, step), LaidHeight(ctx, laid, drive, q, step), facing);
            }
        }

        private static void RetainingPiece(Context ctx, MeshBuffer buffer, Vec2 a, Vec2 b, double ha, double hb, double bankA, double bankB, Vector3 facing)
        {
            if (bankA - ha < 0.005 && bankB - hb < 0.005) return;
            if (!ClipSegment(a, b, ctx.Rect, out Vec2 ka, out Vec2 kb) || (kb - ka).Length < 1e-6) return;
            double length = Math.Max(1e-9, (b - a).Length);
            double ta = (ka - a).Length / length, tb = (kb - a).Length / length;
            double lowA = ha + (hb - ha) * ta, lowB = ha + (hb - ha) * tb;
            double topA = Math.Max(lowA, bankA + (bankB - bankA) * ta), topB = Math.Max(lowB, bankA + (bankB - bankA) * tb);
            float len = (float)(kb - ka).Length;
            buffer.AddQuad(ctx.Local(ka.X, lowA, ka.Y), ctx.Local(kb.X, lowB, kb.Y), ctx.Local(kb.X, topB, kb.Y), ctx.Local(ka.X, topA, ka.Y), facing,
                new Vector2(0, 0), new Vector2(len, 0), new Vector2(len, (float)(topB - lowB)), new Vector2(0, (float)(topA - lowA)));
            // And from behind: the paving and the ground beside it run straight between their own corners, which a distant chunk lays 8 m apart,
            // so the face can stand a little over them, and is seen from that side.
            buffer.AddQuad(ctx.Local(kb.X, lowB, kb.Y), ctx.Local(ka.X, lowA, ka.Y), ctx.Local(ka.X, topA, ka.Y), ctx.Local(kb.X, topB, kb.Y), -facing,
                new Vector2(0, 0), new Vector2(len, 0), new Vector2(len, (float)(topA - lowA)), new Vector2(0, (float)(topB - lowB)));
        }

        /// <summary>What is laid beside a deck lying low: it decides how high the face up from the deck's edge rises.</summary>
        private enum Beside { Terrain, Paving, Drive }

        /// <summary>
        /// What the chunk lays at a point: a car park's drive, sloping from the paving down to the road; a block's pavement between its kerb and
        /// its inside, or a paved block's inside and yards, all at the paving's height (a paved inside where it reaches past the kerb line, as
        /// block 13 of the game's city does by ramp 47's foot, too); else the bare terrain (an unpaved block's inside, the land by an
        /// interchange). Ramp 48 of the game's city ends across bare ground with a drive on it: a face up to the paving's height stood there,
        /// over nothing, seen from behind.
        /// </summary>
        private static Beside LaidAt(PlanWorld plan, Vec2 p, out CarParkEntrance drive)
        {
            drive = default;
            List<int> blocks = plan.BlocksIn(PlanWorld.ChunkOf(p.X), PlanWorld.ChunkOf(p.Y));
            foreach (int b in blocks)
            {
                if (!HasDrives(plan.Data.Blocks[b])) continue;
                foreach (GroundPatch patch in BlockGrounds.For(plan, b))
                {
                    foreach (CarParkEntrance way in patch.Entrances)
                    {
                        Vec2[] poly = way.Drive(BlockGrounds.DrivePastKerb);
                        if (poly == null || !PlanMath.PointInPolygon(p, poly)) continue;
                        drive = way;
                        return Beside.Drive;
                    }
                }
            }
            foreach (int b in blocks)
            {
                PlanBlock block = plan.Data.Blocks[b];
                if (block.Outer == null || block.Inner == null) continue;
                bool inside = PlanMath.PointInPolygon(p, block.Inner);
                if (inside) return block.Paved ? Beside.Paving : Beside.Terrain;
                if (PlanMath.PointInPolygon(p, block.Outer)) return Beside.Paving;
            }
            return Beside.Terrain;
        }

        /// <summary>Whether a block lays drives into its car parks (as <see cref="CarParkDrivesHere"/> asks).</summary>
        private static bool HasDrives(PlanBlock block) => block.Paved && !block.Plaza && !block.Mall;

        private static double LaidHeight(Context ctx, Beside laid, CarParkEntrance drive, Vec2 p, float step)
        {
            switch (laid)
            {
                case Beside.Drive: return DriveHeight(ctx.Plan, drive, p.X, p.Y);
                case Beside.Paving: return ctx.Plan.GroundHeight(p.X, p.Y) + RoadLift + KerbHeight;
                default: return TerrainMeshHeight(ctx, p.X, p.Y, step);
            }
        }

        /// <summary>
        /// Where along a straight edge what is laid beside it can change (<see cref="LaidAt"/>), as fractions in order, 0 and 1 among them: where
        /// it crosses a block's outline, its paving's inner edge or a drive. From the plan alone, so the chunks on both sides of a border agree.
        /// </summary>
        private static List<double> LaidChanges(PlanWorld plan, Vec2 a, Vec2 b)
        {
            var changes = new List<double> { 0.0, 1.0 };
            int ca = PlanWorld.ChunkOf(a.X), za = PlanWorld.ChunkOf(a.Y), cb = PlanWorld.ChunkOf(b.X), zb = PlanWorld.ChunkOf(b.Y);
            for (int cz = Math.Min(za, zb); cz <= Math.Max(za, zb); cz++)
            {
                for (int cx = Math.Min(ca, cb); cx <= Math.Max(ca, cb); cx++)
                {
                    foreach (int i in plan.BlocksIn(cx, cz))
                    {
                        PlanBlock block = plan.Data.Blocks[i];
                        Crossings(a, b, block.Outer, changes);
                        Crossings(a, b, block.Inner, changes);
                        if (!HasDrives(block)) continue;
                        foreach (GroundPatch patch in BlockGrounds.For(plan, i))
                        {
                            foreach (CarParkEntrance way in patch.Entrances)
                            {
                                Crossings(a, b, way.Drive(BlockGrounds.DrivePastKerb), changes);
                            }
                        }
                    }
                }
            }
            changes.Sort();
            return changes;
        }

        private static void Crossings(Vec2 a, Vec2 b, IList<Vec2> poly, List<double> into)
        {
            if (poly == null) return;
            for (int e = 0; e < poly.Count; e++)
            {
                if (PlanMath.SegmentIntersect(a, b, poly[e], poly[(e + 1) % poly.Count], out double t, out _) && t > 0.0 && t < 1.0) into.Add(t);
            }
        }

        /// <summary>The end of a parapet where it begins, across from its outer face to its inner one, facing down the ramp.</summary>
        private static void ParapetEnd(Context ctx, MeshBuffer guardRail, Vec2 at, Vector3 outward, Vec2 down, double height)
        {
            if (!ctx.Contains(at)) return;
            Vec2 inner = at - new Vec2(outward.x, outward.z) * DeckParapetThickness;
            guardRail.AddQuad(ctx.Local(at.X, height, at.Y), ctx.Local(inner.X, height, inner.Y), ctx.Local(inner.X, height + DeckParapet, inner.Y),
                ctx.Local(at.X, height + DeckParapet, at.Y), new Vector3((float)down.X, 0.0f, (float)down.Y),
                new Vector2(0, 0), new Vector2(DeckParapetThickness, 0), new Vector2(DeckParapetThickness, DeckParapet), new Vector2(0, DeckParapet));
        }

        /// <summary>A stripe of paint as the other StripeAlong lays it, only the part beyond a ramp's kerb line where one is given.</summary>
        private static void StripeAlong(Context ctx, MeshBuffer buffer, Vec2 pa, Vec2 pb, Vec2 perp, double halfWidth, Func<double, double, double> height, RampFoot mouth)
        {
            if (mouth == null)
            {
                StripeAlong(ctx, buffer, pa, pb, perp, halfWidth, height);
                return;
            }
            var quad = new List<Vec2> { pa + perp * halfWidth, pb + perp * halfWidth, pb - perp * halfWidth, pa - perp * halfWidth };
            Bounds(quad, out double mx, out double mz, out double Mx, out double Mz);
            if (!ctx.Rect.Overlaps(mx, mz, Mx, Mz)) return;
            List<Vec2> beyond = mouth.Beyond(quad);
            if (beyond.Count < 3) return;
            Fan(ctx, buffer, Clip(beyond, ctx.Rect), (x, z) => height(x, z) + PaintLift);
        }
    }
}
