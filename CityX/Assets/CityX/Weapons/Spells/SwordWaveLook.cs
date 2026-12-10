using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// HOW THE SWORD'S WAVE LOOKS, drawn in code (docs/WEAPONS_SLOTS_AND_WAVE.md, "The wave's look"; owner, 2026-12-10: "work on the sword
    /// slash projectile attack make it look cooler like ichigos getsuga tenshou"): a great crescent of energy off the blade. It was a flat
    /// ribbon of white streaks standing in the plane it flew in, so from behind the one who threw it, where the camera is, it was a thin line.
    /// <list type="bullet">
    /// <item>THE BLADE: a crescent with BODY, thick through its middle and sharp at both edges and both tips, so it is a tall blade of light
    /// from behind and a crescent from the side. White (owner, 2026-12-10, of a blue one with a black heart: "make the aura of the sword wave
    /// just white though not blue and black"), brightest along its leading edge, its trailing edge torn into tongues that crawl.</item>
    /// <item>ITS BODY: a solid white crescent inside it, drawn over what is behind (light alone is lost against a bright sky).</item>
    /// <item>WHAT IT LEAVES: energy torn off its trailing edge and left behind in the air, a soft glow round it, sparks, and a light.</item>
    /// <item>THE GROUND: where its lower tip runs along the ground it leaves a glowing cut that fades, and throws up dust and sparks.</item>
    /// </list>
    /// Its flash as it leaves the blade, its burst where the world stops it and its sounds are the projectile's (SwordWaveProjectile). On the
    /// wave's tilted visual, in the frame it flies in: +Z the way it goes, the crescent standing in YZ.
    /// </summary>
    public sealed class SwordWaveLook : MonoBehaviour
    {
        /// <summary>The crescent's radius, metres, and half the angle it spans, degrees: 3.7 m from tip to tip, inside the wave's hitbox.</summary>
        public const float Radius = 1.9f;

        public const float HalfAngleDegrees = 78.0f;

        /// <summary>How deep the crescent is from its leading to its trailing edge at its middle, and how thick through, metres.</summary>
        public const float Depth = 0.95f;

        public const float Thickness = 0.4f;

        /// <summary>The solid body inside it is this much of the blade's depth and thickness.</summary>
        public const float BodyShare = 0.6f;

        /// <summary>The white-hot line along the leading edge is this much of the blade's depth and thickness.</summary>
        public const float EdgeShare = 0.16f;

        /// <summary>How far back of the wave's centre the crescent's middle leads (the hitbox's box is centred a little behind).</summary>
        public const float Lead = 0.75f;

        /// <summary>Wisps torn off the trailing edge a second, and how much of the wave's speed they keep (the rest is how fast they are left behind).</summary>
        public const float WispsPerSecond = 650.0f;

        public const float WispsKeepSpeed = 0.35f;

        public const float SparksPerSecond = 70.0f;

        public const float AuraPerSecond = 140.0f;

        /// <summary>The cut it leaves on the ground: how long it glows, seconds, and how wide, metres.</summary>
        public const float CutSeconds = 1.1f;

        public const float CutWidth = 0.45f;

        /// <summary>How far under the lower tip the ground may be and still be cut, metres.</summary>
        public const float CutReach = 0.45f;

        public const float DustPerSecond = 40.0f;

        public const float LightRange = 11.0f;

        public const float LightIntensity = 4.5f;

        /// <summary>How fast the torn edge's tongues crawl along the blade, lengths of it a second.</summary>
        public const float CrawlPerSecond = 0.9f;

        /// <summary>How much brighter than white the blade's light is drawn, so the bloom takes it, and its leading edge.</summary>
        private const float Glow = 1.3f;

        private const float EdgeGlow = 2.0f;

        /// <summary>The wave's colour: all of it, its light and what it leaves. White.</summary>
        public static readonly Color Colour = Color.white;

        /// <summary>The solid body inside the light: the same white, a little see-through.</summary>
        private static readonly Color Body = new Color(Colour.r, Colour.g, Colour.b, 0.8f);

        /// <summary>The wave's light, for its flash, its burst and what it leaves.</summary>
        public static readonly GlowPalette Palette = new GlowPalette("SwordWave", Colour, Colour);

        private const int Rings = 40;
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private static RaycastHit[] Hits = new RaycastHit[8];
        private static Mesh _blade;
        private static Mesh _body;
        private static Mesh _edge;
        private static Material _edgeMaterial;
        private static Material _bladeMaterial;
        private static Material _bodyMaterial;
        private static Material _dustMaterial;

        private MeshRenderer _bladeRenderer;
        private MaterialPropertyBlock _block;
        private ParticleSystem _wisps;
        private ParticleSystem _sparks;
        private ParticleSystem _aura;
        private ParticleSystem _dust;
        private TrailRenderer _cut;
        private Light _light;
        private Transform _world;
        private Vector3 _was;
        private bool _hasWas;
        private float _wispDebt;
        private float _sparkDebt;
        private float _auraDebt;
        private float _dustDebt;
        private float _age;

        /// <summary>Whether its lower tip is cutting the ground this frame.</summary>
        public bool CutsTheGround { get; private set; }

        /// <summary>A point of the crescent's leading edge, in the visual's frame: <paramref name="along"/> from -1 (its lower tip) to 1 (its upper).</summary>
        public static Vector3 Leading(float along)
        {
            float angle = along * HalfAngleDegrees * Mathf.Deg2Rad;
            return new Vector3(0.0f, Radius * Mathf.Sin(angle), Radius * Mathf.Cos(angle) - Radius + Lead);
        }

        /// <summary>How deep the crescent is at <paramref name="along"/> (-1..1): its whole depth at the middle, nothing at either tip.</summary>
        public static float DepthAt(float along) => Depth * (1.0f - Mathf.Pow(Mathf.Abs(along), 1.7f));

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _bladeRenderer = Layer("Blade", _blade != null ? _blade : (_blade = Crescent("SwordWaveBlade", 1.0f, 0.0f)), BladeMaterial);
            Layer("Body", _body != null ? _body : (_body = Crescent("SwordWaveBody", BodyShare, 0.35f)), BodyMaterial);
            Layer("Edge", _edge != null ? _edge : (_edge = Crescent("SwordWaveEdge", EdgeShare, 0.0f)), EdgeMaterial);

            // What it leaves stays in the world where it was left: under an object of its own, gone a moment after the wave.
            _world = new GameObject("SwordWaveLeft").transform;
            _wisps = Left("Wisps", Palette.Glow, 0.14f, 0.4f, 0.12f, 0.26f, true);
            ParticleSystem.MainModule wisps = _wisps.main;
            wisps.maxParticles = 600;
            var streaks = _wisps.GetComponent<ParticleSystemRenderer>();
            streaks.velocityScale = 0.06f;   // long streaks back along the way it went: torn off, not scattered
            streaks.lengthScale = 2.0f;
            _sparks = Left("Sparks", Palette.Hot, 0.04f, 0.1f, 0.25f, 0.55f, true);
            _dust = Left("Dust", DustMaterial, 0.5f, 1.0f, 0.6f, 1.0f, false);
            ParticleSystem.MainModule dust = _dust.main;
            dust.gravityModifier = -0.05f;

            // The glow round it rides with it.
            _aura = Particles(transform, "Aura", Palette.Glow, 0.9f, 1.5f, 0.1f, 0.16f, false);
            ParticleSystem.MainModule aura = _aura.main;
            aura.simulationSpace = ParticleSystemSimulationSpace.Local;
            aura.startColor = new Color(1.0f, 1.0f, 1.0f, 0.4f);

            var cut = new GameObject("Cut");
            cut.transform.SetParent(_world, false);
            cut.transform.rotation = Quaternion.LookRotation(Vector3.up);   // the streak lies on the ground, facing up
            _cut = ArcaneVisuals.Trail(cut, CutSeconds, CutWidth, Palette);
            _cut.alignment = LineAlignment.TransformZ;
            _cut.widthCurve = AnimationCurve.Linear(0.0f, 1.0f, 1.0f, 0.35f);
            _cut.emitting = false;

            _light = ArcaneVisuals.Light(transform, LightIntensity, LightRange, Colour);
        }

        private MeshRenderer Layer(string layerName, Mesh mesh, Material material)
        {
            var go = new GameObject(layerName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer layer = go.AddComponent<MeshRenderer>();
            layer.sharedMaterial = material;
            layer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            layer.receiveShadows = false;
            return layer;
        }

        private ParticleSystem Left(string partName, Material material, float leastSize, float mostSize, float leastLife, float mostLife, bool stretched)
        {
            return Particles(_world, partName, material, leastSize, mostSize, leastLife, mostLife, stretched);
        }

        /// <summary>Particles put out one at a time by the wave: of a size and a life between two, fading and shrinking as they go; <paramref name="stretched"/> along their flight.</summary>
        private static ParticleSystem Particles(Transform parent, string partName, Material material, float leastSize, float mostSize, float leastLife,
            float mostLife, bool stretched)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(parent, false);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(leastLife, mostLife);
            main.startSpeed = 0.0f;
            main.startSize = new ParticleSystem.MinMaxCurve(leastSize, mostSize);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0.0f;
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            var alpha = new Gradient();
            alpha.SetKeys(new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                new[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0.0f, 1.0f) });
            fade.color = alpha;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1.0f, stretched ? AnimationCurve.Linear(0.0f, 1.0f, 1.0f, 0.2f) : AnimationCurve.Linear(0.0f, 0.7f, 1.0f, 1.5f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            if (stretched)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.03f;
                renderer.lengthScale = 1.5f;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
            return particles;
        }

        private static Material BladeMaterial => _bladeMaterial != null
            ? _bladeMaterial
            : (_bladeMaterial = GlowShapes.Painted("SwordWaveBlade", new Color(Colour.r * Glow, Colour.g * Glow, Colour.b * Glow, 1.0f), true,
                GlowShapes.Paint("SwordWaveBlade", 256, TextureWrapMode.Repeat, BladeAlpha)));

        private static Material EdgeMaterial => _edgeMaterial != null
            ? _edgeMaterial
            : (_edgeMaterial = GlowShapes.Painted("SwordWaveEdge", new Color(Colour.r * EdgeGlow, Colour.g * EdgeGlow, Colour.b * EdgeGlow, 1.0f), true,
                GlowShapes.Paint("SwordWaveEdge", 8, TextureWrapMode.Clamp, (u, v) => 1.0f)));

        private static Material BodyMaterial => _bodyMaterial != null
            ? _bodyMaterial
            : (_bodyMaterial = GlowShapes.Painted("SwordWaveBody", Body, false, GlowShapes.Paint("SwordWaveBody", 8, TextureWrapMode.Clamp, (u, v) => 1.0f)));

        private static Material DustMaterial => _dustMaterial != null ? _dustMaterial : (_dustMaterial = SoftGlow.Make("SwordWaveDust", new Color(0.5f, 0.47f, 0.42f, 0.4f), false));

        /// <summary>
        /// The blade's light across it: <paramref name="u"/> along the crescent (it repeats, so it can crawl), <paramref name="v"/> from its
        /// trailing edge (0) to its leading (1). A white-hot leading edge, streaks running back from it, and a trailing edge torn into tongues.
        /// </summary>
        public static float BladeAlpha(float u, float v)
        {
            float wave = 2.0f * Mathf.PI * u;
            // The tongues: how far forward of the trailing edge the light begins, different all along it.
            float torn = 0.22f + 0.16f * Mathf.Sin(wave * 5.0f) + 0.1f * Mathf.Sin(wave * 13.0f + 1.3f) + 0.06f * Mathf.Sin(wave * 29.0f + 0.4f);
            float body = Mathf.Clamp01((v - torn) / 0.12f);
            float streaks = 0.55f + 0.45f * Mathf.Sin(wave * 17.0f + 6.0f * v + 2.0f * Mathf.Sin(wave * 3.0f));
            float rim = Mathf.Exp(-Mathf.Pow((v - 0.96f) / 0.05f, 2.0f));
            float toward = Mathf.Lerp(0.55f, 1.0f, v);   // brighter toward the leading edge
            return Mathf.Clamp01(body * toward * (0.45f + 0.55f * streaks) + rim);
        }

        /// <summary>
        /// The crescent as a solid: a ring of four points at each step along it (its leading edge, its trailing edge, and the two sides of its
        /// middle, thick there and nothing at the tips), joined into its two faces. <paramref name="share"/> of the blade's depth and thickness,
        /// set back from the blade's leading edge by <paramref name="setBack"/> of the depth it does not fill (0: it shares that edge).
        /// </summary>
        private static Mesh Crescent(string meshName, float share, float setBack)
        {
            var vertices = new Vector3[(Rings + 1) * 4];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[Rings * 24];
            for (int i = 0; i <= Rings; i++)
            {
                float along = Mathf.Lerp(-1.0f, 1.0f, i / (float)Rings);
                Vector3 leading = Leading(along);
                float depth = DepthAt(along) * share, thick = Thickness * share * (1.0f - Mathf.Pow(Mathf.Abs(along), 1.7f));
                leading.z -= DepthAt(along) * (1.0f - share) * setBack;
                Vector3 trailing = leading + Vector3.back * depth;
                Vector3 middle = leading + Vector3.back * (depth * 0.4f);
                float u = i / (float)Rings;
                vertices[i * 4] = leading;
                vertices[i * 4 + 1] = middle + Vector3.right * thick;
                vertices[i * 4 + 2] = trailing;
                vertices[i * 4 + 3] = middle + Vector3.left * thick;
                uvs[i * 4] = new Vector2(u, 1.0f);
                uvs[i * 4 + 1] = new Vector2(u, 0.6f);
                uvs[i * 4 + 2] = new Vector2(u, 0.0f);
                uvs[i * 4 + 3] = new Vector2(u, 0.6f);
            }
            int t = 0;
            for (int i = 0; i < Rings; i++)
            {
                for (int side = 0; side < 4; side++)
                {
                    int a = i * 4 + side, b = i * 4 + (side + 1) % 4, c = a + 4, d = b + 4;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }
            }
            var mesh = new Mesh { name = meshName, hideFlags = HideFlags.DontSave };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            _age += deltaTime;
            Vector3 at = transform.position;
            Vector3 velocity = _hasWas && deltaTime > 1e-5f ? (at - _was) / deltaTime : Vector3.zero;
            _was = at;
            _hasWas = true;

            // The torn edge crawls.
            _bladeRenderer.GetPropertyBlock(_block);
            _block.SetVector(BaseMapSt, new Vector4(1.0f, 1.0f, _age * CrawlPerSecond, 0.0f));
            _bladeRenderer.SetPropertyBlock(_block);
            _light.intensity = LightIntensity * (0.8f + 0.2f * Mathf.PerlinNoise(_age * 14.0f, 0.0f));

            Shed(velocity, deltaTime);
            CutTheGround(deltaTime);
        }

        /// <summary>Energy torn off the trailing edge and left behind, sparks thrown off the leading, and the glow round it.</summary>
        private void Shed(Vector3 velocity, float deltaTime)
        {
            _wispDebt += WispsPerSecond * deltaTime;
            while (_wispDebt >= 1.0f)
            {
                _wispDebt -= 1.0f;
                float along = Random.Range(-1.0f, 1.0f);
                Vector3 edge = Leading(along) + Vector3.back * (DepthAt(along) * Random.Range(0.5f, 1.0f));
                Vector3 drift = velocity * WispsKeepSpeed + transform.TransformVector(new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(-1.0f, 1.0f), 0.0f)) * 0.8f;
                _wisps.Emit(new ParticleSystem.EmitParams { position = transform.TransformPoint(edge), velocity = drift }, 1);
            }
            _sparkDebt += SparksPerSecond * deltaTime;
            while (_sparkDebt >= 1.0f)
            {
                _sparkDebt -= 1.0f;
                Vector3 edge = Leading(Random.Range(-1.0f, 1.0f));
                Vector3 thrown = velocity * Random.Range(0.3f, 0.8f) + Random.onUnitSphere * Random.Range(2.0f, 7.0f);
                _sparks.Emit(new ParticleSystem.EmitParams { position = transform.TransformPoint(edge), velocity = thrown }, 1);
            }
            _auraDebt += AuraPerSecond * deltaTime;
            while (_auraDebt >= 1.0f)
            {
                _auraDebt -= 1.0f;
                float along = Random.Range(-0.9f, 0.9f);
                _aura.Emit(new ParticleSystem.EmitParams { position = Leading(along) + Vector3.back * (DepthAt(along) * 0.4f) }, 1);
            }
        }

        /// <summary>Where its lower tip runs along the ground: a glowing cut left on it, and dust and sparks thrown up.</summary>
        private void CutTheGround(float deltaTime)
        {
            Vector3 tip = transform.TransformPoint(Leading(-0.92f));
            Vector3 from = new Vector3(tip.x, transform.position.y, tip.z);
            float reach = from.y - tip.y + CutReach;
            CutsTheGround = false;
            int count = CityX.Core.Casts.Ray(from, Vector3.down, ref Hits, reach, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            Vector3 ground = tip;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                // The ground is the world: not a body, nor a thing that moves, nor a wall it is passing.
                if (hit.collider == null || hit.distance >= nearest || hit.normal.y < 0.5f || hit.collider.attachedRigidbody != null
                    || hit.collider is CharacterController || hit.collider.GetComponentInParent<IDamageable>() != null)
                {
                    continue;
                }
                nearest = hit.distance;
                ground = hit.point;
                CutsTheGround = true;
            }
            if (!CutsTheGround)
            {
                _cut.emitting = false;
                return;
            }
            _cut.transform.position = ground + Vector3.up * 0.03f;
            _cut.emitting = true;
            _dustDebt += DustPerSecond * deltaTime;
            while (_dustDebt >= 1.0f)
            {
                _dustDebt -= 1.0f;
                Vector3 up = Vector3.up * Random.Range(0.6f, 1.8f) + Random.insideUnitSphere * 0.8f;
                _dust.Emit(new ParticleSystem.EmitParams { position = ground + Random.insideUnitSphere * 0.2f, velocity = up }, 1);
                Vector3 thrown = Vector3.up * Random.Range(2.0f, 5.0f) + Random.insideUnitSphere * 2.5f;
                _sparks.Emit(new ParticleSystem.EmitParams { position = ground, velocity = thrown }, 1);
            }
        }

        /// <summary>What it left in the air and on the ground stays a moment after it is gone, then goes too.</summary>
        private void OnDestroy()
        {
            if (_world == null)
            {
                return;
            }
            _cut.emitting = false;
            Destroy(_world.gameObject, Mathf.Max(CutSeconds, 1.0f) + 0.2f);
        }
    }
}
