using CityX.Character;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// The helper bones a garment can be skinned to besides the body's own 14 (SkinnedGarment.Bones): a skirt bone in front of and behind each
    /// thigh, a half-turning bone on each shoulder (GarmentHelperPose has the why), and a collar bone that turns with the neck but goes where the
    /// head goes (the clips move the head along the neck, which a collar on the neck alone would let it sink into). Made on the body when a worn
    /// garment uses them, and set every frame after the body's pose is final (the Animator, then PlayerLocomotion's procedural poses). A robe's bindposes run on past these: its
    /// skirt's own bones, round and down to the feet (RobeCloth).
    ///
    /// On another player's body in a crowd (CrowdDetail): past the nearest, the skirt is not kept off the legs (the costliest part of a body's
    /// frame in a crowd: docs/CROWD_TEST.md); off the screen, nothing is set.
    /// </summary>
    [DefaultExecutionOrder(31000)]
    public sealed class GarmentHelperBones : MonoBehaviour, ICrowdDetailed
    {
        /// <summary>A body this far down into a crouch (PlayerLocomotion.CrouchShown) has its skirt left hanging as the legs put it (SkirtCloth).</summary>
        private const float CrouchedPast = 0.3f;

        public enum Kind { SkirtFront, SkirtBack, Shoulder, Collar }

        /// <summary>In skinning order, after SkinnedGarment.Bones: a garment's bone index 14 is the first of these.</summary>
        public static readonly (string name, HumanBodyBones parent, HumanBodyBones child, HumanBodyBones knee, Kind kind)[] Helpers =
        {
            ("skirt_front_l", HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, Kind.SkirtFront),
            ("skirt_back_l", HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, Kind.SkirtBack),
            ("skirt_front_r", HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, Kind.SkirtFront),
            ("skirt_back_r", HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, Kind.SkirtBack),
            ("shoulder_l", HumanBodyBones.Spine, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftUpperArm, Kind.Shoulder),
            ("shoulder_r", HumanBodyBones.Spine, HumanBodyBones.RightUpperArm, HumanBodyBones.RightUpperArm, Kind.Shoulder),
            ("collar", HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.Head, Kind.Collar),
        };

        private Transform _body;
        private Transform[] _helpers;
        private Transform[] _parents;
        private Transform[] _children;
        private Transform[] _knees;
        private Quaternion[] _parentBind;
        private Quaternion[] _childBind;

        // The skirt kept out of the legs and swinging behind them (SkirtCloth), when the worn mesh has one.
        private SkirtCloth _skirt;

        /// <summary>The skirt of a robe, hung all the way round (RobeCloth), when that is what is worn.</summary>
        private RobeCloth _robe;
        private PlayerLocomotion _locomotion;
        private Quaternion[] _rotations;
        private Vector3[] _places;
        private CrowdTier _tier = CrowdTier.Full;

        public void ShowAt(CrowdTier tier) => _tier = tier;

        /// <summary>
        /// The helper transforms, in <see cref="Helpers"/> order (a robe's skirt bones after them), made under the body's own bones on first
        /// call. The bind rotations come from the garment's bindposes (indexed as SkinnedGarment.Bones), so the helpers sit where the garment was
        /// bound. The worn mesh, if given, says which of its points each skirt bone carries, to keep out of the legs.
        /// </summary>
        public Transform[] Bind(Animator animator, Matrix4x4[] bindposes, Mesh worn = null)
        {
            _body = animator.transform;
            if (_helpers == null)
            {
                int count = Helpers.Length;
                _helpers = new Transform[count];
                _parents = new Transform[count];
                _children = new Transform[count];
                _knees = new Transform[count];
                _parentBind = new Quaternion[count];
                _childBind = new Quaternion[count];
                for (int i = 0; i < count; i++)
                {
                    _parents[i] = animator.GetBoneTransform(Helpers[i].parent);
                    _children[i] = animator.GetBoneTransform(Helpers[i].child);
                    _knees[i] = animator.GetBoneTransform(Helpers[i].knee);
                    _helpers[i] = new GameObject(Helpers[i].name).transform;
                    _helpers[i].SetParent(_parents[i], false);
                }
            }
            for (int i = 0; i < Helpers.Length; i++)
            {
                _parentBind[i] = BindRotation(bindposes, Helpers[i].parent);
                _childBind[i] = BindRotation(bindposes, Helpers[i].child);
            }
            _rotations = new Quaternion[Helpers.Length];
            _places = new Vector3[Helpers.Length];
            _skirt = worn != null && worn.isReadable ? new SkirtCloth(animator, bindposes, worn, Helpers.Length) : null;
            _locomotion = animator.GetComponentInParent<PlayerLocomotion>();
            if (_skirt != null && !_skirt.HasSkirt)
            {
                _skirt = null;
            }
            TakeOffTheRobe();
            int robeFrom = SkinnedGarment.Bones.Length + Helpers.Length;
            _robe = bindposes.Length > robeFrom ? new RobeCloth(animator, bindposes, robeFrom) : null;
            LateUpdate();
            if (_robe == null)
            {
                return _helpers;
            }
            var all = new Transform[_helpers.Length + _robe.Bones.Length];
            _helpers.CopyTo(all, 0);
            _robe.Bones.CopyTo(all, _helpers.Length);
            return all;
        }

        /// <summary>A robe's skirt bones off the body again: nothing worn has one any more.</summary>
        public void TakeOffTheRobe()
        {
            _robe?.Remove();
            _robe = null;
        }

        private static Quaternion BindRotation(Matrix4x4[] bindposes, HumanBodyBones bone) =>
            bindposes[System.Array.IndexOf(SkinnedGarment.Bones, bone)].inverse.rotation;

        private void LateUpdate()
        {
            if (_helpers == null || _tier == CrowdTier.Unseen)
            {
                return;
            }
            for (int i = 0; i < _helpers.Length; i++)
            {
                Transform parent = _parents[i];
                Transform child = _children[i];
                if (parent == null || child == null)
                {
                    continue;
                }
                float share;
                switch (Helpers[i].kind)
                {
                    case Kind.Shoulder:
                        share = GarmentHelperPose.ShoulderShare;
                        break;
                    case Kind.Collar:
                        share = 0.0f;
                        break;
                    default:
                        float kneeLean = Vector3.Dot((_knees[i].position - child.position).normalized, _body.forward);
                        Vector3 ownSide = Helpers[i].child == HumanBodyBones.LeftUpperLeg ? -_body.right : _body.right;
                        float kneeOut = Vector3.Dot((_knees[i].position - child.position).normalized, ownSide);
                        share = GarmentHelperPose.SkirtShare(kneeLean, kneeOut, Helpers[i].kind == Kind.SkirtFront);
                        break;
                }
                _rotations[i] = GarmentHelperPose.Follow(parent.rotation, _parentBind[i], child.rotation, _childBind[i], share);
                _places[i] = child.position;
            }
            if (_skirt != null && _parents[0] != null && _tier == CrowdTier.Full)
            {
                // Crouched, the folded legs sit inside the coat as it is cut: the skirt hangs as the legs put it (SkirtCloth).
                bool standing = _locomotion == null || _locomotion.CrouchShown < CrouchedPast;
                _skirt.Settle(_rotations, _places, _helpers, _parents[0], _body != null ? _body.lossyScale.x : 1.0f, Time.deltaTime, standing);
            }
            for (int i = 0; i < _helpers.Length; i++)
            {
                if (_parents[i] != null && _children[i] != null)
                {
                    _helpers[i].SetPositionAndRotation(_places[i], _rotations[i]);
                }
            }
            _robe?.Settle(Time.deltaTime, _tier == CrowdTier.Full);
        }
    }
}
