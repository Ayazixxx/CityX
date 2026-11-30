using UnityEngine;

namespace CityX.Items
{
    /// <summary>
    /// THE HOODIE'S COLOURWAYS (docs/HOODIE.md; owner, 2026-11-30: "make a basic hoodie item ... that we can put images on using the heat press
    /// and make a bunch of color variations easily"): one item a colour, the hoodie's grey detail (its folds, ribbing and pocket) tinted with it.
    /// A new colourway is one line in <see cref="All"/>; the builder, the item list, the console and the bodies' item prefabs all read this list.
    /// </summary>
    public static class HoodieColourways
    {
        public const string GreyItemId = "grey_hoodie";
        public const string BlackItemId = "black_hoodie";
        public const string WhiteItemId = "white_hoodie";

        /// <summary>
        /// Every colourway. Black is a very dark grey (pure black loses the folds to the outline); white is the T-Shirt's white cotton.
        /// </summary>
        public static readonly ItemColourway[] All =
        {
            new ItemColourway(GreyItemId, "Grey Hoodie", "greyhoodie", new Color(0.52f, 0.53f, 0.55f)),
            new ItemColourway(BlackItemId, "Black Hoodie", "blackhoodie", new Color(0.07f, 0.07f, 0.075f)),
            new ItemColourway(WhiteItemId, "White Hoodie", "whitehoodie", new Color(0.92f, 0.92f, 0.9f)),
        };

        /// <summary>Where a colourway's prefab is built (HoodieBuilder), for the lists of item prefabs that bodies draw from.</summary>
        public static string PrefabPath(string itemId) => $"Assets/CityX/Wearables/Hoodies/{itemId}.prefab";

        /// <summary>The colourway a console name means: its alias or its id; "hoodie" alone is the first (grey).</summary>
        public static string ItemIdForAlias(string alias) => ItemColourway.IdForAlias(alias, All, "hoodie");
    }
}
