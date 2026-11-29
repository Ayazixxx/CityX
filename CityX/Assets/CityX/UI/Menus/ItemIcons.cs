using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// Every item's picture for the bag (owner, 2026-11-28: "generate an icon for each item that goes in inventory like how you did with the
    /// hairstyles"): its own model photographed in the game's cel look as pixel art, a held thing laid along the diagonal, a garment as it is worn
    /// with the body taken away (ItemIconBake, docs/ITEM_ICONS.md). Under a Resources folder: UI/Resources/ItemIcons/{item id}.png.
    /// </summary>
    public static class ItemIcons
    {
        public const string Folder = "ItemIcons";

        /// <summary>The picture's size; drawn <see cref="Pixels"/> across, each pixel a hard block.</summary>
        public const int Size = 128;
        public const int Pixels = 32;

        /// <summary>The picture of <paramref name="itemId"/>, see-through round the item; null where none has been baked.</summary>
        public static Texture2D For(string itemId) => string.IsNullOrEmpty(itemId) ? null : Resources.Load<Texture2D>(Folder + "/" + itemId);
    }
}
