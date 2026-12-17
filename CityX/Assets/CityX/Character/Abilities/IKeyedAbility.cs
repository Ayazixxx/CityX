namespace CityX.Character
{
    /// <summary>
    /// A species' own ability with a key on the bar (docs/SPECIES.md "By level"). PlayerInputReader finds every one on the body and tells it of its key each
    /// frame the body walks, jumps or falls; not while something else has it (a wall being climbed, a swing, a seat, a ragdoll).
    /// </summary>
    public interface IKeyedAbility
    {
        /// <summary>Its skill's id (SpeciesSkills).</summary>
        string Id { get; }

        /// <summary>The body faces the crosshair for it now, rather than the way it walks.</summary>
        bool FacesTheCrosshair { get; }

        /// <summary>Its key this frame; never down for somebody who does not know it.</summary>
        void Key(bool pressed, bool held);
    }
}
