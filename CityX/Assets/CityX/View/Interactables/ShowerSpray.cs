using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A SHOWER'S WATER (owner, 2026-12-10: "both with running water you can press e to turn on"): on a piece of furniture with a rose
    /// (ShowerFittings), drops falling from the rose in a widening cone to the floor under it, drops thrown up where they land, and the
    /// hiss of it. Nothing is made until the water first runs. A shower of the city follows World.RunningWater by its <see cref="Tap"/>,
    /// so everybody in a session sees it run; one with no tap of the city's (the tutorial house's) is run by whoever holds it.
    /// </summary>
    public sealed class ShowerSpray : MonoBehaviour
    {
        /// <summary>Drops leaving the rose and drops thrown up off the floor, a second.</summary>
        public const float DropsASecond = 420.0f, SplashesASecond = 110.0f;

        /// <summary>How fast the water leaves the rose, metres a second.</summary>
        public const float LeavesAt = 4.5f;

        /// <summary>The rose's face is this wide, metres (FurnitureKit.Rose draws it).</summary>
        private const float RoseRadius = 0.14f;

        private const float HeardWithinMetres = 14.0f, Loudness = 0.35f;

        private static readonly Color Water = new Color(0.86f, 0.93f, 1.0f, 0.8f);

        /// <summary>What the drops are drawn with; the scene's splash material when none is given (a capture, a test).</summary>
        public static Material DropMaterial
        {
            get => _dropMaterial != null ? _dropMaterial : WaterSplashes.Current != null ? WaterSplashes.Current.DropMaterial : null;
            set => _dropMaterial = value;
        }

        private static Material _dropMaterial;
        private static AudioClip _hiss;

        /// <summary>The fitting, in the piece's own frame.</summary>
        public ShowerFitting Fitting;

        /// <summary>Which shower of the city this is; none for one that is not the city's.</summary>
        public TapKey? Tap;

        public bool Running { get; private set; }

        private ParticleSystem _fall, _splash;
        private AudioSource _sound;

        /// <summary>Gives <paramref name="piece"/> its water, running already if the city's tap is on.</summary>
        public static ShowerSpray On(GameObject piece, ShowerFitting fitting, TapKey? tap)
        {
            var spray = piece.AddComponent<ShowerSpray>();
            spray.Fitting = fitting;
            spray.Tap = tap;
            if (tap.HasValue)
            {
                spray.Run(RunningWater.IsOn(tap.Value));
            }
            return spray;
        }

        private void OnEnable()
        {
            RunningWater.Changed += OnTurned;
        }

        private void OnDisable()
        {
            RunningWater.Changed -= OnTurned;
        }

        private void OnTurned(TapKey key, bool on)
        {
            if (Tap.HasValue && Tap.Value.Equals(key))
            {
                Run(on);
            }
        }

        public void Run(bool on)
        {
            if (Running == on)
            {
                return;
            }
            Running = on;
            if (on)
            {
                if (_fall == null)
                {
                    Build();
                }
                _fall.Play();
                _splash.Play();
                _sound.Play();
            }
            else if (_fall != null)
            {
                _fall.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                _splash.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                _sound.Stop();
            }
        }

        private void Build()
        {
            float drop = Mathf.Max(0.2f, Fitting.Rose.y - Fitting.Floor);
            // How long a drop takes from the rose to the floor, leaving at LeavesAt and falling as things fall.
            float gravity = Mathf.Abs(Physics.gravity.y);
            float seconds = (-LeavesAt + Mathf.Sqrt(LeavesAt * LeavesAt + 2.0f * gravity * drop)) / gravity;

            _fall = Drops("ShowerWater", Fitting.Rose, DropsASecond, seconds);
            ParticleSystem.MainModule fall = _fall.main;
            fall.startSpeed = LeavesAt;
            fall.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.06f);
            ParticleSystem.ShapeModule rose = _fall.shape;
            rose.enabled = true;
            rose.shapeType = ParticleSystemShapeType.Cone;
            rose.radius = RoseRadius;
            // The cone that is the rose's width at the rose and the fitting's spread at the floor (the drops speed up on the way: a little wider).
            rose.angle = Mathf.Atan2(Mathf.Max(0.0f, Fitting.Spread - RoseRadius), drop * 0.8f) * Mathf.Rad2Deg;
            _fall.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            var streaks = _fall.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = 0.035f;
            streaks.lengthScale = 2.0f;

            _splash = Drops("ShowerSplash", new Vector3(Fitting.Rose.x, Fitting.Floor + 0.02f, Fitting.Rose.z), SplashesASecond, 0.32f);
            ParticleSystem.MainModule splash = _splash.main;
            splash.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
            splash.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            ParticleSystem.ShapeModule floor = _splash.shape;
            floor.enabled = true;
            floor.shapeType = ParticleSystemShapeType.Hemisphere;
            floor.radius = Fitting.Spread;
            floor.radiusThickness = 1.0f;
            _splash.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);

            _sound = gameObject.AddComponent<AudioSource>();
            _sound.clip = _hiss != null ? _hiss : (_hiss = Hiss());
            _sound.loop = true;
            _sound.playOnAwake = false;
            _sound.volume = Loudness;
            _sound.spatialBlend = 1.0f;
            _sound.rolloffMode = AudioRolloffMode.Linear;
            _sound.minDistance = 1.5f;
            _sound.maxDistance = HeardWithinMetres;
        }

        private ParticleSystem Drops(string name, Vector3 at, float aSecond, float lifetime)
        {
            var host = new GameObject(name);
            host.transform.SetParent(transform, false);
            host.transform.localPosition = at;
            var drops = host.AddComponent<ParticleSystem>();
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = drops.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = Mathf.CeilToInt(aSecond * lifetime * 1.3f) + 8;
            main.startLifetime = lifetime;
            main.startColor = Water;
            main.gravityModifier = 1.0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = drops.emission;
            emission.rateOverTime = aSecond;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = DropMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return drops;
        }

        /// <summary>Two seconds of water on tiles, made in code: noise with its low end taken off and a slow unevenness, the same at both ends so it loops.</summary>
        private static AudioClip Hiss()
        {
            const int rate = 22050, seconds = 2;
            var samples = new float[rate * seconds];
            var random = new System.Random(31);
            float low = 0.0f, patter = 0.0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float noise = (float)random.NextDouble() * 2.0f - 1.0f;
                low += (noise - low) * 0.18f;
                patter += (((float)random.NextDouble() * 2.0f - 1.0f) - patter) * 0.004f;
                // Whole turns of the swell in the clip's length: its end meets its start.
                float swell = 0.85f + 0.15f * Mathf.Sin(i * 2.0f * Mathf.PI * 3.0f / samples.Length);
                samples[i] = ((noise - low) * 0.55f + patter * 2.5f) * swell * 0.5f;
            }
            AudioClip clip = AudioClip.Create("ShowerHiss", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
