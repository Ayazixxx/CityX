using CityX.Character;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The colour of the pupil that is worn (owner, 2026-12-15: "make it so there is a hue selector for pupil color"), a cyclops's iris too. What the player
    /// draws has its colours from the pad's picker (PupilColours).
    /// </summary>
    public sealed class PupilColourControls : PartColourControls
    {
        protected override Color? Of(CharacterCreator creator) => creator.PupilColour;

        protected override void Colour(CharacterCreator creator, Color picked) => creator.SetPupilColour(picked);
    }
}
