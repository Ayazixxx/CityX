using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A FULL PHIZZ BOTTLE (docs/PHIZZ_CAN.md; owner, 2026-11-23: "make the glass bottle full of piss yellow liquid and when you drink its, it visually lowers
    /// until empty", "100 health over 10 seconds", drunk empty it "stays as a weapon"): the soda bottle standing in the fist round its body; drunk, the left
    /// hand pulls the gold cap off, the drink in it goes down as it is drunk, it heals, and what is left is the soda bottle, a weapon to swing and break.
    /// The drink is the glass coloured below a level (CityXLiquid.hlsl): the glass is opaque, so the game's black line goes round it.
    /// </summary>
    public sealed class FullBottle : BottledDrink
    {
        public const string ItemId = ItemRegistry.PhizzBottle;

        /// <summary>What is left of it: the soda bottle, the weapon.</summary>
        public const string EmptyItemId = GlassBottleKinds.Soda;

        public const string DrinkClip = "bottle_drink";

        /// <summary>The bottle in the air, thrown full (FullBottleBuilder).</summary>
        public const string ThrownPrefabPath = "Assets/CityX/Weapons/Cans/phizz_bottle_thrown.prefab";

        /// <summary>What a full bottle heals, and over how long (the owner's).</summary>
        public const float Heal = 100.0f;
        public const float Seconds = 10.0f;

        /// <summary>
        /// The bottle in the right hand bone's frame, standing as the can does: the fist round the straight of its body, below the shoulder (higher, the thumb went over the shoulder into the glass: CanGripPlayTests). Keep in step with
        /// CityX/SourceArt/Drink/can_drink_build.py's BOTTLE_HOLD.
        /// </summary>
        public static readonly Vector3 Hold = new Vector3(0.10f, -0.120f, -0.105f);

        /// <summary>The drink's colour (the owner's "piss yellow").</summary>
        public static readonly Color LiquidColour = new Color(0.93f, 0.82f, 0.18f);

        /// <summary>How high it is filled, a real bottle's metres above its base: to the foot of the neck, as a bottle from the shop is.</summary>
        public const float FilledTo = 0.19f;

        public const float BottleMass = 0.6f;

        public override string DrinkItemId => ItemId;
        public override string Clip => DrinkClip;
        public override float HealAmount => Heal;
        public override float HealSeconds => Seconds;
        protected override Vector3 HoldPosition => Hold;

        protected override float Height => Shape != null ? Shape.Height * Shape.Scale : 0.6f;

        protected override float MouthRadius => Shape != null ? Shape.NeckRadius * Shape.Scale : 0.03f;

        /// <summary>Its shape: the soda bottle's, at the soda bottle's size.</summary>
        private static BottleShape Shape => BottleShape.For(GlassBottleKinds.Soda);

        protected override float InsideRadius => Shape != null ? Shape.BodyRadius : 0.03f;
        protected override float FillHeight => FilledTo;
        protected override float ModelScale => Shape != null ? Shape.Scale : 1.0f;

        public override void Finished()
        {
            DrinkStack.Drunk(this, Holder, EmptyItemId);
        }

        [Tooltip("The soda bottle's own pieces (BottleShatter), made about its neck: broken where it lies.")]
        public GameObject ShatterPrefab;

        /// <summary>Broken where it lies: it bursts into the soda bottle's pieces (made in the held frame: the neck at the origin, the base along +Y).</summary>
        protected override void Burst(Vector3 point, Vector3 direction)
        {
            BottleShape shape = Shape;
            Vector3 neck = transform.TransformPoint(Vector3.up * (shape != null ? shape.GripHeight * shape.Scale : 0.4f));
            BottleShatter.Spawn(ShatterPrefab, neck, transform.rotation * Quaternion.Euler(180.0f, 0.0f, 0.0f), direction * 2.0f, -direction);
        }
    }
}
