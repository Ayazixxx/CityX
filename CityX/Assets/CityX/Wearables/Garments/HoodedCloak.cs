using CityX.Character;
using CityX.Items;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// A full-length brown robe with a hood, worn as a top (docs/BROWN_CLOAK.md). Made with its arms straight out (owner, 2026-12-17), so its sleeves
    /// follow every move of the arms: nothing of the wearer's own pose is changed for it, and it stays on through a grapple swing.
    /// </summary>
    public sealed class HoodedCloak : SkinnedGarment
    {
        private CharacterHair _coveredHair;
        private HeadSpines _coveredSpines;

        public override string ItemId => ItemRegistry.HoodedCloak;

        /// <summary>The hood lies close on the head: any hair would come out through it, so it is hidden while this is worn, as under a hat.</summary>
        protected override void OnEquipped(GameObject player)
        {
            _coveredHair = player.GetComponentInChildren<CharacterHair>(true);
            _coveredHair?.Cover();
            _coveredSpines = HeadSpines.Cover(player, HeadSpines.AllOfIt);
        }

        protected override void OnUnequipped()
        {
            if (_coveredHair != null)
            {
                _coveredHair.Uncover();
                _coveredHair = null;
            }
            if (_coveredSpines != null)
            {
                _coveredSpines.Uncover(HeadSpines.AllOfIt);
                _coveredSpines = null;
            }
        }
    }
}
