using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A drink held over this face's own mouth while it is poured in (docs/PHIZZ_CAN.md; owner, 2026-12-16: "he puts the drink up to wherever the mouth is
    /// on the face"). The clip is made for one mouth and one drink; a mouth can be slid up and down the head and drinks are of every size, so the last of
    /// the way is found here: the head tips further back for a low mouth and less for a high one, and the arm goes by as much as this mouth is elsewhere
    /// than the clip's and this drink's lip elsewhere in the hand than the clip's, so the drink keeps to the clip's way clear of the head.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>Where the clip's mouth is, in the head's frame (can_drink.py's MOUTH; its drinks are held a hand's breadth over it): the body's metres.</summary>
        private static readonly Vector3 ClipMouth = new Vector3(0.0f, -0.35f * Mathf.Sin(22.0f * Mathf.Deg2Rad), 0.33f * Mathf.Cos(22.0f * Mathf.Deg2Rad));

        /// <summary>How much of what a mouth is higher or lower than the clip's the head nods for; the arm goes the rest of the way.</summary>
        private const float NodShare = 0.5f;

        private Transform _pouredFrom, _pouredInto;
        private Vector3 _pourLip, _pourClipLip, _pourMouth;
        private float _pourWeight;

        /// <summary>
        /// <paramref name="lip"/> of the drink in the right hand (in <paramref name="drink"/>'s frame) goes to <paramref name="mouth"/> (in
        /// <paramref name="head"/>'s) as the clip takes its own drink's lip (<paramref name="clipLip"/>, in the hand's frame) to its own mouth,
        /// <paramref name="weight"/> 0 to 1 of the way from where the clip has it. Asked for every frame it is wanted (in Update): it lasts the one frame.
        /// </summary>
        public void PourInto(Transform drink, Vector3 lip, Vector3 clipLip, Transform head, Vector3 mouth, float weight)
        {
            (_pouredFrom, _pourLip, _pourClipLip, _pouredInto, _pourMouth) = (drink, lip, clipLip, head, mouth);
            _pourWeight = Mathf.Clamp01(weight);
        }

        private void ApplyPour()
        {
            float weight = _pourWeight;
            _pourWeight = 0.0f;
            if (weight <= 0.0f || _pouredFrom == null || _pouredInto == null || _head == null || _neck == null || _rightUpperArm == null || _rightLowerArm == null || _handR == null)
            {
                return;
            }
            // The clip's head sits straight on its neck; ours is set where the owner put it (BodyPosture).
            Vector3 clipHead = _neck.TransformPoint(Vector3.up * (BodyRig.HeadCentreY - BodyRig.ShoulderY));
            Vector3 clipMouth = clipHead + _pouredInto.TransformVector(ClipMouth);
            float higher = Mathf.Atan2(_pourMouth.y, _pourMouth.z) - Mathf.Atan2(ClipMouth.y, ClipMouth.z);
            _head.rotation = Quaternion.AngleAxis(higher * Mathf.Rad2Deg * NodShare * weight, transform.right) * _head.rotation;
            Vector3 away = _pouredInto.TransformPoint(_pourMouth) - clipMouth - (_pouredFrom.TransformPoint(_pourLip) - _handR.TransformPoint(_pourClipLip));
            Quaternion held = _handR.rotation;
            TwoBoneIK.Solve(_rightUpperArm, _rightLowerArm, _handR, _handR.position + away * weight, _rightLowerArm.position - _rightUpperArm.position);
            _handR.rotation = held;
        }
    }
}
