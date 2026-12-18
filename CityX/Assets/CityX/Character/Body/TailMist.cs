using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Soft puffs of mist coming off the end of a Phantom's tail, where it thins away (owner, 2026-12-18: "the wraith's bottom looks better":
    /// the enemy's tail has them, WraithBuilder, and they are most of why it reads as gas). They are left in the world where they came off, each
    /// growing as it thins to nothing, so a Phantom that moves trails them. In the colour the tail is painted at its end. Nothing of it is sent:
    /// every machine makes them for the tails it draws, and none for a body far down the crowd's tiers.
    /// </summary>
    public sealed class TailMist : MonoBehaviour, ICrowdDetailed
    {
        public const string Name = "TailMist";
        private const string MaterialResource = "Species/PhantomMist";

        /// <summary>How many come off it a second where it hangs, and for every metre it goes besides: left behind it they are a trail, not dots.</summary>
        public const float PerSecond = 7.0f;
        private const float PerMetre = 5.0f;
        private const int Most = 60;
        private const float PeakAlpha = 0.13f;

        /// <summary>The box they come off in, metres in the bone's frame: about as wide as the tail's tongues are spread there.</summary>
        private static readonly Vector3 Room = new Vector3(0.22f, 0.22f, 0.4f);

        /// <summary>Where in the body's paint the tail's colour is read: most of the way down its length, half way round it (CityXWisp.hlsl has the rows).</summary>
        private static readonly Vector2 PaintAt = new Vector2(0.004f + 0.992f * 0.7f, 546.0f / 1792.0f);

        /// <summary>What a Phantom's tail is painted at first (SourceArt/PhantomPerson/game_data.py), for a paint that cannot be read.</summary>
        private static readonly Color Pale = new Color(0.72f, 0.78f, 0.88f);

        [SerializeField, HideInInspector] private ParticleSystem _puffs;
        [SerializeField, HideInInspector] private Renderer _tail;
        private Texture _painted;
        private bool _far;

        public ParticleSystem Puffs => _puffs;

        /// <summary>Hangs the mist at <paramref name="at"/> on <paramref name="bone"/>, a bone of <paramref name="tail"/>, whose paint it takes its colour from.</summary>
        public static TailMist Hang(Transform bone, Vector3 at, Renderer tail)
        {
            var holder = new GameObject(Name) { layer = tail.gameObject.layer };
            holder.transform.SetParent(bone, false);
            holder.transform.localPosition = at;
            var mist = holder.AddComponent<TailMist>();
            mist._tail = tail;
            mist._puffs = Puff(holder);
            return mist;
        }

        public void ShowAt(CrowdTier tier)
        {
            _far = tier != CrowdTier.Full;
        }

        private void LateUpdate()
        {
            if (_puffs == null || _tail == null)
            {
                return;
            }
            ParticleSystem.EmissionModule emission = _puffs.emission;
            emission.enabled = !_far && _tail.enabled;
            Material worn = _tail.sharedMaterial;
            Texture painted = worn != null ? worn.mainTexture : null;
            if (painted != _painted)
            {
                _painted = painted;
                ParticleSystem.MainModule main = _puffs.main;
                main.startColor = ColourOf(painted);
            }
        }

        /// <summary>The colour of the tail's end in <paramref name="paint"/>, lightened a little, as mist is paler than what it comes off.</summary>
        public static Color ColourOf(Texture paint)
        {
            Color at = paint is Texture2D picture && picture.isReadable ? picture.GetPixelBilinear(PaintAt.x, PaintAt.y) : Pale;
            at = Color.Lerp(at, Color.white, 0.25f);
            at.a = 1.0f;
            return at;
        }

        private static ParticleSystem Puff(GameObject holder)
        {
            ParticleSystem particles = holder.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0.0f, Mathf.PI * 2.0f);
            main.startColor = Pale;
            main.gravityModifier = -0.012f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Most;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = PerSecond;
            emission.rateOverDistance = PerMetre;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = Room;

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                new[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(PeakAlpha, 0.25f), new GradientAlphaKey(0.0f, 1.0f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.Linear(0.0f, 0.7f, 1.0f, 1.6f));

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.18f;
            noise.frequency = 0.6f;

            ParticleSystemRenderer renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>(MaterialResource);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
            return particles;
        }
    }
}
