namespace CityX.Core
{
    /// <summary>The noses a character can have (docs/FACE_PARTS.md), and where on the head they can be put.</summary>
    public static class Noses
    {
        public const string None = FacePart.None;

        /// <summary>Two upright slits, from the owner's first lizard person (2026-12-16: "can you also add the nose from the original lizard model").</summary>
        public const string Slits = "slits";

        /// <summary>Every nose, in the order the creator shows them.</summary>
        public static readonly FacePart[] All =
        {
            new FacePart(None, "NONE"),
            new FacePart(Slits, "SLITS", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot),   // (a cyclops's head is all eye)
        };

        /// <summary>How far down or up the head a nose can be slid, degrees from where it is first put.</summary>
        public const int Lowest = -40, Highest = 60;

        /// <summary>The smallest and the largest it can be made, in steps of its size (<see cref="FacePart.ScaleOf"/>).</summary>
        public const int Smallest = -10, Largest = 20;

        public static bool Fits(string key, string species) => FacePart.Fits(All, key, species);
    }
}
