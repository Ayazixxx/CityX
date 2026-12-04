using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE INSIDE WALLS OF THE STOREYS NEAR THE VIEWER, in buildings with a floor plan (World.InteriorPlan; CityMeshBuilder.BuildStorey): made
    /// as the viewer comes level with a storey of a building near by, dropped as they go (StoreyDetailRules). Each storey is one object
    /// with its mesh and its collider, standing where the building does; nothing of it is kept or sent, every machine makes the same walls
    /// from the plan.
    ///
    /// On the city's streamer, which makes it as it wakes. One storey a frame at most as the game runs: a storey is a couple of hundred
    /// boxes, under a millisecond to make and to cook. <see cref="BuildAround"/> makes all of them at once, for a capture or a test.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class StoreyDetailStreamer : MonoBehaviour
    {
        /// <summary>How often the storeys wanted are worked out again, seconds.</summary>
        public const float LookEvery = 0.25f;

        /// <summary>How far round the viewer's chunk buildings are looked for, chunks: a building is listed under the chunk its middle is in.</summary>
        public const int ReachChunks = 7;

        private CityStreamer _city;
        private CityWorld _world;

        /// <summary>What the storeys stand under: an object of its own, so that the city's streamer has only its chunks under it.</summary>
        private Transform _root;
        private float _nextLook;
        private readonly Dictionary<long, GameObject> _built = new Dictionary<long, GameObject>();
        private readonly List<long> _wanted = new List<long>();
        private readonly List<long> _stale = new List<long>();
        private readonly List<int> _near = new List<int>();
        private readonly MeshBuffer _buffer = new MeshBuffer();
        private readonly List<CityMeshBuilder.RoomGlow> _glows = new List<CityMeshBuilder.RoomGlow>();

        /// <summary>How many storeys have their walls built now.</summary>
        public int BuiltCount => _built.Count;

        /// <summary>Whether a storey of a building has its walls built now.</summary>
        public bool IsBuilt(int building, int floor) => _built.ContainsKey(Key(building, floor));

        /// <summary>The city's storey streamer, made on first asking.</summary>
        public static StoreyDetailStreamer Of(CityStreamer city)
        {
            return city.TryGetComponent(out StoreyDetailStreamer storeys) ? storeys : city.gameObject.AddComponent<StoreyDetailStreamer>();
        }

        private static long Key(int building, int floor) => ((long)building << 10) | (uint)floor;

        private void Awake()
        {
            _city = GetComponent<CityStreamer>();
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextLook && _wanted.Count == 0)
            {
                return;
            }
            Transform viewer = _city.Viewer != null ? _city.Viewer : (Camera.main != null ? Camera.main.transform : null);
            if (viewer == null || _city.World == null)
            {
                return;
            }
            if (Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + LookEvery;
                Look(viewer.position);
            }
            Build(1);
        }

        /// <summary>Every storey the viewer at <paramref name="viewer"/> should see, built now.</summary>
        public void BuildAround(Vector3 viewer)
        {
            if (_city == null)
            {
                _city = GetComponent<CityStreamer>();
            }
            Look(viewer);
            Build(int.MaxValue);
        }

        /// <summary>Works out which storeys are wanted and drops those no longer kept.</summary>
        private void Look(Vector3 viewer)
        {
            if (_world != _city.World)
            {
                Clear();   // another world: none of these walls are its
                _world = _city.World;
            }
            _wanted.Clear();
            _stale.Clear();
            foreach (long key in _built.Keys)
            {
                _stale.Add(key);
            }
            _near.Clear();
            PlanWorld plan = _world.Plan;
            int chunkX = PlanWorld.ChunkOf(viewer.x), chunkY = PlanWorld.ChunkOf(viewer.z);
            for (int cx = chunkX - ReachChunks; cx <= chunkX + ReachChunks; cx++)
            {
                for (int cy = chunkY - ReachChunks; cy <= chunkY + ReachChunks; cy++)
                {
                    foreach (int building in plan.BuildingsOwnedBy(cx, cy))
                    {
                        _near.Add(building);
                    }
                }
            }
            foreach (int building in _near)
            {
                BuildingSite site = plan.Buildings[building];
                // The distance first: a plan is only worked out for a building near enough to want one.
                if (StoreyDetailRules.Outside(site, viewer.x, viewer.z) > StoreyDetailRules.DropBeyond)
                {
                    continue;
                }
                InteriorPlan interior = InteriorPlan.For(site);
                if (interior == null)
                {
                    continue;
                }
                if (StoreyDetailRules.Storeys(site, interior, viewer, true, out int keepFirst, out int keepLast))
                {
                    for (int floor = keepFirst; floor <= keepLast; floor++)
                    {
                        _stale.Remove(Key(building, floor));
                    }
                }
                if (StoreyDetailRules.Storeys(site, interior, viewer, false, out int first, out int last))
                {
                    for (int floor = first; floor <= last; floor++)
                    {
                        if (!_built.ContainsKey(Key(building, floor)))
                        {
                            _wanted.Add(Key(building, floor));
                        }
                    }
                }
            }
            foreach (long key in _stale)
            {
                Drop(key);
            }
        }

        private void Build(int most)
        {
            for (int made = 0; made < most && _wanted.Count > 0; made++)
            {
                long key = _wanted[_wanted.Count - 1];
                _wanted.RemoveAt(_wanted.Count - 1);
                if (!_built.ContainsKey(key))
                {
                    _built[key] = Make((int)(key >> 10), (int)(key & 1023));
                }
            }
        }

        private GameObject Make(int building, int floor)
        {
            BuildingSite site = _world.Plan.Buildings[building];
            _buffer.Clear();
            _glows.Clear();
            CityMeshBuilder.BuildStorey(site, floor, _buffer, _glows, RoomDoorSwings.Of(_city).SwingingOn(building, floor));

            if (_root == null)
            {
                _root = new GameObject("Storey walls").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            }
            var storey = new GameObject($"Storey {floor} of building {building}");
            storey.layer = gameObject.layer;
            storey.transform.SetParent(_root, false);
            // The building's frame: its +X along its front, its +Z out of its front.
            storey.transform.SetPositionAndRotation(new Vector3((float)site.CentreX, 0.0f, (float)site.CentreZ),
                Quaternion.LookRotation(new Vector3(-(float)site.AxisZ, 0.0f, (float)site.AxisX), Vector3.up));

            Mesh mesh = MeshOf(_buffer, storey.name);
            storey.AddComponent<MeshFilter>().sharedMesh = mesh;
            storey.AddComponent<MeshRenderer>().sharedMaterial = _city.StructureMaterial;
            if (_buffer.Triangles.Count > 0)
            {
                storey.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            _city.LightRooms(storey, _glows);
            LiftView.Of(_city).StoreyBuilt(site, floor, storey.transform, _root);
            return storey;
        }

        /// <summary>A built storey's own object (its frame is the building's), or null.</summary>
        internal Transform StoreyOf(int building, int floor)
        {
            return _built.TryGetValue(Key(building, floor), out GameObject storey) && storey != null ? storey.transform : null;
        }

        /// <summary>
        /// Builds a storey's mesh again where it stands (a door of it was moved), keeping the object: its lights stay lit and its lift's
        /// doors where they are.
        /// </summary>
        internal void Remesh(int building, int floor)
        {
            if (!_built.TryGetValue(Key(building, floor), out GameObject storey) || storey == null)
            {
                return;
            }
            _buffer.Clear();
            CityMeshBuilder.BuildStorey(_world.Plan.Buildings[building], floor, _buffer, null, RoomDoorSwings.Of(_city).SwingingOn(building, floor));
            Mesh mesh = MeshOf(_buffer, storey.name);
            var filter = storey.GetComponent<MeshFilter>();
            Destroy(filter.sharedMesh);
            filter.sharedMesh = mesh;
            if (storey.TryGetComponent(out MeshCollider solid))
            {
                solid.sharedMesh = mesh;
            }
        }

        /// <summary>A mesh of what a buffer holds, in the buildings' own material's form (colours as looks, tangents for its normal maps).</summary>
        internal static Mesh MeshOf(MeshBuffer buffer, string name)
        {
            var mesh = new Mesh { name = name };
            Vector3[] vertices = buffer.Vertices.ToArray(), normals = buffer.Normals.ToArray();
            Vector2[] uvs = buffer.Uvs.ToArray();
            int[] triangles = buffer.Triangles.ToArray();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(buffer.Colors);
            mesh.SetTriangles(triangles, 0);
            mesh.SetTangents(MeshTangents.Compute(vertices, normals, uvs, new[] { triangles }));
            return mesh;
        }

        private void Drop(long key)
        {
            if (_built.TryGetValue(key, out GameObject storey))
            {
                _built.Remove(key);
                if (storey != null)
                {
                    Destroy(storey.GetComponent<MeshFilter>().sharedMesh);
                    Destroy(storey);
                }
                int building = (int)(key >> 10);
                bool more = false;
                foreach (long other in _built.Keys)
                {
                    more |= (int)(other >> 10) == building;
                }
                if (!more)
                {
                    LiftView.Of(_city).BuildingDropped(building);   // nothing of it is near any more: its lift's cabin goes too
                }
            }
        }

        /// <summary>Drops every storey built.</summary>
        public void Clear()
        {
            _stale.Clear();
            foreach (long key in _built.Keys)
            {
                _stale.Add(key);
            }
            foreach (long key in _stale)
            {
                Drop(key);
            }
            _wanted.Clear();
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
