using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHEN A FOOT COMES DOWN (FootLandings; docs/FOOT_IK.md): <see cref="FootLanded"/>, read off the feet as they are posed, so a step can be
    /// heard in the frame it is seen. It comes from the body's own pose, never its input, so an enemy and a copy of another player's body, moved
    /// by the network, say it the same way. A body nobody listens to works nothing out; one off the screen has no pose to read
    /// (PlayerLocomotion.Crowd.cs) and says nothing.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>
        /// A foot has come down at the end of a step: 0 the left, 1 the right. Only a body on its own two feet steps: not in the air, limp, seated,
        /// climbing or dancing; and the feet a jump or a fall lands on are its landing, not a step.
        /// </summary>
        public event System.Action<int> FootLanded;

        /// <summary>What a frame's feet are read off.</summary>
        private enum FeetSource
        {
            /// <summary>The clip's feet as the foot placement takes them, not as it draws them: where a clip brushes the floor in mid-swing, a lock holds the drawn foot still.</summary>
            Clip,

            /// <summary>The drawn feet: a baked move has the legs, or the crowd's detail has left out the placement.</summary>
            Bones,

            /// <summary>The stair stepper, which knows which foot is in the air.</summary>
            Stairs,
        }

        /// <summary>How high a foot stepping on a stair counts as, metres: each stands on a tread of its own, so there is no one floor to measure from.</summary>
        private const float StairStepLift = 0.1f;

        private readonly FootLandings _footLandings = new FootLandings();
        private FeetSource _feetSource;
        private int _feetWatchedFrame = -1;

        /// <summary>Right after the pose (LateUpdate), before the body as a whole is moved out of a wall: the feet are read against where it stood when posed.</summary>
        private void WatchTheFeet()
        {
            if (FootLanded == null || _leftFoot == null || _rightFoot == null || _animator == null || !_animator.enabled
                || !OnItsFeet || IsFloating || !HasLegs || _ladderBlend > 0.0f)
            {
                return;
            }
            // (In full, the foot placement's own verdict: the controller calls every stair riser the air for a frame.)
            if (PosesTheDetails ? _footIkWasInAir : !_animator.GetBool(GroundedParameter))
            {
                return;
            }
            if (_feetWatchedFrame != Time.frameCount - 1)
            {
                _footLandings.Reset();   // down from the air, up off the ground or a seat, back on the screen: it stands before it steps
            }
            _feetWatchedFrame = Time.frameCount;
            if (_animator.speed <= 0.0f)
            {
                return;   // held still by a blow, or frozen solid: the step goes on when the body does
            }
            FeetSource source = _stairSteps.Weight > 0.5f ? FeetSource.Stairs
                : PosesTheDetails && _bakedPoseWeight * BakedLegsWeight < 0.5f ? FeetSource.Clip
                : FeetSource.Bones;
            // The legs' own frame. The Animator walks them one of the four straight ways, and the hips are turned the rest (PlayerLocomotion.Warp.cs). The
            // whole body leans about its head (PlayerLocomotion.Lean.cs): braking, that swings both feet out in front of it, and neither has stepped.
            Quaternion toLegs = Quaternion.Inverse(_lean.Rotation() * transform.rotation * Quaternion.AngleAxis(_warpDegrees, Vector3.up));
            var travel = new Vector2(_animator.GetFloat(MoveXParameter), _animator.GetFloat(MoveZParameter));
            _footLandings.Step(Time.deltaTime, ReadFoot(0, _leftFoot, source, toLegs), ReadFoot(1, _rightFoot, source, toLegs), travel, source == _feetSource);
            _feetSource = source;
            for (int i = 0; i < 2; i++)
            {
                if (_footLandings.Landed(i))
                {
                    FootLanded?.Invoke(i);
                }
            }
        }

        private FootLandings.Foot ReadFoot(int index, Transform foot, FeetSource source, Quaternion toLegs)
        {
            Vector3 ankle;
            float sole;
            switch (source)
            {
                case FeetSource.Stairs:
                    ankle = _stairSteps.Of(index).Ankle;
                    sole = _stairSteps.Of(index).Stepping ? StairStepLift : 0.0f;
                    break;
                case FeetSource.Clip:
                    ankle = _feet.LastAnimated(index);
                    sole = _feet.LastLift(index);
                    break;
                default:
                    ankle = foot.position;
                    sole = LowestOfSole(foot, foot.lossyScale.y) - transform.position.y;
                    break;
            }
            Vector3 place = toLegs * (ankle - _animator.transform.position);
            float ownSize = 1.0f / BodyScale;   // a giant's feet are judged by a giant's steps
            return new FootLandings.Foot { Place = new Vector2(place.x, place.z) * ownSize, Sole = sole * ownSize };
        }
    }
}
