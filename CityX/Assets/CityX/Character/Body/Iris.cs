using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The iris of an eyeball (SourceArt/CyclopsPerson/eye.py): a clear dome standing a little off the ball, its picture coloured here from how
    /// light each place of it is and where the pupil is. Wet as the flesh is (CityXScales.hlsl), so one glint runs over ball and iris alike.
    /// </summary>
    public static class Iris
    {
        public static readonly Color32 Pupil = new Color32(4, 4, 6, 255);

        private static readonly Color32 Glint = new Color32(255, 255, 255, 255);

        private const string PictureResource = "Species/CyclopsIris";

        private const int PictureSize = 256;

        /// <summary>A bare spot of slime on the flesh picture (SourceArt/CyclopsPerson/game_data.py, WET).</summary>
        private static readonly Vector2 WetPlace = new Vector2(872.0f, 1104.0f) / 2048.0f;

        /// <summary>Half the angle it takes up of the ball, degrees; how far its rim and its middle stand off the ball, metres.</summary>
        public const float HalfAngle = 32.0f;

        private const float RimOff = 0.0015f, MiddleOff = 0.0165f;
        private const int Rings = 8, Sides = 48;

        private static Mesh _mesh;

        private static readonly Dictionary<Color32, Material> Made = new Dictionary<Color32, Material>();

        private static Color32[] _uncoloured;

        /// <summary>An iris on the front of <paramref name="head"/>, drawn, lit and shadowed as the head is; its colour is the face's (EyeBall.Colour).</summary>
        public static GameObject On(MeshRenderer head)
        {
            MeshRenderer iris = BodySurface.AddToHead(head, EyeBall.IrisName);
            iris.GetComponent<MeshFilter>().sharedMesh = _mesh != null ? _mesh : _mesh = Dome(FusedBodyShape.HeadRadius);
            iris.sharedMaterial = For(Core.Eyes.Blue, head.sharedMaterial);
            return iris.gameObject;
        }

        /// <summary>The dome, facing +z, over a ball of <paramref name="radius"/>.</summary>
        public static Mesh Dome(float radius)
        {
            var positions = new Vector3[(Rings + 1) * Sides];
            var normals = new Vector3[positions.Length];
            var picture = new Vector2[positions.Length];
            var places = new Vector2[positions.Length];
            var triangles = new int[Rings * Sides * 6];
            for (int ring = 0, v = 0; ring <= Rings; ring++)
            {
                float share = ring / (float)Rings, angle = share * HalfAngle * Mathf.Deg2Rad;
                float off = Mathf.Lerp(MiddleOff, RimOff, share * share), reach = radius + off;
                float falls = 2.0f * share * (MiddleOff - RimOff) / (HalfAngle * Mathf.Deg2Rad) / reach;   // how steeply it comes down to its rim
                for (int side = 0; side < Sides; side++, v++)
                {
                    float round = side * 2.0f * Mathf.PI / Sides;
                    var outward = new Vector3(Mathf.Cos(round), Mathf.Sin(round), 0.0f);
                    Vector3 from = outward * Mathf.Sin(angle) + Vector3.forward * Mathf.Cos(angle);
                    Vector3 along = outward * Mathf.Cos(angle) - Vector3.forward * Mathf.Sin(angle);
                    positions[v] = from * reach;
                    normals[v] = (from + along * falls).normalized;
                    picture[v] = new Vector2(0.5f, 0.5f) + new Vector2(outward.x, outward.y) * (share * 0.5f);
                    places[v] = WetPlace;
                }
            }
            for (int ring = 0, t = 0; ring < Rings; ring++)
            {
                for (int side = 0; side < Sides; side++)
                {
                    int a = ring * Sides + side, b = ring * Sides + (side + 1) % Sides;
                    foreach (int corner in new[] { a, a + Sides, b + Sides, a, b + Sides, b }) triangles[t++] = corner;
                }
            }
            var mesh = new Mesh { name = "Iris", vertices = positions, normals = normals, uv = picture, uv2 = places, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>What an iris of a colour is drawn in, lit and wet as the skin <paramref name="skin"/> of its ball: one for each colour, shared by every ball that has it and kept.</summary>
        public static Material For(Color colour, Material skin)
        {
            if (Made.TryGetValue(colour, out Material material) && material != null)
            {
                return material;
            }
            Texture2D picture = MakePicture();
            Colour(picture, colour);
            return Made[colour] = Make(picture, skin);
        }

        internal static Texture2D MakePicture()
        {
            return new Texture2D(PictureSize, PictureSize, TextureFormat.RGBA32, true) { name = "IrisColoured", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        }

        internal static void Colour(Texture2D picture, Color colour)
        {
            _uncoloured ??= Resources.Load<Texture2D>(PictureResource).GetPixels32();
            picture.SetPixels32(Coloured(_uncoloured, colour));
            picture.Apply();
        }

        internal static Material Make(Texture2D picture, Material skin)
        {
            var material = new Material(skin) { name = "Iris", mainTexture = picture };
            PaintFinish.Wear(material, null);
            foreach (string colour in new[] { "_BaseColor", "_Color" })
            {
                if (material.HasProperty(colour)) material.SetColor(colour, Color.white);
            }
            return material;
        }

        /// <summary>
        /// A picture of an iris in its colours: its red how light the iris is, its green where the pupil is, its blue where a glint is drawn on it, its
        /// alpha where there is any of it.
        /// </summary>
        internal static Color32[] Coloured(Color32[] picture, Color iris)
        {
            var coloured = new Color32[picture.Length];
            for (int i = 0; i < coloured.Length; i++)
            {
                Color32 at = picture[i];
                if (at.a == 0 && at.b == 0)
                {
                    continue;
                }
                Color32 colour = Color.Lerp(iris * (at.r / 255.0f), Pupil, at.g / 255.0f);
                colour = Color32.Lerp(colour, Glint, at.b / 255.0f);
                colour.a = at.a > at.b ? at.a : at.b;
                coloured[i] = colour;
            }
            return coloured;
        }
    }
}
