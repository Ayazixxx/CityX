using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Whether anything of the world is near enough for the arms, the head or the hands to be in it at all: one question, of the box round them,
    /// before the thirteen that find out how far into what (Ragdoll.WallContacts, HandsIntoWalls, KeepTheHandsOutOfWalls). In the open street, where
    /// a fight stands, there is nothing, and the thirteen were asked for every body in every frame. A blade held out is in the box too: a body
    /// pressed at a wall with its arms clear of it is kept back by them all the same (without, a swordsman crept up on a wall until his sword was
    /// through it: SwordsmenAtAWallPlayTests).
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        private static readonly HumanBodyBones[] OutermostBones =
        {
            HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightMiddleDistal,
        };

        /// <summary>How far from those bones the parts on them reach, metres on a body of the player's size: the head's 0.14, and a little more.</summary>
        private const float PartReach = 0.2f;

        private static readonly Collider[] NearHits = new Collider[64];

        private Transform[] _outermostBones;

        /// <summary>Whether the last step had anything of the world within reach (else the arms and head were not asked about); for tests.</summary>
        public bool WorldNear { get; private set; } = true;

        private bool WorldWithinReach()
        {
            if (_animator == null)
            {
                return true;
            }
            if (_outermostBones == null)
            {
                _outermostBones = new Transform[OutermostBones.Length];
                for (int i = 0; i < OutermostBones.Length; i++)
                {
                    _outermostBones[i] = _animator.GetBoneTransform(OutermostBones[i]);
                }
            }
            // The body's own middle is in the box too: the hands are looked for along lines from it.
            Vector3 root = transform.position;
            var low = new Vector3(root.x, float.MaxValue, root.z);
            var high = new Vector3(root.x, float.MinValue, root.z);
            foreach (Transform bone in _outermostBones)
            {
                if (bone != null)
                {
                    Vector3 at = bone.position;
                    low = Vector3.Min(low, at);
                    high = Vector3.Max(high, at);
                }
            }
            if (low.y > high.y)
            {
                return true;
            }
            Vector3 pad = Vector3.one * (PartReach * BodyScale);
            low -= pad;
            high += pad;
            ISwordBlade blade = HeldSword;
            if (blade != null)
            {
                // The blade's own line, with nothing round it: a tip held low comes near the ground, which is no wall.
                low = Vector3.Min(low, Vector3.Min(blade.BladeBaseWorld, blade.BladeTipWorld));
                high = Vector3.Max(high, Vector3.Max(blade.BladeBaseWorld, blade.BladeTipWorld));
            }
            int hits = Physics.OverlapBoxNonAlloc((low + high) * 0.5f, (high - low) * 0.5f, NearHits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            if (hits == NearHits.Length)
            {
                return true;   // a crowd, and there may be a wall among what did not fit
            }
            for (int i = 0; i < hits; i++)
            {
                Collider near = NearHits[i];
                if (near.attachedRigidbody == null && !(near is CharacterController) && !near.transform.IsChildOf(transform) && !IsHeld(near))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Something another body holds or wears, which no wall check here stops at (IsWall): the blade a fighter holds out reaches the one he fights,
        /// and his weapon would have every fighter's arms asked about walls in the open street.
        /// </summary>
        private static bool IsHeld(Collider collider) =>
            collider.GetComponentInParent<ISwordBlade>() != null || collider.GetComponentInParent<CityX.Items.IEquippableItem>() != null;
    }
}
