using System;
using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHAT A SPECIES LEARNS BY ITSELF (docs/SPECIES.md "By level"; owner, 2026-12-16: "instead of it being a point you spend, every 10 levels or
    /// whatever, it just unlocks"). No point: at its level it is there, beside what was learnt, and its stars stand in a constellation of their own on
    /// the skill map of somebody of that species. Such a skill is never saved with the character and no reset takes it away: what somebody is and
    /// their level say it (SkillBook.SetGiven).
    /// </summary>
    public static class SpeciesSkills
    {
        public const string ThickScales = "thick-scales";
        public const string Camouflage = "camouflage";
        public const string GlowingEye = "glowing-eye";
        public const string RocketBoosters = "rocket-boosters";
        public const string LaserEyes = "laser-eyes";

        /// <summary>The levels from one of a species' own abilities to the next (the owner's "every 10 levels or whatever").</summary>
        public const int EveryLevels = 10;

        private const int BirthLevel = 1;

        /// <summary>One skill, and the level it comes at: 1 is from birth.</summary>
        public readonly struct Gift
        {
            public readonly string Skill;
            public readonly int Level;

            /// <summary>What every one of the species can do from the start: nothing it learns.</summary>
            public bool FromBirth => Level <= BirthLevel;

            public Gift(string skill, int level)
            {
                Skill = skill;
                Level = level;
            }
        }

        /// <summary>A species' own constellation, its stars, and everything it is given: one of the trees' skills from birth too ("lizards start with climbing").</summary>
        private sealed class Kind
        {
            public readonly SkillTree Tree;
            public readonly SkillNode[] Nodes;
            public readonly Gift[] Gifts;

            public Kind(string species, string name, string fromBirth, params SkillNode[] nodes)
            {
                Tree = new SkillTree(TreeIdOf(species), name, true, SkillCatalog.HybridWidth);
                Nodes = nodes;
                var gifts = new List<Gift>();
                if (fromBirth != null)
                {
                    gifts.Add(new Gift(fromBirth, BirthLevel));
                }
                foreach (SkillNode node in nodes)
                {
                    gifts.Add(new Gift(node.Id, node.Level));
                }
                Gifts = gifts.ToArray();
            }
        }

        private static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>
        {
            [Species.Lizard] = new Kind(Species.Lizard, "Lizard Person", SkillCatalog.Climb,
                Star(Species.Lizard, 1, ThickScales, "Thick Scales", SkillKind.Passive,
                    "Your scales harden. They stop part of every blow and bullet, on top of what you wear, and more of it every level."),
                Star(Species.Lizard, 2, Camouflage, "Camouflage", SkillKind.Spell,
                    "You take on the look of what is behind you for 12 seconds, and nobody further than a few steps finds you. Landing a blow, or " +
                    "being hurt, gives you away. 45 seconds from one cast to the next.")),
            [Species.Cyclops] = new Kind(Species.Cyclops, "Cyclops", null,
                Star(Species.Cyclops, 1, GlowingEye, "Glowing Eye", SkillKind.Spell,
                    "Your pupil burns red for 8 seconds, and you see everyone within 40 metres through walls, outlined in red, the hidden too. 40 seconds " +
                    "from one cast to the next.")),
            [Species.Robot] = new Kind(Species.Robot, "Robot", null,
                Star(Species.Robot, 1, RocketBoosters, "Rocket Boosters", SkillKind.Spell,
                    "Hold the key and fire from your feet lifts you, off the ground or out of a fall, for a little over a second. Standing on something " +
                    "fills them again."),
                Star(Species.Robot, 2, LaserEyes, "Laser Eyes", SkillKind.Spell,
                    "Red beams from your eyes burn what the crosshair is on for 2.5 seconds, 24 damage a second, up to 24 metres away. 20 seconds from " +
                    "one cast to the next.")),
        };

        private static string TreeIdOf(string species) => "species-" + species;

        /// <summary>The <paramref name="nth"/> star of a species, one above the other, a step of levels apart.</summary>
        private static SkillNode Star(string species, int nth, string id, string name, SkillKind kind, string description)
        {
            return new SkillNode(id, name, TreeIdOf(species), kind, new Vector2(0.0f, (nth - 1) * SkillCatalog.RowSpacing), description, level: nth * EveryLevels);
        }

        /// <summary>Everything a species ever learns by itself, in the order it comes.</summary>
        public static IReadOnlyList<Gift> Of(string species)
        {
            return species != null && Kinds.TryGetValue(species, out Kind kind) ? kind.Gifts : Array.Empty<Gift>();
        }

        /// <summary>A species' own constellation; null for one with none yet.</summary>
        public static SkillTree TreeOf(string species) => species != null && Kinds.TryGetValue(species, out Kind kind) ? kind.Tree : null;

        /// <summary>The star of that id in any species' constellation; null for none.</summary>
        public static SkillNode Find(string id)
        {
            foreach (Kind kind in Kinds.Values)
            {
                SkillNode node = Array.Find(kind.Nodes, n => n.Id == id);
                if (node != null)
                {
                    return node;
                }
            }
            return null;
        }

        public static SkillTree FindTree(string treeId)
        {
            foreach (Kind kind in Kinds.Values)
            {
                if (kind.Tree.Id == treeId)
                {
                    return kind.Tree;
                }
            }
            return null;
        }

        public static IEnumerable<SkillNode> InTree(string treeId)
        {
            foreach (Kind kind in Kinds.Values)
            {
                if (kind.Tree.Id == treeId)
                {
                    return kind.Nodes;
                }
            }
            return Array.Empty<SkillNode>();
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
            foreach (Gift gift in Of(species))
            {
                if (gift.Skill == skill)
                {
                    return gift.Level <= level;
                }
            }
            return false;
        }

        // --- the lizard's thick scales ---

        /// <summary>Their armour rating as they come, beside a light vest's worth of worn armour, and what every level after adds. Mine; that a lizard's defence grows is the owner's.</summary>
        public const float ThickScalesRating = 25.0f, ThickScalesPerLevel = 0.5f;

        /// <summary>The armour somebody of that species has of their own at <paramref name="level"/>, against blows and bullets.</summary>
        public static float ArmourOf(string species, int level)
        {
            return Gives(species, level, ThickScales) ? ThickScalesRating + (level - Find(ThickScales).Level) * ThickScalesPerLevel : 0.0f;
        }
    }
}
