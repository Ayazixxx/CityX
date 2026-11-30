using System.Collections.Generic;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>Looking things up among a body's (or its clothes') points at rest, for what is fitted onto it (the cape, back straps).</summary>
    public static class BodyPoints
    {
        /// <summary>The index of the point of <paramref name="points"/> nearest <paramref name="p"/>, among those listed in <paramref name="among"/>.</summary>
        public static int Nearest(Vector3 p, Vector3[] points, List<int> among)
        {
            int best = among[0];
            float bestDistance = float.MaxValue;
            foreach (int i in among)
            {
                float d = (points[i] - p).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// Where a ray from <paramref name="origin"/> along <paramref name="direction"/> crosses the triangle <paramref name="a"/>, <paramref name="b"/>,
        /// <paramref name="c"/> (from either side): its distance along the ray in <paramref name="distance"/>, false when it misses (Moller-Trumbore).
        /// </summary>
        public static bool RayCrosses(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c, out float distance)
        {
            distance = 0.0f;
            Vector3 ab = b - a, ac = c - a;
            Vector3 p = Vector3.Cross(direction, ac);
            float det = Vector3.Dot(ab, p);
            if (Mathf.Abs(det) < 1e-10f) return false;
            float inv = 1.0f / det;
            Vector3 s = origin - a;
            float u = Vector3.Dot(s, p) * inv;
            if (u < 0.0f || u > 1.0f) return false;
            Vector3 q = Vector3.Cross(s, ab);
            float v = Vector3.Dot(direction, q) * inv;
            if (v < 0.0f || u + v > 1.0f) return false;
            distance = Vector3.Dot(ac, q) * inv;
            return true;
        }

        /// <summary>The triangles of <paramref name="triangles"/> (three indices each) whose three points <paramref name="used"/> all marks (all, for null) and that reach into the box: their first indices' places.</summary>
        public static List<int> TrianglesIn(Vector3[] points, int[] triangles, bool[] used, Bounds box)
        {
            var kept = new List<int>();
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                if (used != null && (!used[a] || !used[b] || !used[c])) continue;
                var bounds = new Bounds(points[a], Vector3.zero);
                bounds.Encapsulate(points[b]);
                bounds.Encapsulate(points[c]);
                if (bounds.Intersects(box)) kept.Add(t);
            }
            return kept;
        }
    }
}
