using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE VENOM STAFF'S POUR (docs/STAFFS.md; owner, 2026-12-12: "a poison version of the water and lava staff that functions the same but
    /// it shoots a purple poison liquid", then "can you make the venom more thick like a purple version of the magma?", then "the venom
    /// reads as magic aura instead of purple goo, it shouldnt have any glow to it like the magma does"). The lava's pour in purple, and
    /// GOO: thick, in gouts, breaking into gobs, leaving puddles that dry dark, and NOTHING OF IT GLOWS. It is drawn no brighter than its
    /// colours (the bloom takes none of it), with no halo round the pour, no sparks, no light where it lands and no lit cracks in its
    /// puddles. How it is drawn is every thick liquid's (<see cref="ThickLiquidJet"/>); here are its numbers, the lava's but for what
    /// glows, and its colours: a mid violet at its brightest, through deep purple, to a near-black crust. All mine.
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

        /// <summary>Goo does not glow: drawn no brighter than its colours (the lava's 1.6 is what the bloom takes).</summary>
        public const float Glow = 1.0f;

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
            // No halo, no sparks, no light, no lit cracks: none of what makes the lava glow.
            BlobsPerSecond = LavaJet.BlobsPerSecond, GlowPerSecond = 0.0f, EmbersPerSecond = 0.0f,
            SplashSeconds = LavaJet.SplashSeconds, SplashBlobs = LavaJet.SplashBlobs, SplashEmbers = 0,
            PoolSeconds = LavaJet.PoolSeconds, PoolWidthLeast = LavaJet.PoolWidthLeast, PoolWidthMost = LavaJet.PoolWidthMost,
            PoolLifeLeast = LavaJet.PoolLifeLeast, PoolLifeMost = LavaJet.PoolLifeMost, VeinsLifeShare = 0.0f,
            LightRange = 0.0f, LightLeast = 0.0f, LightMost = 0.0f, LightColour = Color.black,
            Glow = Glow,
            Crust = new Color(0.05f, 0.02f, 0.08f), Low = new Color(0.24f, 0.05f, 0.38f), Mid = new Color(0.42f, 0.11f, 0.62f),
            Hottest = new Color(0.6f, 0.27f, 0.8f),
            Halo = Color.clear, Smoke = new Color(0.14f, 0.07f, 0.18f, 0.35f), VeinTint = Color.clear,
            Sound = () => LavaSounds.Pour,
        };

        protected override Look Liquid => Pour;

        /// <summary>The colour of venom from 0 (its dark crust) to 1 (its brightest, a mid violet).</summary>
        public static Color Heat(float heat) => Pour.Colour(heat);

        /// <summary>A pour on <paramref name="tip"/> (the staff's head), stopped until Run.</summary>
        public static VenomJet Make(Transform tip) => MakeOn<VenomJet>(tip, "VenomJet");
    }
}
