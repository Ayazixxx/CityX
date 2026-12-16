using CityX.Items;

namespace CityX.Weapons
{
    /// <summary>A CAN OF PHIZZ (docs/PHIZZ_CAN.md): the owner's banana soda (2026-11-23: "make it heal how we described 80 hp over 10 seconds"), drunk as any can with a tab is.</summary>
    public sealed class PhizzCan : TabCan
    {
        public const string ItemId = ItemRegistry.PhizzCan;

        /// <summary>The can in the air, thrown (PhizzCanBuilder).</summary>
        public const string ThrownPrefabPath = "Assets/CityX/Weapons/Cans/phizz_can_thrown.prefab";

        /// <summary>What a can heals, and over how long (the owner's).</summary>
        public const float Heal = 80.0f;
        public const float Seconds = 10.0f;

        public override string DrinkItemId => ItemId;
        public override float HealAmount => Heal;
        public override float HealSeconds => Seconds;
    }
}
