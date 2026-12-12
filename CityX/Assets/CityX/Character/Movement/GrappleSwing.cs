using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE GRAPPLING HOOK (docs/GRAPPLE_RAGDOLL.md; owner, 2026-12-11: "i just want something that functions as a grappling hook", "it
    /// should let you swing and get mobility like that but it should also let you shorten the rope so you go to the spot on the wall where
    /// you are hooked"). The hook catches where the crosshair points and the rope is as long as the hook is far. Then:
    ///
    /// - THE ROPE TAKES UP ITS OWN SLACK: it shortens by itself until the swing under the hook clears the ground (<see cref="SwingLength"/>),
    ///   which lifts a body hooked from the street off its feet and into the swing. A rope already that short is left alone.
    /// - OFF THE GROUND THE BODY HANGS LIMP from the rope and physics swings it (GrappleSwing.Rope.cs). On its feet it walks and jumps with
    ///   the rope tied to it (this file: the classic swing, a rigid distance on the CharacterController, which also swings a body with no
    ///   ragdoll, and everything behind /grapple classic).
    /// - REEL (Sprint, held) shortens the rope all the way: the body is pulled to the spot it is hooked to. PAY OUT (Crouch, held) lets it
    ///   down.
    /// - FIRE AGAIN catches a new spot without letting go first; at nothing in reach, it lets go.
    /// - JUMP in the air lets go with a hop (over the hook's spot, when the rope is short: a ledge is climbed that way); on the ground it is
    ///   a jump, and the rope stays (for a few seconds of standing: <see cref="OnFootSeconds"/>).
    ///
    /// Owns the whole movement frame while active: PlayerInputReader calls <see cref="Tick"/> instead of PlayerLocomotion.Tick. It keeps a
    /// velocity of its own across frames (PlayerLocomotion works its horizontal speed out afresh each frame) and hands all of it back on
    /// release. Never touches a bone: the Animator is driven with the same speed parameters walking drives.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class GrappleSwing : MonoBehaviour
    {
        public const float MinRopeLength = 2.5f;
        public const float MaxRopeLength = 60.0f;
        public const float MaxRange = 45.0f;

        /// <summary>Air control while swinging upright: what pumps a swing.</summary>
        public const float SwingAccel = 16.0f;

        /// <summary>How fast the rope comes in, reeled or taking up its slack, and how fast it is paid out, m/s.</summary>
        public const float ReelSpeed = 12.0f;

        public const float PayoutSpeed = 7.0f;

        /// <summary>Bled off the upright swing a second while the rope is taut: without any, every landing overshoots.</summary>
        public const float RopeDampingPerSecond = 0.25f;

        /// <summary>Upward kick on a deliberate release, so letting go at the top of an arc is height.</summary>
        public const float ReleaseBoost = 3.5f;

        /// <summary>A ceiling on the upright swing's speed: pushing on a rope kept slack by paying out added speed with nothing to bleed it.</summary>
        public const float MaxSwingSpeed = 35.0f;

        /// <summary>Landed after a swing, the rope goes once the body has stood this long, seconds: skimming a roof keeps the swing.</summary>
        public const float MaxGroundSeconds = 0.35f;

        /// <summary>
        /// A body that only stands with the rope out, the rope not pulling it, keeps it this long, seconds: time to walk to an edge and
        /// step off, not a leash to go about on (with the rope out it cannot sprint, strike or shoot).
        /// </summary>
        public const float OnFootSeconds = 3.0f;

        /// <summary>
        /// The swing's lowest point is kept this far over the ground, metres, measured at the rope's end: an upright body's feet, and for a
        /// limp one the shoulder it hangs from, which is what its legs and the rope's give need under it (<see cref="RopedClearance"/>).
        /// </summary>
        public const float UprightClearance = 1.2f;

        /// <summary>The ground under the swing is looked for this far out from the wall the hook is in, metres.</summary>
        public const float OffTheWall = 1.0f;

        /// <summary>The rope is drawn to a point this far out of the surface the hook is in, metres: drawn to the surface itself, a rope hanging down a wall flickers in and out of it.</summary>
        public const float RopeProudOfTheWall = 0.06f;

        /// <summary>A rope this close to its hook lets go with a hop over the hook's spot, metres past the shortest rope.</summary>
        public const float HopOverWithin = 1.5f;

        /// <summary>
        /// The hop over the hook's spot carries the feet this far over it (a hook is aimed a little under the edge it is meant for), and
        /// once they are over it the body this fast in over the wall's top, for up to this long after the hop: m, m/s, s.
        /// </summary>
        public const float HopOverHeight = 1.6f, HopOverInward = 3.5f, HopOverSeconds = 1.6f;

        /// <summary>Pulled back to while swinging: the hook is on a wall, which already draws the camera in, and the swinging hand came within 1.2 m of it.</summary>
        public const float SwingCameraDistance = 6.5f;

        /// <summary>Set by GrapplingHookItem.OnEquip/OnUnequip: null means nothing is equipped to fire or draw a rope with.</summary>
        public IGrappleLauncher EquippedHook;

        [Tooltip("Gravity while swinging. Defaults to PlayerLocomotion's own, read once in Awake so the two never drift apart.")]
        public float Gravity = 9.8f;

        [Tooltip("Pulled back while swinging (SwingCameraDistance). Optional.")]
        public ThirdPersonCamera OrbitCamera;

        private static RaycastHit[] _groundHits = new RaycastHit[8];

        private float _savedCameraDistance;
        private CharacterController _controller;
        private PlayerLocomotion _locomotion;

        private Vector3 _velocity;

        /// <summary>What the body really moved at last frame, the rope's pull included: what it goes limp with.</summary>
        private Vector3 _moved;

        private Vector3 _anchor;
        private Vector3 _anchorNormal;
        private float _groundUnderSwing;
        private float _ropeLength;
        private float _groundTime;

        /// <summary>The rope is still taking up its slack by itself.</summary>
        private bool _takingUp;

        /// <summary>The rope came in this frame, reeled or taking up: a body being pulled is not cut loose for standing on the ground.</summary>
        private bool _pulling;

        /// <summary>The rope has carried the body through the air since it caught: landing after that ends the swing.</summary>
        private bool _hasSwung;

        /// <summary>The push in over the top of the wall that a hop under its edge still owes, the height the feet must pass first, and how long it waits.</summary>
        private Vector3 _overTheTop;
        private float _overTheTopAbove, _overTheTopFor;

        public bool IsActive { get; private set; }

        /// <summary>The swing's own velocity.</summary>
        public Vector3 Velocity => _velocity;

        public float RopeLength => _ropeLength;

        /// <summary>Where the hook is.</summary>
        public Vector3 Anchor => _anchor;

        /// <summary>The rope is taking up its slack by itself (tests watch it).</summary>
        public bool IsTakingUp => _takingUp;

        /// <summary>The release's final velocity, boost included (tests read it).</summary>
        public Vector3 LastReleaseVelocity { get; private set; }

        private void Awake()
        {
            Bind();
        }

        /// <summary>Finds the controller and the walker. Public because Awake never runs in EditMode, where the rope's physics is tested. Harmless twice.</summary>
        public void Bind()
        {
            _controller = GetComponent<CharacterController>();
            _locomotion = GetComponent<PlayerLocomotion>();
            BindRope();
            if (_locomotion != null)
            {
                Gravity = _locomotion.Gravity;
            }
        }

        /// <summary>
        /// Fires at what <paramref name="origin"/> and <paramref name="direction"/> (the camera's) point at: the rope catches there, the
        /// one already out (if any) let go of for it. False when nothing in reach can be hooked (world geometry only, GrapplingHookItem's
        /// rule), or the body is down and not in the air.
        /// </summary>
        public bool TryFire(Vector3 origin, Vector3 direction)
        {
            if (EquippedHook == null || !CanHook)
            {
                return false;
            }
            if (!EquippedHook.FindAnchor(origin, direction, MaxRange, out Vector3 anchor, out Vector3 normal))
            {
                return false;
            }
            Attach(anchor, null, normal);
            return true;
        }

        /// <summary>
        /// The rope catches at <paramref name="anchor"/> (in a surface facing <paramref name="normal"/>, where that is known) and movement is
        /// <see cref="Tick"/>'s from here. Its length is the distance to the hook; the body carries on at
        /// <paramref name="initialVelocity"/> (what it was moving at, when not given). With a rope already out, that one is let go of
        /// for this one and the body carries on as it is.
        /// </summary>
        public void Attach(Vector3 anchor, Vector3? initialVelocity = null, Vector3 normal = default)
        {
            if (IsActive)
            {
                Rehook(anchor, normal);
                return;
            }
            _anchor = anchor;
            _anchorNormal = normal;
            Fired?.Invoke(new AbilityEvent(Hooked, RopeEnd, Vector3.zero));   // other players draw the rope (GrappleSwing.Remote.cs)
            _ropeLength = Mathf.Clamp(Vector3.Distance(transform.position, anchor), MinRopeLength, MaxRopeLength);
            _velocity = initialVelocity ?? BodyVelocity;
            if (_locomotion != null && _locomotion.enabled && _locomotion.IsGrounded)
            {
                // Standing: pressed down, so the first move finds the ground (a controller only knows it stands on what a move ran into).
                _velocity.y = Mathf.Min(_velocity.y, -2.0f);
            }
            _moved = _velocity;
            _groundTime = 0.0f;
            _hasSwung = false;
            _pulling = false;
            PlanTakeUp(normal);
            // Before IsActive: the ragdoll lets go of an active swing instead of going limp (Ragdoll.GoLimp).
            if (RopeDue())
            {
                TryAttachRope(anchor, _velocity);
            }
            IsActive = true;
            EquippedHook?.ShowRope(RopeEnd);
            if (OrbitCamera != null)
            {
                _savedCameraDistance = OrbitCamera.Distance;
                OrbitCamera.Distance = SwingCameraDistance;
            }
        }

        /// <summary>A new spot caught with the rope already out: the body carries on as it was moving, upright or limp, on the new rope.</summary>
        private void Rehook(Vector3 anchor, Vector3 normal)
        {
            _anchor = anchor;
            _anchorNormal = normal;
            Fired?.Invoke(new AbilityEvent(Hooked, RopeEnd, Vector3.zero));
            _groundTime = 0.0f;
            if (IsRoped)
            {
                MoveRope(anchor);
            }
            else
            {
                _ropeLength = Mathf.Clamp(Vector3.Distance(transform.position, anchor), MinRopeLength, MaxRopeLength);
            }
            PlanTakeUp(normal);
            EquippedHook?.ShowRope(RopeEnd);
        }

        /// <summary>Where the rope is drawn to: the hook's spot, a little proud of the surface it is in.</summary>
        private Vector3 RopeEnd => _anchor + _anchorNormal * RopeProudOfTheWall;

        /// <summary>Finds the ground under the swing (below the hook, a little out from its wall) and says whether the rope has slack to take up.</summary>
        private void PlanTakeUp(Vector3 normal)
        {
            _anchorNormal = normal;
            var outward = new Vector3(normal.x, 0.0f, normal.z);
            Vector3 over = _anchor + (outward.sqrMagnitude > 0.01f ? outward.normalized * OffTheWall : Vector3.zero);
            // With nothing under the hook in reach, any rope swings clear.
            _groundUnderSwing = GroundUnder(over, out float ground) ? ground : _anchor.y - MaxRopeLength - RopedClearance;
            _takingUp = HasSlackToTakeUp;
        }

        /// <summary>
        /// The rope is longer than a swing on this hook can be: as long as it is, the swing's lowest point would be in the ground. Not
        /// when the hook is too low for any swing (it holds, and can be reeled in by hand).
        /// </summary>
        private bool HasSlackToTakeUp => SwingRoom >= ShortestRope && _ropeLength > SwingLength + 0.05f;

        /// <summary>The hook's height over the ground under it, less what the body needs under the rope's end.</summary>
        private float SwingRoom => _anchor.y - _groundUnderSwing - (IsRoped ? RopedClearance : UprightClearance);

        private float ShortestRope => IsRoped ? _ropedShortest : MinRopeLength;

        /// <summary>The longest rope on this hook whose swing clears the ground under it (never under the shortest the rope goes).</summary>
        public float SwingLength => Mathf.Clamp(SwingRoom, ShortestRope, MaxRopeLength);

        /// <summary>The nearest surface below <paramref name="from"/> that is not the body's own; false with none within the rope's reach.</summary>
        private bool GroundUnder(Vector3 from, out float ground)
        {
            int count = CityX.Core.Casts.Ray(from + Vector3.up * 0.3f, Vector3.down, ref _groundHits, MaxRopeLength + MaxRange, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            ground = 0.0f;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _groundHits[i];
                if (hit.collider != null && hit.distance < nearest && !hit.collider.transform.IsChildOf(transform))
                {
                    nearest = hit.distance;
                    ground = hit.point.y;
                }
            }
            return nearest < float.PositiveInfinity;
        }

        /// <summary>
        /// Standing: the controller's last move ran into the ground, or (it only knows that when a move did) the body is not rising and
        /// has the ground right under its feet.
        /// </summary>
        private bool OnItsFeet => _controller.isGrounded || (_velocity.y <= 0.0f && ClearBelow() < StandsWithin);

        /// <summary>Feet this near the ground and not rising are standing on it, metres.</summary>
        public const float StandsWithin = 0.12f;

        /// <summary>How far the body's feet are over what is under them, metres (a long way with nothing there).</summary>
        private float ClearBelow()
        {
            return GroundUnder(transform.position, out float ground) ? transform.position.y - ground : float.PositiveInfinity;
        }

        /// <summary>
        /// Lets go. <paramref name="boosted"/> adds the hop that makes releasing at the top of an arc worth timing; a release forced by
        /// something else (death, a knockdown, unequipping) passes false and only drops the rope.
        /// </summary>
        public void Release(bool boosted)
        {
            if (!IsActive)
            {
                return;
            }
            if (IsRoped)
            {
                ReleaseRope(boosted);
                return;
            }
            IsActive = false;
            _groundTime = 0.0f;
            _takingUp = false;
            if (boosted)
            {
                _velocity += Hop(transform.position.y, _ropeLength - MinRopeLength);
            }
            LastReleaseVelocity = _velocity;
            // All of it carries into the fall: its rise or drop as a jump's, its way across as momentum that outlasts the walker's own
            // slowing-down (PlayerLocomotion.SetResidualVelocity).
            _locomotion?.SetVerticalVelocity(_velocity.y);
            _locomotion?.SetResidualVelocity(_velocity);
            EquippedHook?.HideRope();
            Fired?.Invoke(new AbilityEvent(Unhooked, transform.position, Vector3.zero));
            if (OrbitCamera != null)
            {
                OrbitCamera.Distance = _savedCameraDistance;
            }
        }

        /// <summary>
        /// The kick a deliberate release adds: the plain boost, or, let go of with the rope short under its hook, a hop that carries the
        /// feet (now at <paramref name="feetY"/>) over the hook's spot; the push in over the top of the wall comes once they are over it
        /// (<see cref="TickOverTheTop"/>: against the wall's face it would only be stopped).
        /// </summary>
        private Vector3 Hop(float feetY, float pastShortest)
        {
            float under = _anchor.y - feetY;
            if (pastShortest > HopOverWithin || under <= 0.0f)
            {
                return Vector3.up * ReleaseBoost;
            }
            var inward = new Vector3(-_anchorNormal.x, 0.0f, -_anchorNormal.z);
            if (inward.sqrMagnitude > 0.01f)
            {
                _overTheTop = inward.normalized * HopOverInward;
                _overTheTopAbove = _anchor.y;
                _overTheTopFor = HopOverSeconds;
            }
            float gravity = _locomotion != null ? _locomotion.Gravity * _locomotion.GravityScale : Gravity;
            return Vector3.up * Mathf.Sqrt(2.0f * gravity * (under + HopOverHeight));
        }

        /// <summary>The push a hop under a wall's edge owes, given once the walker has the body and its feet are over the hook's spot.</summary>
        private void TickOverTheTop(float deltaTime)
        {
            if (_overTheTopFor <= 0.0f)
            {
                return;
            }
            _overTheTopFor -= deltaTime;
            if (IsActive)
            {
                _overTheTopFor = 0.0f;   // hooked again: this hop is over
            }
            else if (_locomotion != null && (_ragdoll == null || !_ragdoll.IsLimp) && transform.position.y >= _overTheTopAbove)
            {
                _locomotion.SetResidualVelocity(_overTheTop);
                _overTheTopFor = 0.0f;
            }
        }

        /// <summary>
        /// The whole movement frame on the rope. <paramref name="jumpPressed"/> is a jump on the ground and a boosted release in the air;
        /// <paramref name="firePressed"/> catches a new spot along <paramref name="aim"/> or, with nothing there (or no aim given), lets go.
        /// </summary>
        public void Tick(Vector2 moveInput, float yawDegrees, bool jumpPressed, bool firePressed, bool reelHeld, bool payoutHeld,
            float deltaTime, Ray? aim = null)
        {
            if (!IsActive)
            {
                return;
            }
            if (!IsRoped && _ragdoll != null && _ragdoll.IsLimp)
            {
                Release(false);   // knocked down with the rope out: a body that is down and not hanging from it has let go
                return;
            }
            if (IsRoped || (RopeDue() && TryAttachRope(_anchor, _moved)))
            {
                TickRoped(moveInput, yawDegrees, jumpPressed, firePressed, reelHeld, payoutHeld, deltaTime, aim);
                return;
            }

            bool grounded = OnItsFeet;
            if (firePressed && (aim == null || !TryFire(aim.Value.origin, aim.Value.direction)))
            {
                Release(false);
                _controller.Move(_velocity * deltaTime);   // one more step, so the body does not sit a frame waiting for the walker
                return;
            }
            if (jumpPressed && !grounded)
            {
                Release(true);
                _controller.Move(_velocity * deltaTime);
                return;
            }

            // On the ground the body walks and jumps as it does with no rope (a rope does not make the street ice); in the air it falls and
            // the keys push the swing.
            Vector3 push = new LocomotionInput { Move = moveInput, YawDegrees = yawDegrees }.WorldDirection();
            if (grounded)
            {
                float pace = _locomotion != null ? _locomotion.WalkSpeed : 4.0f;
                _velocity.x = push.x * pace;
                _velocity.z = push.z * pace;
                _velocity.y = jumpPressed ? (_locomotion != null ? _locomotion.JumpVelocity : 4.5f) : -2.0f;   // (pressed down: the ground under it is found again each frame)
            }
            else
            {
                _velocity.y -= Gravity * deltaTime;
                _velocity += push * SwingAccel * deltaTime;
            }

            // The rope's length: paid out, reeled all the way in, or taking up its own slack as far as the swing needs.
            float before = _ropeLength;
            if (payoutHeld)
            {
                _takingUp = false;
                _ropeLength = Mathf.Min(MaxRopeLength, _ropeLength + PayoutSpeed * deltaTime);
            }
            else if (reelHeld)
            {
                _ropeLength = Mathf.Max(MinRopeLength, _ropeLength - ReelSpeed * deltaTime);
            }
            else if (_takingUp)
            {
                _ropeLength = Mathf.Max(SwingLength, _ropeLength - ReelSpeed * deltaTime);
            }
            _takingUp &= HasSlackToTakeUp;
            _pulling = _ropeLength < before;

            if (_velocity.magnitude > MaxSwingSpeed)
            {
                _velocity = _velocity.normalized * MaxSwingSpeed;
            }

            // The rope is a rigid distance, not a spring: past its length, the part of the velocity that stretches it is taken away (what is
            // left is what a pendulum swings on) and the body is put back on the rope's sphere. That step goes into this frame's Move, not
            // into transform.position: a CharacterController does not take a bare write to its transform between its moves.
            Vector3 toAnchor = _anchor - transform.position;
            float distance = toAnchor.magnitude;
            Vector3 correction = Vector3.zero;
            bool taut = distance > _ropeLength && distance > 0.001f;
            if (taut)
            {
                Vector3 direction = toAnchor / distance;
                float outward = Vector3.Dot(_velocity, -direction);
                if (outward > 0.0f)
                {
                    _velocity += direction * outward;
                }
                _velocity *= Mathf.Exp(-RopeDampingPerSecond * deltaTime);
                correction = _anchor - direction * _ropeLength - transform.position;
            }
            _hasSwung |= taut && !grounded;

            EquippedHook?.UpdateRope(RopeEnd);

            Vector3 beforeMove = transform.position;
            Vector3 intendedMotion = _velocity * deltaTime + correction;
            _controller.Move(intendedMotion);
            Vector3 achievedMotion = transform.position - beforeMove;
            _moved = Vector3.ClampMagnitude(deltaTime > 0.0f ? achievedMotion / deltaTime : _velocity, RopedMaxSpeed);

            // Against a wall the body stops and the velocity, which nothing else checks against what really moved, would climb for ever: it
            // is scaled by the share of this frame's move that happened. Not on the ground, where the floor blocks the downward part every
            // frame and the rest of the move is free.
            float intendedDistance = intendedMotion.magnitude;
            if (!grounded && intendedDistance > 0.0001f)
            {
                _velocity *= Mathf.Clamp01(achievedMotion.magnitude / intendedDistance);
            }

            bool standing = OnItsFeet;
            _locomotion?.DriveAnimatorFromExternalVelocity(_velocity, standing, deltaTime);

            // Landed after a swing, and not being pulled: the swing is over. A body that only ever stood with the rope keeps it a while.
            _groundTime = standing && !_pulling ? _groundTime + deltaTime : 0.0f;
            if (_groundTime >= (_hasSwung ? MaxGroundSeconds : OnFootSeconds))
            {
                Release(false);
            }
        }
    }
}
