using CityX.Items;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>PUTTING THINGS DOWN (docs/DROPPED_ITEMS.md; owner, 2026-12-02: "make a way to drop items out of inventory").</summary>
    public sealed partial class Inventory
    {
        /// <summary>Let go this far in front of the body and this high, metres; nearer where a wall is.</summary>
        public const float DropAheadMetres = 0.9f, DropHeightMetres = 1.3f;

        /// <summary>
        /// Drops one thing on the ground in front of the player, from storage slot <paramref name="storageIndex"/>, or the one worn or held in
        /// <paramref name="wornSlot"/> when one is given, for them or anyone to pick up (DroppedItems, shared in a session). False, and nothing lost, when
        /// there is none, or it has no model to lie there.
        /// </summary>
        public bool DropOne(int storageIndex, string wornSlot, GameObject player)
        {
            string itemId = !string.IsNullOrEmpty(wornSlot) ? EquippedItemId(wornSlot)
                : storageIndex >= 0 && storageIndex < Storage.Length ? Storage[storageIndex].ItemId : null;
            GameObject prefab = string.IsNullOrEmpty(itemId) ? null : PrefabForItem(itemId);
            if (player == null || prefab == null || !TakeOut(itemId, wornSlot, storageIndex, player, out ItemInstanceData data))
            {
                return false;
            }
            Transform body = player.transform;
            Vector3 chest = body.position + Vector3.up * DropHeightMetres;
            float ahead = DropAheadMetres;
            if (Physics.SphereCast(chest, 0.15f, body.forward, out RaycastHit wall, DropAheadMetres + 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !wall.transform.IsChildOf(body))
            {
                ahead = Mathf.Max(0.1f, wall.distance - 0.2f);
            }
            var locomotion = player.GetComponent<PlayerLocomotion>();
            DroppedItems.Shared.Drop(DroppedItem.LetGo(itemId, data, new Pose(chest + body.forward * ahead, body.rotation), body,
                locomotion != null ? locomotion.Velocity : Vector3.zero, Vector3.zero), shared: true, player, prefab);
            return true;
        }
    }
}
