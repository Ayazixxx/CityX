using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A LITRE OF WATER (docs/PHIZZ_CAN.md "The water bottle"; owner, 2026-12-16: "make a drinkable water bottle have the liquid move around inside the
    /// bottle like the other liquid bottles we have made"): held round its waist and drunk by the bottles' one animation. The water is seen in it, moves
    /// as it is moved and goes down as it is drunk.
    /// </summary>
    public sealed class WaterBottle : PlasticDrink
    {
        public const string ItemId = ItemRegistry.WaterBottle;
        public const string EmptyItemId = ItemRegistry.EmptyWaterBottle;

        /// <summary>What it heals, and over how long: between PHIZZ's small bottle and its two litres, as its size is (mine, until the owner says).</summary>
        public const float Heal = FullBottle.Heal * 1.5f;
        public const float Seconds = FullBottle.Seconds * 1.5f;

        public const float BottleMass = 0.8f;

        /// <summary>The water: pale blue, or it would not be told from the clear plastic round it.</summary>
        public static readonly Color WaterColour = new Color(0.46f, 0.74f, 0.93f);

        public static readonly Color CapColour = new Color(0.94f, 0.95f, 0.96f);

        /// <summary>How much further from the palm its middle is than the small bottle's: it is that much wider where the hand is.</summary>
        public static float Wider => (WaterBottleShape.WaistRadius - PlasticBottleShape.BodyRadius) * WaterBottleShape.Scale + WidensAboveTheWaist;

        /// <summary>The palm is taller than the waist is, and lay this far into the bottle over it (measured on the skin: CanGripPlayTests).</summary>
        public const float WidensAboveTheWaist = 0.016f;

        /// <summary>The thumb reaches up onto the label's panel, and is opened by more than its width asks, as round the two litres (CanGripPlayTests).</summary>
        private const float FingersOpened = 1.3f;

        public override string DrinkItemId => ItemId;
        public override float HealAmount => Heal;
        public override float HealSeconds => Seconds;
        protected override string LeavesItemId => EmptyItemId;
        protected override Color Liquid => WaterColour;
        protected override float HandOpened => WaterBottleShape.LabelRadius / PlasticBottleShape.BodyRadius * FingersOpened;
        protected override Vector3 HoldPosition => HoldOf(WaterBottleShape.Taller * WaterBottleShape.Scale, Wider);
        protected override float Height => WaterBottleShape.Height * WaterBottleShape.Scale;
        protected override float InsideRadius => WaterBottleShape.BodyRadius;
        protected override float FillHeight => WaterBottleShape.FilledTo;
    }
}
