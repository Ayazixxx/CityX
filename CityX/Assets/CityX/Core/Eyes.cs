using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// The eyes a character can have (docs/FACE_PARTS.md), and where on the head they can be put: both at once, each the other's mirror image
    /// (owner, 2026-12-15: "make it so you can adjust the location of the eyeballs and it is synced up with both left and right eyeballs").
    /// </summary>
    public static class Eyes
    {
        public const string None = FacePart.None;
        public const string Round = "round";

        public static readonly Color White = new Color(0.97f, 0.97f, 0.97f);
        public static readonly Color Black = new Color(0.02f, 0.02f, 0.025f);

        /// <summary>The cyclops's iris, and one nobody has chosen a colour for.</summary>
        public static readonly Color Blue = new Color32(58, 134, 208, 255);

        /// <summary>Every pair of eyes, in the order the creator shows them.</summary>
        public static readonly FacePart[] All =
        {
            new FacePart(None, "NONE"),
            new FacePart(Round, "ROUND", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot),   // (a cyclops's head is all eye)
        };

        /// <summary>
        /// Where they are is kept in steps of half a degree round the head from where they are first put: how much further apart each is from the
        /// middle of the face, and how much higher. Nearest together, their edges all but touch.
        /// </summary>
        public const int Nearest = -5, Furthest = 47, Lowest = -20, Highest = 68;

        private const float DegreesAStep = 0.5f, UsualApart = 16.5f, UsualUp = 6.0f;

        /// <summary>How far round the head each eye is from the middle of the face, degrees.</summary>
        public static float DegreesApart(int apart) => UsualApart + Mathf.Clamp(apart, Nearest, Furthest) * DegreesAStep;

        /// <summary>How far up the head the eyes are from its middle, degrees.</summary>
        public static float DegreesUp(int up) => UsualUp + Mathf.Clamp(up, Lowest, Highest) * DegreesAStep;

        /// <summary>The steps nearest to a place given in degrees, kept to where eyes can be.</summary>
        public static (int Apart, int Up) StepsTo(float degreesApart, float degreesUp)
        {
            return (Mathf.Clamp(Mathf.RoundToInt((degreesApart - UsualApart) / DegreesAStep), Nearest, Furthest),
                Mathf.Clamp(Mathf.RoundToInt((degreesUp - UsualUp) / DegreesAStep), Lowest, Highest));
        }

        /// <summary>
        /// How the middle of the face is turned to where an eye is, <paramref name="side"/> 1 for the body's right and -1 for its left: out round the
        /// head, then up it, so that the two stay as far apart however high they are.
        /// </summary>
        public static Quaternion TurnTo(int apart, int up, int side)
        {
            return Quaternion.AngleAxis(-DegreesUp(up), Vector3.right) * Quaternion.AngleAxis(side * DegreesApart(apart), Vector3.up);
        }

        /// <summary>The other way: where on the head <paramref name="way"/> goes from its middle, in degrees out to its own side and up.</summary>
        public static (float Apart, float Up) PlaceOf(Vector3 way)
        {
            way = way.normalized;
            return (Mathf.Asin(Mathf.Clamp(way.x, -1.0f, 1.0f)) * Mathf.Rad2Deg, Mathf.Atan2(way.y, way.z) * Mathf.Rad2Deg);
        }

        public static bool Fits(string key, string species) => FacePart.Fits(All, key, species);
    }
}
