using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The premade face parts' pictures for the creator's FACE tab: a plain white head with each, baked as the hairstyles' are
    /// (CityX/Bake Face Icons: UIEditor.HairIconBaker) into UI/Resources/FaceIcons.
    /// </summary>
    public static class FaceIcons
    {
        public const string Folder = "FaceIcons";

        /// <summary>The name of the picture of the part <paramref name="key"/> of <paramref name="kind"/>, one of FacePartCatalog's keys.</summary>
        public static string NameOf(string kind, string key) => kind + "_" + key;

        /// <summary>The picture of a part; null where none has been baked.</summary>
        public static Texture2D For(string kind, string key) => Resources.Load<Texture2D>(Folder + "/" + NameOf(kind, key));
    }
}
