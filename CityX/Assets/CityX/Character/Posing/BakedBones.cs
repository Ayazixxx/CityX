using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A <see cref="BakedPose"/> put on a body that has no PlayerLocomotion to do it (a ragdoll getting up, the body in the character
    /// creator): its bones found once by name under the body, each then given the pose's local rotation and the hips their place, after
    /// the Animator. At a weight under 1 it is laid over whatever is on the bones, that share of the way.
    /// </summary>
    public sealed class BakedBones
    {
        private readonly Transform[] _bones;
        private readonly int _root = -1;

        public BakedBones(Transform body, BakedPose pose)
        {
            _bones = new Transform[pose.Bones.Count];
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i] = TransformSearch.FindDeep(body, pose.Bones[i]);
                if (pose.Bones[i] == BakedMotion.RootBone)
                {
                    _root = i;
                }
            }
        }

        public void Put(BakedPose pose, float weight = 1.0f)
        {
            bool whole = weight >= 1.0f;
            for (int i = 0; i < _bones.Length; i++)
            {
                Transform bone = _bones[i];
                if (bone == null)
                {
                    continue;
                }
                if (i == _root)
                {
                    bone.localPosition = whole ? pose.Hips : Vector3.Lerp(bone.localPosition, pose.Hips, weight);
                }
                bone.localRotation = whole ? pose.Rotations[i] : Quaternion.Slerp(bone.localRotation, pose.Rotations[i], weight);
            }
        }
    }
}
