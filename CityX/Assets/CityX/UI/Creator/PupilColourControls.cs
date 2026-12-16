using CityX.Character;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The colour of the pupil that is worn (owner, 2026-12-15: "make it so there is a hue selector for pupil color"), picked as the hair's is and on the
    /// eyes as it is picked. Up while there is one to colour, a cyclops's iris too: what the player draws has its colours from the pad's picker
    /// (PupilColours).
    /// </summary>
    public sealed class PupilColourControls : SquarePicker
    {
        public CharacterCreator Creator;

        [Tooltip("The whole card.")]
        public CanvasGroup Card;

        private Color _shown;

        protected override Color? Worn => Creator != null ? Creator.PupilColour : null;

        /// <summary>The plain pupil is black to begin with, and black in another hue is black.</summary>
        protected override bool HueAlwaysShows => true;

        protected override void Use(Color picked)
        {
            if (Creator != null)
            {
                Creator.SetPupilColour(picked);
                _shown = picked;
            }
        }

        private void Update()
        {
            Color? worn = Worn;
            CreatorKit.Show(Card, worn.HasValue);
            if (worn.HasValue && worn.Value != _shown)   // another pupil, or another character
            {
                _shown = worn.Value;
                Refresh();
            }
        }
    }
}
