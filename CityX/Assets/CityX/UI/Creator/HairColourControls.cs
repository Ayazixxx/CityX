using CityX.Character;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The creator's hair colour picker (SquarePicker), with a row of hair-coloured swatches beside it. Any colour is reachable; the swatches are
    /// shortcuts to the common ones.
    ///
    /// The card around it (heading, hue strip, swatches) is shown only while the character HAS hair: a colour picker for a bald head does nothing
    /// and only asks what it is for. The card is hidden with a CanvasGroup, not by switching it off, so this component, which is on the square
    /// inside the card, keeps running and can bring it back.
    /// </summary>
    public sealed class HairColourControls : SquarePicker
    {
        public CharacterCreator Creator;

        [Tooltip("The whole card. Faded out while the character is bald.")]
        public CanvasGroup Card;

        protected override Color? Worn => Creator != null ? Creator.HairColour : (Color?)null;

        protected override void Use(Color picked)
        {
            if (Creator != null)
            {
                Creator.SetHairColour(picked);
            }
        }

        private void Update()
        {
            if (Card != null)
            {
                CreatorKit.Show(Card, Creator != null && Creator.HairStyle != CharacterHair.None);
            }
        }
    }
}
