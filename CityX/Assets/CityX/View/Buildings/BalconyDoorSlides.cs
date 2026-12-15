using System.Collections.Generic;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A BALCONY DOOR MOVING (owner, 2026-12-15: "make the sliding glass doors actually slide open instead of just appearing open instantly"). The
    /// doors are drawn in their chunk's own mesh, open or shut (CityMeshBuilder.BalconyDoors), so one that somebody moves is built out of that
    /// mesh, shown as panels of its own rolling along the track (a hinged leaf turning on its jamb) and, when it gets there, built back in.
    ///
    /// A chunk is built again in the background, so each change of hands waits for the version on screen to have what it needs: the panel starts
    /// when the chunk without it lands, in that same frame, and its stand-in goes when the chunk with it lands. Nothing is ever there twice or
    /// missing. While it moves a panel stops nobody: a body walks on through as it did before.
    ///
    /// Only doors near the eye move; any other is simply built the other way. It follows the shared state, so a door another player opens
    /// slides here too.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class BalconyDoorSlides : MonoBehaviour, IBalconyDoorMover
    {
        /// <summary>How long a sliding panel takes along its track, and a hinged leaf to turn, seconds.</summary>
        public const float SlideSeconds = 0.5f, SwingSeconds = 0.32f;

        /// <summary>A door further than this from the eye is not seen moving, metres.</summary>
        public const float SeenMetres = 45.0f;

        /// <summary>A door whose chunk never came (the city was thrown away under it) is let go after this long, seconds of the clock (a worker builds it).</summary>
        private const float GiveUpSeconds = 6.0f;

        private sealed class Moving
        {
            public long Key;
            public Vector2Int Chunk;
            public Transform Root;
            public readonly List<(Transform Leaf, CityMeshBuilder.BalconyLeafMotion Motion)> Leaves = new List<(Transform, CityMeshBuilder.BalconyLeafMotion)>();
            public float Seconds, From, To, Elapsed, WaitingSince;

            /// <summary>The chunk on screen has the door's panels in it: they are not shown here.</summary>
            public bool InTheChunk;

            /// <summary>It is where it was going, and the chunk is being built with it there.</summary>
            public bool Arrived;

            public float Share => Mathf.Lerp(From, To, Mathf.SmoothStep(0.0f, 1.0f, Mathf.Clamp01(Elapsed / Seconds)));
        }

        private CityStreamer _city;
        private readonly List<Moving> _moving = new List<Moving>();
        private readonly List<BalconyDoor> _doors = new List<BalconyDoor>();

        /// <summary>How many doors are on their way or being built back in (for tests).</summary>
        public int Count => _moving.Count;

        /// <summary>The stand-in of a door that is moving and how far open it is, or null while the chunk draws it (for tests and captures).</summary>
        public Transform StandInOf(int building, int unit, int row, out float openShare)
        {
            Moving door = Find(BalconyDoorState.Key(building, unit, row));
            openShare = door != null ? door.Share : 0.0f;
            return door != null && !door.InTheChunk ? door.Root : null;
        }

        public static BalconyDoorSlides Of(CityStreamer city) =>
            city.TryGetComponent(out BalconyDoorSlides slides) ? slides : city.gameObject.AddComponent<BalconyDoorSlides>();

        private void Awake()
        {
            _city = GetComponent<CityStreamer>();
        }

        private void OnEnable()
        {
            BalconyDoorState.Shared.Mover = this;
            _city.ChunkShown += OnChunkShown;
        }

        private void OnDisable()
        {
            if (ReferenceEquals(BalconyDoorState.Shared.Mover, this))
            {
                BalconyDoorState.Shared.Mover = null;
            }
            _city.ChunkShown -= OnChunkShown;
            for (int i = _moving.Count - 1; i >= 0; i--)
            {
                LetGo(i);
            }
        }

        bool IBalconyDoorMover.Shows(int building, int unit, int row)
        {
            CityWorld world = _city.World;
            if (world == null || building < 0 || building >= world.BuildingCount)
            {
                return false;
            }
            BuildingSite site = world.Building(building);
            Transform eye = Camera.main != null ? Camera.main.transform : null;
            if (eye == null || !_city.IsShownInFull(new Vector2Int(site.OwnerChunkX, site.OwnerChunkY)) || !TryDoor(world, site, unit, row, out BalconyDoor door))
            {
                return false;
            }
            BalconyDoors.InWorld(site, door, out Vector3 corner, out _, out _);
            return (corner - eye.position).sqrMagnitude <= SeenMetres * SeenMetres;
        }

        void IBalconyDoorMover.Moved(int building, int unit, int row, bool open)
        {
            long key = BalconyDoorState.Key(building, unit, row);
            Moving door = Find(key);
            if (door == null)
            {
                BuildingSite site = _city.World.Building(building);
                TryDoor(_city.World, site, unit, row, out BalconyDoor plan);
                door = new Moving
                {
                    Key = key, Chunk = new Vector2Int(site.OwnerChunkX, site.OwnerChunkY), InTheChunk = true,
                    Seconds = plan.Kind == BalconyDoorKind.Sliding ? SlideSeconds : SwingSeconds, From = open ? 0.0f : 1.0f,
                };
                Make(door, site, plan);
                _moving.Add(door);
            }
            else
            {
                door.From = door.Share;   // turned back on its way, from where it is
            }
            door.To = open ? 1.0f : 0.0f;
            door.Elapsed = 0.0f;
            door.WaitingSince = Time.realtimeSinceStartup;
            door.Arrived = false;
            Place(door);
        }

        private Moving Find(long key)
        {
            foreach (Moving door in _moving)
            {
                if (door.Key == key)
                {
                    return door;
                }
            }
            return null;
        }

        private bool TryDoor(CityWorld world, BuildingSite site, int unit, int row, out BalconyDoor door)
        {
            WindowPlan plan = WindowPlan.For(world, site);
            BalconyDoors.For(site, plan, _doors);
            Footbridges.DoorsOf(world, site, plan, _doors);
            int at = BalconyDoors.Find(_doors, unit, row);
            door = at >= 0 ? _doors[at] : default;
            return at >= 0 && door.Opens && door.Kind != BalconyDoorKind.Opening;
        }

        /// <summary>A chunk has come on screen; <paramref name="without"/>: the doors it was built without, because they were moving (null: none).</summary>
        private void OnChunkShown(Vector2Int chunk, long[] without)
        {
            for (int i = _moving.Count - 1; i >= 0; i--)
            {
                Moving door = _moving[i];
                if (door.Chunk != chunk)
                {
                    continue;
                }
                door.InTheChunk = without == null || System.Array.IndexOf(without, door.Key) < 0;
                if (door.InTheChunk && door.Arrived)
                {
                    LetGo(i);   // built in where it stands: nothing is seen to change
                    continue;
                }
                Place(door);
            }
        }

        private void Update()
        {
            for (int i = _moving.Count - 1; i >= 0; i--)
            {
                Moving door = _moving[i];
                if (Time.realtimeSinceStartup - door.WaitingSince > GiveUpSeconds || !_city.IsShownInFull(door.Chunk))
                {
                    LetGo(i);
                    continue;
                }
                if (door.InTheChunk || door.Arrived)
                {
                    continue;
                }
                door.Elapsed += Time.deltaTime;
                Place(door);
                if (door.Elapsed >= door.Seconds)
                {
                    door.Arrived = true;
                    door.WaitingSince = Time.realtimeSinceStartup;
                    BalconyDoorState.Shared.Settle(door.Key);   // its chunk is built again with it there
                }
            }
        }

        private static void Place(Moving door)
        {
            if (door.Root == null)
            {
                return;
            }
            door.Root.gameObject.SetActive(!door.InTheChunk);
            foreach ((Transform leaf, CityMeshBuilder.BalconyLeafMotion motion) in door.Leaves)
            {
                motion.At(door.Share, out Vector3 position, out Quaternion rotation);
                leaf.localPosition = position;
                leaf.localRotation = rotation;
            }
        }

        private void LetGo(int index)
        {
            Moving door = _moving[index];
            _moving.RemoveAt(index);
            if (!door.Arrived)
            {
                BalconyDoorState.Shared.Settle(door.Key);
            }
            if (door.Root != null)
            {
                foreach (MeshFilter filter in door.Root.GetComponentsInChildren<MeshFilter>(true))
                {
                    Destroy(filter.sharedMesh);
                }
                Destroy(door.Root.gameObject);
            }
        }

        /// <summary>The door's moving panels as objects, each drawn shut in the building's own frame: frame, glass, and what shots have done to it.</summary>
        private void Make(Moving door, BuildingSite site, in BalconyDoor plan)
        {
            door.Root = new GameObject("Moving balcony door").transform;
            door.Root.gameObject.layer = gameObject.layer;
            door.Root.SetParent(transform, false);
            door.Root.SetPositionAndRotation(new Vector3((float)site.CentreX, 0.0f, (float)site.CentreZ),
                Quaternion.LookRotation(new Vector3(-(float)site.AxisZ, 0.0f, (float)site.AxisX), Vector3.up));
            for (int panel = 0; panel < 2; panel++)
            {
                MeshBuffer frame = new MeshBuffer(), glass = new MeshBuffer(), cracked = new MeshBuffer(), cracks = new MeshBuffer();
                if (!CityMeshBuilder.BuildBalconyLeaf(_city.World, site, plan, panel, _city.Damage, frame, glass, cracked, cracks, out CityMeshBuilder.BalconyLeafMotion motion))
                {
                    continue;
                }
                Transform leaf = new GameObject("Panel").transform;
                leaf.gameObject.layer = gameObject.layer;
                leaf.SetParent(door.Root, false);
                Part(leaf, "Frame", frame, _city.StructureMaterial);
                Part(leaf, "Glass", glass, _city.DarkGlassMaterial);
                Part(leaf, "Cracked", cracked, _city.CrackedGlassMaterial);
                Part(leaf, "Cracks", cracks, _city.CrackDecalMaterial);
                door.Leaves.Add((leaf, motion));
            }
        }

        private static void Part(Transform leaf, string name, MeshBuffer buffer, Material material)
        {
            if (buffer.IsEmpty)
            {
                return;
            }
            var part = new GameObject(name) { layer = leaf.gameObject.layer };
            part.transform.SetParent(leaf, false);
            part.AddComponent<MeshFilter>().sharedMesh = StoreyDetailStreamer.MeshOf(buffer, "Balcony door " + name);
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
