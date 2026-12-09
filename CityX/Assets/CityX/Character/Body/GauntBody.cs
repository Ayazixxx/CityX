using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The body made thin (owner, 2026-12-08, of the Plastivores: "they should have like a skinny mal nuirished look"). Every body in the game
    /// is the one fused mesh (FusedBodyShape), as thick as its radii say. This pulls that mesh's skin in toward its bones: each bone has a
    /// line (a limb's from its joint to the next, the trunk's straight up), and what is skinned to it comes this much nearer the line.
    ///
    /// THE MESH IS MOVED, NOT REMADE. The same vertices, triangles, paint coordinates and skin weights, on the same skeleton: so a thin body
    /// is painted with the creator's paint as it is, plays every animation, and is as tall. Only how far the skin stands off the bones
    /// changes, never where along them it is, so no limb gets shorter. The head is a mesh of its own and stays the size it is.
    /// </summary>
    public static class GauntBody
    {
        /// <summary>
        /// What a bone does to the skin on it: its line (through <see cref="Start"/>, along <see cref="Along"/>), and how much of the skin's
        /// distance off that line is kept, sideways and front to back (1: all of it, the body as it is).
        /// </summary>
        public readonly struct Part
        {
            public readonly Vector3 Start;
            public readonly Vector3 Along;
            public readonly float Across;
            public readonly float Deep;

            public Part(Vector3 start, Vector3 along, float across, float deep)
            {
                Start = start;
                Along = along.sqrMagnitude > 1e-8f ? along.normalized : Vector3.up;
                Across = across;
                Deep = deep;
            }

            /// <summary>A bone that leaves the skin on it where it is.</summary>
            public static readonly Part Untouched = new Part(Vector3.zero, Vector3.up, 1.0f, 1.0f);

            public bool IsUntouched => Across == 1.0f && Deep == 1.0f;

            /// <summary>Sideways off the line: the body's own left to right, as near as the line allows.</summary>
            private Vector3 Side
            {
                get
                {
                    Vector3 side = Vector3.right - Along * Vector3.Dot(Vector3.right, Along);
                    return side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.Cross(Along, Vector3.forward).normalized;
                }
            }

            public Vector3 Thinned(Vector3 point)
            {
                Vector3 side = Side;
                Vector3 front = Vector3.Cross(Along, side);
                Vector3 off = point - Start;
                return point - side * (Vector3.Dot(off, side) * (1.0f - Across)) - front * (Vector3.Dot(off, front) * (1.0f - Deep));
            }

            /// <summary>The way the skin faces once it is thinned: a side pulled in more than the other turns the surface toward it.</summary>
            public Vector3 Facing(Vector3 normal)
            {
                Vector3 side = Side;
                Vector3 front = Vector3.Cross(Along, side);
                return normal + side * (Vector3.Dot(normal, side) * (1.0f / Across - 1.0f)) + front * (Vector3.Dot(normal, front) * (1.0f / Deep - 1.0f));
            }
        }

        /// <summary>
        /// Thins a skinned mesh's vertices and normals in place: each vertex as its bones would have it, shared out by its skin weights, so the
        /// skin over a joint goes smoothly from one bone's thickness to the next's.
        /// </summary>
        public static void Thin(Vector3[] vertices, Vector3[] normals, BoneWeight[] weights, Part[] parts)
        {
            for (int i = 0; i < vertices.Length; i++)
            {
                BoneWeight weight = weights[i];
                Vector3 point = vertices[i], normal = normals[i];
                Vector3 thinned = Vector3.zero, facing = Vector3.zero;
                Share(parts, weight.boneIndex0, weight.weight0, point, normal, ref thinned, ref facing);
                Share(parts, weight.boneIndex1, weight.weight1, point, normal, ref thinned, ref facing);
                Share(parts, weight.boneIndex2, weight.weight2, point, normal, ref thinned, ref facing);
                Share(parts, weight.boneIndex3, weight.weight3, point, normal, ref thinned, ref facing);
                float total = weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3;
                if (total <= 0.0f)
                {
                    continue;
                }
                vertices[i] = thinned / total;
                normals[i] = facing.sqrMagnitude > 1e-10f ? facing.normalized : normal;
            }
        }

        private static void Share(Part[] parts, int bone, float weight, Vector3 point, Vector3 normal, ref Vector3 thinned, ref Vector3 facing)
        {
            if (weight <= 0.0f)
            {
                return;
            }
            Part part = bone >= 0 && bone < parts.Length ? parts[bone] : Part.Untouched;
            thinned += part.Thinned(point) * weight;
            facing += part.Facing(normal) * weight;
        }
    }
}
