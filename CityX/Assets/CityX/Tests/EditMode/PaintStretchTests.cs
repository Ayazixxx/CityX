using System.Collections.Generic;
using System.Text;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// HOW BIG AND HOW STRETCHED ONE PAINT TEXEL IS, ALL OVER THE BODY (owner, 2026-11-27: "the paint brush appears stretched on certain parts of
    /// the body like the feet or around the armpits"). The brush paints every texel within its radius of where it lands (BodyPaint), so its
    /// dab is only as round as the texels under it: where one texel covers a long sliver of skin, a dab comes out as streaks and wedges.
    /// Each triangle's texel is measured from its UVs: how far one texel reaches across the skin at the longest and the shortest.
    /// </summary>
    public sealed class PaintStretchTests
    {
        /// <summary>One texel's reach, millimetres, along its longest and its shortest way across the skin, and the triangle's skin area.</summary>
        internal struct Texel
        {
            public float Longest;
            public float Shortest;
            public float Area;
            public Vector3 Centroid;
            public HumanBodyBones Bone;
        }

        /// <summary>A texel reaching further than this across the skin makes a smallest dab (7 mm round, BodyPaint.BrushStepMetres) a streak.</summary>
        public const float StreakMillimetres = 10.0f;

        internal static PaintLayout LastLayout;

        internal static List<Texel> MeasureTheBody()
        {
            List<FusedBodyShape.Segment> segments = FusedBodyShape.Segments(BodyRig.ShapePositionOf, FusedBodyShape.ReferenceHeight);
            Bounds bounds = FusedBodyShape.BoundsOf(segments);
            FusedBodyMesh.Extract(segments, bounds, FusedBodyShape.CellSize, out List<Vector3> welded, out List<int> weldedTriangles);
            FusedBodyMesh.Unwrap(segments, welded, weldedTriangles, out List<Vector3> vertices, out List<int> triangles, out List<Vector2> uvs, out PaintLayout layout);
            LastLayout = layout;
            var measured = new List<Texel>(triangles.Count / 3);
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                Vector2 ta = Texels(uvs[triangles[i]]), tb = Texels(uvs[triangles[i + 1]]), tc = Texels(uvs[triangles[i + 2]]);
                Vector3 e1 = b - a, e2 = c - a;
                Vector2 d1 = tb - ta, d2 = tc - ta;
                float det = d1.x * d2.y - d1.y * d2.x;
                float area = Vector3.Cross(e1, e2).magnitude * 0.5f;
                if (area < 1e-9f)
                {
                    continue;
                }
                var texel = new Texel { Area = area, Centroid = (a + b + c) / 3.0f };
                texel.Bone = FusedBodyShape.DominantBone(segments, texel.Centroid);
                if (Mathf.Abs(det) < 1e-9f)
                {
                    texel.Longest = float.PositiveInfinity;   // the triangle has no area in the atlas at all
                    texel.Shortest = 0.0f;
                    measured.Add(texel);
                    continue;
                }
                // The skin's change per texel along u and along v: J = [e1 e2] [d1 d2]^-1.
                Vector3 du = (e1 * d2.y - e2 * d1.y) / det;
                Vector3 dv = (e2 * d1.x - e1 * d2.x) / det;
                // Its two singular values: the longest and the shortest way one texel reaches.
                float p = du.sqrMagnitude, q = dv.sqrMagnitude, r = Vector3.Dot(du, dv);
                float mean = (p + q) * 0.5f, spread = Mathf.Sqrt(Mathf.Max(0.0f, (p - q) * (p - q) * 0.25f + r * r));
                texel.Longest = Mathf.Sqrt(mean + spread) * 1000.0f;
                texel.Shortest = Mathf.Sqrt(Mathf.Max(0.0f, mean - spread)) * 1000.0f;
                measured.Add(texel);
            }
            return measured;
        }

        private static Vector2 Texels(Vector2 uv) => new Vector2(uv.x * PaintAtlas.Width, uv.y * PaintAtlas.Height);

        [Test, Explicit("a measurement: logs where the body's texels are big or stretched")]
        public void ReportWhereTheTexelsAreStretched()
        {
            List<Texel> body = MeasureTheBody();
            var byBone = new SortedDictionary<string, (float area, float bad, float worst, float twice, float far)>();
            float total = 0.0f;
            foreach (Texel t in body)
            {
                total += t.Area;
                string key = t.Bone.ToString();
                byBone.TryGetValue(key, out var sum);
                bool bad = t.Longest > StreakMillimetres;
                byBone[key] = (sum.area + t.Area, sum.bad + (bad ? t.Area : 0.0f), Mathf.Max(sum.worst, t.Longest), sum.twice + (t.Longest > 2.0f * StreakMillimetres ? t.Area : 0.0f), sum.far + (t.Longest > 4.0f * StreakMillimetres ? t.Area : 0.0f));
            }
            var report = new StringBuilder("CityX paint stretch:\n" + LastLayout.Describe() + "bone | skin area cm2 | over 10 mm | over 20 | over 40 | worst texel mm\n");
            foreach (var entry in byBone)
            {
                report.AppendLine($"  {entry.Key,-16} {entry.Value.area * 10000.0f,8:0} {entry.Value.bad / entry.Value.area,6:P1} {entry.Value.twice / entry.Value.area,6:P1} {entry.Value.far / entry.Value.area,6:P1} {entry.Value.worst,8:0.0}");
            }
            body.Sort((x, y) => y.Longest.CompareTo(x.Longest));
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.Neck, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftHand })
            {
                report.AppendLine($"  the worst on {bone}:");
                int shown = 0;
                foreach (Texel t in body)
                {
                    if (t.Bone != bone || shown >= 10) continue;
                    shown++;
                    report.AppendLine($"    at {t.Centroid.x,6:0.000} {t.Centroid.y,6:0.000} {t.Centroid.z,6:0.000}: {t.Longest,7:0.0} x {t.Shortest,5:0.00} mm");
                }
            }
            Debug.Log(report.ToString());
        }

        /// <summary>
        /// The feet and the shoulders take a dab as a dab (owner, 2026-11-27). Before the new layout over half of each foot's skin, and every sole,
        /// had texels longer than the smallest brush (one texel ran right across a sole); the tops of the shoulders and the crotch the same.
        /// Now: on every part but the hands (whose fingers lie along the arm's unwrap), at most a sliver of the skin has texels twice that long,
        /// and on the feet a few percent past it.
        /// </summary>
        [Test]
        public void NoPartButTheHandsHasMoreThanASliverOfStretchedTexels()
        {
            var area = new Dictionary<HumanBodyBones, float>();
            var over = new Dictionary<HumanBodyBones, float>();
            var overOnce = new Dictionary<HumanBodyBones, float>();
            foreach (Texel t in MeasureTheBody())
            {
                if (BodyRig.IsFinger(t.Bone) || t.Bone == HumanBodyBones.LeftHand || t.Bone == HumanBodyBones.RightHand)
                {
                    continue;
                }
                area.TryGetValue(t.Bone, out float a);
                area[t.Bone] = a + t.Area;
                if (t.Longest > 2.0f * StreakMillimetres)
                {
                    over.TryGetValue(t.Bone, out float o);
                    over[t.Bone] = o + t.Area;
                }
                if (t.Longest > StreakMillimetres)
                {
                    overOnce.TryGetValue(t.Bone, out float o);
                    overOnce[t.Bone] = o + t.Area;
                }
            }
            foreach (KeyValuePair<HumanBodyBones, float> part in area)
            {
                over.TryGetValue(part.Key, out float stretched);
                Assert.Less(stretched / part.Value, 0.025f, $"{part.Key}: {stretched / part.Value:P1} of its skin has texels over {2.0f * StreakMillimetres} mm long");
            }
            foreach (HumanBodyBones foot in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                overOnce.TryGetValue(foot, out float stretched);
                Assert.Less(stretched / area[foot], 0.06f, $"{foot}: {stretched / area[foot]:P1} of it has texels longer than the smallest brush");
            }
        }
    }
}
