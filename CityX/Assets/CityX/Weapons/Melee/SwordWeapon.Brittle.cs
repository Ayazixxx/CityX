using CityX.Character;
using CityX.Core;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A THING THAT SNAPS IN THE HAND (docs/PLASTIC_CUTLERY.md; owner, 2026-12-09, of plastic forks, spoons and knives: "usable weapons that
    /// snap and break after 3 hits are are rendered unusable. it still stays in your inventory though as \"broken plastic fork/spoon/knife\"",
    /// then "make them also break after 1 block"). It counts the blows it lands, and keeps the count as its state, so putting it away does
    /// not mend it; at the last of them, or the first time its guard meets a blow, its end flies off, the hand is empty, and what is left
    /// of it goes into the bag as another thing (<see cref="BrokenItemId"/>), which nothing holds.
    ///
    /// The snap itself waits for the end of the frame: it is asked for in the middle of a swing's sweep (MeleeAttacker.RegisterExternalHit)
    /// or of a blow being taken, by code that still has the blade in its hands.
    /// </summary>
    public sealed partial class SwordWeapon
    {
        /// <summary>Plastic: its blows land as <see cref="KnifeRules.PlasticDamage"/>.</summary>
        [SerializeField] private bool _plastic;

        public bool Plastic { get => _plastic; set => _plastic = value; }

        /// <summary>How many times over, in the hand of whoever holds it: a plastivore's hits harder with it.</summary>
        private float PlasticTimes => _brittleHolder != null ? SpeciesTraits.PlasticWeaponTimes(SpeciesBody.Of(_brittleHolder)) : 1.0f;

        /// <summary>How many landed blows it lasts (0: it never snaps).</summary>
        [SerializeField] private int _blowsToSnap;

        public int BlowsToSnap { get => _blowsToSnap; set => _blowsToSnap = Mathf.Max(0, value); }

        /// <summary>What is left of it, kept in the bag.</summary>
        [SerializeField] private string _brokenItemId = string.Empty;

        public string BrokenItemId { get => _brokenItemId; set => _brokenItemId = value; }

        /// <summary>The part of its model that flies off when it snaps.</summary>
        [SerializeField] private Transform _snapsOff;

        public Transform SnapsOff { get => _snapsOff; set => _snapsOff = value; }

        public bool IsBrittle => _blowsToSnap > 0;

        /// <summary>The blows it has landed so far.</summary>
        public int BlowsLanded => _blowsLanded;

        /// <summary>How long the piece that flew off lies about, seconds, how fast it leaves, and how fast it turns over.</summary>
        public const float SnappedPieceSeconds = 40.0f, SnappedPieceSpeed = 3.2f, SnappedPieceSpin = 14.0f;

        private int _blowsLanded;
        private bool _snapAsked;
        private GameObject _brittleHolder;
        private PlayerVitals _brittleGuard;

        private void TakeUpBrittle(GameObject player, ItemInstanceData data)
        {
            if (!IsBrittle)
            {
                return;
            }
            _brittleHolder = player;
            _blowsLanded = data.HasDurability ? Mathf.Clamp(data.Durability, 0, _blowsToSnap - 1) : 0;
            _brittleGuard = player.GetComponent<PlayerVitals>();
            if (_brittleGuard != null)
            {
                _brittleGuard.GuardStruck += StoppedABlow;
                _brittleGuard.Deflected += TurnedABlow;
            }
        }

        private void PutDownBrittle()
        {
            if (_brittleGuard != null)
            {
                _brittleGuard.GuardStruck -= StoppedABlow;
                _brittleGuard.Deflected -= TurnedABlow;
                _brittleGuard = null;
            }
        }

        private void LandedABrittleBlow()
        {
            if (IsBrittle && _brittleHolder != null && ++_blowsLanded >= _blowsToSnap)
            {
                _snapAsked = true;
            }
        }

        private void StoppedABlow(Vector3 from)
        {
            // (A shield raised toward the blow took it, not what the other hand holds.)
            if (_brittleGuard == null || !_brittleGuard.ShieldCovers(from))
            {
                _snapAsked = true;
            }
        }

        private void TurnedABlow(Vector3 from, DamageKind kind) => StoppedABlow(from);

        private void LateUpdate()
        {
            if (_snapAsked)
            {
                _snapAsked = false;
                Snap();
            }
        }

        /// <summary>Snaps it now: its end flies, the hand empties, and the broken thing goes into the holder's bag (or down at their feet).</summary>
        public void Snap()
        {
            GameObject player = _brittleHolder;
            if (!IsBrittle || player == null)
            {
                return;
            }
            _brittleHolder = null;
            AudioSource.PlayClipAtPoint(SnapSound.Clip, transform.position, 0.8f);
            ThrowSnappedPiece(player.transform);

            var inventory = player.GetComponent<Inventory>();
            string slot = inventory != null ? inventory.ActiveWeaponSlot : null;
            OnUnequip(player);
            if (inventory != null)
            {
                inventory.ClearEquipSlotWithoutReturning(slot);
                if (ItemRegistry.Has(_brokenItemId))
                {
                    inventory.AddOrSetDown(_brokenItemId, ItemInstanceData.None);
                }
            }
            else if (!EnemySession.IsCopy(player) && player.GetComponent<CarriedLoot>() is CarriedLoot carried
                && ItemRegistry.Has(_brokenItemId) && carried.Items.Count < CarriedLoot.Most)
            {
                // One who has a list in place of a bag (a hobo, a Plastivore): what is left goes on the end of it, to be traded or found
                // on him, on the machine that runs him (the others are sent his list). The whole one leaves the list as his hand is
                // found empty (SwordsmanBrain.Arming).
                carried.Insert(carried.Items.Count, _brokenItemId);
            }
        }

        /// <summary>The end that came off: a copy of that part of the model, loose, sent spinning ahead of the holder, and cleared away after a while.</summary>
        private void ThrowSnappedPiece(Transform holder)
        {
            if (_snapsOff == null)
            {
                return;
            }
            GameObject piece = Instantiate(_snapsOff.gameObject, _snapsOff.position, _snapsOff.rotation);
            piece.name = _snapsOff.name + " (snapped off)";
            piece.transform.localScale = _snapsOff.lossyScale;
            var filter = piece.GetComponent<MeshFilter>();
            var box = piece.AddComponent<BoxCollider>();
            if (filter != null && filter.sharedMesh != null)
            {
                box.center = filter.sharedMesh.bounds.center;
                box.size = Vector3.Max(filter.sharedMesh.bounds.size, Vector3.one * 0.01f);
            }
            var body = piece.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.linearVelocity = (holder.forward + Vector3.up * 0.8f + Random.insideUnitSphere * 0.3f).normalized * SnappedPieceSpeed;
            body.angularVelocity = Random.onUnitSphere * SnappedPieceSpin;
            foreach (Collider own in holder.GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(box, own);
            }
            Destroy(piece, SnappedPieceSeconds);
        }
    }
}
