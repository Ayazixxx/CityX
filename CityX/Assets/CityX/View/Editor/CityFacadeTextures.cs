using System.IO;
using CityX.World;
using UnityEditor;
using UnityEngine;

namespace CityX.ViewEditor
{
    /// <summary>
    /// Draws the ground's tiling textures from scratch: the road, the pavement
    /// and the roof, each with a matching normal map. The walls have their own
    /// (FacadeTextureBuilder).
    /// </summary>
    public static class CityFacadeTextures
    {
        private const string Directory_ = "Assets/CityX/View/Textures";

        [MenuItem("CityX/Rebuild City Textures")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Directory_);

            // The walls no longer use this tiling texture: they use the facade texture arrays (FacadeTextureBuilder). Not drawn any more, so
            // 11 MB of unused PNG is not rebuilt on every scene build (the old BuildFacade is in git history, before 2026-10-17).

            // Slightly warm rather than neutral. A neutral dark grey lit only
            // by a blue sky comes out blue, and the first render had streets
            // that read as canal water.
            BuildGroundTexture("CityRoad", new Color(0.235f, 0.228f, 0.220f), 0.045f, 4.0f);
            BuildGroundTexture("CityPavement", new Color(0.46f, 0.455f, 0.445f), 0.070f, 1.2f);
            BuildGroundTexture("CityRoof", new Color(0.38f, 0.375f, 0.365f), 0.085f, 2.5f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"CityX: textures written to {Directory_}");
        }

        private static void BuildGroundTexture(string name, Color baseColour, float grain, float blotchScale)
        {
            const int size = 512;
            var albedo = new Color[size * size];
            var relief = new float[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int index = y * size + x;
                    float n = (TilingNoise(x, y, size, size, Mathf.RoundToInt(blotchScale * 4)) - 0.5f) * 2.0f;
                    float speckle = (Hash01(x + 91, y + 17) - 0.5f) * 2.0f;
                    float delta = n * grain + speckle * grain * 0.6f;

                    albedo[index] = new Color(
                        Mathf.Clamp01(baseColour.r + delta),
                        Mathf.Clamp01(baseColour.g + delta),
                        Mathf.Clamp01(baseColour.b + delta));
                    relief[index] = 0.5f + delta * 2.0f;
                }
            }

            SaveTexture(name, size, size, albedo, srgb: true);
            // Weak. Ground is nearly flat, and at facade strength the grain
            // turned the road into a rippling surface that read as water.
            SaveNormalMap(name + "Normal", size, size, relief, strength: 0.6f);
        }

        // --- noise ---

        /// <summary>
        /// Value noise that wraps at the tile edges.
        ///
        /// The wrap is the whole point and the easy thing to get wrong: a
        /// non-tiling noise leaves a visible seam every 12.8m across every
        /// building in the world, which looks like a texture bug rather than
        /// like concrete.
        /// </summary>
        private static float TilingNoise(int x, int y, int width, int height, int cells)
        {
            float fx = x / (float)width * cells;
            float fy = y / (float)height * cells;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = Smooth(fx - x0);
            float ty = Smooth(fy - y0);

            float v00 = Hash01(Mod(x0, cells), Mod(y0, cells));
            float v10 = Hash01(Mod(x0 + 1, cells), Mod(y0, cells));
            float v01 = Hash01(Mod(x0, cells), Mod(y0 + 1, cells));
            float v11 = Hash01(Mod(x0 + 1, cells), Mod(y0 + 1, cells));

            float a = Mathf.Lerp(v00, v10, tx);
            float b = Mathf.Lerp(v01, v11, tx);
            return Mathf.Lerp(a, b, ty);
        }

        private static float Smooth(float t)
        {
            return t * t * (3.0f - 2.0f * t);
        }

        private static int Mod(int value, int modulus)
        {
            int r = value % modulus;
            return r < 0 ? r + modulus : r;
        }

        private static float Hash01(int x, int y)
        {
            return (float)WorldHash.Unit01(x, y, 0x54455854UL, 0x9E37UL);
        }

        // --- writing ---

        private static void SaveTexture(string name, int width, int height, Color[] pixels, bool srgb)
        {
            string path = $"{Directory_}/{name}.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// Converts a height field to a tangent-space normal map by central
        /// difference, wrapping at the edges so the normals tile along with the
        /// albedo.
        /// </summary>
        private static void SaveNormalMap(string name, int width, int height, float[] relief, float strength)
        {
            var pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float left = relief[y * width + Mod(x - 1, width)];
                    float right = relief[y * width + Mod(x + 1, width)];
                    float down = relief[Mod(y - 1, height) * width + x];
                    float up = relief[Mod(y + 1, height) * width + x];

                    Vector3 n = new Vector3((left - right) * strength, (down - up) * strength, 1.0f).normalized;
                    pixels[y * width + x] = new Color(
                        n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1.0f);
                }
            }

            string path = $"{Directory_}/{name}.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.NormalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }
    }
}
