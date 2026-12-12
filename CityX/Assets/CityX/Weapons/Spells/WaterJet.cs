using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE JET OF WATER ITSELF, drawn in code (docs/STAFFS.md; owner: "try to make it look like the water from the hose on the firetruck in
    /// gta"; then "make it less of a beam and more of a wider splash like gta firetruck hose, there will be other beam attacks i make later").
    /// GTA V's cannon is a dense pale spray: a short solid core at the nozzle that falls in an arc and breaks up into a widening cone of
    /// froth and mist, and a billowing cloud where it hits. Thrown since 2026-12-12 (owner, after the lava staff's: "improve upon the water
    /// staff one in the same ways, maybe make it a tinge bluer it seems too white"): aimed up it rises and comes down again
    /// (WaterJetRules, LiquidArc). So, three parts, rebuilt every frame from the staff's head along the crosshair:
    /// <list type="bullet">
    /// <item>THE CORE: a tube along the arc, bright at the nozzle and gone <see cref="CoreSeconds"/> on, streaks of foam scrolling down it.</item>
    /// <item>THE SPRAY: the body of it. The drops the core breaks into, each flying the rest of the arc on its own and fanning out from the
    /// others as it goes; fine spray flung off on the way; a mist of soft puffs drifting off it.</item>
    /// <item>THE IMPACT: where the arc lands, drops thrown out and up and a cloud of mist rolling up off the ground.</item>
    /// </list>
    /// Water, not milk: the drops are from a pale blue to near white, the core blue between its streaks of foam, the mist faintly blue.
    /// Plus the hiss of it. The same on a copy of the staff on another player.
    /// </summary>
    public sealed class WaterJet : LiquidJet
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

        /// <summary>How far off the arc a bit of fine spray may start, metres.</summary>
        private const float SprayScatter = 0.14f;

        /// <summary>How often the landing throws up a burst, seconds, and what one holds.</summary>
        public const float SplashSeconds = 0.05f;

        public const int SplashDrops = 16;

        public const int SplashPuffs = 4;

        public const float HissVolume = 0.5f;

        // Water, not milk (owner, 2026-12-12: "a tinge bluer it seems too white"): foam is the palest of it, not white.
        private static readonly Color Foam = new Color(0.9f, 0.96f, 1.0f, 1.0f);
        private static readonly Color Water = new Color(0.5f, 0.76f, 1.0f, 1.0f);
        private static readonly Color PaleDrop = new Color(0.8f, 0.92f, 1.0f, 1.0f);
        private static readonly Color BlueDrop = new Color(0.42f, 0.7f, 1.0f, 1.0f);
        private static readonly Color MistColour = new Color(0.8f, 0.91f, 1.0f, 0.42f);
        private static Material _coreMaterial;
        private static Material _dropMaterial;
        private static Material _mistMaterial;

        private ParticleSystem _drops;
        private ParticleSystem _spray;
        private ParticleSystem _mist;
        private ParticleSystem _splash;
        private ParticleSystem _cloud;
        private float _splashIn;
        private float _dropDebt;
        private float _sprayDebt;
        private float _mistDebt;

        private static readonly Stream Hose = new Stream
        {
            Name = "Water", Speed = WaterJetRules.Speed, FlightSeconds = WaterJetRules.FlightSeconds, GravityShare = WaterJetRules.GravityShare,
            Bunch = WaterJetRules.Bunch, RadiusStart = CoreRadiusStart, RadiusEnd = CoreRadiusEnd, AlphaStart = CoreAlphaStart,
            FadeShare = CoreSeconds / WaterJetRules.FlightSeconds, StreakMetres = StreakMetres, ScrollPerSecond = StreakScrollPerSecond,
            Surge = CoreSurge, SurgeMetres = CoreSurgeMetres, Volume = HissVolume,
        };

        protected override Stream Shape => Hose;

        protected override Material CoreMaterial => _coreMaterial != null ? _coreMaterial : (_coreMaterial = Painted("WaterCore", StreakTexture(), Color.white));

        protected override AudioClip Sound => WaterSounds.Hiss;

        /// <summary>A jet on <paramref name="tip"/> (the staff's head), stopped until <see cref="Run"/>.</summary>
        public static WaterJet Make(Transform tip) => MakeOn<WaterJet>(tip, "WaterJet");

        protected override void BuildParts()
        {
            _drops = Particles("WaterDrops", DropMaterial, DropSizeLeast, DropSizeMost, 0.5f, 1.0f, WaterJetRules.GravityShare, true);
            ParticleSystem.MainModule drops = _drops.main;
            drops.maxParticles = DropsAtOnce;
            Tinted(_drops);
            _spray = Particles("WaterSpray", DropMaterial, 0.07f, 0.2f, 0.35f, 0.6f, 1.0f, true);
            Tinted(_spray);
            _mist = Particles("WaterMist", MistMaterial, 0.6f, 1.2f, 0.5f, 0.9f, 0.05f, false);
            _splash = Particles("WaterSplash", DropMaterial, 0.1f, 0.22f, 0.4f, 0.7f, 1.0f, true);
            Tinted(_splash);
            _cloud = Particles("WaterCloud", MistMaterial, 1.0f, 2.0f, 0.5f, 0.9f, -0.03f, false);
        }

        /// <summary>Each drop its own blue, from pale to the water's: all one colour, a spray reads as paint.</summary>
        private static void Tinted(ParticleSystem particles)
        {
            ParticleSystem.MainModule main = particles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(BlueDrop, PaleDrop);
        }

        private static Material DropMaterial => _dropMaterial != null ? _dropMaterial : (_dropMaterial = SoftGlow.Make("WaterDrop", Color.white, false));

        private static Material MistMaterial => _mistMaterial != null ? _mistMaterial : (_mistMaterial = SoftGlow.Make("WaterMist", MistColour, false));

        /// <summary>Foam streaking down the core: bright bands running along it, a little bluer between them; repeats along its length.</summary>
        private static Texture2D StreakTexture()
        {
            const int width = 256, height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "WaterStreaks", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float streak = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (3.0f * u + 0.6f * Mathf.Sin(2.0f * Mathf.PI * (v * 2.0f + 0.4f * u))));
                    float fine = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (11.0f * u + 1.5f * Mathf.Sin(2.0f * Mathf.PI * v * 3.0f)));
                    float foam = Mathf.Clamp01(0.55f * streak + 0.45f * fine);
                    Color colour = Color.Lerp(Water, Foam, foam);
                    colour.a = 0.8f + 0.2f * foam;
                    pixels[y * width + x] = colour;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>The drops the core breaks into, thrown to fly its arc; fine spray flung off it on the way; and mist drifting off it.</summary>
        protected override void Shed(int last, float deltaTime)
        {
            // Each drop left the staff with the jet, a little slower or faster and a little aside, and comes out of the core somewhere
            // along it; from there it falls as the jet does and lives as long as the flight to where that lands. Their little differences
            // carry them apart the further they fly: a cone that follows the arc, not a beam.
            float gravity = Physics.gravity.magnitude * WaterJetRules.GravityShare;
            _dropDebt += DropsPerSecond * deltaTime;
            while (_dropDebt >= 1.0f)
            {
                _dropDebt -= 1.0f;
                float outAt = Random.Range(0.0f, Mathf.Min(CoreSeconds, Flight * 0.8f));
                Vector3 left = Flow[0] * Random.Range(DropSlower, DropFaster) + Random.insideUnitSphere * DropSpread;
                Vector3 at = LiquidArc.At(Arc[0], left, gravity, outAt, out Vector3 flow);
                _drops.Emit(new ParticleSystem.EmitParams
                {
                    position = at, velocity = flow, startLifetime = Mathf.Max(0.1f, (Flight - outAt) * Random.Range(0.94f, 1.04f)),
                    startSize = Random.Range(DropSizeLeast, DropSizeMost),
                }, 1);
            }
            _sprayDebt += SprayPerSecond * deltaTime;
            while (_sprayDebt >= 1.0f)
            {
                _sprayDebt -= 1.0f;
                float s = Random.Range(0.05f, 1.0f);
                Sample(s, last, out Vector3 at, out Vector3 flow);
                Vector3 velocity = flow * Random.Range(0.65f, 1.0f) + Random.insideUnitSphere * Mathf.Lerp(0.4f, 3.0f, s);
                _spray.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * SprayScatter, velocity = velocity }, 1);
            }
            _mistDebt += MistPerSecond * deltaTime;
            while (_mistDebt >= 1.0f)
            {
                _mistDebt -= 1.0f;
                float s = Random.Range(0.3f, 1.0f);
                Sample(s, last, out Vector3 at, out Vector3 flow);
                Vector3 velocity = flow * Random.Range(0.2f, 0.5f) + Random.insideUnitSphere * 1.5f + Vector3.up * 0.3f;
                _mist.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.25f, velocity = velocity }, 1);
            }
        }

        /// <summary>Where the arc lands: drops thrown out and up off the surface, and a cloud of mist rolling up.</summary>
        protected override void Splash(Vector3 normal, float deltaTime)
        {
            _splashIn -= deltaTime;
            if (_splashIn > 0.0f)
            {
                return;
            }
            _splashIn = SplashSeconds;
            Vector3 flow = Flow[Segments];
            Vector3 bounce = Vector3.Reflect(flow.normalized, normal);
            for (int i = 0; i < SplashDrops; i++)
            {
                Vector3 velocity = (bounce * 0.35f + normal * 0.6f + Random.insideUnitSphere * 0.7f).normalized * Random.Range(3.0f, 7.0f);
                _splash.Emit(new ParticleSystem.EmitParams { position = Landing + normal * 0.05f, velocity = velocity }, 1);
            }
            for (int i = 0; i < SplashPuffs; i++)
            {
                Vector3 velocity = (normal * 0.8f + bounce * 0.3f + Random.insideUnitSphere * 0.5f).normalized * Random.Range(1.0f, 2.5f);
                _cloud.Emit(new ParticleSystem.EmitParams { position = Landing + normal * 0.2f + Random.insideUnitSphere * 0.3f, velocity = velocity }, 1);
            }
        }
    }
}
