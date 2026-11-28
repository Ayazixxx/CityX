using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE BODY'S OWN PACE, for a move that must fit round it (a sword attack: SoulsSwordCombat, SwordPoseDriver). What the keys (or a
    /// brain) have the body going at over the ground, as MovementWeight builds and brakes it: not what something else moves it by on top
    /// (an attack's own step, a blow's shove), and not its speed through the air.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>
        /// How fast the body is going over the ground by its own movement, m/s: the pace its walk is animated at (the Animator's own, which
        /// another player's copy is sent, so a copy knows it too).
        /// </summary>
        public float OwnGroundSpeed => _animator != null ? _animator.GetFloat(SpeedParameter) : _horizontalVelocity.magnitude;

        /// <summary>
        /// The body goes on over the ground at <paramref name="velocity"/> by its own movement from here: what carried it (a bat's swing,
        /// SoulsSwordCombat.CarryOn) hands its pace back, and the keys speed it up or let it slow from that as they do from any pace. Nothing
        /// in the air.
        /// </summary>
        public void TakeUpPace(Vector3 velocity)
        {
            velocity.y = 0.0f;
            if (_controller != null && _controller.isGrounded)
            {
                _horizontalVelocity = velocity;
            }
        }

        private Vector3 _carriedAt;
        private bool _isCarried;

        /// <summary>
        /// This tick the body goes no slower along <paramref name="velocity"/> than that, by its own movement: a bat's swing thrown on the
        /// move carries it on with the keys off (SoulsSwordCombat.CarryOn). Its own movement, not a push on top of it, so the Animator's walk
        /// or run goes on under the swing's legs and is in full stride when it has the legs again (told a stand, it took a fifth of a second
        /// to pick the run up, the feet dragged along meanwhile). Asked again every tick it lasts; nothing in the air.
        /// </summary>
        public void CarryAt(Vector3 velocity)
        {
            velocity.y = 0.0f;
            _carriedAt = velocity;
            _isCarried = velocity.sqrMagnitude > 1e-6f;
        }

        /// <summary>The tick's horizontal velocity with the pace the body is carried at (<see cref="CarryAt"/>) made up.</summary>
        private Vector3 Carried(Vector3 horizontal)
        {
            if (!_isCarried)
            {
                return horizontal;
            }
            _isCarried = false;
            if (_controller == null || !_controller.isGrounded || _dashRemaining > 0.0f)
            {
                return horizontal;
            }
            Vector3 along = _carriedAt.normalized;
            float shortBy = _carriedAt.magnitude - Vector3.Dot(_horizontalVelocity, along);
            if (shortBy <= 0.0f)
            {
                return horizontal;
            }
            _horizontalVelocity += along * shortBy;
            return _horizontalVelocity;
        }

        /// <summary>How fast the body is going along <paramref name="direction"/> on its own feet, m/s (0 in the air: a jump's pace is not a walk's).</summary>
        public float GroundSpeedAlong(Vector3 direction)
        {
            direction.y = 0.0f;
            if (_controller == null || !_controller.isGrounded || direction.sqrMagnitude < 1e-6f)
            {
                return 0.0f;
            }
            return Vector3.Dot(_horizontalVelocity, direction.normalized);
        }
    }
}
