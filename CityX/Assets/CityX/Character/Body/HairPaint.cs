using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHAT IS PAINTED ON A SKIN IN ITS HAIR'S COLOUR (eyebrows, stubble), so it can be dyed with the hair (docs/HOBO.md, "Random hair"; owner,
    /// 2026-12-02: "can you make the eyebrows change with it"). Baked by the builder, which knows the paint before it is compressed: the patch of
    /// the atlas it lies in and which of its texels are hair. <see cref="Dyed"/> is the skin with them in another colour; every NPC of a shade
    /// shares one, and only the patch is worked out anew, so a shade costs its atlas (0.7 MB) once.
    /// </summary>
    public sealed class HairPaint : ScriptableObject
    {
        /// <summary>DXT1 packs 4 by 4 texels into 8 bytes: the patch lies on whole blocks, so they can be put in the atlas as they are.</summary>
        public const int Block = 4, BlockBytes = 8;

        public Material Skin;

        [Tooltip("The patch of the atlas, in texels from its first row, on whole blocks.")]
        public RectInt Patch;

        [Tooltip("The patch's texels, row by row: 1 for one painted in the hair's colour.")]
        public byte[] IsHair = new byte[0];

        private static readonly Dictionary<(HairPaint, Color32), Material> Made = new Dictionary<(HairPaint, Color32), Material>();

        /// <summary>Finds the texels of exactly <paramref name="hair"/>'s colour. False where there are none.</summary>
        public bool Find(Color32[] texels, int width, Color32 hair)
        {
            int left = int.MaxValue, bottom = int.MaxValue, right = -1, top = -1;
            for (int i = 0; i < texels.Length; i++)
            {
                if (Same(texels[i], hair))
                {
                    left = Mathf.Min(left, i % width);
                    right = Mathf.Max(right, i % width);
                    bottom = Mathf.Min(bottom, i / width);
                    top = Mathf.Max(top, i / width);
                }
            }
            if (right < 0)
            {
                return false;
            }
            left -= left % Block;
            bottom -= bottom % Block;
            Patch = new RectInt(left, bottom, (right / Block + 1) * Block - left, (top / Block + 1) * Block - bottom);
            IsHair = new byte[Patch.width * Patch.height];
            for (int i = 0; i < IsHair.Length; i++)
            {
                IsHair[i] = Same(texels[(bottom + i / Patch.width) * width + left + i % Patch.width], hair) ? (byte)1 : (byte)0;
            }
            return true;
        }

        private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;

        /// <summary>The atlas's packed blocks with the hair paint in <paramref name="colour"/>, the rest as they were.</summary>
        public byte[] DyedBlocks(Color colour)
        {
            var atlas = (Texture2D)Skin.mainTexture;
            Color[] patch = atlas.GetPixels(Patch.x, Patch.y, Patch.width, Patch.height);
            for (int i = 0; i < patch.Length; i++)
            {
                if (IsHair[i] != 0)
                {
                    patch[i] = colour;
                }
            }
            // RGB24, not RGBA32: with an alpha channel, opaque or not, Compress packs DXT5, whose blocks are twice the size.
            var small = new Texture2D(Patch.width, Patch.height, TextureFormat.RGB24, false);
            small.SetPixels(patch);
            small.Compress(true);

            byte[] whole = atlas.GetRawTextureData(), part = small.GetRawTextureData();
            int rowBytes = Patch.width / Block * BlockBytes;
            for (int row = 0; row < Patch.height / Block; row++)
            {
                int at = ((Patch.y / Block + row) * (atlas.width / Block) + Patch.x / Block) * BlockBytes;
                System.Buffer.BlockCopy(part, row * rowBytes, whole, at, rowBytes);
            }
            Destroy(small);
            return whole;
        }

        /// <summary>The skin with its hair paint in <paramref name="colour"/>.</summary>
        public Material Dyed(Color colour)
        {
            var key = (this, (Color32)colour);
            if (Made.TryGetValue(key, out Material made) && made != null)
            {
                return made;
            }
            var atlas = (Texture2D)Skin.mainTexture;
            var dyed = new Texture2D(atlas.width, atlas.height, atlas.format, false)
            {
                name = atlas.name, filterMode = atlas.filterMode, wrapMode = atlas.wrapMode, anisoLevel = atlas.anisoLevel,
            };
            dyed.LoadRawTextureData(DyedBlocks(colour));
            dyed.Apply(false, true);
            made = new Material(Skin) { name = Skin.name, mainTexture = dyed };
            Made[key] = made;
            return made;
        }

        /// <summary>Puts the dyed skin on every renderer under <paramref name="body"/> that wears the plain one.</summary>
        public void Dye(GameObject body, Color colour)
        {
            Material dyed = Dyed(colour);
            foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                int at = System.Array.IndexOf(materials, Skin);
                if (at < 0)
                {
                    continue;
                }
                for (; at >= 0; at = System.Array.IndexOf(materials, Skin))
                {
                    materials[at] = dyed;
                }
                renderer.sharedMaterials = materials;
            }
        }
    }
}
