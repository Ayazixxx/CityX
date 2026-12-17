using System.Linq;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The nose of a person in a few lines lying on the head (docs/FACE_PARTS.md), flat as the eyes and the mouth are: the sides of the bridge running out round
    /// the wings, the underside of the tip, and the nostrils. Millimetres from the middle of the nose, to the right and up for whoever looks at it.
    /// </summary>
    internal static class DrawnNose
    {
        /// <summary>One side, from between the eyes down round the wing to the nostril; and half as thick as the line is at each, up to as thick as the edge round an eye.</summary>
        private static readonly Vector3[] Side =
        {
            new Vector3(8.5f, 36.0f, 0.3f), new Vector3(10.5f, 22.0f, 1.8f), new Vector3(12.0f, 4.0f, 2.4f), new Vector3(14.0f, -14.0f, 2.6f), new Vector3(19.5f, -25.0f, 2.7f),
            new Vector3(28.5f, -32.0f, 2.8f), new Vector3(34.0f, -41.5f, 2.8f), new Vector3(31.5f, -52.0f, 2.8f), new Vector3(24.0f, -56.5f, 2.1f), new Vector3(19.0f, -56.0f, 0.5f),
        };

        private static readonly Vector3[] Under =
        {
            new Vector3(-9.5f, -58.0f, 0.5f), new Vector3(-5.0f, -61.0f, 2.1f), new Vector3(0.0f, -62.0f, 2.7f), new Vector3(5.0f, -61.0f, 2.1f), new Vector3(9.5f, -58.0f, 0.5f),
        };

        private static readonly Vector2 Nostril = new Vector2(13.0f, -50.0f), NostrilReach = new Vector2(6.0f, 3.4f);
        private const float NostrilLean = 18.0f;

        /// <summary>The box it fits in, millimetres.</summary>
        public static Rect Box
        {
            get
            {
                float aside = Side.Max(at => at.x + at.z);
                return Rect.MinMaxRect(-aside, Under.Min(at => at.y - at.z), aside, Side.Max(at => at.y + at.z));
            }
        }

        public static Mesh Make(float scale)
        {
            var ink = new FaceInk(place => FaceInk.OnTheHead(place * (scale * 0.001f)));
            ink.Line(Under);
            for (int side = -1; side <= 1; side += 2)
            {
                ink.Line(System.Array.ConvertAll(Side, at => new Vector3(side * at.x, at.y, at.z)));
                ink.Oval(new Vector2(side * Nostril.x, Nostril.y), NostrilReach, side * NostrilLean);
            }
            return ink.Made("CityXNoseDrawn");
        }
    }
}
