using CityX.Character;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.Weapons
{
    /// <summary>
    /// What a bullet does to what it hits that is not a body: dust punched back out, chips, a few sparks, a hole left in it, and a smack from
    /// there (owner, 2026-12-14: "do what you can to improve the gunplay as a whole"; until then a shot into a wall or the street showed
    /// nothing at all, so a miss told the shooter nothing about where it went). Glass has its own holes (GlassPenetration).
    ///
    /// One set of particles for every shot in the city, thrown by the handful, and the holes are a fixed number of quads used round and
    /// round: an automatic's magazine into a wall makes no objects.
    /// </summary>
    public sealed class BulletImpacts : MonoBehaviour
    {
        public const int MostHoles = 80;

        public const float HoleLifeSeconds = 25.0f;

        /// <summary>A hole shuts over its last second instead of going out.</summary>
        private const float HoleClosesSeconds = 1.0f;

        /// <summary>A bullet's hole with the chipped ring round it, across, metres (the world is 1.3x).</summary>
        public const float HoleMetres = 0.16f;

        private const float OffSurface = 0.012f;
        private const float SpreadDegrees = 50.0f;
        private const float SoundMetres = 45.0f;
        private const int Voices = 6;

        /// <summary>The dust runs from shadow to lit, so some of it shows against a dark street and some against a pale wall.</summary>
        private static readonly Color DustDark = new Color(0.46f, 0.44f, 0.41f, 0.8f), DustPale = new Color(0.93f, 0.91f, 0.87f, 0.8f);
        private static readonly Color Chip = new Color(0.36f, 0.34f, 0.32f, 1.0f);
        private static readonly Color Spark = new Color(1.0f, 0.82f, 0.42f, 1.0f);

        private static BulletImpacts _instance;

        private ParticleSystem _dust;
        private ParticleSystem _chips;
        private ParticleSystem _sparks;
        private AudioSource[] _voices;
        private int _nextVoice;
        private int _soundFrame = -1;

        private readonly Transform[] _holes = new Transform[MostHoles];
        private readonly float[] _holeAges = new float[MostHoles];
        private readonly float[] _holeSizes = new float[MostHoles];
        private int _nextHole;
        private Material _holeMaterial;

        /// <summary>How many have been shown, and where the last was (for tests).</summary>
        public static int Shown { get; private set; }

        public static Vector3 LastPoint { get; private set; }

        /// <summary>How many holes have been left in things since the game began (for tests).</summary>
        public static int HolesLeft { get; private set; }

        private static BulletImpacts Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameObject("BulletImpacts").AddComponent<BulletImpacts>();
                }
                return _instance;
            }
        }

        /// <summary>Makes all of it now (a gun being drawn), so the first shot does not pay for it.</summary>
        public static void Warm()
        {
            if (Application.isPlaying)
            {
                _ = Instance;
                _ = GlowShapes.FlatQuad;
                _ = ShotSounds.Smack;
                _ = ShotSounds.Sizzle;
                _ = ShotSounds.Pass;
            }
        }

        /// <summary>
        /// A shot along <paramref name="direction"/> landed on <paramref name="surface"/> at <paramref name="point"/>. <paramref name="laser"/>:
        /// the colour of the light that did it (the sparks are its colour, and no chips fly), or null for a bullet.
        /// </summary>
        public static void At(Vector3 point, Vector3 normal, Vector3 direction, Collider surface, Color? laser = null)
        {
            if (!Application.isPlaying || normal.sqrMagnitude < 1e-6f)
            {
                return;
            }
            Shown++;
            LastPoint = point;
            normal.Normalize();
            // Back out of the surface, leaning the way a ball would bounce: a glancing shot's dust skips on along the wall.
            Vector3 outward = (normal + Vector3.Reflect(direction.normalized, normal) * 0.5f).normalized;
            Instance.Throw(point + normal * 0.03f, outward, laser);
            Instance.Sound(point, laser.HasValue);
            if (BloodSplats.IsFirm(surface, null))
            {
                Instance.LeaveHole(point, normal);
            }
        }

        private void Awake()
        {
            _dust = Particles("Dust", SoftGlow.Make("BulletDust", Color.white, false), -0.03f);
            ParticleSystem.SizeOverLifetimeModule swell = _dust.sizeOverLifetime;
            swell.enabled = true;
            swell.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.EaseInOut(0.0f, 0.45f, 1.0f, 1.7f));
            ParticleSystem.LimitVelocityOverLifetimeModule drag = _dust.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.18f;
            drag.limit = 0.3f;
            ParticleSystem.ColorOverLifetimeModule fade = _dust.colorOverLifetime;
            fade.enabled = true;
            var thinning = new Gradient();
            thinning.SetKeys(new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                new[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(0.55f, 0.35f), new GradientAlphaKey(0.0f, 1.0f) });
            fade.color = thinning;

            _chips = Particles("Chips", SoftGlow.Make("BulletChip", Color.white, false), 1.4f);

            _sparks = Particles("Sparks", SoftGlow.Make("BulletSpark", Color.white, true), 0.7f);
            var streaks = _sparks.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = 0.035f;
            streaks.lengthScale = 1.0f;

            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = ShotSounds.WorldVoice(transform, "Voice" + i, SoundMetres);
            }

            _holeMaterial = GlowShapes.Painted("BulletMark", Color.white, false, PaintHole());
            _holeMaterial.renderQueue = (int)RenderQueue.Transparent - 10;   // under the smoke and the glass, over the stains
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private ParticleSystem Particles(string name, Material material, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0.0f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
            return particles;
        }

        private void Throw(Vector3 point, Vector3 outward, Color? laser)
        {
            var emit = new ParticleSystem.EmitParams { position = point };
            // The jet: puffs straight back out, the quick ones small, and a soft one that stays at the hole.
            int puffs = laser.HasValue ? 3 : 6;
            for (int i = 0; i < puffs; i++)
            {
                float quick = i / (float)puffs;
                emit.velocity = ImpactBurst.Scatter(outward, SpreadDegrees * 0.45f, Random.value, Random.value) * Mathf.Lerp(0.4f, 4.2f, quick);
                emit.startSize = Mathf.Lerp(0.8f, 0.3f, quick) * Random.Range(0.8f, 1.2f);
                emit.startLifetime = Random.Range(0.35f, 0.75f);
                emit.rotation = Random.Range(0.0f, 360.0f);
                emit.startColor = Color.Lerp(DustDark, DustPale, (i % 3) * 0.5f);
                _dust.Emit(emit, 1);
            }
            int chips = laser.HasValue ? 0 : 5;
            for (int i = 0; i < chips; i++)
            {
                emit.velocity = ImpactBurst.Scatter(outward, SpreadDegrees, Random.value, Random.value) * Random.Range(1.8f, 5.0f);
                emit.startSize = Random.Range(0.04f, 0.09f);
                emit.startLifetime = Random.Range(0.35f, 0.7f);
                emit.startColor = Chip;
                _chips.Emit(emit, 1);
            }
            int sparks = laser.HasValue ? 7 : 4;
            for (int i = 0; i < sparks; i++)
            {
                emit.velocity = ImpactBurst.Scatter(outward, SpreadDegrees * 1.2f, Random.value, Random.value) * Random.Range(4.0f, 10.0f);
                emit.startSize = Random.Range(0.035f, 0.07f);
                emit.startLifetime = Random.Range(0.08f, 0.22f);
                emit.startColor = laser ?? Spark;
                _sparks.Emit(emit, 1);
            }
            // The strike itself, for three frames: what the eye goes to from across the street.
            emit.velocity = outward * 0.1f;
            emit.startSize = laser.HasValue ? 0.7f : 0.5f;
            emit.startLifetime = 0.05f;
            _sparks.Emit(emit, 1);
        }

        private void Sound(Vector3 point, bool laser)
        {
            if (_soundFrame == Time.frameCount)
            {
                return;   // a shotgun's pellets land as one
            }
            _soundFrame = Time.frameCount;
            AudioSource voice = _voices[_nextVoice++ % Voices];
            voice.transform.position = point;
            voice.pitch = Random.Range(0.88f, 1.14f);
            voice.PlayOneShot(laser ? ShotSounds.Sizzle : ShotSounds.Smack, 0.55f);
        }

        private void LeaveHole(Vector3 point, Vector3 normal)
        {
            int at = _nextHole++ % MostHoles;
            if (_holes[at] == null)
            {
                var go = new GameObject("BulletMark");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = GlowShapes.FlatQuad;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _holeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                _holes[at] = go.transform;
            }
            HolesLeft++;
            _holeAges[at] = 0.0f;
            _holeSizes[at] = HoleMetres * Random.Range(0.8f, 1.2f);
            _holes[at].SetPositionAndRotation(point + normal * OffSurface,
                Quaternion.AngleAxis(Random.Range(0.0f, 360.0f), normal) * Quaternion.FromToRotation(Vector3.up, normal));
            _holes[at].localScale = Vector3.one * _holeSizes[at];
            _holes[at].gameObject.SetActive(true);
        }

        private void Update()
        {
            for (int i = 0; i < MostHoles && _holes[i] != null; i++)
            {
                if (!_holes[i].gameObject.activeSelf)
                {
                    continue;
                }
                _holeAges[i] += Time.deltaTime;
                float left = HoleLifeSeconds - _holeAges[i];
                if (left <= 0.0f)
                {
                    _holes[i].gameObject.SetActive(false);
                }
                else if (left < HoleClosesSeconds)
                {
                    _holes[i].localScale = Vector3.one * (_holeSizes[i] * left / HoleClosesSeconds);
                }
            }
        }

        /// <summary>A hole's picture: near black in the middle with a ragged edge, a paler chipped ring round it, and a faint smudge past that.</summary>
        private static Texture2D PaintHole()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "BulletMark", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size * 2.0f - 1.0f, py = (y + 0.5f) / size * 2.0f - 1.0f;
                    float r = Mathf.Sqrt(px * px + py * py), round = Mathf.Atan2(py, px);
                    float ragged = 0.04f * Mathf.Sin(round * 3.0f + 1.0f) + 0.035f * Mathf.Sin(round * 7.0f + 2.0f) + 0.03f * Mathf.Sin(round * 11.0f);
                    float hole = Mathf.Clamp01((0.3f + ragged * 0.6f - r) * 14.0f);
                    float ring = Mathf.Clamp01((0.58f + ragged * 1.6f - r) * 12.0f);
                    float smudge = Mathf.Clamp01(1.0f - r) * 0.35f;
                    Color colour = Color.Lerp(new Color(0.12f, 0.115f, 0.11f), new Color(0.5f, 0.49f, 0.47f), ring);
                    colour = Color.Lerp(colour, new Color(0.03f, 0.03f, 0.03f), hole);
                    colour.a = Mathf.Max(smudge, ring * 0.75f, hole);
                    pixels[y * size + x] = colour;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
