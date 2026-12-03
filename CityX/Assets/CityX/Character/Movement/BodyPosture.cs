using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Lays <see cref="BodyPostureSettings"/> over the animation on one body: the head tipped up, the legs moved back under the torso.
    ///
    /// AFTER THE ANIMATOR, BEFORE EVERYTHING ELSE that poses the body in LateUpdate (PlayerLocomotion's aim, climbing and foot IK), so those
    /// work from the adjusted pose: the foot IK solves the legs from where the thighs are put here, and a gun aim turns the head from here (so
    /// aiming looks down the sights, not thirty degrees over them). PlayerLocomotion runs at -100; this runs earlier. Only while the Animator
    /// is live: it rewrites the head every frame, so a turn added here never piles up; a frozen body (the creator's T-pose, a ragdoll) is left alone.
    ///
    /// The legs move by their thigh joints' positions, which the humanoid Animator never writes (no translation DoF), so the offset is set
    /// from the rest position each frame rather than added.
    ///
    /// Off the screen (CrowdTier.Unseen) the Animator writes no bones, and the head's turn would pile up on itself: nothing is laid over it then.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public sealed class BodyPosture : MonoBehaviour, ICrowdDetailed
    {
        private CrowdTier _tier = CrowdTier.Full;

        public void ShowAt(CrowdTier tier) => _tier = tier;

        private Animator _animator;
        private Transform _head;
        private Transform _neck;
        private Vector3 _headRestLocal;
        private Transform _thighL;
        private Transform _thighR;
        private Vector3 _thighLRest;
        private Vector3 _thighRRest;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (_animator == null || !_animator.isHuman)
            {
                enabled = false;
                return;
            }
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            _neck = _animator.GetBoneTransform(HumanBodyBones.Neck);
            if (_head != null) _headRestLocal = _head.localPosition;
            _thighL = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            _thighR = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (_thighL != null) _thighLRest = _thighL.localPosition;
            if (_thighR != null) _thighRRest = _thighR.localPosition;
        }

        private void LateUpdate()
        {
            if (_animator == null || !_animator.enabled || _tier == CrowdTier.Unseen)
            {
                return;
            }
            Apply();
        }

        /// <summary>
        /// Lays the posture over the pose the bones are in now. Called by LateUpdate after the Animator; public so a capture that poses the
        /// body by hand (a clip sampled straight onto it) can show the posture too. Call once per freshly posed frame.
        /// </summary>
        public void Apply()
        {
            if (_animator == null)
            {
                Awake();
            }
            BodyPostureSettings settings = BodyPostureSettings.Current;
            if (_head != null && (settings.HeadPitchUp != 0.0f || settings.HeadTurnRight != 0.0f || settings.HeadTiltRight != 0.0f))
            {
                // The head bone's own axes are the body's (a T-pose rig, identity at rest): -x lifts the face, +y turns it right, -z tilts it
                // toward the right shoulder. The hair is parented to the head bone, so it turns with it.
                _head.localRotation *= Quaternion.Euler(-settings.HeadPitchUp, settings.HeadTurnRight, -settings.HeadTiltRight);
            }
            if (_head != null && _neck != null)
            {
                // THE HEAD'S PLACE, by hand (owner, 2026-10-13: "the head comes forward too much", then "let me just adjust the head
                // positioning manually"): back and up along the BODY's own axes, from where the animation's neck puts it. The head bone's
                // position is never written by the Animator, so it is set fresh each frame from its rest place on the neck.
                Vector3 offset = (-transform.forward * settings.HeadBack + transform.up * settings.HeadUp) * transform.lossyScale.y;
                _head.position = _neck.TransformPoint(_headRestLocal) + offset;
            }
            // Back is -z in the hips' space (the body faces +z). Set from rest each frame: the Animator never writes these.
            Vector3 back = Vector3.back * settings.LegsBack;
            if (_thighL != null) _thighL.localPosition = _thighLRest + back;
            if (_thighR != null) _thighR.localPosition = _thighRRest + back;
        }
    }
}
