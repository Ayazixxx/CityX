using UnityEngine;

namespace CityX.UI
{
    /// <summary>The colour the pupil's pad draws in (PupilPad), picked as the hair's is. Choosing one puts the eraser down: it is meant to be drawn with.</summary>
    public sealed class PupilColours : SquarePicker
    {
        public PupilPad Pad;

        protected override Color? Worn => Pad != null ? Pad.Colour : (Color?)null;

        protected override void Use(Color picked)
        {
            if (Pad != null)
            {
                Pad.Colour = picked;
                Pad.Erasing = false;
            }
        }
    }
}
