using System.Collections.Generic;
using CityX.Items;

namespace CityX.Character
{
    /// <summary>
    /// WHAT A PLASTIVORE SAYS AND WANTS (docs/PLASTIVORES.md). STAND-INS, every line of it, for the owner to write over: nobody has said
    /// yet how they talk. And their one rule of trade, which is the owner's idea made a rule (2026-12-09, of plastic cutlery and bottles:
    /// "bargaining tools when trading with plastivores"): a Plastivore parts with a thing only for a plastic thing.
    /// </summary>
    public static class PlastivoreLines
    {
        public static readonly string[] Greetings =
        {
            "Plastic?",
            "You have plastic?",
            "...",
            "Smells like plastic on you.",
        };

        public static readonly string[] Stories =
        {
            "We eat plastic. We always have.",
        };

        /// <summary>Said in the trade window when the offer has too little plastic in it.</summary>
        public const string WantsPlastic = "A plastic thing for each thing you take";

        public static string Greeting(float chance) =>
            Greetings[System.Math.Min(Greetings.Length - 1, (int)(System.Math.Max(0.0f, chance) * Greetings.Length))];

        public static string StoryOf(int seed) => Stories[NpcPersona.Pick(seed, 0x9157, Stories.Length)];

        /// <summary>
        /// Whether a Plastivore makes a trade: as many plastic things given (ItemRegistry.IsPlastic: whole or broken, full or empty) as
        /// things asked for. A gift he always takes.
        /// </summary>
        public static bool Takes(IList<string> give, IList<string> take)
        {
            int plastic = 0;
            foreach (string token in give)
            {
                if (ItemRegistry.IsPlastic(ItemToken.IdOf(token)))
                {
                    plastic++;
                }
            }
            return plastic >= take.Count;
        }
    }
}
