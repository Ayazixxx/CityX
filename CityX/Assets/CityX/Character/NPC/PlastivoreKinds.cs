namespace CityX.Character
{
    /// <summary>
    /// THE PLASTIVORES' MAKES (docs/PLASTIVORES.md; owner, 2026-12-08: "humanoids that survived off plastic and genetically evolved to become
    /// a new species separate from human", "i want there to be different types of Plastivores some hostile some more civilized and you can
    /// conversate with and maybe recruit, do quests for, trade"). Two so far, each a prefab of its own, so every machine in a session
    /// spawns the same one by its name: the civilized one, who minds his own business, talks and trades for plastic; and the feral one,
    /// who goes for anybody he sees.
    /// </summary>
    public static class PlastivoreKinds
    {
        /// <summary>What /spawn and the mob spawner ask for.</summary>
        public const string Civil = "plastivore";
        public const string Feral = "feralplastivore";

        public static readonly string[] All = { Civil, Feral };

        /// <summary>The share of Plastivores met in the street that are feral (mine, until the owner says where each lives).</summary>
        public const float FeralShare = 1.0f / 3.0f;

        public static bool IsPlastivore(string kind) => kind == Civil || kind == Feral;

        /// <summary>A Plastivore by a roll of 0 to 1.</summary>
        public static string Pick(float roll) => roll < FeralShare ? Feral : Civil;

        /// <summary>The prefab's name for a kind: a fallen one's loot window reads it (CorpseLoot.NameOf).</summary>
        public static string PrefabNameOf(string kind) => kind == Feral ? "FeralPlastivore" : "Plastivore";
    }
}
