using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A thing in the right hand brought to this face's own mouth: a drink held over it and poured in, food bitten (docs/PHIZZ_CAN.md, docs/SPECIES.md;
    /// owner, 2026-12-16: "he puts the drink up to wherever the mouth is on the face"). The clip is made for one mouth and one thing; a mouth can be slid up
    /// and down the head and what is held is of every size, so the last of the way is found here: the head tips further back for a low mouth and less for a
    /// high one, and the arm goes by as much as this mouth is elsewhere than the clip's and this thing's end elsewhere in the hand than the clip's, so it
    /// keeps to the clip's way clear of the head.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>Where the clips' mouth is, in the head's frame (can_drink.py's MOUTH): the body's metres.</summary>
        private static readonly Vector3 ClipMouth = new Vector3(0.0f, -0.35f * Mathf.Sin(22.0f * Mathf.Deg2Rad), 0.33f * Mathf.Cos(22.0f * Mathf.Deg2Rad));

        /// <summary>How much of what a mouth is higher or lower than the clip's the head nods for; the arm goes the rest of the way.</summary>
        private const float NodShare = 0.5f;

        private Transform _toMouth, _mouthOf;
        private Vector3 _toMouthEnd, _toMouthClipEnd, _mouthAt;
        private float _toMouthWeight;

        /// <summary>
        /// <paramref name="end"/> of the thing in the right hand (in <paramref name="held"/>'s frame) goes to <paramref name="mouth"/> (in
        /// <paramref name="head"/>'s) as the clip takes its own thing's end (<paramref name="clipEnd"/>, in the hand's frame) to its own mouth,
        /// <paramref name="weight"/> 0 to 1 of the way from where the clip has it. Asked for every frame it is wanted (in Update): it lasts the one frame.
        /// </summary>
        public void BringToMouth(Transform held, Vector3 end, Vector3 clipEnd, Transform head, Vector3 mouth, float weight)
        {
            (_toMouth, _toMouthEnd, _toMouthClipEnd, _mouthOf, _mouthAt) = (held, end, clipEnd, head, mouth);
            _toMouthWeight = Mathf.Clamp01(weight);
        }

        private void ApplyToTheMouth()
        {
            float weight = _toMouthWeight;
            _toMouthWeight = 0.0f;
            if (weight <= 0.0f || _toMouth == null || _mouthOf == null || _head == null || _neck == null || _rightUpperArm == null || _rightLowerArm == null || _handR == null)
            {
                return;
            }
            // The clip's head sits straight on its neck; ours is set where the owner put it (BodyPosture).
            Vector3 clipHead = _neck.TransformPoint(Vector3.up * (BodyRig.HeadCentreY - BodyRig.ShoulderY));
            Vector3 clipMouth = clipHead + _mouthOf.TransformVector(ClipMouth);
            float higher = Mathf.Atan2(_mouthAt.y, _mouthAt.z) - Mathf.Atan2(ClipMouth.y, ClipMouth.z);
            _head.rotation = Quaternion.AngleAxis(higher * Mathf.Rad2Deg * NodShare * weight, transform.right) * _head.rotation;
            Vector3 away = _mouthOf.TransformPoint(_mouthAt) - clipMouth - (_toMouth.TransformPoint(_toMouthEnd) - _handR.TransformPoint(_toMouthClipEnd));
            Quaternion turned = _handR.rotation;
            TwoBoneIK.Solve(_rightUpperArm, _rightLowerArm, _handR, _handR.position + away * weight, _rightLowerArm.position - _rightUpperArm.position);
            _handR.rotation = turned;
        }
    }
}
