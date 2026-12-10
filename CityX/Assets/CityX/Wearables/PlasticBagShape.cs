using System.Collections.Generic;
using CityX.Character;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// THE SHAPE OF A PLASTIC BAG WORN OVER THE HEAD (docs/PLASTIC_BAG.md; owner, 2026-12-09, with a picture of one on the game's body: "make
    /// a plastic bag wearable on head, something like this"): a shopping bag upside down. Its sealed bottom is a ridge across the top of the
    /// head with a corner standing up at each end; its sides hang crumpled round the head to an uneven hem at the neck, higher in front;
    /// and its two handles hang as loops in front of the shoulders. Drawn in code, about the head's centre (the Head bone's pivot), the
    /// face toward +z.
    ///
    /// One skin, drawn from both sides by its material (the hem is open, and the inside is seen from below).
    ///
    /// CRUMPLED TWICE, from one pattern (<see cref="Facets"/>: flat-sided cells, as crumpled film has, bigger ones with smaller ones in
    /// them). In the shape: each cell puffed out and creased in along its edges, and folds hanging down its lower half, big enough to
    /// break its outline. And in its picture (<see cref="Shade"/>): under the game's cel shading a pale thing is one flat tone however
    /// its surface is dented, so the crumpling is drawn on it, each small cell in one of three tones and a darker line down each crease.
    /// </summary>
    public static class PlasticBagShape
    {
        /// <summary>Round the bag, and from its ridge down to its hem.</summary>
        public const int Around = 64, Down = 28;

        private const float Head = FusedBodyShape.HeadRadius;

        /// <summary>The nearest any point of the bag comes to the head's centre: far enough off the skull that the flat faces between its points clear it too.</summary>
        public const float Clear = Head * 1.075f;

        /// <summary>How high the ridge is over the head's centre, and how much higher its two corners stand.</summary>
        public const float RidgeHeight = Head * 1.2f, CornerHeight = Head * 0.17f;

        /// <summary>How far under the head's centre the hem hangs, how much higher it is at the throat, and how much lower at the sides.</summary>
        public const float HemDrop = Head * 0.95f, HemLiftInFront = Head * 0.24f, HemDropAtSides = Head * 0.1f;

        /// <summary>The handles: where round the bag each is tied on (its two ends), how far under the head's centre its loop hangs, half its width as a ribbon, and how many pieces it is drawn in.</summary>
        public const float HandleFrom = 0.105f, HandleTo = 0.205f, HandleDrop = Head * 1.7f, HandleHalfWidth = 0.027f;
        private const int HandlePieces = 14;

        /// <summary>The bag's tones, as shares of its colour: a facet turned to the light, one turned from it, and the line down a crease.</summary>
        public const float Bright = 1.0f, Dim = 0.83f, Crease = 0.6f;

        /// <summary>The crumpling's cells round the bag and down it: the big ones, and the small ones in them.</summary>
        private const int BigAround = 11, SmallAround = 25;
        private const float BigDown = 4.3f, SmallDown = 9.5f;

        public static void Build(out Vector3[] vertices, out Vector3[] normals, out Vector2[] uv, out int[] triangles)
        {
            var points = new List<Vector3>();
            var coordinates = new List<Vector2>();
            var faces = new List<int>();

            // A ring of points at each step down. The ring's first point is laid twice, so the picture can run all the way round.
            int ring = Around + 1;
            for (int j = 0; j <= Down; j++)
            {
                for (int i = 0; i <= Around; i++)
                {
                    float u = i / (float)Around, v = j / (float)Down;
                    points.Add(Skin(u, v));
                    coordinates.Add(new Vector2(u, 1.0f - v));
                }
            }
            for (int j = 0; j < Down; j++)
            {
                for (int i = 0; i < Around; i++)
                {
                    int a = j * ring + i, b = a + 1, c = a + ring, d = c + 1;
                    faces.AddRange(new[] { a, b, d, a, d, c });
                }
            }
            // Facing out, whichever way round the rings were laid.
            float outwardness = 0.0f;
            for (int f = 0; f < faces.Count; f += 3)
            {
                Vector3 a = points[faces[f]], b = points[faces[f + 1]], c = points[faces[f + 2]];
                outwardness += Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c);
            }
            if (outwardness < 0.0f)
            {
                for (int f = 0; f < faces.Count; f += 3)
                {
                    (faces[f + 1], faces[f + 2]) = (faces[f + 2], faces[f + 1]);
                }
            }
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                Handle(points, coordinates, faces, side);
            }

            vertices = points.ToArray();
            uv = coordinates.ToArray();
            triangles = faces.ToArray();
            normals = Smooth(points, faces);
            // The two layings of each ring's first point face the same way.
            for (int j = 0; j <= Down; j++)
            {
                Vector3 shared = (normals[j * ring] + normals[j * ring + Around]).normalized;
                normals[j * ring] = normals[j * ring + Around] = shared;
            }
        }

        /// <summary>A point of the bag's skin: <paramref name="u"/> round it (0 at the face, a quarter at the wearer's right), <paramref name="v"/> from the ridge (0) down to the hem (1).</summary>
        public static Vector3 Skin(float u, float v)
        {
            float angle = u * 2.0f * Mathf.PI;
            float side = Mathf.Sin(angle), front = Mathf.Cos(angle);
            // Across the head the bag is its full width from the ridge down; front to back it opens out from nothing at the ridge.
            float narrowing = Mathf.Lerp(1.0f, 0.95f, Ramp(0.55f, 1.0f, v));
            float across = Head * Mathf.Lerp(1.02f, 1.2f, Ramp(0.0f, 0.3f, v)) * narrowing;
            float deep = Head * 1.2f * Mathf.Pow(Ramp(0.0f, 0.4f, v), 0.8f) * narrowing;
            // (Squarer toward the ridge: a bag's flat bottom.)
            float square = Mathf.Lerp(0.72f, 1.0f, Ramp(0.05f, 0.45f, v));
            float x = across * Mathf.Sign(side) * Mathf.Pow(Mathf.Abs(side), square);
            float z = deep * Mathf.Sign(front) * Mathf.Pow(Mathf.Abs(front), square);

            float hem = -HemDrop + HemLiftInFront * Mathf.Pow(Mathf.Max(0.0f, front), 4.0f) - HemDropAtSides * Mathf.Pow(Mathf.Abs(side), 3.0f)
                        + Head * 0.12f * (Noise(u * 11.0f, 3.7f, 11) - 0.5f);
            float corner = CornerHeight * Mathf.Pow(Mathf.Abs(side), 3.0f) * (1.0f - Ramp(0.0f, 0.35f, v));
            float y = Mathf.Lerp(RidgeHeight, hem, Mathf.Pow(v, 0.9f)) + corner;

            // Crumpled: creases all over it, deeper toward the hem, and folds hanging down its lower half. Out from the head only.
            Facets(u * BigAround, v * BigDown, BigAround, out float bigEdge, out _);
            Facets(u * SmallAround, v * SmallDown, SmallAround, out float smallEdge, out _);
            float creases = Ramp(0.0f, 0.45f, bigEdge) * 0.1f + Ramp(0.0f, 0.4f, smallEdge) * 0.035f;
            float folds = 0.045f * Ramp(0.4f, 1.0f, v) * (1.0f + Mathf.Sin(angle * 9.0f + 4.0f * Noise(u * 3.0f, 1.3f, 3)));
            float push = Head * (creases * (0.3f + 0.7f * v) + folds) * Ramp(0.0f, 0.12f, v);
            var point = new Vector3(x, y, z);
            var level = new Vector3(x, 0.0f, z);
            if (level.sqrMagnitude > 1e-8f)
            {
                point += level.normalized * push;
            }
            // Never into the skull.
            return point.magnitude < Clear ? point.normalized * Clear : point;
        }

        /// <summary>
        /// How bright the bag's picture is at a place on its skin (a share of its colour): facets of two tones, and a darker line down
        /// each crease of the shape and each hanging fold.
        /// </summary>
        public static float Shade(float u, float v)
        {
            Facets(u * BigAround, v * BigDown, BigAround, out float bigEdge, out _);
            Facets(u * SmallAround, v * SmallDown, SmallAround, out float smallEdge, out float turned);
            float facets = turned < 0.36f ? Dim : turned < 0.62f ? (Bright + Dim) * 0.5f : Bright;
            float crease = Mathf.Max(1.0f - Ramp(0.012f, 0.05f, bigEdge), 0.45f * (1.0f - Ramp(0.01f, 0.05f, smallEdge)));
            float fold = 0.6f * Ramp(0.5f, 0.85f, v)
                         * Ramp(0.992f, 1.0f, Mathf.Abs(Mathf.Cos(u * Mathf.PI * 9.0f + 2.0f * Noise(u * 3.0f, 1.3f, 3) - 0.75f * Mathf.PI)));   // (down the folds' valleys)
            return Mathf.Lerp(facets, Crease, Mathf.Max(crease, fold));
        }

        /// <summary>
        /// A handle: a ribbon from the hem down round a loop and up to the hem again, in front of a shoulder (<paramref name="side"/> +1
        /// the wearer's right, -1 the left), its flat turned to whoever faces the wearer, so that from in front it is the long loop it is.
        /// </summary>
        private static void Handle(List<Vector3> points, List<Vector2> coordinates, List<int> faces, float side)
        {
            float U(float right) => side > 0.0f ? right : 1.0f - right;
            Vector3 from = Skin(U(HandleFrom), 1.0f), to = Skin(U(HandleTo), 1.0f);
            Vector3 low = (from + to) * 0.5f;
            low.y = -HandleDrop;
            low.z += 0.04f;
            // (A curve through the three: its middle handle is where the low point pulls it.)
            Vector3 pull = low * 2.0f - (from + to) * 0.5f;
            int first = points.Count;
            for (int k = 0; k <= HandlePieces; k++)
            {
                float t = k / (float)HandlePieces;
                Vector3 at = (1 - t) * (1 - t) * from + 2 * t * (1 - t) * pull + t * t * to;
                Vector3 along = (2 * (1 - t) * (pull - from) + 2 * t * (to - pull)).normalized;
                Vector3 facing = (new Vector3(at.x, 0.0f, at.z).normalized * 0.35f + Vector3.forward).normalized;
                Vector3 width = Vector3.Cross(along, facing).normalized * HandleHalfWidth * Mathf.Lerp(1.0f, 0.7f, Mathf.Sin(t * Mathf.PI));
                float crumple = 0.007f * Mathf.Sin(t * 23.0f + side);
                points.Add(at - width + facing * crumple);
                points.Add(at + width - facing * crumple);
                // (Its picture: a strip of the skin's own, by the hem.)
                coordinates.Add(new Vector2(U(HandleFrom) + 0.01f, 0.02f + 0.1f * t));
                coordinates.Add(new Vector2(U(HandleFrom) + 0.04f, 0.02f + 0.1f * t));
            }
            for (int k = 0; k < HandlePieces; k++)
            {
                int a = first + k * 2, b = a + 1, c = a + 2, d = a + 3;
                Vector3 normal = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                faces.AddRange(normal.z > 0.0f ? new[] { a, b, d, a, d, c } : new[] { a, d, b, a, c, d });
            }
        }

        /// <summary>Each point's normal: the mean of the faces round it.</summary>
        private static Vector3[] Smooth(List<Vector3> points, List<int> faces)
        {
            var normals = new Vector3[points.Count];
            for (int f = 0; f < faces.Count; f += 3)
            {
                Vector3 a = points[faces[f]], b = points[faces[f + 1]], c = points[faces[f + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a);
                normals[faces[f]] += normal;
                normals[faces[f + 1]] += normal;
                normals[faces[f + 2]] += normal;
            }
            for (int k = 0; k < normals.Length; k++)
            {
                normals[k] = normals[k].sqrMagnitude > 1e-12f ? normals[k].normalized : Vector3.up;
            }
            return normals;
        }

        /// <summary>0 up to <paramref name="from"/>, 1 from <paramref name="to"/> on, eased between (Mathf.SmoothStep is another thing: it blends two values).</summary>
        private static float Ramp(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3.0f - 2.0f * t);
        }

        /// <summary>Smooth noise, 0 to 1, the same again every <paramref name="period"/> along x (so the bag's seam does not show).</summary>
        private static float Noise(float x, float y, int period)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3.0f - 2.0f * fx);
            fy = fy * fy * (3.0f - 2.0f * fy);
            float a = Hash(Wrap(x0, period), y0), b = Hash(Wrap(x0 + 1, period), y0);
            float c = Hash(Wrap(x0, period), y0 + 1), d = Hash(Wrap(x0 + 1, period), y0 + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>
        /// Flat-sided cells (the nearest of a scatter of points, one to a square): how far a place is from its cell's edge
        /// (<paramref name="edge"/>, 0 on it), and a number of the cell's own, 0 to 1 (<paramref name="cell"/>). The same again every
        /// <paramref name="period"/> along x.
        /// </summary>
        private static void Facets(float x, float y, int period, out float edge, out float cell)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float nearest = float.MaxValue, second = float.MaxValue;
            cell = 0.0f;
            for (int j = -1; j <= 1; j++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    int cx = x0 + i, cy = y0 + j, wrapped = Wrap(cx, period);
                    float px = cx + Hash(wrapped, cy * 2 + 101), py = cy + Hash(wrapped + 57, cy * 2 + 7);
                    float distance = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (distance < nearest)
                    {
                        second = nearest;
                        nearest = distance;
                        cell = Hash(wrapped + 911, cy + 13);
                    }
                    else if (distance < second)
                    {
                        second = distance;
                    }
                }
            }
            edge = second - nearest;
        }

        private static int Wrap(int x, int period) => ((x % period) + period) % period;

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
