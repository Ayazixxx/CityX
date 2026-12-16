using UnityEngine;

namespace CityX.Character
{
    /// <summary>The hand emptied for a moment, for something that is no weapon (a thing being eaten: Eater): what was in it keeps its slot and its state.</summary>
    public sealed partial class Inventory
    {
        /// <summary>What is in the hand goes into its holster, a pair of pistols both. False with nothing in hand.</summary>
        public bool PutAwayInHand(GameObject player)
        {
            if (EquippedInstance(ActiveWeaponSlot) == null)
            {
                return false;
            }
            Holster(ActiveWeaponSlot, player);
            NotifyEquipmentChanged();
            return true;
        }

        /// <summary>What was put away is taken out again, unless something else has come into the hand since.</summary>
        public void TakeBackInHand(GameObject player)
        {
            if (EquippedInstance(ActiveWeaponSlot) == null && Draw(ActiveWeaponSlot, player))
            {
                NotifyEquipmentChanged();
            }
        }
    }
}
