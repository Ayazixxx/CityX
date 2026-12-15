using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The iris of an eyeball (SourceArt/CyclopsPerson/eye.py): a clear dome standing a little off the ball, its picture coloured here from how
    /// light each place of it is and where the pupil is. Wet as the flesh is (CityXScales.hlsl), so one glint runs over ball and iris alike.
    /// </summary>
    public static class Iris
    {
        public static readonly Color32 Blue = new Color32(58, 134, 208, 255);
        public static readonly Color32 Pupil = new Color32(4, 4, 6, 255);

        private const string PictureResource = "Species/CyclopsIris";

        /// <summary>A bare spot of slime on the flesh picture (SourceArt/CyclopsPerson/game_data.py, WET).</summary>
        private static readonly Vector2 WetPlace = new Vector2(872.0f, 1104.0f) / 2048.0f;

        /// <summary>Half the angle it takes up of the ball, degrees; how far its rim and its middle stand off the ball, metres.</summary>
        public const float HalfAngle = 32.0f;

        private const float RimOff = 0.0015f, MiddleOff = 0.0165f;
        private const int Rings = 8, Sides = 48;

        private static Mesh _mesh;
        private static Material _material;

        /// <summary>An iris on the front of <paramref name="head"/>, drawn, lit and shadowed as the head is.</summary>
        public static GameObject On(MeshRenderer head)
        {
            var iris = new GameObject(EyeBall.IrisName) { layer = head.gameObject.layer };
            iris.transform.SetParent(head.transform, false);
            iris.AddComponent<MeshFilter>().sharedMesh = _mesh != null ? _mesh : _mesh = Dome(FusedBodyShape.HeadRadius);
            var renderer = iris.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LookOn(head.sharedMaterial);
            renderer.shadowCastingMode = head.shadowCastingMode;
            renderer.renderingLayerMask = head.renderingLayerMask;
            return iris;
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

        private static Material LookOn(Material skin)
        {
            if (_material != null)
            {
                return _material;
            }
            _material = new Material(skin) { name = "Iris", mainTexture = Coloured(Resources.Load<Texture2D>(PictureResource), Blue, Pupil) };
            PaintFinish.Wear(_material, null);
            foreach (string colour in new[] { "_BaseColor", "_Color" })
            {
                if (_material.HasProperty(colour)) _material.SetColor(colour, Color.white);
            }
            return _material;
        }

        /// <summary>The picture in its colours: its red how light the iris is, its green where the pupil is.</summary>
        public static Texture2D Coloured(Texture2D picture, Color iris, Color pupil)
        {
            Color32[] texels = picture.GetPixels32();
            for (int i = 0; i < texels.Length; i++)
            {
                texels[i] = Color.Lerp(iris * (texels[i].r / 255.0f), pupil, texels[i].g / 255.0f);
                texels[i].a = byte.MaxValue;
            }
            var coloured = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, true) { name = "IrisColoured", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            coloured.SetPixels32(texels);
            coloured.Apply(true, true);
            return coloured;
        }
    }
}
