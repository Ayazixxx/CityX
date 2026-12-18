using CityX.Character;
using CityX.Core;
using CityX.Items;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// Base for garments that deform with the body across several joints at
    /// once -- the hooded cloak (the whole body) -- rather than the coarse rigid per-bone attachment the old
    /// t-shirt/hoodie used, which could not span a joint without tearing.
    ///
    /// Ported from wearables/hooded_cloak.gd's own wear_on(): SkinnedGarmentBuilder pre-bakes the garment mesh, in the
    /// editor, against this rig's own 14 named bones AT REST -- the exact
    /// bindpose convention FusedBodyBuilder uses for the body itself. The
    /// bake and the live pose agree exactly at rest, and deform together
    /// identically to the body from there, because both were bound the same
    /// way against the same rest geometry.
    ///
    /// PUTTING THE GARMENT ON DOES NOT BUILD ITS OWN RENDERER -- it registers
    /// with SkinnedGarmentCombiner instead, which owns ONE shared
    /// SkinnedMeshRenderer for whatever is currently worn. See that class's
    /// own doc comment for why: a real skin evaluation runs once per
    /// renderer, and this project expects "100s if not 1000s" of items
    /// across many players in one area eventually, so the per-character
    /// rendering cost has to stay bounded by slot count, not catalog size.
    ///
    /// OTHER PLAYERS SEE IT (2026-10-22): it is put on their copy of the
    /// wearer the same way (ICosmeticMountable), and keeps running there
    /// (ICosmeticKeepsRunning) for what it does to the body each frame.
    /// </summary>
    public abstract class SkinnedGarment : MonoBehaviour, IEquippableItem, ICosmeticMountable, ICosmeticKeepsRunning, IWornItem, OutfitChange.IMadeOfAllWorn
    {
        public const float InteractRange = 2.5f;

        /// <summary>
        /// The 14 bones every garment mesh is baked against, in bind order.
        /// The ORDER is load-bearing: BoneWeight.boneIndexN are indices into
        /// this array, not names, so BlenderGarmentMesh, the garments' own
        /// scripts (SourceArt/garment_rig.py) and this file must agree on it.
        /// </summary>
        public static readonly HumanBodyBones[] Bones =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
        };

        [Tooltip("Baked by SkinnedGarmentBuilder against this rig's own rest pose.")]
        public Mesh GarmentMesh;

        public Material GarmentMaterial;

        [Tooltip("The non-skinned, tipped-over ground pose. Hidden on equip -- " +
                 "left showing, it sits in its raw bind pose overlapping the live " +
                 "skin and the two z-fight into a flickering, wrong-shaded mess.")]
        public GameObject GroundPreview;

        [Tooltip("The body's triangles this garment covers, one bit each, not drawn while it is worn (BodyUnderGarment). Empty keeps the whole body.")]
        [HideInInspector] public byte[] HiddenBodyTriangles;

        [Tooltip("The body's triangle count HiddenBodyTriangles was made for: another body is drawn whole.")]
        public int HiddenFromBodyTriangles;

        [Tooltip("What this garment hides while shoes are worn too (trousers: the ankles under the hems as well). Empty: HiddenBodyTriangles.")]
        [HideInInspector] public byte[] HiddenBodyTrianglesWithShoes;

        public abstract string ItemId { get; }

        // Worn on a body that falls, it is listed on the body to be taken (CorpseLoot: owner, 2026-11-26, "make it so players can grab the
        // shirt jacket and pants" off a hobo), as a hat or shoes are.
        string IWornItem.WornItemId => ItemId;

        bool IWornItem.IsWorn => _equipped;

        private SkinnedGarmentCombiner Combiner { get; set; }

        private readonly GroundPickup _pickup = new GroundPickup();
        private bool _equipped;
        private SkinnedMeshRenderer _bodySkin;

        private void Update()
        {
            if (!_equipped && _pickup.TappedWithin(transform.position, InteractRange))
            {
                GroundPickup.Take(_pickup.Player, gameObject, ItemId, GetInstanceData());
            }
        }

        private void OnTriggerEnter(Collider other) => _pickup.Entered(other);

        private void OnTriggerExit(Collider other) => _pickup.Left(other);

        public void OnEquip(GameObject player, ItemInstanceData instanceData)
        {
            TakeInstanceData(instanceData);
            PutOn(player);
        }

        /// <summary>What this one garment carries (a pressed shirt's design), handed over as it is put on; plain clothing carries nothing.</summary>
        protected virtual void TakeInstanceData(ItemInstanceData instanceData)
        {
        }

        /// <summary>The material the worn skin is drawn in (a pressed shirt's printed one).</summary>
        protected virtual Material WornMaterial => GarmentMaterial;

        /// <summary>Unregisters from the shared combiner, then destroys the (by then bare) root.</summary>
        public void OnUnequip(GameObject player)
        {
            TakeOff();
            Destroy(gameObject);
        }

        /// <summary>Worn by another player's copy of the wearer: drawn on its body as on the wearer's own.</summary>
        public void MountCosmetic(GameObject body)
        {
            PutOn(body);
        }

        /// <summary>Off the copy; NetworkedEquipmentSync destroys the model.</summary>
        public void UnmountCosmetic(GameObject body)
        {
            TakeOff();
        }

        public void SetCosmeticActive(bool active)
        {
        }

        private void PutOn(GameObject player)
        {
            _equipped = true;
            // Worn, it is no longer lying there to be picked up: its pickup sphere (2.5 m round the wearer) off, as a hat's is
            // (GroundWearable.MarkEquipped). Left on, every worn garment in a street fight was told of every body part that brushed it.
            if (TryGetComponent(out SphereCollider pickupTrigger))
            {
                pickupTrigger.enabled = false;
            }
            // Left showing, the ground pose's own raw, unposed mesh sits
            // right where the live skin also renders and the two z-fight
            // into a flickering, wrongly-shaded mess -- confirmed by
            // rendering it before this fix, which looked like a rainbow
            // texture failure until the actual cause (two overlapping
            // copies of the same mesh) turned up.
            if (GroundPreview != null)
            {
                GroundPreview.SetActive(false);
            }

            var animator = player.GetComponentInChildren<Animator>();
            // GetBoneTransform THROWS rather than returning null when the
            // Animator has no avatar at all (as opposed to an avatar that
            // simply lacks one particular bone, which it tolerates) -- so
            // this has to be checked up front rather than only null-checked
            // after the fact.
            if (animator == null || animator.avatar == null || GarmentMesh == null)
            {
                return;
            }
            _wornBy = player;
            if (OnTheLegs && !(_legWear ??= new LegWear(DressAgain)).PutOn(player))
            {
                return;   // worn, and not drawn: there are no legs for it to be on
            }

            // Shared by every worn garment, not built per-item -- see
            // SkinnedGarmentCombiner's own class comment: a real GPU skin
            // evaluation runs once per SkinnedMeshRenderer, and with
            // "100s if not 1000s" of items eventually in the catalog that
            // cost has to stay bounded by how many SLOTS exist (at most a
            // top and legs go through this), not by catalog size.
            Combiner = player.GetComponent<SkinnedGarmentCombiner>();
            if (Combiner == null)
            {
                Combiner = player.AddComponent<SkinnedGarmentCombiner>();
            }
            Combiner.Register(ItemId, GarmentMesh, WornMaterial);
            if (OverlayMaterial != null)
            {
                Combiner.Register(OverlayId, GarmentMesh, OverlayMaterial);
            }
            CoverBody(player);
            _wearer = animator;
            if (TucksHairUnderCollar && !OutfitChange.Waits(this))
            {
                TuckTheHair();
            }
            OnEquipped(player);
        }

        /// <summary>Put on with other clothes (OutfitChange), the hair is tucked in once they are all made one: the collar's own bone is not there before.</summary>
        void OutfitChange.IMadeOfAllWorn.Make()
        {
            if (Combiner != null)
            {
                TuckTheHair();
            }
        }

        private void TuckTheHair()
        {
            if (GarmentCollar.TuckHairUnder(_wearer, GarmentMesh, CollarRimHalfWidth))
            {
                _tuckedUnder = _wearer;
            }
        }

        /// <summary>
        /// The garment has a high collar the wearer's hair goes down inside (GarmentCollar), as a coat's fur collar does, rather than being laid over the
        /// garment as it is over a shirt.
        /// </summary>
        protected virtual bool TucksHairUnderCollar => false;

        /// <summary>
        /// How far either side of the collar's middle line its rim is read (GarmentCollar.TryMeasure): by default the whole collar's highest point
        /// behind the neck; a collar that rises higher at the sides than straight behind the head reads it there, or the hair is drawn in above the
        /// collar behind the head and the scalp shows.
        /// </summary>
        protected virtual float CollarRimHalfWidth => float.PositiveInfinity;

        private Animator _wearer, _tuckedUnder;

        /// <summary>Worn on the legs (trousers): not drawn on a body that has none (LegWear).</summary>
        protected virtual bool OnTheLegs => false;

        private LegWear _legWear;
        private GameObject _wornBy;

        /// <summary>The body under it has become another species: on it again, as that one wears it.</summary>
        private void DressAgain()
        {
            GameObject body = _wornBy;
            TakeOff();
            PutOn(body);
        }

        private void OnDestroy()
        {
            _legWear?.TakenOff();
        }

        /// <summary>What this garment hid of the body drawn again (WornBodyCover) and the worn skin unregistered.</summary>
        private void TakeOff()
        {
            _legWear?.TakenOff();
            OnUnequipped();
            if (_tuckedUnder != null)
            {
                HairPush.Untuck(_tuckedUnder);
                _tuckedUnder = null;
            }
            WornBodyCover.Show(_bodySkin, this);
            _bodySkin = null;
            if (Combiner != null)
            {
                Combiner.Unregister(ItemId);
                Combiner.Unregister(OverlayId);
            }
            Combiner = null;
        }

        /// <summary>Draws the body without what this garment hides, along with what the others worn on it hide (WornBodyCover).</summary>
        private void CoverBody(GameObject player)
        {
            if (HiddenBodyTriangles == null || HiddenBodyTriangles.Length == 0)
            {
                return;
            }
            Transform skin = TransformSearch.FindDeep(player.transform, BodySurface.SkinName);
            _bodySkin = skin != null ? skin.GetComponent<SkinnedMeshRenderer>() : null;
            if (_bodySkin != null)
            {
                WornBodyCover.Hide(_bodySkin, this, HiddenBodyTriangles, HiddenFromBodyTriangles, HiddenBodyTrianglesWithShoes);
            }
        }

        /// <summary>
        /// Called once the live skin is built and showing: nothing further for a plain garment.
        /// </summary>
        protected virtual void OnEquipped(GameObject player)
        {
        }

        /// <summary>The reverse of OnEquipped, called before the skin is torn down.</summary>
        protected virtual void OnUnequipped()
        {
        }

        /// <summary>Draws <paramref name="mesh"/> as this garment's worn skin in place of what it wore (a coat with its hood up for the same coat with it down).</summary>
        protected void ShowWorn(Mesh mesh, Material material)
        {
            if (Combiner != null && mesh != null)
            {
                Combiner.Unregister(ItemId);
                Combiner.Register(ItemId, mesh, material != null ? material : GarmentMaterial);
                if (OverlayMaterial != null)
                {
                    Combiner.Unregister(OverlayId);
                    Combiner.Register(OverlayId, mesh, OverlayMaterial);
                }
            }
        }

        /// <summary>
        /// A second layer of the worn skin, drawn over it in a material of its own; null for none. The Mesh Shirt's sheer cloth between its
        /// threads: one material cannot both cut the threads out solid and blend the cloth between them.
        /// </summary>
        protected virtual Material OverlayMaterial => null;

        private string OverlayId => ItemId + "+overlay";

        /// <summary>Plain clothing carries no per-instance state.</summary>
        public virtual ItemInstanceData GetInstanceData() => ItemInstanceData.None;
    }
}
