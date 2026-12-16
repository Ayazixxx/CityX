using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A BOTTLE IN THE AIR (docs/GLASS_BOTTLE.md): it leaves the hand as it lay in it, turning end over end, and whatever it first touches
    /// (a body, a wall, the ground, anything) it shatters on, whole: nothing is left to pick up (owner, 2026-11-23: "when thrown the whole
    /// thing shatters it doesnt leave a half you can pick up"). A body it hits is hurt; a window it hits is taken out. Another player's
    /// thrown bottle is flown here as a copy that shatters the same way and hurts nothing (<see cref="Harmless"/>): the thrower's machine
    /// dealt the blow.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ThrownBottle : MonoBehaviour
    {

        /// <summary>The impact speed, in m/s, a bottle needs to break a pane rather than only itself.</summary>
        public const float MinGlassBreakSpeed = 4.0f;

        /// <summary>How fast it turns end over end, turns a second: a thrown bottle is seen to tumble.</summary>
        public const float TumblesPerSecond = 2.2f;

        [Tooltip("The bottle as it may be thrown, in BottleWeapon.DurabilityState's order: whole, broken, down to its neck (BottleBuilder).")]
        public GameObject[] StageVisuals = new GameObject[0];

        [Tooltip("The bottle's own pieces (BottleShatter), made where it breaks.")]
        public GameObject ShatterPrefab;

        [Tooltip("Where the pieces are made from, if not this: a full drink's model stands on its base, its pieces are made about its neck.")]
        public Transform ShatterAt;

        [Tooltip("A full drink: it splashes this colour where it lands (docs/PHIZZ_CAN.md).")]
        public bool Splashes;

        public Color SplashColour = Color.white;

        [Tooltip("A full bottle: the floor under where it bursts is left stained, drying away within a minute (DrinkStains).")]
        public bool Stains;

        [Tooltip("What is left where it lands, if anything (a can bursts open and lies there empty).")]
        public GameObject LeftBehind;

        [Tooltip("A brick or a rock (ThrowingStone): it does not break but lands as this item, lying where it fell for anyone to pick up.")]
        public string LandsAsItem;

        /// <summary>How much of its speed a thrown brick keeps off what it hit, as it falls away to lie there.</summary>
        public const float KeptOffAHit = 0.3f;

        /// <summary>How hard a drink splashes where it lands (BloodBurst's strength: a heavy blow's).</summary>
        public const float SplashStrength = 1.8f;
        public AudioClip ImpactCharacterSound;
        public AudioClip ImpactTerrainSound;

        private Rigidbody _rigidbody;
        private int _throwerStrength;

        /// <summary>Who threw it: named with its blows, so the thrower sees their damage (DamageDealt).</summary>
        private GameObject _striker;
        private float _penetration;
        private bool _consumed;
        private Vector3 _velocity;
        private float _damage;
        private float _reachesTo = float.PositiveInfinity;

        /// <summary>A copy of another player's throw: it breaks and hurts nothing.</summary>
        public bool Harmless { get; private set; }

        /// <summary>Everything thrown and still in the air (a bat swung through one sends it back: BatDeflector).</summary>
        public static readonly System.Collections.Generic.List<ThrownBottle> Flying = new System.Collections.Generic.List<ThrownBottle>();

        /// <summary>Who threw it, as this machine holds their body.</summary>
        public GameObject Thrower => _striker;

        /// <summary>How it is going.</summary>
        public Vector3 Velocity => _rigidbody != null ? _rigidbody.linearVelocity : _velocity;

        /// <summary>A brick or a rock, sent back by a bat; glass and drinks burst on it.</summary>
        public bool IsSolid => !string.IsNullOrEmpty(LandsAsItem);

        private void OnEnable() => Flying.Add(this);

        private void OnDisable() => Flying.Remove(this);

        /// <summary>Gone from the air with nothing left of it (a bat sent it back: it flies on as the batter's own throw).</summary>
        public void Vanish()
        {
            _consumed = true;
            Destroy(gameObject);
        }

        /// <summary>Bursts here as on landing, hurting no one and leaving nothing (a bat swung through a bottle).</summary>
        public void BurstHere(Vector3 normal)
        {
            if (_consumed)
            {
                return;
            }
            _consumed = true;
            Transform pieces = ShatterAt != null ? ShatterAt : transform;
            BottleShatter.Spawn(ShatterPrefab, pieces.position, pieces.rotation, _velocity, normal, float.NegativeInfinity, _reachesTo);
            if (Splashes)
            {
                BloodBurst.Splash(transform.position, normal, SplashStrength, SplashColour);
            }
            if (ImpactTerrainSound != null)
            {
                AudioSource.PlayClipAtPoint(ImpactTerrainSound, transform.position);
            }
            Shattered?.Invoke(transform.position);
            Destroy(gameObject);
        }

        /// <summary>Raised as it shatters, with where.</summary>
        public event System.Action<Vector3> Shattered;

        /// <summary>
        /// A bottle leaves <paramref name="origin"/> turned as <paramref name="rotation"/> (as the hand held it), going at
        /// <paramref name="velocity"/> and tumbling forward over itself.
        /// </summary>
        public static ThrownBottle Spawn(GameObject prefab, Vector3 origin, Quaternion rotation, Vector3 velocity,
            int throwerStrength, Collider[] ignoreColliders, float penetration = 0.0f, GameObject striker = null, bool harmless = false,
            int stage = 0, float damage = BottleWeapon.IntactThrowDamage, float reachesTo = float.PositiveInfinity)
        {
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = Instantiate(prefab, origin, rotation);
            var thrown = instance.GetComponent<ThrownBottle>();
            if (thrown == null)
            {
                return null;
            }

            thrown._throwerStrength = throwerStrength;
            thrown._striker = striker;
            thrown._penetration = ArmourRules.Sane(penetration);
            thrown.Harmless = harmless;
            thrown._damage = damage;
            thrown._reachesTo = reachesTo;
            for (int i = 0; i < thrown.StageVisuals.Length; i++)
            {
                if (thrown.StageVisuals[i] != null)
                {
                    thrown.StageVisuals[i].SetActive(i == Mathf.Clamp(stage, 0, thrown.StageVisuals.Length - 1));
                }
            }
            // GetComponent RATHER THAN THE CACHED FIELD: Awake() has not necessarily run yet on a clone made from an inactive prefab.
            if (thrown._rigidbody == null)
            {
                thrown._rigidbody = instance.GetComponent<Rigidbody>();
            }
            thrown._rigidbody.linearVelocity = velocity;
            thrown._velocity = velocity;
            Vector3 over = Vector3.Cross(Vector3.up, velocity);
            if (over.sqrMagnitude > 1e-6f)
            {
                thrown._rigidbody.maxAngularVelocity = TumblesPerSecond * Mathf.PI * 2.0f * 1.5f;
                thrown._rigidbody.angularVelocity = over.normalized * (TumblesPerSecond * Mathf.PI * 2.0f);
            }

            if (ignoreColliders != null)
            {
                foreach (Collider own in instance.GetComponentsInChildren<Collider>())
                {
                    foreach (Collider ignore in ignoreColliders)
                    {
                        if (ignore != null)
                        {
                            Physics.IgnoreCollision(own, ignore);
                        }
                    }
                }
            }

            return thrown;
        }

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            // What it was doing just before it hit: by the time a collision is told of, the body has already bounced.
            if (!_consumed && _rigidbody != null)
            {
                _velocity = _rigidbody.linearVelocity;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_consumed)
            {
                return;
            }
            _consumed = true;

            Vector3 point = transform.position;
            Vector3 normal = Vector3.up;
            if (collision.contactCount > 0)
            {
                ContactPoint contact = collision.GetContact(0);
                point = contact.point;
                normal = contact.normal;
            }

            var target = collision.collider.GetComponentInParent<IDamageable>();
            bool hitCharacter = target != null && target.IsAlive;

            // A thrown bottle goes through a window: a heavy blow, straight into the pane, so it is taken out at once (a thrown brick in The
            // Last of Us Part II is the model). A lob that only bumps the glass breaks itself alone.
            if (!Harmless && collision.relativeVelocity.magnitude >= MinGlassBreakSpeed)
            {
                var breakable = collision.collider.GetComponentInParent<CityX.World.IBreakableSurface>();
                breakable?.TakeBlow(point, -normal, CityX.World.BlowStrength.Heavy);
            }

            Transform pieces = ShatterAt != null ? ShatterAt : transform;
            BottleShatter.Spawn(ShatterPrefab, pieces.position, pieces.rotation, _velocity, normal, float.NegativeInfinity, _reachesTo);
            if (Splashes)
            {
                BloodBurst.Splash(point, normal, SplashStrength, SplashColour);
            }
            if (Stains)
            {
                DrinkStains.Leave(point, _velocity, transform);
            }
            if (LeftBehind != null)
            {
                GameObject left = Instantiate(LeftBehind, transform.position, transform.rotation);
                var body = left.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.linearVelocity = Vector3.Reflect(_velocity, normal) * 0.25f;
                }
            }
            AudioClip sound = hitCharacter ? ImpactCharacterSound : ImpactTerrainSound;
            if (sound != null)
            {
                AudioSource.PlayClipAtPoint(sound, point);
            }

            if (hitCharacter && !Harmless)
            {
                float damage = CombatTuning.DamageFor(_damage, _throwerStrength);
                DamageContext.Strike(target, damage, transform.position, CombatTuning.HitstunSeconds, DamageKind.Physical, _penetration, null, _striker);
            }

            if (!string.IsNullOrEmpty(LandsAsItem) && !Harmless)
            {
                // The thrower's machine lays it down, shared: every other machine is told of it and shows it there (their copy of the throw
                // only flies), and the server gives it to the first player to take it (DroppedItems).
                DroppedItems.Shared.Drop(new ItemDrop
                {
                    ItemId = LandsAsItem,
                    Position = transform.position,
                    Rotation = transform.rotation,
                    Velocity = Vector3.Reflect(_velocity, normal) * KeptOffAHit,
                    Spin = _rigidbody != null ? _rigidbody.angularVelocity * KeptOffAHit : Vector3.zero,
                }, PlayerBodies.IsPlayer(_striker), _striker);
            }
            Shattered?.Invoke(point);
            Destroy(gameObject);
        }
    }
}
