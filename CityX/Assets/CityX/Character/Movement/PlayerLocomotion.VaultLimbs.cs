using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHAT A VAULT PUTS ON THE TOP (VaultClip): a clip brings a hand, both hands or a foot down on the top of the obstacle it was made
    /// over, and this puts each wrist or the ankle on the real one, for as long as the clip has it there. The palm and the sole stay as
    /// the clip laid them.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        private float _vaultLeftHandWeight;
        private float _vaultRightHandWeight;
        private Vector3 _vaultLeftWrist;
        private Vector3 _vaultRightWrist;
        private float _vaultFootWeight;
        private Vector3 _vaultAnkle;
        private bool _vaultFootIsLeft;

        /// <summary>Holds the left or the right wrist at <paramref name="wrist"/> (world) from this frame's LateUpdate on; a weight of 0 lets go.</summary>
        public void SetVaultHand(bool left, float weight, Vector3 wrist)
        {
            if (left)
            {
                _vaultLeftHandWeight = Mathf.Clamp01(weight);
                _vaultLeftWrist = wrist;
            }
            else
            {
                _vaultRightHandWeight = Mathf.Clamp01(weight);
                _vaultRightWrist = wrist;
            }
        }

        /// <summary>Holds the left or the right ankle at <paramref name="ankle"/> (world) from this frame's LateUpdate on; a weight of 0 lets go.</summary>
        public void SetVaultFoot(float weight, Vector3 ankle, bool left)
        {
            _vaultFootWeight = Mathf.Clamp01(weight);
            _vaultAnkle = ankle;
            _vaultFootIsLeft = left;
        }

        /// <summary>Lets go of everything a vault held.</summary>
        public void ClearVaultLimbs()
        {
            _vaultLeftHandWeight = 0.0f;
            _vaultRightHandWeight = 0.0f;
            _vaultFootWeight = 0.0f;
        }

        /// <summary>How firmly a vault holds a hand on its obstacle, 0 to 1.</summary>
        public float VaultHandWeight(bool left) => left ? _vaultLeftHandWeight : _vaultRightHandWeight;

        /// <summary>How firmly a vault holds a foot on its obstacle, 0 to 1.</summary>
        public float VaultFootWeight => _vaultFootWeight;

        /// <summary>Whether that hand has nothing in it: a vault goes over on an empty hand when there is one.</summary>
        public bool HandIsEmpty(bool left) => left ? !LeftHandHolds : !RightHandHolds;

        private void ApplyVaultLimbs()
        {
            HoldVaultHand(true, _vaultLeftHandWeight, _vaultLeftWrist);
            HoldVaultHand(false, _vaultRightHandWeight, _vaultRightWrist);
            Transform upper = _vaultFootIsLeft ? _leftUpperLeg : _rightUpperLeg;
            Transform lower = _vaultFootIsLeft ? _leftLowerLeg : _rightLowerLeg;
            Transform foot = _vaultFootIsLeft ? _leftFoot : _rightFoot;
            if (_vaultFootWeight <= 0.01f || upper == null || lower == null || foot == null)
            {
                return;
            }
            Quaternion sole = foot.rotation;
            TwoBoneIK.Solve(upper, lower, foot, _vaultAnkle, BendOf(upper, lower, foot, transform.forward + Vector3.up * 0.3f), Mathf.SmoothStep(0.0f, 1.0f, _vaultFootWeight));
            foot.rotation = sole;
        }

        private void HoldVaultHand(bool left, float weight, Vector3 wrist)
        {
            Transform upper = left ? _leftUpperArm : _rightUpperArm;
            Transform lower = left ? _leftLowerArm : _rightLowerArm;
            Transform hand = left ? _handL : _handR;
            if (weight <= 0.01f || upper == null || lower == null || hand == null)
            {
                return;
            }
            Vector3 aside = transform.right * (left ? -1.0f : 1.0f);
            Vector3 bend = BendOf(upper, lower, hand, aside * 0.8f - transform.forward * 0.5f + Vector3.up * 0.3f);
            Quaternion palm = hand.rotation;
            TwoBoneIK.Solve(upper, lower, hand, wrist, bend, Mathf.SmoothStep(0.0f, 1.0f, weight));
            hand.rotation = palm;
        }

        /// <summary>
        /// The way a limb is bent as the clip has laid it (its elbow or knee, off the line from its root to its end): moved onto the
        /// real top it keeps that bend. <paramref name="straight"/>: the way to bend one the clip has dead straight.
        /// </summary>
        private static Vector3 BendOf(Transform upper, Transform lower, Transform end, Vector3 straight)
        {
            Vector3 along = end.position - upper.position;
            Vector3 joint = lower.position - upper.position;
            Vector3 bend = along.sqrMagnitude > 1e-6f ? joint - Vector3.Project(joint, along) : joint;
            return bend.sqrMagnitude > 1e-4f ? bend : straight;
        }
    }
}
