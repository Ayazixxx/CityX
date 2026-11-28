using System.Collections.Generic;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A BRICK OR A ROCK (Items/ThrowingStoneKinds, docs/BRICK_AND_ROCK.md): its model, made here from numbers (no file), where it sits in the
    /// hand, and what it does. Everything is in the HELD frame, as a bottle's is (BottleWeapon): the fist's middle at the origin, the palm's
    /// surface 3 cm toward +Z (the back of the hand is +Z), the fingers running out toward -X and curling round toward -Z, the knuckles along Y
    /// with the thumb's side at +Y. At the game's size: things in the hand are about 2.4 times real ones, as the hands are.
    /// </summary>
    public sealed class StoneShape
    {
        public string ItemId;
        public Color Colour;
        public float Smoothness;

        /// <summary>
        /// Swung, and thrown (base, before Strength). A low-level weapon, as a bottle is (10 and 8 swung, 10 thrown), but it does not break:
        /// a little more than a bottle, and thrown a little more than swung (the owner's rule for the bottle). The rock is heavier and slower.
        /// My numbers.
        /// </summary>
        public float SwingDamage, ThrowDamage;

        /// <summary>How fast it leaves the hand, m/s (a bottle: 16), and its weight lying on the ground, kg.</summary>
        public float ThrowSpeed, Mass;

        /// <summary>Its middle in the held frame: it is thrown from there, and turns about it.</summary>
        public Vector3 Centre;

        /// <summary>The far end of what hits, in the held frame (the swing traces the fist to here).</summary>
        public Vector3 Tip;

        /// <summary>How far the fingers and the thumb close on it (0 open, 1 a fist), and the thumb's turn (BottleWeapon's are 0.85 and -125).</summary>
        public float Fingers, Thumb, ThumbTurn;

        /// <summary>
        /// The owner's model of it, if there is one (an asset path; the brick's is their Meshy brick, trimmed by SourceArt/Brick/brick_trim.py):
        /// fitted to the size and place below (<see cref="Fitted"/>). Without it, <see cref="Build"/> makes one.
        /// </summary>
        public string ModelPath;

        /// <summary>A lumpy ball (a rock) rather than a worn box (a brick).</summary>
        public bool IsRock;

        /// <summary>The model in the held frame.</summary>
        public Model Build() => IsRock
            ? Lumpy(RockRadius, RockFlattened, RockLumps, RockSeed, Centre)
            : RoundedBox(new Vector3(BrickWidth, BrickLength, BrickThickness) * 0.5f, BrickWear, Centre);

        /// <summary>A brick: 2.4 times a real one (21.5 x 10 x 6.5 cm), its end in the fist, standing up out of the thumb's side; its edges a little worn.</summary>
        public const float BrickLength = 0.52f, BrickWidth = 0.24f, BrickThickness = 0.16f, BrickWear = 0.018f;

        /// <summary>How far the brick's middle is up out of the thumb's side of the fist.</summary>
        public const float BrickHeldAbove = 0.08f;

        /// <summary>A rock a little bigger than the brick across (owner: "around the same size maybe a bit bigger"), lumpy and a little flat.</summary>
        public const float RockRadius = 0.2f, RockFlattened = 0.78f, RockLumps = 0.2f;

        /// <summary>Which rock: every rock is this one (a change of seed is a different rock).</summary>
        public const int RockSeed = 1729;

        /// <summary>Where the palm's surface is, along +Z from the fist's middle (SwordWeapon: the handle lies half the palm and its own radius below it).</summary>
        public const float PalmAt = 0.03f;

        private static readonly Dictionary<string, StoneShape> Shapes = new Dictionary<string, StoneShape>
        {
            [ThrowingStoneKinds.Brick] = new StoneShape
            {
                ItemId = ThrowingStoneKinds.Brick,
                Colour = new Color(0.62f, 0.24f, 0.16f),   // fired clay
                Smoothness = 0.08f,
                SwingDamage = 10.0f,
                ThrowDamage = 12.0f,
                ThrowSpeed = 16.0f,
                Mass = 2.5f,
                // Gripped a little below its middle, its broad face on the palm: held by its end, its far end came up against the head.
                Centre = new Vector3(-0.03f, BrickHeldAbove, PalmAt - BrickThickness * 0.5f),
                Tip = new Vector3(-0.03f, BrickHeldAbove + BrickLength * 0.5f, PalmAt - BrickThickness * 0.5f),
                ModelPath = "Assets/CityX/Weapons/Stones/Source/brick.obj",
                Fingers = 0.72f,
                Thumb = 0.5f,
                ThumbTurn = -60.0f,
            },
            [ThrowingStoneKinds.Rock] = new StoneShape
            {
                ItemId = ThrowingStoneKinds.Rock,
                Colour = new Color(0.47f, 0.46f, 0.43f),
                Smoothness = 0.15f,
                SwingDamage = 12.0f,
                ThrowDamage = 14.0f,
                ThrowSpeed = 13.0f,
                Mass = 4.0f,
                // Gripped from above, the palm on its top and the fingers spread down its far side.
                Centre = new Vector3(-0.07f, 0.04f, PalmAt - RockRadius * RockFlattened),
                Tip = new Vector3(-0.07f, 0.04f, PalmAt - 2.0f * RockRadius * RockFlattened),
                Fingers = 0.5f,
                Thumb = 0.35f,
                ThumbTurn = -40.0f,
                IsRock = true,
            },
        };

        public static StoneShape For(string itemId) => itemId != null && Shapes.TryGetValue(itemId, out StoneShape shape) ? shape : null;

        /// <summary>A model: points, their normals, triangles.</summary>
        public sealed class Model
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();

            /// <summary>The same model moved by <paramref name="by"/> (the thrown one is about its own middle).</summary>
            public Model Moved(Vector3 by)
            {
                var moved = new Model();
                foreach (Vector3 v in Vertices)
                {
                    moved.Vertices.Add(v + by);
                }
                moved.Normals.AddRange(Normals);
                moved.Triangles.AddRange(Triangles);
                return moved;
            }

            public Bounds Bounds
            {
                get
                {
                    var bounds = new Bounds(Vertices.Count > 0 ? Vertices[0] : Vector3.zero, Vector3.zero);
                    foreach (Vector3 v in Vertices)
                    {
                        bounds.Encapsulate(v);
                    }
                    return bounds;
                }
            }
        }

        /// <summary>
        /// A model made elsewhere put where this one goes: its longest side along Y (out of the thumb's side), its shortest along Z (against the palm),
        /// as long as <see cref="BrickLength"/> keeping its own proportions, its middle at <see cref="Centre"/>. Turned, never mirrored, so its
        /// faces still look out.
        /// </summary>
        public Model Fitted(Vector3[] vertices, Vector3[] normals, int[] triangles)
        {
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (Vector3 v in vertices)
            {
                bounds.Encapsulate(v);
            }
            Vector3 size = bounds.size;
            int longest = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            int shortest = size.x < size.y && size.x < size.z ? 0 : size.y < size.z ? 1 : 2;
            if (shortest == longest)
            {
                shortest = (longest + 1) % 3;
            }
            int middle = 3 - longest - shortest;
            // Where each of ours comes from: x from the middle side, y from the longest, z from the shortest; an odd shuffle is a mirror, so z turns.
            int[] from = { middle, longest, shortest };
            float handed = Vector3.Dot(Vector3.Cross(Axis(from[0]), Axis(from[1])), Axis(from[2])) > 0.0f ? 1.0f : -1.0f;
            float scale = BrickLength / size[longest];
            var model = new Model();
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i] - bounds.center;
                Vector3 n = normals != null && i < normals.Length ? normals[i] : Vector3.up;
                model.Vertices.Add(Centre + new Vector3(p[from[0]], p[from[1]], p[from[2]] * handed) * scale);
                model.Normals.Add(new Vector3(n[from[0]], n[from[1]], n[from[2]] * handed).normalized);
            }
            model.Triangles.AddRange(triangles);
            return model;
        }

        private static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

        /// <summary>How many rows across a face, and across a worn edge.</summary>
        private const int FaceSteps = 3, EdgeSteps = 3;

        /// <summary>
        /// A box of half-size <paramref name="half"/> whose edges and corners are rounded by <paramref name="wear"/>, about <paramref name="centre"/>:
        /// each face a grid that is flat in the middle and bends round over the edge, so the faces meet with the same normals (one outline, no seams).
        /// </summary>
        public static Model RoundedBox(Vector3 half, float wear, Vector3 centre)
        {
            var model = new Model();
            Vector3 inner = half - Vector3.one * wear;
            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    float[] us = Steps(half[u], wear), vs = Steps(half[v], wear);
                    int start = model.Vertices.Count;
                    foreach (float b in vs)
                    {
                        foreach (float a in us)
                        {
                            Vector3 p = Vector3.zero;
                            p[axis] = sign * half[axis];
                            p[u] = a;
                            p[v] = b;
                            Vector3 core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                            Vector3 normal = (p - core).normalized;
                            model.Vertices.Add(centre + core + normal * wear);
                            model.Normals.Add(normal);
                        }
                    }
                    int columns = us.Length;
                    for (int r = 0; r + 1 < vs.Length; r++)
                    {
                        for (int c = 0; c + 1 < columns; c++)
                        {
                            int i = start + r * columns + c;
                            // Wound so the face looks out along +axis or -axis.
                            if (sign < 0)
                            {
                                model.Triangles.AddRange(new[] { i, i + columns, i + 1, i + 1, i + columns, i + columns + 1 });
                            }
                            else
                            {
                                model.Triangles.AddRange(new[] { i, i + 1, i + columns, i + 1, i + columns + 1, i + columns });
                            }
                        }
                    }
                }
            }
            return model;
        }

        /// <summary>Where a face's rows fall along one side of half-length <paramref name="half"/>: bunched over the worn edges, spread over the flat.</summary>
        private static float[] Steps(float half, float wear)
        {
            var steps = new List<float>();
            for (int i = 0; i <= EdgeSteps; i++)
            {
                steps.Add(-half + wear * (1.0f - Mathf.Cos(i * Mathf.PI * 0.5f / EdgeSteps)));
            }
            for (int i = 1; i < FaceSteps; i++)
            {
                steps.Add(Mathf.Lerp(-half + wear, half - wear, i / (float)FaceSteps));
            }
            for (int i = EdgeSteps; i >= 0; i--)
            {
                steps.Add(half - wear * (1.0f - Mathf.Cos(i * Mathf.PI * 0.5f / EdgeSteps)));
            }
            return steps.ToArray();
        }

        /// <summary>How finely the rock is made: an icosahedron split this many times (642 points at 3).</summary>
        private const int RockSplits = 3;

        /// <summary>
        /// A rock: a ball of <paramref name="radius"/>, flattened to <paramref name="flattened"/> of its height (along Z, the way the palm presses),
        /// its surface pushed in and out by up to <paramref name="lumps"/> of the radius in broad lumps and a little finer ones, the same every time
        /// for the same <paramref name="seed"/>. Smooth normals, about <paramref name="centre"/>.
        /// </summary>
        public static Model Lumpy(float radius, float flattened, float lumps, int seed, Vector3 centre)
        {
            List<Vector3> points = Icosphere(RockSplits, out List<int> triangles);
            var model = new Model();
            foreach (Vector3 dir in points)
            {
                float push = lumps * (0.75f * Noise(dir * 1.6f, seed) + 0.25f * Noise(dir * 4.2f, seed + 1));
                Vector3 p = dir * radius * (1.0f + push);
                p.z *= flattened;
                model.Vertices.Add(centre + p);
                model.Normals.Add(Vector3.zero);
            }
            model.Triangles.AddRange(triangles);
            for (int t = 0; t < triangles.Count; t += 3)
            {
                Vector3 a = model.Vertices[triangles[t]], b = model.Vertices[triangles[t + 1]], c = model.Vertices[triangles[t + 2]];
                Vector3 face = Vector3.Cross(b - a, c - a);
                for (int k = 0; k < 3; k++)
                {
                    model.Normals[triangles[t + k]] += face;
                }
            }
            for (int i = 0; i < model.Normals.Count; i++)
            {
                model.Normals[i] = model.Normals[i].normalized;
            }
            return model;
        }

        /// <summary>Points on the unit ball and triangles facing out (the cross of their first two edges points outward, as Unity's front faces do).</summary>
        private static List<Vector3> Icosphere(int splits, out List<int> triangles)
        {
            float t = (1.0f + Mathf.Sqrt(5.0f)) * 0.5f;
            var points = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < points.Count; i++)
            {
                points[i] = points[i].normalized;
            }
            triangles = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int s = 0; s < splits; s++)
            {
                var halfway = new Dictionary<long, int>();
                var next = new List<int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (!halfway.TryGetValue(key, out int made))
                    {
                        made = points.Count;
                        points.Add(((points[a] + points[b]) * 0.5f).normalized);
                        halfway[key] = made;
                    }
                    return made;
                }
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                triangles = next;
            }
            return points;
        }

        /// <summary>Smooth value noise in -1..1, the same for the same point and seed.</summary>
        public static float Noise(Vector3 p, int seed)
        {
            Vector3Int cell = Vector3Int.FloorToInt(p);
            Vector3 f = p - cell;
            Vector3 s = new Vector3(f.x * f.x * (3 - 2 * f.x), f.y * f.y * (3 - 2 * f.y), f.z * f.z * (3 - 2 * f.z));
            float Corner(int dx, int dy, int dz)
            {
                unchecked
                {
                    uint h = (uint)((cell.x + dx) * 73856093) ^ (uint)((cell.y + dy) * 19349663) ^ (uint)((cell.z + dz) * 83492791) ^ (uint)(seed * 2654435761u);
                    h ^= h >> 13;
                    h *= 0x5bd1e995;
                    h ^= h >> 15;
                    return (h & 0xffff) / 32767.5f - 1.0f;
                }
            }
            float x00 = Mathf.Lerp(Corner(0, 0, 0), Corner(1, 0, 0), s.x), x10 = Mathf.Lerp(Corner(0, 1, 0), Corner(1, 1, 0), s.x);
            float x01 = Mathf.Lerp(Corner(0, 0, 1), Corner(1, 0, 1), s.x), x11 = Mathf.Lerp(Corner(0, 1, 1), Corner(1, 1, 1), s.x);
            return Mathf.Lerp(Mathf.Lerp(x00, x10, s.y), Mathf.Lerp(x01, x11, s.y), s.z);
        }
    }
}
