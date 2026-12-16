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

        /// <summary>How far round the eyes are turned, degrees: the outer end of each up. And whether each is its own mirror image.</summary>
        public int EyesTurn;

        public bool EyesFlipped;

        /// <summary>How big both are (<see cref="FacePart.ScaleOf"/>).</summary>
        public int EyesSize;

        /// <summary>One of <see cref="Pupils.All"/>'s keys.</summary>
        public string PupilShape;

        /// <summary>The player's own pupil (Character.PupilDrawing), kept while another is worn; empty for one never drawn.</summary>
        public string DrawnPupil;

        /// <summary>The white, the plain pupil, and the iris of the one that has an iris.</summary>
        public Color EyeWhite, Pupil, Iris;

        /// <summary>One of <see cref="Mouths.All"/>'s keys.</summary>
        public string Mouth;

        /// <summary>How far up the head from where it is first put the mouth is, degrees, and its size (<see cref="FacePart.ScaleOf"/>).</summary>
        public int MouthUp, MouthSize;

        public Color Teeth;

        /// <summary>One of <see cref="Noses.All"/>'s keys, and where it is and how big, as the mouth's are.</summary>
        public string Nose;

        public int NoseUp, NoseSize;

        /// <summary>A face with no premade part: only what is painted on it.</summary>
        public static FaceLook None => default(FaceLook).On(Species.Human);

        public bool HasDrawnPupil => Eyes != Core.Eyes.None && PupilShape == Pupils.Drawn;

        /// <summary>Whether the pupil is more than a spot of one colour, and so is drawn as a picture.</summary>
        public bool HasPupilPicture => Eyes != Core.Eyes.None && PupilShape != Pupils.Circle;

        /// <summary>The colour the pupil that is worn is given: each keeps its own, so that going from one to another and back finds it as it was.</summary>
        public Color PupilColour => PupilShape == Pupils.Iris ? Iris : Pupil;

        /// <summary>Colours the pupil that is worn. (Not a setter: the network would send the colour again as a thing of its own.)</summary>
        public void ColourThePupil(Color colour)
        {
            if (PupilShape == Pupils.Iris) Iris = colour;
            else Pupil = colour;
        }

        /// <summary>This look without what nobody sees of it, as it is sent to the other players: a drawing that is kept but not worn.</summary>
        public FaceLook AsSeen
        {
            get
            {
                FaceLook look = this;
                if (!look.HasDrawnPupil) look.DrawnPupil = string.Empty;
                return look;
            }
        }

        /// <summary>This look as a body of <paramref name="species"/> can have it: what it cannot have, what nobody knows and what was never set, put right.</summary>
        public FaceLook On(string species)
        {
            FaceLook look = this;
            if (!Core.Eyes.Fits(look.Eyes, species)) look.Eyes = Core.Eyes.None;
            if (!Mouths.Fits(look.Mouth, species)) look.Mouth = Mouths.None;
            if (!Noses.Fits(look.Nose, species)) look.Nose = Noses.None;
            look.EyesApart = Mathf.Clamp(look.EyesApart, Core.Eyes.Nearest, Core.Eyes.Furthest);
            look.EyesUp = Mathf.Clamp(look.EyesUp, Core.Eyes.Lowest, Core.Eyes.Highest);
            look.EyesTurn = Core.Eyes.TurnOf(look.EyesTurn);
            look.EyesSize = Mathf.Clamp(look.EyesSize, Core.Eyes.Smallest, Core.Eyes.Largest);
            look.MouthUp = Mathf.Clamp(look.MouthUp, Mouths.Lowest, Mouths.Highest);
            look.MouthSize = Mathf.Clamp(look.MouthSize, Mouths.Smallest, Mouths.LargestOf(look.Mouth));
            look.NoseUp = Mathf.Clamp(look.NoseUp, Noses.Lowest, Noses.Highest);
            look.NoseSize = Mathf.Clamp(look.NoseSize, Noses.Smallest, Noses.Largest);
            if (!Pupils.Exists(look.PupilShape)) look.PupilShape = Pupils.Circle;
            if (look.DrawnPupil == null || look.DrawnPupil.Length > Pupils.LongestDrawing) look.DrawnPupil = string.Empty;
            look.EyeWhite = Chosen(look.EyeWhite, Core.Eyes.White);
            look.Pupil = Chosen(look.Pupil, Core.Eyes.Black);
            look.Iris = Chosen(look.Iris, Core.Eyes.Blue);
            look.Teeth = Chosen(look.Teeth, Mouths.Ivory);
            return look;
        }

        /// <summary>A colour, or the usual one where nobody has chosen any: one never set is see-through.</summary>
        private static Color Chosen(Color colour, Color usual) => colour.a >= 0.99f ? colour : usual;

        public bool Equals(FaceLook other)
        {
            return Eyes == other.Eyes && EyesApart == other.EyesApart && EyesUp == other.EyesUp && EyesTurn == other.EyesTurn && EyesFlipped == other.EyesFlipped
                && EyesSize == other.EyesSize && PupilShape == other.PupilShape && DrawnPupil == other.DrawnPupil && EyeWhite == other.EyeWhite && Pupil == other.Pupil && Iris == other.Iris
                && Mouth == other.Mouth && MouthUp == other.MouthUp && MouthSize == other.MouthSize && Teeth == other.Teeth
                && Nose == other.Nose && NoseUp == other.NoseUp && NoseSize == other.NoseSize;
        }

        public override bool Equals(object other) => other is FaceLook look && Equals(look);

        public override int GetHashCode() => HashCode.Combine(Eyes, HashCode.Combine(EyesApart, EyesUp, EyesTurn, EyesFlipped, EyesSize), PupilShape, DrawnPupil,
            HashCode.Combine(EyeWhite, Pupil, Iris), HashCode.Combine(Mouth, MouthUp, MouthSize, Teeth), HashCode.Combine(Nose, NoseUp, NoseSize));
    }
}
