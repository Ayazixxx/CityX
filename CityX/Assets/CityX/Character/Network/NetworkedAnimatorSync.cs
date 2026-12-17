using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Makes a remote copy of a player actually LOOK like it is walking,
    /// running, crouching, aiming, etc. -- the direct answer to the explicit
    /// ask "have our character skins and animations synced up."
    ///
    /// THE OWNER'S OWN ANIMATOR IS THE SOURCE OF TRUTH, READ NOT RE-DERIVED.
    /// PlayerLocomotion.Tick already writes Speed/MoveX/MoveZ/Grounded/etc
    /// onto this same GameObject's Animator every frame for the owner's own
    /// local body -- this component does not reimplement any locomotion
    /// logic, it just reads those same parameters back out by name and
    /// forwards them. That is also why the parameter name strings below have
    /// to stay in lockstep with PlayerLocomotion's own Animator.StringToHash
    /// constants: there is one Animator Controller asset, shared by every
    /// player, and both scripts are naming slots on the exact same thing.
    ///
    /// ONE-SHOT ACTIONS ARE REPLICATED SEPARATELY, AS EVENTS: jump and dash
    /// (PlayerLocomotion.AnimatorTriggerFired) and every swing/punch/sword
    /// stage and block (PlayerAnimationDriver.StatePlayed) are sent as their
    /// own reliable RPC when the owner's body performs them, and replayed on
    /// every other copy. This carries only the VISUAL -- remote copies never
    /// run MeleeAttacker's hit/damage logic. Not covered: car enter/exit
    /// (vehicles aren't networked) and climbing (its Climbing bool isn't
    /// synced either).
    ///
    /// SHOWN IN STEP WITH THE BODY: everything goes with the time on the
    /// owner's clock, and is shown when the copy is shown at that time
    /// (NetworkedBodyMotion.ShowInStep), but for the few that must not wait
    /// (UrgentStates).
    ///
    /// THROTTLED, NOT PER-FRAME: an owner sends its own state a few times a
    /// second rather than on every Update -- Godot's own MultiplayerSynchronizer
    /// applies the same kind of send-rate throttling automatically for its
    /// synced_is_walking/etc properties; this is the explicit version of
    /// that idea using an ordinary ServerRpc relay instead of a declarative
    /// synchronizer node, since this project has no Unity equivalent of one
    /// already established to reuse.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed partial class NetworkedAnimatorSync : NetworkBehaviour
    {
        public float SendIntervalSeconds = 0.05f;

        private static readonly int SpeedParameter = Animator.StringToHash("Speed");
        private static readonly int MoveXParameter = Animator.StringToHash("MoveX");
        private static readonly int MoveZParameter = Animator.StringToHash("MoveZ");
        private static readonly int GroundedParameter = Animator.StringToHash("Grounded");
        private static readonly int CrouchingParameter = Animator.StringToHash("Crouching");
        private static readonly int ShieldRaisedParameter = Animator.StringToHash("ShieldRaised");
        private static readonly int AimingParameter = Animator.StringToHash("Aiming");
        private static readonly int SwordEquippedParameter = Animator.StringToHash("SwordEquipped");
        private static readonly int Sword1HEquippedParameter = Animator.StringToHash("Sword1HEquipped");
        private static readonly int GunEquippedParameter = Animator.StringToHash("GunEquipped");
        private static readonly int JetpackThrustingParameter = Animator.StringToHash("JetpackThrusting");
        private static readonly int DancingParameter = Animator.StringToHash("Dancing");
        private static readonly int PushUpPhaseParameter = Animator.StringToHash("PushUpPhase");
        private static readonly int BreakdancingParameter = Animator.StringToHash("Breakdancing");

        /// <summary>The Super Jump's crouch while Space charges it (a skill since 2026-10-14): other players see the crouch, then the jump.</summary>
        private static readonly int ChargingJumpParameter = Animator.StringToHash("ChargingJump");

        private static readonly int JumpTriggerParameter = Animator.StringToHash("Jump");
        private static readonly int DashTriggerParameter = Animator.StringToHash("Dash");

        /// <summary>The yes-or-no part of the continuous state, as it travels: a bit each, in this order, then that it flies, and the push-up's phase above them.</summary>
        private static readonly int[] StateFlags =
        {
            GroundedParameter, CrouchingParameter, ShieldRaisedParameter, AimingParameter, SwordEquippedParameter, Sword1HEquippedParameter,
            GunEquippedParameter, JetpackThrustingParameter, DancingParameter, BreakdancingParameter, ChargingJumpParameter,
        };

        private static readonly int FlyingBit = 1 << StateFlags.Length;

        private static readonly int PushUpPhaseShift = StateFlags.Length + 1;

        /// <summary>
        /// On another player's copy: its wearer is flying (a jetpack, wings). Told apart from the Animator's JetpackThrusting, which is the
        /// flight's pose and gives way to an aim or a cast in the air, where the flame burns and the wings beat on.
        /// </summary>
        public bool IsFlying { get; private set; }

        private PlayerInputReader _reader;
        private Animator _animator;
        private PlayerLocomotion _locomotion;
        private PlayerAnimationDriver _animationDriver;
        private NetworkedBodyMotion _motion;
        private float _sinceSend;

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _locomotion = GetComponent<PlayerLocomotion>();
            _animationDriver = GetComponent<PlayerAnimationDriver>();
            _climbing = GetComponent<PlayerClimbing>();
            _motion = GetComponent<NetworkedBodyMotion>();
            _reader = GetComponent<PlayerInputReader>();
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            // Another owner's clock may be behind the last one's.
            _stateTime = _climbTime = _aimTime = _relayedStateTime = _relayedAimTime = double.NegativeInfinity;
            _hasTargets = false;
            _heldFlags.Clear();
            _heldAims.Clear();
            StatesSaid = _restWords = 0;
        }

        /// <summary>Shows on this copy what its owner did at <paramref name="time"/>, when the copy gets there.</summary>
        private void InStep(double time, System.Action show, bool urgent = false) => NetworkedBodyMotion.ShowInStep(_motion, time, show, urgent);

        // ONE-SHOTS (JUMP, DASH, PUNCHES/SWINGS, BLOCK). The continuous
        // parameters below are re-sent every SendIntervalSeconds, so a missed
        // packet heals itself a moment later. A jump or a punch happens once,
        // so it is sent as its own reliable RPC the instant the owner's body
        // performs it, and every other copy replays exactly that one action.
        // Subscribed unconditionally and gated on IsSpawned/IsOwner at send
        // time: ownership of the scene-baked host body is handed over after
        // this component starts (see NetworkedPlayerSpawner), so an
        // ownership check here would run too early.
        private void OnEnable()
        {
            if (_locomotion != null)
            {
                _locomotion.AnimatorTriggerFired += OnLocomotionTrigger;
            }
            if (_animationDriver != null)
            {
                _animationDriver.StatePlayed += OnStatePlayed;
                _animationDriver.TimedStatePlayed += OnTimedStatePlayed;
                _animationDriver.StateSpeedChanged += OnStateSpeedChanged;
                _animationDriver.ShotAnnounced += OnShotAnnounced;
            }
            if (_climbing != null)
            {
                _climbing.MantleStarted += OnMantleStarted;
            }
        }

        // A HIT-STOP ON EVERY SCREEN: the owner's swing freezes for a few frames when it lands (SoulsSwordCombat), which is most of what makes
        // the hit feel like one -- so the freeze (a speed of 0, then the speed back) is sent as its own event and the copy's swing freezes too.
        private void OnStateSpeedChanged(string stateName, float speed)
        {
            if (!IsLiveOwner)
            {
                return;
            }
            SendStateSpeedToServer(Time.timeAsDouble, stateName, speed);
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendStateSpeedToServer(double time, string stateName, float speed)
        {
            BroadcastStateSpeed(time, stateName, speed);
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastStateSpeed(double time, string stateName, float speed)
        {
            if (_animationDriver != null)
            {
                InStep(time, () => _animationDriver.SetRemoteStateSpeed(stateName, speed));
            }
        }

        private void OnDisable()
        {
            if (_locomotion != null)
            {
                _locomotion.AnimatorTriggerFired -= OnLocomotionTrigger;
            }
            if (_animationDriver != null)
            {
                _animationDriver.StatePlayed -= OnStatePlayed;
                _animationDriver.TimedStatePlayed -= OnTimedStatePlayed;
                _animationDriver.StateSpeedChanged -= OnStateSpeedChanged;
                _animationDriver.ShotAnnounced -= OnShotAnnounced;
            }
            if (_climbing != null)
            {
                _climbing.MantleStarted -= OnMantleStarted;
            }
        }

        /// <summary>Only these triggers are replayed from the wire; anything else is ignored.</summary>
        private static bool IsReplicatedTrigger(int parameterHash)
        {
            return parameterHash == JumpTriggerParameter || parameterHash == DashTriggerParameter;
        }

        /// <summary>
        /// True only for the live owner of a genuinely spawned body. The
        /// NetworkObject null check is load-bearing, not defensive: a body
        /// that never joined a session (singleplayer, or the real scene's
        /// baked player before/without one -- NetworkedPlayerIdentity
        /// deliberately un-networks it) has no initialised NetworkObject
        /// cache, so FishNet's own IsSpawned/IsOwner throw a
        /// NullReferenceException. These handlers run INSIDE
        /// PlayerLocomotion.Tick, so an unguarded throw there aborted the
        /// jump mid-frame (caught by JetpackGroundedJumpPlayTests and
        /// RealCityAnimatorStabilityPlayTests).
        /// </summary>
        private bool IsLiveOwner => NetworkObject != null && IsSpawned && IsOwner;

        private void OnLocomotionTrigger(int parameterHash)
        {
            if (!IsLiveOwner || !IsReplicatedTrigger(parameterHash))
            {
                return;
            }
            SendTriggerToServer(Time.timeAsDouble, parameterHash);
        }

        private void OnStatePlayed(string stateName)
        {
            if (!IsLiveOwner)
            {
                return;
            }
            SendSwingStateToServer(Time.timeAsDouble, stateName);
        }

        private void OnTimedStatePlayed(string stateName, float speed, float startSeconds)
        {
            if (!IsLiveOwner)
            {
                return;
            }
            SendTimedSwingToServer(Time.timeAsDouble, stateName, speed, startSeconds);
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendTriggerToServer(double time, int parameterHash)
        {
            BroadcastTrigger(time, parameterHash);
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastTrigger(double time, int parameterHash)
        {
            if (_animator == null || !IsReplicatedTrigger(parameterHash))
            {
                return;
            }
            InStep(time, () =>
            {
                if (parameterHash == JumpTriggerParameter)
                {
                    RemoteJumps++;
                }
                _animator.SetTrigger(parameterHash);
            });
        }

        /// <summary>How many of its owner's jumps this copy has shown, a double jump's second one too (for tests).</summary>
        public int RemoteJumps { get; private set; }

        // Named apart from SendStateToServer/BroadcastState (the continuous
        // parameter sync) on purpose -- FishNet identifies an RPC by name, so
        // an overload of the same name is asking for a collision.
        [ServerRpc(RequireOwnership = true)]
        private void SendSwingStateToServer(double time, string stateName)
        {
            BroadcastSwingState(time, stateName);
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastSwingState(double time, string stateName)
        {
            if (_animationDriver != null)
            {
                InStep(time, () => _animationDriver.PlayRemoteState(stateName), UrgentStates.Has(stateName));
            }
        }

        // The soulslike sword's swings: the state PLUS the speed and clip
        // offset the owner fitted it to, so a remote copy sees the same
        // paced swing rather than the raw (much slower) clip.
        [ServerRpc(RequireOwnership = true)]
        private void SendTimedSwingToServer(double time, string stateName, float speed, float startSeconds)
        {
            BroadcastTimedSwing(time, stateName, speed, startSeconds);
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastTimedSwing(double time, string stateName, float speed, float startSeconds)
        {
            if (_animationDriver != null)
            {
                InStep(time, () => _animationDriver.PlayRemoteState(stateName, speed, startSeconds), UrgentStates.Has(stateName));
            }
        }

        // ---- CLIMBING, VAULTING AND THE MANTLE ------------------------------------------------------------------------------------------------
        // The body's position already travels with the transform, so another player sees it slide up a wall or over a fence; what was missing was
        // the POSE: the climbing animation, the hands on the ledge, the limbs kept off the wall. The owner sends them with the continuous state;
        // the copy sets the same Animator parameters and hands the same two plane/hand targets to its own PlayerLocomotion, whose LateUpdate does
        // the IK exactly as on the owner. The mantle's pull-up is a one-shot, so it goes as its own reliable event.
        private static readonly int ClimbingParameter = Animator.StringToHash("Climbing");
        private static readonly int ClimbDirectionParameter = Animator.StringToHash("ClimbDirection");
        private static readonly int ClimbSpeedScaleParameter = Animator.StringToHash("ClimbSpeedScale");
        private static readonly int ClimbTopOutParameter = Animator.StringToHash("ClimbTopOut");

        private PlayerClimbing _climbing;
        private bool _motionWasActive;

        // The continuous values a remote copy glides toward instead of snapping to (a copy hears them about twenty times a second).
        private float _targetSpeed, _targetMoveX, _targetMoveZ;
        private bool _hasTargets;

        /// <summary>The owner's time of the newest state and climbing pose heard: they come unreliably, so one overtaken on the way is dropped.</summary>
        private double _stateTime = double.NegativeInfinity, _climbTime = double.NegativeInfinity;

        /// <summary>The flags heard (<see cref="StateFlags"/>), each set when the copy gets there.</summary>
        private readonly HeldUntilShown<int> _heldFlags = new HeldUntilShown<int>();

        /// <summary>
        /// How quickly a copy's walk/run blend follows what the owner sent, in seconds (a damped follow), on a body nothing moves in the past.
        /// On one that is, it follows as slowly as the body is behind (<see cref="NetworkedBodyMotion.ShownBehindSeconds"/>), so the legs keep
        /// step with the ground; never quicker than the states come.
        /// </summary>
        public const float RemoteSmoothSeconds = 0.09f;

        private bool IsRemoteCopy => NetworkObject != null && IsSpawned && !IsOwner;

        private void OnMantleStarted()
        {
            if (!IsLiveOwner)
            {
                return;
            }
            SendMantleToServer(Time.timeAsDouble);
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendMantleToServer(double time)
        {
            BroadcastMantle(time);
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastMantle(double time)
        {
            if (_animator == null)
            {
                return;
            }
            InStep(time, () =>
            {
                _animator.SetBool(ClimbingParameter, false);
                _animator.SetTrigger(ClimbTopOutParameter);
            });
        }

        /// <summary>The owner's climbing/hands pose, sent at the same rate as the rest of the state, and once more when it ends so a copy lets go.</summary>
        private void SendMotionIfNeeded()
        {
            if (_locomotion == null)
            {
                return;
            }
            bool climbing = _animator.GetBool(ClimbingParameter);
            float wall = _locomotion.ClimbWallWeight;
            float hands = _locomotion.LedgeHandsWeight;
            bool active = climbing || wall > 0.01f || hands > 0.01f;
            if (!active && !_motionWasActive)
            {
                return;
            }
            _motionWasActive = active;
            // Unreliably while it lasts (sent reliably, one lost held up every swing and hit behind it), but the letting go surely.
            SendMotionToServer(Time.timeAsDouble, climbing, _animator.GetInteger(ClimbDirectionParameter), _locomotion.ClimbTravel,
                _animator.GetFloat(ClimbSpeedScaleParameter),
                wall, _locomotion.ClimbWallPoint, _locomotion.ClimbWallNormal,
                hands, _locomotion.LedgeLip, _locomotion.LedgeNormal, active ? Channel.Unreliable : Channel.Reliable);
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendMotionToServer(double time, bool climbing, int direction, Vector2 travel, float speedScale, float wallWeight, Vector3 wallPoint,
            Vector3 wallNormal, float handsWeight, Vector3 lip, Vector3 ledgeNormal, Channel channel = Channel.Unreliable)
        {
            // A garbled packet must not poison a copy's IK.
            if (!WireChecks.Finite(wallPoint) || !WireChecks.Finite(wallNormal) || !WireChecks.Finite(lip) || !WireChecks.Finite(ledgeNormal)
                || float.IsNaN(wallWeight) || float.IsNaN(handsWeight) || float.IsNaN(speedScale) || float.IsNaN(travel.x) || float.IsNaN(travel.y))
            {
                return;
            }
            BroadcastMotion(time, climbing, Mathf.Clamp(direction, -1, 1), Vector2.ClampMagnitude(travel, 1.0f), Mathf.Clamp(speedScale, 0.0f, 4.0f),
                Mathf.Clamp01(wallWeight), wallPoint, wallNormal, Mathf.Clamp01(handsWeight), lip, ledgeNormal, channel);
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastMotion(double time, bool climbing, int direction, Vector2 travel, float speedScale, float wallWeight, Vector3 wallPoint,
            Vector3 wallNormal, float handsWeight, Vector3 lip, Vector3 ledgeNormal, Channel channel = Channel.Unreliable)
        {
            if (!IsNewer(time, ref _climbTime))
            {
                return;
            }
            InStep(time, () => ApplyRemoteMotion(climbing, direction, travel, speedScale, wallWeight, wallPoint, wallNormal, handsWeight, lip, ledgeNormal));
        }

        /// <summary>Whether a word from <paramref name="time"/> is the newest of its kind yet, noting it: one that was overtaken would put an older state back.</summary>
        private static bool IsNewer(double time, ref double newest)
        {
            if (!(time > newest))
            {
                return false;
            }
            newest = time;
            return true;
        }

        /// <summary>
        /// Puts the owner's climbing pose on THIS copy. <paramref name="travel"/> is which way the owner is going on the wall (along it, up), so the copy's
        /// limbs step the same way, sideways included. Public so a test can drive it without a network.
        /// </summary>
        public void ApplyRemoteMotion(bool climbing, int direction, Vector2 travel, float speedScale, float wallWeight, Vector3 wallPoint, Vector3 wallNormal,
            float handsWeight, Vector3 lip, Vector3 ledgeNormal)
        {
            if (_animator != null)
            {
                _animator.SetBool(ClimbingParameter, climbing);
                _animator.SetInteger(ClimbDirectionParameter, direction);
                _animator.SetFloat(ClimbSpeedScaleParameter, speedScale);
            }
            if (_locomotion != null)
            {
                _locomotion.SetClimbWall(wallPoint, wallNormal, wallWeight);
                _locomotion.SetClimbTravel(climbing ? travel : Vector2.zero);
                _locomotion.SetLedgeHands(handsWeight, lip, ledgeNormal);
            }
        }

        /// <summary>A copy's per-frame work: glide the walk blend toward the owner's, and fit the mantle clip to the mantle's own length like the owner does.</summary>
        private void TickRemoteCopy(float deltaTime)
        {
            if (_animator == null)
            {
                return;
            }
            if (_hasTargets)
            {
                float smooth = _motion != null ? Mathf.Max(_motion.ShownBehindSeconds, SendIntervalSeconds) : RemoteSmoothSeconds;
                _animator.SetFloat(SpeedParameter, _targetSpeed, smooth, deltaTime);
                _animator.SetFloat(MoveXParameter, _targetMoveX, smooth, deltaTime);
                _animator.SetFloat(MoveZParameter, _targetMoveZ, smooth, deltaTime);
            }
            while (NetworkedBodyMotion.TakeDue(_motion, _heldFlags, out int flags))
            {
                ShowFlags(flags);
            }
            ShowHeldGunAims();
            AnimatorStateInfo info = _animator.GetCurrentAnimatorStateInfo(0);
            if (info.IsName("ClimbTopOut") && info.length > 0.01f)
            {
                _animator.speed = info.length / PlayerClimbing.MantleSeconds;
            }
            else if (_animator.speed != 1.0f && _animationDriver != null && !_animationDriver.IsPlaying("ClimbTopOut"))
            {
                // Only undo OUR fit (the swing replay manages its own speed through PlayerAnimationDriver on states it plays).
                if (_fittedMantle)
                {
                    _animator.speed = 1.0f;
                }
            }
            _fittedMantle = info.IsName("ClimbTopOut");
        }

        private bool _fittedMantle;

        private void Update()
        {
            // IsLiveOwner, not bare IsOwner: a body with no initialised NetworkObject (singleplayer, the baked player before a session starts) makes
            // FishNet's own IsOwner throw a NullReferenceException every frame.
            if (_animator == null)
            {
                return;
            }
            if (IsRemoteCopy)
            {
                TickRemoteCopy(Time.deltaTime);
                return;
            }
            if (!IsLiveOwner)
            {
                return;
            }

            _sinceSend += Time.deltaTime;
            if (_sinceSend < SendIntervalSeconds)
            {
                return;
            }
            _sinceSend = 0.0f;

            SendStateIfNeeded();
            SendMotionIfNeeded();
            SendGunAimIfNeeded();
        }

        // A BODY THAT STANDS, sits or lies says the same thing over and over: a few times more, in case one is lost, then five times a second, as
        // its place is (NetworkedBodyMotion). Two thirds of what a standing body sent was this (docs/MULTIPLAYER_MOVEMENT.md, "Still bodies").
        private const int RestWords = 3;
        private const double RestingSendSeconds = 0.2;

        /// <summary>A change of the walk's blend smaller than this is not worth a word of its own.</summary>
        private const float SameBlend = 0.005f;

        private Vector3 _saidBlend;
        private int _saidFlags, _restWords;
        private double _saidAt;

        /// <summary>How many times this body's owner has said its state (for tests).</summary>
        public int StatesSaid { get; private set; }

        private void SendStateIfNeeded()
        {
            var blend = new Vector3(_animator.GetFloat(SpeedParameter), _animator.GetFloat(MoveXParameter), _animator.GetFloat(MoveZParameter));
            int flags = ReadFlags();
            double now = Time.timeAsDouble;
            Vector3 change = blend - _saidBlend;
            bool same = StatesSaid > 0 && flags == _saidFlags
                && Mathf.Abs(change.x) < SameBlend && Mathf.Abs(change.y) < SameBlend && Mathf.Abs(change.z) < SameBlend;
            _restWords = same ? _restWords + 1 : 0;
            if (_restWords > RestWords && now - _saidAt < RestingSendSeconds)
            {
                return;
            }
            _saidBlend = blend;
            _saidFlags = flags;
            _saidAt = now;
            StatesSaid++;
            SendStateToServer(now, blend.x, blend.y, blend.z, flags);
        }

        private int ReadFlags()
        {
            int flags = _animator.GetInteger(PushUpPhaseParameter) << PushUpPhaseShift;
            if (_reader != null && _reader.EquippedFlightGear != null && _reader.EquippedFlightGear.IsFlying)
            {
                flags |= FlyingBit;
            }
            for (int i = 0; i < StateFlags.Length; i++)
            {
                if (_animator.GetBool(StateFlags[i]))
                {
                    flags |= 1 << i;
                }
            }
            return flags;
        }

        private void ShowFlags(int flags)
        {
            for (int i = 0; i < StateFlags.Length; i++)
            {
                _animator.SetBool(StateFlags[i], (flags & (1 << i)) != 0);
            }
            IsFlying = (flags & FlyingBit) != 0;
            _animator.SetInteger(PushUpPhaseParameter, flags >> PushUpPhaseShift);
        }

        // Unreliably, as the body's place is: said again a twentieth of a second later, a lost one is made good by the next, where a reliable
        // one held up every swing and hit behind it until it had been sent again.
        [ServerRpc(RequireOwnership = true)]
        private void SendStateToServer(double time, float speed, float moveX, float moveZ, int flags, Channel channel = Channel.Unreliable)
        {
            if (!WireChecks.Finite(new Vector3(speed, moveX, moveZ)))
            {
                return;   // a broken number set on every copy's Animator would freeze its blend (bug hunt M14)
            }
            RelayState(time, speed, moveX, moveZ, flags);
        }

        /// <summary>
        /// ExcludeOwner -- the owner's own Animator already carries these
        /// exact values live from its own Tick; applying them back a network
        /// round-trip later would only ever be redundant, never more correct.
        /// </summary>
        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastState(double time, float speed, float moveX, float moveZ, int flags, Channel channel = Channel.Unreliable)
        {
            HearState(time, speed, moveX, moveZ, flags);
        }

        private void HearState(double time, float speed, float moveX, float moveZ, int flags)
        {
            if (_animator == null || !IsNewer(time, ref _stateTime))
            {
                return;
            }
            _targetSpeed = speed;
            _targetMoveX = moveX;
            _targetMoveZ = moveZ;
            if (!_hasTargets)
            {
                // The first packet snaps (no glide from a stale pose); after that the copy follows (see TickRemoteCopy).
                _hasTargets = true;
                _animator.SetFloat(SpeedParameter, speed);
                _animator.SetFloat(MoveXParameter, moveX);
                _animator.SetFloat(MoveZParameter, moveZ);
                ShowFlags(flags);
                return;
            }
            _heldFlags.Hold(time, Time.timeAsDouble, flags);
        }
    }
}
