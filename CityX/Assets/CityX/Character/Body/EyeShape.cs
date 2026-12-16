using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A round eye lying on the head (owner, 2026-12-15: "a perfectly round circle white another circle inside in the center"), at every step
    /// from open to shut: a white disc with the pupil in its middle and a black edge round it, as everything in the game has. The lids are the head
    /// itself: shutting, the disc and its pupil are covered from above and below, and what is left is the edge, a line that sags a little. So the lids
    /// are the colour, the paint, the scales or the metal of the head they are on. With a detailed pupil, or one the player drew, the disc is all one
    /// picture instead (EyePicture), covered the same way. Every step is a mesh of its own, made when it is first needed and
    /// shared by every eye there is: the two of a head are the same one, turned to their places (Core.Eyes.TurnTo).
    /// </summary>
    public static class EyeShape
    {
        /// <summary>The disc, its pupil, and the black edge round the disc, metres over the head's surface.</summary>
        public const float Radius = 0.078f, PupilRadius = 0.034f, Edge = 0.0055f;

        /// <summary>How far they stand off the head: enough that its own flat faces, seen from far off, never come through.</summary>
        public const float Off = 0.0015f;

        /// <summary>How many steps there are between open and shut.</summary>
        public const int Steps = 10;

        /// <summary>How far under the middle of the eye the shut lids meet, at their lowest.</summary>
        private const float Sag = 0.022f;

        /// <summary>How finely a half of the eye's width is cut: from the middle to the pupil's side, on to the disc's, and the edge.</summary>
        private const int ColumnsInPupil = 7, ColumnsInWhite = 9;

        /// <summary>The bands down a column, from its bottom to its top, what each is drawn as and how many pieces it is cut in: the head is round.</summary>
        private static readonly (FaceColours.Part Part, int Pieces)[] Bands =
        {
            (FaceColours.Part.Inside, 1), (FaceColours.Part.EyeWhite, 4), (FaceColours.Part.Pupil, 3), (FaceColours.Part.EyeWhite, 4), (FaceColours.Part.Inside, 1),
        };

        private static readonly float[] Columns = MakeColumns();

        private static readonly Mesh[,] Made = new Mesh[2, Steps + 1];   // (with the round pupil, with a picture)

        /// <summary>An eye in the middle of the face, in the head's own space, <paramref name="shut"/> so far: 0 open to 1 shut, its white and
        /// pupil in their colours (FaceColours) or, where its pupil is a <paramref name="picture"/>, laid out for that.</summary>
        public static Mesh At(float shut, bool picture = false)
        {
            int step = Mathf.RoundToInt(Mathf.Clamp01(shut) * Steps);
            ref Mesh made = ref Made[picture ? 1 : 0, step];
            return made != null ? made : made = Make(step / (float)Steps, picture);
        }

        /// <summary>Across an eye, from one side to the other: close together where the circles turn down, so that they are round.</summary>
        private static float[] MakeColumns()
        {
            var half = new List<float>();
            for (int i = 0; i <= ColumnsInPupil; i++) half.Add(PupilRadius * Mathf.Sin(i * Mathf.PI * 0.5f / ColumnsInPupil));
            float from = Mathf.Asin(PupilRadius / Radius);
            for (int i = 1; i <= ColumnsInWhite; i++) half.Add(Radius * Mathf.Sin(Mathf.Lerp(from, Mathf.PI * 0.5f, i / (float)ColumnsInWhite)));
            half.Add(Radius + Edge * 0.6f);
            half.Add(Radius + Edge);
            var all = new float[half.Count * 2 - 1];
            for (int i = 0; i < half.Count; i++)
            {
                all[half.Count - 1 + i] = half[i];
                all[half.Count - 1 - i] = -half[i];
            }
            return all;
        }

        private static float HalfHeight(float radius, float x) => Mathf.Sqrt(Mathf.Max(0.0f, radius * radius - x * x));

        /// <summary>The heights that part the bands at <paramref name="x"/> across an eye, from its bottom to its top.</summary>
        private static void Heights(float x, float shut, float[] into)
        {
            float across = Mathf.Clamp01(Mathf.Abs(x) / Radius), line = -Sag * (1.0f - across * across);
            float open = HalfHeight(Radius, x), outer = HalfHeight(Radius + Edge, x), pupil = HalfHeight(PupilRadius, x);
            float thick = Edge * 0.8f * Mathf.Sqrt(Mathf.Max(0.0f, 1.0f - Mathf.Pow(Mathf.Abs(x) / (Radius + Edge), 4.0f)));   // the shut line, thinning at its ends
            into[0] = Mathf.Lerp(-outer, line - thick, shut);
            into[1] = Mathf.Lerp(-open, line, shut);
            into[4] = Mathf.Lerp(open, line, shut);
            into[5] = Mathf.Lerp(outer, line + thick, shut);
            into[2] = Mathf.Clamp(-pupil, into[1], into[4]);
            into[3] = Mathf.Clamp(pupil, into[1], into[4]);
        }

        private static Mesh Make(float shut, bool picture)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var places = new List<Vector2>();
            var triangles = new List<int>();
            var heights = new float[Bands.Length + 1];
            foreach (float x in Columns)
            {
                Heights(x, shut, heights);
                for (int band = 0; band < Bands.Length; band++)
                {
                    for (int piece = 0; piece <= Bands[band].Pieces; piece++)
                    {
                        float y = Mathf.Lerp(heights[band], heights[band + 1], piece / (float)Bands[band].Pieces);
                        Vector3 way = OnTheHead(x, y);
                        positions.Add(way * (FusedBodyShape.HeadRadius + Off));
                        normals.Add(way);
                        places.Add(!picture ? FaceColours.PlaceOf(Bands[band].Part) : Bands[band].Part == FaceColours.Part.Inside ? EyePicture.PlaceOfEdge : EyePicture.PlaceOf(x, y));
                    }
                }
            }
            int down = positions.Count / Columns.Length;
            for (int column = 0; column + 1 < Columns.Length; column++)
            {
                for (int band = 0, row = 0; band < Bands.Length; row += Bands[band].Pieces + 1, band++)
                {
                    for (int piece = 0; piece < Bands[band].Pieces; piece++)
                    {
                        int a = column * down + row + piece, b = a + down;
                        triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                        triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
                    }
                }
            }
            var mesh = new Mesh { name = "CityXEye" };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, places);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        /// <summary>The way from the head's middle to a place on it, given in metres over its surface from the middle of the face: a circle there is a circle.</summary>
        private static Vector3 OnTheHead(float x, float y)
        {
            float off = Mathf.Sqrt(x * x + y * y), angle = off / FusedBodyShape.HeadRadius;
            float outward = off > 1e-6f ? Mathf.Sin(angle) / off : 1.0f / FusedBodyShape.HeadRadius;
            return new Vector3(x * outward, y * outward, Mathf.Cos(angle));
        }
    }
}
