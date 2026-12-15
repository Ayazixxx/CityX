using System;
using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// The mouths a character can have (docs/FACE_PARTS.md; owner, 2026-12-15: "make a bunch of eyes, nose, mouth, etc options ingame that
    /// looks good on the playermodel, and can be animated"): chosen in the creator, kept in its save (<see cref="FaceLook"/>) and shown to
    /// everyone. Some are only for certain species. None at all is a face that is only painted, as every face was before.
    /// </summary>
    public static class Mouths
    {
        public const string None = "none";
        public const string Slit = "slit";
        public const string Grin = "grin";

        /// <summary>The teeth until somebody chooses another colour (owner, 2026-12-15: "ivory looks good for now").</summary>
        public static readonly Color Ivory = new Color(0.906f, 0.875f, 0.784f);

        /// <summary>One of the creator's mouths.</summary>
        public readonly struct Entry
        {
            public readonly string Key;
            public readonly string Label;

            /// <summary>The species that can have it; null for every one of them.</summary>
            private readonly string[] _species;

            public Entry(string key, string label, params string[] species)
            {
                Key = key;
                Label = label;
                _species = species.Length > 0 ? species : null;
            }

            public bool Fits(string species) => _species == null || Array.IndexOf(_species, species) >= 0;
        }

        /// <summary>Every mouth, in the order the creator shows them. Saves hold the key, so a key never changes.</summary>
        public static readonly Entry[] All =
        {
            new Entry(None, "NONE"),
            new Entry(Slit, "SLIT", Species.Human, Species.Lizard, Species.Plastivore, Species.Robot),   // (a cyclops's head is all eye)
            new Entry(Grin, "GRIN", Species.Human, Species.Lizard),
        };

        public static bool IsKnown(string key) => Array.Exists(All, entry => entry.Key == key);

        /// <summary>Whether a body of <paramref name="species"/> can have the mouth <paramref name="key"/>.</summary>
        public static bool Fits(string key, string species) => Array.Exists(All, entry => entry.Key == key && entry.Fits(species));
    }
}
