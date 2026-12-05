using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE LAMPS OF THE MONORAIL'S STATIONS NEAR THE VIEWER (docs/LAYERED_CITY_PLAN.md): under each platform's canopy one long glowing strip
    /// and a row of lamps shining down, lit from dusk to dawn like the lamp over a building's door. The trains just run and so do their
    /// stations: no power is needed. The lamps are wide and close together, so a platform is lit as an area, not in pools.
    /// On the city's streamer, which makes it as it wakes.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class MonorailStationLamps : MonoBehaviour
    {
        /// <summary>A station has its lamps when its middle comes this near the viewer, metres, and loses them beyond the second.</summary>
        public const float ShowWithin = 200.0f, DropBeyond = 260.0f;

        /// <summary>A lamp every so far along a platform, this far under its canopy.</summary>
        public const float LampSpacing = 14.0f, UnderCanopy = 0.3f;

        /// <summary>How bright a platform's floor is under a lamp (RoomLighting.FloorLight's units), and how bright the strip itself looks.</summary>
        private const float FloorLight = 0.5f, GlowBrightness = 2.0f;

        private const float LookSeconds = 0.5f;

        /// <summary>A tube's cool white, against the warm lamps of the doorways below.</summary>
        private static readonly Color Colour = new Color(0.90f, 0.96f, 1.0f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private sealed class Lit
        {
            public GameObject Root;
            public readonly List<Light> Lamps = new List<Light>();

            /// <summary>A hall's (StationShape.Hall): under a roof and between walls, lit by day too.</summary>
            public bool Always;
        }

        private CityStreamer _city;
        private readonly Dictionary<int, Lit> _stations = new Dictionary<int, Lit>();
        private readonly List<int> _gone = new List<int>();
        private Transform _root;
        private float _lookAt;

        /// <summary>Whether the stations' lamps are lit now.</summary>
        public bool IsLit { get; private set; }

        public static MonorailStationLamps Of(CityStreamer city)
        {
            return city.TryGetComponent(out MonorailStationLamps lamps) ? lamps : city.gameObject.AddComponent<MonorailStationLamps>();
        }

        /// <summary>The lamps of a station that has them now, or null (for tests).</summary>
        public IReadOnlyList<Light> LampsOf(int station) => _stations.TryGetValue(station, out Lit lit) ? lit.Lamps : null;

        private void Awake()
        {
            _city = GetComponent<CityStreamer>();
        }

        private void Update()
        {
            if (Time.unscaledTime < _lookAt)
            {
                return;
            }
            _lookAt = Time.unscaledTime + LookSeconds;
            Transform viewer = _city.Viewer != null ? _city.Viewer : (Camera.main != null ? Camera.main.transform : null);
            if (viewer != null && _city.World != null)
            {
                Look(viewer.position, DayNightCycle.Daylight);
            }
        }

        /// <summary>
        /// Gives the stations near <paramref name="viewer"/> their lamps, takes them from those left behind, and lights them or not by how
        /// much daylight there is (0 night .. 1 day). Public so a test can say where and when.
        /// </summary>
        public void Look(Vector3 viewer, float daylight)
        {
            if (_city == null)
            {
                _city = GetComponent<CityStreamer>();
            }
            PlanWorld plan = _city.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            _gone.Clear();
            foreach (int id in _stations.Keys)
            {
                _gone.Add(id);
            }
            foreach (MonorailStation station in monorail.Stations)
            {
                float away = Vector3.Distance(viewer, new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y));
                bool has = _stations.ContainsKey(station.Id);
                if (away > (has ? DropBeyond : ShowWithin))
                {
                    continue;
                }
                if (!has)
                {
                    _stations[station.Id] = Make(monorail.ShapeOf(plan, station.Id));
                }
                _gone.Remove(station.Id);
            }
            foreach (int id in _gone)
            {
                Destroy(_stations[id].Root);
                _stations.Remove(id);
            }
            IsLit = EntranceLighting.IsLitAt(daylight);
            foreach (Lit lit in _stations.Values)
            {
                if (lit.Root.activeSelf != (IsLit || lit.Always))
                {
                    lit.Root.SetActive(IsLit || lit.Always);
                }
            }
        }

        private Lit Make(StationShape shape)
        {
            if (_root == null)
            {
                _root = new GameObject("Monorail station lamps").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            }
            MonorailStation station = shape.Station;
            var lit = new Lit { Root = new GameObject($"Lamps of station {station.Id}"), Always = shape.Hall };
            lit.Root.transform.SetParent(_root, false);
            var along = new Vector3((float)station.Along.X, 0.0f, (float)station.Along.Y);
            lit.Root.transform.SetPositionAndRotation(new Vector3((float)station.P.X, (float)shape.PlatformTop, (float)station.P.Y), Quaternion.LookRotation(along, Vector3.up));

            // In the station's own frame: +z along the line, +x to its right, y up from the platforms' floor.
            float half = (float)StationShape.HalfLength, drop = (float)(shape.Hall ? StationShape.HallHeight : StationShape.CanopyHeight) - UnderCanopy;
            for (int side = -1; side <= 1; side += 2)
            {
                float out_ = side * (float)(shape.Edge + shape.Width * 0.5);
                if (_city.RoomGlowMaterial != null)
                {
                    GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(strip.GetComponent<Collider>());
                    strip.name = "Light strip";
                    strip.transform.SetParent(lit.Root.transform, false);
                    strip.transform.localPosition = new Vector3(out_, drop + 0.06f, 0.0f);
                    strip.transform.localScale = new Vector3(0.22f, 0.05f, 2.0f * half - 3.0f);
                    var glow = strip.GetComponent<Renderer>();
                    glow.sharedMaterial = _city.RoomGlowMaterial;
                    glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var block = new MaterialPropertyBlock();
                    block.SetColor(BaseColorId, Colour * GlowBrightness);
                    glow.SetPropertyBlock(block);
                }
                int lamps = Mathf.Max(1, Mathf.RoundToInt(2.0f * half / LampSpacing));
                for (int k = 0; k < lamps; k++)
                {
                    var lamp = new GameObject("Lamp").AddComponent<Light>();
                    lamp.transform.SetParent(lit.Root.transform, false);
                    lamp.transform.localPosition = new Vector3(out_, drop, -half + (k + 0.5f) * 2.0f * half / lamps);
                    lamp.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                    lamp.type = LightType.Spot;
                    lamp.color = Colour;
                    lamp.intensity = FloorLight * drop * drop;
                    lamp.range = drop * 2.6f;
                    lamp.spotAngle = EntranceLighting.OuterAngle;
                    lamp.innerSpotAngle = EntranceLighting.InnerAngle;
                    lamp.shadows = LightShadows.None;
                    CityLightLayers.MarkOutside(lamp);
                    lit.Lamps.Add(lamp);
                }
            }
            return lit;
        }

        private void OnDestroy()
        {
            foreach (Lit lit in _stations.Values)
            {
                if (lit.Root != null) Destroy(lit.Root);
            }
            _stations.Clear();
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
