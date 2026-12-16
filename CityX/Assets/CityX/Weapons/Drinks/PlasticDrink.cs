using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A DRINK IN A PLASTIC BOTTLE (docs/PHIZZ_CAN.md): PHIZZ's small one and its two litres, and the water bottle. Drunk with the glass bottle's
    /// animation, whatever its size; never thrown (owner, 2026-12-09: "the plastic bottle isnt a weapon its a bargaining tool you can collect for trading
    /// with plastivores"); emptied, it is a plastic thing only carried.
    /// </summary>
    public abstract class PlasticDrink : BottledDrink
    {
        /// <summary>What is left of it: the empty bottle, kept in the bag to trade.</summary>
        protected abstract string LeavesItemId { get; }

        /// <summary>How much less the fingers and the thumb bend round it than round the small bottle: their bend is the curve of what they hold.</summary>
        protected virtual float HandOpened => 1.0f;

        public override string Clip => FullBottle.DrinkClip;

        public override Vector3 ClipLip => FullBottle.Hold + HoldRotation * new Vector3(-MouthRadius, PlasticBottleShape.Height * PlasticBottleShape.Scale, 0.0f);

        protected override float ModelScale => PlasticBottleShape.Scale;

        /// <summary>One neck for all of them, as they have one cap.</summary>
        protected override float MouthRadius => PlasticBottleShape.NeckRadius * PlasticBottleShape.Scale;

        protected override bool Throwable => false;

        protected override float FingerKnuckle => base.FingerKnuckle / HandOpened;

        protected override float FingerTip => base.FingerTip / HandOpened;

        protected override float ThumbRootFold => base.ThumbRootFold / HandOpened;

        protected override float ThumbTipFold => base.ThumbTipFold / HandOpened;

        /// <summary>
        /// The small bottle's hold for a bigger one: its foot hanging lower by how much <paramref name="taller"/> it is, so its mouth comes to the mouth as
        /// the small one's does, and its middle further off the palm by how much <paramref name="wider"/> it is there (the palm faces the hand bone's -y).
        /// Both the game's metres.
        /// </summary>
        protected static Vector3 HoldOf(float taller, float wider) => FullBottle.Hold + Vector3.down * wider + HoldRotation * (Vector3.down * taller);

        public override void Finished()
        {
            DrinkStack.Drunk(this, Holder, LeavesItemId);
        }

        /// <summary>Struck or shot where it lies it splashes and is knocked away: plastic does not shatter, and nothing of it is left.</summary>
        protected override void Burst(Vector3 point, Vector3 direction)
        {
        }
    }
}
