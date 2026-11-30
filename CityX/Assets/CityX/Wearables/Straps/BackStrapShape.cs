using System.Collections.Generic;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// THE STRAPS OF A PACK WORN ON THE BACK (docs/JETPACK_MODEL.md; owner, 2026-11-30, with a picture of a backpack's straps: "make it have brown
    /// straps that fit over the playermodel like the image attached. i also want them to fit over all the clothing tops and not clip into them").
    /// Each strap is a loop as a backpack's is: out of the pack's top, over the top of the shoulder, down the chest, round under the arm and back
    /// into the pack's lower side. All in the body's own space at rest (the space of its mesh), the right strap made and the left its mirror.
    ///
    /// Fitted, not modelled, so one strap suits every top (the answer to "should the strap length look different based on the top"): the line is
    /// laid on the bare body as the cape's yoke is (<see cref="CapeShape.FitToBody"/>), then lifted over whatever is worn under it, a T-shirt or a
    /// fur parka alike; the pack itself is pushed back off thick clothes (<see cref="PackPush"/>). The arms, the head and the sleeves are never
    /// looked at: a strap under the arm lies on the ribs, not on the arm hanging beside them. Pure.
    /// </summary>
    public static class BackStrapShape
    {
        /// <summary>
        /// The right strap's line on the body, between its two ends in the pack: up the back of the shoulder, over its top, down the chest, round
        /// under the arm and along the side back to the pack. Points to aim at: each is laid on the surface nearest it.
        /// </summary>
        public static readonly Vector3[] OnBody =
        {
            new Vector3(0.22f, 1.90f, -0.20f),
            new Vector3(0.28f, 1.97f, -0.02f),
            new Vector3(0.27f, 1.89f, 0.17f),
            new Vector3(0.23f, 1.72f, 0.26f),
            new Vector3(0.25f, 1.50f, 0.25f),
            new Vector3(0.28f, 1.40f, 0.13f),
            new Vector3(0.29f, 1.36f, -0.06f),
            new Vector3(0.25f, 1.37f, -0.22f),
        };

        /// <summary>Points of the line between each two aimed at.</summary>
        public const int Steps = 6;

        /// <summary>The strap's width and thickness, and the gap between its inside and the skin or the clothes under it, metres.</summary>
        public const float Width = 0.075f;
        public const float Thickness = 0.012f;
        public const float Gap = 0.014f;

        /// <summary>From the line to the skin: the line runs down the middle of the strap.</summary>
        public static float LineOff => Gap + Thickness * 0.5f;

        /// <summary>
        /// Round a point of the line, along the body, how far clothes under it are looked at (wider than the strap's half), and how far off the skin:
        /// a coat's body, however thick, is under the strap; what stands further off than that (the Midnight Coat's fur collar, some 20 cm thick
        /// over the shoulders, a hood lying on them) lies over it, as on a real one.
        /// </summary>
        public const float CoverReach = 0.08f;
        public const float CoverHeight = 0.10f;

        /// <summary>
        /// Below this height (at rest) what moves with an arm is the arm or a sleeve hanging beside the ribs, which the strap under the arm passes
        /// between, not over; above it, it is the top of the shoulder (a coat's shoulder moves with the arm), which the strap lies on.
        /// </summary>
        public const float ShoulderCap = 1.60f;

        /// <summary>How far round a point the body's surface is taken in for which way is out of it, metres.</summary>
        public const float OutReach = 0.08f;

        /// <summary>Round each edge of the strap, along the body, how far what is under it is looked at, metres.</summary>
        public const float EdgeReach = 0.025f;

        /// <summary>How steeply the strap may rise off the body over a thick coat, height per length along it.</summary>
        public const float MaxRise = 0.6f;

        /// <summary>Behind the pack's front, how much room is kept from the clothes or the body under it, metres.</summary>
        public const float PackGap = 0.012f;

        /// <summary>The points of the whole line, end to end.</summary>
        public static int Points => (OnBody.Length + 1) * Steps + 1;

        /// <summary>The first and last points laid on the body (those before and after run free into the pack).</summary>
        public static int FirstOnBody => Steps;
        public static int LastOnBody => Points - 1 - Steps;

        /// <summary>A point mirrored to the other side.</summary>
        public static Vector3 Mirrored(Vector3 p) => new Vector3(-p.x, p.y, p.z);

        /// <summary>The fitted line of one strap and, for each point, which way is out of the body under it and the body point it follows (-1 for the free runs).</summary>
        public sealed class Strap
        {
            public Vector3[] Line;
            public Vector3[] Out;
            public int[] Nearest;

            /// <summary>For each point, 0 where it lies on the body and 1 at an end in the pack (the free runs between).</summary>
            public float[] Free;

            /// <summary>For each point, how much higher than the middle each edge of the strap lies (x its left, y its right), where the body or the clothes under that edge rise: the strap tips to lie on a slope instead of cutting into it.</summary>
            public Vector2[] EdgeRaise;
        }

        /// <summary>
        /// One strap fitted: from <paramref name="topEnd"/> to <paramref name="bottomEnd"/> (in the pack) through <paramref name="onBody"/> (the right
        /// strap's <see cref="OnBody"/>, or its mirror), laid <see cref="LineOff"/> off the body (<paramref name="skin"/>, <paramref name="skinOut"/>:
        /// its points at rest and which way each faces; only those <paramref name="skinUsed"/> marks) and lifted over what is worn on it
        /// (<paramref name="cover"/>, <paramref name="coverTriangles"/>: the clothes' points at rest and their faces; only those <paramref name="coverUsed"/>
        /// marks; null for none).
        /// </summary>
        public static Strap Fit(Vector3 topEnd, Vector3 bottomEnd, Vector3[] onBody, Vector3[] skin, Vector3[] skinOut, bool[] skinUsed,
            Vector3[] cover, int[] coverTriangles, bool[] coverUsed)
        {
            var aims = new Vector3[onBody.Length + 2];
            aims[0] = topEnd;
            onBody.CopyTo(aims, 1);
            aims[aims.Length - 1] = bottomEnd;
            Vector3[] line = Spline(aims);
            int n = line.Length;
            var strap = new Strap { Line = line, Out = new Vector3[n], Nearest = new int[n], Free = new float[n] };

            var near = new List<int>();
            float low = float.MaxValue, high = float.MinValue;
            foreach (Vector3 p in onBody)
            {
                low = Mathf.Min(low, p.y);
                high = Mathf.Max(high, p.y);
            }
            for (int i = 0; i < skin.Length; i++)
            {
                if ((skinUsed == null || skinUsed[i]) && skin[i].y > low - 0.15f && skin[i].y < high + 0.15f) near.Add(i);
            }

            // Laid on the bare body, smoothed between so it lies as a strap does over the body's small bumps.
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = FirstOnBody; i <= LastOnBody; i++)
                {
                    int k = BodyPoints.Nearest(line[i], skin, near);
                    Vector3 o = skinOut[k].normalized;
                    line[i] = line[i] - o * Vector3.Dot(line[i] - skin[k], o) + o * LineOff;
                    strap.Out[i] = o;
                    strap.Nearest[i] = k;
                }
                if (pass < 2) Smooth(line, FirstOnBody + 1, LastOnBody - 1);
            }

            // Which way is out, from the body round each point rather than its one nearest point: beside the neck that one faces sideways off the
            // neck, and a collar lying over the shoulder above the strap was then not under it, and the strap went beneath the collar.
            var feet = new Vector3[n];
            for (int i = FirstOnBody; i <= LastOnBody; i++)
            {
                feet[i] = line[i] - strap.Out[i] * LineOff;
                Vector3 sum = Vector3.zero;
                foreach (int k in near)
                {
                    if ((skin[k] - feet[i]).sqrMagnitude < OutReach * OutReach) sum += skinOut[k].normalized;
                }
                if (sum.sqrMagnitude > 1e-8f) strap.Out[i] = sum.normalized;
                line[i] = feet[i] + strap.Out[i] * LineOff;
            }

            // The clothes' faces near the strap: it is kept off their surface, not only their points (a coat's faces are large at the shoulder).
            List<int> coverFaces = null;
            if (cover != null && cover.Length > 0 && coverTriangles != null)
            {
                var box = new Bounds(feet[FirstOnBody], Vector3.zero);
                for (int i = FirstOnBody; i <= LastOnBody; i++) box.Encapsulate(feet[i]);
                box.Expand(2.0f * (CoverHeight + Width));
                coverFaces = BodyPoints.TrianglesIn(cover, coverTriangles, coverUsed, box);
            }

            // Over the clothes: each point raised to clear what is worn under it, the lifts eased along the strap so it rises and falls no steeper
            // than MaxRise.
            if (cover != null && cover.Length > 0)
            {
                var lift = new float[n];
                for (int i = FirstOnBody; i <= LastOnBody; i++)
                {
                    Vector3 o = strap.Out[i];
                    Vector3 foot = feet[i];
                    float top = float.NegativeInfinity;
                    for (int j = 0; j < cover.Length; j++)
                    {
                        if (coverUsed != null && !coverUsed[j]) continue;
                        Vector3 d = cover[j] - foot;
                        float h = Vector3.Dot(d, o);
                        if (h < -0.02f || h > CoverHeight) continue;
                        if (h > top && (d - o * h).sqrMagnitude < CoverReach * CoverReach) top = h;
                    }
                    top = Mathf.Max(top, SurfaceUnder(foot, foot, o, cover, coverTriangles, coverFaces));
                    // The strap's inside lies Gap off the skin now: raised by the clothes' height, it lies Gap off them.
                    lift[i] = Mathf.Max(0.0f, top);
                }
                for (int i = FirstOnBody + 1; i <= LastOnBody; i++)
                {
                    lift[i] = Mathf.Max(lift[i], lift[i - 1] - MaxRise * Vector3.Distance(feet[i], feet[i - 1]));
                }
                for (int i = LastOnBody - 1; i >= FirstOnBody; i--)
                {
                    lift[i] = Mathf.Max(lift[i], lift[i + 1] - MaxRise * Vector3.Distance(feet[i], feet[i + 1]));
                }
                for (int i = FirstOnBody; i <= LastOnBody; i++)
                {
                    line[i] += strap.Out[i] * lift[i];
                }
            }

            // The free runs: straight from each end in the pack to where the strap meets the body, facing as it does there.
            for (int i = 0; i < FirstOnBody; i++)
            {
                float t = i / (float)FirstOnBody;
                line[i] = Vector3.Lerp(topEnd, line[FirstOnBody], t);
                strap.Out[i] = strap.Out[FirstOnBody];
                strap.Nearest[i] = -1;
                strap.Free[i] = 1.0f - t;
            }
            for (int i = LastOnBody + 1; i < n; i++)
            {
                float t = (i - LastOnBody) / (float)(n - 1 - LastOnBody);
                line[i] = Vector3.Lerp(line[LastOnBody], bottomEnd, t);
                strap.Out[i] = strap.Out[LastOnBody];
                strap.Nearest[i] = -1;
                strap.Free[i] = t;
            }

            // The free runs kept out of the back and what is worn on it: straight from the pack to the shoulder, a run cut into the top of a shirt.
            for (int i = 0; i < n; i++)
            {
                if (i >= FirstOnBody && i <= LastOnBody) continue;
                Vector3 o = strap.Out[i];
                Vector3 inside = line[i] - o * (Thickness * 0.5f);
                float under = Mathf.Max(HighestUnder(inside, inside, o, skin, near, null), HighestUnder(inside, inside, o, cover, null, coverUsed));
                under = Mathf.Max(under, SurfaceUnder(inside, inside, o, cover, coverTriangles, coverFaces));
                feet[i] = inside - o * Gap;
                if (under + Gap > 0.0f) line[i] += o * (under + Gap);
            }

            // Each edge raised to clear what rises under it (the slope from the shoulder up to the neck, a coat's shoulder seam), eased along the
            // strap as the middle is.
            strap.EdgeRaise = new Vector2[n];
            var raise = new float[2][] { new float[n], new float[n] };
            for (int i = 0; i < n; i++)
            {
                Vector3 o = strap.Out[i];
                Vector3 side = Side(strap, i);
                float inside = Vector3.Dot(line[i] - feet[i], o) - Thickness * 0.5f;
                for (int e = 0; e < 2; e++)
                {
                    Vector3 edge = feet[i] + side * ((e == 0 ? -0.5f : 0.5f) * Width);
                    float under = Mathf.Max(HighestUnder(edge, feet[i], o, skin, near, null), HighestUnder(edge, feet[i], o, cover, null, coverUsed));
                    under = Mathf.Max(under, SurfaceUnder(edge, feet[i], o, cover, coverTriangles, coverFaces));
                    raise[e][i] = Mathf.Max(0.0f, under + Gap - inside);
                }
            }
            for (int e = 0; e < 2; e++)
            {
                float[] r = raise[e];
                for (int i = 1; i < n; i++) r[i] = Mathf.Max(r[i], r[i - 1] - MaxRise * Vector3.Distance(feet[i], feet[i - 1]));
                for (int i = n - 2; i >= 0; i--) r[i] = Mathf.Max(r[i], r[i + 1] - MaxRise * Vector3.Distance(feet[i], feet[i + 1]));
            }
            for (int i = 0; i < n; i++) strap.EdgeRaise[i] = new Vector2(raise[0][i], raise[1][i]);
            return strap;
        }

        /// <summary>
        /// How high off <paramref name="foot"/> (along <paramref name="o"/>) the highest of <paramref name="points"/> round <paramref name="edge"/> is: those
        /// within <see cref="EdgeReach"/> of it along the body and below <see cref="CoverHeight"/> (among <paramref name="among"/>, or those
        /// <paramref name="used"/> marks, or all). -infinity for none.
        /// </summary>
        private static float HighestUnder(Vector3 edge, Vector3 foot, Vector3 o, Vector3[] points, List<int> among, bool[] used)
        {
            float top = float.NegativeInfinity;
            if (points == null)
            {
                return top;
            }
            int count = among != null ? among.Count : points.Length;
            for (int m = 0; m < count; m++)
            {
                int j = among != null ? among[m] : m;
                if (used != null && !used[j]) continue;
                Vector3 d = points[j] - edge;
                float h = Vector3.Dot(points[j] - foot, o);
                if (h <= top || h > CoverHeight || h < -0.05f) continue;
                if ((d - o * Vector3.Dot(d, o)).sqrMagnitude < EdgeReach * EdgeReach) top = h;
            }
            return top;
        }

        /// <summary>
        /// How high off <paramref name="foot"/> (along <paramref name="o"/>) the clothes' surface is straight under or over <paramref name="at"/>: the
        /// highest of their faces (<paramref name="faces"/>, places in <paramref name="triangles"/>) that a line through it along <paramref name="o"/>
        /// crosses, from a little under the skin up to <see cref="CoverHeight"/>. -infinity for none.
        /// </summary>
        private static float SurfaceUnder(Vector3 at, Vector3 foot, Vector3 o, Vector3[] points, int[] triangles, List<int> faces)
        {
            float top = float.NegativeInfinity;
            if (faces == null)
            {
                return top;
            }
            const float below = 0.05f;
            Vector3 from = at - o * below;
            foreach (int t in faces)
            {
                if (!BodyPoints.RayCrosses(from, o, points[triangles[t]], points[triangles[t + 1]], points[triangles[t + 2]], out float distance)) continue;
                if (distance < 0.0f || distance > below + CoverHeight) continue;
                top = Mathf.Max(top, Vector3.Dot(from + o * distance - foot, o));
            }
            return top;
        }

        /// <summary>Across the strap at point <paramref name="i"/>, toward its right edge: square to its way along and to which way is out.</summary>
        public static Vector3 Side(Strap strap, int i) => Vector3.Cross(strap.Out[i], Along(strap, i)).normalized;

        private static Vector3 Along(Strap strap, int i)
        {
            int n = strap.Line.Length;
            return (strap.Line[Mathf.Min(n - 1, i + 1)] - strap.Line[Mathf.Max(0, i - 1)]).normalized;
        }

        /// <summary>A smooth line through every point aimed at (Catmull-Rom), <see cref="Steps"/> points from each to the next.</summary>
        public static Vector3[] Spline(Vector3[] aims)
        {
            var line = new Vector3[(aims.Length - 1) * Steps + 1];
            for (int s = 0; s + 1 < aims.Length; s++)
            {
                Vector3 p0 = aims[Mathf.Max(0, s - 1)], p1 = aims[s], p2 = aims[s + 1], p3 = aims[Mathf.Min(aims.Length - 1, s + 2)];
                for (int k = 0; k < Steps; k++)
                {
                    float t = k / (float)Steps, t2 = t * t, t3 = t2 * t;
                    line[s * Steps + k] = 0.5f * (2.0f * p1 + (p2 - p0) * t + (2.0f * p0 - 5.0f * p1 + 4.0f * p2 - p3) * t2 + (3.0f * p1 - p0 - 3.0f * p2 + p3) * t3);
                }
            }
            line[line.Length - 1] = aims[aims.Length - 1];
            return line;
        }

        /// <summary>Each point from <paramref name="first"/> to <paramref name="last"/> drawn halfway to its neighbours' middle.</summary>
        private static void Smooth(Vector3[] line, int first, int last)
        {
            var was = (Vector3[])line.Clone();
            for (int i = first; i <= last; i++)
            {
                line[i] = Vector3.Lerp(was[i], (was[i - 1] + was[i + 1]) * 0.5f, 0.5f);
            }
        }

        /// <summary>
        /// How far back the pack must go so nothing worn (or the body) is in it: <paramref name="frontMiddle"/> is the middle of its front (the side
        /// on the back), its front <paramref name="halfWidth"/> across and from <paramref name="bottom"/> to <paramref name="top"/> high; the points
        /// behind the body inside that are found and the pack is kept <see cref="PackGap"/> behind the furthest back of them. 0 when it is clear.
        /// </summary>
        public static float PackPush(Vector3 frontMiddle, float halfWidth, float bottom, float top, Vector3[] points, bool[] used)
        {
            float push = 0.0f;
            if (points == null)
            {
                return push;
            }
            for (int i = 0; i < points.Length; i++)
            {
                if (used != null && !used[i]) continue;
                Vector3 p = points[i];
                if (p.z > 0.0f || Mathf.Abs(p.x - frontMiddle.x) > halfWidth || p.y < bottom || p.y > top) continue;
                push = Mathf.Max(push, frontMiddle.z - (p.z - PackGap));
            }
            return push;
        }

        /// <summary>The strap's corners round each point of its line: inside left, inside right, outside right, outside left.</summary>
        public static Vector3[] Corners(Strap strap)
        {
            int n = strap.Line.Length;
            var corners = new Vector3[n * 4];
            for (int i = 0; i < n; i++)
            {
                Vector3 side = Side(strap, i);
                Vector3 o = Vector3.Cross(Along(strap, i), side).normalized;
                Vector3 halfSide = side * (Width * 0.5f), halfDepth = o * (Thickness * 0.5f);
                Vector3 left = strap.Line[i] - halfSide + o * strap.EdgeRaise[i].x, right = strap.Line[i] + halfSide + o * strap.EdgeRaise[i].y;
                corners[i * 4 + 0] = left - halfDepth;
                corners[i * 4 + 1] = right - halfDepth;
                corners[i * 4 + 2] = right + halfDepth;
                corners[i * 4 + 3] = left + halfDepth;
            }
            return corners;
        }

        /// <summary>
        /// A strap's mesh pieces: its four long faces, each with points of its own so the edges between them stay sharp (the cel look's black line runs
        /// down them). Each point carries the weights of the corner it was made from (<paramref name="weights"/>, one per point of the line).
        /// </summary>
        public static void AddFaces(Strap strap, BoneWeight[] weights, List<Vector3> vertices, List<Vector3> normals, List<BoneWeight> outWeights,
            List<int> triangles)
        {
            Vector3[] corners = Corners(strap);
            int n = strap.Line.Length;
            for (int face = 0; face < 4; face++)
            {
                int a = face, b = (face + 1) % 4;
                int start = vertices.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector3 ca = corners[i * 4 + a], cb = corners[i * 4 + b];
                    Vector3 middle = strap.Line[i];
                    Vector3 facing = ((ca + cb) * 0.5f - middle).normalized;
                    vertices.Add(ca);
                    vertices.Add(cb);
                    normals.Add(facing);
                    normals.Add(facing);
                    outWeights.Add(weights[i]);
                    outWeights.Add(weights[i]);
                }
                for (int i = 0; i + 1 < n; i++)
                {
                    int p = start + i * 2, q = start + (i + 1) * 2;
                    triangles.Add(p);
                    triangles.Add(p + 1);
                    triangles.Add(q);
                    triangles.Add(p + 1);
                    triangles.Add(q + 1);
                    triangles.Add(q);
                }
            }
        }

        /// <summary>Two bones' weightings mixed, <paramref name="t"/> of the way to <paramref name="b"/>: the four heaviest kept, adding to one.</summary>
        public static BoneWeight Mix(BoneWeight a, BoneWeight b, float t)
        {
            var sum = new Dictionary<int, float>();
            void Add(int bone, float w)
            {
                if (w <= 0.0f) return;
                sum.TryGetValue(bone, out float had);
                sum[bone] = had + w;
            }
            Add(a.boneIndex0, a.weight0 * (1.0f - t));
            Add(a.boneIndex1, a.weight1 * (1.0f - t));
            Add(a.boneIndex2, a.weight2 * (1.0f - t));
            Add(a.boneIndex3, a.weight3 * (1.0f - t));
            Add(b.boneIndex0, b.weight0 * t);
            Add(b.boneIndex1, b.weight1 * t);
            Add(b.boneIndex2, b.weight2 * t);
            Add(b.boneIndex3, b.weight3 * t);
            var heaviest = new List<KeyValuePair<int, float>>(sum);
            heaviest.Sort((x, y) => y.Value.CompareTo(x.Value));
            var mixed = new BoneWeight();
            float total = 0.0f;
            for (int k = 0; k < heaviest.Count && k < 4; k++) total += heaviest[k].Value;
            for (int k = 0; k < heaviest.Count && k < 4; k++)
            {
                float w = heaviest[k].Value / total;
                switch (k)
                {
                    case 0: mixed.boneIndex0 = heaviest[k].Key; mixed.weight0 = w; break;
                    case 1: mixed.boneIndex1 = heaviest[k].Key; mixed.weight1 = w; break;
                    case 2: mixed.boneIndex2 = heaviest[k].Key; mixed.weight2 = w; break;
                    default: mixed.boneIndex3 = heaviest[k].Key; mixed.weight3 = w; break;
                }
            }
            return mixed;
        }
    }
}
