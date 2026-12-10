using CityX.Wearables;
using CityX.WeaponsEditor;
using UnityEditor;
using UnityEngine;

namespace CityX.WearablesEditor
{
    /// <summary>
    /// Builds the Plastic Bag (docs/PLASTIC_BAG.md; owner, 2026-12-09: "make a plastic bag wearable on head, something like this"): the
    /// shape drawn in code (PlasticBagShape) baked to a mesh, and its crumpling drawn in a small grey picture (PlasticBagShape.Shade)
    /// tinted the bag's pale colour. The film is a little see-through (owner, same day: "make it 90% solid 10% transparent"): how solid
    /// is its colour's alpha, which the bag makes count as it wakes (ThinFilm).
    /// </summary>
    public static class PlasticBagBuilder
    {
        public const string PrefabPath = "Assets/CityX/Wearables/PlasticBag.prefab";
        private const string MeshPath = "Assets/CityX/Wearables/PlasticBagMesh.asset";
        private const string MaterialPath = "Assets/CityX/Wearables/PlasticBag.mat";
        private const string TexturePath = "Assets/CityX/Wearables/PlasticBag.png";

        /// <summary>The picture's size: round the bag, and down it.</summary>
        private const int PictureWidth = 512, PictureHeight = 256;

        /// <summary>How solid the film is: the rest of it is seen through.</summary>
        public const float Opacity = 0.9f;

        public static readonly Color Colour = new Color(0.86f, 0.88f, 0.9f, Opacity);

        /// <summary>Thin plastic: it shines a little.</summary>
        private const float Smoothness = 0.55f;

        /// <summary>The crumpling as a grey picture: across it round the bag, its top the ridge and its bottom the hem.</summary>
        private static void BakePicture()
        {
            var picture = new Texture2D(PictureWidth, PictureHeight, TextureFormat.RGB24, false);
            var pixels = new Color32[PictureWidth * PictureHeight];
            for (int y = 0; y < PictureHeight; y++)
            {
                for (int x = 0; x < PictureWidth; x++)
                {
                    byte grey = (byte)Mathf.RoundToInt(255.0f * PlasticBagShape.Shade((x + 0.5f) / PictureWidth, 1.0f - (y + 0.5f) / PictureHeight));
                    pixels[y * PictureWidth + x] = new Color32(grey, grey, grey, 255);
                }
            }
            picture.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(TexturePath, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceUpdate);
        }

        [MenuItem("CityX/Rebuild Plastic Bag")]
        public static GameObject Build()
        {
            PlasticBagShape.Build(out Vector3[] vertices, out Vector3[] normals, out Vector2[] uv, out int[] triangles);
            Mesh mesh = HeldModelBaker.Save(MeshPath, "PlasticBagMesh", vertices, normals, triangles, uv);
            BakePicture();

            var root = new GameObject("PlasticBag");
            try
            {
                var model = new GameObject(PlasticBag.ModelName);
                model.transform.SetParent(root.transform, false);
                model.AddComponent<MeshFilter>().sharedMesh = mesh;
                model.AddComponent<MeshRenderer>().sharedMaterial = BlenderGarmentMesh.TintedMaterial(MaterialPath, TexturePath, Colour, Smoothness);

                var pickupTrigger = root.AddComponent<SphereCollider>();
                pickupTrigger.isTrigger = true;
                pickupTrigger.radius = GroundWearable.InteractRange;

                root.AddComponent<PlasticBag>();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"CityX: PlasticBag written to {PrefabPath} -- {triangles.Length / 3} triangles");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
