using System.Collections.Generic;
using CityX.Items;

namespace CityX.Character
{
    /// <summary>
    /// WHAT A PLASTIVORE SAYS AND WANTS (docs/PLASTIVORES.md). What one who is not hostile says when spoken to is the owner's, word for
    /// word (2026-12-11, "the dialogue options list so far"); where it is a question the player answers yes or no, and yes opens the
    /// trade (NpcTalker). His story and the trade window's line are still stand-ins. And their one rule of trade, which is the owner's
    /// idea made a rule (2026-12-09, of plastic cutlery and bottles: "bargaining tools when trading with plastivores"): a Plastivore
    /// parts with a thing only for a plastic thing.
    /// </summary>
    public static class PlastivoreLines
    {
        public static readonly string[] Greetings =
        {
            "Yo you got any plastic I can have?",
            "I love plastic",
            "I love plastic so much",
            "Hey pal, if you're not talking plastic get to stepping.",
            "PLASTIC! haha I love plastic so much i just scream it sometimes",
            "I would kill a guy for some plastic right now",
            "I'm hungry. You got any plastic on you?",
            "Dude I'm so hungry, you got any plastic on you?",
        };

        /// <summary>Whether a line asks the player something: it is answered yes or no.</summary>
        public static bool IsQuestion(string line) => !string.IsNullOrEmpty(line) && line.TrimEnd().EndsWith("?");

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
