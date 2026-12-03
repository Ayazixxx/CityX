using CityX.Core;
using CityX.Items;

namespace CityX.Character
{
    /// <summary>THINGS BETWEEN THE BAG AND FURNITURE (docs/HOMES.md): whole stacks, each with its state.</summary>
    public sealed partial class Inventory
    {
        /// <summary>Takes everything in a storage slot out, as the entry furniture keeps; null for an empty slot.</summary>
        public BagEntry TakeStack(int index)
        {
            if (index < 0 || index >= Storage.Length || Storage[index].IsEmpty)
            {
                return null;
            }
            StorageSlot slot = Storage[index];
            Storage[index] = default;
            return Entry(string.Empty, index, slot.ItemId, slot.Count, slot.InstanceData);
        }

        /// <summary>Whether <paramref name="entry"/> fits: an empty slot, or a stack of it with room for all of it.</summary>
        public bool HasRoomForStack(BagEntry entry) => SlotForStack(entry) >= 0;

        /// <summary>Puts <paramref name="entry"/> in the bag, all of it or nothing.</summary>
        public bool PutStack(BagEntry entry)
        {
            int slot = SlotForStack(entry);
            if (slot < 0)
            {
                return false;
            }
            if (Storage[slot].IsEmpty)
            {
                Storage[slot] = new StorageSlot { ItemId = entry.ItemId, Count = entry.Count, InstanceData = DataOf(entry) };
            }
            else
            {
                Storage[slot].Count += entry.Count;
            }
            return true;
        }

        /// <summary>
        /// Puts in what is this player's now (given them, or refused and coming back) though the bag has filled up since it was asked: furniture cannot
        /// lie in the street, so one single thing that can is set down in front of the body to make room.
        /// </summary>
        public bool PutStackMakingRoom(BagEntry entry)
        {
            if (PutStack(entry))
            {
                return true;
            }
            for (int i = Storage.Length - 1; i >= 0 && this != null; i--)
            {
                if (Storage[i].Count == 1 && DropOne(i, null, gameObject))
                {
                    return PutStack(entry);
                }
            }
            return false;
        }

        private int SlotForStack(BagEntry entry)
        {
            if (entry == null || !ItemRegistry.TryGet(entry.ItemId, out ItemDefinition definition))
            {
                return -1;
            }
            int empty = -1;
            bool plain = DataOf(entry).IsEmpty;
            for (int i = 0; i < Storage.Length; i++)
            {
                if (Storage[i].IsEmpty)
                {
                    if (empty < 0) empty = i;
                }
                else if (plain && Storage[i].ItemId == entry.ItemId && Storage[i].InstanceData.IsEmpty && Storage[i].Count + entry.Count <= definition.StackSize)
                {
                    return i;
                }
            }
            return empty;
        }
    }
}
