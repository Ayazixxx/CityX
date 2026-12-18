using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Which of a head's clusters of spines something lies over (HeadSpines; pure: no scene). The spines come as
    /// SourceArt/CactarianPerson makes them: triangles, each knowing which cluster it is of.
    /// </summary>
    public static class SpineCover
    {
        /// <summary>
        /// Where each cluster stands: the point of it nearest the head's middle, which is in the knob its spines grow from.
        /// <paramref name="cluster"/> names the cluster of each triangle, counted from 0.
        /// </summary>
        public static Vector3[] Feet(IReadOnlyList<Vector3> points, IReadOnlyList<int> triangles, IReadOnlyList<int> cluster)
        {
            int count = 0;
            for (int t = 0; t < cluster.Count; t++)
            {
                count = Mathf.Max(count, cluster[t] + 1);
            }
            var feet = new Vector3[count];
            var nearest = new float[count];
            System.Array.Fill(nearest, float.MaxValue);
            for (int i = 0; i < triangles.Count; i++)
            {
                Vector3 point = points[triangles[i]];
                int of = cluster[i / 3];
                if (point.sqrMagnitude < nearest[of])
                {
                    nearest[of] = point.sqrMagnitude;
                    feet[of] = point;
                }
            }
            return feet;
        }

        /// <summary>Marks in <paramref name="covered"/> every cluster whose foot is within <paramref name="clear"/> of the surface <paramref name="triangles"/> make of <paramref name="points"/>.</summary>
        public static void Mark(Vector3[] feet, IReadOnlyList<Vector3> points, IReadOnlyList<int> triangles, float clear, bool[] covered)
        {
            if (points.Count == 0 || triangles.Count == 0)
            {
                return;
            }
            var room = new Bounds(points[triangles[0]], Vector3.zero);
            for (int i = 1; i < triangles.Count; i++)
            {
                room.Encapsulate(points[triangles[i]]);
            }
            room.Expand(2.0f * clear);
            for (int c = 0; c < feet.Length; c++)
            {
                if (covered[c] || !room.Contains(feet[c]))
                {
                    continue;
                }
                for (int t = 0; t < triangles.Count && !covered[c]; t += 3)
                {
                    Vector3 near = NearestOn(feet[c], points[triangles[t]], points[triangles[t + 1]], points[triangles[t + 2]]);
                    covered[c] = (near - feet[c]).sqrMagnitude < clear * clear;
                }
            }
        }

        /// <summary><paramref name="triangles"/> without those of the clusters marked in <paramref name="covered"/>.</summary>
        public static int[] Kept(int[] triangles, IReadOnlyList<int> cluster, bool[] covered)
        {
            var kept = new List<int>(triangles.Length);
            for (int i = 0; i < triangles.Length; i++)
            {
                if (!covered[cluster[i / 3]])
                {
                    kept.Add(triangles[i]);
                }
            }
            return kept.ToArray();
        }

        /// <summary>How many of the clusters are not marked in <paramref name="covered"/>.</summary>
        public static int Standing(bool[] covered) => covered.Length - System.Array.FindAll(covered, gone => gone).Length;

        /// <summary>The point of the triangle a, b, c nearest to <paramref name="p"/> (by which of its corners, edges or face p is over).</summary>
        public static Vector3 NearestOn(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0.0f && d2 <= 0.0f) return a;
            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0.0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0.0f && d1 >= 0.0f && d3 <= 0.0f) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0.0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0.0f && d2 >= 0.0f && d6 <= 0.0f) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0.0f && d4 - d3 >= 0.0f && d5 - d6 >= 0.0f) return b + (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6));
            float all = va + vb + vc;
            return all > 1e-12f ? a + ab * (vb / all) + ac * (vc / all) : a;
        }
    }
}
