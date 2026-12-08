using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// Where the tutorial house stands (docs/OLD_GUYS_HOUSE.md): builds it under this transform (OldGuysHouseBuilder), sets the weapons down where the
    /// plan puts them, and puts the one intruder in Old Guy's bedroom once this machine's player gets in. In the city the streamer moves it onto
    /// the land the plan keeps for it beside the spawn (<see cref="PlaceOn"/>, Plan.TutorialLot). The weapons are this machine's own (the tutorial
    /// is played alone), held exactly where they were set down until picked up with E.
    /// </summary>
    public sealed class OldGuysHouseSite : MonoBehaviour
    {
        [Tooltip("The city's wall material (CityConcrete): every surface of the house is tinted in it.")]
        public Material Structure;

        [Tooltip("See-through window glass.")]
        public Material Glass;

        [Tooltip("The city's glass shards (GlassShardsBuilder): a shattered pane's pieces are drawn in their material.")]
        public GameObject ShardPrefab;

        [Tooltip("A pane cracking, and shattering: one picked at random each time.")]
        public AudioClip[] CrackSounds;

        public AudioClip[] BreakSounds;

        [Tooltip("The intruder upstairs: a hobo with a machete, one prefab for each of HoboKinds.Looks (owner, 2026-11-30: \"change the one inside the " +
                 "tutorial house to a hostile hobo\"; a swordsman until then, who was only ever a test enemy).")]
        public GameObject[] IntruderPrefabs = new GameObject[0];

        /// <summary>What the intruder carries (one of HoboKinds.Weapons): the nearest to the sword the swordsman had.</summary>
        public const string IntruderWeapon = "machete";

        public bool PlaceItems = true;

        public bool SpawnIntruder = true;

        [Tooltip("How far outside the walls this machine's player may be when the intruder is put down: he waits until they get in, so the " +
                 "bodies on the driveway are the player's and Old Guy's alone. In a session he is spawned for everyone, run by that player's " +
                 "machine (EnemyNetwork), which lets a player put an enemy down only near themselves.")]
        public float IntruderWakeMargin = 1.0f;

        [Tooltip("How far below the floor the footing under the lot reaches (set from the ground under it when placed in the city).")]
        public float FootingDepth;

        public GameObject Built { get; private set; }

        /// <summary>The intruder put down on this machine alone (null in a session, where the server spawns him, or before he is due).</summary>
        public GameObject Intruder { get; private set; }

        /// <summary>The weapons set down, by item id.</summary>
        public readonly Dictionary<string, DroppedItem> Items = new Dictionary<string, DroppedItem>();

        private bool _intruderDue;
        private Transform _player;

        /// <summary>The footing reaches this far under the lowest ground, so its foot is never seen.</summary>
        private const float FootingIntoGround = 0.3f;

        private void Start()
        {
            Build();
        }

        /// <summary>
        /// Stands the house on its land in the city: the frame's origin at the floor's height, turned so its front faces the street. Built afresh if it
        /// was already built somewhere else (a new world seed).
        /// </summary>
        public void PlaceOn(in TutorialLot lot)
        {
            bool wasBuilt = Built != null;
            Clear();
            transform.SetPositionAndRotation(new Vector3((float)lot.OriginX, (float)lot.FloorHeight, (float)lot.OriginZ),
                Quaternion.Euler(0.0f, Mathf.Atan2((float)-lot.AxisZ, (float)lot.AxisX) * Mathf.Rad2Deg, 0.0f));
            FootingDepth = (float)(lot.FloorHeight - lot.LowestGround) + FootingIntoGround;
            if (wasBuilt)
            {
                Build();
            }
        }

        public void Build()
        {
            if (Built != null)
            {
                return;
            }
            MeshRenderer shards = ShardPrefab != null ? ShardPrefab.GetComponentInChildren<MeshRenderer>(true) : null;
            var materials = new OldGuysHouseBuilder.Materials { Structure = Structure, Glass = Glass, Shards = shards != null ? shards.sharedMaterial : null };
            Built = OldGuysHouseBuilder.Build(transform, materials, FootingDepth);
            CityStreamer city = Object.FindFirstObjectByType<CityStreamer>();
            Material holes = city != null ? city.CrackDecalMaterial : null;
            foreach (HousePane pane in Built.GetComponentsInChildren<HousePane>())
            {
                pane.HoleMaterial = holes;
                pane.CrackSounds = CrackSounds;
                pane.BreakSounds = BreakSounds;
            }
            ApplyPower(TutorialHousePower.Shared.IsOn);
            WarmTheIntruder();
            Physics.SyncTransforms();
            if (PlaceItems)
            {
                foreach (OldGuysHouse.ItemSpot spot in OldGuysHouse.Items)
                {
                    var drop = new ItemDrop
                    {
                        ItemId = spot.ItemId,
                        Data = ItemInstanceData.None,
                        Position = transform.TransformPoint(spot.Position),
                        Rotation = transform.rotation * Quaternion.Euler(spot.Euler),
                        Placed = true,
                    };
                    DroppedItem item = DroppedItems.Shared.Drop(drop, false);
                    if (item != null)
                    {
                        Items[spot.ItemId] = item;
                    }
                }
            }
            _intruderDue = SpawnIntruder && IntruderPrefabs.Length > 0;
        }

        private void Update()
        {
            if (!_intruderDue)
            {
                return;
            }
            if (_player == null)
            {
                PlayerInputReader reader = FindFirstObjectByType<PlayerInputReader>();
                if (reader == null)
                {
                    return;
                }
                _player = reader.transform;
            }
            if (OldGuysHouse.WithinWalls(transform.InverseTransformPoint(_player.position), IntruderWakeMargin))
            {
                PutDownIntruder();
            }
        }

        private void OnEnable()
        {
            TutorialHousePower.Shared.Changed += ApplyPower;
        }

        private void OnDisable()
        {
            TutorialHousePower.Shared.Changed -= ApplyPower;
        }

        /// <summary>The house's lamps follow its power (TutorialHousePower): dark until the fuse box's lever is thrown, then lit.</summary>
        private void ApplyPower(bool on)
        {
            if (Built == null)
            {
                return;
            }
            foreach (Light light in Built.GetComponentsInChildren<Light>(true))
            {
                light.enabled = on;
            }
        }

        /// <summary>The intruder has been made once already this session, so his first real spawn is a warm one (for tests).</summary>
        public static bool IntruderWarmed { get; private set; }

        /// <summary>
        /// Makes the intruder once and throws him away, while the house is built (at load, before the player is placed): his first spawn
        /// paid for his code's first run, his sword's and helmet's assets read from disk and his skin's first batching, a 40-50 ms stall in the
        /// frame the player got into the house (seen in the frame benchmark's worst frame, docs/PERFORMANCE.md); the second costs 3 ms.
        /// </summary>
        private void WarmTheIntruder()
        {
            if (IntruderWarmed || IntruderPrefabs.Length == 0 || !Application.isPlaying)
            {
                return;
            }
            IntruderWarmed = true;
            GameObject warm = Instantiate(IntruderPrefabs[0], transform.position + Vector3.down * 500.0f, Quaternion.identity);
            DestroyImmediate(warm);   // woken (Awake, OnEnable) and gone before any frame runs him
        }

        /// <summary>Whether the intruder has been put down (here, or asked of the session).</summary>
        public bool IntruderPutDown { get; private set; }

        /// <summary>
        /// The intruder in Old Guy's bedroom: in a session spawned for everyone and run by this machine, otherwise here alone. He waits there
        /// until he sees the player, and a spot marked for him makes him hostile from the start, not calm until hurt as the street's hobos are
        /// (WaitingEnemies).
        /// </summary>
        public void PutDownIntruder()
        {
            _intruderDue = false;
            IntruderPutDown = true;
            Vector3 where = transform.TransformPoint(OldGuysHouse.IntruderSpot);
            Quaternion facing = transform.rotation * Quaternion.Euler(0, OldGuysHouse.IntruderYaw, 0);
            WaitingEnemies.Mark(where);
            EnemyNetwork network = EnemyNetwork.Current;
            int look = Mathf.Min(IntruderPrefabs.Length - 1, Random.Range(0, HoboKinds.Looks.Length));
            string kind = HoboKinds.KindOf(look, System.Array.IndexOf(HoboKinds.Weapons, IntruderWeapon));
            if (network == null || !network.TrySpawn(kind, where, facing))
            {
                Intruder = Instantiate(IntruderPrefabs[look], where, facing);
                // Into the house's own scene, so he goes with it: Instantiate puts him in the active scene, which outlives an additive city.
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(Intruder, gameObject.scene);
            }
        }

        private void Clear()
        {
            foreach (DroppedItem item in Items.Values)
            {
                if (item != null)
                {
                    DroppedItems.Shared.Remove(item.Id);
                }
            }
            Items.Clear();
            if (Intruder != null)
            {
                Destroy(Intruder);
                Intruder = null;
            }
            IntruderPutDown = false;
            if (Built != null)
            {
                Destroy(Built);
                Built = null;
            }
            _intruderDue = false;
        }
    }
}
