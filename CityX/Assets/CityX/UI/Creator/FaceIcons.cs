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

        public static string NameOfMouth(string mouth) => "mouth_" + mouth;

        /// <summary>The picture of a mouth; null where none has been baked.</summary>
        public static Texture2D ForMouth(string mouth) => Resources.Load<Texture2D>(Folder + "/" + NameOfMouth(mouth));
    }
}
