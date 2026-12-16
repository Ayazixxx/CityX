using UnityEngine;
using UnityEngine.InputSystem;

namespace CityX.Character
{
    /// <summary>
    /// THE JUMP AND THE DASH: Space, charged by holding it once Super Jump is learnt, and a double-tapped sprint.
    /// </summary>
    public sealed partial class PlayerInputReader
    {
        /// <summary>
        /// How long after tapping sprint a second tap still counts as a dash.
        ///
        /// A press-release-press inside this window is the double-tap; a single
        /// press, or sprint simply held down, never crosses it, because the
        /// timer only starts on the FIRST press and is consumed the moment a
        /// second one lands. 0.3s is generous enough to catch a deliberate
        /// double-tap without firing on two unrelated ones.
        /// </summary>
        public const float DoubleTapSeconds = 0.3f;

        private float _sprintTapWindow;

        /// <summary>
        /// How long held space takes to reach a FULL charge -- Saints Row
        /// 4's own charge jump, sized only as a first test value: hold less
        /// and the release scales smoothly down toward an ordinary jump
        /// (see PlayerLocomotion.ChargedJumpHeightMultiplier for what
        /// "full" means in real height), hold longer and it just caps here.
        /// </summary>
        public const float ChargedJumpMaxHoldSeconds = 1.5f;

        private bool _jumpHeld;

        /// <summary>The air jump of this time off the ground has been used (the Double Jump skill): one until the feet are down again.</summary>
        private bool _airJumpSpent;

        /// <summary>
        /// THE DOUBLE JUMP (owner, 2026-11-27: "add double jump to the movement skill tree"): Space pressed in the air jumps once more, once
        /// learnt. One a time off the ground: landing gives it back. Not with something else that takes Space in the air: a jetpack (whose
        /// flight Space starts there), a parachute that has the body, a sword spin holding it, or deep water.
        /// </summary>
        private bool TickDoubleJump(GameControls controls, bool spinHoldsTheBody)
        {
            if (_locomotion.IsGrounded)
            {
                _airJumpSpent = false;
                return false;
            }
            if (_airJumpSpent || !controls.Jump.Pressed || spinHoldsTheBody || EquippedFlightGear != null || ParachuteDrives
                || _locomotion.IsFloating || !_skills.Knows(SkillCatalog.DoubleJump))
            {
                return false;
            }
            _airJumpSpent = true;
            return true;
        }

        private float _jumpHeldSeconds;

        /// <summary>The last frame the keys could jump: one missed, something else had the body.</summary>
        private int _lastJumpFrame = -10;

        private readonly JumpGrace _jumpGrace = new JumpGrace();

        /// <summary>
        /// Space's jump from the ground: whether one is being charged (Super Jump), whether one goes this frame and how far it was charged, and whether
        /// it goes from a moment past an edge (<see cref="JumpGrace"/>). Not with a jetpack or wings on or a parachute that has the body: in the air Space
        /// is theirs at once.
        /// </summary>
        private void TickJump(GameControls controls, bool spinHoldsTheBody, float deltaTime,
            out bool charging, out bool jumps, out float chargeFraction, out bool offAnEdge)
        {
            bool grounded = _locomotion.IsGrounded, pressed = controls.Jump.Pressed && !spinHoldsTheBody;
            if (_lastJumpFrame != Time.frameCount - 1)
            {
                _jumpHeld = false;   // a charge that something else interrupted (a wall grab, a vault or a swing took the frame) is dropped, never paid out later
                _jumpGrace.Forget();
            }
            _lastJumpFrame = Time.frameCount;
            if (EquippedFlightGear != null || ParachuteDrives || _locomotion.IsFloating || spinHoldsTheBody)
            {
                _jumpGrace.Forget();
            }
            else
            {
                _jumpGrace.Tick(grounded, _locomotion.VerticalVelocity > 0.0f, pressed, deltaTime);
            }
            offAnEdge = _jumpGrace.IsJustOffAnEdge;
            bool asked = pressed || _jumpGrace.HasAKeptPress;

            if (_skills.Knows(SkillCatalog.SuperJump) && !spinHoldsTheBody && !(offAnEdge && pressed))   // (no time to charge one there)
            {
                TickJumpCharge(controls, grounded || offAnEdge, asked, deltaTime, out charging, out jumps, out chargeFraction);
                // The leap's own height never hurts its landing (PlayerVitals.ForgiveFallAbove).
                if (jumps && chargeFraction > 0.0f && (grounded || offAnEdge))
                {
                    _vitals?.ForgiveFallAbove(transform.position.y);
                }
            }
            else
            {
                charging = _jumpHeld = false;
                chargeFraction = 0.0f;
                jumps = asked && (grounded || offAnEdge);
            }
            if (jumps)
            {
                _jumpGrace.Forget();
            }
        }

        /// <summary>
        /// Space, held then released -- the same shape TickCombat's own
        /// punch-hold uses, and for the same reason: how high this should
        /// send the body is not known until release.
        ///
        /// UNLIKE THE PUNCH, THIS NEVER FIRES ON A BARE PRESS. There is no
        /// "light jump on press, heavy jump replaces it on a long-enough
        /// hold" branch here, because a tap and a hold are the SAME gesture
        /// at opposite ends of one continuous charge: a near-instant release
        /// reports a JumpChargeFraction near 0, which PlayerLocomotion's own
        /// height math already resolves to an ordinary jump. One mechanic,
        /// not two competing ones.
        ///
        /// A CHARGE ONLY STARTS GROUNDED (or a moment past an edge, as an
        /// ordinary jump), and CANCELS -- reporting a release with whatever fraction
        /// it had reached, so the animator still has a way out of the pose
        /// -- the moment the ground disappears out from under it, rather
        /// than letting a charge that started on solid ground pay out as a
        /// mid-air launch once it releases.
        ///
        /// Only once Super Jump is learnt (<see cref="TickJump"/>): without it Space is a plain jump at once.
        /// </summary>
        private void TickJumpCharge(GameControls controls, bool grounded, bool asked, float deltaTime,
            out bool chargingJumpNow, out bool jumpReleased, out float chargeFraction)
        {
            chargingJumpNow = false;
            jumpReleased = false;
            chargeFraction = 0.0f;

            if (asked && grounded && !_jumpHeld)
            {
                _jumpHeld = true;
                _jumpHeldSeconds = 0.0f;
            }

            if (!_jumpHeld)
            {
                return;
            }

            if (!grounded || !controls.Jump.Held)   // (a press kept from the air may be let go already: a tap)
            {
                _jumpHeld = false;
                jumpReleased = true;
                chargeFraction = ChargedJumpMaxHoldSeconds > 0.0f
                    ? Mathf.Clamp01(_jumpHeldSeconds / ChargedJumpMaxHoldSeconds)
                    : 1.0f;
                return;
            }

            if (controls.Jump.Held)
            {
                _jumpHeldSeconds = Mathf.Min(_jumpHeldSeconds + deltaTime, ChargedJumpMaxHoldSeconds);
                chargingJumpNow = true;
            }
        }

        /// <summary>
        /// The shared double-tap-shift GESTURE, split out from what it DOES
        /// (start a ground dash) so a grapple swing can react to the exact
        /// same gesture a different way -- explicit ask: dashing should cut
        /// a swing's own ragdoll short, the same "land or dash" exit a
        /// released/grounded swing already has. Only one of TickDash and the
        /// swing-active branch runs on a given frame (GrappleSwing.IsActive
        /// owns the whole frame while true, same as everywhere else it
        /// early-returns), so _sprintTapWindow's own decrement below still
        /// only happens once per frame either way.
        /// </summary>
        private bool ConsumeDoubleTapShift(GameControls controls, float deltaTime)
        {
            _sprintTapWindow = Mathf.Max(0.0f, _sprintTapWindow - deltaTime);

            if (controls.Dash.Pressed)
            {
                _sprintTapWindow = 0.0f;
                return true;   // a controller's B, tapped: a dash at once
            }
            if (!controls.Sprint.Pressed)
            {
                return false;
            }

            if (_sprintTapWindow <= 0.0f)
            {
                // The first tap only opens the window. Holding sprint down
                // never gets here twice, which is what keeps hold-to-sprint and
                // double-tap-to-dash from fighting over the same key.
                _sprintTapWindow = DoubleTapSeconds;
                return false;
            }
            _sprintTapWindow = 0.0f;
            return true;
        }

        /// <summary>
        /// Double-tap sprint to dash.
        ///
        /// WHICH WAY IT GOES IS WHATEVER WAS HELD AT THAT INSTANT, and a bare
        /// double-tap with nothing held dashes BACKWARD -- that is Godot's own
        /// choice, and it is the useful one: a dash with no direction is a
        /// dodge, and a dodge goes away from whatever you are facing.
        /// </summary>
        private void TickDash(GameControls controls, Vector2 move, float yawDegrees, float deltaTime)
        {
            if (!ConsumeDoubleTapShift(controls, deltaTime))
            {
                return;
            }

            if (_locomotion.IsDashing)
            {
                return;
            }

            // With a sword it comes out of the tail of a swing, never out of its startup or active frames.
            SoulsSwordCombat souls = SoulsSword;
            bool soulsRoll = souls != null && souls.IsEquipped;
            if (soulsRoll && !souls.CanRoll)
            {
                return;
            }

            // THE DASH IS A SKILL (owner, 2026-10-14: the Freerunner tree's Dash). The sword's roll is not: it is the sword fighter's dodge,
            // part of sword combat, and stays with the sword whatever is learnt.
            if (!soulsRoll && !_skills.Knows(SkillCatalog.Dash))
            {
                return;
            }

            if (_vitals != null && !_vitals.TryDodge())
            {
                return;
            }
            if (soulsRoll)
            {
                souls.BeginRoll();
            }

            Vector2 held = move.sqrMagnitude > 0.01f ? move : new Vector2(0.0f, -1.0f);
            var direction = new LocomotionInput { Move = held, YawDegrees = yawDegrees };
            _locomotion.StartDash(direction.WorldDirection());
            _audio?.PlayDash();
        }
    }
}
