using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE LAVA STAFF'S POUR (docs/STAFFS.md, "The Lava Staff"; owner, 2026-12-10: "create a good spraying liquid lava effect use the water
    /// staff as an example to work from", then "research video game lava and how to achieve a good looking video game lava"; 2026-12-12: "it
    /// looks too much like a beam. make it so when you aim it upward then it goes up initially then downward with the gravity like actual lava
    /// would behave"). How it is drawn is every thick liquid's (<see cref="ThickLiquidJet"/>, written for this one); here are its numbers and
    /// its colours: white-yellow at its hottest, through orange and red, to a dark crust. Not here: the air shimmering over it (heat haze
    /// needs a pass that bends what is behind it, which the game does not have).
    /// </summary>
    public sealed class LavaJet : ThickLiquidJet
    {
        /// <summary>The pour's radius at the staff, metres (thicker than the water's), and how fast it widens: what it would be at the end of its whole flight.</summary>
        public const float CoreRadiusStart = 0.08f;

        public const float CoreRadiusEnd = 0.5f;

        /// <summary>How long the pour holds together after it leaves the staff, seconds (some 3 m): thinning all the way, and gone by then.</summary>
        public const float CoreSeconds = 0.28f;

        /// <summary>The pour comes in gouts: how much it swells and thins (a share of its radius), and how long a gout is, metres.</summary>
        public const float CoreSurge = 0.4f;

        public const float CoreSurgeMetres = 0.8f;

        /// <summary>
        /// Gobs a second the pour breaks into, each to fly the rest of the arc on its own; how big they are, metres; how far each is off
        /// the pour's own speed (a share of it, slower or faster) and off its line (metres a second, any way): enough that they come
        /// apart, not so much that it sprays like a sprinkler.
        /// </summary>
        public const float GobsPerSecond = 170.0f;

        public const float GobSizeLeast = 0.16f;

        public const float GobSizeMost = 0.38f;

        public const float GobSlower = 0.92f;

        public const float GobFaster = 1.06f;

        public const float GobSpread = 0.5f;

        /// <summary>A gob comes out of the pour small, and is its whole size by this share of its flight.</summary>
        public const float GobGrownByShare = 0.2f;

        public const float GobSizeAtFirst = 0.45f;

        /// <summary>The length of the core's molten pattern along it, metres, and how fast it runs down it.</summary>
        public const float StreakMetres = 1.4f;

        public const float StreakScrollPerSecond = 2.2f;

        /// <summary>Small drops a second flung off the arc (the water's are 900: thick, it sheds few), the halo's puffs round the pour, and the embers.</summary>
        public const float BlobsPerSecond = 120.0f;

        public const float GlowPerSecond = 45.0f;

        public const float EmbersPerSecond = 60.0f;

        /// <summary>How often the landing throws up a burst, seconds, and what one holds.</summary>
        public const float SplashSeconds = 0.06f;

        public const int SplashBlobs = 7;

        public const int SplashEmbers = 3;

        /// <summary>How often the landing leaves a pool on the world, seconds; how wide a pool is, metres; and how long it takes to cool and go, seconds.</summary>
        public const float PoolSeconds = 0.14f;

        public const float PoolWidthLeast = 0.6f;

        public const float PoolWidthMost = 1.2f;

        public const float PoolLifeLeast = 5.0f;

        public const float PoolLifeMost = 7.0f;

        /// <summary>The share of a pool's life its cracks go on glowing after its crust has gone dark.</summary>
        public const float VeinsLifeShare = 0.75f;

        /// <summary>The light where it lands: how far it reaches, metres, and how bright it flickers between.</summary>
        public const float LightRange = 8.0f;

        public const float LightLeast = 1.6f;

        public const float LightMost = 2.6f;

        public const float PourVolume = 0.55f;

        /// <summary>How far the pour would snake off its arc by the end of its whole flight, metres (some 6 cm where it breaks up).</summary>
        public const float Sway = 0.6f;

        private static readonly Look Pour = new Look
        {
            Shape = new Stream
            {
                Name = "Lava", Speed = LavaJetRules.Speed, FlightSeconds = LavaJetRules.FlightSeconds, GravityShare = LavaJetRules.GravityShare,
                Bunch = LavaJetRules.Bunch, RadiusStart = CoreRadiusStart, RadiusEnd = CoreRadiusEnd, AlphaStart = 1.0f,
                FadeShare = CoreSeconds / LavaJetRules.FlightSeconds, StreakMetres = StreakMetres, ScrollPerSecond = StreakScrollPerSecond,
                Sway = Sway, Surge = CoreSurge, SurgeMetres = CoreSurgeMetres, Volume = PourVolume,
            },
            CoreSeconds = CoreSeconds,
            GobsPerSecond = GobsPerSecond, GobSizeLeast = GobSizeLeast, GobSizeMost = GobSizeMost, GobSlower = GobSlower, GobFaster = GobFaster,
            GobSpread = GobSpread, GobGrownByShare = GobGrownByShare, GobSizeAtFirst = GobSizeAtFirst,
            BlobsPerSecond = BlobsPerSecond, GlowPerSecond = GlowPerSecond, EmbersPerSecond = EmbersPerSecond,
            SplashSeconds = SplashSeconds, SplashBlobs = SplashBlobs, SplashEmbers = SplashEmbers,
            PoolSeconds = PoolSeconds, PoolWidthLeast = PoolWidthLeast, PoolWidthMost = PoolWidthMost, PoolLifeLeast = PoolLifeLeast,
            PoolLifeMost = PoolLifeMost, VeinsLifeShare = VeinsLifeShare,
            LightRange = LightRange, LightLeast = LightLeast, LightMost = LightMost, LightColour = new Color(1.0f, 0.45f, 0.12f),
            Glow = 1.6f,
            Crust = new Color(0.1f, 0.045f, 0.035f), Low = new Color(0.8f, 0.1f, 0.02f), Mid = new Color(1.0f, 0.42f, 0.04f),
            Hottest = new Color(1.0f, 0.86f, 0.32f),
            Halo = new Color(1.0f, 0.3f, 0.05f, 0.12f), Smoke = new Color(0.1f, 0.085f, 0.08f, 0.4f), VeinTint = new Color(1.0f, 0.55f, 0.15f),
            Sound = () => LavaSounds.Pour,
        };

        protected override Look Liquid => Pour;

        /// <summary>The colour of lava at a heat from 0 (cold crust) to 1 (white-yellow): the one ramp everything of it is coloured by.</summary>
        public static Color Heat(float heat) => Pour.Colour(heat);

        /// <summary>A pour on <paramref name="tip"/> (the staff's head), stopped until Run.</summary>
        public static LavaJet Make(Transform tip) => MakeOn<LavaJet>(tip, "LavaJet");
    }
}
