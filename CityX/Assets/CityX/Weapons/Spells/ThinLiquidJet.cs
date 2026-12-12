using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A JET OF A THIN LIQUID, drawn in code (docs/STAFFS.md): what the water staff's jet (<see cref="WaterJet"/>) and the venom staff's
    /// (<see cref="VenomJet"/>) share; each is only its numbers and its colours (<see cref="Look"/>). Thrown (LiquidArc): aimed up it rises and
    /// comes down again. Three parts, rebuilt every frame from the staff's head along the crosshair:
    /// <list type="bullet">
    /// <item>THE CORE: a tube along the arc, bright at the nozzle and gone a moment on, streaks of foam scrolling down it.</item>
    /// <item>THE SPRAY: the body of it. The drops the core breaks into, each flying the rest of the arc on its own and fanning out from the
    /// others as it goes; fine spray flung off on the way; a mist of soft puffs drifting off it.</item>
    /// <item>THE IMPACT: where the arc lands, drops thrown out and up and a cloud of mist rolling up off the ground.</item>
    /// </list>
    /// Plus the hiss of it. The same on a copy of the staff on another player.
    /// </summary>
    public abstract class ThinLiquidJet : LiquidJet
    {
        /// <summary>One thin liquid: how its jet flies and breaks up, what it is coloured, what it sounds like. Its materials are made once, for it.</summary>
        protected sealed class Look
        {
            public Stream Shape;

            /// <summary>How long after leaving the nozzle the core has broken up into spray entirely, seconds.</summary>
            public float CoreSeconds;

            /// <summary>
            /// Drops a second the core breaks into, each to fly the rest of the arc on its own; how big they are, metres; how far each is
            /// off the jet's own speed (a share of it, slower or faster) and off its line (metres a second, any way); and how many may be
            /// in the air at once.
            /// </summary>
            public float DropsPerSecond, DropSizeLeast, DropSizeMost, DropSlower, DropFaster, DropSpread;

            public int DropsAtOnce;

            /// <summary>Fine spray a second flung off the arc, and mist puffs a second drifting off it.</summary>
            public float SprayPerSecond, MistPerSecond;

            /// <summary>How often the landing throws up a burst, seconds, and what one holds.</summary>
            public float SplashSeconds;

            public int SplashDrops, SplashPuffs;

            /// <summary>The core's streaks and what lies between them; the palest and the deepest a drop may be (each drop its own, between); the mist.</summary>
            public Color Foam, Body, PaleDrop, DeepDrop, Mist;

            public System.Func<AudioClip> Sound;

            public Material Core, Drop, MistMaterial;
        }

        /// <summary>How far off the arc a bit of fine spray may start, metres.</summary>
        private const float SprayScatter = 0.14f;

        private ParticleSystem _drops;
        private ParticleSystem _spray;
        private ParticleSystem _mist;
        private ParticleSystem _splash;
        private ParticleSystem _cloud;
        private float _splashIn;
        private float _dropDebt;
        private float _sprayDebt;
        private float _mistDebt;

        protected abstract Look Liquid { get; }

        protected override Stream Shape => Liquid.Shape;

        protected override Material CoreMaterial =>
            Liquid.Core != null ? Liquid.Core : (Liquid.Core = Painted(Liquid.Shape.Name + "Core", StreakTexture(Liquid), Color.white));

        protected override AudioClip Sound => Liquid.Sound();

        protected override void BuildParts()
        {
            Look look = Liquid;
            string name = look.Shape.Name;
            look.Drop = look.Drop != null ? look.Drop : SoftGlow.Make(name + "Drop", Color.white, false);
            look.MistMaterial = look.MistMaterial != null ? look.MistMaterial : SoftGlow.Make(name + "Mist", look.Mist, false);
            _drops = Particles(name + "Drops", look.Drop, look.DropSizeLeast, look.DropSizeMost, 0.5f, 1.0f, look.Shape.GravityShare, true);
            ParticleSystem.MainModule drops = _drops.main;
            drops.maxParticles = look.DropsAtOnce;
            Tinted(_drops, look);
            _spray = Particles(name + "Spray", look.Drop, 0.07f, 0.2f, 0.35f, 0.6f, 1.0f, true);
            Tinted(_spray, look);
            _mist = Particles(name + "Mist", look.MistMaterial, 0.6f, 1.2f, 0.5f, 0.9f, 0.05f, false);
            _splash = Particles(name + "Splash", look.Drop, 0.1f, 0.22f, 0.4f, 0.7f, 1.0f, true);
            Tinted(_splash, look);
            _cloud = Particles(name + "Cloud", look.MistMaterial, 1.0f, 2.0f, 0.5f, 0.9f, -0.03f, false);
        }

        /// <summary>Each drop its own colour, from the liquid's palest to its deepest: all one colour, a spray reads as paint.</summary>
        private static void Tinted(ParticleSystem particles, Look look)
        {
            ParticleSystem.MainModule main = particles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(look.DeepDrop, look.PaleDrop);
        }

        /// <summary>Foam streaking down the core: bright bands running along it, the liquid's own colour between them; repeats along its length.</summary>
        private static Texture2D StreakTexture(Look look)
        {
            const int width = 256, height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { name = look.Shape.Name + "Streaks", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float streak = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (3.0f * u + 0.6f * Mathf.Sin(2.0f * Mathf.PI * (v * 2.0f + 0.4f * u))));
                    float fine = 0.5f + 0.5f * Mathf.Sin(2.0f * Mathf.PI * (11.0f * u + 1.5f * Mathf.Sin(2.0f * Mathf.PI * v * 3.0f)));
                    float foam = Mathf.Clamp01(0.55f * streak + 0.45f * fine);
                    Color colour = Color.Lerp(look.Body, look.Foam, foam);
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
            Look look = Liquid;
            // Each drop left the staff with the jet, a little slower or faster and a little aside, and comes out of the core somewhere
            // along it; from there it falls as the jet does and lives as long as the flight to where that lands. Their little differences
            // carry them apart the further they fly: a cone that follows the arc, not a beam.
            float gravity = Physics.gravity.magnitude * look.Shape.GravityShare;
            _dropDebt += look.DropsPerSecond * deltaTime;
            while (_dropDebt >= 1.0f)
            {
                _dropDebt -= 1.0f;
                float outAt = Random.Range(0.0f, Mathf.Min(look.CoreSeconds, Flight * 0.8f));
                Vector3 left = Flow[0] * Random.Range(look.DropSlower, look.DropFaster) + Random.insideUnitSphere * look.DropSpread;
                Vector3 at = LiquidArc.At(Arc[0], left, gravity, outAt, out Vector3 flow);
                _drops.Emit(new ParticleSystem.EmitParams
                {
                    position = at, velocity = flow, startLifetime = Mathf.Max(0.1f, (Flight - outAt) * Random.Range(0.94f, 1.04f)),
                    startSize = Random.Range(look.DropSizeLeast, look.DropSizeMost),
                }, 1);
            }
            _sprayDebt += look.SprayPerSecond * deltaTime;
            while (_sprayDebt >= 1.0f)
            {
                _sprayDebt -= 1.0f;
                float s = Random.Range(0.05f, 1.0f);
                Sample(s, last, out Vector3 at, out Vector3 flow);
                Vector3 velocity = flow * Random.Range(0.65f, 1.0f) + Random.insideUnitSphere * Mathf.Lerp(0.4f, 3.0f, s);
                _spray.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * SprayScatter, velocity = velocity }, 1);
            }
            _mistDebt += look.MistPerSecond * deltaTime;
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
            Look look = Liquid;
            _splashIn -= deltaTime;
            if (_splashIn > 0.0f)
            {
                return;
            }
            _splashIn = look.SplashSeconds;
            Vector3 flow = Flow[Segments];
            Vector3 bounce = Vector3.Reflect(flow.normalized, normal);
            for (int i = 0; i < look.SplashDrops; i++)
            {
                Vector3 velocity = (bounce * 0.35f + normal * 0.6f + Random.insideUnitSphere * 0.7f).normalized * Random.Range(3.0f, 7.0f);
                _splash.Emit(new ParticleSystem.EmitParams { position = Landing + normal * 0.05f, velocity = velocity }, 1);
            }
            for (int i = 0; i < look.SplashPuffs; i++)
            {
                Vector3 velocity = (normal * 0.8f + bounce * 0.3f + Random.insideUnitSphere * 0.5f).normalized * Random.Range(1.0f, 2.5f);
                _cloud.Emit(new ParticleSystem.EmitParams { position = Landing + normal * 0.2f + Random.insideUnitSphere * 0.3f, velocity = velocity }, 1);
            }
        }
    }
}
