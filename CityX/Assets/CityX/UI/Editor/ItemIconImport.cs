using CityX.UI;
using UnityEditor;

namespace CityX.UIEditor
{
    /// <summary>Every item icon the bake writes (ItemIconBake) imported as pixel art, see-through round the item, whenever it is imported.</summary>
    public sealed class ItemIconImport : AssetPostprocessor
    {
        public const string IconFolder = "Assets/CityX/UI/Resources/" + ItemIcons.Folder;

        private void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(IconFolder + "/") && assetImporter is TextureImporter importer)
            {
                PixelIconImport.Apply(importer, ItemIcons.Size, seeThrough: true);
            }
        }
    }
}
