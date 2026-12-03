#if CITYX_BENCH
namespace CityX.Character
{
    /// <summary>
    /// An enemy the fight benchmark can set on another (View's PlayerFrameBenchmark.Fights, whose assembly does not see the brains). Compiled only
    /// with CITYX_BENCH, as the benchmark is.
    /// </summary>
    public interface IBenchFighter
    {
        int Dashes { get; }

        int GuardsRaised { get; }

        /// <summary>Goes for <paramref name="opponent"/> and nobody else from here on, his mind seeded, so every run sees the same fight.</summary>
        void Fight(IOpponent opponent, int seed);
    }
}
#endif
