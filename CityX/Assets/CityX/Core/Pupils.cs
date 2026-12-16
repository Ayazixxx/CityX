using System;

namespace CityX.Core
{
    /// <summary>
    /// What a premade eye has in its middle (docs/FACE_PARTS.md; owner, 2026-12-15: "in the eyes tab put pupil options below it and have just be the
    /// circle one for now and a pencil icon for draw your own"; then "make one of the pupil options a more detailed round pupil like the one the
    /// cyclops has"): any of them goes with any eyes, so none of them has species of its own.
    /// </summary>
    public static class Pupils
    {
        public const string Circle = "circle";

        /// <summary>The cyclops's: a coloured iris with strokes in it, a black pupil in its middle, and a glint (Character.IrisPupil).</summary>
        public const string Iris = "iris";

        /// <summary>The player's own drawing, which covers the whole of the white (<see cref="FaceLook.DrawnPupil"/>).</summary>
        public const string Drawn = "drawn";

        /// <summary>Every pupil, in the order the creator shows them. An eye always has one, so there is no none here.</summary>
        public static readonly FacePart[] All =
        {
            new FacePart(Circle, "CIRCLE"),
            new FacePart(Iris, "IRIS"),
            new FacePart(Drawn, "DRAW"),
        };

        /// <summary>The longest a drawing may be, as saved and sent: a little over what one with every pixel a colour of its own comes to.</summary>
        public const int LongestDrawing = 90 * 1024;

        public static bool Exists(string key) => Array.Exists(All, pupil => pupil.Key == key);
    }
}
