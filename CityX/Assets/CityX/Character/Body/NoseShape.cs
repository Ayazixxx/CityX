using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A nose lying on the head: the two slits the owner's first lizard person has for one, measured off its picture (docs/FACE_PARTS.md), each the other's
    /// mirror image and as dark as the inside of a mouth. One mesh for each size, made when it is first needed and shared by every head with it, wherever on
    /// the head it is (FaceNose turns it there).
    /// </summary>
    public sealed class NoseShape
    {
        /// <summary>How far it stands off the head: less than the eyes do, which are drawn over it where they meet.</summary>
        public const float Off = 0.0012f;

        /// <summary>How far up the head the middle of it is first put, degrees: where the lizard person has it.</summary>
        private const float UsualUp = -4.0f;

        /// <summary>A slit from its sharp top to its foot, millimetres over the head: how far over the nose's middle, how far from the middle of the face, and half its width there.</summary>
        private static readonly Vector3[] Slit =
        {
            new Vector3(24.7f, 21.7f, 0.0f), new Vector3(22.9f, 21.8f, 1.7f), new Vector3(19.2f, 21.9f, 2.7f), new Vector3(14.5f, 22.0f, 3.2f), new Vector3(9.0f, 21.8f, 3.6f),
            new Vector3(3.0f, 21.7f, 3.9f), new Vector3(-3.0f, 21.8f, 4.0f), new Vector3(-9.0f, 22.1f, 4.0f), new Vector3(-14.5f, 22.6f, 3.9f), new Vector3(-19.0f, 23.1f, 3.6f),
            new Vector3(-22.0f, 23.4f, 2.8f), new Vector3(-24.0f, 23.6f, 1.6f), new Vector3(-24.7f, 23.7f, 0.0f),
        };

        private static readonly Dictionary<int, NoseShape> Known = new Dictionary<int, NoseShape>();

        private readonly float _scale;
        private Mesh _mesh;

        /// <summary>The box it fits in, metres over the head from its middle.</summary>
        public readonly Rect Box;

        private NoseShape(float scale)
        {
            _scale = scale;
            float aside = 0.0f, top = Slit[0].x * Millimetres;
            foreach (Vector3 at in Slit) aside = Mathf.Max(aside, (at.y + at.z) * Millimetres);
            Box = new Rect(-aside, -top, aside * 2.0f, top * 2.0f);
        }

        private float Millimetres => _scale * 0.001f;

        /// <summary>The nose of <paramref name="look"/>; null for none.</summary>
        public static NoseShape For(FaceLook look)
        {
            if (look.Nose != Noses.Slits)
            {
                return null;
            }
            if (!Known.TryGetValue(look.NoseSize, out NoseShape shape))
            {
                Known[look.NoseSize] = shape = new NoseShape(FacePart.ScaleOf(look.NoseSize));
            }
            return shape;
        }

        /// <summary>How the middle of the face is turned to where the nose of <paramref name="look"/> is.</summary>
        public static Quaternion TurnTo(FaceLook look) => Quaternion.AngleAxis(-UsualUp - look.NoseUp, Vector3.right);

        /// <summary>It in the middle of the face, in the head's own space, all in the one dark colour (FaceColours).</summary>
        public Mesh Mesh => _mesh != null ? _mesh : _mesh = Make();

        private Mesh Make()
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var places = new List<Vector2>();
            var triangles = new List<int>();
            for (int side = -1; side <= 1; side += 2)
            {
                int first = positions.Count;
                foreach (Vector3 at in Slit)
                {
                    for (int edge = -1; edge <= 1; edge += 2)
                    {
                        Vector3 way = EyeShape.OnTheHead(new Vector2(side * at.y + edge * at.z, at.x) * Millimetres);
                        positions.Add(way * (FusedBodyShape.HeadRadius + Off));
                        normals.Add(way);
                        places.Add(FaceColours.PlaceOf(FaceColours.Part.Inside));
                    }
                }
                for (int a = first; a + 3 < positions.Count; a += 2)
                {
                    triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
                }
            }
            var mesh = new Mesh { name = "CityXNose" };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, places);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}
