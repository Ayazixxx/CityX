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
        /// <summary>One of <see cref="Eyes.All"/>'s keys.</summary>
        public string Eyes;

        /// <summary>Where the eyes are (<see cref="Core.Eyes.Nearest"/>): steps further apart and higher than where they are first put.</summary>
        public int EyesApart, EyesUp;

        public Color EyeWhite, Pupil;

        /// <summary>One of <see cref="Mouths.All"/>'s keys.</summary>
        public string Mouth;

        public Color Teeth;

        /// <summary>A face with no premade part: only what is painted on it.</summary>
        public static FaceLook None => default(FaceLook).On(Species.Human);

        /// <summary>This look as a body of <paramref name="species"/> can have it: what it cannot have, what nobody knows and what was never set, put right.</summary>
        public FaceLook On(string species)
        {
            FaceLook look = this;
            if (!Core.Eyes.Fits(look.Eyes, species)) look.Eyes = Core.Eyes.None;
            if (!Mouths.Fits(look.Mouth, species)) look.Mouth = Mouths.None;
            look.EyesApart = Mathf.Clamp(look.EyesApart, Core.Eyes.Nearest, Core.Eyes.Furthest);
            look.EyesUp = Mathf.Clamp(look.EyesUp, Core.Eyes.Lowest, Core.Eyes.Highest);
            look.EyeWhite = Chosen(look.EyeWhite, Core.Eyes.White);
            look.Pupil = Chosen(look.Pupil, Core.Eyes.Black);
            look.Teeth = Chosen(look.Teeth, Mouths.Ivory);
            return look;
        }

        /// <summary>A colour, or the usual one where nobody has chosen any: one never set is see-through.</summary>
        private static Color Chosen(Color colour, Color usual) => colour.a >= 0.99f ? colour : usual;

        public bool Equals(FaceLook other)
        {
            return Eyes == other.Eyes && EyesApart == other.EyesApart && EyesUp == other.EyesUp && EyeWhite == other.EyeWhite && Pupil == other.Pupil
                && Mouth == other.Mouth && Teeth == other.Teeth;
        }

        public override bool Equals(object other) => other is FaceLook look && Equals(look);

        public override int GetHashCode() => HashCode.Combine(Eyes, EyesApart, EyesUp, EyeWhite, Pupil, Mouth, Teeth);
    }
}
