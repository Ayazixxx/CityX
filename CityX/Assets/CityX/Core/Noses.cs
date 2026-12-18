namespace CityX.Core
{
    /// <summary>The noses a character can have (docs/FACE_PARTS.md), and where on the head they can be put.</summary>
    public static class Noses
    {
        public const string None = FacePart.None;

        /// <summary>Two upright slits, from the owner's first lizard person (2026-12-16: "can you also add the nose from the original lizard model").</summary>
        public const string Slits = "slits";

        /// <summary>The hole that is left where a nose has been cut off, a ridge down its middle, from a picture of the owner's (2026-12-16: "this sliced off/animal looking nose").</summary>
        public const string Sliced = "sliced";

        /// <summary>A person's (owner, 2026-12-16: "a basic human nose option fitting the games artstyle"): standing out of the face, and then "a flat version and a less 3d version".</summary>
        public const string Human = "human", HumanLow = "human_low", HumanFlat = "human_flat";

        /// <summary>Every nose, in the order the creator shows them.</summary>
        public static readonly FacePart[] All =
        {
            new FacePart(None, "NONE"),
            new FacePart(Slits, "SLITS", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot, Species.Cactarian, Species.Phantom, Species.Beast),   // (a cyclops's head is all eye)
            new FacePart(Sliced, "SLICED", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot, Species.Cactarian, Species.Phantom, Species.Beast),
            new FacePart(HumanFlat, "FLAT", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot, Species.Cactarian, Species.Phantom, Species.Beast),
            new FacePart(HumanLow, "LOW", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot, Species.Cactarian, Species.Phantom, Species.Beast),
            new FacePart(Human, "HUMAN", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot, Species.Cactarian, Species.Phantom, Species.Beast),
        };

        /// <summary>How far down or up the head a nose can be slid, degrees from where it is first put.</summary>
        public const int Lowest = -40, Highest = 60;

        /// <summary>The smallest and the largest it can be made, in steps of its size (<see cref="FacePart.ScaleOf"/>).</summary>
        public const int Smallest = -10, Largest = 20;

        public static bool Fits(string key, string species) => FacePart.Fits(All, key, species);
    }
}
