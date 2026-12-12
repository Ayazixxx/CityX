using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE VENOM STAFF'S POUR (docs/STAFFS.md; owner, 2026-12-12: "a poison version of the water and lava staff that functions the same but
    /// it shoots a purple poison liquid", then "can you make the venom more thick like a purple version of the magma?"). The lava's pour in
    /// purple: thick, in gouts, breaking into gobs, glowing, leaving pools that go dark with their cracks still lit. How it is drawn is
    /// every thick liquid's (<see cref="ThickLiquidJet"/>); here are its numbers, the lava's but for a few, and its colours: a pale lilac at
    /// its brightest, through violet and deep purple, to a near-black crust. All mine.
    /// </summary>
    public sealed class VenomJet : ThickLiquidJet
    {
        /// <summary>The pour's radius at the staff, metres, and what it would be at the end of its whole flight (the lava's).</summary>
        public const float CoreRadiusStart = LavaJet.CoreRadiusStart;

        public const float CoreRadiusEnd = LavaJet.CoreRadiusEnd;

        /// <summary>How long the pour holds together after it leaves the staff, seconds (some 4 m).</summary>
        public const float CoreSeconds = 0.28f;

        /// <summary>Gobs a second the pour breaks into, and how big they are, metres (the lava's: as thick).</summary>
        public const float GobsPerSecond = LavaJet.GobsPerSecond;

        public const float GobSizeLeast = LavaJet.GobSizeLeast;

        public const float GobSizeMost = LavaJet.GobSizeMost;

        /// <summary>Venom does not burn: it glows less than lava (1.6), lights less of what is round where it lands, and spits fewer sparks.</summary>
        public const float Glow = 1.35f;

        public const float LightLeast = 0.9f;

        public const float LightMost = 1.5f;

        public const float SparksPerSecond = 30.0f;

        public const float PourVolume = 0.45f;

        private static readonly Look Pour = new Look
        {
            Shape = new Stream
            {
                Name = "Venom", Speed = VenomJetRules.Speed, FlightSeconds = VenomJetRules.FlightSeconds, GravityShare = VenomJetRules.GravityShare,
                Bunch = VenomJetRules.Bunch, RadiusStart = CoreRadiusStart, RadiusEnd = CoreRadiusEnd, AlphaStart = 1.0f,
                FadeShare = CoreSeconds / VenomJetRules.FlightSeconds, StreakMetres = LavaJet.StreakMetres, ScrollPerSecond = LavaJet.StreakScrollPerSecond,
                Sway = LavaJet.Sway, Surge = LavaJet.CoreSurge, SurgeMetres = LavaJet.CoreSurgeMetres, Volume = PourVolume,
            },
            CoreSeconds = CoreSeconds,
            GobsPerSecond = GobsPerSecond, GobSizeLeast = GobSizeLeast, GobSizeMost = GobSizeMost, GobSlower = LavaJet.GobSlower,
            GobFaster = LavaJet.GobFaster, GobSpread = LavaJet.GobSpread, GobGrownByShare = LavaJet.GobGrownByShare, GobSizeAtFirst = LavaJet.GobSizeAtFirst,
            BlobsPerSecond = LavaJet.BlobsPerSecond, GlowPerSecond = LavaJet.GlowPerSecond, EmbersPerSecond = SparksPerSecond,
            SplashSeconds = LavaJet.SplashSeconds, SplashBlobs = LavaJet.SplashBlobs, SplashEmbers = 2,
            PoolSeconds = LavaJet.PoolSeconds, PoolWidthLeast = LavaJet.PoolWidthLeast, PoolWidthMost = LavaJet.PoolWidthMost,
            PoolLifeLeast = LavaJet.PoolLifeLeast, PoolLifeMost = LavaJet.PoolLifeMost, VeinsLifeShare = LavaJet.VeinsLifeShare,
            LightRange = 6.0f, LightLeast = LightLeast, LightMost = LightMost, LightColour = new Color(0.7f, 0.3f, 1.0f),
            Glow = Glow,
            Crust = new Color(0.06f, 0.02f, 0.09f), Low = new Color(0.36f, 0.05f, 0.56f), Mid = new Color(0.66f, 0.16f, 0.94f),
            Hottest = new Color(0.9f, 0.62f, 1.0f),
            Halo = new Color(0.6f, 0.15f, 1.0f, 0.12f), Smoke = new Color(0.16f, 0.07f, 0.2f, 0.4f), VeinTint = new Color(0.8f, 0.35f, 1.0f),
            Sound = () => LavaSounds.Pour,
        };

        protected override Look Liquid => Pour;

        /// <summary>The colour of venom at a heat from 0 (its dark crust) to 1 (pale lilac).</summary>
        public static Color Heat(float heat) => Pour.Colour(heat);

        /// <summary>A pour on <paramref name="tip"/> (the staff's head), stopped until Run.</summary>
        public static VenomJet Make(Transform tip) => MakeOn<VenomJet>(tip, "VenomJet");
    }
}
