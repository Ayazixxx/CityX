using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE HANDS ON A BAT'S HANDLE (docs/BAT_SWINGS.md; owner, 2026-11-27, of close pictures of the fist: "its not gripping the bat properly, make the
    /// thumb wrap around the other side like an actual grip, its just in a gripping position with the thumb clipping through", and of the fingers,
    /// "they shouldnt be sticking up like this make them wrap around it cleanly"). Every finger joint is folded until it meets the wood and the thumb
    /// goes round the handle's near side, opposite the fingers (<see cref="HandleGrip"/>), on a handle as thick as this bat's really is under each
    /// fist: measured off its own model at the size it is now (BatSize), so the owner's size slider keeps the hands on it.
    /// </summary>
    public sealed class BatGrip : MonoBehaviour, IHandGripStyle
    {
        /// <summary>The handle's thickness under a fist is taken over this far either side of the fist's middle, metres.</summary>
        public const float FistHalfWidth = 0.06f;

        private SwordWeapon _weapon;
        private MeshFilter _model;
        private Vector3[] _vertices;
        private float _measuredAtSize = float.NaN;
        private FingerAmounts _upper, _lower;

        /// <summary>The right fist, the upper one on the handle.</summary>
        public FingerAmounts StrongHandGrip
        {
            get
            {
                Measure();
                return _upper;
            }
        }

        /// <summary>The left fist, the lower one.</summary>
        public FingerAmounts SupportHandGrip
        {
            get
            {
                Measure();
                return _lower;
            }
        }

        /// <summary>The handle's radius <paramref name="alongTheBat"/> metres up the bat from its root (down it, below 0), in the bat's own frame.</summary>
        public float HandleRadiusAt(float alongTheBat)
        {
            Measure();
            float sum = 0.0f;
            int count = 0;
            if (_vertices != null)
            {
                foreach (Vector3 vertex in _vertices)
                {
                    Vector3 point = transform.InverseTransformPoint(_model.transform.TransformPoint(vertex));
                    if (Mathf.Abs(point.y - alongTheBat) <= FistHalfWidth)
                    {
                        sum += new Vector2(point.x, point.z).magnitude;
                        count++;
                    }
                }
            }
            // (No model to measure: the thickness the hold itself allows for under the palm.)
            return count > 0 ? sum / count : SwordWeapon.OneHandHandleBelowPalm - FusedBodyShape.PalmHalfThickness;
        }

        private void Measure()
        {
            if (_weapon == null)
            {
                _weapon = GetComponent<SwordWeapon>();
                _model = GetComponentInChildren<MeshFilter>();
                _vertices = _model != null && _model.sharedMesh != null ? _model.sharedMesh.vertices : null;
            }
            float size = _model != null ? _model.transform.localScale.y : 1.0f;
            if (size == _measuredAtSize)
            {
                return;
            }
            _measuredAtSize = size;
            // The handle in the right hand's frame, as the hold has it; the left fist holds it as the right one's mirror, so its folds are worked out
            // the same way, on the handle's thickness under it.
            Vector3 onHandle = _weapon != null ? _weapon.HoldPosition : SwordWeapon.FistPoint;
            Vector3 handle = _weapon != null ? _weapon.HoldRotation * Vector3.up : SwordWeapon.DefaultBladeAxisInHand;
            _upper = HandleGrip.Around(onHandle, handle, HandleRadiusAt(-SwordWeapon.DefaultPrimaryGripDown));
            _lower = HandleGrip.Around(onHandle, handle, HandleRadiusAt(-SwordWeapon.DefaultSupportGripDown));
        }
    }
}
