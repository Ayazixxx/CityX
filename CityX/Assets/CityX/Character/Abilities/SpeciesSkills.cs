using System;
using System.Collections.Generic;
using CityX.Core;

namespace CityX.Character
{
    /// <summary>
    /// WHAT A SPECIES LEARNS BY ITSELF (docs/SPECIES.md "By level"; owner, 2026-12-16: "instead of it being a point you spend, every 10 levels or
    /// whatever, it just unlocks"). No point, no tree: at its level it is there, beside what was learnt. Such a skill is never saved with the
    /// character and no reset takes it away: what somebody is and their level say it (SkillBook.SetGiven).
    /// </summary>
    public static class SpeciesSkills
    {
        /// <summary>One skill, and the level it comes at: 1 is from birth.</summary>
        public readonly struct Gift
        {
            public readonly string Skill;
            public readonly int Level;

            public Gift(string skill, int level)
            {
                Skill = skill;
                Level = level;
            }
        }

        /// <summary>"lizards start with climbing" (owner, 2026-12-16).</summary>
        private static readonly Gift[] Lizard = { new Gift(SkillCatalog.Climb, 1) };

        /// <summary>Everything a species ever learns by itself, in the order it comes.</summary>
        public static IReadOnlyList<Gift> Of(string species)
        {
            return species == Species.Lizard ? Lizard : Array.Empty<Gift>();
        }

        /// <summary>What somebody of that species knows by themselves at <paramref name="level"/>.</summary>
        public static IEnumerable<string> At(string species, int level)
        {
            foreach (Gift gift in Of(species))
            {
                if (gift.Level <= level)
                {
                    yield return gift.Skill;
                }
            }
        }

        public static bool Gives(string species, int level, string skill)
        {
            foreach (string given in At(species, level))
            {
                if (given == skill)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
