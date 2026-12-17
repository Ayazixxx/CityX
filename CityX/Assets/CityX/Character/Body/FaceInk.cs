using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>What is dark of a nose while it is being made: shapes lying on the head, or on a nose that stands out of it, all in the one colour (FaceColours).</summary>
    internal sealed class FaceInk
    {
        /// <summary>Where a place on the face is in the head's own space, and the way the skin faces there.</summary>
        public delegate (Vector3 At, Vector3 Normal) Skin(Vector2 place);

        private const int OvalEdges = 16;

        private readonly List<Vector3> _positions = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _places = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();
        private readonly Skin _skin;

        public FaceInk(Skin skin)
        {
            _skin = skin;
        }

        /// <summary>The bare head, for places in metres over it.</summary>
        public static (Vector3 At, Vector3 Normal) OnTheHead(Vector2 place)
        {
            Vector3 way = EyeShape.OnTheHead(place);
            return (way * FusedBodyShape.HeadRadius, way);
        }

        /// <summary>A corner there, just off the skin; which it is.</summary>
        public int Corner(Vector2 place)
        {
            (Vector3 at, Vector3 normal) = _skin(place);
            _positions.Add(at + normal * NoseShape.Off);
            _normals.Add(normal);
            _places.Add(FaceColours.PlaceOf(FaceColours.Part.Inside));
            return _positions.Count - 1;
        }

        /// <summary>The piece between four corners, the first two and the last two each from left to right for whoever looks at it, the first two the upper.</summary>
        public void Piece(int upperLeft, int upperRight, int lowerLeft, int lowerRight)
        {
            _triangles.AddRange(new[] { upperLeft, upperRight, lowerLeft, lowerLeft, upperRight, lowerRight });
        }

        public void Oval(Vector2 middle, Vector2 reach, float lean)
        {
            int at = Corner(middle);
            Quaternion turn = Quaternion.Euler(0.0f, 0.0f, lean);
            for (int i = 0; i < OvalEdges; i++)
            {
                float round = i * 2.0f * Mathf.PI / OvalEdges;
                Corner(middle + (Vector2)(turn * new Vector2(Mathf.Cos(round) * reach.x, Mathf.Sin(round) * reach.y)));
                _triangles.AddRange(new[] { at, at + 1 + (i + 1) % OvalEdges, at + 1 + i });
            }
        }

        /// <summary>A line through <paramref name="points"/>, smoothly: where each is and, third, half as thick as the line is there.</summary>
        public void Line(Vector3[] points)
        {
            const int Steps = 6;
            int left = -1, right = -1;
            for (int i = 0; i <= (points.Length - 1) * Steps; i++)
            {
                int from = Mathf.Min(i / Steps, points.Length - 2);
                Vector3 before = points[Mathf.Max(from - 1, 0)], a = points[from], b = points[from + 1], after = points[Mathf.Min(from + 2, points.Length - 1)];
                float t = i / (float)Steps - from;
                Vector3 at = 0.5f * (2.0f * a + (b - before) * t + (2.0f * before - 5.0f * a + 4.0f * b - after) * (t * t) + (3.0f * a - before - 3.0f * b + after) * (t * t * t));
                Vector3 on = 0.5f * (b - before + 2.0f * t * (2.0f * before - 5.0f * a + 4.0f * b - after) + 3.0f * t * t * (3.0f * a - before - 3.0f * b + after));
                Vector2 aside = new Vector2(-on.y, on.x).normalized * Mathf.Max(at.z, 0.0f);
                int nextLeft = Corner((Vector2)at + aside), nextRight = Corner((Vector2)at - aside);
                if (i > 0) Piece(nextLeft, nextRight, left, right);
                (left, right) = (nextLeft, nextRight);
            }
        }

        public Mesh Made(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_positions);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _places);
            mesh.SetTriangles(_triangles, 0);
            return mesh;
        }
    }
}
