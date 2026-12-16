using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The detailed pupil of the premade eyes (owner, 2026-12-15: "a more detailed round pupil like the one the cyclops has"): the cyclops's iris (Iris),
    /// dark rim, strokes, glint and all, on a small eye. Its picture (SourceArt/Eyes/iris_pupil.py) is wider than any white.
    /// </summary>
    public static class IrisPupil
    {
        public const int Size = 256;

        /// <summary>How far from the pupil's middle the picture goes on an eye as big as it is first, metres: past the far end of every white there is.</summary>
        public const float Reach = 0.11f;

        private const string PictureResource = "Faces/IrisPupil";

        private static Color32[] _picture;

        /// <summary>The iris in a colour, see-through where the white of the eye shows.</summary>
        public static Color32[] In(Color iris)
        {
            return Iris.Coloured(_picture ??= Resources.Load<Texture2D>(PictureResource).GetPixels32(), iris);
        }
    }
}
