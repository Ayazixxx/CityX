using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// An eye lying on the head, at every step from open to shut: the white in its outline (EyeOutline) with the pupil in its middle and a black edge
    /// round it, as everything in the game has. The lids are the head itself: shutting, the white and its pupil are covered from above and below, and what
    /// is left is the edge, a line. So the lids are the colour, the paint, the scales or the metal of the head they are on. With a detailed pupil, or one
    /// the player drew, the white is all one picture instead (EyePicture), covered the same way. Every step is a mesh of its own, made when it is first
    /// needed and shared by every eye that is the same, wherever on a head it is (FaceEyes turns it there).
    /// </summary>
    public sealed class EyeShape
    {
        /// <summary>How far they stand off the head: enough that its own flat faces, seen from far off, never come through.</summary>
        public const float Off = 0.0015f;

        /// <summary>How many steps there are between open and shut.</summary>
        public const int Steps = 10;

        /// <summary>What is on the white: a plain pupil, the player's drawing, its mirror image, or the iris, which is upright however the eye is turned.</summary>
        private const int Plain = 0, Drawing = 1, DrawingMirrored = 2, IrisUpright = 3;

        /// <summary>So many degrees of an eye's turn share one iris.</summary>
        private const int IrisTurns = 15;

        /// <summary>The bands down a cut, from its bottom to its top, what each is drawn as and how many pieces it is cut in: the head is round.</summary>
        private static readonly (FaceColours.Part Part, int Pieces)[] Bands =
        {
            (FaceColours.Part.Inside, 1), (FaceColours.Part.EyeWhite, 4), (FaceColours.Part.Pupil, 3), (FaceColours.Part.EyeWhite, 4), (FaceColours.Part.Inside, 1),
        };

        private static readonly Dictionary<(EyeOutline, bool, int), EyeShape> Known = new Dictionary<(EyeOutline, bool, int), EyeShape>();

        private readonly EyeOutline _outline;
        private readonly bool _mirrored;
        private readonly int _on;
        private readonly Mesh[] _steps = new Mesh[Steps + 1];

        private EyeShape(EyeOutline outline, bool mirrored, int on)
        {
            (_outline, _mirrored, _on) = (outline, mirrored, on);
        }

        /// <summary>The eye of <paramref name="look"/> on one side of the head, 1 the body's right and -1 its left.</summary>
        public static EyeShape For(FaceLook look, int side)
        {
            EyeOutline outline = EyeOutline.Of(look.Eyes, look.EyesSize);
            bool mirrored = !outline.Even && side > 0 != look.EyesFlipped;
            int on = Plain;
            if (look.HasDrawnPupil)
            {
                on = (outline.Even ? look.EyesFlipped : mirrored) ? DrawingMirrored : Drawing;
            }
            else if (look.HasPupilPicture)
            {
                on = IrisUpright + Mathf.RoundToInt(Mathf.Repeat(-side * look.EyesTurn, 360.0f) / IrisTurns) % (360 / IrisTurns);
            }
            if (!Known.TryGetValue((outline, mirrored, on), out EyeShape shape))
            {
                shape = new EyeShape(outline, mirrored, on);
                Known.Add((outline, mirrored, on), shape);
            }
            return shape;
        }

        public static int StepOf(float shut) => Mathf.RoundToInt(Mathf.Clamp01(shut) * Steps);

        /// <summary>The eye in the middle of the face, in the head's own space, <paramref name="shut"/> so far: 0 open to 1 shut, its white and pupil in
        /// their colours (FaceColours) or, with a picture on it, laid out for that.</summary>
        public Mesh At(float shut)
        {
            int step = StepOf(shut);
            Mesh made = _steps[step];
            return made != null ? made : _steps[step] = Make(step / (float)Steps);
        }

        /// <summary>The heights that part the bands at a cut, from its bottom to its top.</summary>
        private void Heights(EyeOutline.Cut cut, float shut, float[] into)
        {
            float pupil = EyeOutline.HalfHeight(EyeOutline.PupilRadius * _outline.Scale, cut.Along);
            into[0] = Mathf.Lerp(cut.Under, cut.Meet - cut.Line, shut);
            into[1] = Mathf.Lerp(cut.Low, cut.Meet, shut);
            into[4] = Mathf.Lerp(cut.High, cut.Meet, shut);
            into[5] = Mathf.Lerp(cut.Over, cut.Meet + cut.Line, shut);
            into[2] = Mathf.Clamp(-pupil, into[1], into[4]);
            into[3] = Mathf.Clamp(pupil, into[1], into[4]);
        }

        private Mesh Make(float shut)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var places = new List<Vector2>();
            var triangles = new List<int>();
            var heights = new float[Bands.Length + 1];
            foreach (EyeOutline.Cut cut in _outline.Cuts)
            {
                Heights(cut, shut, heights);
                for (int band = 0; band < Bands.Length; band++)
                {
                    for (int piece = 0; piece <= Bands[band].Pieces; piece++)
                    {
                        Vector2 at = _outline.Place(cut.Along, Mathf.Lerp(heights[band], heights[band + 1], piece / (float)Bands[band].Pieces));
                        Vector3 way = OnTheHead(_mirrored ? new Vector2(-at.x, at.y) : at);
                        positions.Add(way * (FusedBodyShape.HeadRadius + Off));
                        normals.Add(way);
                        places.Add(PictureOf(at, Bands[band].Part));
                    }
                }
            }
            int cuts = _outline.Cuts.Length, down = positions.Count / cuts;
            for (int column = 0; column + 1 < cuts; column++)
            {
                for (int band = 0, row = 0; band < Bands.Length; row += Bands[band].Pieces + 1, band++)
                {
                    for (int piece = 0; piece < Bands[band].Pieces; piece++)
                    {
                        int a = column * down + row + piece, b = a + down;
                        Face(triangles, a, b, a + 1);
                        Face(triangles, a + 1, b, b + 1);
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

        private void Face(List<int> triangles, int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(_mirrored ? b : c);
            triangles.Add(_mirrored ? c : b);
        }

        /// <summary>Where on its material's picture a place on the eye, of so and such a part, is.</summary>
        private Vector2 PictureOf(Vector2 at, FaceColours.Part part)
        {
            if (_on == Plain)
            {
                return FaceColours.PlaceOf(part);
            }
            if (part == FaceColours.Part.Inside)
            {
                return EyePicture.PlaceOfEdge;
            }
            if (_on < IrisUpright)
            {
                return EyePicture.PlaceOf(_on == DrawingMirrored && _outline.Even ? new Vector2(-at.x, at.y) : at, _outline.Reach);
            }
            if (_mirrored) at.x = -at.x;
            float turn = (_on - IrisUpright) * IrisTurns * Mathf.Deg2Rad, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            return EyePicture.PlaceOf(new Vector2(cos * at.x - sin * at.y, sin * at.x + cos * at.y), IrisPupil.Reach * _outline.Scale);
        }

        /// <summary>The way from the head's middle to a place on it, given in metres over its surface from the middle of the face, to the right and up for
        /// whoever looks at it: a circle there is a circle.</summary>
        public static Vector3 OnTheHead(Vector2 at)
        {
            float off = at.magnitude, angle = off / FusedBodyShape.HeadRadius;
            float outward = off > 1e-6f ? Mathf.Sin(angle) / off : 1.0f / FusedBodyShape.HeadRadius;
            return new Vector3(-at.x * outward, at.y * outward, Mathf.Cos(angle));
        }

        /// <summary>The other way: the place on the head that <paramref name="way"/> goes to.</summary>
        public static Vector2 PlaceOn(Vector3 way)
        {
            var across = new Vector2(-way.x, way.y);
            return across.normalized * (Mathf.Atan2(across.magnitude, way.z) * FusedBodyShape.HeadRadius);
        }
    }
}
