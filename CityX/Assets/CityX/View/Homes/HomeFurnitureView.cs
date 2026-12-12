using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// SHOWS THE FURNITURE NEAR THE PLAYER (docs/HOMES.md): the homes within <see cref="HomesWithinMetres"/>, and what is left of the found furniture
    /// on the floors near them of the building they are in or beside. Built as they come near, gone as they leave; the same on every machine from the
    /// homes it knows and the plan.
    ///
    /// A building laid out in flats has hundreds of pieces a storey: there only the flats and shared rooms within <see cref="FlatsWithinMetres"/>
    /// on the player's storey are furnished (and those right by them on the storeys above and below, for whoever is on the stairs), a
    /// flat a frame, the nearest first.
    /// </summary>
    public sealed class HomeFurnitureView : MonoBehaviour
    {
        public const float HomesWithinMetres = 90.0f;

        /// <summary>A building's found furniture is there from this far outside its walls, metres, and this far up and down from the player.</summary>
        public const float BesideMetres = 10.0f, UpDownMetres = 13.0f;

        private const float LookEverySeconds = 0.4f;

        /// <summary>In a building laid out in flats: how near a flat on the player's storey is furnished, metres, and one on the storeys next to it.</summary>
        public const float FlatsWithinMetres = 28.0f, FlatsNextStoreyMetres = 9.0f;

        /// <summary>How many rooms' furniture is built in one frame as the game runs.</summary>
        private const int BuiltAFrame = 1;

        public CityStreamer Streamer;

        private readonly Dictionary<RoomKey, GameObject> _shown = new Dictionary<RoomKey, GameObject>();
        private readonly HashSet<RoomKey> _wanted = new HashSet<RoomKey>();
        private readonly Dictionary<RoomKey, HomeRoom> _rooms = new Dictionary<RoomKey, HomeRoom>();
        private readonly List<RoomKey> _gone = new List<RoomKey>();
        private readonly List<HomeRoom> _building = new List<HomeRoom>();
        private int _buildingId = -1, _storey = -1;
        private readonly List<RoomKey> _toBuild = new List<RoomKey>();
        private readonly HashSet<RoomKey> _stale = new HashSet<RoomKey>();
        private Vector3 _lookedFrom;
        private CityWorld _world;
        private float _nextLook;
        private readonly PassingPace _pace = new PassingPace();

        /// <summary>The rooms whose furniture is there now (for tests).</summary>
        public IReadOnlyCollection<RoomKey> Shown => _shown.Keys;

        /// <summary>Whether a room's furniture is there now.</summary>
        public bool Shows(RoomKey key) => _shown.ContainsKey(key);

        /// <summary>A room's furniture was stood, or went: what draws it from afar (StoreyFurnitureView) leaves the room out, or puts it back.</summary>
        public event System.Action<RoomKey> ShownChanged;

        private void OnEnable()
        {
            HomeBook.Shared.Changed += OnHomeChanged;
            TakenFurniture.Shared.Changed += OnTaken;
        }

        private void OnDisable()
        {
            HomeBook.Shared.Changed -= OnHomeChanged;
            TakenFurniture.Shared.Changed -= OnTaken;
            Clear();
        }

        private void Clear()
        {
            foreach (GameObject room in _shown.Values)
            {
                if (room != null) Destroy(room);
            }
            _gone.Clear();
            _gone.AddRange(_shown.Keys);
            _shown.Clear();
            _rooms.Clear();
            _building.Clear();
            _toBuild.Clear();
            _stale.Clear();
            _buildingId = -1;
            foreach (RoomKey key in _gone) ShownChanged?.Invoke(key);
        }

        private void OnHomeChanged(RoomKey? key)
        {
            if (key == null) Clear();
            else _stale.Add(key.Value);
            _nextLook = 0.0f;
        }

        private void OnTaken(RoomKey? key)
        {
            if (key == null)
            {
                foreach (HomeRoom room in _building) Forget(room.Key);
                _nextLook = 0.0f;
            }
            else
            {
                _stale.Add(key.Value);   // (rare: a piece picked up, a home begun)
            }
        }

        /// <summary>
        /// Builds again the rooms shown whose furniture has changed: the old is there until the new is, so the rest of a room is never out
        /// of sight because one piece of it went.
        /// </summary>
        private void Refresh()
        {
            if (_stale.Count == 0)
            {
                return;
            }
            foreach (RoomKey key in _stale)
            {
                if (_shown.ContainsKey(key) && _world != null)
                {
                    Forget(key);
                    HomeRoom room = RoomOf(_world, key);
                    if (room != null) Stand(key, room);
                }
            }
            _stale.Clear();
        }

        private void Forget(RoomKey key)
        {
            if (_shown.TryGetValue(key, out GameObject room))
            {
                if (room != null) Destroy(room);
                _shown.Remove(key);
                ShownChanged?.Invoke(key);
            }
        }

        private void Stand(RoomKey key, HomeRoom room)
        {
            _shown[key] = Build(_world, room);
            ShownChanged?.Invoke(key);
        }

        private void Update()
        {
            Refresh();
            if (Time.unscaledTime < _nextLook)
            {
                BuildSome(_world, BuiltAFrame);
                return;
            }
            _nextLook = Time.unscaledTime + LookEverySeconds;
            CityWorld world = CurrentWorld.Instance;
            GameObject player = world != null ? LocalPlayerBody.Find() : null;
            if (player == null)
            {
                return;
            }
            if (_world != world)
            {
                Clear();
                _world = world;
            }
            // Flying past, nothing is furnished: a room costs a frame's worth of time to fill, and is behind before it is seen.
            if (_pace.Note(player.transform.position, Time.unscaledTime))
            {
                _toBuild.Clear();
                return;
            }
            Wanted(world, player.transform.position);
            BuildSome(world, BuiltAFrame);
        }

        /// <summary>One look round <paramref name="feet"/>, and everything it wants built at once. Public so a capture or a test can ask for it.</summary>
        public void Look(CityWorld world, Vector3 feet)
        {
            if (_world != world)
            {
                Clear();
                _world = world;
            }
            Refresh();
            Wanted(world, feet);
            BuildSome(world, int.MaxValue);
        }

        /// <summary>Works out what should be there round <paramref name="feet"/>, drops what should not, and lists what is still to build, nearest first.</summary>
        private void Wanted(CityWorld world, Vector3 feet)
        {
            _wanted.Clear();
            foreach (HomeSave home in HomeBook.Shared.In(world))
            {
                RoomKey key = HomeBook.KeyOf(home);
                HomeRoom room = RoomOf(world, key);
                if (room != null && Vector3.Distance(room.ToWorld(room.Inside.center), feet) < HomesWithinMetres) _wanted.Add(key);
            }
            foreach (HomeRoom room in RoomsOfBuildingAt(world, feet))
            {
                if (room.Rooms != null ? FlatIsNear(room, feet) : Mathf.Abs(room.FloorY - feet.y) < UpDownMetres) _wanted.Add(room.Key);
            }
            _gone.Clear();
            foreach (RoomKey key in _shown.Keys)
            {
                if (!_wanted.Contains(key)) _gone.Add(key);
            }
            foreach (RoomKey key in _gone) Forget(key);
            _toBuild.Clear();
            foreach (RoomKey key in _wanted)
            {
                if (!_shown.ContainsKey(key)) _toBuild.Add(key);
            }
            // The furthest first in the list: the nearest is taken off its end.
            _lookedFrom = feet;
            _toBuild.Sort((a, b) => Away(world, b).CompareTo(Away(world, a)));
        }

        private float Away(CityWorld world, RoomKey key)
        {
            HomeRoom room = RoomOf(world, key);
            return room != null ? OutsideOf(room, _lookedFrom) : float.MaxValue;
        }

        private void BuildSome(CityWorld world, int most)
        {
            for (int built = 0; built < most && _toBuild.Count > 0 && world != null; built++)
            {
                RoomKey key = _toBuild[_toBuild.Count - 1];
                _toBuild.RemoveAt(_toBuild.Count - 1);
                HomeRoom room = RoomOf(world, key);
                if (room != null && !_shown.ContainsKey(key)) Stand(key, room);
            }
        }

        /// <summary>How far outside a room's floor a point is, level with it, metres.</summary>
        private static float OutsideOf(HomeRoom room, Vector3 feet)
        {
            Vector2 at = room.ToLocal(feet);
            float dx = Mathf.Max(0.0f, Mathf.Max(room.Inside.xMin - at.x, at.x - room.Inside.xMax)), dz = Mathf.Max(0.0f, Mathf.Max(room.Inside.yMin - at.y, at.y - room.Inside.yMax));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private bool FlatIsNear(HomeRoom room, Vector3 feet)
        {
            return OutsideOf(room, feet) <= (room.Key.Floor == _storey ? FlatsWithinMetres : FlatsNextStoreyMetres);
        }

        private HomeRoom RoomOf(CityWorld world, RoomKey key)
        {
            if (!_rooms.TryGetValue(key, out HomeRoom room))
            {
                _rooms[key] = room = HomeRoom.Of(world, key);
            }
            return room;
        }

        private List<HomeRoom> RoomsOfBuildingAt(CityWorld world, Vector3 feet)
        {
            int id = world.TryBuildingAt(feet + Vector3.up * 1.5f, out BuildingSite site) || world.TryBuildingAt(feet.x, feet.z, out site, BesideMetres) ? site.Id : -1;
            InteriorPlan interior = id >= 0 ? InteriorPlan.For(site) : null;
            int storey = interior != null ? RoomLighting.StoreyAt(site, interior, feet.y) : -1;
            if (id != _buildingId || storey != _storey)
            {
                _buildingId = id;
                _storey = storey;
                _building.Clear();
                for (int floor = storey - 1; interior != null && floor <= storey + 1; floor++)
                {
                    HomeRoom.OnStorey(site, floor, _building);
                }
                if (interior != null)
                {
                    return _building;
                }
                int floors = id >= 0 ? BuildingInterior.FloorCountFor(site) : 0;
                for (int floor = 0; floor < floors; floor++)
                {
                    HomeRoom room = RoomOf(world, new RoomKey(id, floor, HomeRoom.RoomNumber));
                    if (room != null) _building.Add(room);
                }
            }
            return _building;
        }

        private GameObject Build(CityWorld world, HomeRoom room)
        {
            var root = new GameObject("Furniture " + room.Key);
            root.transform.SetParent(transform, false);
            HomeSave home = HomeBook.Shared.At(world, room.Key);
            if (home != null)
            {
                foreach (HomePiece piece in home.Pieces)
                {
                    HomeFurniture what = HomeFurniture.Find(piece.ItemId);
                    if (what != null) Put(root.transform, room, new PlacedFurniture(what, new Vector2(piece.X, piece.Z), piece.Yaw), piece.Id, home);
                }
                return root;
            }
            List<PlacedFurniture> found = FoundFurniture.In(room);
            for (int i = 0; i < found.Count; i++)
            {
                if (!TakenFurniture.Shared.Is(room.Key, i)) Put(root.transform, room, found[i], i, null);
            }
            return root;
        }

        private void Put(Transform root, HomeRoom room, PlacedFurniture piece, int number, HomeSave home)
        {
            var parts = new List<LootContainer>();
            GameObject model = FurnitureModel.Build(root, piece.What, Streamer != null ? Streamer.StructureMaterial : null, true, parts);
            model.transform.SetPositionAndRotation(room.ToWorld(piece), Quaternion.Euler(0.0f, room.WorldYaw + piece.Yaw, 0.0f));
            var thing = model.AddComponent<HomeThing>();
            thing.Room = room.Key;
            thing.Piece = number;
            thing.ItemId = piece.What.ItemId;
            thing.OwnerId = home != null ? home.OwnerId : string.Empty;
            thing.OwnerName = home != null ? home.OwnerName : string.Empty;
            Rect foot = piece.What.Foot;
            thing.LookPoint = new Vector3(foot.center.x, Mathf.Min(piece.What.Height * 0.6f, 1.4f), foot.center.y);
            thing.Parts.AddRange(parts);
            if (ShowerFittings.TryGet(piece.What.Kind, out ShowerFitting shower))
            {
                ShowerSpray.On(model, shower, thing.Tap);
            }
        }
    }
}
