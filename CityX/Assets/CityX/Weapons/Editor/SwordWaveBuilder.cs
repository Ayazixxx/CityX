using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// The sword wave prefab: a gravity-free rigid body with the wave's flight on it (SwordWaveProjectile) and, tilted like a slash that came down
    /// across the body, its hitbox and its look (SwordWaveLook, drawn in code as the game runs). Also paints the streak texture the blades'
    /// trails share (SwordSlashMaterialBuilder).
    /// </summary>
    public static class SwordWaveBuilder
    {
        private const string PrefabPath = "Assets/CityX/Weapons/SwordWave.prefab";
        private const string TexturePath = "Assets/CityX/Weapons/SwordWaveStreaks.png";

        [MenuItem("CityX/Rebuild Sword Wave")]
        public static GameObject Build()
        {
            var root = new GameObject("SwordWave");
            try
            {
                EnsureTexture();

                // A little diagonal, like a slash that came down across the body, not a perfectly upright arc.
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                visual.transform.localRotation = Quaternion.Euler(0.0f, 0.0f, 18.0f);

                visual.AddComponent<SwordWaveLook>();

                // THE WHOLE CRESCENT IS THE HITBOX for enemies: a trigger box round all of it (its full height and depth, on the tilted visual so it
                // leans with it). It hurts what it touches and never stops the wave: only the CENTRE of the wave meets the world (see
                // SwordWaveProjectile.WorldCheckRadius), so a tip grazing the ground does not end it.
                var collider = visual.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = new Vector3(1.0f, 3.9f, 2.5f);
                collider.center = new Vector3(0.0f, 0.0f, -0.45f);

                Rigidbody body = root.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                root.AddComponent<SwordWaveProjectile>();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"CityX: sword wave written to {PrefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---- the streaks ----

        /// <summary>The usual smoothstep: 0 below edge0, 1 above edge1, smooth between (Mathf.SmoothStep is a blend between two values, not this).</summary>
        private static float Edge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3.0f - 2.0f * t);
        }

        private static float Hash(int n)
        {
            unchecked
            {
                uint h = (uint)n * 2654435761u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (h & 0xFFFF) / 65535.0f;
            }
        }

        /// <summary>Smooth 1D value noise, so a stroke's breaks are soft rather than random pixels.</summary>
        private static float Noise(float x, int salt)
        {
            int i = Mathf.FloorToInt(x);
            float f = x - i;
            f = f * f * (3.0f - 2.0f * f);
            return Mathf.Lerp(Hash(i * 31 + salt), Hash((i + 1) * 31 + salt), f);
        }

        private static Texture2D EnsureTexture()
        {
            const int width = 512, height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;

                    // Three bold bands (the stripes of the blunt head), each broken into brush strokes along its length.
                    float bands = 0.0f;
                    for (int band = 0; band < 3; band++)
                    {
                        float centre = 0.22f + 0.28f * band;
                        float thickness = 0.075f + 0.02f * band;
                        float across = Mathf.Exp(-Mathf.Pow((v - centre) / thickness, 2.0f));
                        float stroke = Edge(0.30f, 0.55f, Noise(u * 7.0f + band * 11.0f, 5 + band));
                        // Strokes are longer and more solid toward the head.
                        stroke = Mathf.Lerp(stroke, 1.0f, Edge(0.55f, 1.0f, u));
                        bands += across * stroke;
                    }

                    // Fine hairlines racing along the length.
                    float hair = Edge(0.62f, 0.9f, Noise(v * 38.0f, 91)) * Edge(0.35f, 0.7f, Noise(u * 13.0f + v * 5.0f, 17)) * 0.55f;

                    // The bright leading edge, continuous from tip to head.
                    float rim = Mathf.Exp(-Mathf.Pow((v - 0.965f) / 0.028f, 2.0f)) * 0.8f;

                    // The head blazes.
                    float head = Edge(0.8f, 1.0f, u) * (0.12f + 0.5f * v);

                    float value = Mathf.Pow(Mathf.Clamp01(bands + hair + rim + head), 2.2f);   // contrast: dark gaps between the bright strokes

                    // Soft at the inner edge, and gone toward the thin tail so it trails off rather than ending.
                    value *= Edge(0.0f, 0.08f, v) * Edge(0.0f, 0.18f, u);
                    pixels[y * width + x] = new Color(1.0f, 1.0f, 1.0f, value);
                }
            }
            float sum = 0.0f, max = 0.0f;
            foreach (Color pixel in pixels) { sum += pixel.a; max = Mathf.Max(max, pixel.a); }
            Debug.Log($"CityX: sword wave streak texture alpha average {sum / pixels.Length:0.000}, brightest {max:0.00}");
            texture.SetPixels(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(TexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }
    }
}
