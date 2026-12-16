using System.Collections.Generic;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A model bitten through: what of a mesh is on one side of a plane, cut clean across its triangles. Plain geometry, made once a bite.
    /// </summary>
    public static class BittenMesh
    {
        private struct Corner
        {
            public Vector3 Position, Normal;
            public Vector2 Uv;

            public static Corner Between(in Corner a, in Corner b, float t) => new Corner
            {
                Position = Vector3.LerpUnclamped(a.Position, b.Position, t),
                Normal = Vector3.LerpUnclamped(a.Normal, b.Normal, t).normalized,
                Uv = Vector2.LerpUnclamped(a.Uv, b.Uv, t),
            };
        }

        /// <summary><paramref name="source"/> carried by <paramref name="place"/> into another frame, whole.</summary>
        public static Mesh Placed(Mesh source, Matrix4x4 place)
        {
            var mesh = new Mesh { name = source.name, indexFormat = source.indexFormat };
            Vector3[] positions = source.vertices, normals = source.normals;
            Matrix4x4 turn = place.inverse.transpose;
            for (int i = 0; i < positions.Length; i++)
            {
                positions[i] = place.MultiplyPoint3x4(positions[i]);
            }
            for (int i = 0; i < normals.Length; i++)
            {
                normals[i] = turn.MultiplyVector(normals[i]).normalized;
            }
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.uv = source.uv;
            mesh.subMeshCount = source.subMeshCount;
            bool insideOut = place.determinant < 0.0f;
            for (int s = 0; s < source.subMeshCount; s++)
            {
                int[] triangles = source.GetTriangles(s);
                if (insideOut)
                {
                    System.Array.Reverse(triangles);
                }
                mesh.SetTriangles(triangles, s);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// What of <paramref name="source"/> is behind <paramref name="bite"/> (the side its normal points away from). <paramref name="solid"/>: the
        /// cut is filled in, with the first material; a hollow thing's is left open.
        /// </summary>
        public static Mesh Behind(Mesh source, Plane bite, bool solid)
        {
            Vector3[] positions = source.vertices, normals = source.normals;
            Vector2[] uvs = source.uv;
            var corners = new List<Corner>();
            var edge = new List<Vector3>();
            var kept = new List<Corner>(4);
            var triangles = new List<int>[source.subMeshCount];
            for (int s = 0; s < triangles.Length; s++)
            {
                triangles[s] = new List<int>();
                int[] from = source.GetTriangles(s);
                for (int t = 0; t < from.Length; t += 3)
                {
                    kept.Clear();
                    int cuts = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        Corner a = At(from[t + k]), b = At(from[t + (k + 1) % 3]);
                        float da = bite.GetDistanceToPoint(a.Position), db = bite.GetDistanceToPoint(b.Position);
                        if (da <= 0.0f)
                        {
                            kept.Add(a);
                        }
                        if (da <= 0.0f != db <= 0.0f)
                        {
                            Corner cut = Corner.Between(a, b, da / (da - db));
                            kept.Add(cut);
                            edge.Add(cut.Position);
                            cuts++;
                        }
                    }
                    if (cuts == 1)
                    {
                        edge.RemoveAt(edge.Count - 1);   // (a corner right on the plane: no edge of the cut)
                    }
                    for (int k = 2; k < kept.Count; k++)
                    {
                        Triangle(triangles[s], kept[0], kept[k - 1], kept[k]);
                    }
                }
            }
            if (solid && edge.Count > 0 && triangles.Length > 0)
            {
                Fill(triangles[0], edge, bite.normal);
            }
            return Built();

            Corner At(int i) => new Corner
            {
                Position = positions[i], Normal = i < normals.Length ? normals[i] : Vector3.up, Uv = i < uvs.Length ? uvs[i] : Vector2.zero,
            };

            void Triangle(List<int> into, in Corner a, in Corner b, in Corner c)
            {
                into.Add(corners.Count);
                into.Add(corners.Count + 1);
                into.Add(corners.Count + 2);
                corners.Add(a);
                corners.Add(b);
                corners.Add(c);
            }

            void Fill(List<int> into, List<Vector3> ends, Vector3 facing)
            {
                Vector3 middle = Vector3.zero;
                foreach (Vector3 end in ends)
                {
                    middle += end / ends.Count;
                }
                for (int i = 0; i + 1 < ends.Count; i += 2)
                {
                    bool turned = Vector3.Dot(Vector3.Cross(ends[i] - middle, ends[i + 1] - middle), facing) < 0.0f;
                    Triangle(into, new Corner { Position = middle, Normal = facing }, new Corner { Position = ends[turned ? i + 1 : i], Normal = facing },
                        new Corner { Position = ends[turned ? i : i + 1], Normal = facing });
                }
            }

            Mesh Built()
            {
                var mesh = new Mesh { name = source.name + " (bitten)", indexFormat = corners.Count > ushort.MaxValue ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(corners.ConvertAll(c => c.Position));
                mesh.SetNormals(corners.ConvertAll(c => c.Normal));
                mesh.SetUVs(0, corners.ConvertAll(c => c.Uv));
                mesh.subMeshCount = triangles.Length;
                for (int s = 0; s < triangles.Length; s++)
                {
                    mesh.SetTriangles(triangles[s], s);
                }
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
