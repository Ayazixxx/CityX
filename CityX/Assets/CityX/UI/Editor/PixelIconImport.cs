using UnityEditor;
using UnityEngine;

namespace CityX.UIEditor
{
    /// <summary>A pixel-art icon imported as a tile draws it: sharp at its own size (no mipmaps, no compression, no smoothing), not repeated past its edge.</summary>
    public static class PixelIconImport
    {
        public static void Apply(TextureImporter importer, int size, bool seeThrough)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
            importer.maxTextureSize = size;
            importer.alphaIsTransparency = seeThrough;
        }
    }
}
