using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// TWO LITRES OF PHIZZ (docs/PHIZZ_CAN.md "The two-litre PHIZZ"; owner, 2026-12-10: "make a phizz 2 liter plastic bottle version,
    /// make it drinkable with moving liquid and turn into an empty plastic bottle after"): the plastic PHIZZ bottle's big brother, straight
    /// sided as a real one is, held with the hand opened round its body and drunk by the same animation (TwoLitreBottleShape: the hand
    /// holds it as much lower as it is taller, so its mouth comes to the lips as the small one's does). The drink is seen in it, moves as it is moved, and goes down as
    /// it is drunk. Never thrown; emptied, it is the Two-Litre Plastic Bottle, a thing only carried, plastic to a Plastivore.
    /// </summary>
    public sealed class PhizzTwoLitre : BottledDrink
    {
        public const string ItemId = ItemRegistry.PhizzTwoLitre;

        /// <summary>What is left of it: the big empty bottle, kept in the bag to trade.</summary>
        public const string EmptyItemId = ItemRegistry.TwoLitreBottle;

        /// <summary>What it heals, and over how long: twice the small bottle's over twice the time (mine, until the owner says).</summary>
        public const float Heal = FullBottle.Heal * 2.0f;
        public const float Seconds = FullBottle.Seconds * 2.0f;

        public const float BottleMass = 1.2f;

        /// <summary>Its cap: white, as a big bottle's is.</summary>
        public static readonly Color CapColour = new Color(0.94f, 0.94f, 0.92f);

        /// <summary>The label's band round it, behind the print: a deep violet the yellow of PHIZZ stands on.</summary>
        public static readonly Color BandColour = new Color(0.27f, 0.10f, 0.42f);

        public override string DrinkItemId => ItemId;
        public override string Clip => FullBottle.DrinkClip;
        public override float HealAmount => Heal;
        public override float HealSeconds => Seconds;

        /// <summary>How much further from the palm its middle is than the small bottle's: it is that much wider (at the label's band, where the hand is).</summary>
        public static float Wider => (TwoLitreBottleShape.LabelRadius - PlasticBottleShape.BodyRadius) * TwoLitreBottleShape.Scale + FlatterSide;

        /// <summary>A flatter side meets more of the palm, which lay this far into it held at the width's difference alone (measured on the skin: CanGripPlayTests).</summary>
        public const float FlatterSide = 0.004f;

        /// <summary>The fingers lie round it opened by more than its width alone asks: their tips, further round a flatter side, went in (CanGripPlayTests).</summary>
        public const float FingersOpened = 1.3f;

        /// <summary>How much less the fingers and the thumb bend round it than round the small bottle: by how much wider it is, and a little more.</summary>
        private const float HandOpened = TwoLitreBottleShape.TimesAsWide * FingersOpened;

        /// <summary>
        /// The small bottle's hold, its foot hanging lower by how much taller it is and its middle further off the palm by how much
        /// wider it is (the palm faces the hand bone's -y): the palm lies on its side as it does on the small one's.
        /// </summary>
        public static Vector3 Hold => FullBottle.Hold + Vector3.down * Wider
                                      + HoldRotation * (Vector3.down * (TwoLitreBottleShape.Taller * TwoLitreBottleShape.Scale));

        /// <summary>A bottle about twice as wide: the fingers lie round it opened by as much (their bend is the curve of what they hold).</summary>
        protected override float FingerKnuckle => FingerKnuckleDegrees / HandOpened;

        protected override float FingerTip => FingerTipDegrees / HandOpened;

        protected override float ThumbRootFold => base.ThumbRootFold / HandOpened;

        protected override float ThumbTipFold => base.ThumbTipFold / HandOpened;

        protected override Vector3 HoldPosition => Hold;

        protected override float MiddleHeight => TwoLitreBottleShape.Height * TwoLitreBottleShape.Scale * 0.5f;

        protected override float InsideRadius => TwoLitreBottleShape.BodyRadius;
        protected override float FillHeight => TwoLitreBottleShape.FilledTo;
        protected override float ModelScale => TwoLitreBottleShape.Scale;

        /// <summary>No weapon: it is not thrown.</summary>
        protected override bool Throwable => false;

        public override void Finished()
        {
            DrinkStack.Drunk(this, Holder, EmptyItemId);
        }

        /// <summary>Struck or shot where it lies it is knocked away: plastic does not shatter, and nothing of it is left.</summary>
        protected override void Burst(Vector3 point, Vector3 direction)
        {
        }
    }
}
