using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Turns the animated body into a falling one.
    ///
    /// The bodies, colliders and joints are built ahead of time by
    /// RagdollBuilder and sit here KINEMATIC, doing nothing, while the Animator
    /// poses them. Going limp is a switch, not a construction: building a rig
    /// at the moment of death means allocating a dozen colliders and joints on
    /// the exact frame something dies, which is the frame least able to afford
    /// it, and it is also the frame where a mistake is least recoverable.
    ///
    /// The Godot original built its rig on death, into a separate node under
    /// the scene root, because its bones were plain meshes with no bodies. Here
    /// the skeleton already exists and the physics can simply live on it.
    /// </summary>
    public sealed partial class Ragdoll : MonoBehaviour
    {
        /// <summary>
        /// character.gd RAGDOLL_LINEAR_DAMP / RAGDOLL_ANGULAR_DAMP.
        ///
        /// Angular damping is far higher than linear on purpose. What reads as
        /// janky is rotational jitter at the joints -- limbs quivering in place
        /// -- not the fall itself, which should stay unimpeded.
        /// </summary>
        public const float LinearDamping = 0.6f;

        public const float AngularDamping = 4.0f;

        /// <summary>
        /// character.gd RAGDOLL_GRAVITY_SCALE, as EXTRA gravity on top of the
        /// real thing, because a 3D Rigidbody has no gravity scale.
        ///
        /// From a standing start, a body at rest takes a beat of free-fall
        /// before gravity alone produces enough motion to read as falling --
        /// physically honest, but it looks like the character keeps standing
        /// for a moment after dying. A little extra shortens that beat without
        /// the fall reading as unnaturally fast.
        /// </summary>
        public const float ExtraGravityScale = 0.5f;

        /// <summary>
        /// character.gd RAGDOLL_TORSO_SPIN_DEGREES_PER_SEC.
        ///
        /// ONLY THE HIPS GET THIS. Every other body starts with no spin of its
        /// own and is dragged into motion by the joints, the way a real body's
        /// limbs only move because something else pulls on them. The Godot
        /// build first gave every piece its own random spin, and seven
        /// unrelated rotations starting on one frame read as the rig exploding
        /// rather than as something going limp.
        /// </summary>
        public const float TorsoSpinDegreesPerSecond = 90.0f;

        /// <summary>
        /// Below this speed the torso counts as "at rest" rather than
        /// "still falling/tumbling" -- what both StandUpRestSeconds' own
        /// timer and fall-damage tracking while limp use to decide the
        /// ragdoll has actually landed on something, since there is no
        /// CharacterController.isGrounded to ask while it is disabled.
        /// </summary>
        public const float RestVelocityThreshold = 0.3f;

        /// <summary>
        /// Requested, restated and retimed twice: "once you are ragdolled
        /// from one of these events your are able to press space to stand up
        /// once your on the floor for 2.5 seconds" -- corrected to "3 seconds
        /// on the ground," then shortened again to "2 seconds."
        /// </summary>
        public const float StandUpRestSeconds = 2.0f;

        /// <summary>
        /// How long a knockdown in play keeps the body once it lies as its clip starts, longest (from its back): the get-up clip at
        /// <see cref="GetUpPace.QuickSpeed"/>. Control comes back as it stands. (Bug report: "whenever i ragdoll and then get up my character
        /// is stuck standing still for a bit": the Godot original gets up instantly; a quick clip is the middle way.)
        /// </summary>
        public static float StandUpRecoverySeconds => GetUpMotion.LongestSeconds / GetUpPace.QuickSpeed;

        /// <summary>How long the hand-back from the get-up clip to ordinary locomotion blends, in seconds.</summary>
        public const float StandUpHandBackBlendSeconds = 0.25f;

        [Tooltip("Every rigid body in the rig. Filled in by RagdollBuilder.")]
        public Rigidbody[] Bodies;

        [Tooltip("The hips. Takes the initial spin and carries the rig.")]
        public Rigidbody Torso;

        [Tooltip("Switched off while limp so the animation stops fighting physics.")]
        public Animator Animator;

        private CharacterController _controller;
        private PlayerLocomotion _locomotion;
        private PlayerVitals _vitals;
        private GrappleSwing _swing;
        private bool _limp;
        private float _restSeconds;
        private float _standingUpElapsed = -1.0f;
        private bool _allowImmediateStandUp;

        public bool IsLimp => _limp;

        /// <summary>
        /// Another player's copy posed as its owner's limp body is (RagdollMirror, docs/MULTIPLAYER_STATE.md): only the owner's machine runs
        /// the ragdoll, so nothing here throws this one about (<see cref="Activate"/> does nothing) while the owner's pose is laid on it.
        /// </summary>
        public bool IsMirrored { get; set; }

        /// <summary>
        /// The torso has stopped moving significantly -- the closest thing
        /// a disabled CharacterController has to "grounded" while limp.
        /// Used both to gate CanStandUp and, from PlayerInputReader, to
        /// keep PlayerVitals.TickFallDamage running while ragdolled --
        /// Requested: "the ragdoll can continue to take fall damage."
        /// </summary>
        public bool IsRestingOnGround =>
            _limp && !_held && !IsRecovering && (Torso == null || Torso.linearVelocity.magnitude < RestVelocityThreshold);

        /// <summary>A limp body lying on something has its torso at most this far above the surface under it, metres (lying flat, about 0.2).</summary>
        public const float OnGroundTorsoHeight = 0.7f;

        /// <summary>
        /// Limp and down on something, still or sliding, rather than flying: the torso within <see cref="OnGroundTorsoHeight"/> of the surface
        /// below it. A knockdown's timed get-up waits for it (PlayerVitals): a body thrown high was stood up in mid-air.
        /// </summary>
        public bool IsOnGround => _limp && Torso != null && Torso.transform.position.y - GroundBelow(Torso.transform.position) <= OnGroundTorsoHeight;

        /// <summary>How far down the ground is looked for under a limp body, metres.</summary>
        private const float GroundReach = 50.0f;

        /// <summary>The height of the nearest surface below <paramref name="from"/> (the body's own parts not counted); 50 m down if none.</summary>
        private float GroundBelow(Vector3 from)
        {
            const float Above = 0.3f;   // from a little above: a torso sunk a hair into the floor would not see the floor from inside it
            int count = CityX.Core.Casts.Ray(from + Vector3.up * Above, Vector3.down, ref GroundHits, GroundReach, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            float ground = from.y - GroundReach;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = GroundHits[i];
                if (hit.collider != null && hit.distance < nearest && !IsOwnCollider(hit.collider))
                {
                    nearest = hit.distance;
                    ground = hit.point.y;
                }
            }
            return ground;
        }

        private static RaycastHit[] GroundHits = new RaycastHit[16];

        /// <summary>True from BeginStandingUp until the get-up clip finishes -- see FinishStandingUp.</summary>
        public bool IsStandingUp => _standingUpElapsed >= 0.0f;

        /// <summary>
        /// Whether pressing the stand-up key would actually do anything
        /// right now -- resting long enough, not already mid-recovery.
        ///
        /// _allowImmediateStandUp SKIPS THE REST TIMER ENTIRELY --
        /// Requested: "make it so i can press space to get up at any time after
        /// /sleep is used." /sleep is a diagnostic, not a real knockdown
        /// (PlayerChat.Dispatch calls Activate directly, bypassing
        /// PlayerVitals -- no death, no damage, no real "you got hit"
        /// moment to make you wait out), so it has no reason to share the
        /// same recovery delay a real crash/finisher knockdown uses to make
        /// getting knocked down actually cost something.
        /// </summary>
        public bool CanStandUp => _limp && !IsStandingUp && !IsRecovering &&
            (_allowImmediateStandUp || _restSeconds >= StandUpRestSeconds);

        private void Awake()
        {
            Bind();
        }

        /// <summary>
        /// Finds the controller/locomotion/vitals/swing/animator siblings.
        ///
        /// PUBLIC BECAUSE AWAKE IS NOT AVAILABLE OUTSIDE PLAY MODE, same
        /// reasoning as PlayerLocomotion.Bind()'s own doc comment -- an
        /// EditMode test can add this component but never gets Awake run
        /// on it, so without a way in by hand Activate() would silently
        /// skip disabling locomotion/the controller (both fields staying
        /// null) rather than actually failing loud. Calling it twice is
        /// harmless.
        /// </summary>
        public void Bind()
        {
            _controller = GetComponent<CharacterController>();
            _locomotion = GetComponent<PlayerLocomotion>();
            _vitals = GetComponent<PlayerVitals>();
            _swing = GetComponent<GrappleSwing>();

            if (Animator == null)
            {
                Animator = GetComponentInChildren<Animator>();
            }

            IgnoreCollisionsWithin(Bodies, _controller);
            SetKinematic(true);
        }

        private void OnEnable()
        {
            if (_vitals != null)
            {
                _vitals.Died += OnDied;
                _vitals.Revived += OnRevived;
            }
        }

        private void OnDisable()
        {
            if (_vitals != null)
            {
                _vitals.Died -= OnDied;
                _vitals.Revived -= OnRevived;
            }
        }

        private void OnDied()
        {
            // The body's own motion, plus the fling of the blow that killed it (PlayerVitals.DeathImpulse: a melee kill throws the corpse).
            Vector3 velocity = IsRecovering ? _flipVelocity : _locomotion != null ? _locomotion.Velocity : Vector3.zero;
            if (_vitals != null)
            {
                velocity += _vitals.DeathImpulse;
            }
            if (IsStandingUp)
            {
                AbandonStandingUp();   // killed while getting up: it falls again, it does not finish the clip on its feet
            }
            Activate(velocity);
        }

        /// <summary>
        /// Stops the rig's own pieces from colliding with each other.
        ///
        /// An elbow capsule and its own upper arm capsule overlap at the joint
        /// by construction. Left to collide, the solver's first job on the
        /// first physics step is to push two deeply intersecting bodies apart,
        /// which flings the whole rig across the street. Godot solved this with
        /// a dedicated collision layer; done pairwise here so it needs no
        /// project-wide layer allocated to it, and so it cannot be broken by
        /// someone else's layer decision later.
        ///
        /// Runtime state rather than something serialisable, which is why it is
        /// here and not in the builder -- and why it is public and static: a
        /// rig assembled outside the normal Awake path (a test, an editor tool)
        /// has to be able to do this too, and without it the very first step
        /// throws the rig across the map for reasons that have nothing to do
        /// with whatever was being checked.
        /// </summary>
        public static void IgnoreCollisionsWithin(Rigidbody[] bodies, Collider exclude)
        {
            if (bodies == null)
            {
                return;
            }

            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] == null) continue;
                Collider a = bodies[i].GetComponent<Collider>();
                if (a == null) continue;

                for (int j = i + 1; j < bodies.Length; j++)
                {
                    if (bodies[j] == null) continue;
                    Collider b = bodies[j].GetComponent<Collider>();
                    if (b == null) continue;

                    Physics.IgnoreCollision(a, b, true);
                }

                // The standing capsule is meaningless once the body is limp and
                // would otherwise shove the rig around from the inside.
                if (exclude != null)
                {
                    Physics.IgnoreCollision(a, exclude, true);
                }
            }
        }

        /// <summary>
        /// Goes limp, carrying <paramref name="velocity"/> into the fall.
        ///
        /// The velocity matters. A body that dies mid-sprint and drops straight
        /// down reads as the game freezing and then a corpse appearing; the
        /// same body carrying its momentum reads as being killed while running.
        ///
        /// <paramref name="allowImmediateStandUp"/> -- see CanStandUp's own
        /// doc comment for why /sleep passes true here and every real
        /// knockdown leaves it false.
        ///
        /// NEVER RAGDOLLS OUT OF AN ACTIVE SWING. Repeated request:
        /// "remove the ragdoll function completely and revert back to him
        /// just being still" -- the swing-to-ragdoll hand-off (see
        /// grapple_swing_deprioritized memory for the full saga: 4 rounds of
        /// pose-preservation engineering, then a 2026-09-14 partial removal
        /// that kept the hand-off itself) still read as a glitch no amount
        /// of pose-snap suppression fully hid. Rather than refine the
        /// hand-off further, this skips it: a knockdown/death landing while
        /// GrappleSwing.IsActive just releases the rope and returns,
        /// touching nothing else -- the Animator and PlayerLocomotion never
        /// get disabled, so the character keeps standing under ordinary
        /// control instead of going limp. Whatever triggered this call
        /// (death, a finisher, /sleep) still fires its own independent
        /// effects (PlayerVitals.Died, the HUD, etc.) exactly as before --
        /// only the physical ragdoll hand-off is skipped. That is the
        /// upright swing's rule (/grapple classic). With the ragdoll swing,
        /// the default since 2026-10-28, a body on its feet with the rope
        /// out lets go of it and goes limp like any other (GoLimp).
        /// </summary>
        public void Activate(Vector3 velocity, bool allowImmediateStandUp = false)
        {
            if (!GoLimp(allowImmediateStandUp))
            {
                return;
            }
            Fly(velocity);
        }

        /// <summary>
        /// Has the joints bend from the pose the body is in now, not the T-pose it woke in: the arms hanging are past a shoulder's limit
        /// measured from there, and going limp the joints wrench them back, hands to the waist (owner, 2026-11-10: "the player puts his
        /// hands on his waist right as the conveyer belt rolls them off"). A joint measures from the moment it is connected. Before
        /// <see cref="Activate"/>, on a body that is still kinematic.
        /// </summary>
        public void MeasureLimitsFromThisPose()
        {
            Physics.SyncTransforms();
            foreach (CharacterJoint joint in GetComponentsInChildren<CharacterJoint>(true))
            {
                Rigidbody parent = joint.connectedBody;
                joint.connectedBody = null;
                joint.connectedBody = parent;
            }
        }

        /// <summary>
        /// The body is the ragdoll's from here (the walker, its controller and the Animator off), its bones still kinematic, in the pose the
        /// Animator left them. False when it cannot go limp: already limp, a copy, or swinging upright on the grapple with the classic
        /// swing on (the rope is let go instead).
        /// </summary>
        private bool GoLimp(bool allowImmediateStandUp)
        {
            if (IsRecovering)
            {
                AbandonRecovery();   // knocked down again mid-flip: it goes limp from the pose it was flipping in
            }
            if (_limp || IsMirrored)
            {
                return false;   // a second killing blow must not re-launch the corpse; a copy posed as its owner's ragdoll is not thrown here
            }

            if (_swing != null && _swing.IsActive)
            {
                _swing.Release(false);
                if (!GrappleSwing.RagdollMode)
                {
                    return false;
                }
                // With the rope a ragdoll's own (the default), a body on its feet with the rope out is knocked down like any other: it
                // keeps the rope for as long as it stands now, and holding one must not be a way never to go down.
            }

            _limp = true;
            _limpSeconds = 0.0f;
            _held = false;
            _allowImmediateStandUp = allowImmediateStandUp;
            WentLimp?.Invoke();

            if (Animator != null)
            {
                // Ragdoll.Activate disables the Animator the same way
                // GrappleSwing.Attach and DevConsoleView.Open do, and can
                // hand an implausible one-frame Mecanim transition straight
                // to real ragdoll physics as its starting pose if nothing
                // catches it first -- see PlayerLocomotion.
                // SuppressImplausibleArmSnapsNow's own doc comment.
                _locomotion?.SuppressImplausibleArmSnapsNow();
                Animator.enabled = false;
            }
            // Both off before the bodies wake, so nothing spends a frame being
            // driven by two things at once.
            if (_locomotion != null)
            {
                _locomotion.enabled = false;
            }
            if (_controller != null)
            {
                _controller.enabled = false;
            }
            return true;
        }

        /// <summary>Limp bones go live, every one flying at <paramref name="velocity"/>, the torso tumbling.</summary>
        private void Fly(Vector3 velocity)
        {
            // BEFORE going live -- see DepenetrateFromWorld's own doc
            // comment. Every body here is still kinematic and still
            // following the exact pose the Animator left it in, so pushing
            // the whole rig via transform.position (rather than moving any
            // one body on its own) drags every bone by the same amount,
            // the same mechanism PlayerInputReader's own crash-knockdown
            // pull-back already relied on.
            DepenetrateFromWorld();

            SetKinematic(false);

            foreach (Rigidbody body in Bodies)
            {
                if (body != null)
                {
                    body.linearVelocity = velocity;
                }
            }

            if (Torso != null)
            {
                Torso.angularVelocity =
                    Random.onUnitSphere * (TorsoSpinDegreesPerSecond * Mathf.Deg2Rad);
            }
        }

        /// <summary>
        /// How many extra passes to run pushing the whole rig out of
        /// anything it overlaps. One pass clears the single deepest
        /// overlap -- almost always the wall a jetpack crash flew into --
        /// but a corner (a wall AND a window ledge both embedded at once)
        /// needs a second look after the first push, since resolving one
        /// overlap can reveal or worsen another.
        /// </summary>
        private const int DepenetrationMaxPasses = 4;

        /// <summary>Extra clearance past the exact measured overlap, so the rig starts a hair clear rather than exactly touching.</summary>
        private const float DepenetrationSkin = 0.03f;

        /// <summary>
        /// Pushes the WHOLE, STILL-KINEMATIC rig (via transform.position --
        /// see Activate's own doc comment on why this has to run before
        /// SetKinematic(false)) out of anything any of its own body
        /// colliders is currently overlapping.
        ///
        /// Bug report: "whenever i fly into a wall i just get
        /// stuck in it" -- STILL happening after the first attempt at this
        /// fix (a fixed PlayerInputReader.CrashPullBackDistance nudge
        /// applied before calling Activate). A fixed guess cannot know how
        /// far a limb actually tunnelled -- a Superman-dive impact with an
        /// arm stretched straight out can bury it far past any single
        /// constant chosen to cover the common case. This measures the
        /// REAL overlap instead, with Physics.ComputePenetration against
        /// each body's own collider (already enabled and already sitting
        /// in the exact animated pose -- SetKinematic's own comment: "Colliders
        /// stay enabled either way"), and pushes back by exactly the
        /// depth found, however deep that turns out to be. Runs for EVERY
        /// Activate (crash, finisher knockdown, /sleep), not just the
        /// jetpack case -- harmless and a no-op whenever nothing overlaps.
        /// </summary>
        private void DepenetrateFromWorld()
        {
            if (Bodies == null)
            {
                return;
            }

            for (int pass = 0; pass < DepenetrationMaxPasses; pass++)
            {
                // The previous pass's push has to actually reach the
                // physics world before the next query can see it -- Unity
                // does not resync collider transforms until asked.
                Physics.SyncTransforms();

                // Starts at the threshold, not zero -- ordinary resting
                // contact (a standing character put straight into ragdoll,
                // feet already settled against the floor) is not perfectly
                // zero-penetration every frame, and treating that trivial
                // noise as something to push out of pops the whole rig up
                // on every single activation for no real reason. See
                // DepenetrationMinDistance's own doc comment -- the
                // same reasoning applies here, just one-shot rather than
                // ongoing.
                if (!DeepestOverlap(out Vector3 direction, out float distance))
                {
                    return;   // clear -- nothing left to push out of
                }
                transform.position += direction * (distance + DepenetrationSkin);
            }
        }

        /// <summary>
        /// The deepest any body's collider sits in something of the world (never the rig's own colliders), past
        /// <see cref="DepenetrationMinDistance"/>: the way out of it and how deep. False when nothing is in that far.
        /// </summary>
        private bool DeepestOverlap(out Vector3 direction, out float distance)
        {
            direction = Vector3.zero;
            distance = DepenetrationMinDistance;
            bool found = false;
            for (int i = 0; i < Bodies.Length; i++)
            {
                Collider self = EnabledColliderOf(i);
                if (self == null)
                {
                    continue;
                }
                int count = OverlapsOf(self);
                for (int k = 0; k < count; k++)
                {
                    Collider other = Overlaps[k];
                    if (other == null || other == self || IsOwnCollider(other))
                    {
                        continue;
                    }
                    if (Physics.ComputePenetration(
                            self, self.transform.position, self.transform.rotation,
                            other, other.transform.position, other.transform.rotation,
                            out Vector3 way, out float depth) && depth > distance)
                    {
                        distance = depth;
                        direction = way;
                        found = true;
                    }
                }
            }
            return found;
        }

        /// <summary>What a body's box overlaps is read into this, not into a new array a call: every limp body asks at every physics step. Main thread only.</summary>
        private static Collider[] Overlaps = new Collider[64];

        private Rigidbody[] _colliderBodies;
        private Collider[] _bodyColliders;

        /// <summary>Everything the box round <paramref name="self"/> touches, into <see cref="Overlaps"/>: how many.</summary>
        private static int OverlapsOf(Collider self)
        {
            Bounds bounds = self.bounds;
            return CityX.Core.Overlaps.Box(bounds.center, bounds.extents, ref Overlaps, self.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Body <paramref name="index"/>'s own collider, looked up once and again only if the body or the collider has gone; null with none.</summary>
        private Collider ColliderOf(int index)
        {
            Rigidbody body = Bodies[index];
            if (_bodyColliders == null || _bodyColliders.Length != Bodies.Length)
            {
                _colliderBodies = new Rigidbody[Bodies.Length];
                _bodyColliders = new Collider[Bodies.Length];
            }
            if (!ReferenceEquals(_colliderBodies[index], body) || _bodyColliders[index] == null)
            {
                _colliderBodies[index] = body;
                _bodyColliders[index] = body != null ? body.GetComponent<Collider>() : null;
            }
            return _bodyColliders[index];
        }

        /// <summary>Body <paramref name="index"/>'s collider if it has one switched on, else null (a cut-off limb's is off, Dismemberer: it has no bounds to push out).</summary>
        private Collider EnabledColliderOf(int index)
        {
            Collider self = Bodies[index] != null ? ColliderOf(index) : null;
            return self != null && self.enabled ? self : null;
        }

        /// <summary>The rig's own colliders (bodies plus the standing capsule) never count as something to depenetrate FROM.</summary>
        private bool IsOwnCollider(Collider other)
        {
            if (_controller != null && (Collider)_controller == other)
            {
                return true;
            }
            if (Bodies == null)
            {
                return false;
            }
            for (int i = 0; i < Bodies.Length; i++)
            {
                if (Bodies[i] != null && ColliderOf(i) == other)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Per physics step, capped so a correction reads as a gentle push
        /// rather than a teleport -- see TickLiveDepenetration's own doc
        /// comment for why this has to stay small.
        /// </summary>
        private const float LiveDepenetrationMaxStepPerFixedUpdate = 0.1f;

        /// <summary>
        /// BUG, SHIPPED THEN CAUGHT THE SAME DAY: "my guy is like clipping
        /// through the floor making him shake and its making it so i cant
        /// get up." TickLiveDepenetration originally corrected ANY
        /// positive penetration distance at all, however microscopic --
        /// but ordinary resting contact under ExtraGravityScale's extra
        /// downward push is not perfectly zero-penetration every frame the
        /// way it would be at rest with no solver error at all; PhysX
        /// settles a resting body to within a small tolerance, not exactly
        /// zero. While resting on an ordinary floor, EVERY fixed step found
        /// a trivial overlap against the very floor the body was correctly
        /// resting on, and
        /// pushed it up by at least DepenetrationSkin (3cm) -- which
        /// promptly fell back down into the floor next step, got pushed
        /// back up again, forever: a real, continuous oscillation, not a
        /// one-off nudge, which is exactly what read as "shaking"/"clipping
        /// through the floor." It also meant the torso's own linearVelocity
        /// never stayed below RestVelocityThreshold for even one whole
        /// frame, so _restSeconds could never accumulate and CanStandUp
        /// never became true -- "making it so i cant get up" was not a
        /// separate symptom, it was the same bug.
        ///
        /// FIX: only correct penetration deeper than this -- comfortably
        /// above the few-millimetre tolerance ordinary resting contact
        /// settles to, comfortably below anything a real crash/wedge
        /// produces (JetpackWallCrashTests' own synthetic embedding is
        /// tens of centimetres). A body merely resting on the floor now
        /// measures as "not overlapping" and is left alone entirely.
        /// </summary>
        private const float DepenetrationMinDistance = 0.02f;

        /// <summary>
        /// Requested: "do what you can to avoid ragdolls from getting
        /// stuck in walls/floor." DepenetrateFromWorld only ever runs ONCE,
        /// at the instant Activate hands the rig to live physics -- it
        /// catches whatever pose the Animator left behind at the moment of
        /// a crash, but a ragdoll keeps moving for as long as it stays
        /// limp: tumbling into a corner, a joint swinging a hand through a
        /// railing, landing awkwardly across a step. PhysX's own solver
        /// does not reliably self-correct a body that ends up RESTING
        /// overlapped with something rather than merely touching it, so
        /// without an ongoing check that first, one-time correction is the
        /// only thing standing between a crash and a limb quietly sinking
        /// into geometry sometime after it settles.
        ///
        /// EACH BODY CORRECTED INDEPENDENTLY, via its own Rigidbody.position
        /// -- NOT the shared root transform the way DepenetrateFromWorld
        /// moves things. By the time this runs every body is a live,
        /// independently-simulated Rigidbody connected only by joints, no
        /// longer a single kinematic hierarchy that moves as one block;
        /// shoving the whole rig sideways to fix one overlapping hand would
        /// just as easily push an otherwise-fine torso into a NEW overlap.
        /// Rigidbody.position (rather than .transform.position) keeps
        /// PhysX's own internal state in sync immediately, without needing
        /// a manual Physics.SyncTransforms() call.
        ///
        /// CAPPED PER STEP, not corrected all at once -- a small, steady
        /// nudge every FixedUpdate clears real embedding within a handful
        /// of steps while staying gentle enough that the joint solver can
        /// absorb it, rather than a single large teleport that could yank
        /// a limb visibly or fight the very joints holding the rig together.
        /// </summary>
        private void TickLiveDepenetration()
        {
            if (Bodies == null)
            {
                return;
            }

            for (int i = 0; i < Bodies.Length; i++)
            {
                Collider self = EnabledColliderOf(i);
                if (self == null)
                {
                    continue;
                }
                Rigidbody body = Bodies[i];
                int count = OverlapsOf(self);
                for (int k = 0; k < count; k++)
                {
                    Collider other = Overlaps[k];
                    if (other == null || other == self || IsOwnCollider(other))
                    {
                        continue;
                    }
                    if (Physics.ComputePenetration(
                            self, self.transform.position, self.transform.rotation,
                            other, other.transform.position, other.transform.rotation,
                            out Vector3 direction, out float distance) && distance > DepenetrationMinDistance)
                    {
                        float step = Mathf.Min(distance + DepenetrationSkin, LiveDepenetrationMaxStepPerFixedUpdate);
                        body.position += direction * step;
                    }
                }
            }
        }

        /// <summary>
        /// Keeps a STILL-KINEMATIC limb from embedding in world geometry
        /// while jetpacking or grapple-swinging -- Bug report:
        /// "make it so my limbs cant clip through walls and get stuck when
        /// im flying around with jetpack or swinging around with grapple."
        /// Neither state ever ragdolls: Jetpack.cs never touches this class
        /// at all, and Activate's own "NEVER RAGDOLLS OUT OF AN ACTIVE
        /// SWING" refuses to hand off while GrappleSwing.IsActive. So
        /// DepenetrateFromWorld/TickLiveDepenetration -- both gated on
        /// _limp -- never run for either state, and a limb whose animated
        /// pose (a Superman-dive arm, a leg swinging through the arc)
        /// reaches past the CharacterController's own capsule into nearby
        /// geometry has nothing correcting it at all -- exactly the
        /// tunnelling JetpackWallCrashTests' own root-cause comment already
        /// describes for the harder-crash case, just without a crash
        /// happening at all this time.
        ///
        /// SAME MECHANISM AS DepenetrateFromWorld: every body here is still
        /// kinematic and still one rigid block with this transform, so
        /// pushing transform.position (never any individual
        /// Rigidbody.position -- that only means something once bodies are
        /// independently simulated, see TickLiveDepenetration's own doc
        /// comment) drags every bone along by the same amount. Unlike
        /// DepenetrateFromWorld's "loop until totally clear" (fine for a
        /// rare one-shot activation), this is called every frame from
        /// PlayerInputReader while flying/swinging, so it only takes ONE
        /// capped step per call, the same LiveDepenetrationMaxStepPerFixedUpdate-
        /// sized nudge TickLiveDepenetration uses -- a steady small
        /// correction each frame reads as the pose being held clear of the
        /// wall rather than a pop, and is cheap enough to run continuously.
        ///
        /// NEVER RUNS WHILE LIMP -- that overlap is TickLiveDepenetration's
        /// job instead, which corrects each body independently since they
        /// are no longer one kinematic block by then; running both at once
        /// would have them fight over the same overlap.
        /// </summary>
        public void TickKinematicLimbClearance()
        {
            if (_limp || Bodies == null)
            {
                return;
            }

            if (!DeepestOverlap(out Vector3 direction, out float distance))
            {
                return;
            }
            Vector3 push = direction * Mathf.Min(distance + DepenetrationSkin, LiveDepenetrationMaxStepPerFixedUpdate);
            if (push != Vector3.zero)
            {
                transform.position += push;
            }
        }

        /// <summary>
        /// Lets go of a get-up under way (its clip's pace, its blend from the pose the body lay in): the body is as it was before it went
        /// limp, for whoever takes it next (death throws it again, a respawn stands it up).
        /// </summary>
        private void AbandonStandingUp()
        {
            _standingUpElapsed = -1.0f;
            _blendElapsed = -1.0f;
            _snapshotBones = null;
            _lyingBones = null;
            _limp = false;
        }

        /// <summary>Stands the body back up, for respawn.</summary>
        public void Deactivate()
        {
            if (!_limp)
            {
                return;
            }
            if (IsStandingUp)
            {
                AbandonStandingUp();
            }
            if (IsRecovering)
            {
                AbandonRecovery();
            }
            _limp = false;
            _restSeconds = 0.0f;
            _allowImmediateStandUp = false;
            ForgetFooting();

            SetKinematic(true);

            if (_controller != null)
            {
                _controller.enabled = true;
            }
            if (_locomotion != null)
            {
                _locomotion.enabled = true;
            }
            if (Animator != null)
            {
                Animator.enabled = true;
            }
        }

        /// <summary>
        /// Call once per frame while limp, from PlayerInputReader's own
        /// ragdoll branch -- NOT automatic, since ordinary Update() would
        /// run this even for a death-ragdoll that should never stand back
        /// up (PlayerInputReader's own IsDead check sits above where the
        /// ragdoll branch would otherwise be reached, so a dead body never
        /// gets ticked here at all).
        ///
        /// Tracks how long the torso has been resting (for CanStandUp/
        /// StandUpRestSeconds), and drives the get-up once
        /// BeginStandingUp has started one.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!_limp)
            {
                _restSeconds = 0.0f;
                return;
            }
            _limpSeconds += deltaTime;

            if (IsRecovering)
            {
                TickRecovery(deltaTime);
                return;
            }

            if (IsStandingUp)
            {
                _standingUpElapsed += deltaTime;
                if (_standingUpElapsed >= RollSeconds + _pace.Seconds)
                {
                    FinishStandingUp();
                }
                return;
            }

            _restSeconds = IsRestingOnGround ? _restSeconds + deltaTime : 0.0f;
        }

        /// <summary>
        /// Starts the recovery: repositions the standing capsule to where
        /// the ragdoll actually settled (not wherever the root transform
        /// was frozen when Activate() was first called -- see
        /// RepositionToRagdollRest's own doc comment), goes kinematic
        /// again so the Animator stops fighting live physics the same way
        /// Activate's own doc comment already covers for the grapple-swing
        /// case, and plays the get-up clip nearer how it lies (GetUpMotion: from its back or from its front).
        ///
        /// THE CONTROLLER AND LOCOMOTION STAY DISABLED FOR THE WHOLE CLIP,
        /// matching IntroCutscene's own reasoning for its own topping-out/
        /// getting-up phases: a player standing up mid-animation should not
        /// also be able to walk through it. Tick's own IsStandingUp branch
        /// re-enables them via FinishStandingUp once the clip's real length
        /// has elapsed. _limp itself stays true throughout, deliberately --
        /// that is what keeps PlayerInputReader routing frames through its
        /// own ragdoll branch (and this Tick) instead of ordinary movement
        /// while the clip plays.
        /// </summary>
        /// <param name="speed">How many times its own speed the clip runs: a knockdown in play is quick (GetUpPace.QuickSpeed); the intro takes
        /// its time.</param>
        public void BeginStandingUp(bool force = false, float speed = GetUpPace.QuickSpeed)
        {
            if (!(force ? _limp && !IsStandingUp && !IsRecovering : CanStandUp))
            {
                return;
            }
            _standingUpElapsed = 0.0f;
            _blendElapsed = -1.0f;
            _snapshotBones = null;

            // FROM ANY POSITION: the pose the ragdoll is in RIGHT NOW is captured, the clip nearer it is chosen, the body is turned and moved
            // so the clip starts where the ragdoll is lying (head the same way, hips on the same spot), and the body is brought from the
            // captured pose to the clip's first (LateUpdate, Ragdoll.GetUp).
            CaptureLying();
            _getUpSegment = GetUpMotion.For(_lyingFront);
            _pace = new GetUpPace(speed, GetUpMotion.Seconds(_getUpSegment));
            SetKinematic(true);

            if (Animator != null)
            {
                Animator.enabled = true;
                if (Animator.HasState(0, Animator.StringToHash("Locomotion")))
                {
                    Animator.Play("Locomotion", 0);   // under the clip, and what the body is handed back to standing
                }
            }
            PoseGetUp();   // the clip's first pose is on the bones now, so it can be measured
            RepositionToRagdollRest();
            MeasureRoll();
        }

        /// <summary>Seconds over which the captured ragdoll pose is blended into the get-up animation.</summary>
        public const float StandUpBlendSeconds = 0.4f;

        private Transform[] _snapshotBones;
        private Quaternion[] _snapshotRotations;
        private Vector3 _snapshotHipsPosition;
        private float _blendElapsed = -1.0f;

        /// <summary>True while the ragdoll pose is still being blended into the get-up clip.</summary>
        public bool IsBlendingToStandUp => _blendElapsed >= 0.0f;

        private void CapturePose()
        {
            _snapshotBones = null;
            if (Animator == null || !Animator.isHuman)
            {
                return;
            }
            var bones = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                Transform bone = Animator.GetBoneTransform((HumanBodyBones)i);
                if (bone != null)
                {
                    bones.Add(bone);
                }
            }
            _snapshotBones = bones.ToArray();
            _snapshotRotations = new Quaternion[_snapshotBones.Length];
            for (int i = 0; i < _snapshotBones.Length; i++)
            {
                _snapshotRotations[i] = _snapshotBones[i].rotation;
            }
            Transform hips = Animator.GetBoneTransform(HumanBodyBones.Hips);
            _snapshotHipsPosition = hips != null ? hips.position : Vector3.zero;
            Transform head = Animator.GetBoneTransform(HumanBodyBones.Head);
            _headWorldAtCapture = head != null ? head.position : _snapshotHipsPosition;
        }

        private void LateUpdate()
        {
            PoseFlip();
            if (IsStandingUp)
            {
                PoseGetUp();
            }
            float clipShare = IsStandingUp ? PoseFromLying() : BlendFromSnapshot();
            if (IsStandingUp)
            {
                // The clips were made on a level floor, and the ground a body falls on is not level. Faded in with the clip: the pose the
                // ragdoll lay in is on the ground already.
                HoldOnTheGround(clipShare);
            }
        }

        /// <summary>Blends the captured ragdoll pose into the clip; returns how much of the pose is the clip's (1 once the blend is over).</summary>
        private float BlendFromSnapshot()
        {
            if (_blendElapsed < 0.0f || _snapshotBones == null)
            {
                return 1.0f;
            }
            _blendElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_blendElapsed / _snapshotBlendSeconds);
            float eased = t * t * (3.0f - 2.0f * t);
            Transform hips = Animator != null ? Animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (hips != null)
            {
                hips.position = Vector3.Lerp(_snapshotHipsPosition, hips.position, eased);
            }
            for (int i = 0; i < _snapshotBones.Length; i++)
            {
                if (_snapshotBones[i] != null)
                {
                    _snapshotBones[i].rotation = Quaternion.Slerp(_snapshotRotations[i], _snapshotBones[i].rotation, eased);
                }
            }
            if (t >= 1.0f)
            {
                _blendElapsed = -1.0f;
                _snapshotBones = null;
            }
            return eased;
        }

        private void FinishStandingUp()
        {
            // The clip's last pose is eased into the Animator's standing one (BlendFromSnapshot), taken before the root moves under it.
            CapturePose();
            _blendElapsed = _snapshotBones != null ? 0.0f : -1.0f;
            _snapshotBlendSeconds = StandUpHandBackBlendSeconds;
            StandTheRootOnTheGround();
            _standingUpElapsed = -1.0f;
            _lyingBones = null;
            _limp = false;
            _restSeconds = 0.0f;
            _allowImmediateStandUp = false;

            if (_controller != null)
            {
                _controller.enabled = true;
            }
            if (_locomotion != null)
            {
                _locomotion.enabled = true;
            }
        }

        /// <summary>
        /// Moves the standing capsule to wherever the ragdoll actually came
        /// to rest. NOTHING moves the root transform during a ragdoll --
        /// only the individual Rigidbodies do, driven by physics -- so it
        /// is frozen at whatever position Activate() was called from, which
        /// could be metres from a jetpack crash's own tumble-and-slide.
        /// Standing up without correcting for that would snap the player
        /// back to the original impact point instead of where they are
        /// lying, a visible teleport.
        ///
        /// GROUND FOUND BY RAYCAST, not just "wherever the hips currently
        /// are" -- a lying-down body's hips sit close to the floor but not
        /// exactly on it, and the exact offset varies with the pose the
        /// ragdoll happened to settle into. The rig's OWN colliders are
        /// disabled for the raycast (SetBodyCollidersEnabled) -- staying
        /// enabled while kinematic, per SetKinematic's own comment, they
        /// would otherwise be the first (and only) thing directly below the
        /// hips that a downward ray finds.
        /// </summary>
        private void RepositionToRagdollRest()
        {
            if (Torso == null)
            {
                return;
            }
            // Where the ragdoll's hips WERE (captured before the clip was posed over it), not where the bones are now.
            Vector3 hips = _lyingBones != null ? _snapshotHipsPosition : Torso.transform.position;

            SetBodyCollidersEnabled(false);
            float groundY = hips.y;
            if (Physics.Raycast(hips + Vector3.up * 3.0f, Vector3.down, out RaycastHit hit, 10.0f))
            {
                groundY = hit.point.y;
            }
            SetBodyCollidersEnabled(true);

            transform.position = new Vector3(hips.x, groundY, hips.z);

            // Facing follows wherever the torso ended up, flattened level --
            // standing up should not leave the character aimed at the sky
            // or the ground from whatever angle it happened to land at.
            Vector3 forward = Torso.transform.forward;
            forward.y = 0.0f;
            if (forward.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
            }

            AlignClipToLyingBody(hips);
        }

        /// <summary>
        /// Turns and slides the root so the get-up clip's FIRST frame (already posed: see BeginStandingUp) lies where the ragdoll lies: its
        /// head pointing the same way along the ground, its hips on the ragdoll's hips. Without this the clip starts facing whichever way
        /// the root happened to point, so a body that landed sideways to it blends round through a quarter turn.
        /// </summary>
        private void AlignClipToLyingBody(Vector3 ragdollHips)
        {
            if (Animator == null || !Animator.isHuman || _lyingBones == null)
            {
                return;
            }
            Transform clipHips = Animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform clipHead = Animator.GetBoneTransform(HumanBodyBones.Head);
            if (clipHips == null || clipHead == null)
            {
                return;
            }
            // Where the ragdoll's head lies: its captured pose is the snapshot, so ask the snapshot (the bones themselves now show the clip).
            Vector3 ragdollHead = _headWorldAtCapture;
            Vector3 lying = ragdollHead - _snapshotHipsPosition;
            lying.y = 0.0f;
            Vector3 clipLying = clipHead.position - clipHips.position;
            clipLying.y = 0.0f;
            if (lying.sqrMagnitude > 0.01f && clipLying.sqrMagnitude > 0.01f)
            {
                float turn = Vector3.SignedAngle(clipLying, lying, Vector3.up);
                transform.RotateAround(clipHips.position, Vector3.up, turn);
            }
            Vector3 slide = _snapshotHipsPosition - clipHips.position;
            slide.y = 0.0f;
            transform.position += slide;
        }

        private Vector3 _headWorldAtCapture;

        private void SetBodyCollidersEnabled(bool enabled)
        {
            if (Bodies == null)
            {
                return;
            }
            foreach (Rigidbody body in Bodies)
            {
                if (body == null)
                {
                    continue;
                }
                Collider collider = body.GetComponent<Collider>();
                if (collider != null)
                {
                    collider.enabled = enabled;
                }
            }
        }

        private void FixedUpdate()
        {
            if (!_limp || Bodies == null)
            {
                return;
            }

            // See ExtraGravityScale. Applied as acceleration rather than force
            // so it pulls every body equally regardless of mass -- gravity does
            // not care what a forearm weighs.
            Vector3 extra = Physics.gravity * ExtraGravityScale;
            foreach (Rigidbody body in Bodies)
            {
                if (body != null)
                {
                    body.AddForce(extra, ForceMode.Acceleration);
                }
            }

            // NOT WHILE STANDING UP -- bodies are kinematic again and being
            // driven by RepositionToRagdollRest/the get-up clip at that
            // point; a depenetration correction has no business fighting
            // either one.
            if (!IsStandingUp && !IsHeld && !IsRecovering)
            {
                TickLiveDepenetration();
            }
        }

        private void SetKinematic(bool kinematic)
        {
            if (Bodies == null)
            {
                return;
            }
            foreach (Rigidbody body in Bodies)
            {
                if (body == null)
                {
                    continue;
                }
                // Interpolation only while limp, never on a bone the Animator is writing -- see RagdollBuilder.MakeBody.
                if (kinematic)
                {
                    body.interpolation = RigidbodyInterpolation.None;
                }
                body.isKinematic = kinematic;
                if (!kinematic)
                {
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                }
                // Colliders stay enabled either way; a kinematic body's
                // collider costs nothing and toggling them is one more thing to
                // get out of step with the kinematic flag.
                if (!kinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }
        }
    }
}
