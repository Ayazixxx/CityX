using System;
using CityX.Character;

namespace CityX.UI
{
    /// <summary>Which stats the Stats page shows: the kind picked, or what is typed (StatsPanelView).</summary>
    public static class StatSearch
    {
        /// <summary>What players call things the page calls otherwise.</summary>
        private static readonly (string Said, string Meant)[] Short = { ("hp", "health"), ("mp", "mana"), ("dmg", "damage"), ("cdr", "cooldown"), ("armour", "armor") };

        /// <summary>Whether <paramref name="stat"/> is of that kind and, when something is typed, has every word of it (or its beginning) in what it says of itself.</summary>
        public static bool Shows(StatDefinition stat, StatGroup? group, string typed)
        {
            if (group.HasValue && !stat.IsOf(group.Value))
            {
                return false;
            }
            foreach (string word in (typed ?? string.Empty).Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int said = Array.FindIndex(Short, pair => pair.Said.Equals(word, StringComparison.OrdinalIgnoreCase));
                if (!Says(stat, said >= 0 ? Short[said].Meant : word))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool Says(StatDefinition stat, string word)
        {
            return Has(stat.Name, word) || Has(stat.Description, word) || Has(stat.Noun, word) || Has(stat.Group.ToString(), word);
        }

        private static bool Has(string text, string word) => text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
