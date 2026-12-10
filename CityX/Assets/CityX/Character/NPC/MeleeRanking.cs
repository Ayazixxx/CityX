using System;
using CityX.Items;

namespace CityX.Character
{
    /// <summary>
    /// WHICH MELEE WEAPON IS THE STRONGEST, best first: what an NPC that has a choice fights with (NpcGear; owner, 2026-12-02: "they will use whatever is
    /// strongest as their primary"). Every weapon swung is in it (HoboGearTests). The order is the melee tournament's, each weapon's share of its duels
    /// won against all the others (docs/MELEE_COMBOS.md, "Results"); a tie goes to the one that beat the other, and the empty bottles stand together.
    /// </summary>
    public static class MeleeRanking
    {
        private static readonly string[] BestFirst =
        {
            ItemRegistry.Chain, ItemRegistry.Spear, ItemRegistry.BoStaff, ItemRegistry.CombatSword, ItemRegistry.Machete, ItemRegistry.SpikeSword,
            ItemRegistry.BaseballBat, ItemRegistry.WoodPlank, ItemRegistry.MetalCrowbar, ItemRegistry.Sledgehammer, ThrowingStoneKinds.Rock,
            ItemRegistry.KitchenKnife, ThrowingStoneKinds.Brick, GlassBottleKinds.Wine, GlassBottleKinds.Classic, GlassBottleKinds.Beer, GlassBottleKinds.Soda,
            ItemRegistry.ButterKnife,
            // Plastic cutlery, the weakest there is, and it snaps: what a Plastivore fights with (docs/PLASTIVORES.md).
            ItemRegistry.PlasticKnife, ItemRegistry.PlasticFork, ItemRegistry.PlasticSpoon,
        };

        /// <summary>0 for the strongest; -1 for what is no melee weapon.</summary>
        public static int PlaceOf(string itemId) => Array.IndexOf(BestFirst, itemId);

        public static bool IsWeapon(string itemId) => PlaceOf(itemId) >= 0;
    }
}
