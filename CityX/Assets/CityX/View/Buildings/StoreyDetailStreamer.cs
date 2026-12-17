using System.Collections.Generic;
using System.Threading.Tasks;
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
    /// On the city's streamer, which makes it as it wakes. One storey at a time as the game runs, worked out and its collider cooked on a
    /// worker thread (a big office floor took 20 to 27 ms on the main thread, a stopped frame for someone flying past: docs/PERFORMANCE.md,
    /// "Flying"), and stood in the world when both are done. <see cref="BuildAround"/> makes all of them at once, for a capture or a test.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class StoreyDetailStreamer : MonoBehaviour
    {
        /// <summary>How often the storeys wanted are worked out again, seconds.</summary>
        public const float LookEvery = 0.25f;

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

        /// <summary>The storeys standing whose mesh is to be made again (a door of theirs was moved).</summary>
        private readonly List<long> _again = new List<long>();

        /// <summary>The buildings with no storey left whose lift's cabin still stands, because other storeys of theirs are on their way.</summary>
        private readonly List<int> _emptied = new List<int>();

        /// <summary>The storey being worked out off the main thread, or null.</summary>
        private Job _job;

        /// <summary>A storey that stands has a new mesh: its building, its storey, and the doors the mesh was made without (they were swinging).</summary>
        internal event System.Action<int, int, int[]> Remeshed;

        /// <summary>A storey on its way: its walls worked out, then (its mesh made on the main thread) its collider cooked.</summary>
        private sealed class Job
        {
            public long Key;

            /// <summary>The storey stands already: it is given the new mesh and nothing else of it changes.</summary>
            public bool Again;

            public int[] Without;
            public Task Work;
            public MeshArrays Arrays;
            public readonly List<CityMeshBuilder.RoomGlow> Glows = new List<CityMeshBuilder.RoomGlow>();
            public Mesh Mesh;
        }

        /// <summary>A mesh's arrays, in the buildings' own material's form: everything of it that needs no main thread.</summary>
        internal sealed class MeshArrays
        {
            public Vector3[] Vertices, Normals;
            public Vector2[] Uvs;
            public Color32[] Colors;
            public int[] Triangles;
            public Vector4[] Tangents;
        }

        /// <summary>How many storeys have their walls built now.</summary>
        public int BuiltCount => _built.Count;

        /// <summary>Whether a storey is still wanted or on its way.</summary>
        public bool Busy => _job != null || _wanted.Count > 0 || _again.Count > 0;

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
            if (Time.unscaledTime < _nextLook && !Busy)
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
            Advance();
        }

        /// <summary>The storey on its way a step further, or the next one wanted begun.</summary>
        private void Advance()
        {
            if (_job == null)
            {
                // A moved door first: somebody is waiting to walk through it.
                while (_again.Count > 0 && _job == null)
                {
                    long key = _again[0];
                    _again.RemoveAt(0);
                    if (_built.ContainsKey(key)) _job = Begin(key, true);
                }
                while (_wanted.Count > 0 && _job == null)
                {
                    long key = _wanted[_wanted.Count - 1];
                    _wanted.RemoveAt(_wanted.Count - 1);
                    if (!_built.ContainsKey(key)) _job = Begin(key, false);
                }
                return;
            }
            if (!_job.Work.IsCompleted)
            {
                return;
            }
            Job job = _job;
            if (job.Work.IsFaulted)
            {
                Debug.LogException(job.Work.Exception);
                _job = null;
                return;
            }
            if (_built.ContainsKey(job.Key) != job.Again)
            {
                Abandon();   // built at once meanwhile (BuildAround), or dropped before its new mesh came
                return;
            }
            int building = (int)(job.Key >> 10), floor = (int)(job.Key & 1023);
            if (job.Mesh == null)
            {
                job.Mesh = MeshOf(job.Arrays, StoreyName(building, floor));
                if (job.Arrays.Triangles.Length > 0)
                {
                    var id = job.Mesh.GetEntityId();
                    job.Work = Task.Run(() => Physics.BakeMesh(id, false));   // as a MeshCollider would cook it, so it is not cooked again
                    return;
                }
            }
            _job = null;
            if (job.Again)
            {
                Swap(_built[job.Key], job.Mesh);
                Remeshed?.Invoke(building, floor, job.Without);
                return;
            }
            _built[job.Key] = Stand(building, floor, job.Mesh, job.Arrays.Triangles.Length > 0, job.Glows);
        }

        private Job Begin(long key, bool again)
        {
            int floor = (int)(key & 1023);
            BuildingSite site = _world.Plan.Buildings[(int)(key >> 10)];
            var job = new Job { Key = key, Again = again, Without = RoomDoorSwings.Of(_city).SwingingOn((int)(key >> 10), floor).ToArray() };
            job.Work = Task.Run(() =>
            {
                var buffer = new MeshBuffer();
                CityMeshBuilder.BuildStorey(site, floor, buffer, again ? null : job.Glows, job.Without);
                job.Arrays = ArraysOf(buffer);
            });
            return job;
        }

        /// <summary>The storey on its way is not wanted: its work is waited out (a mesh being cooked cannot be destroyed) and thrown away.</summary>
        private void Abandon()
        {
            if (_job == null)
            {
                return;
            }
            ((System.IAsyncResult)_job.Work).AsyncWaitHandle.WaitOne();
            if (_job.Mesh != null) Destroy(_job.Mesh);
            _job = null;
        }

        private static string StoreyName(int building, int floor) => $"Storey {floor} of building {building}";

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
            PlanWorld plan = _world.Plan;
            StoreyDetailRules.BuildingsRound(plan, viewer, _near);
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
            LetCabinsGo();
        }

        /// <summary>
        /// The lifts' cabins of the buildings with no storey built, wanted or on its way go. Not as their last storey is dropped: a lift carries its
        /// rider past every storey that is built in one go, and the cabin is all there is under their feet until the storeys up there stand.
        /// </summary>
        private void LetCabinsGo()
        {
            for (int i = _emptied.Count - 1; i >= 0; i--)
            {
                int building = _emptied[i];
                bool stands = HasStorey(_built.Keys, building);
                if (!stands && HasStorey(_wanted, building))
                {
                    continue;
                }
                _emptied.RemoveAt(i);
                if (!stands)
                {
                    LiftView.Of(_city).BuildingDropped(building);
                }
            }
        }

        private static bool HasStorey(IEnumerable<long> storeys, int building)
        {
            foreach (long key in storeys)
            {
                if ((int)(key >> 10) == building)
                {
                    return true;
                }
            }
            return false;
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

            return Stand(building, floor, MeshOf(_buffer, StoreyName(building, floor)), _buffer.Triangles.Count > 0, _glows);
        }

        /// <summary>A storey's object with its mesh, its collider, its rooms' lights and its lift's doors, where its building stands.</summary>
        private GameObject Stand(int building, int floor, Mesh mesh, bool solid, List<CityMeshBuilder.RoomGlow> glows)
        {
            BuildingSite site = _world.Plan.Buildings[building];
            if (_root == null)
            {
                _root = new GameObject("Storey walls").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            }
            var storey = new GameObject(StoreyName(building, floor));
            storey.layer = gameObject.layer;
            storey.transform.SetParent(_root, false);
            // The building's frame: its +X along its front, its +Z out of its front.
            storey.transform.SetPositionAndRotation(new Vector3((float)site.CentreX, 0.0f, (float)site.CentreZ),
                Quaternion.LookRotation(new Vector3(-(float)site.AxisZ, 0.0f, (float)site.AxisX), Vector3.up));

            storey.AddComponent<MeshFilter>().sharedMesh = mesh;
            storey.AddComponent<MeshRenderer>().sharedMaterial = _city.StructureMaterial;
            if (solid)
            {
                storey.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            _city.LightRooms(storey, glows);
            LiftView.Of(_city).StoreyBuilt(site, floor, storey.transform, _root);
            return storey;
        }

        /// <summary>A built storey's own object (its frame is the building's), or null.</summary>
        internal Transform StoreyOf(int building, int floor)
        {
            return _built.TryGetValue(Key(building, floor), out GameObject storey) && storey != null ? storey.transform : null;
        }

        /// <summary>
        /// Has a storey's mesh made again where it stands (a door of it was moved), off the main thread as the storey was: <see cref="Remeshed"/>
        /// says when it is there. The object is kept: its lights stay lit and its lift's doors where they are. A storey still on its way may have
        /// read the door before it moved: it is made again as soon as it stands.
        /// </summary>
        internal void Remesh(int building, int floor)
        {
            long key = Key(building, floor);
            if ((_built.ContainsKey(key) || _job != null && _job.Key == key) && !_again.Contains(key))
            {
                _again.Add(key);
            }
        }

        private static void Swap(GameObject storey, Mesh mesh)
        {
            var filter = storey.GetComponent<MeshFilter>();
            Destroy(filter.sharedMesh);
            filter.sharedMesh = mesh;
            if (storey.TryGetComponent(out MeshCollider solid))
            {
                solid.sharedMesh = mesh;
            }
        }

        /// <summary>A mesh of what a buffer holds, in the buildings' own material's form (colours as looks, tangents for its normal maps).</summary>
        internal static Mesh MeshOf(MeshBuffer buffer, string name) => MeshOf(ArraysOf(buffer), name);

        /// <summary>What a buffer holds as a mesh's arrays, its tangents worked out: safe on any thread.</summary>
        internal static MeshArrays ArraysOf(MeshBuffer buffer)
        {
            var arrays = new MeshArrays
            {
                Vertices = buffer.Vertices.ToArray(), Normals = buffer.Normals.ToArray(), Uvs = buffer.Uvs.ToArray(),
                Colors = buffer.Colors.ToArray(), Triangles = buffer.Triangles.ToArray(),
            };
            arrays.Tangents = MeshTangents.Compute(arrays.Vertices, arrays.Normals, arrays.Uvs, new[] { arrays.Triangles });
            return arrays;
        }

        internal static Mesh MeshOf(MeshArrays arrays, string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(arrays.Vertices);
            mesh.SetNormals(arrays.Normals);
            mesh.SetUVs(0, arrays.Uvs);
            mesh.SetColors(arrays.Colors);
            mesh.SetTriangles(arrays.Triangles, 0);
            mesh.SetTangents(arrays.Tangents);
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
                _again.Remove(key);
                int building = (int)(key >> 10);
                if (!_emptied.Contains(building) && !HasStorey(_built.Keys, building))
                {
                    _emptied.Add(building);
                }
            }
        }

        /// <summary>Drops every storey built.</summary>
        public void Clear()
        {
            Abandon();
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
            _again.Clear();
            LetCabinsGo();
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
