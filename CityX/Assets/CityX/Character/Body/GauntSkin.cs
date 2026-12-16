using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A body that is a Plastivore's by its prefab (owner, 2026-12-08: "they should have like a skinny mal nuirished look"): on waking it is shown as that
    /// species (SpeciesBody). It is part of what the character is, so every machine that shows it does the same and nothing of it is sent.
    /// </summary>
    public sealed class GauntSkin : MonoBehaviour
    {
        private void Awake() => SpeciesBody.Wear(gameObject, Species.Plastivore);
    }
}
