using System.Collections.Generic;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A JET OF LIQUID FROM A STAFF'S HEAD, drawn in code (docs/STAFFS.md): what the water staff's jet (<see cref="WaterJet"/>) and the lava
    /// staff's (<see cref="LavaJet"/>) share. Every frame it is pointed, the liquid's falling arc is traced from the staff's head along the
    /// crosshair and cut where it first meets the world; a tube is rebuilt along it, its texture scrolling down it (THE CORE); and the liquid
    /// itself says what peels off the arc (<see cref="Shed"/>) and what its landing throws up (<see cref="Splash"/>). Plus its sound. The same
    /// on a copy of the staff on another player.
    /// </summary>
    public abstract class LiquidJet : MonoBehaviour
    {
        public const int Segments = 18;

        public const int Sides = 8;

        /// <summary>A liquid's stream: how it flies and how its core is drawn.</summary>
        protected sealed class Stream
        {
            public string Name;

            /// <summary>How fast it leaves the nozzle, metres a second, and how far it reaches along its arc.</summary>
            public float Speed, Reach;

            /// <summary>The arc's fall, as a share of gravity.</summary>
            public float GravityShare;

            /// <summary>The core's radius at the nozzle and at the end of its reach, metres.</summary>
            public float RadiusStart, RadiusEnd;

            /// <summary>How solid the core is at the nozzle, and the share of the reach by which it has thinned to nothing (over 1: it never quite does).</summary>
            public float AlphaStart, FadeShare;

            /// <summary>The length of the core's texture along it, metres, and how fast it scrolls down it.</summary>
            public float StreakMetres, ScrollPerSecond;

            /// <summary>How far the core sways off its arc by the end of its reach, metres: a thick pour snakes, a hose's jet does not.</summary>
            public float Sway;

            public float Volume;
        }

        private static RaycastHit[] HitBuffer = new RaycastHit[16];

        private MeshRenderer _core;
        private Mesh _mesh;
        private Vector3[] _vertices;
        private Color[] _colours;
        private Vector2[] _uvs;
        private AudioSource _sound;
        private readonly List<GameObject> _parts = new List<GameObject>();

        /// <summary>The arc as it stands this frame, and the liquid's flow at each of its points.</summary>
        protected readonly Vector3[] Arc = new Vector3[Segments + 1];
        protected readonly Vector3[] Flow = new Vector3[Segments + 1];

        public bool IsRunning { get; private set; }

        /// <summary>Where the arc lands this frame, if it lands on anything within reach, and on what.</summary>
        public bool Lands { get; private set; }

        public Vector3 Landing { get; private set; }

        protected Collider LandedOn { get; private set; }

        protected abstract Stream Shape { get; }

        /// <summary>The material the core is drawn in: the mesh's own colours tint it, its texture repeats along the core.</summary>
        protected abstract Material CoreMaterial { get; }

        /// <summary>The sound of it, a loop.</summary>
        protected abstract AudioClip Sound { get; }

        /// <summary>The liquid's own parts, made once (<see cref="Particles"/>).</summary>
        protected abstract void BuildParts();

        /// <summary>What peels off the arc this frame, up to its ring <paramref name="last"/>.</summary>
        protected abstract void Shed(int last, float deltaTime);

        /// <summary>What the landing throws up this frame, off a surface facing <paramref name="normal"/>.</summary>
        protected abstract void Splash(Vector3 normal, float deltaTime);

        /// <summary>The jet has stopped: whatever of the liquid's own must stop with it.</summary>
        protected virtual void Stopped()
        {
        }

        /// <summary>A jet of <typeparamref name="T"/> on <paramref name="tip"/> (the staff's head), stopped until <see cref="Run"/>.</summary>
        protected static T MakeOn<T>(Transform tip, string name) where T : LiquidJet
        {
            var go = new GameObject(name);
            go.transform.SetParent(tip, false);
            var jet = go.AddComponent<T>();
            jet.Build();
            return jet;
        }

        private void Build()
        {
            // The core, a mesh of its own in the world (the arc is in world space, whatever the staff does).
            GameObject core = Part(Shape.Name + "Core");
            core.AddComponent<MeshFilter>().sharedMesh = _mesh = new Mesh { name = Shape.Name + "Core" };
            _mesh.MarkDynamic();
            _core = core.AddComponent<MeshRenderer>();
            _core.sharedMaterial = CoreMaterial;
            _core.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _core.receiveShadows = false;
            _core.enabled = false;
            int count = (Segments + 1) * (Sides + 1);
            _vertices = new Vector3[count];
            _colours = new Color[count];
            _uvs = new Vector2[count];
            var triangles = new int[Segments * Sides * 6];
            int t = 0;
            for (int i = 0; i < Segments; i++)
            {
                for (int j = 0; j < Sides; j++)
                {
                    int a = i * (Sides + 1) + j, b = a + 1, c = a + Sides + 1, d = c + 1;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }
            }
            _mesh.vertices = _vertices;
            _mesh.uv = _uvs;
            _mesh.colors = _colours;
            _mesh.triangles = triangles;

            BuildParts();
            if (Application.isPlaying)
            {
                _sound = gameObject.AddComponent<AudioSource>();
                _sound.clip = Sound;
                _sound.loop = true;
                _sound.volume = 0.0f;
                _sound.spatialBlend = 1.0f;
                _sound.playOnAwake = false;
            }
        }

        /// <summary>An object of the jet's in the world (not under the staff: what has left the nozzle stays where it is), gone with the jet.</summary>
        protected GameObject Part(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(null, false);
            _parts.Add(go);
            return go;
        }

        /// <summary>A see-through, unlit material painted with <paramref name="texture"/>, of <paramref name="colour"/> (the mesh's or the particles' own colours tint it).</summary>
        protected static Material Painted(string name, Texture2D texture, Color colour, bool additive = false)
        {
            Material material = CityX.Character.SoftGlow.Make(name, colour, additive);
            material.SetTexture("_BaseMap", texture);
            material.mainTexture = texture;
            return material;
        }

        /// <summary>
        /// Particles of the jet's, in the world, emitted one at a time by the jet: of a size and a life between two, falling by
        /// <paramref name="gravity"/> of gravity, fading out at the end of their lives; <paramref name="stretched"/> along the way they fly
        /// (drops), or swelling as they thin (mist).
        /// </summary>
        protected ParticleSystem Particles(string name, Material material, float leastSize, float mostSize, float leastLife, float mostLife,
            float gravity, bool stretched)
        {
            GameObject go = Part(name);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(leastLife, mostLife);
            main.startSpeed = 0.0f;
            main.startSize = new ParticleSystem.MinMaxCurve(leastSize, mostSize);
            main.startColor = Color.white;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 800;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0.0f;
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            var alpha = new Gradient();
            alpha.SetKeys(new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                new[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0.0f, 1.0f) });
            fade.color = alpha;
            if (!stretched)
            {
                // Mist swells as it thins.
                ParticleSystem.SizeOverLifetimeModule swell = particles.sizeOverLifetime;
                swell.enabled = true;
                swell.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.Linear(0.0f, 0.6f, 1.0f, 1.6f));
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            if (stretched)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.02f;
                renderer.lengthScale = 1.4f;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
            return particles;
        }

        public void Run()
        {
            if (IsRunning)
            {
                return;
            }
            IsRunning = true;
            _core.enabled = true;
            if (_sound != null)
            {
                _sound.volume = Shape.Volume;
                _sound.Play();
            }
        }

        public void Stop()
        {
            if (!IsRunning)
            {
                return;
            }
            IsRunning = false;
            _core.enabled = false;
            Lands = false;
            LandedOn = null;
            if (_sound != null)
            {
                _sound.Stop();
            }
            Stopped();
        }

        /// <summary>
        /// Points the jet from <paramref name="from"/> along <paramref name="direction"/>: the arc is traced, cut where it first meets the
        /// world (nothing of <paramref name="self"/>, no trigger), the core rebuilt along it, the liquid shed off it and its landing hit.
        /// </summary>
        public void Aim(Vector3 from, Vector3 direction, Transform self, float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }
            Stream shape = Shape;
            Vector3 velocity = direction.normalized * shape.Speed;
            float gravity = Physics.gravity.magnitude * shape.GravityShare;
            float flight = shape.Reach / shape.Speed;
            int last = Segments;
            Lands = false;
            LandedOn = null;
            Vector3 normal = Vector3.up;
            Arc[0] = from;
            Flow[0] = velocity;
            for (int i = 1; i <= Segments; i++)
            {
                float t = flight * i / Segments;
                Arc[i] = from + velocity * t + Vector3.down * (0.5f * gravity * t * t);
                Flow[i] = velocity + Vector3.down * (gravity * t);
                if (!Lands && Hits(Arc[i - 1], Arc[i], self, out Vector3 point, out Vector3 hitNormal, out Collider what))
                {
                    Lands = true;
                    Landing = point;
                    LandedOn = what;
                    normal = hitNormal;
                    Arc[i] = point;
                    last = i;
                    for (int j = i + 1; j <= Segments; j++)
                    {
                        Arc[j] = point;
                        Flow[j] = Flow[i];
                    }
                    break;
                }
            }
            BuildCore(last);
            Shed(last, deltaTime);
            if (Lands)
            {
                Splash(normal, deltaTime);
            }
        }

        /// <summary>The first thing between <paramref name="a"/> and <paramref name="b"/> that is not <paramref name="self"/>'s or a trigger.</summary>
        private static bool Hits(Vector3 a, Vector3 b, Transform self, out Vector3 point, out Vector3 normal, out Collider what)
        {
            Vector3 step = b - a;
            float length = step.magnitude;
            point = b;
            normal = Vector3.up;
            what = null;
            if (length < 1e-4f)
            {
                return false;
            }
            int count = CityX.Core.Casts.Ray(a, step / length, ref HitBuffer, length, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = HitBuffer[i];
                if (hit.collider == null || (self != null && hit.collider.transform.IsChildOf(self)) || hit.distance >= best)
                {
                    continue;
                }
                best = hit.distance;
                point = hit.point;
                normal = hit.normal;
                what = hit.collider;
            }
            return what != null;
        }

        /// <summary>The tube along the arc up to ring <paramref name="last"/>: a ring of <see cref="Sides"/> round each sample, its texture scrolling down it.</summary>
        private void BuildCore(int last)
        {
            Stream shape = Shape;
            float scroll = Time.time * shape.ScrollPerSecond;
            float wobble = Time.time * 23.0f;
            float along = 0.0f;
            Vector3 lastSide = Vector3.right;
            for (int i = 0; i <= Segments; i++)
            {
                int k = Mathf.Min(i, last);
                if (i > 0)
                {
                    along += Vector3.Distance(Arc[k], Arc[Mathf.Min(i - 1, last)]);
                }
                float s = k / (float)Segments;
                Vector3 tangent = Flow[k].sqrMagnitude > 1e-6f ? Flow[k].normalized : Vector3.forward;
                Vector3 side = Vector3.Cross(tangent, Vector3.up);
                side = side.sqrMagnitude > 1e-4f ? side.normalized : lastSide;
                lastSide = side;
                Vector3 up = Vector3.Cross(side, tangent).normalized;
                float radius = i > last ? 0.0f : Mathf.Lerp(shape.RadiusStart, shape.RadiusEnd, s) * (1.0f + 0.08f * Mathf.Sin(wobble + s * 31.0f));
                float alpha = i > last ? 0.0f : shape.AlphaStart * (1.0f - Mathf.SmoothStep(0.0f, 1.0f, s / shape.FadeShare));
                Vector3 centre = Arc[k] + (side * Mathf.Sin(wobble * 0.3f + s * 9.0f) + up * Mathf.Sin(wobble * 0.23f + s * 7.0f)) * (shape.Sway * s);
                for (int j = 0; j <= Sides; j++)
                {
                    float angle = 2.0f * Mathf.PI * j / Sides;
                    int v = i * (Sides + 1) + j;
                    _vertices[v] = centre + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
                    _uvs[v] = new Vector2(along / shape.StreakMetres - scroll, j / (float)Sides);
                    _colours[v] = new Color(1.0f, 1.0f, 1.0f, alpha);
                }
            }
            _mesh.vertices = _vertices;
            _mesh.uv = _uvs;
            _mesh.colors = _colours;
            _mesh.RecalculateBounds();
        }

        /// <summary>A point <paramref name="s"/> (0..1) along the arc as it stands, and the liquid's flow there.</summary>
        protected void Sample(float s, int last, out Vector3 at, out Vector3 flow)
        {
            float f = s * last;
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, Mathf.Max(0, last - 1));
            float u = f - i;
            at = Vector3.Lerp(Arc[i], Arc[Mathf.Min(i + 1, last)], u);
            flow = Vector3.Lerp(Flow[i], Flow[Mathf.Min(i + 1, last)], u);
        }

        private void OnDestroy()
        {
            foreach (GameObject part in _parts)
            {
                if (part != null)
                {
                    Destroy(part);
                }
            }
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }
    }
}
