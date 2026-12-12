using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE POUR OF LAVA ITSELF, drawn in code (docs/STAFFS.md, "The Lava Staff"; owner, 2026-12-10: "create a good spraying liquid lava effect
    /// use the water staff as an example to work from", then "research video game lava and how to achieve a good looking video game lava").
    /// What the research says makes lava read as lava, and what is done about each here:
    /// <list type="bullet">
    /// <item>IT IS COLOURED BY ITS HEAT, and it cools: white-yellow where it is hottest, through orange and red to a dark crust
    /// (<see cref="Heat"/>). The core is hot yellow streaked with orange and flecked with dark crust; every blob thrown off it starts yellow
    /// and goes dark as it flies; what lands glows, then crusts over black with its cracks still glowing, then is gone.</item>
    /// <item>THE DARK IS WHAT MAKES THE BRIGHT: lava all one orange reads as juice. Crust on the core, cooled blobs, black pools, dark smoke.</item>
    /// <item>IT GLOWS: brighter than white, so the bloom takes it (the materials' colours are over 1), a soft halo along the stream, and a
    /// real light on the ground and the bodies round where it lands.</item>
    /// <item>IT IS HEAVY AND THICK, AND THROWN: slower than water and falling by the whole of gravity, so aimed up it rises and comes down
    /// again (LavaJetRules). It leaves the staff as a pour that comes in gouts and holds together for its first metres only; past
    /// that it is the gobs it has broken into, each flying the arc on its own and a little apart from the rest (owner, 2026-12-12: "it
    /// looks too much like a beam"). Fewer and bigger drops than water's, a low splash that throws them out rather than up.</item>
    /// <item>IT THROWS EMBERS AND SMOKES: sparks drifting up off the stream and the landing, dark smoke rolling off where it lands.</item>
    /// </list>
    /// Not here: the air shimmering over it (heat haze needs a pass that bends what is behind it, which the game does not have).
    /// The stream itself, its arc and its core's tube are every sprayed liquid's (<see cref="LiquidJet"/>).
    /// </summary>
    public sealed class LavaJet : LiquidJet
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

        /// <summary>How far off the arc a small drop may start, metres.</summary>
        private const float DropScatter = 0.15f;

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

        /// <summary>How much brighter than white the lava is drawn, so the bloom takes it.</summary>
        private const float Glow = 1.6f;

        /// <summary>How far the pour would snake off its arc by the end of its whole flight, metres (some 6 cm where it breaks up).</summary>
        public const float Sway = 0.6f;

        private static readonly Color Yellow = new Color(1.0f, 0.86f, 0.32f);
        private static readonly Color Orange = new Color(1.0f, 0.42f, 0.04f);
        private static readonly Color Red = new Color(0.8f, 0.1f, 0.02f);
        private static readonly Color Crust = new Color(0.1f, 0.045f, 0.035f);
        private static readonly Color LightColour = new Color(1.0f, 0.45f, 0.12f);

        private static Material _coreMaterial;
        private static Material _blobMaterial;
        private static Material _glowMaterial;
        private static Material _emberMaterial;
        private static Material _smokeMaterial;
        private static Material _poolMaterial;
        private static Material _veinMaterial;

        private ParticleSystem _gobs;
        private ParticleSystem _blobs;
        private ParticleSystem _glow;
        private ParticleSystem _embers;
        private ParticleSystem _splash;
        private ParticleSystem _smoke;
        private ParticleSystem _pools;
        private ParticleSystem _veins;
        private Light _light;
        private float _gobDebt;
        private float _blobDebt;
        private float _glowDebt;
        private float _emberDebt;
        private float _splashIn;
        private float _poolIn;
        private float _flicker;

        private static readonly Stream Pour = new Stream
        {
            Name = "Lava", Speed = LavaJetRules.Speed, FlightSeconds = LavaJetRules.FlightSeconds, GravityShare = LavaJetRules.GravityShare, Bunch = LavaJetRules.Bunch,
            RadiusStart = CoreRadiusStart, RadiusEnd = CoreRadiusEnd, AlphaStart = 1.0f, FadeShare = CoreSeconds / LavaJetRules.FlightSeconds,
            StreakMetres = StreakMetres, ScrollPerSecond = StreakScrollPerSecond, Sway = Sway, Surge = CoreSurge, SurgeMetres = CoreSurgeMetres, Volume = PourVolume,
        };

        protected override Stream Shape => Pour;

        protected override Material CoreMaterial =>
            _coreMaterial != null ? _coreMaterial : (_coreMaterial = Painted("LavaCore", MoltenTexture(), new Color(Glow, Glow, Glow, 1.0f)));

        protected override AudioClip Sound => LavaSounds.Pour;

        /// <summary>How many pools lie cooling on the world from this pour.</summary>
        public int PoolsLying => _pools != null ? _pools.particleCount : 0;

        /// <summary>A pour on <paramref name="tip"/> (the staff's head), stopped until Run.</summary>
        public static LavaJet Make(Transform tip) => MakeOn<LavaJet>(tip, "LavaJet");

        /// <summary>
        /// The colour of lava at a heat from 0 (cold crust) to 1 (white-yellow): the one ramp everything here is coloured by.
        /// </summary>
        public static Color Heat(float heat)
        {
            heat = Mathf.Clamp01(heat);
            if (heat < 0.3f)
            {
                return Color.Lerp(Crust, Red, heat / 0.3f);
            }
            return heat < 0.6f ? Color.Lerp(Red, Orange, (heat - 0.3f) / 0.3f) : Color.Lerp(Orange, Yellow, (heat - 0.6f) / 0.4f);
        }

        protected override void BuildParts()
        {
            _blobMaterial = _blobMaterial != null ? _blobMaterial : Painted("LavaBlob", BlobTexture(), new Color(Glow, Glow, Glow, 1.0f));
            _glowMaterial = _glowMaterial != null ? _glowMaterial : SoftGlow.Make("LavaGlow", new Color(1.0f, 0.3f, 0.05f, 0.12f), true);
            _emberMaterial = _emberMaterial != null ? _emberMaterial : SoftGlow.Make("LavaEmber", new Color(Glow, Glow, Glow, 1.0f), true);
            _smokeMaterial = _smokeMaterial != null ? _smokeMaterial : SoftGlow.Make("LavaSmoke", new Color(0.1f, 0.085f, 0.08f, 0.4f), false);
            _poolMaterial = _poolMaterial != null ? _poolMaterial : Painted("LavaPool", PoolTexture(false), new Color(Glow, Glow, Glow, 1.0f));
            _veinMaterial = _veinMaterial != null ? _veinMaterial : Painted("LavaVeins", PoolTexture(true), new Color(Glow, Glow * 0.55f, Glow * 0.15f, 1.0f), true);

            // Gobs keep their heat the whole way down (a lump that size has no time to crust): yellow off the staff, orange as they land.
            _gobs = Particles("LavaGobs", _blobMaterial, GobSizeLeast, GobSizeMost, 0.5f, 1.0f, LavaJetRules.GravityShare, true);
            Thick(_gobs, Cooling(1.0f, 0.9f, 0.75f, 0.6f, 0.93f));
            ParticleSystem.SizeOverLifetimeModule grow = _gobs.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1.0f,
                new AnimationCurve(new Keyframe(0.0f, GobSizeAtFirst), new Keyframe(GobGrownByShare, 1.0f), new Keyframe(1.0f, 0.9f)));

            // Blobs cool as they fly: yellow off the stream, dark by the time they are gone.
            Gradient cooling = Cooling(0.9f, 0.6f, 0.35f, 0.08f, 0.75f);
            _blobs = Particles("LavaBlobs", _blobMaterial, 0.07f, 0.2f, 0.5f, 0.9f, 1.0f, true);
            Thick(_blobs, cooling);
            _splash = Particles("LavaSplash", _blobMaterial, 0.06f, 0.16f, 0.5f, 0.9f, 1.0f, true);
            Thick(_splash, cooling);
            _glow = Particles("LavaGlow", _glowMaterial, 0.5f, 0.9f, 0.12f, 0.25f, 0.0f, false);
            _embers = Particles("LavaEmbers", _emberMaterial, 0.03f, 0.08f, 0.6f, 1.3f, -0.12f, false);
            Coloured(_embers, Cooling(1.0f, 0.8f, 0.5f, 0.3f, 0.5f));
            ParticleSystem.SizeOverLifetimeModule shrink = _embers.sizeOverLifetime;
            shrink.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.Linear(0.0f, 1.0f, 1.0f, 0.3f));
            _smoke = Particles("LavaSmoke", _smokeMaterial, 0.6f, 1.2f, 1.0f, 1.8f, -0.1f, false);

            // What lands: a pool that glows, crusts over dark, and its cracks that glow on over the crust.
            _pools = Lying("LavaPools", _poolMaterial, Cooling(0.8f, 0.3f, 0.1f, 0.0f, 0.85f), 0);
            _veins = Lying("LavaVeins", _veinMaterial, Cooling(1.0f, 0.9f, 0.75f, 0.5f, 0.5f), -1);

            _light = Part("LavaLight").AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = LightColour;
            _light.range = LightRange;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
        }

        /// <summary>
        /// A gradient that cools: the heat's colour at the start of a life, a third and two thirds through it and at its end, whole until
        /// <paramref name="fadeFrom"/> of the life and gone by its end.
        /// </summary>
        private static Gradient Cooling(float heatStart, float heatThird, float heatTwoThirds, float heatEnd, float fadeFrom)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Heat(heatStart), 0.0f), new GradientColorKey(Heat(heatThird), 0.33f),
                    new GradientColorKey(Heat(heatTwoThirds), 0.66f), new GradientColorKey(Heat(heatEnd), 1.0f),
                },
                new[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(1.0f, fadeFrom), new GradientAlphaKey(0.0f, 1.0f) });
            return gradient;
        }

        private static void Coloured(ParticleSystem particles, Gradient gradient)
        {
            ParticleSystem.ColorOverLifetimeModule colour = particles.colorOverLifetime;
            colour.color = gradient;
        }

        /// <summary>Thick drops: they stretch less along their flight than water's, and cool as they go.</summary>
        private static void Thick(ParticleSystem particles, Gradient cooling)
        {
            Coloured(particles, cooling);
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.velocityScale = 0.035f;
            renderer.lengthScale = 1.0f;
        }

        /// <summary>Particles that lie flat on what they landed on, each turned as it is put down, and stay the size they landed.</summary>
        private ParticleSystem Lying(string name, Material material, Gradient gradient, int order)
        {
            ParticleSystem particles = Particles(name, material, PoolWidthLeast, PoolWidthMost, PoolLifeLeast, PoolLifeMost, 0.0f, false);
            Coloured(particles, gradient);
            ParticleSystem.MainModule main = particles.main;
            main.startRotation3D = true;
            main.maxParticles = 200;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.EaseInOut(0.0f, 0.35f, 0.08f, 1.0f));   // it spreads as it lands
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.sortingFudge = order;
            return particles;
        }

        /// <summary>From 0 where <paramref name="value"/> is at <paramref name="from"/> to 1 where it is at <paramref name="to"/>, eased at both ends.</summary>
        private static float Rise(float from, float to, float value) => Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(from, to, value));

        /// <summary>
        /// The molten core: hot yellow running along it, streaked with orange, flecked with islands of dark crust; repeats along its length.
        /// </summary>
        private static Texture2D MoltenTexture()
        {
            const int width = 256, height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "LavaMolten", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float flow = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (2.0f * u + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (v * 2.0f + u))));
                    float fine = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (5.0f * u + 1.2f * Mathf.Sin(2.0f * Mathf.PI * (v * 2.0f + 2.0f * u))));
                    float islands = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (2.0f * u + v + 0.6f * Mathf.Sin(2.0f * Mathf.PI * (v + 3.0f * u))));
                    // Hot everywhere but where the crust has formed, and the crust's edge is the reddest: it is cooling there.
                    float heat = 0.5f + 0.38f * flow + 0.1f * fine;
                    float crust = Rise(0.8f, 0.95f, islands * (0.7f + 0.3f * fine));
                    Color colour = Heat(Mathf.Lerp(heat, 0.0f, crust));
                    colour.a = 1.0f;
                    pixels[y * width + x] = colour;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>A blob: a round drop with a firm edge, brightest in its middle.</summary>
        private static Texture2D BlobTexture()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "LavaBlob", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2.0f - 1.0f, dy = (y + 0.5f) / size * 2.0f - 1.0f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float bright = Mathf.Lerp(1.0f, 0.5f, Mathf.Clamp01(d));
                    pixels[y * size + x] = new Color(bright, bright, bright, 1.0f - Rise(0.7f, 0.95f, d));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>
        /// A pool as it lies: a blotch with a ragged edge, white for its gradient to colour; or, <paramref name="veins"/>, only the cracks
        /// across that blotch (the seams between a scatter of plates), which glow on after the crust has gone dark.
        /// </summary>
        private static Texture2D PoolTexture(bool veins)
        {
            const int size = 64, plates = 11;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = veins ? "LavaVeins" : "LavaPool", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var seeds = new Vector2[plates];
            var random = new System.Random(7);
            for (int i = 0; i < plates; i++)
            {
                seeds[i] = new Vector2((float)random.NextDouble() * 1.6f - 0.8f, (float)random.NextDouble() * 1.6f - 0.8f);
            }
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2.0f - 1.0f, dy = (y + 0.5f) / size * 2.0f - 1.0f;
                    float angle = Mathf.Atan2(dy, dx);
                    float edge = 0.72f + 0.12f * Mathf.Sin(3.0f * angle + 1.0f) + 0.08f * Mathf.Sin(5.0f * angle + 2.3f) + 0.05f * Mathf.Sin(9.0f * angle);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float inside = 1.0f - Rise(edge - 0.1f, edge, d);
                    float alpha = inside;
                    if (veins)
                    {
                        float nearest = float.MaxValue, next = float.MaxValue;
                        foreach (Vector2 seed in seeds)
                        {
                            float to = Vector2.Distance(seed, new Vector2(dx, dy));
                            if (to < nearest)
                            {
                                next = nearest;
                                nearest = to;
                            }
                            else if (to < next)
                            {
                                next = to;
                            }
                        }
                        alpha = inside * (1.0f - Rise(0.0f, 0.09f, next - nearest));
                    }
                    pixels[y * size + x] = new Color(1.0f, 1.0f, 1.0f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>
        /// The gobs the pour breaks into, thrown from the staff to fly its arc; small drops flung off it on the way; a halo of soft glow
        /// round the pour; embers drifting up off it; and the light follows its end.
        /// </summary>
        protected override void Shed(int last, float deltaTime)
        {
            // Each gob left the staff with the pour, a little slower or faster and a little aside, and comes out of it somewhere along
            // its length (so the pour is seen whole at the staff, and sheds them as it goes); from there it falls as the pour does and
            // lives as long as the flight to where that lands. Past the pour's first metres the spray is these, apart from one another.
            float gravity = Physics.gravity.magnitude * LavaJetRules.GravityShare;
            _gobDebt += GobsPerSecond * deltaTime;
            while (_gobDebt >= 1.0f)
            {
                _gobDebt -= 1.0f;
                float outAt = Random.Range(0.0f, Mathf.Min(CoreSeconds, Flight * 0.8f));
                Vector3 left = Flow[0] * Random.Range(GobSlower, GobFaster) + Random.insideUnitSphere * GobSpread;
                Vector3 at = LiquidArc.At(Arc[0], left, gravity, outAt, out Vector3 flow);
                _gobs.Emit(new ParticleSystem.EmitParams
                {
                    position = at, velocity = flow, startLifetime = Mathf.Max(0.1f, (Flight - outAt) * Random.Range(0.94f, 1.04f)),
                    startSize = Random.Range(GobSizeLeast, GobSizeMost),
                }, 1);
            }
            _blobDebt += BlobsPerSecond * deltaTime;
            while (_blobDebt >= 1.0f)
            {
                _blobDebt -= 1.0f;
                float s = Random.Range(0.05f, 1.0f);
                Sample(s, last, out Vector3 at, out Vector3 flow);
                Vector3 velocity = flow * Random.Range(0.7f, 1.0f) + Random.insideUnitSphere * Mathf.Lerp(0.3f, 1.8f, s);
                _blobs.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * DropScatter, velocity = velocity }, 1);
            }
            // The halo keeps to the pour: all along the arc it drew a glowing line through the air.
            int whole = Mathf.Min(last, Mathf.CeilToInt(Segments * Mathf.Pow(CoreSeconds * 1.5f / LavaJetRules.FlightSeconds, 1.0f / LavaJetRules.Bunch)));
            _glowDebt += GlowPerSecond * deltaTime;
            while (_glowDebt >= 1.0f)
            {
                _glowDebt -= 1.0f;
                Sample(Random.Range(0.0f, 1.0f), whole, out Vector3 at, out Vector3 flow);
                _glow.Emit(new ParticleSystem.EmitParams { position = at, velocity = flow * 0.9f }, 1);
            }
            _emberDebt += EmbersPerSecond * deltaTime;
            while (_emberDebt >= 1.0f)
            {
                _emberDebt -= 1.0f;
                Sample(Random.Range(0.1f, 1.0f), last, out Vector3 at, out Vector3 flow);
                Vector3 velocity = flow * Random.Range(0.1f, 0.35f) + Random.insideUnitSphere * 1.2f + Vector3.up * Random.Range(0.5f, 1.5f);
                _embers.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.15f, velocity = velocity }, 1);
            }

            // The light: back off what it landed on a little (a light on a surface lights a hard ring of it), or at the stream's end in the air.
            Vector3 end = Arc[last];
            Vector3 along = Flow[last].sqrMagnitude > 1e-6f ? Flow[last].normalized : Vector3.forward;
            Vector3 lightAt = Lands ? end - along * 0.7f + Vector3.up * 0.4f : end;
            _flicker += deltaTime * 9.0f;
            _light.transform.position = _light.enabled ? Vector3.Lerp(_light.transform.position, lightAt, Mathf.Clamp01(deltaTime * 12.0f)) : lightAt;
            _light.intensity = Mathf.Lerp(LightLeast, LightMost, Mathf.PerlinNoise(_flicker, 0.0f));
            _light.enabled = true;
        }

        /// <summary>
        /// Where the arc lands: blobs thrown out low off the surface, embers up, dark smoke rolling off it; and on the world (not on a body,
        /// nor a thing that moves, which a pool would hang in the air behind) a pool left to cool.
        /// </summary>
        protected override void Splash(Vector3 normal, float deltaTime)
        {
            _splashIn -= deltaTime;
            if (_splashIn <= 0.0f)
            {
                _splashIn = SplashSeconds;
                Vector3 bounce = Vector3.Reflect(Flow[Segments].normalized, normal);
                for (int i = 0; i < SplashBlobs; i++)
                {
                    Vector3 velocity = (bounce * 0.5f + normal * 0.35f + Random.insideUnitSphere * 0.7f).normalized * Random.Range(2.0f, 4.5f);
                    _splash.Emit(new ParticleSystem.EmitParams { position = Landing + normal * 0.06f, velocity = velocity }, 1);
                }
                for (int i = 0; i < SplashEmbers; i++)
                {
                    Vector3 velocity = (normal + Random.insideUnitSphere * 0.8f).normalized * Random.Range(1.5f, 4.0f) + Vector3.up;
                    _embers.Emit(new ParticleSystem.EmitParams { position = Landing + normal * 0.1f, velocity = velocity }, 1);
                }
                Vector3 drift = (normal * 0.6f + Vector3.up * 0.6f + Random.insideUnitSphere * 0.4f) * Random.Range(0.6f, 1.4f);
                _smoke.Emit(new ParticleSystem.EmitParams { position = Landing + normal * 0.3f + Random.insideUnitSphere * 0.25f, velocity = drift }, 1);
            }

            _poolIn -= deltaTime;
            if (_poolIn <= 0.0f && OnTheWorld(LandedOn))
            {
                _poolIn = PoolSeconds;
                LayPool(normal);
            }
        }

        /// <summary>Whether <paramref name="what"/> is the world itself: nothing that can be hurt, moved or walked off with.</summary>
        private static bool OnTheWorld(Collider what)
        {
            return what != null && what.attachedRigidbody == null && !(what is CharacterController) && what.GetComponentInParent<IDamageable>() == null;
        }

        /// <summary>A pool where it lands, lying on the surface, turned any way round, and its cracks exactly over it.</summary>
        private void LayPool(Vector3 normal)
        {
            Vector3 across = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 up = Vector3.Cross(normal, across);
            Vector2 off = Random.insideUnitCircle * 0.3f;
            Vector3 at = Landing + across * off.x + up * off.y;
            Vector3 turned = (Quaternion.LookRotation(normal, up) * Quaternion.AngleAxis(Random.Range(0.0f, 360.0f), Vector3.forward)).eulerAngles;
            float width = Random.Range(PoolWidthLeast, PoolWidthMost);
            float life = Random.Range(PoolLifeLeast, PoolLifeMost);
            // Each a hair further off the surface than the last would be, so two pools one over the other do not flicker.
            float lift = 0.02f + Random.Range(0.0f, 0.012f);
            _pools.Emit(new ParticleSystem.EmitParams { position = at + normal * lift, rotation3D = turned, startSize = width, startLifetime = life }, 1);
            _veins.Emit(new ParticleSystem.EmitParams
                { position = at + normal * (lift + 0.004f), rotation3D = turned, startSize = width, startLifetime = life * VeinsLifeShare }, 1);
        }

        protected override void Stopped()
        {
            _light.enabled = false;
        }
    }
}
