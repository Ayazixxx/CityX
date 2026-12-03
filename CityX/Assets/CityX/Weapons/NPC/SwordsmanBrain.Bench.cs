#if CITYX_BENCH
using CityX.Character;

namespace CityX.Weapons
{
    /// <summary>The fight benchmark's way in (IBenchFighter): set on another and seeded, as a test sets <see cref="Target"/> and <see cref="Seed"/>.</summary>
    public sealed partial class SwordsmanBrain : IBenchFighter
    {
        public void Fight(IOpponent opponent, int seed)
        {
            Seed = seed;
            Target = opponent;
        }
    }
}
#endif
