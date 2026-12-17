using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Finding a stat on the Stats page (owner, 2026-12-16: "categorized and easily searchable"; StatSearch), and Accuracy and Recoil Control, which are one
    /// stat since: what an older save has in them comes across.
    /// </summary>
    public sealed class StatSearchTests
    {
        private static StatId[] Found(StatGroup? group, string typed) =>
            StatCatalog.All.Where(stat => StatSearch.Shows(stat, group, typed)).Select(stat => stat.Id).ToArray();

        [Test]
        public void NothingTypedShowsEveryStatAndAKindShowsItsOwn()
        {
            Assert.AreEqual(StatCatalog.Count, Found(null, "").Length);
            CollectionAssert.AreEqual(new[] { StatId.ArmorPenetration, StatId.FirearmDamage, StatId.FireRate, StatId.ReloadSpeed, StatId.Accuracy }, Found(StatGroup.Guns, null));
            foreach (StatGroup attack in new[] { StatGroup.Melee, StatGroup.Guns, StatGroup.Magic })
            {
                CollectionAssert.Contains(Found(attack, ""), StatId.ArmorPenetration, "it goes with every attack");
            }
            foreach (StatDefinition stat in StatCatalog.All)
            {
                Assert.IsTrue(stat.IsOf(stat.Group), stat.Name);
            }
        }

        [TestCase("gun", StatId.FirearmDamage, StatId.FireRate, StatId.ReloadSpeed, StatId.Accuracy, StatId.ArmorPenetration)]
        [TestCase("recoil", StatId.Accuracy)]
        [TestCase("SWORD", StatId.MeleeDamage)]
        [TestCase("hp", StatId.MaxHealth, StatId.HealthRegen)]
        [TestCase("mana reg", StatId.ManaRegen)]
        [TestCase("  speed   spells ", StatId.CastSpeed)]
        [TestCase("banana")]
        public void TypedItIsFoundByWhatItIsCalledAndWhatItDoes(string typed, params StatId[] found)
        {
            CollectionAssert.AreEquivalent(found, Found(null, typed));
        }

        [Test]
        public void AnOldSavesRecoilControlGoesIntoAccuracyAndWhatIsTooManyComesBack()
        {
            var body = new GameObject("Body");
            try
            {
                PlayerVitals vitals = body.AddComponent<PlayerVitals>();
                var save = new CharacterSave { Stats = { new StatEntry("accuracy", 10), new StatEntry("recoil-control", 15), new StatEntry("armor", 3) } };
                CharacterStats.Load(vitals, save);
                Assert.AreEqual(25, vitals.Stats[StatId.Accuracy]);
                Assert.AreEqual(3, vitals.Stats[StatId.Armor]);
                Assert.AreEqual(0, vitals.StatPoints);

                save.Stats = new System.Collections.Generic.List<StatEntry> { new StatEntry("accuracy", 34), new StatEntry("recoil-control", 50) };
                CharacterStats.Load(vitals, save);
                int whole = StatCatalog.Get(StatId.Accuracy).EndsAt;
                Assert.AreEqual(whole, vitals.Stats[StatId.Accuracy]);
                Assert.AreEqual(84 - whole, vitals.StatPoints, "points were lost");
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }
    }
}
