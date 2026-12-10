using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A lamp in the sewers that still burns: where its lens is, which way it faces out from what it hangs on (a unit), its colour, and
    /// whether it is one of the failing ones that flicker.
    /// </summary>
    public readonly struct SewerLampSite
    {
        public readonly Vector3 At;
        public readonly Vector3 Out;
        public readonly Color Colour;
        public readonly bool Flickers;

        public SewerLampSite(Vector3 at, Vector3 @out, Color colour, bool flickers)
        {
            At = at;
            Out = @out;
            Colour = colour;
            Flickers = flickers;
        }
    }

    /// <summary>Where the sewers' burning lamps hang, chunk by chunk, as the chunks that build them say (CitySurfaceBuilder.SewerFittings.cs).</summary>
    public static class SewerLampSites
    {
        private static readonly SitesByChunk<SewerLampSite> Sites = new SitesByChunk<SewerLampSite>(site => site.At);

        public static void Report(int chunkX, int chunkY, List<SewerLampSite> lamps) => Sites.Report(chunkX, chunkY, lamps);

        public static void Near(Vector3 eye, float reach, List<SewerLampSite> into) => Sites.Near(eye, reach, into);

        public static void Clear() => Sites.Clear();
    }

    /// <summary>
    /// THE SEWERS' LAMPS (docs/SEWERS.md "What is in a tunnel"; owner, 2026-12-09, with the reference pictures: "make it look more like these
    /// images"). Down there light is the landmark: a row of lamps seen far down a tunnel says somebody keeps that stretch. So every burning
    /// lamp near the eye is DRAWN, a bright lens and a soft glow round it (one small mesh of quads turned to the eye, made again each
    /// frame); and the nearest few cast REAL light, lent to them as StreetLampDirector lends the street lights theirs, fading out toward
    /// the edge of their reach so that one changing hands is never seen. The light is marked for the sewers (CityLightLayers.MarkSewer):
    /// it casts no shadows, and the street is a few metres over it.
    /// </summary>
    public sealed class SewerLampDirector : MonoBehaviour
    {
        /// <summary>How many lamps cast real light at once: the nearest ones.</summary>
        public const int MaxLights = 8;

        /// <summary>A lamp this far from the eye casts none, and one nearer than <see cref="FullWithinMetres"/> casts all of its light, metres.</summary>
        public const float ReachMetres = 52.0f;
        public const float FullWithinMetres = 36.0f;

        /// <summary>A lamp's lens and glow are drawn out to here, fading over the last <see cref="GlowFadeMetres"/>.</summary>
        public const float GlowReachMetres = 150.0f;
        public const float GlowFadeMetres = 30.0f;

        /// <summary>How often the lights are stood again, seconds.</summary>
        public const float Interval = 0.25f;

        /// <summary>
        /// The light: a bare bulb's, to every side. It stands this far out from its lamp: at the lens itself it burned a white streak down
        /// the wall the lamp hangs on.
        /// </summary>
        public const float LightRange = 20.0f, Brightness = 34.0f, LightStandsOut = 0.7f;

        /// <summary>Half the lens's size and half the glow's, metres; how strong each is; and how far toward the eye the glow is drawn from its lamp, so the wall behind does not cut it in half.</summary>
        public const float LensHalf = 0.16f, GlowHalf = 1.25f, LensStrength = 1.0f, GlowStrength = 0.2f, GlowTowardEye = 0.55f;

        /// <summary>A failing lamp's light: how fast it wavers, and how low it dips.</summary>
        public const float FlickerSpeed = 11.0f, FlickerLow = 0.25f;

        private static SewerLampDirector _instance;
        private static readonly List<SewerLampSite> Near = new List<SewerLampSite>();
        private static readonly List<SewerLampSite> Seen = new List<SewerLampSite>();
        private static Vector3 _eye;
        private static readonly System.Comparison<SewerLampSite> NearestFirst = (a, b) => (a.At - _eye).sqrMagnitude.CompareTo((b.At - _eye).sqrMagnitude);

        private readonly List<Light> _lights = new List<Light>();
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();
        private Mesh _glows;
        private float _wait;

        /// <summary>How many lamps cast real light now, and how many are drawn.</summary>
        public static int Lit { get; private set; }
        public static int Drawn { get; private set; }

        public static void Ensure()
        {
            if (_instance != null || !Application.isPlaying)
            {
                return;
            }
            var host = new GameObject("SewerLampDirector") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<SewerLampDirector>();
        }

        private void Awake()
        {
            _glows = new Mesh { name = "SewerLampGlows", hideFlags = HideFlags.HideAndDontSave };
            _glows.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _glows;
            var drawn = gameObject.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = SoftGlow.Make("SewerLampGlow", Color.white, additive: true);
            drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            drawn.receiveShadows = false;
        }

        private void OnDestroy()
        {
            if (_glows != null)
            {
                Destroy(_glows);
            }
        }

        private void LateUpdate()
        {
            Camera camera = Camera.main;
            _wait -= Time.unscaledDeltaTime;
            if (_wait <= 0.0f)
            {
                _wait = Interval;
                Stand(camera != null ? camera.transform.position : (Vector3?)null);
            }
            Waver();
            Draw(camera != null ? camera.transform : null);
        }

        /// <summary>Stands the lights and draws the glows for an eye at once. Public for tests and captures.</summary>
        public static void Direct(Transform eye)
        {
            Ensure();
            if (_instance != null)
            {
                _instance.Stand(eye != null ? eye.position : (Vector3?)null);
                _instance.Waver();
                _instance.Draw(eye);
            }
        }

        private void Stand(Vector3? eye)
        {
            Near.Clear();
            Seen.Clear();
            if (eye.HasValue)
            {
                _eye = eye.Value;
                SewerLampSites.Near(_eye, ReachMetres, Near);
                Near.Sort(NearestFirst);
                SewerLampSites.Near(_eye, GlowReachMetres, Seen);
                KeepToTheEyesLevel(Near);
                KeepToTheEyesLevel(Seen);
                if (!EyeUnderTheGround())
                {
                    Near.Clear();   // (the glows stay: one is seen down an open manhole)
                }
            }
            int count = Mathf.Min(Near.Count, MaxLights);
            while (_lights.Count < count)
            {
                _lights.Add(Make());
            }
            for (int i = 0; i < _lights.Count; i++)
            {
                Light light = _lights[i];
                if (i >= count)
                {
                    light.enabled = false;
                    continue;
                }
                SewerLampSite lamp = Near[i];
                light.transform.position = lamp.At + lamp.Out * LightStandsOut;
                light.color = lamp.Colour;
                light.enabled = true;
            }
            Lit = count;
            Drawn = Seen.Count;
        }

        /// <summary>
        /// Whether the eye is in the sewers at all (SewerPlan.DarknessAt: a tunnel, a room, the neck of a shaft, the old works). From the
        /// street no lamp is lit: their light is kept off everything over the ground (CityLightLayers), so up to eight lights burned
        /// under every street of a quarter with power for nothing, each still sorted and looked at for every surface near it.
        /// </summary>
        private bool EyeUnderTheGround()
        {
            CityWorld world = CurrentWorld.Instance;
            return world == null || SewerPlan.For(world.Plan).DarknessAt(_eye.x, _eye.y, _eye.z) > 0.0;
        }

        /// <summary>
        /// Only the lamps of the level the eye is on, the drains or the old works under them (SewerPlan.Deep.cs): a hall lies straight
        /// under tunnels of the drains, a light has no shadow to keep it out of the rock between, and a glow is drawn over whatever is
        /// in front of it, so the lamps overhead lit a hall's ceiling and shone on it as discs (rendered, 2026-12-09).
        /// </summary>
        private void KeepToTheEyesLevel(List<SewerLampSite> lamps)
        {
            CityWorld world = CurrentWorld.Instance;
            if (world == null || lamps.Count == 0)
            {
                return;
            }
            SewerPlan sewers = SewerPlan.For(world.Plan);
            bool deep = sewers.InTheOldWorksAt(_eye.x, _eye.y, _eye.z);
            for (int i = lamps.Count - 1; i >= 0; i--)
            {
                Vector3 at = lamps[i].At;
                if (sewers.InTheOldWorksAt(at.x, at.y, at.z) != deep)
                {
                    lamps.RemoveAt(i);
                }
            }
        }

        /// <summary>How bright a lamp is this moment: steady, or wavering if it is failing.</summary>
        private static float Burning(in SewerLampSite lamp)
        {
            if (!lamp.Flickers)
            {
                return 1.0f;
            }
            float wave = Mathf.PerlinNoise(Time.time * FlickerSpeed, lamp.At.x * 0.37f + lamp.At.z * 0.61f);
            return wave < 0.42f ? FlickerLow : 1.0f;
        }

        private void Waver()
        {
            for (int i = 0; i < Lit && i < _lights.Count; i++)
            {
                SewerLampSite lamp = Near[i];
                _lights[i].intensity = Brightness * Burning(lamp) * Mathf.InverseLerp(ReachMetres, FullWithinMetres, Vector3.Distance(lamp.At, _eye));
            }
        }

        /// <summary>Every burning lamp near the eye as two quads turned to it: the lens, and the glow round it.</summary>
        private void Draw(Transform eye)
        {
            _vertices.Clear();
            _colours.Clear();
            _uvs.Clear();
            _triangles.Clear();
            if (eye != null)
            {
                Vector3 right = eye.right, up = eye.up, from = eye.position;
                foreach (SewerLampSite lamp in Seen)
                {
                    float distance = Vector3.Distance(lamp.At, from);
                    float fade = Mathf.InverseLerp(GlowReachMetres, GlowReachMetres - GlowFadeMetres, distance) * Burning(lamp);
                    if (fade <= 0.0f)
                    {
                        continue;
                    }
                    Vector3 toEye = distance > 0.01f ? (from - lamp.At) / distance : Vector3.zero;
                    Quad(lamp.At + toEye * 0.06f, right, up, LensHalf, Color.Lerp(lamp.Colour, Color.white, 0.6f) * (LensStrength * fade));
                    Quad(lamp.At + toEye * Mathf.Min(GlowTowardEye, distance * 0.5f), right, up, GlowHalf, lamp.Colour * (GlowStrength * fade));
                }
            }
            _glows.Clear();
            _glows.SetVertices(_vertices);
            _glows.SetColors(_colours);
            _glows.SetUVs(0, _uvs);
            _glows.SetTriangles(_triangles, 0);
            // Drawn wherever the eye is: the quads are in the world's own coordinates, a few of them, and never worth culling.
            _glows.bounds = new Bounds(eye != null ? eye.position : Vector3.zero, Vector3.one * (GlowReachMetres * 2.0f));
        }

        private void Quad(Vector3 centre, Vector3 right, Vector3 up, float half, Color colour)
        {
            int start = _vertices.Count;
            colour.a = 1.0f;
            _vertices.Add(centre - right * half - up * half);
            _vertices.Add(centre + right * half - up * half);
            _vertices.Add(centre + right * half + up * half);
            _vertices.Add(centre - right * half + up * half);
            _uvs.Add(new Vector2(0.0f, 0.0f));
            _uvs.Add(new Vector2(1.0f, 0.0f));
            _uvs.Add(new Vector2(1.0f, 1.0f));
            _uvs.Add(new Vector2(0.0f, 1.0f));
            for (int i = 0; i < 4; i++)
            {
                _colours.Add(colour);
            }
            _triangles.Add(start);
            _triangles.Add(start + 2);
            _triangles.Add(start + 1);
            _triangles.Add(start);
            _triangles.Add(start + 3);
            _triangles.Add(start + 2);
        }

        private Light Make()
        {
            var host = new GameObject("SewerLamp") { hideFlags = HideFlags.HideAndDontSave };
            host.transform.SetParent(transform, false);
            Light light = host.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = LightRange;
            light.shadows = LightShadows.None;
            CityLightLayers.MarkSewer(light);
            light.enabled = false;
            return light;
        }
    }
}
