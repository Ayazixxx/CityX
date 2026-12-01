using System.Collections.Generic;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// TROUSERS TUCKED UNDER A TOP (owner, 2026-12-01: "fix the belt loops from the jeans clipping through the hoodie"). The jeans' waistband was
    /// drawn in for a T-shirt's hem when they were fitted (docs/BLACK_JEANS.md), but a hoodie hangs closer round the hips, and the belt loops,
    /// standing 4 cm off the band, came out through it above its hem. Wherever a top's cloth lies round the trousers, read round the trunk as a
    /// cylinder (an angle and a height), the trousers are kept <see cref="BehindTheTop"/> inside it; below its hem, and where it is not, they are
    /// as they are. Made once for a pair of trousers and a top.
    /// </summary>
    public static class UnderTop
    {
        /// <summary>How far inside the top's cloth the trousers are kept, metres: room for the two to move apart a little in a stride.</summary>
        public const float BehindTheTop = 0.035f;

        /// <summary>The band round the hips this looks at, heights in the body's rest frame, metres.</summary>
        public const float From = 0.75f, To = 1.3f;

        /// <summary>The cloth is read round the trunk in cells this many degrees wide and this many metres tall.</summary>
        public const float AngleCell = 3.0f, HeightCell = 0.01f;

        /// <summary>Cloth further than this from the trunk's middle line is not the trunk's (a hand, a sleeve's cuff by the hips), metres.</summary>
        public const float TrunkReach = 0.5f;

        private static readonly Dictionary<(Mesh, Mesh), Mesh> Made = new Dictionary<(Mesh, Mesh), Mesh>();

        /// <summary>The trousers' mesh as they lie under the top, made once for the two.</summary>
        public static Mesh TrousersUnder(Mesh trousers, Mesh top)
        {
            if (trousers == null || !trousers.isReadable || top == null || !top.isReadable)
            {
                return trousers;
            }
            if (!Made.TryGetValue((trousers, top), out Mesh under))
            {
                under = Object.Instantiate(trousers);
                under.name = trousers.name + " (under " + top.name + ")";
                Vector3[] points = under.vertices;
                Vector2 axis = Axis(points);
                Dictionary<(int, int), float> cloth = Innermost(top, axis);
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = Tucked(points[i], axis, cloth);
                }
                under.vertices = points;
                under.RecalculateBounds();
                Made[(trousers, top)] = under;
            }
            return under;
        }

        /// <summary>The trunk's middle line (x, z) at the waist: the middle of the trousers' waistband.</summary>
        public static Vector2 Axis(Vector3[] trousers)
        {
            Vector2 sum = Vector2.zero;
            int n = 0;
            foreach (Vector3 p in trousers)
            {
                if (p.y < 0.92f || p.y > 1.02f) continue;
                sum += new Vector2(p.x, p.z);
                n++;
            }
            return n > 0 ? sum / n : Vector2.zero;
        }

        private static (int, int) Cell(Vector3 p, Vector2 axis, out float radius)
        {
            var d = new Vector2(p.x - axis.x, p.z - axis.y);
            radius = d.magnitude;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 180.0f;
            return (Mathf.FloorToInt(angle / AngleCell) % Mathf.RoundToInt(360.0f / AngleCell), Mathf.FloorToInt(p.y / HeightCell));
        }

        /// <summary>The top's innermost cloth round the trunk in the band, cell by cell: its distance from the middle line.</summary>
        public static Dictionary<(int, int), float> Innermost(Mesh top, Vector2 axis)
        {
            var cloth = new Dictionary<(int, int), float>();
            Vector3[] points = top.vertices;
            int[] triangles = top.triangles;
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                Vector3 a = points[triangles[t]], b = points[triangles[t + 1]], c = points[triangles[t + 2]];
                if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < From || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > To) continue;
                // Points over the triangle about half a cell apart, each read into its cell.
                float size = Mathf.Max((b - a).magnitude, Mathf.Max((c - a).magnitude, (c - b).magnitude));
                int steps = Mathf.Clamp(Mathf.CeilToInt(size / (HeightCell * 0.5f)), 1, 200);
                for (int i = 0; i <= steps; i++)
                {
                    for (int j = 0; j <= steps - i; j++)
                    {
                        Vector3 p = a + (b - a) * (i / (float)steps) + (c - a) * (j / (float)steps);
                        (int, int) cell = Cell(p, axis, out float radius);
                        if (radius > TrunkReach) continue;
                        if (!cloth.TryGetValue(cell, out float there) || radius < there) cloth[cell] = radius;
                    }
                }
            }
            return cloth;
        }

        /// <summary>A point of the trousers kept <see cref="BehindTheTop"/> inside the top's cloth where the cloth lies round it.</summary>
        public static Vector3 Tucked(Vector3 point, Vector2 axis, Dictionary<(int, int), float> cloth)
        {
            if (point.y < From || point.y > To) return point;
            (int a, int h) = Cell(point, axis, out float radius);
            int ring = Mathf.RoundToInt(360.0f / AngleCell);
            bool found = false;
            float innermost = float.MaxValue;
            for (int da = -2; da <= 2; da++)
            {
                for (int dh = 0; dh <= 2; dh++)
                {
                    if (cloth.TryGetValue(((a + da + ring) % ring, h + dh), out float r) && r < innermost)
                    {
                        innermost = r;
                        found = true;
                    }
                }
            }
            if (!found || radius < 1e-4f) return point;
            float most = innermost - BehindTheTop;
            if (radius <= most) return point;
            float scale = Mathf.Max(0.0f, most) / radius;
            return new Vector3(axis.x + (point.x - axis.x) * scale, point.y, axis.y + (point.z - axis.y) * scale);
        }
    }
}
