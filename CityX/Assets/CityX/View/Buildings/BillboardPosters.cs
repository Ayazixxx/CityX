using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE PICTURES ON THE ROOF BILLBOARDS NEAR THE VIEWER (RoofBillboard.Poster; AdvertArt): a board that carries one of the game's
    /// adverts is painted its plain ground colour in the chunk's mesh, and the picture is hung on it here, on the boards within sight.
    /// By night a floodlit board's picture glows a little, on a building with power; the others go dark with the rest.
    /// On the city's streamer, which makes it as it wakes.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class BillboardPosters : MonoBehaviour
    {
        /// <summary>A board has its picture when its building's chunk comes within this many chunks of the viewer's, and loses it beyond the second.</summary>
        public const int ShowChunks = 12, DropChunks = 14;

        /// <summary>The picture hangs this far in front of the board's paint (proud of the floodlights' wash on it).</summary>
        private const float Proud = 0.06f;

        private const float LookSeconds = 0.5f;

        private sealed class Hung
        {
            public GameObject Panel;
            public MeshRenderer Renderer;
            public int ChunkX, ChunkY, Poster;
            public bool Floodlit;
            public BuildingSite Site;
        }

        private CityStreamer _city;
        private readonly Dictionary<int, Hung> _hung = new Dictionary<int, Hung>();
        private readonly Dictionary<int, bool> _carries = new Dictionary<int, bool>();
        private readonly List<int> _gone = new List<int>();
        private Transform _root;
        private float _lookAt;
        private int _atX = int.MinValue, _atY = int.MinValue;
        private bool _night;

        /// <summary>How many boards have their picture hung now (for tests).</summary>
        public int HungCount => _hung.Count;

        public static BillboardPosters Of(CityStreamer city)
        {
            return city.TryGetComponent(out BillboardPosters posters) ? posters : city.gameObject.AddComponent<BillboardPosters>();
        }

        /// <summary>The picture hung on a building's board, or null (for tests).</summary>
        public GameObject PanelOf(int building) => _hung.TryGetValue(building, out Hung hung) ? hung.Panel : null;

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
                Look(viewer.position, EntranceLighting.IsLitAt(DayNightCycle.Daylight));
            }
        }

        /// <summary>
        /// Hangs the pictures of the boards near <paramref name="viewer"/>, takes down those left behind, and sets each to the day or the
        /// night. Public so a test can say where and when.
        /// </summary>
        public void Look(Vector3 viewer, bool night)
        {
            if (_city == null)
            {
                _city = GetComponent<CityStreamer>();
            }
            CityWorld world = _city.World;
            int cx = PlanWorld.ChunkOf(viewer.x), cy = PlanWorld.ChunkOf(viewer.z);
            if (cx != _atX || cy != _atY)
            {
                _atX = cx;
                _atY = cy;
                _gone.Clear();
                foreach (KeyValuePair<int, Hung> pair in _hung)
                {
                    if (Mathf.Abs(pair.Value.ChunkX - cx) > DropChunks || Mathf.Abs(pair.Value.ChunkY - cy) > DropChunks)
                    {
                        _gone.Add(pair.Key);
                    }
                }
                foreach (int id in _gone)
                {
                    Destroy(_hung[id].Panel);
                    _hung.Remove(id);
                }
                for (int x = cx - ShowChunks; x <= cx + ShowChunks; x++)
                {
                    for (int y = cy - ShowChunks; y <= cy + ShowChunks; y++)
                    {
                        foreach (int id in world.Plan.BuildingsOwnedBy(x, y))
                        {
                            if (_hung.ContainsKey(id))
                            {
                                continue;
                            }
                            // (Whether a building's board carries a picture is worked out once: most buildings have no board.)
                            if (!_carries.TryGetValue(id, out bool carries))
                            {
                                _carries[id] = carries = RoofBillboards.For(world.Building(id)).Poster != 0;
                            }
                            if (carries)
                            {
                                Hang(world.Building(id), x, y);
                            }
                        }
                    }
                }
                _night = !night;   // every picture is set again below
            }
            if (night != _night)
            {
                _night = night;
                foreach (Hung hung in _hung.Values)
                {
                    bool glowing = night && hung.Floodlit && PowerGrid.IsOn(hung.Site);
                    Material material = AdvertArt.Material(hung.Poster, glowing);
                    if (hung.Renderer.sharedMaterial != material)
                    {
                        hung.Renderer.sharedMaterial = material;
                    }
                }
            }
        }

        private void Hang(BuildingSite site, int chunkX, int chunkY)
        {
            RoofBillboard board = RoofBillboards.For(site);
            if (_root == null)
            {
                _root = new GameObject("Billboard posters").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            }
            // The building's own frame, as its mesh stands: its middle, its roof, turned as it is.
            var frame = new GameObject($"Poster of building {site.Id}");
            frame.transform.SetParent(_root, false);
            frame.transform.SetPositionAndRotation(new Vector3((float)site.CentreX, site.BaseHeight + site.Params.Height, (float)site.CentreZ),
                Quaternion.Euler(0.0f, CityMeshBuilder.YawDegreesOf(site), 0.0f));
            RoofBillboards.PosterSize(board, out float width, out float height);
            GameObject panel = AdvertArt.Hang("Picture", frame.transform, RoofBillboards.FaceMiddle(site, board) + Vector3.forward * Proud, Vector3.forward, width, height, board.Poster);
            if (panel == null)
            {
                Destroy(frame);
                return;
            }
            _hung[site.Id] = new Hung
            {
                Panel = frame, Renderer = panel.GetComponent<MeshRenderer>(), ChunkX = chunkX, ChunkY = chunkY, Poster = board.Poster, Floodlit = board.Floodlit, Site = site,
            };
        }

        private void OnDestroy()
        {
            foreach (Hung hung in _hung.Values)
            {
                if (hung.Panel != null) Destroy(hung.Panel);
            }
            _hung.Clear();
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
