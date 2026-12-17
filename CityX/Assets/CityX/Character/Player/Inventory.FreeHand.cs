using System.Collections.Generic;
using CityX.Items;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The hand emptied for a moment, for something that is no weapon: a thing being eaten (Eater), what was in it keeping its slot and its state; or a
    /// drink that takes the weapon's slot (QuickDrink), what was in it waiting in the bag.
    /// </summary>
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

        /// <summary>
        /// The weapon slot in hand emptied into the bag, a pair of pistols both, and <paramref name="itemId"/> out of the bag put in it and in the hand.
        /// What was there is written in <paramref name="lent"/> (ItemTokens, the right hand's first) for <see cref="GiveBackSlot"/>. False, with nothing
        /// moved, if the bag has no room or no such item.
        /// </summary>
        public bool LendSlot(string itemId, List<string> lent, GameObject player)
        {
            lent.Clear();
            string slot = ActiveWeaponSlot, pair = PistolPairs.PairOf(slot);
            if (CountInStorage(itemId) <= 0 || PrefabFor(itemId) == null || !PairsFitInStorage(slot, pair))
            {
                return false;
            }
            Holster(slot, player);   // both as they are now are then what the holster keeps
            foreach (string place in new[] { slot, pair })
            {
                if (!string.IsNullOrEmpty(EquippedItemId(place)))
                {
                    lent.Add(StateIn(place));
                }
            }
            bool stowed = (string.IsNullOrEmpty(EquippedItemId(pair)) || Unequip(pair, player, false))
                          && (string.IsNullOrEmpty(EquippedItemId(slot)) || Unequip(slot, player, false));
            if (stowed && RemoveFromStorage(itemId, 1, out ItemInstanceData taken))
            {
                PutAway(slot, itemId, taken);
            }
            Draw(slot, player);
            NotifyEquipmentChanged();
            return stowed;
        }

        /// <summary>
        /// <paramref name="slot"/> has back what <see cref="LendSlot"/> put in the bag, drawn if it is the slot in hand; <paramref name="standIn"/>, if it
        /// is there yet, goes in the bag. Something else put there since stays, and what was lent stays in the bag.
        /// </summary>
        public void GiveBackSlot(string slot, List<string> lent, string standIn, GameObject player)
        {
            string there = EquippedItemId(slot), left = null;
            if (!string.IsNullOrEmpty(there))
            {
                if (there != standIn)
                {
                    return;
                }
                Holster(slot, player);
                left = StateIn(slot);
                _holstered.Remove(slot);
                _equipment[slot] = string.Empty;
            }
            if (lent.Count > 0 && TakeFromStorage(lent[0], out ItemInstanceData right))
            {
                if (lent.Count > 1 && PairsPistols && TakeFromStorage(lent[1], out ItemInstanceData second))
                {
                    PutAway(PistolPairs.PairOf(slot), ItemToken.IdOf(lent[1]), second);
                }
                PutAway(slot, ItemToken.IdOf(lent[0]), right);
                if (slot == ActiveWeaponSlot)
                {
                    Draw(slot, player);
                }
            }
            if (left != null)
            {
                AddOrSetDown(ItemToken.IdOf(left), ItemToken.DataOf(left));   // (last: what was lent has left it room)
            }
            NotifyEquipmentChanged();
        }

        /// <summary>One out of the bag, the one in just the state its ItemToken says. False if it is not there.</summary>
        public bool TakeFromStorage(string token, out ItemInstanceData data)
        {
            data = ItemInstanceData.None;
            for (int i = 0; i < Storage.Length; i++)
            {
                if (!Storage[i].IsEmpty && ItemToken.Write(Storage[i].ItemId, Storage[i].InstanceData) == token)
                {
                    return RemoveFromStorageAt(i, 1, out data);
                }
            }
            return false;
        }

        /// <summary>What is put away in a weapon's place, as its ItemToken.</summary>
        private string StateIn(string place)
        {
            _holstered.TryGetValue(place, out ItemInstanceData data);
            return ItemToken.Write(EquippedItemId(place), data);
        }

        /// <summary>An item in an empty weapon's place, put away.</summary>
        private void PutAway(string place, string itemId, ItemInstanceData data)
        {
            _equipment[place] = itemId;
            _equippedInstances[place] = null;
            _holstered[place] = data;
        }
    }
}
