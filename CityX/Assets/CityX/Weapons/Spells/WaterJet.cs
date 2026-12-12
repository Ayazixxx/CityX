using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE JET OF WATER ITSELF, drawn in code (docs/STAFFS.md; owner: "try to make it look like the water from the hose on the firetruck in
    /// gta"; then "make it less of a beam and more of a wider splash like gta firetruck hose, there will be other beam attacks i make later").
    /// GTA V's cannon is a dense WHITE spray: a short solid core at the nozzle that falls in an arc and breaks up into a widening cone of
    /// froth and mist, and a billowing white cloud where it hits. So, three parts, rebuilt every frame from the staff's head along the crosshair:
    /// <list type="bullet">
    /// <item>THE CORE: a tube along the falling arc (<see cref="GravityShare"/> of gravity), bright at the nozzle and gone by
    /// <see cref="CoreFadeShare"/> of the reach, streaks of foam scrolling down it, cut where it meets the world.</item>
    /// <item>THE SPRAY: the body of it -- white drops shed all along the arc with its flow, fanning out the further they have flown, and a
    /// mist of soft puffs drifting off its second half.</item>
    /// <item>THE IMPACT: where the arc lands, drops thrown out and up and a cloud of mist rolling up off the ground.</item>
    /// </list>
    /// Plus the hiss of it. The same on a copy of the staff on another player.
    /// </summary>
    public sealed class WaterJet : LiquidJet
    {
        /// <summary>How fast the water leaves the nozzle, metres a second, and how far it reaches along its arc.</summary>
        public const float Speed = 26.0f;

        public const float Reach = WaterJetRules.Range;

        /// <summary>The arc's fall, as a share of gravity: a cannon's jet sags, it does not drop like a thrown ball.</summary>
        public const float GravityShare = 0.3f;

        /// <summary>The core's radius at the nozzle and at the end of its reach, metres.</summary>
        public const float CoreRadiusStart = 0.06f;

        public const float CoreRadiusEnd = 0.14f;

        /// <summary>How solid the core is at the nozzle, and how far along the reach it has broken up into spray entirely (owner: "less of a beam").</summary>
        public const float CoreAlphaStart = 0.92f;

        public const float CoreFadeShare = 0.4f;

        /// <summary>The foam streaks' length along the core, metres, and how fast they scroll down it.</summary>
        public const float StreakMetres = 0.9f;

        public const float StreakScrollPerSecond = 3.5f;

        /// <summary>Drops a second peeling off the arc, and mist puffs a second drifting off its end.</summary>
        public const float SprayPerSecond = 900.0f;

        public const float MistPerSecond = 120.0f;

        /// <summary>How often the landing throws up a burst, seconds, and what one holds.</summary>
        public const float SplashSeconds = 0.05f;

        public const int SplashDrops = 16;

        public const int SplashPuffs = 4;

        public const float HissVolume = 0.5f;

        private static readonly Color Foam = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        private static readonly Color Water = new Color(0.8f, 0.92f, 1.0f, 1.0f);
        private static readonly Color MistColour = new Color(0.95f, 0.98f, 1.0f, 0.45f);
        private static Material _coreMaterial;
        private static Material _dropMaterial;
        private static Material _mistMaterial;

        private ParticleSystem _spray;
        private ParticleSystem _mist;
        private ParticleSystem _splash;
        private ParticleSystem _cloud;
        private float _splashIn;
        private float _sprayDebt;
        private float _mistDebt;

        private static readonly Stream Hose = new Stream
        {
            Name = "Water", Speed = Speed, FlightSeconds = Reach / Speed, GravityShare = GravityShare, RadiusStart = CoreRadiusStart, RadiusEnd = CoreRadiusEnd,
            AlphaStart = CoreAlphaStart, FadeShare = CoreFadeShare, StreakMetres = StreakMetres, ScrollPerSecond = StreakScrollPerSecond, Volume = HissVolume,
        };

        protected override Stream Shape => Hose;

        protected override Material CoreMaterial => _coreMaterial != null ? _coreMaterial : (_coreMaterial = Painted("WaterCore", StreakTexture(), Color.white));

        protected override AudioClip Sound => WaterSounds.Hiss;

        /// <summary>A jet on <paramref name="tip"/> (the staff's head), stopped until <see cref="Run"/>.</summary>
        public static WaterJet Make(Transform tip) => MakeOn<WaterJet>(tip, "WaterJet");

        protected override void BuildParts()
        {
            _spray = Particles("WaterSpray", DropMaterial, 0.1f, 0.3f, 0.35f, 0.6f, 1.0f, true);
            _mist = Particles("WaterMist", MistMaterial, 0.6f, 1.2f, 0.5f, 0.9f, 0.05f, false);
            _splash = Particles("WaterSplash", DropMaterial, 0.1f, 0.22f, 0.4f, 0.7f, 1.0f, true);
            _cloud = Particles("WaterCloud", MistMaterial, 1.0f, 2.0f, 0.5f, 0.9f, -0.03f, false);
        }

        private static Material DropMaterial => _dropMaterial != null ? _dropMaterial : (_dropMaterial = SoftGlow.Make("WaterDrop", Foam, false));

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

        /// <summary>Drops peel off the arc's far half with its flow, and mist drifts off its last third.</summary>
        protected override void Shed(int last, float deltaTime)
        {
            _sprayDebt += SprayPerSecond * deltaTime;
            while (_sprayDebt >= 1.0f)
            {
                _sprayDebt -= 1.0f;
                float s = Random.Range(0.05f, 1.0f);
                Sample(s, last, out Vector3 at, out Vector3 flow);
                // The spray fans out the further it has flown: a cone, not a beam.
                Vector3 velocity = flow * Random.Range(0.65f, 1.0f) + Random.insideUnitSphere * Mathf.Lerp(0.4f, 3.5f, s);
                _spray.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * CoreRadiusEnd, velocity = velocity }, 1);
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
