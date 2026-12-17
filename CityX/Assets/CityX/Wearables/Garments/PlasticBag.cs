using CityX.Items;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// The Plastic Bag (docs/PLASTIC_BAG.md; owner, 2026-12-09: "make a plastic bag wearable on head"): a shopping bag pulled down over the
    /// whole head. Its model (PlasticBagShape, baked by PlasticBagBuilder) is drawn about the head's centre, so it sits on the Head bone's
    /// pivot with no offset.
    /// </summary>
    public sealed class PlasticBag : HeadWearable
    {
        /// <summary>The child holding the mesh.</summary>
        public const string ModelName = "Model";

        protected override string ItemId => ItemRegistry.PlasticBag;

        protected override Vector3 HeadPosition => Vector3.zero;

        /// <summary>It covers the whole head, and any hair would come out through it.</summary>
        protected override bool HidesHair => true;

        protected override bool CoversTheNose => true;

        protected override void Awake()
        {
            base.Awake();
            Transform model = transform.Find(ModelName);
            ThinFilm.Wear(model != null ? model.GetComponent<Renderer>() : null);   // nine parts solid, one seen through, and still outlined
        }
    }
}
