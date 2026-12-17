using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE LIFTS NEAR THE VIEWER AS THEY ARE SEEN (World.Lifts, docs/BUILDING_TYPES.md "Elevators"): every storey whose walls are built
    /// (StoreyDetailStreamer) gets its landing's doors, and a building with any storey built gets its cabin, standing at the storey the
    /// lift is at. It also keeps the lifts' time (Lifts.Tick) and, when a cabin goes from one storey to another, takes this machine's
    /// own player with it if they stand in it: every machine carries its own body, as every body is its owner's to move. A monorail
    /// station's lifts are the same lifts standing on their own (LiftView.Stations.cs).
    ///
    /// On the city's streamer, which makes it as it wakes, with what a player presses (LiftInteractor) and what keeps a session's
    /// machines the same (Character.LiftsNetwork).
    /// </summary>
    [DefaultExecutionOrder(-210)]   // before the copies are put in their place (NetworkedBodyMotion): a rider's is shown in the cabin as it stands this frame
    [RequireComponent(typeof(CityStreamer))]
    public sealed partial class LiftView : MonoBehaviour
    {
        /// <summary>How bright a powered cabin's lamp is, and how far it reaches, metres.</summary>
        private const float LampIntensity = 1.6f, LampRange = 5.5f;

        private static readonly Color LampColour = new Color(1.0f, 0.95f, 0.86f);

        private CityStreamer _city;
        private readonly Dictionary<int, LiftCabin> _cabins = new Dictionary<int, LiftCabin>();
        private readonly Dictionary<(int, bool), Mesh> _leaves = new Dictionary<(int, bool), Mesh>();
        private readonly MeshBuffer _buffer = new MeshBuffer();

        /// <summary>How many cabins stand built now (for tests).</summary>
        public int CabinCount => _cabins.Count;

        /// <summary>The city's lifts, made on first asking, with their buttons and their relay.</summary>
        public static LiftView Of(CityStreamer city)
        {
            if (city.TryGetComponent(out LiftView lifts))
            {
                return lifts;
            }
            lifts = city.gameObject.AddComponent<LiftView>();
            if (!city.TryGetComponent(out LiftInteractor _)) city.gameObject.AddComponent<LiftInteractor>();
            if (!city.TryGetComponent(out LiftsNetwork _)) city.gameObject.AddComponent<LiftsNetwork>();
            LiftMusicPlayer.Of(city);
            return lifts;
        }

        /// <summary>How loud the lifts' music is at a place in the world (World.LiftMusic): the loudest of the cabins with power.</summary>
        public float MusicAt(Vector3 ear)
        {
            float loudest = 0.0f;
            foreach (LiftCabin cabin in _cabins.Values)
            {
                if (cabin != null && cabin.Lift.Powered)
                {
                    loudest = Mathf.Max(loudest, LiftMusic.Loudness(cabin.Lift, cabin.transform.InverseTransformPoint(ear), cabin.DoorsOpen));
                }
            }
            return loudest;
        }

        /// <summary>A lift's cabin (by LiftPlan.Id: a building's number, or a station lift's), where it is built; null where it is not.</summary>
        public LiftCabin CabinOf(int lift) => _cabins.TryGetValue(lift, out LiftCabin cabin) ? cabin : null;

        /// <summary>What a cabin and the doors are made of.</summary>
        private Material Metal => _city.LiftMaterial != null ? _city.LiftMaterial : _city.StructureMaterial;

        private void Awake()
        {
            _city = GetComponent<CityStreamer>();
        }

        private void OnEnable()
        {
            Lifts.Shared.Carried += OnCarried;
        }

        private void OnDisable()
        {
            Lifts.Shared.Carried -= OnCarried;
        }

        private void Update()
        {
            Lifts.Shared.Tick(Time.time);
            LookForStations();
            HoldForWhoIsInTheWay();
        }

        /// <summary>
        /// While this machine's player stands in a lift's doorway its doors do not shut, as a monorail car's do not (MonorailTrains): each machine asks
        /// for its own body, so nobody is asked about twice, and a dead one holds nothing.
        /// </summary>
        private void HoldForWhoIsInTheWay()
        {
            foreach (LiftCabin cabin in _cabins.Values)
            {
                if (cabin == null || !Lifts.Shared.WantsHolding(cabin.Lift, Time.time))
                {
                    continue;
                }
                GameObject player = LocalPlayerBody.Find();
                if (player == null || player.TryGetComponent(out PlayerVitals vitals) && !vitals.IsAlive)
                {
                    return;
                }
                int floor = Lifts.Shared.FloorOf(cabin.Lift);
                if (cabin.Lift.InTheDoorway(floor, player.transform.position))
                {
                    Lifts.Shared.Use(cabin.Lift, floor, LiftAsk.Hold, Time.time);
                    return;
                }
            }
        }

        /// <summary>A storey's walls were built: its landing's doors go in its doorway, and the building's cabin is made if it is not there.</summary>
        internal void StoreyBuilt(BuildingSite site, int floor, Transform storey, Transform root)
        {
            LiftPlan lift = LiftPlan.For(site);
            if (lift == null)
            {
                return;
            }
            if (_city == null)
            {
                _city = GetComponent<CityStreamer>();
            }
            LiftDoors.Make(storey, lift, floor, 0.0f, lift.FloorY(floor), LeafOf(lift), Metal);
            if (!_cabins.TryGetValue(site.Id, out LiftCabin cabin) || cabin == null)
            {
                _cabins[site.Id] = MakeCabin(lift, storey, root);
            }
        }

        /// <summary>No storey of a building is built any more, nor on its way: its cabin goes.</summary>
        internal void BuildingDropped(int building)
        {
            if (_cabins.TryGetValue(building, out LiftCabin cabin))
            {
                _cabins.Remove(building);
                if (cabin != null)
                {
                    Destroy(cabin.GetComponent<MeshFilter>().sharedMesh);
                    Destroy(cabin.gameObject);
                }
            }
        }

        private Mesh LeafOf(LiftPlan lift)
        {
            var key = (Mathf.RoundToInt((lift.DoorTo - lift.DoorFrom) * 1000.0f), lift.DoorSide < 2);
            if (!_leaves.TryGetValue(key, out Mesh leaf) || leaf == null)
            {
                _buffer.Clear();
                CityMeshBuilder.BuildLiftLeaf(lift, _buffer);
                _leaves[key] = leaf = StoreyDetailStreamer.MeshOf(_buffer, "Lift door leaf");
            }
            return leaf;
        }

        /// <summary>A lift's cabin under <paramref name="root"/>, standing as <paramref name="frame"/> does: the lift's own frame (a building's storey stands in it).</summary>
        private LiftCabin MakeCabin(LiftPlan lift, Transform frame, Transform root)
        {
            var go = new GameObject(lift.Station < 0 ? $"Lift cabin of building {lift.Id}" : $"Lift cabin of station {lift.Station}, platform {lift.Platform}");
            go.layer = gameObject.layer;
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(frame.position, frame.rotation);
            _buffer.Clear();
            CityMeshBuilder.BuildLiftCabin(lift, _buffer);
            Mesh mesh = StoreyDetailStreamer.MeshOf(_buffer, go.name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Metal;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            // Its own doors, between the shaft's wall and its front.
            LiftDoors doors = LiftDoors.Make(go.transform, lift, -1, LiftPlan.CabinDoorsOut, LiftPlan.CabinSill, LeafOf(lift), Metal);

            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(go.transform, false);
            lamp.transform.localPosition = new Vector3(lift.Inside.center.x, LiftPlan.CabinHeight - 0.35f, lift.Inside.center.y);
            lamp.type = LightType.Point;
            lamp.color = LampColour;
            lamp.intensity = LampIntensity;
            lamp.range = LampRange;
            lamp.shadows = LightShadows.None;

            var cabin = go.AddComponent<LiftCabin>();
            cabin.Bind(lift, lamp, doors);
            return cabin;
        }

        /// <summary>
        /// A cabin has gone from one storey to another: it is put there now, and this machine's own player, if they stand in it, with it.
        /// </summary>
        private void OnCarried(int id, int from, int to)
        {
            LiftPlan lift = LiftPlan.ById(_city != null ? _city.World : null, id);
            if (lift == null)
            {
                return;
            }
            if (_cabins.TryGetValue(id, out LiftCabin cabin) && cabin != null)
            {
                cabin.Stand();
            }
            GameObject player = LocalPlayerBody.Find();
            if (player != null && lift.IsRiding(from, player.transform.position))
            {
                Carry(player, lift.FloorY(to) - lift.FloorY(from));
            }
        }

        private static void Carry(GameObject player, float up)
        {
            Physics.SyncTransforms();   // the cabin's floor is where the body is going before the body is
            var controller = player.GetComponent<CharacterController>();
            bool wasStanding = controller != null && controller.enabled;   // (a body lying limp in the cabin has it off, and keeps it off)
            if (controller != null)
            {
                controller.enabled = false;
            }
            player.transform.position += Vector3.up * up;
            if (controller != null)
            {
                controller.enabled = wasStanding;
            }
            Physics.SyncTransforms();
        }

        private void OnDestroy()
        {
            foreach (LiftCabin cabin in _cabins.Values)
            {
                if (cabin != null)
                {
                    Destroy(cabin.GetComponent<MeshFilter>().sharedMesh);
                    Destroy(cabin.gameObject);
                }
            }
            _cabins.Clear();
            foreach (Mesh leaf in _leaves.Values)
            {
                Destroy(leaf);
            }
            _leaves.Clear();
            foreach (GameObject station in _stationLifts.Values)
            {
                Destroy(station);
            }
            _stationLifts.Clear();
        }
    }

    /// <summary>A lift's cabin: it stands at the storey the lift is at, and its lamp burns while the building has power.</summary>
    public sealed class LiftCabin : MonoBehaviour
    {
        private LiftPlan _lift;
        private Light _lamp;
        private LiftDoors _doors;
        private int _floor = -1;

        public LiftPlan Lift => _lift;

        /// <summary>How far open the cabin's own doors stand, 0 to 1.</summary>
        public float DoorsOpen => _doors != null ? Mathf.Clamp01(_doors.Open) : 0.0f;

        internal void Bind(LiftPlan lift, Light lamp, LiftDoors doors)
        {
            _lift = lift;
            _lamp = lamp;
            _doors = doors;
            Stand();
        }

        /// <summary>Puts the cabin at the storey its lift is at.</summary>
        public void Stand()
        {
            int floor = Lifts.Shared.FloorOf(_lift);
            if (floor != _floor)
            {
                _floor = floor;
                Vector3 at = transform.position;
                at.y = _lift.FloorY(floor);
                transform.position = at;
            }
        }

        private void Update()
        {
            if (_lift == null)
            {
                return;
            }
            Stand();
            bool power = _lift.Powered;
            if (_lamp.enabled != power)
            {
                _lamp.enabled = power;
            }
        }
    }

    /// <summary>
    /// A pair of lift doors: a landing's, which slide apart into the shaft's wall, or the cabin's own (floor -1: it follows the cabin).
    /// Two leaves with their colliders, as far apart as World.Lifts says the doors of that storey are open.
    /// </summary>
    public sealed class LiftDoors : MonoBehaviour
    {
        /// <summary>How far each leaf slides, in quarters of the doorway: a little short of clear, so its edge stays in the doorway and its far end in the wall.</summary>
        private const float OpenQuarters = 1.9f;

        private LiftPlan _lift;
        private int _floor;
        private float _plane, _y, _shown = -1.0f;
        private Transform _low, _high;

        /// <summary>How far open they stand now, 0 to 1 (for tests).</summary>
        public float Open => _shown;

        public int Floor => _floor;

        public LiftPlan Lift => _lift;

        /// <summary>
        /// Makes a pair under <paramref name="parent"/> (which stands in the building's frame): <paramref name="plane"/> metres out of the
        /// shaft from the middle of its door wall, their feet at <paramref name="y"/> in the parent's own heights.
        /// </summary>
        public static LiftDoors Make(Transform parent, LiftPlan lift, int floor, float plane, float y, Mesh leaf, Material material)
        {
            var go = new GameObject("Lift doors");
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var doors = go.AddComponent<LiftDoors>();
            doors._lift = lift;
            doors._floor = floor;
            doors._plane = plane;
            doors._y = y;
            doors._low = Leaf(go.transform, "Leaf", leaf, material);
            doors._high = Leaf(go.transform, "Leaf", leaf, material);
            doors.Show();
            return doors;
        }

        private static Transform Leaf(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            var box = go.AddComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
            return go.transform;
        }

        private void Update()
        {
            Show();
        }

        private void Show()
        {
            int floor = _floor >= 0 ? _floor : Lifts.Shared.FloorOf(_lift);
            float open = Lifts.Shared.DoorOpen(_lift, floor, Time.time);
            if (open == _shown)
            {
                return;
            }
            _shown = open;
            float middle = (_lift.DoorFrom + _lift.DoorTo) * 0.5f, quarter = (_lift.DoorTo - _lift.DoorFrom) * 0.25f;
            float apart = quarter + Mathf.SmoothStep(0.0f, 1.0f, open) * quarter * OpenQuarters;
            Vector2 low = _lift.OnDoorWall(middle - apart, _plane), high = _lift.OnDoorWall(middle + apart, _plane);
            _low.localPosition = new Vector3(low.x, _y, low.y);
            _high.localPosition = new Vector3(high.x, _y, high.y);
        }
    }
}
