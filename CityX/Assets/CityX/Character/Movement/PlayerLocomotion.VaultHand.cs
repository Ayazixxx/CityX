using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE HAND A VAULT GOES OVER ON (VaultClip): the clip brings one hand down flat on the top of the obstacle it was made over, and this
    /// puts that hand's wrist on the real one, for as long as the clip has it planted. The palm stays as the clip laid it.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        private float _vaultHandWeight;
        private Vector3 _vaultWrist;
        private bool _vaultHandIsLeft;

        /// <summary>Holds the left or the right wrist at <paramref name="wrist"/> (world) from this frame's LateUpdate on; a weight of 0 lets go.</summary>
        public void SetVaultHand(float weight, Vector3 wrist, bool left)
        {
            _vaultHandWeight = Mathf.Clamp01(weight);
            _vaultWrist = wrist;
            _vaultHandIsLeft = left;
        }

        /// <summary>How firmly a vault holds a hand on its obstacle (0 to 1), and which.</summary>
        public float VaultHandWeight => _vaultHandWeight;

        public bool VaultHandIsLeft => _vaultHandIsLeft;

        /// <summary>Whether that hand has nothing in it: a vault goes over on an empty hand when there is one.</summary>
        public bool HandIsEmpty(bool left) => left ? !LeftHandHolds : !RightHandHolds;

        private void ApplyVaultHand()
        {
            Transform upper = _vaultHandIsLeft ? _leftUpperArm : _rightUpperArm;
            Transform lower = _vaultHandIsLeft ? _leftLowerArm : _rightLowerArm;
            Transform hand = _vaultHandIsLeft ? _handL : _handR;
            if (_vaultHandWeight <= 0.01f || upper == null || lower == null || hand == null)
            {
                return;
            }
            // The elbow out to the hand's own side and back, as the clip has it.
            Vector3 aside = transform.right * (_vaultHandIsLeft ? -1.0f : 1.0f);
            Vector3 hint = aside * 0.8f - transform.forward * 0.5f + Vector3.up * 0.3f;
            Quaternion palm = hand.rotation;
            TwoBoneIK.Solve(upper, lower, hand, _vaultWrist, hint, Mathf.SmoothStep(0.0f, 1.0f, _vaultHandWeight));
            hand.rotation = palm;
        }
    }
}
