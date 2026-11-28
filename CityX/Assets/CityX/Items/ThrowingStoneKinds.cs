namespace CityX.Items
{
    /// <summary>
    /// THE THINGS PICKED UP OFF THE STREET TO HIT OR THROW (owner, 2026-11-27: "make a weapon thats just a brick you can click to bash into someone or
    /// hold right click to aim and click throw it. make a weapon that just a large rock around the same size maybe a bit bigger that works the same
    /// way"; docs/BRICK_AND_ROCK.md). Every one is the same weapon (Weapons/ThrowingStone), its look and numbers by the same id (Weapons/StoneShape).
    /// An id is what a save stores: never change one once shipped.
    /// </summary>
    public static class ThrowingStoneKinds
    {
        public const string Brick = "brick";
        public const string Rock = "rock";

        /// <summary>Every kind: its id (its console name too) and its name on the card.</summary>
        public static readonly (string ItemId, string DisplayName)[] All =
        {
            (Brick, "Brick"),
            (Rock, "Rock"),
        };

        public static string PrefabPath(string itemId) => $"Assets/CityX/Weapons/Stones/{itemId}.prefab";

        /// <summary>The kind in the air: what another player's throw is shown as (BottleThrower).</summary>
        public static string ThrownPrefabPath(string itemId) => $"Assets/CityX/Weapons/Stones/{itemId}_thrown.prefab";

        public static bool IsStone(string itemId)
        {
            foreach ((string id, _) in All)
            {
                if (id == itemId)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
