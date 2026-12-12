using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE VENOM STAFF'S JET (docs/STAFFS.md; owner, 2026-12-12: "a poison version of the water and lava staff that functions the same but
    /// it shoots a purple poison liquid"). Thicker than water and thinner than lava: fewer and bigger drops, a core that comes in gouts,
    /// and all of it purple, from a deep violet to a pale lilac, under a purple haze. How it is drawn is every thin liquid's
    /// (<see cref="ThinLiquidJet"/>); here are its numbers and its colours, all mine.
    /// </summary>
    public sealed class VenomJet : ThinLiquidJet
    {
        /// <summary>The core's radius at the staff, metres, and what it would be at the end of its whole flight.</summary>
        public const float CoreRadiusStart = 0.07f;

        public const float CoreRadiusEnd = 0.8f;

        /// <summary>How long after leaving the staff the core has broken up entirely, seconds (some 3.5 m).</summary>
        public const float CoreSeconds = 0.25f;

        /// <summary>Venom comes in gouts: how much the core swells and thins (a share of its radius), and how long a gout is, metres.</summary>
        public const float CoreSurge = 0.32f;

        public const float CoreSurgeMetres = 0.7f;

        /// <summary>Drops a second the core breaks into (the water's 700: it is thicker), and how big they are, metres (bigger than water's).</summary>
        public const float DropsPerSecond = 380.0f;

        public const float DropSizeLeast = 0.14f;

        public const float DropSizeMost = 0.34f;

        public const float HissVolume = 0.45f;

        private static readonly Look Spit = new Look
        {
            Shape = new Stream
            {
                Name = "Venom", Speed = VenomJetRules.Speed, FlightSeconds = VenomJetRules.FlightSeconds, GravityShare = VenomJetRules.GravityShare,
                Bunch = VenomJetRules.Bunch, RadiusStart = CoreRadiusStart, RadiusEnd = CoreRadiusEnd, AlphaStart = 0.95f,
                FadeShare = CoreSeconds / VenomJetRules.FlightSeconds, StreakMetres = 1.1f, ScrollPerSecond = 2.6f,
                Surge = CoreSurge, SurgeMetres = CoreSurgeMetres, Volume = HissVolume,
            },
            CoreSeconds = CoreSeconds,
            DropsPerSecond = DropsPerSecond, DropSizeLeast = DropSizeLeast, DropSizeMost = DropSizeMost, DropSlower = 0.91f, DropFaster = 1.06f,
            DropSpread = 0.6f, DropsAtOnce = 1600, SprayPerSecond = 220.0f, MistPerSecond = 90.0f,
            SplashSeconds = 0.06f, SplashDrops = 12, SplashPuffs = 4,
            Foam = new Color(0.86f, 0.62f, 1.0f, 1.0f), Body = new Color(0.44f, 0.1f, 0.66f, 1.0f),
            PaleDrop = new Color(0.78f, 0.46f, 1.0f, 1.0f), DeepDrop = new Color(0.4f, 0.08f, 0.62f, 1.0f), Mist = new Color(0.5f, 0.22f, 0.66f, 0.4f),
            Sound = () => WaterSounds.Hiss,
        };

        protected override Look Liquid => Spit;

        /// <summary>A jet on <paramref name="tip"/> (the staff's head), stopped until Run.</summary>
        public static VenomJet Make(Transform tip) => MakeOn<VenomJet>(tip, "VenomJet");
    }
}
