using CityX.Character;
using CityX.Items;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// Anything worn rigidly on the head (a hat, a helmet): lying on the ground it is picked up with E, worn it rides the Head bone at the
    /// item's own offset. Nothing about headwear bends with the body, so it is parented to one bone like the jetpack, not merged into the
    /// skinned body like clothing. Slot replacement (a second hat evicting the first) is Inventory.EquipItemId's job.
    ///
    /// The Head bone's pivot is the head sphere's CENTRE (BodyRig.HeadCentreY), so an offset of FusedBodyShape.HeadRadius up reaches the
    /// top of the head.
    ///
    /// Other players see it on their copy of the wearer (ICosmeticMountable; the Knight Helmet first, every hat since 2026-10-22).
    /// </summary>
    public abstract class HeadWearable : GroundWearable, IEquippableItem, ICosmeticMountable
    {
        private CharacterHair _coveredHair;
        private FaceNose _coveredNose;
        private HeadSpines _coveredSpines;
        private Bounds _roomOnTheHead;

        /// <summary>Where the item's root sits in the Head bone's space.</summary>
        protected abstract Vector3 HeadPosition { get; }

        protected virtual Vector3 HeadRotationEuler => Vector3.zero;

        /// <summary>A closed helmet the hair would poke through: the wearer goes bald while it is on (CharacterHair.Cover).</summary>
        protected virtual bool HidesHair => false;

        /// <summary>It is closed over the middle of the face: a nose that stands out would come through, and is not drawn while it is on (FaceNose.Cover).</summary>
        protected virtual bool CoversTheNose => false;

        /// <summary>
        /// No Animator, or an Animator with no avatar, are both tolerated: GetBoneTransform THROWS when the Animator has no avatar at all
        /// (it only returns null for an avatar lacking that bone).
        /// </summary>
        public void OnEquip(GameObject player, ItemInstanceData instanceData)
        {
            Transform head = HeadBone(player);
            if (head != null)
            {
                transform.SetParent(head, false);
                transform.localPosition = HeadPosition;
                transform.localEulerAngles = HeadRotationEuler;
            }

            MarkEquipped();
            CoverTheHeadOf(player);
        }

        /// <summary>Hides what would come through this on <paramref name="body"/> while it is worn (hair and a nose when this headwear does, a Cactarian's spines under any); once, however often it is called.</summary>
        protected void CoverTheHeadOf(GameObject body)
        {
            if (body == null)
            {
                return;
            }
            if (HidesHair && _coveredHair == null)
            {
                _coveredHair = body.GetComponentInChildren<CharacterHair>(true);
                _coveredHair?.Cover();
            }
            if (_coveredSpines == null)
            {
                _roomOnTheHead = HeadSpines.RoomOf(body, gameObject);   // (a Cactarian's spines would come through whatever it is)
                _coveredSpines = HeadSpines.Cover(body, _roomOnTheHead);
            }
            if (CoversTheNose && _coveredNose == null)
            {
                _coveredNose = FaceNose.Cover(body);
            }
        }

        /// <summary>Gives them back (taken off, or this model destroyed with its wearer's copy).</summary>
        protected void UncoverTheHead()
        {
            if (_coveredHair != null)
            {
                _coveredHair.Uncover();
                _coveredHair = null;
            }
            if (_coveredNose != null)
            {
                _coveredNose.Uncover();
                _coveredNose = null;
            }
            if (_coveredSpines != null)
            {
                _coveredSpines.Uncover(_roomOnTheHead);
                _coveredSpines = null;
            }
        }

        private void OnDestroy()
        {
            UncoverTheHead();
        }

        public void OnUnequip(GameObject player)
        {
            Destroy(gameObject);
        }

        /// <summary>Worn by another player's copy of the wearer: on its head where the wearer has it, its hair and nose covered the same.</summary>
        public void MountCosmetic(GameObject body)
        {
            CosmeticMount.ToBone(transform, body, HumanBodyBones.Head, HeadPosition, HeadRotationEuler, 1.0f);
            CoverTheHeadOf(body);
        }

        public void UnmountCosmetic(GameObject body)
        {
            UncoverTheHead();
        }

        public void SetCosmeticActive(bool active)
        {
        }

        /// <summary>Plain headwear carries no per-instance state.</summary>
        public ItemInstanceData GetInstanceData() => ItemInstanceData.None;

        private static Transform HeadBone(GameObject body)
        {
            var animator = body != null ? body.GetComponentInChildren<Animator>() : null;
            return animator != null && animator.avatar != null ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
        }
    }
}
