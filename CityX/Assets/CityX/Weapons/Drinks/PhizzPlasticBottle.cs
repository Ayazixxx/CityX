using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A PLASTIC BOTTLE OF PHIZZ (docs/PHIZZ_CAN.md "The plastic PHIZZ bottle"; owner, 2026-12-09: "make a plastic bottle version of phizz
    /// complete with drinking animation and moving liquid on the inside. reuse the same opening sound from the glass bottle for now"; "the
    /// plastic bottle isnt a weapon its a bargaining tool you can collect for trading with plastivores"). Held and drunk as the glass bottle
    /// is (the same clip: the left hand pulls its cap off, the drink goes down as it is drunk, it heals). It is never thrown, and what is
    /// left of it is the empty Plastic Bottle, a thing only carried.
    /// </summary>
    public sealed class PhizzPlasticBottle : PlasticDrink
    {
        public const string ItemId = ItemRegistry.PhizzPlasticBottle;

        /// <summary>What is left of it: the empty bottle, kept in the bag to trade.</summary>
        public const string EmptyItemId = ItemRegistry.PlasticBottle;

        /// <summary>What it heals, and over how long: the glass bottle's, until the owner says otherwise.</summary>
        public const float Heal = FullBottle.Heal;
        public const float Seconds = FullBottle.Seconds;

        public const float BottleMass = 0.5f;

        /// <summary>The bottle's own colour where no drink is behind it: clear plastic, drawn pale (it is opaque, for the black line round it).</summary>
        public static readonly Color Plastic = new Color(0.80f, 0.87f, 0.88f);

        /// <summary>Its cap: PHIZZ's yellow.</summary>
        public static readonly Color CapColour = new Color(0.96f, 0.80f, 0.12f);

        public override string DrinkItemId => ItemId;
        public override float HealAmount => Heal;
        public override float HealSeconds => Seconds;
        protected override string LeavesItemId => EmptyItemId;
        protected override Vector3 HoldPosition => FullBottle.Hold;
        protected override float Height => PlasticBottleShape.Height * PlasticBottleShape.Scale;
        protected override float InsideRadius => PlasticBottleShape.BodyRadius;
        protected override float FillHeight => PlasticBottleShape.FilledTo;
    }
}
