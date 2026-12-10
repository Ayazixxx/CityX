using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHICH BONE'S SKIN A POINT IS ON, AS THE BODY STANDS NOW: the body's pieces (<see cref="FusedBodyShape.Segments"/>) laid on its bones
    /// where they are this frame, and the head's ball, and the piece the point is nearest the SURFACE of.
    ///
    /// Not the nearest joint: a thigh's bone is at the hip, as near the lower belly as the hips' own bone is, so a thing stuck there rode a
    /// leg and swung with every stride. The trunk is thick and a limb thin, and it is the skin a thing lands on.
    /// </summary>
    public static class PosedBodyBone
    {
        /// <summary>
        /// The bone whose skin <paramref name="point"/> (in the world) is nearest, or null for a rig without this body's bones (its fingers,
        /// its neck): the caller then judges by what it has.
        /// </summary>
        public static Transform Nearest(Animator animator, Vector3 point)
        {
            if (animator == null || !animator.isHuman)
            {
                return null;
            }
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips), neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (hips == null || neck == null || head == null)
            {
                return null;
            }
            float scale = Vector3.Distance(hips.position, neck.position)
                / Vector3.Distance(BodyRig.ShapePositionOf(HumanBodyBones.Hips), BodyRig.ShapePositionOf(HumanBodyBones.Neck));
            bool whole = true;
            List<FusedBodyShape.Segment> pieces = FusedBodyShape.Segments(bone =>
            {
                Transform at = animator.GetBoneTransform(bone);
                if (at == null)
                {
                    whole = false;
                    return hips.position;
                }
                return at.position;
            }, FusedBodyShape.ReferenceHeight * scale);
            if (!whole)
            {
                return null;
            }

            Transform nearest = head;
            float best = Vector3.Distance(point, head.position) - FusedBodyShape.HeadRadius * scale;
            foreach (FusedBodyShape.Segment piece in pieces)
            {
                float distance = piece.Distance(point);
                if (distance < best)
                {
                    best = distance;
                    nearest = animator.GetBoneTransform(piece.Bone);
                }
            }
            return nearest;
        }
    }
}
