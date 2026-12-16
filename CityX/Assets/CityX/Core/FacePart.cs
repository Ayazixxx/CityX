using System;

namespace CityX.Core
{
    /// <summary>One of the creator's premade face parts (docs/FACE_PARTS.md), of the list of its kind: <see cref="Eyes.All"/>, <see cref="Pupils.All"/>, <see cref="Mouths.All"/>.</summary>
    public readonly struct FacePart
    {
        /// <summary>The first of every kind's list but the pupils': the face goes without one, and what is painted there is all there is.</summary>
        public const string None = "none";

        /// <summary>What saves and the network hold, so it never changes.</summary>
        public readonly string Key;

        public readonly string Label;

        /// <summary>The species that can have it; null for every one of them.</summary>
        private readonly string[] _species;

        public FacePart(string key, string label, params string[] species)
        {
            Key = key;
            Label = label;
            _species = species.Length > 0 ? species : null;
        }

        public bool Fits(string species) => _species == null || Array.IndexOf(_species, species) >= 0;

        /// <summary>Whether a body of <paramref name="species"/> can have the one of <paramref name="kind"/> called <paramref name="key"/>.</summary>
        public static bool Fits(FacePart[] kind, string key, string species) => Array.Exists(kind, part => part.Key == key && part.Fits(species));
    }
}
