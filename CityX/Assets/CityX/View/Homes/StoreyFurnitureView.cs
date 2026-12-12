using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE FURNITURE OF THE STOREYS ROUND THE VIEWER, FOR LOOKING IN AT (docs/HOMES.md, "Seen from the street"; owner, 2026-12-11: "instead
    /// of furniture just appearing in a room that was seemingly empty before breaking the window and entering"). Wherever a storey's inside
    /// walls are built (StoreyDetailRules), everything found on it is drawn as one mesh (StoreyFurniture): no collider, nothing to open,
    /// one object a storey. The pieces a player uses (HomeFurnitureView) are made only right round them, a room a frame; while a room's
    /// stand, its run of this mesh is left out, and it is put back as they go, so the two are never both drawn and a room is never bare
    /// in between.
    ///
    /// On the city's streamer, which makes it as it wakes. The storeys wanted are worked out on a worker thread, one after another, and
    /// stood one a frame.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class StoreyFurnitureView : MonoBehaviour
    {
        /// <summary>How often the storeys wanted are worked out again, seconds.</summary>
        public const float LookEvery = 0.3f;

        private CityStreamer _city;
        private CityWorld _world;
        private StoreyDetailStreamer _walls;

        /// <summary>What stands the pieces a player uses, once it is there: its rooms are left out of these meshes.</summary>
        private HomeFurnitureView _pieces;

        private Transform _root;
        private float _nextLook;

        /// <summary>Counts the worlds: what was being worked out for another one is thrown away as it comes.</summary>
        private int _generation;

        private readonly Dictionary<long, Storey> _shown = new Dictionary<long, Storey>();
        private readonly HashSet<long> _kept = new HashSet<long>();
        private readonly HashSet<long> _asked = new HashSet<long>();
        private readonly List<long> _wanted = new List<long>();
        private readonly List<long> _gone = new List<long>();
        private readonly List<int> _near = new List<int>();

        /// <summary>The storeys where what is drawn has to be worked out again: a room's pieces came or went, one was taken, a room became a home.</summary>
        private readonly HashSet<long> _changed = new HashSet<long>();

        private readonly ConcurrentQueue<Made> _made = new ConcurrentQueue<Made>();
        private int[] _triangles = new int[0];
        private readonly System.Predicate<RoomKey> _roomHidden;
        private readonly System.Func<RoomKey, int, bool> _pieceHidden;

        /// <summary>A storey's furniture where it stands. No object where nothing was found on it.</summary>
        private sealed class Storey
        {
            public GameObject Object;
            public Mesh Mesh;
            public MeshRenderer Renderer;
            public StoreyFurniture Pieces;
            public int Drawn;
        }

        private struct Made
        {
            public long Key;
            public int Generation;
            public StoreyFurniture Pieces;

            /// <summary>What went wrong working it out, where something did: the storey then stands with nothing, and is not asked for again.</summary>
            public System.Exception Error;
        }

        public StoreyFurnitureView()
        {
            _roomHidden = RoomHidden;
            _pieceHidden = (room, number) => TakenFurniture.Shared.Is(room, number);
        }

        /// <summary>How many storeys have their furniture drawn from afar now.</summary>
        public int ShownCount
        {
            get
            {
                int count = 0;
                foreach (Storey storey in _shown.Values)
                {
                    if (storey.Object != null) count++;
                }
                return count;
            }
        }

        /// <summary>Whether a storey is still wanted or on its way.</summary>
        public bool Busy => _wanted.Count > 0 || _asked.Count > 0;

        /// <summary>How many triangles of a storey's furniture are drawn from afar now: none where it has none, or all of its rooms' pieces stand.</summary>
        public int TrianglesDrawn(int building, int floor)
        {
            return _shown.TryGetValue(Key(building, floor), out Storey storey) ? storey.Drawn / 3 : 0;
        }

        /// <summary>How many triangles of furniture are drawn from afar now, all told.</summary>
        public int TrianglesDrawn()
        {
            int triangles = 0;
            foreach (Storey storey in _shown.Values)
            {
                triangles += storey.Drawn / 3;
            }
            return triangles;
        }

        /// <summary>The city's, made on first asking.</summary>
        public static StoreyFurnitureView Of(CityStreamer city)
        {
            return city.TryGetComponent(out StoreyFurnitureView view) ? view : city.gameObject.AddComponent<StoreyFurnitureView>();
        }

        private static long Key(int building, int floor) => ((long)building << 10) | (uint)floor;

        private void Awake()
        {
            _city = GetComponent<CityStreamer>();
        }

        private void OnEnable()
        {
            HomeBook.Shared.Changed += OnRoomChanged;
            TakenFurniture.Shared.Changed += OnRoomChanged;
        }

        private void OnDisable()
        {
            HomeBook.Shared.Changed -= OnRoomChanged;
            TakenFurniture.Shared.Changed -= OnRoomChanged;
            if (_pieces != null) _pieces.ShownChanged -= OnPiecesChanged;
            _pieces = null;
        }

        private void OnPiecesChanged(RoomKey room) => _changed.Add(Key(room.Building, room.Floor));

        private void OnRoomChanged(RoomKey? room)
        {
            if (room != null)
            {
                _changed.Add(Key(room.Value.Building, room.Value.Floor));
                return;
            }
            foreach (long key in _shown.Keys) _changed.Add(key);
        }

        private bool RoomHidden(RoomKey room)
        {
            // Somebody's home is theirs to furnish: what was found in it went with the claim, and its own pieces are stood from further off than this reaches.
            return (_pieces != null && _pieces.Shows(room)) || HomeBook.Shared.At(_world, room) != null;
        }

        private void Update()
        {
            Transform viewer = _city.Viewer != null ? _city.Viewer : (Camera.main != null ? Camera.main.transform : null);
            if (viewer == null || _city.World == null)
            {
                return;
            }
            if (Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + LookEvery;
                Look(viewer.position);
                Begin(viewer.position);
            }
            if (_made.TryDequeue(out Made made) && made.Generation == _generation)
            {
                _asked.Remove(made.Key);
                if (made.Error != null)
                {
                    Debug.LogException(made.Error);
                }
                if (_kept.Contains(made.Key) && !_shown.ContainsKey(made.Key))
                {
                    _shown[made.Key] = Stand(made.Key, made.Pieces);
                }
            }
        }

        /// <summary>After everything that stands or drops a room's pieces this frame, so a room changes hands within the frame.</summary>
        private void LateUpdate()
        {
            Draw();
        }

        /// <summary>Every storey the viewer at <paramref name="viewer"/> should see furnished, made now: for a capture or a test.</summary>
        public void BuildAround(Vector3 viewer)
        {
            if (_city == null)
            {
                _city = GetComponent<CityStreamer>();
            }
            Look(viewer);
            foreach (long key in _wanted)
            {
                if (!_shown.ContainsKey(key))
                {
                    _shown[key] = Stand(key, StoreyFurniture.Of(_world.Plan.Buildings[(int)(key >> 10)], (int)(key & 1023)));
                }
            }
            _wanted.Clear();
            Draw();
        }

        /// <summary>Works out which storeys are kept and which are wanted, and drops the rest.</summary>
        private void Look(Vector3 viewer)
        {
            if (_world != _city.World)
            {
                Clear();   // another world: none of this furniture is its
                _world = _city.World;
            }
            if (_walls == null)
            {
                _walls = StoreyDetailStreamer.Of(_city);
            }
            if (_pieces == null && _city.TryGetComponent(out _pieces))
            {
                _pieces.ShownChanged += OnPiecesChanged;
                OnRoomChanged(null);
            }
            _kept.Clear();
            _wanted.Clear();
            PlanWorld plan = _world.Plan;
            StoreyDetailRules.BuildingsRound(plan, viewer, _near);
            foreach (int building in _near)
            {
                BuildingSite site = plan.Buildings[building];
                if (StoreyDetailRules.Outside(site, viewer.x, viewer.z) > StoreyDetailRules.DropBeyond)
                {
                    continue;
                }
                if (!Storeys(site, viewer, true, out int keepFirst, out int keepLast, out bool planned))
                {
                    continue;
                }
                for (int floor = keepFirst; floor <= keepLast; floor++)
                {
                    _kept.Add(Key(building, floor));
                }
                if (!Storeys(site, viewer, false, out int first, out int last, out _))
                {
                    continue;
                }
                for (int floor = first; floor <= last; floor++)
                {
                    long key = Key(building, floor);
                    // Where the storey has walls of its own to come, its furniture waits for them: none of it stands in a bare floor.
                    if (!_shown.ContainsKey(key) && !_asked.Contains(key) && (!planned || _walls.IsBuilt(building, floor)))
                    {
                        _wanted.Add(key);
                    }
                }
            }
            _gone.Clear();
            foreach (long key in _shown.Keys)
            {
                if (!_kept.Contains(key)) _gone.Add(key);
            }
            foreach (long key in _gone)
            {
                Drop(key);
            }
        }

        /// <summary>
        /// The storeys of a building to have furnished for a viewer, by the rule its inside walls are built by. A building with no floor plan
        /// (<paramref name="planned"/> false) goes by its own storeys, for its corner rooms.
        /// </summary>
        private static bool Storeys(in BuildingSite site, Vector3 viewer, bool keeping, out int first, out int last, out bool planned)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            planned = interior != null;
            if (planned)
            {
                return StoreyDetailRules.Storeys(site, interior, viewer, keeping, out first, out last);
            }
            first = 0;
            last = -1;
            float height = site.Params.Height;
            return HomeRoom.HasCornerRooms(site)
                && StoreyDetailRules.Storeys(site, BuildingInterior.StoreyHeight(height), BuildingInterior.FloorCountFor(height), viewer, keeping, out first, out last);
        }

        /// <summary>Sets a worker to the storeys wanted, the nearest building's first, once the last lot is all stood.</summary>
        private void Begin(Vector3 viewer)
        {
            if (_wanted.Count == 0 || _asked.Count > 0)
            {
                return;
            }
            PlanWorld plan = _world.Plan;
            var lot = new List<(long Key, BuildingSite Site, float Away)>(_wanted.Count);
            foreach (long key in _wanted)
            {
                BuildingSite site = plan.Buildings[(int)(key >> 10)];
                lot.Add((key, site, StoreyDetailRules.Outside(site, viewer.x, viewer.z)));
                _asked.Add(key);
            }
            _wanted.Clear();
            lot.Sort((a, b) => a.Away.CompareTo(b.Away));
            int generation = _generation;
            Task.Run(() =>
            {
                foreach ((long key, BuildingSite site, float _) in lot)
                {
                    var made = new Made { Key = key, Generation = generation };
                    try
                    {
                        made.Pieces = StoreyFurniture.Of(site, (int)(key & 1023));
                    }
                    catch (System.Exception error)
                    {
                        made.Error = error;
                    }
                    _made.Enqueue(made);   // whatever happened, so the storey is not waited for for ever
                }
            });
        }

        /// <summary>A storey's furniture as an object where its building stands, in the building's frame as the storey's walls are.</summary>
        private Storey Stand(long key, StoreyFurniture pieces)
        {
            var storey = new Storey { Pieces = pieces };
            if (pieces == null || pieces.Count == 0)
            {
                return storey;
            }
            int building = (int)(key >> 10), floor = (int)(key & 1023);
            BuildingSite site = _world.Plan.Buildings[building];
            if (_root == null)
            {
                _root = new GameObject("Storey furniture").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            }
            var go = new GameObject($"Furniture of storey {floor} of building {building}");
            go.layer = gameObject.layer;
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(new Vector3((float)site.CentreX, 0.0f, (float)site.CentreZ),
                Quaternion.LookRotation(new Vector3(-(float)site.AxisZ, 0.0f, (float)site.AxisX), Vector3.up));

            var mesh = new Mesh { name = go.name };
            if (pieces.Vertices.Length > ushort.MaxValue)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.SetVertices(pieces.Vertices);
            mesh.SetNormals(pieces.Normals);
            mesh.SetUVs(0, pieces.Uvs);
            mesh.SetColors(pieces.Colors);
            mesh.SetTriangles(pieces.All, 0);   // (all of it once, for its bounds: what is hidden is left out before it is drawn)
            pieces.ForgetVertices();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            storey.Renderer = go.AddComponent<MeshRenderer>();
            storey.Renderer.sharedMaterial = _city.StructureMaterial;
            storey.Object = go;
            storey.Mesh = mesh;
            storey.Drawn = pieces.All.Length;
            _changed.Add(key);
            return storey;
        }

        /// <summary>Works out again what is drawn of the storeys where that changed.</summary>
        private void Draw()
        {
            if (_changed.Count == 0)
            {
                return;
            }
            foreach (long key in _changed)
            {
                if (!_shown.TryGetValue(key, out Storey storey) || storey.Mesh == null)
                {
                    continue;
                }
                if (_triangles.Length < storey.Pieces.All.Length)
                {
                    _triangles = new int[storey.Pieces.All.Length];
                }
                storey.Drawn = storey.Pieces.Triangles(_roomHidden, _pieceHidden, _triangles);
                storey.Mesh.SetTriangles(_triangles, 0, storey.Drawn, 0, false);
                storey.Renderer.enabled = storey.Drawn > 0;
            }
            _changed.Clear();
        }

        private void Drop(long key)
        {
            if (_shown.TryGetValue(key, out Storey storey))
            {
                _shown.Remove(key);
                if (storey.Mesh != null) Destroy(storey.Mesh);
                if (storey.Object != null) Destroy(storey.Object);
            }
        }

        /// <summary>Drops every storey's furniture; what is still being worked out is thrown away as it comes.</summary>
        public void Clear()
        {
            _generation++;
            _gone.Clear();
            _gone.AddRange(_shown.Keys);
            foreach (long key in _gone)
            {
                Drop(key);
            }
            _wanted.Clear();
            _asked.Clear();
            _changed.Clear();
        }

        private void OnDestroy()
        {
            Clear();
            if (_root != null)
            {
                Destroy(_root.gameObject);
            }
        }
    }
}
