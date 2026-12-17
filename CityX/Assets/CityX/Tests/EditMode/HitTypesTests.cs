using System.Text.RegularExpressions;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The labels on the weapons' cards (docs/GAME_DESIGN.md "Every weapon's types"; owner, 2026-12-16, of Slash, Blunt, Pierce, Ballistic, Explosive
    /// and Energy: "ok ballistic works, lets go with those labels for now").
    /// </summary>
    public sealed class HitTypesTests
    {
        private static readonly string[] Labels =
        {
            "Slash", "Blunt", "Pierce", "Ballistic", "Explosive", "Energy",
            "Fire", "Ice", "Water", "Poison", "Arcane", "Magic",   // magic goes by its element
        };

        [Test]
        public void EveryWeaponsHitsGoByTheOwnersLabels()
        {
            int weapons = 0;
            foreach (string item in ItemRegistry.Ids)
            {
                if (!HitTypes.TryGet(item, out string line) || item == ItemRegistry.HealingStaff)
                {
                    continue;
                }
                weapons++;
                // The words that name a move come before its colon; what is left once they and the plain words are out is labels.
                string said = Regex.Replace(line, @"\([^:()]*:|Its Phantom's claws:|[(),]|\band\b|\bhalf each\b", " ");
                foreach (string word in said.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    CollectionAssert.Contains(Labels, word, $"{item}: \"{line}\"");
                }
            }
            Assert.Greater(weapons, 30);
        }

        [TestCase(ItemRegistry.AK47, "Ballistic")]
        [TestCase(ItemRegistry.LaserRifle, "Energy")]
        [TestCase(ItemRegistry.Bow, "Pierce")]
        [TestCase(ItemRegistry.Crossbow, "Pierce")]
        [TestCase(ItemRegistry.Grenade, "Explosive")]
        public void GunsAreBallisticLasersEnergyAndArrowsPierce(string item, string label)
        {
            Assert.IsTrue(HitTypes.TryGet(item, out string line));
            Assert.AreEqual(label, line);
        }
    }
}
