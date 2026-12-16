using CityX.Character;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A BRICK OR A ROCK (docs/BRICK_AND_ROCK.md; owner, 2026-11-27: "a brick you can click to bash into someone or hold right click to aim and
    /// click throw it", "a large rock ... that works the same way"). Carried raised in the right fist as a bottle is, swung as a one-handed club
    /// (the sword's own swings, SoulsSwordCombat), and from right-click held thrown at the crosshair on a click: the body's
    /// <see cref="BottleThrower"/> plays the arm and tells the other players, as for a bottle. Unlike a bottle it never breaks: thrown, it hits
    /// what it meets and then lies there as an item anyone may pick up again (<see cref="ThrownBottle.LandsAsItem"/>).
    ///
    /// Its look and numbers are its <see cref="StoneShape"/>, by the same id.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ThrowingStone : MonoBehaviour, IEquippableItem, IEquippableWeapon, ISwordBlade, IRaisedCarry, IAimedThrow, ICosmeticMountable,
        IHandGripStyle
    {
        public const float MeleeCooldownSecondsConst = 0.5f;

        [SerializeField] private string _itemId = ThrowingStoneKinds.Brick;

        [Tooltip("What it is in the air, thrown (ThrowingStoneBuilder).")]
        public GameObject ThrownPrefab;

        public string ItemId => _itemId;

        /// <summary>Set by the prefab builder.</summary>
        public void SetItemId(string itemId) => _itemId = itemId;

        private StoneShape Shape => StoneShape.For(_itemId) ?? StoneShape.For(ThrowingStoneKinds.Brick);

        private bool _equipped;
        private bool _throwing;
        private Rigidbody _rigidbody;
        private readonly GroundPickup _pickup = new GroundPickup();
        private GameObject _holder;
        private SoulsSwordCombat _souls;
        private BottleThrower _thrower;
        private Vector3 _aimPoint;

        public string CarryMotion => RaisedCarry.MotionPath;

        public string CarryClip => RaisedCarry.Clip;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            if (!_equipped && _pickup.Player != null)
            {
                TryPickup(_pickup.Player, InteractKey.Tapped);
            }
        }

        private void OnTriggerEnter(Collider other) => _pickup.Entered(other);

        private void OnTriggerExit(Collider other) => _pickup.Left(other);

        /// <summary>One lying where a builder put it, picked up with E (BottleWeapon.TryPickup's reason for the flag).</summary>
        public bool TryPickup(Transform player, bool ePressed)
        {
            return ePressed && InteractionReach.CanReach(transform.position, player, BottleWeapon.InteractRange, BottleWeapon.LookDotThreshold, out _)
                && GroundPickup.Take(player, gameObject, _itemId, GetInstanceData());
        }

        // ---- the club ----

        public Vector3 BladeBaseWorld => transform.position;

        public Vector3 BladeTipWorld => transform.TransformPoint(Shape.Tip);

        public bool IsOneHanded => true;

        public float GetMeleeDamage() => Shape.SwingDamage;

        public float MeleeCooldownSeconds => MeleeCooldownSecondsConst;

        public string MovesetId => ComboChain.Sword;

        public ComboStage? HeavyStage => CombatTuning.SwordHeavyAttack;

        /// <summary>A brick or a rock takes no wear.</summary>
        public void RegisterLandedMeleeHit()
        {
        }

        // ---- the fingers (IHandGripStyle) ----

        public FingerAmounts StrongHandGrip
        {
            get
            {
                StoneShape shape = Shape;
                return new FingerAmounts(shape.Fingers, shape.Fingers, shape.Fingers, shape.Fingers, shape.Thumb, shape.ThumbTurn);
            }
        }

        public FingerAmounts SupportHandGrip => FingerAmounts.Wrap(1.0f);

        // ---- the throw ----

        public bool CanThrow() => true;

        public float ThrowSpeed => Shape.ThrowSpeed;

        public bool IsThrowing => _throwing;

        public void SetAiming(GameObject player, bool aiming)
        {
            if (_thrower != null && !_throwing)
            {
                _thrower.Aim(aiming);
            }
        }

        /// <summary>A click from the aim: the arm comes forward and it leaves the hand at the throw's release, toward where the crosshair pointed.</summary>
        public void Throw(GameObject player, Vector3 origin, Vector3 direction)
        {
            if (_throwing)
            {
                return;
            }
            _holder = player;
            _aimPoint = origin + direction.normalized * BottleWeapon.AimMetres;
            if (_thrower == null)
            {
                LetGo();
                return;
            }
            _throwing = true;
            _thrower.Driver.Released += LetGo;
            if (!_thrower.BeginThrow())
            {
                _thrower.Driver.Released -= LetGo;
                _throwing = false;
            }
        }

        /// <summary>The hand lets go: it flies from its own middle as it lay in the hand, and is gone from the hand and the inventory.</summary>
        private void LetGo()
        {
            if (_thrower != null)
            {
                _thrower.Driver.Released -= LetGo;
            }
            _throwing = false;
            GameObject player = _holder;
            if (player == null)
            {
                return;
            }
            StoneShape shape = Shape;
            Vector3 from = transform.TransformPoint(shape.Centre);
            Vector3 way = _aimPoint - from;
            way = way.sqrMagnitude > 1e-6f ? way.normalized : player.transform.forward;
            if (_thrower != null)
            {
                _thrower.Throw(ThrownPrefab, _itemId, BottleWeapon.DurabilityState.Intact, from, transform.rotation, way * shape.ThrowSpeed, shape.ThrowDamage);
            }
            else
            {
                var vitals = player.GetComponent<PlayerVitals>();
                ThrownBottle.Spawn(ThrownPrefab, from, transform.rotation, way * shape.ThrowSpeed, vitals != null ? vitals.MeleePower : 0,
                    player.GetComponentsInChildren<Collider>(), vitals != null ? vitals.Stats.Effect(StatId.ArmorPenetration) : 0.0f, player, false,
                    0, shape.ThrowDamage);
            }
            Release(player);
            var inventory = player.GetComponent<Inventory>();
            inventory?.ClearEquipSlotWithoutReturning(inventory.ActiveWeaponSlot);
            Destroy(gameObject);
        }

        // ---- in the hand ----

        public void OnEquip(GameObject player, ItemInstanceData instanceData)
        {
            Hold(player);
            _holder = player;
            _equipped = true;
            var melee = player.GetComponent<MeleeAttacker>();
            if (melee != null)
            {
                melee.EquippedWeapon = this;
            }
            _souls = player.GetComponent<SoulsSwordCombat>();
            if (_souls == null)
            {
                _souls = player.AddComponent<SoulsSwordCombat>();
            }
            _souls.Equip(this);
            _thrower = player.GetComponent<BottleThrower>();
        }

        public void OnUnequip(GameObject player)
        {
            if (_thrower != null)
            {
                _thrower.Driver.Released -= LetGo;
                _thrower.Driver.Stop();
            }
            Release(player);
            Destroy(gameObject);
        }

        private void Release(GameObject player)
        {
            var melee = player.GetComponent<MeleeAttacker>();
            if (melee != null && ReferenceEquals(melee.EquippedWeapon, this))
            {
                melee.EquippedWeapon = null;
            }
            if (_souls != null)
            {
                _souls.Unequip(this);
            }
        }

        private void Hold(GameObject body)
        {
            var animator = body.GetComponentInChildren<Animator>();
            Transform hand = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand != null)
            {
                transform.SetParent(hand, false);
                transform.localPosition = BottleWeapon.HoldPosition;
                transform.localRotation = BottleWeapon.HoldRotation;
            }
            if (_rigidbody == null)
            {
                _rigidbody = GetComponent<Rigidbody>();
            }
            _rigidbody.isKinematic = true;
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }
        }

        public void MountCosmetic(GameObject body)
        {
            Hold(body);
        }

        public void UnmountCosmetic(GameObject body)
        {
        }

        public void SetCosmeticActive(bool active)
        {
        }

        public ItemInstanceData GetInstanceData() => ItemInstanceData.None;
    }
}
