using System;
using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// The premade parts of a character's face and the colour of each, as its save holds them and the network sends them. Every part keeps
    /// colours of its own from the start: choosing them comes later (owner, 2026-12-15: "select the color of everything you have selected").
    /// </summary>
    [Serializable]
    public struct FaceLook : IEquatable<FaceLook>
    {
        /// <summary>One of <see cref="Mouths.All"/>'s keys.</summary>
        public string Mouth;

        public Color Teeth;

        /// <summary>A face with no premade part: only what is painted on it.</summary>
        public static FaceLook None => new FaceLook { Mouth = Mouths.None, Teeth = Mouths.Ivory };

        /// <summary>This look as a body of <paramref name="species"/> can have it: what it cannot have, what nobody knows and what was never set, put right.</summary>
        public FaceLook On(string species)
        {
            FaceLook look = this;
            if (!Mouths.Fits(look.Mouth, species))
            {
                look.Mouth = Mouths.None;
            }
            if (!(look.Teeth.a >= 0.99f))   // (a colour nobody chose is see-through)
            {
                look.Teeth = Mouths.Ivory;
            }
            return look;
        }

        public bool Equals(FaceLook other) => Mouth == other.Mouth && Teeth == other.Teeth;

        public override bool Equals(object other) => other is FaceLook look && Equals(look);

        public override int GetHashCode() => (Mouth ?? string.Empty).GetHashCode() ^ Teeth.GetHashCode();
    }
}
