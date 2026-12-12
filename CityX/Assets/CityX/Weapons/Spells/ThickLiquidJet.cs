using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A POUR OF A THICK LIQUID, drawn in code (docs/STAFFS.md): what the lava staff's pour (<see cref="LavaJet"/>) and the venom
    /// staff's (<see cref="VenomJet"/>) share; each is only its numbers and its colours (<see cref="Look"/>). Lava glows; a liquid that
    /// does not (venom: goo, not an aura) leaves the halo, the sparks, the light and the glowing cracks at none. What makes such a liquid
    /// read (the research was done for lava, "The Lava Staff"):
    /// <list type="bullet">
    /// <item>IT IS COLOURED BY ITS HEAT, and it cools: palest where it is hottest, through its colours to a dark crust
    /// (<see cref="Look.Colour"/>). The core is hot, streaked and flecked with dark crust; what lands glows, then crusts over dark with
    /// its cracks still glowing, then is gone.</item>
    /// <item>THE DARK IS WHAT MAKES THE BRIGHT: crust on the core, cooled blobs, dark pools, dark smoke.</item>
    /// <item>IT GLOWS: brighter than white, so the bloom takes it, a soft halo round the pour, and a real light where it lands.</item>
    /// <item>IT IS HEAVY AND THICK, AND THROWN: it leaves the staff as a pour that comes in gouts and holds together for its first metres
    /// only; past that it is the gobs it has broken into, each flying the arc on its own and a little apart from the rest. Few, big
    /// drops, a low splash that throws them out rather than up.</item>
    /// <item>IT SPITS AND SMOKES: sparks drifting up off the pour and the landing, dark smoke rolling off where it lands.</item>
    /// </list>
    /// The stream itself, its arc and its core's tube are every sprayed liquid's (<see cref="LiquidJet"/>).
    /// </summary>
    public abstract class ThickLiquidJet : LiquidJet
    {
        /// <summary>One thick liquid: how its pour flies and breaks up, what it leaves, what it is coloured, what it sounds like. Its materials are made once, for it.</summary>
        protected sealed class Look
        {
            public Stream Shape;

            /// <summary>How long the pour holds together after it leaves the staff, seconds.</summary>
            public float CoreSeconds;

            /// <summary>
            /// Gobs a second the pour breaks into, each to fly the rest of the arc on its own; how big they are, metres; how far each is
            /// off the pour's own speed (a share of it, slower or faster) and off its line (metres a second, any way); and how small a gob
            /// comes out of the pour (a share of its size), its whole size by <see cref="GobGrownByShare"/> of its flight.
            /// </summary>
            public float GobsPerSecond, GobSizeLeast, GobSizeMost, GobSlower, GobFaster, GobSpread, GobGrownByShare, GobSizeAtFirst;

            /// <summary>Small drops a second flung off the arc; the halo's puffs round the pour and the sparks (neither, for a liquid that does not glow).</summary>
            public float BlobsPerSecond, GlowPerSecond, EmbersPerSecond;

            /// <summary>How often the landing throws up a burst, seconds, and what one holds.</summary>
            public float SplashSeconds;

            public int SplashBlobs, SplashEmbers;

            /// <summary>
            /// How often the landing leaves a pool on the world, seconds; how wide a pool is, metres; how long it takes to cool and go,
            /// seconds; and the share of that its cracks glow on (0: its cracks do not glow).
            /// </summary>
            public float PoolSeconds, PoolWidthLeast, PoolWidthMost, PoolLifeLeast, PoolLifeMost, VeinsLifeShare;

            /// <summary>The light where it lands: how far it reaches, metres, how bright it flickers between (0: it casts none), and its colour.</summary>
            public float LightRange, LightLeast, LightMost;

            public Color LightColour;

            /// <summary>How much brighter than white it is drawn, so the bloom takes it (1: no brighter than its colours, no glow).</summary>
            public float Glow;

            /// <summary>The one ramp everything is coloured by (<see cref="Colour"/>): its dark crust, and three colours up to its hottest.</summary>
            public Color Crust, Low, Mid, Hottest;

            /// <summary>The halo round the pour, the smoke off the landing, and the tint of a pool's glowing cracks (times <see cref="Glow"/>).</summary>
            public Color Halo, Smoke, VeinTint;

            public System.Func<AudioClip> Sound;

            public Material Core, Blob, HaloMaterial, Ember, SmokeMaterial, Pool, Vein;

            /// <summary>The liquid's colour at a heat from 0 (cold crust) to 1 (its hottest).</summary>
            public Color Colour(float heat)
            {
                heat = Mathf.Clamp01(heat);
                if (heat < 0.3f)
                {
                    return Color.Lerp(Crust, Low, heat / 0.3f);
                }
                return heat < 0.6f ? Color.Lerp(Low, Mid, (heat - 0.3f) / 0.3f) : Color.Lerp(Mid, Hottest, (heat - 0.6f) / 0.4f);
            }
        }

        /// <summary>How far off the arc a small drop may start, metres.</summary>
        private const float DropScatter = 0.15f;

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

        protected abstract Look Liquid { get; }

        protected override Stream Shape => Liquid.Shape;

        protected override Material CoreMaterial =>
            Liquid.Core != null ? Liquid.Core : (Liquid.Core = Painted(Liquid.Shape.Name + "Core", MoltenTexture(Liquid), Bright(Liquid)));

        protected override AudioClip Sound => Liquid.Sound();

        /// <summary>How many pools lie cooling on the world from this pour.</summary>
        public int PoolsLying => _pools != null ? _pools.particleCount : 0;

        private static Color Bright(Look look) => new Color(look.Glow, look.Glow, look.Glow, 1.0f);

        protected override void BuildParts()
        {
            Look look = Liquid;
            string name = look.Shape.Name;
            look.Blob = look.Blob != null ? look.Blob : Painted(name + "Blob", BlobTexture(name), Bright(look));
            look.HaloMaterial = look.HaloMaterial != null ? look.HaloMaterial : SoftGlow.Make(name + "Glow", look.Halo, true);
            look.Ember = look.Ember != null ? look.Ember : SoftGlow.Make(name + "Ember", Bright(look), true);
            look.SmokeMaterial = look.SmokeMaterial != null ? look.SmokeMaterial : SoftGlow.Make(name + "Smoke", look.Smoke, false);
            look.Pool = look.Pool != null ? look.Pool : Painted(name + "Pool", PoolTexture(name, false), Bright(look));
            look.Vein = look.Vein != null
                ? look.Vein
                : Painted(name + "Veins", PoolTexture(name, true),
                    new Color(look.Glow * look.VeinTint.r, look.Glow * look.VeinTint.g, look.Glow * look.VeinTint.b, 1.0f), true);

            // Gobs keep their heat the whole way down (a lump that size has no time to crust): hottest off the staff, a shade cooler as they land.
            _gobs = Particles(name + "Gobs", look.Blob, look.GobSizeLeast, look.GobSizeMost, 0.5f, 1.0f, look.Shape.GravityShare, true);
            Thick(_gobs, Cooling(look, 1.0f, 0.9f, 0.75f, 0.6f, 0.93f));
            ParticleSystem.SizeOverLifetimeModule grow = _gobs.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1.0f,
                new AnimationCurve(new Keyframe(0.0f, look.GobSizeAtFirst), new Keyframe(look.GobGrownByShare, 1.0f), new Keyframe(1.0f, 0.9f)));

            // Blobs cool as they fly: hot off the stream, dark by the time they are gone.
            Gradient cooling = Cooling(look, 0.9f, 0.6f, 0.35f, 0.08f, 0.75f);
            _blobs = Particles(name + "Blobs", look.Blob, 0.07f, 0.2f, 0.5f, 0.9f, 1.0f, true);
            Thick(_blobs, cooling);
            _splash = Particles(name + "Splash", look.Blob, 0.06f, 0.16f, 0.5f, 0.9f, 1.0f, true);
            Thick(_splash, cooling);
            _glow = Particles(name + "Glow", look.HaloMaterial, 0.5f, 0.9f, 0.12f, 0.25f, 0.0f, false);
            _embers = Particles(name + "Embers", look.Ember, 0.03f, 0.08f, 0.6f, 1.3f, -0.12f, false);
            Coloured(_embers, Cooling(look, 1.0f, 0.8f, 0.5f, 0.3f, 0.5f));
            ParticleSystem.SizeOverLifetimeModule shrink = _embers.sizeOverLifetime;
            shrink.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.Linear(0.0f, 1.0f, 1.0f, 0.3f));
            _smoke = Particles(name + "Smoke", look.SmokeMaterial, 0.6f, 1.2f, 1.0f, 1.8f, -0.1f, false);

            // What lands: a pool that glows, crusts over dark, and its cracks that glow on over the crust.
            _pools = Lying(name + "Pools", look.Pool, Cooling(look, 0.8f, 0.3f, 0.1f, 0.0f, 0.85f), 0);
            _veins = Lying(name + "Veins", look.Vein, Cooling(look, 1.0f, 0.9f, 0.75f, 0.5f, 0.5f), -1);

            _light = Part(name + "Light").AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = look.LightColour;
            _light.range = look.LightRange;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
        }

        /// <summary>
        /// A gradient that cools: the heat's colour at the start of a life, a third and two thirds through it and at its end, whole until
        /// <paramref name="fadeFrom"/> of the life and gone by its end.
        /// </summary>
        private static Gradient Cooling(Look look, float heatStart, float heatThird, float heatTwoThirds, float heatEnd, float fadeFrom)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(look.Colour(heatStart), 0.0f), new GradientColorKey(look.Colour(heatThird), 0.33f),
                    new GradientColorKey(look.Colour(heatTwoThirds), 0.66f), new GradientColorKey(look.Colour(heatEnd), 1.0f),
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
            Look look = Liquid;
            ParticleSystem particles = Particles(name, material, look.PoolWidthLeast, look.PoolWidthMost, look.PoolLifeLeast, look.PoolLifeMost, 0.0f, false);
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
        /// The molten core: its hottest colour running along it, streaked with a cooler one, flecked with islands of dark crust; repeats along its length.
        /// </summary>
        private static Texture2D MoltenTexture(Look look)
        {
            const int width = 256, height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { name = look.Shape.Name + "Molten", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float flow = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (2.0f * u + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (v * 2.0f + u))));
                    float fine = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (5.0f * u + 1.2f * Mathf.Sin(2.0f * Mathf.PI * (v * 2.0f + 2.0f * u))));
                    float islands = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (2.0f * u + v + 0.6f * Mathf.Sin(2.0f * Mathf.PI * (v + 3.0f * u))));
                    // Hot everywhere but where the crust has formed, and the crust's edge is the coolest: it is cooling there.
                    float heat = 0.5f + 0.38f * flow + 0.1f * fine;
                    float crust = Rise(0.8f, 0.95f, islands * (0.7f + 0.3f * fine));
                    Color colour = look.Colour(Mathf.Lerp(heat, 0.0f, crust));
                    colour.a = 1.0f;
                    pixels[y * width + x] = colour;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>A blob: a round drop with a firm edge, brightest in its middle.</summary>
        private static Texture2D BlobTexture(string name)
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name + "Blob", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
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
        private static Texture2D PoolTexture(string name, bool veins)
        {
            const int size = 64, plates = 11;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = name + (veins ? "Veins" : "Pool"), hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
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
        /// round the pour; sparks drifting up off it; and the light follows its end.
        /// </summary>
        protected override void Shed(int last, float deltaTime)
        {
            Look look = Liquid;
            // Each gob left the staff with the pour, a little slower or faster and a little aside, and comes out of it somewhere along
            // its length (so the pour is seen whole at the staff, and sheds them as it goes); from there it falls as the pour does and
            // lives as long as the flight to where that lands. Past the pour's first metres the spray is these, apart from one another.
            float gravity = Physics.gravity.magnitude * look.Shape.GravityShare;
            _gobDebt += look.GobsPerSecond * deltaTime;
            while (_gobDebt >= 1.0f)
            {
                _gobDebt -= 1.0f;
                float outAt = Random.Range(0.0f, Mathf.Min(look.CoreSeconds, Flight * 0.8f));
                Vector3 left = Flow[0] * Random.Range(look.GobSlower, look.GobFaster) + Random.insideUnitSphere * look.GobSpread;
                Vector3 at = LiquidArc.At(Arc[0], left, gravity, outAt, out Vector3 flow);
                _gobs.Emit(new ParticleSystem.EmitParams
                {
                    position = at, velocity = flow, startLifetime = Mathf.Max(0.1f, (Flight - outAt) * Random.Range(0.94f, 1.04f)),
                    startSize = Random.Range(look.GobSizeLeast, look.GobSizeMost),
                }, 1);
            }
            _blobDebt += look.BlobsPerSecond * deltaTime;
            while (_blobDebt >= 1.0f)
            {
                _blobDebt -= 1.0f;
                float s = Random.Range(0.05f, 1.0f);
                Sample(s, last, out Vector3 at, out Vector3 flow);
                Vector3 velocity = flow * Random.Range(0.7f, 1.0f) + Random.insideUnitSphere * Mathf.Lerp(0.3f, 1.8f, s);
                _blobs.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * DropScatter, velocity = velocity }, 1);
            }
            // The halo keeps to the pour: all along the arc it drew a glowing line through the air.
            int whole = Mathf.Min(last, Mathf.CeilToInt(Segments * Mathf.Pow(look.CoreSeconds * 1.5f / look.Shape.FlightSeconds, 1.0f / Mathf.Max(1.0f, look.Shape.Bunch))));
            _glowDebt += look.GlowPerSecond * deltaTime;
            while (_glowDebt >= 1.0f)
            {
                _glowDebt -= 1.0f;
                Sample(Random.Range(0.0f, 1.0f), whole, out Vector3 at, out Vector3 flow);
                _glow.Emit(new ParticleSystem.EmitParams { position = at, velocity = flow * 0.9f }, 1);
            }
            _emberDebt += look.EmbersPerSecond * deltaTime;
            while (_emberDebt >= 1.0f)
            {
                _emberDebt -= 1.0f;
                Sample(Random.Range(0.1f, 1.0f), last, out Vector3 at, out Vector3 flow);
                Vector3 velocity = flow * Random.Range(0.1f, 0.35f) + Random.insideUnitSphere * 1.2f + Vector3.up * Random.Range(0.5f, 1.5f);
                _embers.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * DropScatter, velocity = velocity }, 1);
            }

            // The light: back off what it landed on a little (a light on a surface lights a hard ring of it), or at the stream's end in the air.
            Vector3 end = Arc[last];
            Vector3 along = Flow[last].sqrMagnitude > 1e-6f ? Flow[last].normalized : Vector3.forward;
            Vector3 lightAt = Lands ? end - along * 0.7f + Vector3.up * 0.4f : end;
            _flicker += deltaTime * 9.0f;
            _light.transform.position = _light.enabled ? Vector3.Lerp(_light.transform.position, lightAt, Mathf.Clamp01(deltaTime * 12.0f)) : lightAt;
            _light.intensity = Mathf.Lerp(look.LightLeast, look.LightMost, Mathf.PerlinNoise(_flicker, 0.0f));
            _light.enabled = look.LightMost > 0.0f;
        }

        /// <summary>
        /// Where the arc lands: blobs thrown out low off the surface, sparks up, dark smoke rolling off it; and on the world (not on a body,
        /// nor a thing that moves, which a pool would hang in the air behind) a pool left to cool.
        /// </summary>
        protected override void Splash(Vector3 normal, float deltaTime)
        {
            Look look = Liquid;
            _splashIn -= deltaTime;
            if (_splashIn <= 0.0f)
            {
                _splashIn = look.SplashSeconds;
                Vector3 bounce = Vector3.Reflect(Flow[Segments].normalized, normal);
                for (int i = 0; i < look.SplashBlobs; i++)
                {
                    Vector3 velocity = (bounce * 0.5f + normal * 0.35f + Random.insideUnitSphere * 0.7f).normalized * Random.Range(2.0f, 4.5f);
                    _splash.Emit(new ParticleSystem.EmitParams { position = Landing + normal * 0.06f, velocity = velocity }, 1);
                }
                for (int i = 0; i < look.SplashEmbers; i++)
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
                _poolIn = look.PoolSeconds;
                LayPool(look, normal);
            }
        }

        /// <summary>Whether <paramref name="what"/> is the world itself: nothing that can be hurt, moved or walked off with.</summary>
        private static bool OnTheWorld(Collider what)
        {
            return what != null && what.attachedRigidbody == null && !(what is CharacterController) && what.GetComponentInParent<IDamageable>() == null;
        }

        /// <summary>A pool where it lands, lying on the surface, turned any way round, and its cracks exactly over it.</summary>
        private void LayPool(Look look, Vector3 normal)
        {
            Vector3 across = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 up = Vector3.Cross(normal, across);
            Vector2 off = Random.insideUnitCircle * 0.3f;
            Vector3 at = Landing + across * off.x + up * off.y;
            Vector3 turned = (Quaternion.LookRotation(normal, up) * Quaternion.AngleAxis(Random.Range(0.0f, 360.0f), Vector3.forward)).eulerAngles;
            float width = Random.Range(look.PoolWidthLeast, look.PoolWidthMost);
            float life = Random.Range(look.PoolLifeLeast, look.PoolLifeMost);
            // Each a hair further off the surface than the last would be, so two pools one over the other do not flicker.
            float lift = 0.02f + Random.Range(0.0f, 0.012f);
            _pools.Emit(new ParticleSystem.EmitParams { position = at + normal * lift, rotation3D = turned, startSize = width, startLifetime = life }, 1);
            if (look.VeinsLifeShare > 0.0f)
            {
                _veins.Emit(new ParticleSystem.EmitParams
                    { position = at + normal * (lift + 0.004f), rotation3D = turned, startSize = width, startLifetime = life * look.VeinsLifeShare }, 1);
            }
        }

        protected override void Stopped()
        {
            _light.enabled = false;
        }
    }
}
