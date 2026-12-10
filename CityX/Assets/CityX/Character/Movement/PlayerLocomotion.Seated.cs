using CityX.Core;
using CityX.World;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// SEATED: in a car (the hands on the wheel turning with it, getting in and out) and sitting on a seat or a bench.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>
        /// True from the moment a car's entering_car clip starts until
        /// exiting_car finishes -- set by PlayerInputReader's own
        /// BeginCarTransition/EndCarTransition, called by Vehicles/Car.cs.
        /// Ported from character.gd's own special-casing of exactly these
        /// two clips (see LateUpdate's own comment on why hips/spine are
        /// normally frozen every frame): entering_car/exiting_car are the
        /// only two clips in this whole rig with a real hips POSITION+
        /// ROTATION track, and freezing hips to identity while either plays
        /// -- or while frozen on entering_car's own held last frame for the
        /// whole rest of the drive, which IS the seated driving pose --
        /// would flatten out the very seat-entry lean/twist they exist to
        /// show. The moment this flips back to false, the very next
        /// LateUpdate already re-freezes hips/spine on its own -- the same
        /// end result character.gd's own one-time reset-on-finish achieves,
        /// with no separate "reset now" call needed.
        /// </summary>
        public bool InCarSeat;

        /// <summary>
        /// Sitting on a seat (PlayerSitting). Gated into LateUpdate's hips/spine reset and ClampFeetAboveGround exactly like InCarSeat:
        /// ApplySittingPose puts the hips on the seat and bends the legs every frame, and freezing the hips or clamping the feet to the
        /// ground would fight that shape as it would a car's seated pose.
        /// </summary>
        public bool IsSitting;

        /// <summary>The point of the seat's top the body sits on, and the height of the floor its feet go down to.</summary>
        private Vector3 _seatPoint;
        private float _seatFloor;

        /// <summary>
        /// First-pass guess, not yet checked against a real hands-on-a-
        /// wheel pose -- same footing as character.gd's own identically
        /// named DRIVING_HAND_TURN_DEGREES, whose own doc comment already
        /// calls this "meant to be corrected the same hands-on way [the
        /// sword/gun grips] were, once actually seen turning in-game."
        /// Ported at the same 30 degrees since nothing about Unity's own
        /// Humanoid retargeting gives a reason to guess differently yet.
        /// </summary>
        public const float DrivingHandTurnDegrees = 30.0f;

        private bool _drivingWheelActive;

        private float _drivingWheelAngle;

        private float _drivingWheelMaxAngle = 1.0f;

        private bool _drivingHandBaseCaptured;

        private Quaternion _drivingHandBaseL = Quaternion.identity;

        private Quaternion _drivingHandBaseR = Quaternion.identity;

        /// <summary>
        /// Called every physics tick by Vehicles/Car.cs while a real driver
        /// is seated -- mirrors character.gd's own set_driving_wheel_angle,
        /// down to the units (angle/maxAngle are the SAME radians Car's own
        /// wheel-steer angle already uses).
        ///
        /// DEFERRED TO LateUpdate RATHER THAN APPLIED HERE DIRECTLY. Car.cs
        /// calls this from its own FixedUpdate, which runs BEFORE the
        /// Animator evaluates the frame's pose -- writing the bone rotation
        /// at call time would just be overwritten the instant the Animator
        /// runs, the same reason this file's own hips/spine freeze already
        /// has to live in LateUpdate rather than wherever else it might be
        /// convenient to write.
        /// </summary>
        public void SetDrivingWheelAngle(float angle, float maxAngle)
        {
            _drivingWheelActive = true;
            _drivingWheelAngle = angle;
            _drivingWheelMaxAngle = maxAngle;
        }

        /// <summary>
        /// Called once when a drive ends (Vehicles/Car.cs's own
        /// _complete_exit) so the NEXT drive re-captures a fresh base pose
        /// instead of layering onto whatever roll offset the last drive
        /// left behind -- matches character.gd's own clear_driving_wheel_
        /// pose exactly.
        /// </summary>
        public void ClearDrivingWheelPose()
        {
            _drivingWheelActive = false;
            _drivingHandBaseCaptured = false;
        }

        /// <summary>
        /// Sets/clears the Animator triggers PlayerRigBuilder's own
        /// AddCarSeatStates wires up -- see that method's own comment for
        /// why these are Triggers, not Bools (auto-consumed, so nothing
        /// here has to remember to clear them again).
        /// </summary>
        public void PlayEnterCarAnimation()
        {
            _animator?.SetTrigger("EnteringCar");
        }

        public void PlayExitCarAnimation()
        {
            _animator?.SetTrigger("ExitingCar");
        }

        /// <summary>
        /// Sits the body on a seat whose top is at <paramref name="seat"/>, its feet to a floor at <paramref name="floor"/>: only the
        /// pose (ApplySittingPose, in LateUpdate); PlayerSitting moves the body there and tells the other players. Not a swapped Animator
        /// state: the rig's one seated clip is entering_car, shaped for reaching a car's wheel, and it looked broken on a bench however
        /// the root was placed.
        /// </summary>
        public void Sit(Vector3 seat, float floor)
        {
            IsSitting = true;
            _seatPoint = seat;
            _seatFloor = floor;
        }

        public void StandUp()
        {
            IsSitting = false;
        }

        /// <summary>
        /// Polled every frame by Vehicles/Car.cs while a seat transition is
        /// in progress -- the closest Unity equivalent to Godot's own
        /// anim_player.animation_finished signal, matching PlayerClimbing.
        /// TickTopOut's own established shape for the exact same problem.
        /// True immediately if there is no animator at all, so a body with
        /// no rig never blocks a transition forever waiting on a clip that
        /// can never play.
        /// </summary>
        public bool IsCarAnimatorStateFinished(string stateName)
        {
            if (_animator == null)
            {
                return true;
            }
            AnimatorStateInfo info = _animator.GetCurrentAnimatorStateInfo(0);
            return info.IsName(stateName) && info.normalizedTime >= 1.0f;
        }

        /// <summary>
        /// Layers a small additive roll onto each hand bone's own captured
        /// base pose, scaled by how far the wheel is currently turned --
        /// ported from character.gd's own set_driving_wheel_angle. The base
        /// pose is captured once per drive (entering_car is a one-shot
        /// clip frozen on its own last frame for the whole drive, so the
        /// base never moves again until ClearDrivingWheelPose resets it for
        /// the next one), then this rotates FROM that one fixed reference
        /// every frame instead of compounding drift onto whatever the
        /// previous frame already left the bone at.
        /// </summary>
        private void ApplyDrivingWheelPose()
        {
            if (!_drivingWheelActive || _handL == null || _handR == null)
            {
                return;
            }
            if (!_drivingHandBaseCaptured)
            {
                _drivingHandBaseL = _handL.localRotation;
                _drivingHandBaseR = _handR.localRotation;
                _drivingHandBaseCaptured = true;
            }
            float fraction = _drivingWheelMaxAngle > 0.0001f
                ? Mathf.Clamp(_drivingWheelAngle / _drivingWheelMaxAngle, -1.0f, 1.0f)
                : 0.0f;
            Quaternion offset = Quaternion.AngleAxis(DrivingHandTurnDegrees * fraction, Vector3.right);
            _handL.localRotation = _drivingHandBaseL * offset;
            _handR.localRotation = _drivingHandBaseR * offset;
        }

        /// <summary>The hips' joint is this far over the seat's top (the thigh's own thickness), and the ankle this far over the sole, at the body's own size.</summary>
        private const float HipsAboveSeat = BodyRig.LegRadius + 0.01f, AnkleAboveSole = BodyRig.FootY;

        /// <summary>
        /// The thighs slope down to bring the soles to the floor, no further than this (on a seat higher than that the feet hang, as a
        /// short-legged body's do); on a low seat the knees come up, no further than that. Degrees.
        /// </summary>
        private const float ThighDownMost = 24.0f, ThighUpMost = 20.0f;

        /// <summary>
        /// Each knee stands this far out from straight ahead, degrees; a hand lies on its own kneecap: this far along the thigh, this far
        /// over the thigh's bone and this far to the outside of it, the elbow behind it so the forearm lies along the thigh. Further up
        /// the thigh, or with the elbows out, the two hands turned in and met in the lap (owner, 2026-12-10: "it looks like the hands are
        /// holding the crotch find another position for them").
        /// </summary>
        private const float KneesApartDegrees = 12.0f, HandAlongThigh = 0.95f, HandOverThigh = BodyRig.LegRadius + 0.03f, HandOutside = 0.09f;

        /// <summary>
        /// Puts the hips on the seat and bends the real leg bones into a seated shape every frame while IsSitting: thighs forward, shins
        /// hanging, the hands resting on the thighs (hanging at the sides they went through the seat). The hips are moved, not the body's
        /// root, which stands on the floor at the seat: the pose is the same whatever the idle clip is doing to the hips and at any
        /// body size, and the body is on its floor again the moment it gets up.
        ///
        /// TARGETS AN ABSOLUTE WORLD DIRECTION PER LIMB (BendLimbToward),
        /// NOT a fixed "rotate by N degrees" delta -- a first version used
        /// Transform.Rotate(axis, degrees, Space.World), and a scratch
        /// numeric diagnostic caught it landing at wildly different
        /// resulting angles for the SAME commanded degrees depending on
        /// the leg's own live idle-sway starting rotation (86 degrees
        /// commanded measured as a 22-degree real change; 172 measured as
        /// 147). Aiming each bone at an absolute target direction instead
        /// is self-correcting regardless of whatever the Animator's
        /// current idle pose happens to be doing to that bone, which a
        /// relative delta fundamentally cannot be.
        /// </summary>
        private void ApplySittingPose()
        {
            if (_leftUpperLeg == null || _rightUpperLeg == null ||
                _leftLowerLeg == null || _rightLowerLeg == null ||
                _leftFoot == null || _rightFoot == null)
            {
                return;
            }

            float size = transform.lossyScale.y;
            if (_hips != null)
            {
                _hips.position = _seatPoint + Vector3.up * (HipsAboveSeat * size);
            }
            float thigh = Vector3.Distance(_leftUpperLeg.position, _leftLowerLeg.position), shin = Vector3.Distance(_leftLowerLeg.position, _leftFoot.position);
            float drop = _leftUpperLeg.position.y - (_seatFloor + AnkleAboveSole * size) - shin;
            float slope = thigh > 1e-4f ? Mathf.Asin(Mathf.Clamp(drop / thigh, -1.0f, 1.0f)) * Mathf.Rad2Deg : 0.0f;
            Vector3 ahead = Quaternion.AngleAxis(Mathf.Clamp(slope, -ThighUpMost, ThighDownMost), transform.right) * transform.forward;
            BendLimbToward(_leftUpperLeg, _leftLowerLeg.position, Quaternion.AngleAxis(-KneesApartDegrees, Vector3.up) * ahead);
            BendLimbToward(_rightUpperLeg, _rightLowerLeg.position, Quaternion.AngleAxis(KneesApartDegrees, Vector3.up) * ahead);

            // Read AFTER the thigh bend above -- _leftFoot/_rightFoot are
            // grandchildren of the thigh, so their world positions already
            // reflect the thigh's new rotation by the time these run.
            BendLimbToward(_leftLowerLeg, _leftFoot.position, Vector3.down);
            BendLimbToward(_rightLowerLeg, _rightFoot.position, Vector3.down);
            RestHandOnThigh(_leftUpperArm, _leftLowerArm, _handL, _leftUpperLeg, _leftLowerLeg, -1.0f, size);
            RestHandOnThigh(_rightUpperArm, _rightLowerArm, _handR, _rightUpperLeg, _rightLowerLeg, 1.0f, size);
        }

        private void RestHandOnThigh(Transform upper, Transform lower, Transform hand, Transform thigh, Transform knee, float side, float size)
        {
            if (upper == null || lower == null || hand == null)
            {
                return;
            }
            Vector3 rest = Vector3.Lerp(thigh.position, knee.position, HandAlongThigh) + Vector3.up * (HandOverThigh * size) + transform.right * (side * HandOutside * size);
            TwoBoneIK.Solve(upper, lower, hand, rest, -transform.forward + transform.right * (side * 0.2f) + Vector3.down * 0.2f);
        }
    }
}
