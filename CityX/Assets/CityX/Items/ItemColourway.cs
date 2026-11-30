using UnityEngine;

namespace CityX.Items
{
    /// <summary>
    /// One colour of a wearable made in several (the cape, the fingerless gloves, the hoodie): its own item, named and tinted. Each wearable's
    /// list of them (CapeColourways, ...) is what its builder, the item list, the console and the bodies' item prefabs read.
    /// </summary>
    public readonly struct ItemColourway
    {
        /// <summary>The item's id: what the inventory and a save keep.</summary>
        public readonly string ItemId;

        /// <summary>What the item card and the console print.</summary>
        public readonly string DisplayName;

        /// <summary>A short console name (/spawn, /equip), besides the id itself.</summary>
        public readonly string Alias;

        /// <summary>Its colour, as it is before the game's cel shading lights it.</summary>
        public readonly Color Colour;

        public ItemColourway(string itemId, string displayName, string alias, Color colour)
        {
            ItemId = itemId;
            DisplayName = displayName;
            Alias = alias;
            Colour = colour;
        }

        /// <summary>
        /// The colourway in <paramref name="all"/> a console name means: its alias or its id; any of <paramref name="plainNames"/> (the
        /// wearable's own name, "cape") is the first. Null when none.
        /// </summary>
        public static string IdForAlias(string alias, ItemColourway[] all, params string[] plainNames)
        {
            if (System.Array.IndexOf(plainNames, alias) >= 0)
            {
                return all[0].ItemId;
            }
            foreach (ItemColourway each in all)
            {
                if (each.Alias == alias || each.ItemId == alias)
                {
                    return each.ItemId;
                }
            }
            return null;
        }
    }
}
