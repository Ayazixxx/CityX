using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Plays the sword attacks (<see cref="SwordStrikes"/>) on a body, owner or network copy alike: <see cref="PlayerAnimationDriver"/> calls
    /// <see cref="Begin"/> when an attack starts (here, or replayed from the network, which is why a copy swings the same way) and
    /// <see cref="BeginGuard"/> when a guard is raised; this advances the attack, holds the READY stance for a few seconds after the last one,
    /// and hands each frame to <see cref="PlayerLocomotion"/>, whose LateUpdate poses the arm, the blade, the torso, the hips and the feet
    /// (after the Animator, like every other procedural pose).
    ///
    /// THE CARRY (owner, 2026-10-16: "my character holds ... the sword awkwardly"): whenever a TWO-HANDED sword is in the right hand and
    /// nothing else is using the body, it is held the way <see cref="SwordStrikes.Carry"/> says (low at the right side, trailing behind at a
    /// sprint) instead of the sword idle clip's arms held out at shoulder height. The sword is found under the hand on any body (a network copy
    /// mounts the same model there), so another player's copy carries it the same way with nothing sent. A ONE-HANDED sword is carried by its
    /// own clips (the sword1h_* locomotion, <see cref="SwordCarryArm"/>; owner, 2026-10-17: "make you own sword running and walking animations
    /// and make them look good"): nothing is posed over them, an attack blends in from the arm they swing, and the stance after it lowers back
    /// into them.
    ///
    /// The attack's clock is what the combat freezes for a hit-stop (<see cref="SetSpeed"/> 0): the pose holds exactly where the blade landed.
    ///
    /// AN ATTACK MOVES THE WHOLE BODY (owner, 2026-11-13: the swings "only use the arms so It looks odd ... the animation involves the whole body
    /// akin to dark souls combat"; docs/SWORD_FULL_BODY.md): where an attack has a clip (<see cref="SwordStrikes.Motion"/>), it is sampled on
    /// the attack's own clock, so a hit-stop, Melee Speed and an enemy's tell hold it as they hold the pose. The clip has the legs, the hips,
    /// the torso and the head: the stride, the coil against the cut, the weight driven through it. The sword arm, the blade and the hand on the
    /// handle are still the pose made here every frame, solved from the shoulders the clip has turned (PlayerLocomotion.ApplyBakedTrunk), so
    /// they suit whichever sword is held. The clip's feet are planted for the attack's own step (SwordStrikes.StepMetres); a body stopped
    /// short has its stride drawn in (PlayerLocomotion.SetClipStride).
    ///
    /// ON A BODY THAT IS MOVING THE LEGS ARE THE WALK'S (owner, 2026-11-13: "move freely while attacking ... zero slowdown"): the keys carry
    /// the body through a swing at its full pace, so the clip gives the hips and legs back to the walk or the run as the body moves off
    /// (SwordStrikes.ClipLegs, BakedPose.LegsWeight) and takes them again when it stands. The torso, the head and the arms are the
    /// attack's either way.
    /// </summary>
    public sealed class SwordPoseDriver : MonoBehaviour
    {

        /// <summary>How quickly an attack or guard takes hold, seconds.</summary>
        public const float EngageSeconds = 0.08f;

        /// <summary>How quickly the carry takes hold (a sword drawn, a climb over), seconds.</summary>
        public const float CarryEngageSeconds = 0.25f;

        public const float DisengageSeconds = 0.35f;

        /// <summary>A guard comes up from the pose the body is in over this long, seconds.</summary>
        public const float GuardTakeoverSeconds = 0.15f;

        public const float ReleaseTakeoverSeconds = 0.25f;


        /// <summary>A one-handed sword's attack or guard lowers into its clips' carry over this long, seconds: the hand comes down to the thigh, so it settles a little slower.</summary>
        public const float ReadyToClipCarrySeconds = 0.6f;

        /// <summary>
        /// In the guard the feet take the fighting stance and step (SwordFootwork) up to a guarded walk (half a walk, 2 m/s);
        /// walking off at full pace, the walk clip's legs take them back between these speeds, metres per second. Mid-attack the stance holds
        /// at any speed (the stepper keeps up).
        /// </summary>
        public const float StanceHeldBelowSpeed = 2.6f;

        public const float StanceGoneAboveSpeed = 3.4f;

        /// <summary>The carry trails the blade behind between these speeds (a walk is 4, a sprint 7.5), metres per second.</summary>
        public const float TrailFromSpeed = 4.5f;

        public const float TrailFullSpeed = 7.0f;

        private PlayerLocomotion _locomotion;
        private SwordStrikeKind _kind;
        private bool _striking;
        private bool _guarding;
        private bool _rebounding;
        private bool _oneHanded;
        private float _elapsed;
        private float _duration = 0.5f;
        private float _speed = 1.0f;

        private float _engage;
        private SwordFrame _lastFrame;
        private bool _hasLastFrame;
        private SwordFrame _takeoverFrom;
        private float _takeoverSeconds;
        private float _takeoverRemaining;
        private bool _carrying;
        private bool _carryOneHanded;

        /// <summary>An attack or guard starting from no pose (a one-handed sword's clips) blends in over this long instead of EngageSeconds, seconds.</summary>
        private float _fromClipSeconds;
        private float _run01;
        private float _stanceGate = 1.0f;

        /// <summary>How quickly an attack's clip takes the body, seconds, and how quickly it hands it back once the attack is over.</summary>
        public const float ClipEngageSeconds = 0.08f;

        /// <summary>
        /// From no clip (the carry at the thigh, the ready stance, a walk) an attack's clip comes in across this share of its wind-up: the
        /// body goes straight into the coil rather than by way of the clip's own standing start.
        /// </summary>
        public const float ClipEngageShareOfWindUp = 0.6f;

        public const float ClipReleaseSeconds = 0.2f;

        /// <summary>How long the next attack's clip takes to take over from one still on the body (a chain's next cut, a light turned into the heavy), seconds.</summary>
        public const float ClipCrossfadeSeconds = 0.12f;

        /// <summary>How long the legs take to go from the clip's stride to the walk's and back, seconds, as the body moves off or comes to a stand mid-swing.</summary>
        public const float ClipLegsSeconds = 0.15f;

        private BakedMotion _motion;
        private BakedPose _pose;

        /// <summary>
        /// True from the start of an attack whose clip has the sword arm until the stance after it has lowered back into the carry (or a guard or a
        /// blow thrown back takes the arm): all that time the arm is the clip's over the carry's, never the keys'. Handed back to the keys while the
        /// clip was still fading out, the arm jumped to the keys' own follow-through, 9 cm a frame.
        /// </summary>
        private bool _armFromClip;
        private BakedPose _crossfadeFrom;
        private float _crossfadeRemaining;
        private SwordStrikeKind _clipKind;
        private float _clipSeconds;
        private float _clipWeight;
        private float _clipLegs = 1.0f;
        private bool _walkedUnderClip;
        private float _clipEngageSeconds = ClipEngageSeconds;
        private bool _clipPlaying;
        private bool _holdsBody;
        private Vector3 _beganAt;
        private ClipFootfalls _footfalls;
        private float _stride = 1.0f;
        private Vector3 _stoodAt;
        private bool _stoodAnywhere;
        private float _pace;
        private float _paceIn;

        /// <summary>
        /// A bat's swing thrown on the move strides for the pace its body came in at, between these shares of the pace its clip was made for
        /// (SwordStrikes.MadeForPace): a leg is only so long, and steps drawn in any shorter patter.
        /// </summary>
        public const float ShortestCarriedStride = 0.4f;

        public const float LongestCarriedStride = 1.4f;

        /// <summary>The pace a swing on the move strides for is the body's own over this long from its start, seconds: before its first foot comes down.</summary>
        public const float PaceTakenOver = 0.07f;

        /// <summary>A carried body this far short of where its clip strides to, metres, has been stopped (a wall, somebody stood in the way): the stride is drawn in to what it covered.</summary>
        public const float StoppedShortMetres = 0.4f;

        /// <summary>
        /// The blade has been driven into the ground: sparks from the ground under its tip (on this body, owner or copy, so every player
        /// sees them). A blade that did not get down to the ground throws none.
        /// </summary>
        private void ThrowGroundSparks()
        {
            ISwordBlade blade = _locomotion.HeldSword;
            if (blade == null)
            {
                return;
            }
            Vector3 tip = blade.BladeTipWorld;
            float ground = transform.position.y;
            if (tip.y - ground <= SwordStrikes.GroundStrikeReach)
            {
                BlockDeflectEffect.GroundStrike(new Vector3(tip.x, ground + PlayerLocomotion.TipFloorClearance, tip.z));
            }
        }

        /// <summary>0 to 1: how much of the body an attack's clip holds.</summary>
        public float ClipWeight => _clipWeight;

        /// <summary>0 to 1: how much of the clip the legs have (1 standing, 0 on the move: the walk's or the run's own).</summary>
        public float ClipLegs => _clipLegs;

        /// <summary>How far the knife is spun into its reverse grip (SwordStrikes.GripFlip): 0 in its own hold, 1 upside down.</summary>
        private float _gripFlip;

        public float GripFlip => _gripFlip;

        /// <summary>
        /// The knife spun into its reverse grip and back as the attack says (SwordStrikes.GripFlip), here on every body the attack plays on, so
        /// another player's copy spins it too. An attack cut short spins it back as quickly; a move that takes the body (a baked one holds the
        /// sword in its own grip) has it back in its hold at once. Left alone while it is in its own hold, so the baked moves' grips stand.
        /// </summary>
        private void SpinTheGrip(ISwordBlade held, bool busy, float deltaTime)
        {
            float flip = busy ? 0.0f
                : _striking && SwordStrikes.ReversesGrip(_kind) ? SwordStrikes.GripFlip(_kind, _elapsed)
                : Mathf.MoveTowards(_gripFlip, 0.0f, deltaTime / SwordStrikes.GripFlipSeconds);
            if (held != null && (flip != 0.0f || _gripFlip != 0.0f))
            {
                held.HoldReversed(flip);
            }
            _gripFlip = flip;
        }

        /// <summary>An attack is in progress.</summary>
        public bool IsStriking => _striking;

        /// <summary>A guard is being held.</summary>
        public bool IsGuarding => _guarding;

        /// <summary>The blade is being thrown back off a guard (<see cref="SwordStrikes.Rebound1HName"/>).</summary>
        public bool IsRebounding => _rebounding;

        /// <summary>The rebound comes off the cut that struck the guard this quickly, seconds: a bounce is sudden.</summary>
        public const float ReboundTakeoverSeconds = 0.06f;

        /// <summary>
        /// An attack or a rebound that has run out settles back into the carry over this long, seconds, from wherever it ended: switching
        /// to it at once jumped.
        /// </summary>
        public const float SettleSeconds = 0.15f;

        /// <summary>The sword is being carried (no attack or guard): a two-handed one posed (<see cref="SwordStrikes.Carry"/>), a one-handed one by its own clips.</summary>
        public bool IsCarrying => _carrying && !_striking && !_guarding;

        /// <summary>The carry is a pose laid over the clips (a two-handed sword); a one-handed sword's carry is its clips' own.</summary>
        private bool CarryIsPosed => _carrying && !_carryOneHanded;

        public SwordStrikeKind Kind => _kind;

        /// <summary>Which hold the stance is for (the last attack's or guard's).</summary>
        public bool OneHanded => _oneHanded;

        /// <summary>0 to 1 through the attack in progress.</summary>
        public float Progress => _duration > 0.0f ? Mathf.Clamp01(_elapsed / _duration) : 0.0f;

        /// <summary>0 to 1: how fully the arms and torso are in the pose (0 means the clip's own).</summary>
        public float Engage => _engage;

        /// <summary>The clock's rate: 1 normally, 0 held still by a hit-stop.</summary>
        public float Speed => _speed;

        private void Awake()
        {
            _locomotion = GetComponent<PlayerLocomotion>();
        }

        private void OnDisable()
        {
            if (_locomotion != null)
            {
                _locomotion.ClearSwordPose();
                if (_gripFlip != 0.0f && _locomotion.HeldSword is Component held && held != null)
                {
                    ((ISwordBlade)held).HoldReversed(0.0f);
                }
            }
            _gripFlip = 0.0f;
            if (_trail != null)
            {
                _trail.Stop();
            }
            LetGoOfBody();
        }

        // ---- what a swing shows and sounds like ------------------------------------------------------------------------------------------
        // Here rather than in the combat because this runs on every body the attack plays on: the owner's and each other player's copy.

        private BladeTrail _trail;
        private MeleeAttacker _melee;
        private bool _lookedForTrail;
        private bool _whooshed;
        private int _chainSound;
        private ChainSounds.Set _chainSounds = ChainSounds.Cold;
        private FireEnhancementAbility _fire;
        private bool _lookedForFire;
        private float _chainSoundAt;

        /// <summary>The light trailing from the blade (null until the first live window on a body that has a blade and the streak material).</summary>
        public BladeTrail Trail => _trail;

        /// <summary>True while the blade is live in the attack in progress: the stretch the trail is drawn for.</summary>
        public bool BladeIsLive => _striking && Progress >= SwordStrikes.ActiveStart(_kind) && Progress < SwordStrikes.ActiveEnd(_kind);

        /// <summary>
        /// The light trailing from the blade while it is live (the sword spin's streak, <see cref="BladeTrail"/>), and the swish of it leaving
        /// the hold: a cut is seen and heard, not inferred from the arm. The research has smears and trails on the strike only, never the wind-up
        /// (slynyrd, "Melee attacks"), and a swing's sound carrying its weight as much as its picture does.
        /// </summary>
        private void ShowTheCut(ISwordBlade held)
        {
            bool chain = SwordStrikes.IsChain(_kind);
            if (_striking && !_whooshed && (chain ? _elapsed >= _chainSoundAt : Progress >= SwordStrikes.StrikeStart(_kind)))
            {
                _whooshed = true;
                Vector3 point = held != null ? (held.BladeBaseWorld + held.BladeTipWorld) * 0.5f : transform.position + Vector3.up * 1.5f;
                if (chain)
                {
                    ChainSounds.Play(_chainSounds, _chainSound, held != null ? held.BladeBaseWorld : point);
                }
                else
                {
                    SwingWhoosh.Play(SwordStrikes.SoundsHeavy(_kind), point);
                }
            }

            // (A bat's swings leave no trail: owner, 2026-11-27, "get rid of the bat swing trail i want to see how it looks with no trail".)
            bool live = BladeIsLive && !SwordStrikes.IsBat(_kind);
            if (!live)
            {
                if (_trail != null && _trail.IsEmitting)
                {
                    _trail.Stop();
                }
                return;
            }
            if (_trail != null && _trail.IsEmitting)
            {
                return;
            }
            if (!_lookedForTrail)
            {
                _lookedForTrail = true;
                _melee = GetComponent<MeleeAttacker>();
                _trail = GetComponent<BladeTrail>();   // shared with the spin and Octaslash; not ??, a missing component is a Unity "fake null"
            }
            Material streak = _melee != null ? _melee.SpinSlashMaterial : null;
            if (held == null || streak == null)
            {
                return;
            }
            if (_trail == null)
            {
                _trail = gameObject.AddComponent<BladeTrail>();
            }
            _trail.Begin(held, streak);
        }

        /// <summary>
        /// An attack starts (an earlier one still going is replaced: the chain's next cut). It takes over from the pose the body is in (the last
        /// one's recovery, a guard, the carry) across its own wind-up and hold, so the body is wholly in the new pose the instant the strike leaves.
        /// </summary>
        public void Begin(SwordStrikeKind kind)
        {
            StartTakeover(SwordStrikes.TakeoverSeconds(kind));
            _whooshed = false;
            _kind = kind;
            if (SwordStrikes.IsChain(kind))
            {
                // The recording that will be heard, started so that it is loudest as the blow lands.
                // A chain with the Fire Enhancement on it is heard burning (on a copy too: the enhancement is shown there).
                if (!_lookedForFire)
                {
                    _lookedForFire = true;
                    _fire = GetComponent<FireEnhancementAbility>();
                }
                _chainSounds = _fire != null && _fire.IsAblaze ? ChainSounds.Hot : ChainSounds.Cold;
                _chainSound = ChainSounds.Next(_chainSounds);
                _chainSoundAt = ChainSounds.StartSeconds(_chainSounds, _chainSound, SwordStrikes.TimingOf(kind).Contact);
            }
            _oneHanded = SwordStrikes.IsOneHanded(kind);
            _striking = true;
            _guarding = false;
            _elapsed = 0.0f;
            _duration = SwordStrikes.Seconds(kind);
            _speed = 1.0f;
            BeginClip(kind);
            TellWhoHasTheArm();
            enabled = true;
        }

        /// <summary>
        /// Who poses the sword arm, told to the body at once: an attack can start after this frame's Step (the combat ticks in its own
        /// Update), and the body, still told the old clip had the arm, drew it as no one had it, then the new attack's arm a frame later: the
        /// hand jumped 86 cm and back as the third cut followed the second (owner, 2026-11-17).
        /// </summary>
        private void TellWhoHasTheArm()
        {
            if (_locomotion != null)
            {
                _locomotion.SwordArmFromClip = _armFromClip;
            }
        }

        /// <summary>The attack's clip, if it has one, from its start; one still on the body is crossfaded from.</summary>
        private void BeginClip(SwordStrikeKind kind)
        {
            _clipPlaying = SwordStrikes.HasClip(kind);
            if (!_clipPlaying)
            {
                _armFromClip = false;
                return;
            }
            BakedPose was = _pose;
            BakedMotion motion = SwordStrikes.MotionFor(kind);
            _armFromClip = !ReferenceEquals(motion, SwordStrikes.Motion);   // (every clip but the swords' bodies has the sword arm; a chain's and a bat's have both arms)
            if (!ReferenceEquals(motion, _motion))
            {
                // A clip of the other motion (one with the sword arm in it, or one without): its own poses, the one on the body handed over.
                // The new pose starts as the body is, not on the new clip's first frame: the body is drawn once more before the clip is next
                // shown and crossfaded, and from the second cut into the third (the arm's clip into the one without) that one frame stood it
                // straight up in the ready stance mid-chain (owner, 2026-11-17: "right before the third swing the body glitches a little").
                _motion = motion;
                _pose = _motion.NewPose();
                _crossfadeFrom = _motion.NewPose();
                _motion.Sample(SwordStrikes.NameOf(kind), 0.0f, false, _pose);
                _motion.Sample(SwordStrikes.NameOf(kind), 0.0f, false, _crossfadeFrom);
                if (was != null)
                {
                    _pose.CopyBodyFrom(was);
                    _pose.LegsWeight = was.LegsWeight;
                }
                if (_holdsBody && _locomotion != null && _locomotion.HoldsBakedPose(was))
                {
                    _locomotion.SetBakedPose(_pose, _locomotion.BakedPoseWeight);
                }
            }
            _clipEngageSeconds = Mathf.Max(ClipEngageSeconds, SwordStrikes.TimingOf(kind).WindUp * ClipEngageShareOfWindUp);
            if (_clipWeight > 0.0f && was != null)
            {
                _crossfadeFrom.CopyBodyFrom(was);
                _crossfadeRemaining = ClipCrossfadeSeconds;
                _clipEngageSeconds = ClipEngageSeconds;
            }
            else
            {
                // From no clip: the legs start as the body is, standing or on the move, not by way of the other.
                _clipLegs = SwordStrikes.ClipLegs(kind, _locomotion != null ? _locomotion.OwnGroundSpeed : 0.0f);
            }
            _clipKind = kind;
            _clipSeconds = 0.0f;
            _beganAt = transform.position;
            _walkedUnderClip = false;
            _footfalls = ClipFootfalls.Of(motion, SwordStrikes.NameOf(kind));
            _paceIn = _pace;
            _stride = 1.0f;
        }

        /// <summary>This frame of the attack's clip on the body, or the body let go of once the clip has faded out.</summary>
        private void ShowClip(float deltaTime)
        {
            if (_holdsBody && !_locomotion.HoldsBakedPose(_pose))
            {
                // Another move has taken the body (the baked pose is one slot: the spin, the Octaslash): the clip is over.
                _holdsBody = false;
                _clipPlaying = false;
                _clipWeight = 0.0f;
                _locomotion.SetClipStride(1.0f);
                _locomotion.SetClipFeetDown(false, false);
            }
            bool playing = _clipPlaying && _striking;
            // A clip with the sword arm hands the arm back as the stance does, over the time the hand takes to come down to the thigh; a two-handed
            // weapon's (the bat's) ends where it is carried, and lets go as a body's clip does.
            float seconds = playing ? _clipEngageSeconds : _rebounding ? ReboundTakeoverSeconds
                : _armFromClip && !CarryIsPosed ? ReadyToClipCarrySeconds : ClipReleaseSeconds;
            _clipWeight = Mathf.MoveTowards(_clipWeight, playing ? 1.0f : 0.0f, deltaTime / seconds);
            if (_clipWeight <= 0.0f || _pose == null)
            {
                LetGoOfBody();
                return;
            }
            if (playing)
            {
                _clipSeconds = _elapsed;
            }
            // An attack that is over holds the frame it reached (its last, standing ready, when it ran out) while it hands the body back.
            // (Its own last frame: sampled past it, a clip gives the first frame of whichever clip is baked after it.)
            string clip = SwordStrikes.NameOf(_clipKind);
            _motion.Sample(clip, Mathf.Min(_clipSeconds, _motion.SegmentSeconds(clip) - 1.0f / _motion.FramesPerSecond), false, _pose);
            if (_crossfadeRemaining > 0.0f)
            {
                _crossfadeRemaining -= deltaTime;
                _pose.MixBodyFrom(_crossfadeFrom, Mathf.SmoothStep(0.0f, 1.0f, 1.0f - _crossfadeRemaining / ClipCrossfadeSeconds));
            }
            _holdsBody = true;
            _clipLegs = Mathf.MoveTowards(_clipLegs, SwordStrikes.ClipLegs(_clipKind, _locomotion.OwnGroundSpeed, _clipSeconds), deltaTime / ClipLegsSeconds);
            // (Only a body that stands is stepped by the attack: on the move the keys carry it, and there is no stride of the clip's to draw in.
            // A bat's swing keeps the stride it had as its legs are given back to the walk.)
            _walkedUnderClip |= _clipLegs < 1.0f;
            if (!_walkedUnderClip)
            {
                _stride = StrideNow(deltaTime);
            }
            else if (!SwordStrikes.IsBat(_clipKind))
            {
                _stride = 1.0f;
            }
            _pose.LegsWeight = _clipLegs;
            _locomotion.SetBakedPose(_pose, Mathf.SmoothStep(0.0f, 1.0f, _clipWeight));
            _locomotion.SetClipStride(_stride);
            // A foot the clip has down stays where it came down (PlantedFoot), while the clip has the legs.
            bool feet = playing && _footfalls != null && _clipLegs >= 1.0f;
            _locomotion.SetClipFeetDown(feet && _footfalls.IsDown(true, _clipSeconds), feet && _footfalls.IsDown(false, _clipSeconds));
        }

        /// <summary>
        /// How long the clip's stride really is this frame, as a share of the clip's. Standing, the share of its step the body has really
        /// taken (a frame's grace: a chained attack's clip runs a frame ahead of its step). A bat's swing on the move: the pace the body came
        /// in at over the pace its clip strides for, drawn in if the body has been stopped short of where that takes it.
        /// </summary>
        private float StrideNow(float deltaTime)
        {
            float stepped = SwordStrikes.Stepped(_clipKind, _clipSeconds);
            if (!SwordStrikes.IsBatOnTheMove(_clipKind))
            {
                return _locomotion.StrideShareSince(_beganAt, stepped, SwordStrikes.Stepped(_clipKind, _clipSeconds - deltaTime * _speed));
            }
            if (_clipSeconds < PaceTakenOver)
            {
                _paceIn = _pace;   // (a swing chained on a faster one is carried slower from its first frame)
            }
            float scale = Mathf.Max(transform.lossyScale.y, 0.01f);
            float pace = Mathf.Clamp(_paceIn / (SwordStrikes.MadeForPace(_clipKind) * Mathf.Max(_speed, 0.01f) * scale), ShortestCarriedStride, LongestCarriedStride);
            float meant = stepped * pace * scale;
            float slack = StoppedShortMetres * scale;
            if (meant <= slack)
            {
                return pace;
            }
            Vector3 gone = transform.position - _beganAt;
            gone.y = 0.0f;
            return pace * Mathf.Clamp01((Vector3.Dot(gone, transform.forward) + slack) / meant);
        }

        /// <summary>Lets go of the body, if the clip has it: the baked pose is one slot, and a spin or a reload may have it next.</summary>
        private void LetGoOfBody()
        {
            _clipWeight = 0.0f;
            if (_holdsBody && _locomotion != null)
            {
                if (_locomotion.HoldsBakedPose(_pose))
                {
                    _locomotion.SetBakedPose(null, 0.0f);
                }
                _locomotion.SetClipStride(1.0f);
                _locomotion.SetClipFeetDown(false, false);
            }
            _holdsBody = false;
        }

        /// <summary>A guard is raised and held until <see cref="Release"/> or <see cref="Cancel"/>.</summary>
        public void BeginGuard(bool oneHanded)
        {
            StartTakeover(GuardTakeoverSeconds);
            _oneHanded = oneHanded;
            _striking = false;
            _clipPlaying = false;
            _armFromClip = false;
            TellWhoHasTheArm();
            _guarding = true;
            _deflectPose = 0;
            _deflectRemaining = 0.0f;
            _speed = 1.0f;
            enabled = true;
        }

        private int _deflectPose;
        private SwordFrame _deflectFrom;
        private float _deflectRemaining;

        /// <summary>The angle a bullet last knocked the held guard to (SwordStrikes.Guard(bool, int)); 0, the guard's own, or no guard held.</summary>
        public int DeflectPose => _guarding ? _deflectPose : 0;

        /// <summary>The blade is on its way to the angle a bullet knocked it to.</summary>
        public bool IsDeflectSnapping => _guarding && _deflectRemaining > 0.0f;

        private int _knockedFrame = -1;

        /// <summary>A bullet knocked the guard to a new angle this frame: the blade's jump is the body's reaction to it.</summary>
        public bool KnockedThisFrame => _knockedFrame == Time.frameCount;

        /// <summary>
        /// A bullet the held guard turned aside knocks it to angle <paramref name="pose"/> (SwordStrikes.PickDeflect): the blade snaps there
        /// from wherever it is and stays until the next one. Nothing without a sword's guard up (a spear's or a staff's guard does not turn).
        /// </summary>
        public void Deflect(int pose)
        {
            ISwordBlade held = _locomotion != null ? _locomotion.HeldSword : null;
            if (!_guarding || held == null || held.IsSpear || held.IsStaff)
            {
                return;
            }
            _deflectFrom = _hasLastFrame ? _lastFrame : SwordStrikes.Guard(_oneHanded, _deflectPose);
            _deflectPose = Mathf.Clamp(pose, 0, SwordStrikes.DeflectPoseCount - 1);
            _deflectRemaining = SwordStrikes.DeflectSnapSeconds;
            _knockedFrame = Time.frameCount;
            _takeoverRemaining = 0.0f;   // the snap starts from the pose the body is in, as the guard's takeover did
            _parryRemaining = 0.0f;   // a bullet caught in the parry's instant: the knock is its flourish (thrust on top, it rocked the new angle)
            enabled = true;
        }

        /// <summary>
        /// The blade bounced off a guard: stopped dead on it for an instant (a blow must be seen to land: it used to fly off the very next frame), thrown back, held
        /// open, gathered back toward the body (<see cref="SwordStrikes.Rebound"/>), inside the same <see cref="SwordStrikes.ReboundSeconds"/>. The whole body holds too.
        /// </summary>
        public void BeginRebound(bool oneHanded)
        {
            StartTakeover(ReboundTakeoverSeconds);
            _oneHanded = oneHanded;
            _striking = false;
            _clipPlaying = false;
            _armFromClip = false;
            TellWhoHasTheArm();
            _locomotion?.SkipTheArmsHandOver();
            _guarding = false;
            _rebounding = true;
            _elapsed = 0.0f;
            _duration = SwordStrikes.ReboundSeconds - BlockDeflectEffect.ClashFreezeSeconds;
            _reboundHoldRemaining = BlockDeflectEffect.ClashFreezeSeconds;
            _reboundFrom = _hasLastFrame ? _lastFrame : SwordStrikes.Ready(oneHanded);
            _locomotion?.ImpactFreeze(BlockDeflectEffect.ClashFreezeSeconds);
            _speed = 1.0f;
            enabled = true;
        }

        /// <summary>How much of the hold the blade takes to get from where it struck to stopped on the guard: a frame or two, under the flash.</summary>
        private const float StopShareOfHold = 0.3f;

        private float _reboundHoldRemaining;
        private SwordFrame _reboundFrom;
        private float _guardJoltDelay;
        private float _guardJoltRemaining;

        /// <summary>A held guard is being knocked back by a blow.</summary>
        public bool IsGuardJolting => _guardJoltRemaining > 0.0f;

        /// <summary>A blow struck the held guard: it is knocked back after <paramref name="delaySeconds"/> (the body held still by the impact) and comes back. Nothing without a sword's guard up.</summary>
        public void GuardJolt(float delaySeconds)
        {
            if (!_guarding)
            {
                return;
            }
            _guardJoltDelay = delaySeconds;
            _guardJoltRemaining = SwordStrikes.GuardJoltSeconds;
            enabled = true;
        }

        /// <summary>How long the parry flourish takes, seconds: the guard snapped forward and back.</summary>
        public const float ParrySeconds = 0.22f;

        private float _parryRemaining;

        /// <summary>True while the parry flourish plays.</summary>
        public bool IsParrying => _parryRemaining > 0.0f;

        /// <summary>The guard caught a blow in its first instant: the sword snaps forward into it and back (on top of the held guard).</summary>
        public void Parry()
        {
            _parryRemaining = ParrySeconds;
            enabled = true;
        }

        /// <summary>Ends the attack or guard in progress; the sword goes back to its carry (a swing's end, a guard lowered).</summary>
        public void Release()
        {
            if (_rebounding)
            {
                return;   // the rebound plays out (the swing it came off ends as it starts), then lowers into the carry itself
            }
            if (_striking || _guarding)
            {
                StartTakeover(ReleaseTakeoverSeconds);
            }
            _striking = false;
            _clipPlaying = false;
            _guarding = false;
            _speed = 1.0f;
        }

        /// <summary>Ends everything and drops the stance at once (a ragdoll, a climb, the sword put away). The carry comes back by itself.</summary>
        public void Cancel()
        {
            _striking = false;
            _clipPlaying = false;
            _guarding = false;
            _rebounding = false;
            _armFromClip = false;
            _speed = 1.0f;
            _takeoverRemaining = 0.0f;
            LetGoOfBody();
        }

        /// <summary>The next pose starts from the one the body is actually in and blends into its own keys, rather than snapping.</summary>
        private void StartTakeover(float seconds)
        {
            if (_hasLastFrame && _engage > 0.5f && seconds > 0.0f)
            {
                _takeoverFrom = _lastFrame;
                _takeoverSeconds = seconds;
                _takeoverRemaining = seconds;
                _fromClipSeconds = 0.0f;
            }
            else
            {
                // Nothing posed to take over from (a one-handed sword's clips carry it): the pose's weight comes up over the same time instead.
                _takeoverRemaining = 0.0f;
                _fromClipSeconds = seconds;
            }
        }

        /// <summary>Sets the attack clock's rate: 0 freezes the pose (a hit-stop), 1 runs it.</summary>
        public void SetSpeed(float speed)
        {
            _speed = Mathf.Max(0.0f, float.IsNaN(speed) ? 1.0f : speed);
        }

        private PlayerClimbing _climbing;
        private PlayerVaulting _vaulting;
        private Ragdoll _ragdoll;
        private GrappleSwing _grapple;
        private bool _looked;

        /// <summary>
        /// Something else owns the body: a climb or vault, a ragdoll, a grapple, a seat, the sword spin or another baked move (not this
        /// attack's own clip), or a clip that moves the whole body (a dance, push-ups, a spell's). The pose yields to all of them.
        /// </summary>
        private bool BodyIsBusy()
        {
            if (!_looked)
            {
                _looked = true;
                _climbing = GetComponent<PlayerClimbing>();
                _vaulting = GetComponent<PlayerVaulting>();
                _ragdoll = GetComponent<Ragdoll>();
                _grapple = GetComponent<GrappleSwing>();
            }
            return (_climbing != null && (_climbing.IsClimbing || _climbing.IsToppingOut))
                || (_vaulting != null && _vaulting.IsVaulting)
                || (_ragdoll != null && _ragdoll.IsLimp)
                || (_grapple != null && _grapple.IsActive)
                || (_locomotion != null && (_locomotion.IsSitting || _locomotion.InCarSeat
                    || (!_holdsBody && _locomotion.BakedPoseWeight > 0.01f) || _locomotion.ClipOwnsTheBody));
        }

        /// <summary>
        /// How fast the body is really going forward over the ground, m/s, eased over a few frames: whatever moves it (the keys, a swing
        /// carrying it, the owner's moments played back on a copy). What a swing thrown on the move strides for.
        /// </summary>
        private void MeasurePace(float deltaTime)
        {
            Vector3 stands = transform.position;
            if (_stoodAnywhere && deltaTime > 1e-5f)
            {
                Vector3 gone = stands - _stoodAt;
                gone.y = 0.0f;
                _pace = Mathf.Lerp(_pace, Vector3.Dot(gone, transform.forward) / deltaTime, 0.5f);
            }
            _stoodAt = stands;
            _stoodAnywhere = true;
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        /// <summary>Advances by <paramref name="deltaTime"/> and gives the locomotion this frame's pose. Public so a test can step it without frames.</summary>
        public void Step(float deltaTime)
        {
            MeasurePace(deltaTime);
            ISwordBlade held = _locomotion != null ? _locomotion.HeldSword : null;
            bool busy = BodyIsBusy();
            if (busy && (_striking || _guarding || _rebounding || _engage > 0.0f))
            {
                Cancel();
                _engage = 0.0f;
            }
            _carrying = held != null && !busy;
            if (_carrying)
            {
                _carryOneHanded = held.IsOneHanded;
            }

            float clock = deltaTime * _speed;
            bool stoppedOnGuard = _rebounding && _reboundHoldRemaining > 0.0f;
            if (stoppedOnGuard)
            {
                _reboundHoldRemaining -= deltaTime;
                clock = 0.0f;
            }
            if (_striking || _rebounding)
            {
                _elapsed += clock;
                if (_striking && SwordStrikes.StrikesTheGround(_kind))
                {
                    float strikes = SwordStrikes.GroundStrikeSeconds(_kind);
                    if (_elapsed >= strikes && _elapsed - clock < strikes)
                    {
                        ThrowGroundSparks();
                    }
                }
                if (_elapsed >= _duration)
                {
                    _striking = false;
                    _rebounding = false;
                    // Straight back to the carry, the sword down at the side: no "ready" stance held in front after a swing (owner,
                    // 2026-11-14: "it looks much better when he holds the sword down and to the side like normal. keep it like that").
                    StartTakeover(SettleSeconds);
                }
            }
            ShowTheCut(held);
            SpinTheGrip(held, busy, deltaTime);

            bool fighting = _striking || _guarding || _rebounding;
            bool wantsPose = fighting || CarryIsPosed;
            float engageSeconds = wantsPose
                ? (_striking || _guarding ? Mathf.Max(EngageSeconds, _fromClipSeconds) : CarryEngageSeconds)
                : (_carrying ? ReadyToClipCarrySeconds : DisengageSeconds);   // a one-handed stance lowers into its clips' carry
            _engage = Mathf.MoveTowards(_engage, wantsPose ? 1.0f : 0.0f, deltaTime / engageSeconds);

            if (_locomotion == null)
            {
                return;
            }
            ShowClip(deltaTime);
            // (A two-handed weapon's carry is posed, so its pose never lets go: the arm is the carry's again once its clip has faded out.)
            if ((_engage <= 0.001f && !wantsPose) || (_armFromClip && CarryIsPosed && !_striking && _clipWeight <= 0.0f))
            {
                _armFromClip = false;
            }
            _locomotion.SwordArmFromClip = _armFromClip;
            if (_engage <= 0.001f && !wantsPose)
            {
                _locomotion.ClearSwordPose();
                _hasLastFrame = false;
                return;
            }

            // How fast the body is going (measured, the same on a network copy): the carry trails the blade at a sprint, and walking off lets
            // the guard's feet go back to the walk.
            float speed = _locomotion.MeasuredGroundSpeed;
            float rate = 1.0f - Mathf.Exp(-deltaTime / 0.15f);
            _run01 = Mathf.Lerp(_run01, Mathf.InverseLerp(TrailFromSpeed, TrailFullSpeed, speed), rate);
            float stanceTarget = 1.0f - Mathf.InverseLerp(StanceHeldBelowSpeed, StanceGoneAboveSpeed, speed);
            _stanceGate = Mathf.Lerp(_stanceGate, stanceTarget, rate);

            SwordFrame frame;
            if (stoppedOnGuard)
            {
                float into = 1.0f - Mathf.Clamp01(_reboundHoldRemaining / BlockDeflectEffect.ClashFreezeSeconds);
                frame = SwordStrikes.StoppedOnGuard(_reboundFrom, _oneHanded, into / StopShareOfHold);
                // Thrown from here when the hold lets go.
                _takeoverFrom = frame;
                _takeoverSeconds = ReboundTakeoverSeconds;
                _takeoverRemaining = ReboundTakeoverSeconds;
            }
            else if (_rebounding)
            {
                frame = SwordStrikes.Rebound(_oneHanded, Progress);
            }
            else if (_striking)
            {
                frame = SwordStrikes.Evaluate(_kind, Progress);
                if (_armFromClip && frame.TwoHanded && held != null)
                {
                    // Both arms are the clip's (the bat's swings): under it they are as the weapon is carried, which is what the clip takes it from.
                    frame = SwordStrikes.ArmsCarried(frame, SwordStrikes.Carry(_run01));
                }
            }
            else if (_guarding)
            {
                frame = held != null && held.IsSpear ? SwordStrikes.SpearGuard() : held != null && held.IsStaff ? SwordStrikes.StaffGuard() : SwordStrikes.Guard(_oneHanded, _deflectPose);
                frame.Footwork *= _stanceGate;
                if (_deflectRemaining > 0.0f)
                {
                    _deflectRemaining -= deltaTime;
                    frame = SwordStrikes.DeflectSnap(_deflectFrom, frame, 1.0f - Mathf.Clamp01(_deflectRemaining / SwordStrikes.DeflectSnapSeconds));
                }
            }
            else if (CarryIsPosed)
            {
                frame = held.IsSpear ? SwordStrikes.SpearCarry(_run01) : held.IsStaff ? SwordStrikes.StaffCarry(_run01) : SwordStrikes.Carry(_run01);
            }
            else
            {
                // The sword gone (put away, dropped), or a one-handed sword's stance lowering into its clips' carry: the last pose fades back
                // to the clip rather than jumping to another first.
                frame = _hasLastFrame ? _lastFrame : SwordStrikes.Ready(_oneHanded);
            }
            if (_takeoverRemaining > 0.0f && !stoppedOnGuard)
            {
                _takeoverRemaining -= clock;   // held still by a hit-stop like the attack itself
                float s = 1.0f - Mathf.Clamp01(_takeoverRemaining / Mathf.Max(_takeoverSeconds, 1e-4f));
                frame = SwordStrikes.Lerp(_takeoverFrom, frame, Mathf.SmoothStep(0.0f, 1.0f, s));
            }
            if (_striking && !stoppedOnGuard)
            {
                // The attack's own, after the takeover's blend: a ground strike's wrist holds firm from the first frame.
                frame.WristRollDegrees = SwordStrikes.WristRollDegrees(_kind, Progress);
                frame.ElbowFindsTheGrip = 1.0f;
            }
            if (_parryRemaining > 0.0f)
            {
                // A pulse: out and back over ParrySeconds, the sword pushed forward and up into the blow, the torso turned into it.
                _parryRemaining -= deltaTime;
                float pulse = Mathf.Sin(Mathf.PI * (1.0f - Mathf.Clamp01(_parryRemaining / ParrySeconds)));
                frame.Hand += new Vector3(0.0f, 0.06f, 0.18f) * pulse;
                frame.TwistDegrees -= 12.0f * pulse;
                frame.LeanDegrees += 6.0f * pulse;
            }
            if (_guardJoltRemaining > 0.0f)
            {
                if (_guardJoltDelay > 0.0f)
                {
                    _guardJoltDelay -= deltaTime;
                }
                else
                {
                    _guardJoltRemaining -= deltaTime;
                    frame = SwordStrikes.GuardJolted(frame, 1.0f - Mathf.Clamp01(_guardJoltRemaining / SwordStrikes.GuardJoltSeconds));
                }
            }
            if (_striking || _rebounding)
            {
                // ON THE MOVE THE LEGS ARE THE RUN'S (owner, 2026-11-13: of swinging while walking and sprinting, "The steps look weird"):
                // the stance the feet step into for a cut and the hips sunk into it are a standing fighter's. Under a body the keys carry
                // they planted the feet wide and slid them along the ground at the body's pace. They fade as the body moves off, as the
                // clip's own legs do.
                float standing = _clipPlaying ? _clipLegs : SwordStrikes.StandingShare(_locomotion.OwnGroundSpeed);
                frame.Footwork *= standing;
                frame.HipDrop *= standing;
            }
            _lastFrame = frame;
            _hasLastFrame = true;
            frame.Weight = Mathf.SmoothStep(0.0f, 1.0f, _engage);
            _locomotion.SetSwordPose(frame);
        }
    }
}
