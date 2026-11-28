using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHERE THE BODY'S SKIN LIES IN THE PAINT ATLAS, SINCE 2026-11-27 (owner: "the paint brush appears stretched on certain parts of the body
    /// like the feet or around the armpits"). Each part keeps its row and its cylindrical unwrap (PaintAtlas: u the angle round the limb, v
    /// along it), but two things the old unwrap could not hold are laid out properly:
    ///
    /// * A LIMB'S ENDS. Past each end of its axis the old v asymptoted on how far along the axis a point lay, so a flat end -- the sole, the top
    ///   of the shoulders, the crotch -- had one v all over and came out as a fan of slivers from its middle: a single texel ran right across a
    ///   sole, and a dab of paint was a wedge. Now a point past an end is placed by how far it lies in from the end's rim
    ///   (<see cref="CapMeasure"/>): rings round the end, so the end has area in the atlas.
    /// * THE FOOT. A foot points forward from the ankle, its top and its sole one above the other, so no measure round the leg's axis can tell
    ///   them apart. It has a section of the leg's row of its own, unwrapped round its own axis from the heel to the toe: the sole is a band.
    ///
    /// The slices of a row (the start's cap, the limb, the end's cap, the foot) are sized to how much skin each spans, so a texel is about as
    /// long everywhere along it. Measured off the body's own surface (<see cref="Measure"/>), when the body mesh is built (FusedBodyMesh.Unwrap).
    /// Paint saved in the old layout is carried over (PaintLayoutUpgrade).
    /// </summary>
    public sealed class PaintLayout
    {
        /// <summary>The layout's number, written with saved paint (BodyPaint.Encode); paint without it is the old layout, 1.</summary>
        public const int Version = 2;

        /// <summary>
        /// How much a step up an end may count against a step in toward its middle (<see cref="CapMeasure"/>), gentlest first. Where an end
        /// bulges out before it curls in (the shoulder over the arm's root), a step up must count for more than the step out, or two places
        /// would share a texel: each end takes the gentlest that folds none of its skin over (<see cref="Measure"/>).
        /// </summary>
        public static readonly float[] RiseWeights = { 1.0f, 1.5f, 2.0f, 3.0f, 4.0f, 6.0f };

        /// <summary>The share of an end's skin that may lie folded over for its rise weight to be taken.</summary>
        public const float FoldedShare = 0.005f;

        /// <summary>How many directions round an end its rim is measured in.</summary>
        public const int RimDirections = 96;

        /// <summary>The share of an end's slice its measured skin fills; the rest is room for the odd point past the furthest measured.</summary>
        public const float CapFill = 0.95f;

        /// <summary>No slice is thinner than this share of its row.</summary>
        public const float LeastSlice = 0.04f;

        /// <summary>One end of a limb (or of a foot): how far out its rim lies in each direction, its rise weight, how deep its measure runs and how much skin it spans.</summary>
        private sealed class Cap
        {
            public readonly float[] Rim = new float[RimDirections];
            public float Weight = 1.0f;
            public float Deepest;
            public float Span;

            public float RimAt(float theta)
            {
                float at = (theta / (Mathf.PI * 2.0f) + 0.5f) * RimDirections;
                int a = ((Mathf.FloorToInt(at) % RimDirections) + RimDirections) % RimDirections;
                int b = (a + 1) % RimDirections;
                return Mathf.Max(Rim[a], Rim[b]);
            }

            public float Measure(float rise, float theta, float off) => CapMeasure(rise, RimAt(theta), off, Weight);
        }

        /// <summary>A cylindrical unwrap between two points, with its two ends and the share of its section each piece takes.</summary>
        private sealed class Unwrap
        {
            public readonly Vector3 A;
            public readonly Vector3 Right, Forward, Along;
            public readonly float Length;
            public readonly Cap Start = new Cap(), End = new Cap();
            /// <summary>Where, as a share of the section, the start's cap ends and the end's cap begins.</summary>
            public float BandFrom, BandTo;

            public Unwrap(Vector3 a, Vector3 b)
            {
                A = a;
                Vector3 ab = b - a;
                Length = Mathf.Max(ab.magnitude, 1e-4f);
                Along = ab / Length;
                PaintAtlas.Frame(ab, out Right, out Forward);
            }

            /// <summary>A point's angle round the axis, how far along it (0 at A, 1 at the far end, beyond at the ends), and how far off it.</summary>
            public void Place(Vector3 point, out float theta, out float along, out float off)
            {
                Vector3 fromA = point - A;
                float onAxis = Vector3.Dot(fromA, Along);
                along = onAxis / Length;
                Vector3 radial = fromA - Along * onAxis;
                theta = Mathf.Atan2(Vector3.Dot(radial, Forward), Vector3.Dot(radial, Right));
                off = radial.magnitude;
            }

            /// <summary>How far past an end a point has risen, metres, and which end (null within the limb).</summary>
            public Cap CapOf(float along, out float rise)
            {
                rise = along > 1.0f ? (along - 1.0f) * Length : along < 0.0f ? -along * Length : 0.0f;
                return along > 1.0f ? End : along < 0.0f ? Start : null;
            }

            /// <summary>The share of this unwrap's section a point lies at, and its u.</summary>
            public Vector2 Coordinate(Vector3 point)
            {
                Place(point, out float theta, out float along, out float off);
                float u = theta / (Mathf.PI * 2.0f) + 0.5f;
                Cap cap = CapOf(along, out float rise);
                float t;
                if (cap == End)
                {
                    t = BandTo + (1.0f - BandTo) * Into(End.Measure(rise, theta, off), End.Deepest);
                }
                else if (cap == Start)
                {
                    t = BandFrom * (1.0f - Into(Start.Measure(rise, theta, off), Start.Deepest));
                }
                else
                {
                    t = BandFrom + along * (BandTo - BandFrom);
                }
                return new Vector2(u, t);
            }

            /// <summary>Where a point lies in this unwrap before its slices are sized: u, and how far along (into an end, outward from the limb).</summary>
            public Vector2 Unsized(Vector3 point)
            {
                Place(point, out float theta, out float along, out float off);
                Cap cap = CapOf(along, out float rise);
                float t = cap == End ? Length + cap.Measure(rise, theta, off)
                    : cap == Start ? -cap.Measure(rise, theta, off)
                    : along * Length;
                return new Vector2(theta / (Mathf.PI * 2.0f) + 0.5f, t);
            }
        }

        /// <summary>
        /// How far a point past a limb's end lies into that end: how far it has risen past the end (counted <paramref name="weight"/> times)
        /// plus how far in it lies from the end's rim in its direction. 0 on the rim, growing toward the end's middle however flat the end is.
        /// </summary>
        public static float CapMeasure(float rise, float rim, float off, float weight)
        {
            return Mathf.Max(0.0f, weight * rise + rim - off);
        }

        /// <summary>A cap's measure as a share of its slice: even up to its deepest measured, then easing toward the slice's edge, never on it.</summary>
        private static float Into(float measure, float deepest)
        {
            float share = measure / Mathf.Max(deepest, 1e-4f);
            if (share <= 1.0f)
            {
                return share * CapFill;
            }
            return CapFill + (1.0f - CapFill) * (1.0f - Mathf.Exp(-(share - 1.0f) * 4.0f));
        }

        private sealed class Row
        {
            public Unwrap Limb;
            /// <summary>The foot's unwrap, for a leg's row: its section is the row's last <see cref="FootShare"/>.</summary>
            public Unwrap Foot;
            public float FootShare;
        }

        private readonly Row[] _rows = new Row[PaintAtlas.PartCount];

        /// <summary>Whether a triangle owned by <paramref name="bone"/> is a foot's (its own section of the leg's row).</summary>
        public static bool IsFoot(HumanBodyBones bone) => bone == HumanBodyBones.LeftFoot || bone == HumanBodyBones.RightFoot;

        /// <summary>
        /// The UV for one point on the skin: <paramref name="row"/> is its part's atlas row, <paramref name="foot"/> whether its triangle is a
        /// foot's. The head is not laid out here (HeadMesh maps its own).
        /// </summary>
        public Vector2 Coordinate(Vector3 point, int row, bool foot)
        {
            Row plan = _rows[row];
            float t;
            float u;
            if (foot && plan.Foot != null)
            {
                Vector2 inFoot = plan.Foot.Coordinate(point);
                u = inFoot.x;
                t = (1.0f - plan.FootShare) + inFoot.y * plan.FootShare;
            }
            else
            {
                Vector2 inLimb = plan.Limb.Coordinate(point);
                u = inLimb.x;
                t = inLimb.y * (1.0f - (plan.Foot != null ? plan.FootShare : 0.0f));
            }
            float v0 = (float)row / PaintAtlas.PartCount + PaintAtlas.RowMargin;
            float v1 = (float)(row + 1) / PaintAtlas.PartCount - PaintAtlas.RowMargin;
            return new Vector2(u, v0 + Mathf.Clamp(t, 0.0f, 0.9999f) * (v1 - v0));
        }

        /// <summary>
        /// The layout for this body: each part's ends' rims, rise weights, depths and skin measured off its surface (<paramref name="vertices"/>,
        /// the triangles <paramref name="triangles"/>), each triangle's part and whether it is a foot's given (<paramref name="rows"/>,
        /// <paramref name="feet"/>, one each a triangle), and each row's slices sized to the skin they span.
        /// </summary>
        public static PaintLayout Measure(IReadOnlyList<FusedBodyShape.Segment> segments, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> triangles,
            IReadOnlyList<int> rows, IReadOnlyList<bool> feet)
        {
            var layout = new PaintLayout();
            for (int row = 0; row < PaintAtlas.PartCount; row++)
            {
                HumanBodyBones part = PaintAtlas.Parts[row];
                PaintAtlas.AxisOf(part, out Vector3 a, out Vector3 b);
                layout._rows[row] = new Row { Limb = new Unwrap(a, b) };
                HumanBodyBones footBone = part == HumanBodyBones.LeftUpperLeg ? HumanBodyBones.LeftFoot
                    : part == HumanBodyBones.RightUpperLeg ? HumanBodyBones.RightFoot : HumanBodyBones.LastBone;
                foreach (FusedBodyShape.Segment segment in segments)
                {
                    if (segment.IsFoot && segment.Bone == footBone)
                    {
                        // Heel to toe, half way up the foot: its sole and its top lie either side of it.
                        Vector3 up = segment.Frame * Vector3.up * (segment.Half.y * 0.5f);
                        layout._rows[row].Foot = new Unwrap(segment.A + up, segment.B + up);
                    }
                }
            }

            Unwrap UnwrapOf(int triangle)
            {
                Row plan = layout._rows[rows[triangle]];
                return feet[triangle] && plan.Foot != null ? plan.Foot : plan.Limb;
            }

            // Each end's rim: the furthest out its own skin lies, direction by direction (a rim drawn too far in would leave points it cannot place).
            for (int i = 0; i < triangles.Count; i++)
            {
                Unwrap unwrap = UnwrapOf(i / 3);
                unwrap.Place(vertices[triangles[i]], out float theta, out float along, out float off);
                Cap cap = unwrap.CapOf(along, out float _);
                if (cap != null)
                {
                    int direction = Mathf.Clamp(Mathf.FloorToInt((theta / (Mathf.PI * 2.0f) + 0.5f) * RimDirections), 0, RimDirections - 1);
                    cap.Rim[direction] = Mathf.Max(cap.Rim[direction], off);
                }
            }
            var unwraps = new List<Unwrap>();
            foreach (Row plan in layout._rows)
            {
                unwraps.Add(plan.Limb);
                if (plan.Foot != null)
                {
                    unwraps.Add(plan.Foot);
                }
            }
            foreach (Unwrap unwrap in unwraps)
            {
                FillRims(unwrap.Start);
                FillRims(unwrap.End);
            }

            ChooseRiseWeights(unwraps, UnwrapOf, vertices, triangles);

            // How deep each end's measure runs, and how much skin it spans (the same measure with rises counted once: about the skin's length).
            for (int i = 0; i < triangles.Count; i++)
            {
                Unwrap unwrap = UnwrapOf(i / 3);
                unwrap.Place(vertices[triangles[i]], out float theta, out float along, out float off);
                Cap cap = unwrap.CapOf(along, out float rise);
                if (cap != null)
                {
                    cap.Deepest = Mathf.Max(cap.Deepest, cap.Measure(rise, theta, off));
                    cap.Span = Mathf.Max(cap.Span, CapMeasure(rise, cap.RimAt(theta), off, 1.0f));
                }
            }

            foreach (Row plan in layout._rows)
            {
                float limb = Slice(plan.Limb);
                if (plan.Foot != null)
                {
                    float foot = Slice(plan.Foot);
                    plan.FootShare = Mathf.Max(LeastSlice, foot / (foot + limb));
                }
            }
            return layout;
        }

        /// <summary>
        /// Each end takes the gentlest rise weight (<see cref="RiseWeights"/>) under which its triangles keep the winding the limb's own do in the
        /// atlas: a triangle wound the other way is skin folded over other skin, two places sharing texels.
        /// </summary>
        private static void ChooseRiseWeights(List<Unwrap> unwraps, System.Func<int, Unwrap> unwrapOf, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> triangles)
        {
            foreach (Unwrap unwrap in unwraps)
            {
                float limbWinding = 0.0f;
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    if (unwrapOf(i / 3) == unwrap && Within(unwrap, vertices, triangles, i) == null)
                    {
                        limbWinding += Winding(unwrap, vertices, triangles, i, out float _);
                    }
                }
                float sign = limbWinding >= 0.0f ? 1.0f : -1.0f;
                foreach (Cap cap in new[] { unwrap.Start, unwrap.End })
                {
                    float best = float.MaxValue;
                    float bestWeight = RiseWeights[RiseWeights.Length - 1];
                    foreach (float weight in RiseWeights)
                    {
                        cap.Weight = weight;
                        float folded = 0.0f, skin = 0.0f;
                        for (int i = 0; i < triangles.Count; i += 3)
                        {
                            if (unwrapOf(i / 3) != unwrap || Within(unwrap, vertices, triangles, i) != cap)
                            {
                                continue;
                            }
                            float winding = Winding(unwrap, vertices, triangles, i, out float area);
                            skin += area;
                            if (winding * sign < 0.0f)
                            {
                                folded += area;
                            }
                        }
                        float share = skin > 0.0f ? folded / skin : 0.0f;
                        if (share < best - 1e-6f)
                        {
                            best = share;
                            bestWeight = weight;
                        }
                        if (share <= FoldedShare)
                        {
                            break;
                        }
                    }
                    cap.Weight = bestWeight;
                }
            }
        }

        /// <summary>The end all three of a triangle's corners lie past (null if any lies within the limb, or past the other end).</summary>
        private static Cap Within(Unwrap unwrap, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> triangles, int first)
        {
            Cap common = null;
            for (int k = 0; k < 3; k++)
            {
                unwrap.Place(vertices[triangles[first + k]], out float _, out float along, out float _);
                Cap cap = unwrap.CapOf(along, out float _);
                if (cap == null || (k > 0 && cap != common))
                {
                    return null;
                }
                common = cap;
            }
            return common;
        }

        /// <summary>A triangle's signed area in the unwrap before it is sized (its u across the seam made whole), and its area on the skin.</summary>
        private static float Winding(Unwrap unwrap, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> triangles, int first, out float skin)
        {
            Vector3 a = vertices[triangles[first]], b = vertices[triangles[first + 1]], c = vertices[triangles[first + 2]];
            skin = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            Vector2 pa = unwrap.Unsized(a), pb = unwrap.Unsized(b), pc = unwrap.Unsized(c);
            PaintAtlas.FixThetaSeam(ref pa, ref pb, ref pc);
            // u is a share of the way round: in metres round the limb at this distance, so the area is in like units both ways.
            float scale = Mathf.PI * 2.0f * Mathf.Max(0.02f, Vector3.Distance((a + b + c) / 3.0f, unwrap.A + unwrap.Along * Vector3.Dot((a + b + c) / 3.0f - unwrap.A, unwrap.Along)));
            return ((pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x)) * scale;
        }

        /// <summary>Whether a point lies along the limb of <paramref name="row"/> (or its foot), not past either of its ends.</summary>
        public bool WithinLimb(Vector3 point, int row, bool foot)
        {
            Row plan = _rows[row];
            Unwrap unwrap = foot && plan.Foot != null ? plan.Foot : plan.Limb;
            unwrap.Place(point, out float _, out float along, out float _);
            return along >= 0.0f && along <= 1.0f;
        }

        /// <summary>A texel reaching further than this across the skin is a sliver: a smallest dab of paint (7 mm round, BodyPaint.BrushStepMetres) comes out a streak.</summary>
        public const float StretchedTexelMetres = 0.015f;

        /// <summary>How far one texel of the atlas reaches across the skin, metres, along its longest way, on a triangle laid out in <paramref name="row"/>.</summary>
        public static float TexelReach(PaintLayout layout, Vector3 a, Vector3 b, Vector3 c, int row, bool foot)
        {
            Vector2 ua = layout.Coordinate(a, row, foot), ub = layout.Coordinate(b, row, foot), uc = layout.Coordinate(c, row, foot);
            PaintAtlas.FixThetaSeam(ref ua, ref ub, ref uc);
            return TexelReach(a, b, c, ua, ub, uc);
        }

        /// <summary>How far one texel reaches across a triangle's skin, metres, along its longest way, given its UVs (infinite where it has no area in the atlas).</summary>
        public static float TexelReach(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            var size = new Vector2(PaintAtlas.Width, PaintAtlas.Height);
            Vector2 d1 = Vector2.Scale(ub - ua, size), d2 = Vector2.Scale(uc - ua, size);
            Vector3 e1 = b - a, e2 = c - a;
            float det = d1.x * d2.y - d1.y * d2.x;
            if (Mathf.Abs(det) < 1e-9f)
            {
                return float.PositiveInfinity;
            }
            // The skin's change per texel along u and along v, and the longer of the two ways the pair stretches a texel.
            Vector3 du = (e1 * d2.y - e2 * d1.y) / det;
            Vector3 dv = (e2 * d1.x - e1 * d2.x) / det;
            float p = du.sqrMagnitude, q = dv.sqrMagnitude, r = Vector3.Dot(du, dv);
            return Mathf.Sqrt((p + q) * 0.5f + Mathf.Sqrt(Mathf.Max(0.0f, (p - q) * (p - q) * 0.25f + r * r)));
        }

        /// <summary>Each row's pieces, for a report: the limb's length, each end's weight, depth and skin, where its band runs, and the foot's share.</summary>
        public string Describe()
        {
            var text = new System.Text.StringBuilder();
            for (int row = 0; row < _rows.Length; row++)
            {
                Row plan = _rows[row];
                text.AppendLine($"{PaintAtlas.Parts[row],-14} {Describe(plan.Limb)}" + (plan.Foot != null ? $" | foot {plan.FootShare:0.00}: {Describe(plan.Foot)}" : ""));
            }
            return text.ToString();
        }

        private static string Describe(Unwrap unwrap) =>
            $"length {unwrap.Length:0.000} start x{unwrap.Start.Weight:0.0} {unwrap.Start.Deepest:0.000}/{unwrap.Start.Span:0.000} " +
            $"end x{unwrap.End.Weight:0.0} {unwrap.End.Deepest:0.000}/{unwrap.End.Span:0.000} band {unwrap.BandFrom:0.00}-{unwrap.BandTo:0.00}";

        /// <summary>A rim measured in no direction takes the furthest measured; then each direction takes the furthest of itself and its neighbours.</summary>
        private static void FillRims(Cap cap)
        {
            float furthest = 0.0f;
            foreach (float r in cap.Rim)
            {
                furthest = Mathf.Max(furthest, r);
            }
            var filled = new float[RimDirections];
            for (int d = 0; d < RimDirections; d++)
            {
                float r = 0.0f;
                for (int k = -2; k <= 2; k++)
                {
                    r = Mathf.Max(r, cap.Rim[(d + k + RimDirections) % RimDirections]);
                }
                filled[d] = r > 0.0f ? r : furthest;
            }
            System.Array.Copy(filled, cap.Rim, RimDirections);
        }

        /// <summary>Sizes an unwrap's three pieces to the skin they span (its length, and each end's); answers how much skin it spans in all.</summary>
        private static float Slice(Unwrap unwrap)
        {
            float start = unwrap.Start.Span;
            float end = unwrap.End.Span;
            float total = start + unwrap.Length + end;
            unwrap.BandFrom = Mathf.Max(LeastSlice, start / total);
            unwrap.BandTo = 1.0f - Mathf.Max(LeastSlice, end / total);
            return total;
        }
    }
}
