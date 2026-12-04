using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>Which strokes of a seven-stroke figure are lit for each digit.</summary>
    public static class SevenStrokes
    {
        /// <summary>The strokes, as bits: top, upper right, lower right, bottom, lower left, upper left, middle.</summary>
        public const int Top = 1, UpperRight = 2, LowerRight = 4, Bottom = 8, LowerLeft = 16, UpperLeft = 32, Middle = 64;

        public const int Count = 7;

        private static readonly int[] Digits =
        {
            Top | UpperRight | LowerRight | Bottom | LowerLeft | UpperLeft,
            UpperRight | LowerRight,
            Top | UpperRight | Middle | LowerLeft | Bottom,
            Top | UpperRight | Middle | LowerRight | Bottom,
            UpperLeft | Middle | UpperRight | LowerRight,
            Top | UpperLeft | Middle | LowerRight | Bottom,
            Top | UpperLeft | Middle | LowerLeft | LowerRight | Bottom,
            Top | UpperRight | LowerRight,
            Top | UpperRight | LowerRight | Bottom | LowerLeft | UpperLeft | Middle,
            Top | UpperRight | LowerRight | Bottom | UpperLeft | Middle,
        };

        /// <summary>The strokes lit for a digit; for anything else, the middle one (a dash).</summary>
        public static int Of(int digit) => digit >= 0 && digit <= 9 ? Digits[digit] : Middle;

        /// <summary>A wait as a sign shows it: minutes, a colon, two figures of seconds; "-:--" where no train comes; nine minutes and 59 seconds at most.</summary>
        public static string Wait(double seconds)
        {
            if (double.IsInfinity(seconds) || double.IsNaN(seconds))
            {
                return "-:--";
            }
            int whole = Mathf.Clamp((int)System.Math.Ceiling(seconds - 1e-6), 0, 599);
            return $"{whole / 60}:{whole % 60:00}";
        }
    }

    /// <summary>
    /// THE "NEXT TRAIN" SIGNS OF THE MONORAIL'S STATIONS NEAR THE VIEWER (docs/LAYERED_CITY_PLAN.md): over each platform's edge a board
    /// with the minutes and seconds until the next train of that platform's way stands there, in lit strokes, counting down by the shared
    /// clock the trains run by. On the city's streamer, which makes it as it wakes.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class MonorailStationSigns : MonoBehaviour
    {
        /// <summary>A station has its signs when its middle comes this near the viewer, metres, and loses them beyond the second.</summary>
        public const float ShowWithin = 160.0f, DropBeyond = 210.0f;

        /// <summary>The board: how high its middle hangs over the platform, how far in from the platform's edge, and its size (thick, high, long).</summary>
        public const float BoardHeight = 3.7f, BoardIn = 0.3f;

        private static readonly Vector3 BoardSize = new Vector3(0.12f, 0.8f, 2.2f);

        /// <summary>A figure: its width and height, its strokes' thickness, how far they stand out of the board, and the gap between two figures.</summary>
        private const float FigureWidth = 0.3f, FigureHeight = 0.5f, Stroke = 0.065f, Proud = 0.015f, Between = 0.16f;

        private const float LookSeconds = 0.25f, GlowBrightness = 2.4f;

        private static readonly Color Amber = new Color(1.0f, 0.62f, 0.12f);
        private static readonly Color BoardColour = new Color(0.07f, 0.075f, 0.085f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private sealed class Sign
        {
            public int Direction;
            public string Shown = "";
            public Transform Board;
            public readonly GameObject[][] Strokes = new GameObject[3][];
        }

        private sealed class Signs
        {
            public GameObject Root;
            public int Stop;
            public readonly Sign[] Sides = new Sign[2];
        }

        private CityStreamer _city;
        private readonly Dictionary<int, Signs> _stations = new Dictionary<int, Signs>();
        private readonly List<int> _gone = new List<int>();
        private Transform _root;
        private float _lookAt;

        public static MonorailStationSigns Of(CityStreamer city)
        {
            return city.TryGetComponent(out MonorailStationSigns signs) ? signs : city.gameObject.AddComponent<MonorailStationSigns>();
        }

        /// <summary>What the sign of a station's platform shows now (side 0: the platform left of the way the line runs; 1: the right), or null.</summary>
        public string ShownAt(int station, int side) => _stations.TryGetValue(station, out Signs signs) ? signs.Sides[side].Shown : null;

        /// <summary>How many strokes of that sign are lit now, or -1 (for tests).</summary>
        public int LitStrokesAt(int station, int side)
        {
            if (!_stations.TryGetValue(station, out Signs signs))
            {
                return -1;
            }
            int lit = 0;
            foreach (GameObject[] figure in signs.Sides[side].Strokes)
            {
                foreach (GameObject stroke in figure)
                {
                    lit += stroke.activeSelf ? 1 : 0;
                }
            }
            return lit;
        }

        /// <summary>Where that sign's board hangs, in the world, or null (for tests).</summary>
        public Vector3? BoardAt(int station, int side)
        {
            return _stations.TryGetValue(station, out Signs signs) ? signs.Sides[side].Board.position : (Vector3?)null;
        }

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
                Look(viewer.position, SignalClock.Seconds);
            }
        }

        /// <summary>
        /// Gives the stations near <paramref name="viewer"/> their signs, takes them from those left behind, and sets each to the wait
        /// at <paramref name="clock"/>. Public so a test can say where and when.
        /// </summary>
        public void Look(Vector3 viewer, double clock)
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
                bool has = _stations.TryGetValue(station.Id, out Signs signs);
                if (away > (has ? DropBeyond : ShowWithin))
                {
                    continue;
                }
                if (!has)
                {
                    _stations[station.Id] = signs = Make(monorail, monorail.ShapeOf(plan, station.Id));
                }
                _gone.Remove(station.Id);
                MonorailTimetable timetable = MonorailTimetable.For(monorail, station.Line);
                foreach (Sign sign in signs.Sides)
                {
                    Show(sign, SevenStrokes.Wait(timetable.NextTrain(signs.Stop, sign.Direction, clock)));
                }
            }
            foreach (int id in _gone)
            {
                Destroy(_stations[id].Root);
                _stations.Remove(id);
            }
        }

        private static void Show(Sign sign, string wait)
        {
            if (wait == sign.Shown)
            {
                return;
            }
            sign.Shown = wait;
            // Minutes, [colon], tens of seconds, seconds.
            for (int figure = 0; figure < 3; figure++)
            {
                char c = wait[figure == 0 ? 0 : figure + 1];
                int lit = SevenStrokes.Of(c >= '0' && c <= '9' ? c - '0' : -1);
                for (int stroke = 0; stroke < SevenStrokes.Count; stroke++)
                {
                    bool on = (lit & (1 << stroke)) != 0;
                    if (sign.Strokes[figure][stroke].activeSelf != on)
                    {
                        sign.Strokes[figure][stroke].SetActive(on);
                    }
                }
            }
        }

        private Signs Make(MonorailNetwork monorail, StationShape shape)
        {
            if (_root == null)
            {
                _root = new GameObject("Monorail station signs").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            }
            MonorailStation station = shape.Station;
            MonorailLine line = monorail.Lines[station.Line];
            var signs = new Signs { Root = new GameObject($"Signs of station {station.Id}"), Stop = line.Stations.IndexOf(station.Id) };
            signs.Root.transform.SetParent(_root, false);
            var along = new Vector3((float)station.Along.X, 0.0f, (float)station.Along.Y);
            signs.Root.transform.SetPositionAndRotation(new Vector3((float)station.P.X, (float)shape.PlatformTop, (float)station.P.Y), Quaternion.LookRotation(along, Vector3.up));

            // In the station's own frame: +z along the line, +x to its right, y up from the platforms' floor. The left platform's trains
            // go back along the line, the right one's on; an end station's go the one way there is from it.
            bool first = signs.Stop == 0, last = signs.Stop == line.Stations.Count - 1;
            for (int side = 0; side < 2; side++)
            {
                float outward = side == 0 ? -1.0f : 1.0f;   // which way along x the platform is from the beams
                var sign = new Sign { Direction = first ? 1 : last ? -1 : side == 0 ? -1 : 1 };
                signs.Sides[side] = sign;
                var boardAt = new Vector3(outward * (float)(shape.Edge + BoardIn), BoardHeight, 0.0f);
                sign.Board = Cube("Board", signs.Root.transform, boardAt, BoardSize, BoardColour).transform;
                // Read from the platform: a reader there looks back at the beams, and their right is along +z on the right platform, -z on the left.
                float reads = outward;
                float face = outward * (BoardSize.x * 0.5f + Proud * 0.5f);
                float step = FigureWidth + Between, start = -step - 0.14f;
                for (int figure = 0; figure < 3; figure++)
                {
                    float u = start + figure * step + (figure > 0 ? 0.28f : 0.0f);
                    sign.Strokes[figure] = new GameObject[SevenStrokes.Count];
                    for (int stroke = 0; stroke < SevenStrokes.Count; stroke++)
                    {
                        StrokeShape(stroke, out Vector2 at, out Vector2 size);
                        sign.Strokes[figure][stroke] = Cube("Stroke", signs.Root.transform, boardAt + new Vector3(face, at.y, reads * (u + at.x)), new Vector3(Proud, size.y, size.x),
                            Amber * GlowBrightness);
                    }
                }
                foreach (float v in new[] { -0.11f, 0.11f })
                {
                    Cube("Colon", signs.Root.transform, boardAt + new Vector3(face, v, reads * (start + step * 0.5f + 0.14f)), new Vector3(Proud, Stroke, Stroke), Amber * GlowBrightness);
                }
            }
            return signs;
        }

        /// <summary>Where a stroke is in its figure (x to the reader's right, y up, from the figure's middle) and how big.</summary>
        private static void StrokeShape(int stroke, out Vector2 at, out Vector2 size)
        {
            float w = FigureWidth, h = FigureHeight, across = w - Stroke, upright = h * 0.5f - Stroke * 0.5f;
            switch (1 << stroke)
            {
                case SevenStrokes.Top: at = new Vector2(0.0f, h * 0.5f); size = new Vector2(across, Stroke); break;
                case SevenStrokes.Middle: at = Vector2.zero; size = new Vector2(across, Stroke); break;
                case SevenStrokes.Bottom: at = new Vector2(0.0f, -h * 0.5f); size = new Vector2(across, Stroke); break;
                case SevenStrokes.UpperRight: at = new Vector2(w * 0.5f, h * 0.25f); size = new Vector2(Stroke, upright); break;
                case SevenStrokes.LowerRight: at = new Vector2(w * 0.5f, -h * 0.25f); size = new Vector2(Stroke, upright); break;
                case SevenStrokes.UpperLeft: at = new Vector2(-w * 0.5f, h * 0.25f); size = new Vector2(Stroke, upright); break;
                default: at = new Vector2(-w * 0.5f, -h * 0.25f); size = new Vector2(Stroke, upright); break;
            }
        }

        /// <summary>A box of one flat colour that takes no light (the board's dark, the strokes' glow).</summary>
        private GameObject Cube(string name, Transform parent, Vector3 at, Vector3 size, Color colour)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cube.GetComponent<Collider>());
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = at;
            cube.transform.localScale = size;
            var renderer = cube.GetComponent<Renderer>();
            if (_city.RoomGlowMaterial != null)
            {
                renderer.sharedMaterial = _city.RoomGlowMaterial;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, colour);
            renderer.SetPropertyBlock(block);
            return cube;
        }

        private void OnDestroy()
        {
            foreach (Signs signs in _stations.Values)
            {
                if (signs.Root != null) Destroy(signs.Root);
            }
            _stations.Clear();
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
