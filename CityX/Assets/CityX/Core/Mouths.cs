using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// The mouths a character can have (docs/FACE_PARTS.md; owner, 2026-12-15: "make a bunch of eyes, nose, mouth, etc options ingame that
    /// looks good on the playermodel, and can be animated"): chosen in the creator, kept in its save (<see cref="FaceLook"/>) and shown to
    /// everyone. Some are only for certain species.
    /// </summary>
    public static class Mouths
    {
        public const string None = FacePart.None;
        public const string Slit = "slit";
        public const string Grin = "grin";

        /// <summary>The teeth until somebody chooses another colour (owner, 2026-12-15: "ivory looks good for now").</summary>
        public static readonly Color Ivory = new Color(0.906f, 0.875f, 0.784f);

        /// <summary>Every mouth, in the order the creator shows them.</summary>
        public static readonly FacePart[] All =
        {
            new FacePart(None, "NONE"),
            new FacePart(Slit, "SLIT", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot),   // (a cyclops's head is all eye)
            new FacePart(Grin, "GRIN", Species.Human, Species.Lizard),
        };

        public static bool Fits(string key, string species) => FacePart.Fits(All, key, species);
    }
}
