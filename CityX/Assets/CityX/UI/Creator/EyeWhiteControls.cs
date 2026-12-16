using CityX.Character;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>The colour of the white of the eyes (owner, 2026-12-16: "when you are selecting eye shape you can select the color of the white of the eye").</summary>
    public sealed class EyeWhiteControls : PartColourControls
    {
        protected override Color? Of(CharacterCreator creator) => creator.EyeWhite;

        protected override void Colour(CharacterCreator creator, Color picked) => creator.SetEyeWhite(picked);
    }
}
