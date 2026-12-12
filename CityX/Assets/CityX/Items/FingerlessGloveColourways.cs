using UnityEngine;

namespace CityX.Items
{
    /// <summary>
    /// THE FINGERLESS GLOVES' COLOURS (owner, 2026-11-23: "generate some fingerless gloves. just black and brown for now but make it so we can
    /// make more colorways easily"; docs/FINGERLESS_GLOVES.md). Every pair is the same gloves, made on the wearer's own hands at the moment
    /// they are put on (Wearables/Garments/FingerlessGloves), in one flat colour. A NEW COLOURWAY IS ONE LINE HERE, then CityX/Rebuild Fingerless Gloves
    /// (or the scene rebuild) and the title screen rebuild: the item, its prefab, its material, the console's name for it and the lists every
    /// body draws items from all follow from this table. An id is what a save stores: never change one once shipped.
    /// </summary>
    public static class FingerlessGloveColourways
    {
        public const string BlackItemId = "black_fingerless_gloves";
        public const string BrownItemId = "brown_fingerless_gloves";

        /// <summary>
        /// Every colourway. Black is a very dark grey rather than black: the cel shading's shaded side is darker still, and pure black loses
        /// the fingers' shape to the outline.
        /// </summary>
        public static readonly ItemColourway[] All =
        {
            new ItemColourway(BlackItemId, "Black Fingerless Gloves", "blackgloves", new Color(0.075f, 0.075f, 0.08f)),
            new ItemColourway(BrownItemId, "Brown Fingerless Gloves", "browngloves", new Color(0.36f, 0.21f, 0.11f)),
        };

        /// <summary>Where a colourway's prefab is built (FingerlessGlovesBuilder), for the lists of item prefabs that bodies draw from.</summary>
        public static string PrefabPath(string itemId) => $"Assets/CityX/Wearables/FingerlessGloves/{itemId}.prefab";

        /// <summary>The colourway a console name means: its alias or its id; "gloves" alone is the first (black).</summary>
        public static string ItemIdForAlias(string alias) => ItemColourway.IdForAlias(alias, All, "gloves", "fingerless_gloves", "fingerlessgloves");
    }
}
