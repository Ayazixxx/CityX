using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE WATER STAFF'S JET (docs/STAFFS.md; owner: "try to make it look like the water from the hose on the firetruck in gta"; then "make it
    /// less of a beam and more of a wider splash like gta firetruck hose, there will be other beam attacks i make later"). GTA V's cannon is a
    /// dense pale spray: a short solid core at the nozzle that falls in an arc and breaks up into a widening cone of froth and mist, and a
    /// billowing cloud where it hits. Thrown since 2026-12-12 (owner, after the lava staff's: "improve upon the water staff one in the same
    /// ways, maybe make it a tinge bluer it seems too white"). Water, not milk: the drops are from a clear blue to a pale one, the core blue
    /// between its streaks of foam, the mist faintly blue. How it is drawn is every thin liquid's (<see cref="ThinLiquidJet"/>); here are its
    /// numbers and its colours.
    /// </summary>
    public sealed class WaterJet : ThinLiquidJet
    {
        /// <summary>The core's radius at the nozzle, metres, and how fast it widens: what it would be at the end of its whole flight.</summary>
        public const float CoreRadiusStart = 0.06f;

        public const float CoreRadiusEnd = 0.9f;

        /// <summary>How solid the core is at the nozzle, and how long after leaving it the core has broken up into spray entirely, seconds (some 4 m; owner: "less of a beam").</summary>
        public const float CoreAlphaStart = 0.92f;

        public const float CoreSeconds = 0.24f;

        /// <summary>The jet pulses a little: how much the core swells and thins (a share of its radius), and how long a pulse is, metres.</summary>
        public const float CoreSurge = 0.15f;

        public const float CoreSurgeMetres = 0.6f;

        /// <summary>
        /// Drops a second the core breaks into, each to fly the rest of the arc on its own; how big they are, metres; how far each is off
        /// the jet's own speed (a share of it, slower or faster) and off its line (metres a second, any way): thin, water fans out wider
        /// than lava does. And how many may be in the air at once (a jet lobbed high is three seconds coming down).
        /// </summary>
        public const float DropsPerSecond = 700.0f;

        public const float DropSizeLeast = 0.12f;

        public const float DropSizeMost = 0.3f;

        public const float DropSlower = 0.9f;

        public const float DropFaster = 1.06f;

        public const float DropSpread = 0.7f;

        public const int DropsAtOnce = 2800;

        /// <summary>The foam streaks' length along the core, metres, and how fast they scroll down it.</summary>
        public const float StreakMetres = 0.9f;

        public const float StreakScrollPerSecond = 3.5f;

        /// <summary>Fine spray a second flung off the arc (it lives half a second), and mist puffs a second drifting off it.</summary>
        public const float SprayPerSecond = 380.0f;

        public const float MistPerSecond = 120.0f;

        /// <summary>How often the landing throws up a burst, seconds, and what one holds.</summary>
        public const float SplashSeconds = 0.05f;

        public const int SplashDrops = 16;

        public const int SplashPuffs = 4;

        public const float HissVolume = 0.5f;

        private static readonly Look Hose = new Look
        {
            Shape = new Stream
            {
                Name = "Water", Speed = WaterJetRules.Speed, FlightSeconds = WaterJetRules.FlightSeconds, GravityShare = WaterJetRules.GravityShare,
                Bunch = WaterJetRules.Bunch, RadiusStart = CoreRadiusStart, RadiusEnd = CoreRadiusEnd, AlphaStart = CoreAlphaStart,
                FadeShare = CoreSeconds / WaterJetRules.FlightSeconds, StreakMetres = StreakMetres, ScrollPerSecond = StreakScrollPerSecond,
                Surge = CoreSurge, SurgeMetres = CoreSurgeMetres, Volume = HissVolume,
            },
            CoreSeconds = CoreSeconds,
            DropsPerSecond = DropsPerSecond, DropSizeLeast = DropSizeLeast, DropSizeMost = DropSizeMost, DropSlower = DropSlower, DropFaster = DropFaster,
            DropSpread = DropSpread, DropsAtOnce = DropsAtOnce, SprayPerSecond = SprayPerSecond, MistPerSecond = MistPerSecond,
            SplashSeconds = SplashSeconds, SplashDrops = SplashDrops, SplashPuffs = SplashPuffs,
            // Water, not milk (owner, 2026-12-12: "a tinge bluer it seems too white"): foam is the palest of it, not white.
            Foam = new Color(0.9f, 0.96f, 1.0f, 1.0f), Body = new Color(0.5f, 0.76f, 1.0f, 1.0f),
            PaleDrop = new Color(0.8f, 0.92f, 1.0f, 1.0f), DeepDrop = new Color(0.42f, 0.7f, 1.0f, 1.0f), Mist = new Color(0.8f, 0.91f, 1.0f, 0.42f),
            Sound = () => WaterSounds.Hiss,
        };

        protected override Look Liquid => Hose;

        /// <summary>A jet on <paramref name="tip"/> (the staff's head), stopped until Run.</summary>
        public static WaterJet Make(Transform tip) => MakeOn<WaterJet>(tip, "WaterJet");
    }
}
