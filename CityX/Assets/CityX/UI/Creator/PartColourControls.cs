using CityX.Character;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The colour of a part of the face that is worn, picked as the hair's is and on the head as it is picked. Its card is up while there is one to colour.
    /// </summary>
    public abstract class PartColourControls : SquarePicker
    {
        public CharacterCreator Creator;

        [Tooltip("The whole card.")]
        public CanvasGroup Card;

        private Color _shown;

        protected sealed override Color? Worn => Creator != null ? Of(Creator) : null;

        /// <summary>The colour the part has on <paramref name="creator"/>'s body; null where there is none to colour.</summary>
        protected abstract Color? Of(CharacterCreator creator);

        protected abstract void Colour(CharacterCreator creator, Color picked);

        /// <summary>The plain pupil is black to begin with and the eye white, and either in another hue is the same.</summary>
        protected override bool HueAlwaysShows => true;

        protected override void Use(Color picked)
        {
            if (Creator != null)
            {
                Colour(Creator, picked);
                _shown = picked;
            }
        }

        private void Update()
        {
            Color? worn = Worn;
            CreatorKit.Show(Card, worn.HasValue);
            if (worn.HasValue && worn.Value != _shown)   // another part, or another character
            {
                _shown = worn.Value;
                Refresh();
            }
        }
    }
}
