using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE ROBOT'S ROCKET BOOSTERS (docs/SPECIES.md; owner, 2026-12-16: "rocket boosters and robotlike upgrades laser eyes or some shit"): its own ability,
    /// which comes by level (SpeciesSkills). While its key is held, fire from the feet lifts the body, off the ground or out of a fall, until the fuel is
    /// gone; standing on something fills it again. A climb of about three storeys and no more: the jetpack is what flies. Other players see the fire and
    /// hear it. The numbers are mine.
    /// </summary>
    [DefaultExecutionOrder(1000)]   // the fire leaves the feet where the body's pose has put them this frame
    public sealed class RocketBoosters : MonoBehaviour, IReplicatedAbility, IKeyedAbility
    {
        /// <summary>The events other players are sent (<see cref="AbilityEvent.Kind"/>); Burning is told again while it lasts.</summary>
        public const int Burning = 0, Out = 1;

        private const float ToldEvery = 1.0f, RemoteGraceSeconds = 2.5f;

        /// <summary>How long a full tank burns, and how long standing on something takes to fill an empty one, seconds.</summary>
        public const float FuelSeconds = 1.2f, RefuelSeconds = 3.0f;

        /// <summary>The climb it comes to, metres a second, how fast it gets there (a fall is braked as hard), and what it leaves the ground with.</summary>
        public const float ClimbSpeed = 8.0f, Lift = 45.0f, TakeOffSpeed = 3.0f;

        /// <summary>The fire at each foot: how long, and how big against the flame staff's; and how far under the ankle it starts, metres.</summary>
        private const float FlameReach = 1.3f, FlameScale = 0.3f, UnderTheAnkle = 0.12f;

        [Tooltip("Set by PlayerAbilityWiring: the jetpack's own, looping while the boosters burn.")]
        public AudioClip Sound;

        private PlayerVitals _vitals;
        private PlayerLocomotion _locomotion;
        private PlayerInputReader _reader;
        private readonly FlameStreamLook[] _flames = new FlameStreamLook[2];
        private readonly Transform[] _feet = new Transform[2];
        private AudioSource _roar;
        private float _untilTold, _remoteLeft;
        private int _keyedAt = -1;

        string IReplicatedAbility.AbilityId => Id;

        public string Id => SpeciesSkills.RocketBoosters;

        public bool FacesTheCrosshair => false;

        public event System.Action<AbilityEvent> Fired;

        public bool IsBurning { get; private set; }

        /// <summary>What is left to burn, seconds.</summary>
        public float Fuel { get; private set; } = FuelSeconds;

        private void Awake()
        {
            Bind();
        }

        /// <summary>Public and idempotent, for tests where Awake never runs.</summary>
        public void Bind()
        {
            _vitals = GetComponent<PlayerVitals>();
            _locomotion = GetComponent<PlayerLocomotion>();
            _reader = GetComponent<PlayerInputReader>();
        }

        /// <summary>The body's vertical speed a moment on with the boosters burning: up to their climb, and never slower than it was rising already.</summary>
        public static float Climb(float vertical, bool grounded, float deltaTime)
        {
            float from = grounded ? Mathf.Max(vertical, TakeOffSpeed) : vertical;
            return Mathf.Max(from, Mathf.MoveTowards(from, ClimbSpeed, Lift * deltaTime));
        }

        void IKeyedAbility.Key(bool pressed, bool held) => Tick(pressed, held, Time.deltaTime);

        /// <summary>This burn has stopped whatever fall it was lit in (or was lit on the ground).</summary>
        private bool _holdsItUp;

        /// <summary>The player's own side, a frame: lit by a press (a key still down when the fuel ran out lights nothing again).</summary>
        public void Tick(bool pressed, bool held, float deltaTime)
        {
            _keyedAt = Time.frameCount;
            bool flies = _reader != null && _reader.EquippedFlightGear != null && _reader.EquippedFlightGear.IsFlying;
            bool able = _locomotion != null && Fuel > 0.0f && !flies && (_vitals == null || !_vitals.IsDead);
            if (able && (pressed || (IsBurning && held)))
            {
                _holdsItUp &= IsBurning;
                Fuel = Mathf.Max(0.0f, Fuel - deltaTime);
                // Set before PlayerLocomotion integrates the frame, whose gravity is added back here (as FlightGear does).
                float gravity = _locomotion.Gravity * _locomotion.GravityScale * deltaTime;
                float climb = Climb(_locomotion.VerticalVelocity, _locomotion.IsGrounded, deltaTime);
                _locomotion.SetVerticalVelocity(climb + gravity);
                if (!_holdsItUp && climb >= 0.0f && _vitals != null)
                {
                    _holdsItUp = true;
                    _vitals.FallBrokenAt(transform.position.y);   // the fall up to here is stopped, and their own height never hurts
                }
                _untilTold -= deltaTime;
                if (!IsBurning || _untilTold <= 0.0f)
                {
                    _untilTold = ToldEvery;
                    Fired?.Invoke(new AbilityEvent(Burning, transform.position, Vector3.up));
                }
                Show(true);
                return;
            }
            GoOut();
            if (_locomotion != null && _locomotion.IsGrounded)
            {
                Fuel = Mathf.Min(FuelSeconds, Fuel + deltaTime * FuelSeconds / (RefuelSeconds * PlayerVitals.CooldownFactorOf(_vitals)));
            }
        }

        private void GoOut()
        {
            if (IsBurning)
            {
                Show(false);
                Fired?.Invoke(new AbilityEvent(Out, transform.position, Vector3.zero));
            }
        }

        public void PlayRemote(AbilityEvent evt)
        {
            _remoteLeft = evt.Kind == Burning ? RemoteGraceSeconds : 0.0f;
            Show(evt.Kind == Burning);
        }

        private void LateUpdate()
        {
            if (!IsBurning)
            {
                return;
            }
            if (_remoteLeft > 0.0f)
            {
                _remoteLeft -= Time.deltaTime;
                if (_remoteLeft <= 0.0f)
                {
                    Show(false);   // the word that it went out was lost
                }
            }
            else if (_keyedAt != Time.frameCount)
            {
                GoOut();   // something else has the body: a wall, a swing, a ragdoll
            }
            for (int i = 0; i < _flames.Length && IsBurning; i++)
            {
                if (_feet[i] != null)
                {
                    _flames[i].Aim(_feet[i].position + Vector3.down * (UnderTheAnkle * transform.lossyScale.y), Vector3.down);
                }
            }
        }

        private void OnDisable()
        {
            GoOut();
        }

        private void Show(bool burning)
        {
            if (burning == IsBurning)
            {
                return;
            }
            IsBurning = burning;
            if (burning && _roar == null)
            {
                Make();
            }
            foreach (FlameStreamLook flame in _flames)
            {
                if (flame != null && burning)
                {
                    (flame.Reach, flame.Scale) = (FlameReach * transform.lossyScale.y, FlameScale * transform.lossyScale.y);   // (grown, or shrunk)
                    flame.Run();
                }
                else if (flame != null)
                {
                    flame.Stop();
                }
            }
            if (_roar != null && burning)
            {
                _roar.Play();
            }
            else if (_roar != null)
            {
                _roar.Stop();
            }
        }

        private void Make()
        {
            var animator = GetComponentInChildren<Animator>();
            for (int i = 0; i < _flames.Length; i++)
            {
                _feet[i] = animator != null && animator.isHuman ? animator.GetBoneTransform(i == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot) : null;
                var flame = new GameObject("BoosterFlame");
                flame.transform.SetParent(transform, false);
                _flames[i] = flame.AddComponent<FlameStreamLook>();
                _flames[i].Soots = false;
            }
            _roar = gameObject.AddComponent<AudioSource>();
            (_roar.clip, _roar.loop, _roar.volume, _roar.pitch, _roar.spatialBlend, _roar.playOnAwake) = (Sound, true, 0.6f, 1.25f, 1.0f, false);
        }
    }
}
