using CityX.Core;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A CAN OF OIL (docs/SPECIES.md; owner, 2026-12-14: a robot "heals with fuel and oil"): the soda can painted over, opened and drunk the same way. It
    /// heals a robot as a can of PHIZZ heals anybody else, and does nothing for anybody else. It is no weapon and is not thrown.
    /// </summary>
    public sealed class OilCan : TabCan
    {
        public const string ItemId = ItemRegistry.OilCan;

        /// <summary>As much as the can of soda, until the owner says otherwise.</summary>
        public const float Heal = PhizzCan.Heal;
        public const float Seconds = PhizzCan.Seconds;

        public static readonly Color OilColour = new Color(0.07f, 0.05f, 0.04f);

        public override string DrinkItemId => ItemId;
        public override float HealAmount => Heal;
        public override float HealSeconds => Seconds;
        public override Nourishment Nourishes => Nourishment.Oil;
        protected override Color Liquid => OilColour;
        protected override bool Throwable => false;
    }
}
