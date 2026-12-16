using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The detailed pupil of the premade eyes (owner, 2026-12-15: "a more detailed round pupil like the one the cyclops has"): the cyclops's iris (Iris),
    /// dark rim, strokes, glint and all, on a small eye. Its picture (SourceArt/Eyes/iris_pupil.py) is the whole of the white.
    /// </summary>
    public static class IrisPupil
    {
        public const int Size = 256;

        private const string PictureResource = "Faces/IrisPupil";

        private static Color32[] _picture;

        /// <summary>The iris in a colour, see-through where the white of the eye shows.</summary>
        public static Color32[] In(Color iris)
        {
            return Iris.Coloured(_picture ??= Resources.Load<Texture2D>(PictureResource).GetPixels32(), iris);
        }
    }
}
