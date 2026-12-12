using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE ROPE SWING AS A RAGDOLL (docs/GRAPPLE_RAGDOLL.md; owner, 2026-10-28: "try making it so the body goes ragdoll while swinging but
    /// the rope is connected to the hand", and 2026-12-11: "i do like the ragdoll aspect of it"). Off the ground with the rope taut the
    /// body goes limp exactly as a knockdown does (Ragdoll.Activate) and physics is the swing: the rope is a ConfigurableJoint on the
    /// torso's rigidbody at the right shoulder, tied to the hook, its linear limit the rope's length (soft, so a slack rope goes taut
    /// without a snap); the arm is pulled up the rope line, so the hand holds the rope the hook draws. Nothing kinematic is moved and the
    /// root is never moved while the body is limp.
    ///
    /// The rope comes in by a WINCH, not by shrinking the limit under a hanging body: every body of the ragdoll is pushed toward the hook
    /// alike (as gravity pulls them alike, so no joint is strained), and the limit follows the body in, so it cannot swing back out. That
    /// is the rope taking up its slack after it catches, and the reel that pulls the body all the way to the hook's spot.
    ///
    /// Let go, the body flips back onto its feet in the air (Ragdoll.Recover) and flies on with what it had, the walker's again: to land
    /// running, grab a wall, or fire the next hook. Other players see the rope (GrappleSwing.Remote.cs) and the body on it, posed as the
    /// owner's is (NetworkedRagdollSync).
    /// </summary>
    public sealed partial class GrappleSwing
    {
        /// <summary>The ragdoll swing on (the default) or the classic controller swing in the air too (/grapple classic).</summary>
        public static bool RagdollMode = true;

        /// <summary>
        /// The rope's limit is soft: this stiff and this damped (a hard limit snaps a slack rope taut in one step; at 2500 it was a bungee).
        /// At 15000 and 600, a swing that keeps its speed gave 64 cm at the bottom and bounced there (the limp body weighs some 200 kg, at
        /// the ragdoll's density): stiffer, and damped near to dead.
        /// </summary>
        public const float RopeSpring = 60000.0f;

        public const float RopeDamper = 4500.0f;

        /// <summary>Past this much beyond its length the rope is projected back (the solver alone let a heavy, fast body drift metres past a soft limit).</summary>
        public const float RopeProjectionMetres = 0.15f;

        /// <summary>The hanging body's bodies are held under this speed, m/s.</summary>
        public const float RopedMaxSpeed = 18.0f;

        /// <summary>
        /// The arm holds the rope: the hand is drawn to the point an arm's length up the rope from the shoulder, this stiffly (1/s²) and
        /// this damped (1/s), by no more than this (m/s²). A steady pull toward the hook was not enough at the bottom of a swing that
        /// keeps its speed: the arm hung at the hip and the rope came out of a hand that was not on it.
        /// </summary>
        public const float ArmHoldStiffness = 160.0f, ArmHoldDamping = 24.0f, ArmHoldMost = 140.0f;

        /// <summary>
        /// On the rope the right shoulder swings this far, degrees: as the ragdoll has it (70 from the arms-out pose its joints are
        /// measured in) the arm cannot point up at a hook overhead, and what held it there pulled the joint apart instead.
        /// </summary>
        public const float RopedShoulderSwing = 130.0f;

        /// <summary>
        /// The swing pulls at the body by no more than this, m/s²: on a short rope its bodies are held to the speed that gives it (their
        /// speed squared over the rope's length). Reeled in from a long swing, a body kept its speed on a rope of a metre and whipped
        /// round the hook, its joints 29 cm apart.
        /// </summary>
        public const float RopedMostPull = 40.0f;

        /// <summary>Pulled up off the ground, a body goes limp once its feet are this far over it, metres: limp on the ground, its legs fold under it.</summary>
        public const float LiftedClear = 0.6f;

        /// <summary>The keys' push on the hanging body, m/s² on every body of it: what steers and pumps the swing.</summary>
        public const float RopedPush = 5.0f;

        /// <summary>
        /// A rope that goes taut on a body moving away from its hook stops it by a push on every body of it alike, this hard for each
        /// m/s it is moving out (1/s) and no harder than this (m/s²). Left to the rope's joint alone, the torso stopped in a step and the
        /// limbs carried on: 32 cm between the joints as a new hook caught a body in flight.
        /// </summary>
        public const float CatchGain = 14.0f, CatchMost = 140.0f;

        /// <summary>
        /// The wall the hook is in is come to gently: within this far of it (m) the body moves toward it no faster than this (m/s) and
        /// what its distance out allows (1/s of it), held to that by a push on every body alike (this hard for each m/s over, 1/s, and no
        /// harder than this, m/s²). A hook is always in a wall, and a swing under it ends on that wall: at the swing's own speed.
        /// </summary>
        public const float WallCushionWithin = 3.0f, WallCushionSpeed = 2.5f, WallCushionPerMetre = 3.0f, WallCushionGain = 10.0f, WallCushionMost = 70.0f;

        /// <summary>
        /// On the rope a body keeps its speed: its bodies' own drag (Ragdoll.LinearDamping, which settles a knocked-down body) took nearly
        /// half a swing's speed every second, and a pendulum that dies is not getting anybody anywhere.
        /// </summary>
        public const float RopedLinearDamping = 0.05f;

        /// <summary>
        /// The winch: the hardest it pushes the body toward the hook, m/s² (over the limp body's gravity, which it lifts against, and
        /// over what a fast swing throws it outward by: at 40 a body swinging at 15 m/s on 7 m of rope could not be reeled in at all);
        /// how hard it corrects toward the speed the rope comes in at, 1/s; and over how much rope it eases in to where it stops.
        /// </summary>
        public const float WinchAccel = 90.0f, WinchGain = 10.0f, WinchEaseMetres = 2.0f;

        /// <summary>The slowest the winch draws while it still has rope to take, m/s: it arrives, and does not creep for ever.</summary>
        public const float WinchSlowest = 1.0f;

        /// <summary>
        /// What a limp body needs under the shoulder it hangs from at the bottom of its swing, metres: its length below the shoulder, the
        /// rope's give, and room for its legs to trail.
        /// </summary>
        public const float RopedClearance = 3.6f;

        /// <summary>The shortest a limp body's rope goes is its arm's length and this, metres: reeled all the way in, its hand is on the hook's spot.</summary>
        public const float PastTheArm = 0.15f;

        /// <summary>A body goes limp on a taut rope only with this much air under its feet, metres, or while the rope is pulling it up: a hop on the spot is not a swing.</summary>
        public const float LimpClearance = 2.0f;

        /// <summary>Lying on the ground with the rope still on it and not pulling, the body lets go and gets up after this long, seconds.</summary>
        public const float LandSettleSeconds = 0.4f;

        /// <summary>How close to taut the rope must be, metres short of its length, before a body off the ground hangs from it.</summary>
        public const float TautWithin = 0.3f;

        private Ragdoll _ragdoll;
        private PlayerVitals _vitals;
        private ConfigurableJoint _rope;
        private Rigidbody _hand;
        private Transform _handBone;
        private float _ropedShortest = MinRopeLength;
        private float _armLength;
        private CharacterJoint _shoulder;
        private SoftJointLimit _shoulderSwing1, _shoulderSwing2;
        private static Collider[] _wallHits = new Collider[16];
        private float _landed;
        private float[] _dampingBefore;

        /// <summary>Swinging as a ragdoll on the rope (the body limp, the rope joint on its shoulder).</summary>
        public bool IsRoped { get; private set; }

        /// <summary>Let go of the rope and still limp, where it could not flip back up (a copy, a body with no walker): it lands and gets up by itself.</summary>
        public bool IsFlyingLimp { get; private set; }

        /// <summary>The rope joint while roped (tests look at it), or null.</summary>
        public ConfigurableJoint Rope => _rope;

        private void BindRope()
        {
            _ragdoll = GetComponent<Ragdoll>();
            _vitals = GetComponent<PlayerVitals>();
        }

        /// <summary>Limp, and in a state a rope can be tied to: flying after a release, or flipping back up.</summary>
        private bool LimpInTheAir => _ragdoll != null && _ragdoll.IsLimp && !_ragdoll.IsStandingUp && !_ragdoll.IsHeld
            && (_ragdoll.IsRecovering || IsFlyingLimp || IsRoped);

        /// <summary>A hook can be fired: the body is on its feet (or in the air on them), or limp in the air off a rope; and alive.</summary>
        private bool CanHook => (_vitals == null || !_vitals.IsDead) && (_ragdoll == null || !_ragdoll.IsLimp || LimpInTheAir);

        /// <summary>What the body is moving at now, limp or not.</summary>
        private Vector3 BodyVelocity
        {
            get
            {
                if (_ragdoll != null && _ragdoll.IsLimp && _ragdoll.Torso != null && !_ragdoll.Torso.isKinematic)
                {
                    return _ragdoll.Torso.linearVelocity;
                }
                return _locomotion != null ? _locomotion.Velocity : Vector3.zero;
            }
        }

        /// <summary>
        /// Hanging is due: the ragdoll swing is on and the body is off the ground with the rope taut, and either there is air under it to
        /// swing through or the rope is pulling it up to a hook high enough to hang from (pulled along to a low one it stays on its feet:
        /// limp, it would be dragged along the street). A body already limp in the air (let go of the last rope, flipping) hangs at once.
        /// </summary>
        private bool RopeDue()
        {
            if (!RagdollMode || _ragdoll == null || _ragdoll.Torso == null || _controller == null)
            {
                return false;
            }
            if (_ragdoll.IsLimp)
            {
                return LimpInTheAir && !IsRoped;
            }
            if (OnItsFeet || Vector3.Distance(transform.position, _anchor) < _ropeLength - TautWithin)
            {
                return false;
            }
            float clear = ClearBelow();
            bool pulledUp = (_takingUp || _pulling) && _anchor.y - _groundUnderSwing >= RopedClearance && clear >= LiftedClear;
            return pulledUp || clear >= LimpClearance;
        }

        /// <summary>The body goes limp (if it is not) and the rope ties its shoulder to <paramref name="anchor"/>. False when there is no ragdoll to hang.</summary>
        private bool TryAttachRope(Vector3 anchor, Vector3 velocity)
        {
            if (!RagdollMode || _ragdoll == null || _ragdoll.Torso == null || IsRoped)
            {
                return false;
            }
            Animator animator = GetComponentInChildren<Animator>();
            Transform handBone = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            Transform shoulderBone = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightUpperArm) : null;
            Transform forearmBone = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightLowerArm) : null;
            Rigidbody forearm = forearmBone != null ? forearmBone.GetComponent<Rigidbody>() : null;
            Rigidbody torso = _ragdoll.Torso;
            if (forearm == null || handBone == null || shoulderBone == null)
            {
                return false;
            }
            if (!_ragdoll.IsLimp || _ragdoll.IsRecovering)
            {
                // The ragdoll lets go of an active swing instead of going limp (a knockdown on the rope drops it): this is the swing itself
                // asking, so it is not active for the asking.
                bool active = IsActive;
                IsActive = false;
                _ragdoll.Activate(velocity);
                IsActive = active;
            }
            if (!_ragdoll.IsLimp || torso.isKinematic)
            {
                return false;
            }
            IsFlyingLimp = false;
            _hand = forearm;
            _handBone = handBone;
            _armLength = Vector3.Distance(shoulderBone.position, forearmBone.position) + Vector3.Distance(forearmBone.position, handBone.position);
            // The load goes into the torso at the right shoulder: hung from the forearm's own body, the body's whole weight came down the
            // arm's two joints and the solver let them part by 30-45 cm. The arm holds the rope line by a pull of its own (TickRoped).
            _ropedShortest = _armLength + PastTheArm;
            _rope = torso.gameObject.AddComponent<ConfigurableJoint>();
            _rope.autoConfigureConnectedAnchor = false;
            _rope.connectedBody = null;
            _rope.anchor = torso.transform.InverseTransformPoint(shoulderBone.position);
            _rope.projectionMode = JointProjectionMode.PositionAndRotation;
            _rope.projectionDistance = RopeProjectionMetres;
            _rope.xMotion = ConfigurableJointMotion.Limited;
            _rope.yMotion = ConfigurableJointMotion.Limited;
            _rope.zMotion = ConfigurableJointMotion.Limited;
            _rope.angularXMotion = ConfigurableJointMotion.Free;
            _rope.angularYMotion = ConfigurableJointMotion.Free;
            _rope.angularZMotion = ConfigurableJointMotion.Free;
            _rope.linearLimitSpring = new SoftJointLimitSpring { spring = RopeSpring, damper = RopeDamper };
            _rope.enablePreprocessing = true;
            _rope.enableCollision = false;
            IsRoped = true;
            MoveRope(anchor);
            _takingUp = HasSlackToTakeUp;   // (measured again: a limp body needs more under it than one on its feet)
            _hasSwung = true;
            _landed = 0.0f;

            _shoulder = shoulderBone.GetComponent<CharacterJoint>();
            if (_shoulder != null)
            {
                _shoulderSwing1 = _shoulder.swing1Limit;
                _shoulderSwing2 = _shoulder.swing2Limit;
                SoftJointLimit wide = _shoulderSwing1;
                wide.limit = RopedShoulderSwing;
                _shoulder.swing1Limit = wide;
                wide = _shoulderSwing2;
                wide.limit = RopedShoulderSwing;
                _shoulder.swing2Limit = wide;
            }

            Rigidbody[] bodies = _ragdoll.Bodies;
            _dampingBefore = new float[bodies.Length];
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] != null)
                {
                    _dampingBefore[i] = bodies[i].linearDamping;
                    bodies[i].linearDamping = RopedLinearDamping;
                }
            }
            return true;
        }

        /// <summary>The rope's far end put at <paramref name="anchor"/>, the rope as long as the shoulder is from it: nothing is yanked.</summary>
        private void MoveRope(Vector3 anchor)
        {
            _rope.connectedAnchor = anchor;
            _ropeLength = Mathf.Clamp(Vector3.Distance(Shoulder, anchor), _ropedShortest, MaxRopeLength);
            _rope.linearLimit = new SoftJointLimit { limit = _ropeLength, contactDistance = 0.05f };
        }

        /// <summary>Where the rope pulls on the body.</summary>
        private Vector3 Shoulder => _rope.transform.TransformPoint(_rope.anchor);

        /// <summary>One frame on the rope: a new hook or a release when asked; the keys' push; the rope paid out, or winched in; the arm up the rope.</summary>
        private void TickRoped(Vector2 moveInput, float yawDegrees, bool jumpPressed, bool firePressed, bool reelHeld, bool payoutHeld,
            float deltaTime, Ray? aim)
        {
            if (_rope == null || _ragdoll == null || !_ragdoll.IsLimp || _ragdoll.IsStandingUp || (_vitals != null && _vitals.IsDead))
            {
                ReleaseRope(false, flipUp: false);   // the body stood up or died under the rope: the rope goes
                return;
            }
            if (firePressed && (aim == null || !TryFire(aim.Value.origin, aim.Value.direction)))
            {
                ReleaseRope(false);
                return;
            }
            if (jumpPressed)
            {
                ReleaseRope(true);
                return;
            }

            // Forces are asked for once a frame and taken once a physics step: each is scaled so a second's worth is the same at any frame rate.
            float share = Time.fixedDeltaTime > 0.0f ? deltaTime / Time.fixedDeltaTime : 1.0f;
            Rigidbody[] bodies = _ragdoll.Bodies;
            Vector3 toHook = _anchor - Shoulder;
            float distance = toHook.magnitude;
            Vector3 along = distance > 0.01f ? toHook / distance : Vector3.up;

            float before = _ropeLength;
            if (payoutHeld)
            {
                _takingUp = false;
                _ropeLength = Mathf.Min(MaxRopeLength, _ropeLength + PayoutSpeed * deltaTime);
            }
            float target = payoutHeld ? _ropeLength : reelHeld ? _ropedShortest : _takingUp ? SwingLength : _ropeLength;
            _pulling = target < _ropeLength - 0.02f;
            Vector3 push = new LocomotionInput { Move = moveInput, YawDegrees = yawDegrees }.WorldDirection() * RopedPush;
            if (_pulling)
            {
                // The winch: toward the speed the rope comes in at (easing in to where it stops), by a push on every body alike.
                float closing = Vector3.Dot(_ragdoll.Torso.linearVelocity, along);
                float wanted = Mathf.Min(ReelSpeed, Mathf.Max(WinchSlowest, ReelSpeed * (_ropeLength - target) / WinchEaseMetres));
                push += along * Mathf.Clamp((wanted - closing) * WinchGain, 0.0f, WinchAccel);
                _ropeLength = Mathf.Max(target, Mathf.Min(_ropeLength, distance));
            }
            if (distance >= _ropeLength - 0.05f)
            {
                float outward = -Vector3.Dot(_ragdoll.Torso.linearVelocity, along);
                if (outward > 0.0f)
                {
                    push += along * Mathf.Min(outward * CatchGain, CatchMost);   // the catch
                }
            }
            if (Mathf.Abs(_anchorNormal.y) < 0.5f && _anchorNormal.sqrMagnitude > 0.5f)
            {
                var outFromWall = new Vector3(_anchorNormal.x, 0.0f, _anchorNormal.z).normalized;
                float off = Vector3.Dot(_ragdoll.Torso.position - _anchor, outFromWall);
                float toward = -Vector3.Dot(_ragdoll.Torso.linearVelocity, outFromWall);
                float allowed = WallCushionSpeed + Mathf.Max(0.0f, off) * WallCushionPerMetre;
                if (off > -0.5f && off < WallCushionWithin && toward > allowed)
                {
                    push += outFromWall * Mathf.Min((toward - allowed) * WallCushionGain, WallCushionMost);   // the cushion
                }
            }
            _takingUp &= HasSlackToTakeUp;
            if (!Mathf.Approximately(_ropeLength, before))
            {
                _rope.linearLimit = new SoftJointLimit { limit = _ropeLength, contactDistance = 0.05f };
            }

            float fastest = Mathf.Min(RopedMaxSpeed, Mathf.Sqrt(RopedMostPull * Mathf.Max(distance, _ropedShortest)));
            foreach (Rigidbody body in bodies)
            {
                if (body == null)
                {
                    continue;
                }
                if (push.sqrMagnitude > 0.0001f)
                {
                    body.AddForce(push * share, ForceMode.Acceleration);
                }
                // Its speed across the rope is what is held down: along the rope it is the winch's to say, and a swing held to its cap by
                // slowing all of it could not be reeled in at all.
                Vector3 moving = body.linearVelocity;
                float radial = Vector3.Dot(moving, along);
                Vector3 across = moving - along * radial;
                if (across.sqrMagnitude > fastest * fastest || Mathf.Abs(radial) > RopedMaxSpeed)
                {
                    body.linearVelocity = along * Mathf.Clamp(radial, -RopedMaxSpeed, RopedMaxSpeed) + Vector3.ClampMagnitude(across, fastest);
                }
            }
            if (_hand != null && _handBone != null)
            {
                // The arm up the rope: the hand held an arm's length from the shoulder toward the hook, moving as the torso moves.
                Vector3 off = Shoulder + along * Mathf.Min(_armLength, distance) - _handBone.position;
                Vector3 drift = _hand.linearVelocity - _ragdoll.Torso.linearVelocity;
                Vector3 hold = Vector3.ClampMagnitude(off * ArmHoldStiffness - drift * ArmHoldDamping, ArmHoldMost);
                _hand.AddForce(hold * share, ForceMode.Acceleration);
            }
            _velocity = _ragdoll.Torso.linearVelocity;
            // On a rope nobody is falling: the fall is counted from where the rope is let go of.
            _vitals?.ResetFallTracking(_ragdoll.Torso.position.y);
            EquippedHook?.UpdateRope(RopeEnd);

            // Let down onto the ground and lying there: the rope goes and the body gets up.
            _landed = _ragdoll.IsOnGround && _ragdoll.IsRestingOnGround && !_pulling ? _landed + deltaTime : 0.0f;
            if (_landed >= LandSettleSeconds)
            {
                ReleaseRope(false);
            }
        }

        /// <summary>
        /// The rope goes. The body flies on with the torso's velocity (a boosted release adds the hop to every body) and, unless
        /// <paramref name="flipUp"/> is false (it died, or stood up under the rope), flips back onto its feet in the air.
        /// </summary>
        private void ReleaseRope(bool boosted, bool flipUp = true)
        {
            if (!IsRoped)
            {
                return;
            }
            float feetY = _rope != null ? Shoulder.y - (RopedClearance - UprightClearance) : transform.position.y;
            IsRoped = false;
            IsActive = false;
            _groundTime = 0.0f;
            _takingUp = false;
            _pulling = false;
            if (_rope != null)
            {
                Destroy(_rope);
                _rope = null;
            }
            Rigidbody[] bodies = _ragdoll != null ? _ragdoll.Bodies : null;
            for (int i = 0; bodies != null && _dampingBefore != null && i < bodies.Length && i < _dampingBefore.Length; i++)
            {
                if (bodies[i] != null)
                {
                    bodies[i].linearDamping = _dampingBefore[i];
                }
            }
            _dampingBefore = null;
            if (_shoulder != null)
            {
                _shoulder.swing1Limit = _shoulderSwing1;
                _shoulder.swing2Limit = _shoulderSwing2;
                _shoulder = null;
            }
            bool underItsHook = boosted && _ropeLength - _ropedShortest <= HopOverWithin;
            Vector3 velocity = _ragdoll != null && _ragdoll.Torso != null ? _ragdoll.Torso.linearVelocity : _velocity;
            if (boosted && bodies != null)
            {
                Vector3 hop = Hop(feetY, _ropeLength - _ropedShortest);
                velocity += hop;
                foreach (Rigidbody body in bodies)
                {
                    if (body != null)
                    {
                        body.linearVelocity += hop;
                    }
                }
            }
            _velocity = velocity;
            LastReleaseVelocity = velocity;
            EquippedHook?.HideRope();
            Fired?.Invoke(new AbilityEvent(Unhooked, transform.position, Vector3.zero));
            if (OrbitCamera != null)
            {
                OrbitCamera.Distance = _savedCameraDistance;
            }
            _landed = 0.0f;

            // Back on its feet in the air, facing the way it flies: the walker has it again once the flip is round.
            var level = new Vector3(velocity.x, 0.0f, velocity.z);
            bool flipped = flipUp && _ragdoll != null && (_vitals == null || !_vitals.IsDead)
                && _ragdoll.Recover(level.sqrMagnitude > 0.25f ? level.normalized : transform.forward);
            IsFlyingLimp = !flipped && _ragdoll != null && _ragdoll.IsLimp;
            if (flipped && underItsHook)
            {
                ClearOfTheWall();
            }
        }

        /// <summary>
        /// Let go of right under its hook, the body hung against the wall the hook is in, and the capsule the flip stands up where it
        /// hung starts inside that wall: a capsule that starts in a wall is stopped by it whichever way it moves, and the hop went
        /// nowhere. It is stepped out along the wall's facing until it is clear.
        /// </summary>
        private void ClearOfTheWall()
        {
            var outward = new Vector3(_anchorNormal.x, 0.0f, _anchorNormal.z);
            if (outward.sqrMagnitude < 0.01f || _controller == null)
            {
                return;
            }
            outward.Normalize();
            const float Step = 0.08f;
            const int MostSteps = 12;
            float radius = _controller.radius, half = Mathf.Max(0.0f, _controller.height * 0.5f - radius);
            for (int step = 0; step < MostSteps; step++)
            {
                Vector3 middle = transform.TransformPoint(_controller.center);
                int count = CityX.Core.Overlaps.Capsule(middle + Vector3.up * half, middle - Vector3.up * half, radius, ref _wallHits, ~0, QueryTriggerInteraction.Ignore);
                bool inSomething = false;
                for (int i = 0; i < count && !inSomething; i++)
                {
                    inSomething = _wallHits[i] != null && !_wallHits[i].transform.IsChildOf(transform);
                }
                if (!inSomething)
                {
                    break;
                }
                transform.position += outward * Step;
                Physics.SyncTransforms();
            }
        }

        /// <summary>Let go of and still limp (it could not flip up): the body lands and gets up by itself once it has lain still a moment.</summary>
        private void TickFlyingLimp(float deltaTime)
        {
            if (!IsFlyingLimp)
            {
                return;
            }
            // Dead (the rope dropped by a killing blow), the body stays down: it does not get up by itself.
            if (_ragdoll == null || !_ragdoll.IsLimp || (_vitals != null && _vitals.IsDead))
            {
                IsFlyingLimp = false;
                return;
            }
            if (!_ragdoll.IsRestingOnGround)
            {
                _landed = 0.0f;
                return;
            }
            _landed += deltaTime;
            if (_landed >= LandSettleSeconds && !_ragdoll.IsStandingUp)
            {
                _ragdoll.BeginStandingUp(force: true);
            }
        }

        private void Update()
        {
            TickFlyingLimp(Time.deltaTime);
            TickOverTheTop(Time.deltaTime);
            DrawRemoteRope();
        }
    }
}
