using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A species' own skills that come with the level (docs/SPECIES.md "By level"; owner, 2026-12-16: "instead of it being a point you spend, every
    /// 10 levels or whatever, it just unlocks"): while it plays, without a point, and said; and their stars, which only somebody of that species sees.
    /// </summary>
    public sealed class SpeciesUnlockTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<string> _said = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _said.Clear();
            Homes.Said += _said.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Homes.Said -= _said.Add;
            foreach (GameObject go in _made) Object.DestroyImmediate(go);
            _made.Clear();
        }

        private PlayerSkills Somebody(string species, int level = 1, params string[] toldOf)
        {
            var go = new GameObject(species);
            _made.Add(go);
            PlayerVitals vitals = go.AddComponent<PlayerVitals>();
            vitals.Level = level;
            vitals.BecameSpecies(species);
            PlayerSkills skills = PlayerSkills.On(go);
            skills.Bind();
            CharacterSave save = CharacterSave.Create("Somebody", Color.white);
            (save.Species, save.Level, save.SpeciesSkillsToldOf) = (species, level, toldOf.ToList());
            skills.Load(save);
            return skills;
        }

        private static IEnumerable<SkillNode> OwnStars => Species.All.Select(s => SpeciesSkills.TreeOf(s.Key)).Where(t => t != null).SelectMany(t => SkillCatalog.InTree(t.Id));

        [Test]
        public void EveryStarOfASpeciesComesByItselfATimeApartAndIsNoneOfTheTrees()
        {
            foreach (SkillNode star in OwnStars)
            {
                Assert.AreEqual(0, star.Level % SpeciesSkills.EveryLevels, star.Id);
                Assert.Greater(star.Level, 0, star.Id);
                Assert.IsFalse(SkillCatalog.Nodes.Any(n => n.Id == star.Id), $"{star.Id} is one of the trees' too");
                Assert.AreSame(star, SkillCatalog.Find(star.Id));
                Assert.IsNotNull(SkillCatalog.FindTree(star.TreeId), star.Id);
                Assert.AreEqual(SkillBook.Refusal.ComesByLevel, new SkillBook().WhyNot(star.Id, 99), $"{star.Id} could be bought");
            }
        }

        [Test]
        public void ItComesWithTheLevelWhilePlayingWithoutAPointAndIsSaid()
        {
            PlayerSkills lizard = Somebody(Species.Lizard);
            PlayerVitals vitals = lizard.GetComponent<PlayerVitals>();
            vitals.SetLevel(9);
            Assert.IsFalse(lizard.Knows(SpeciesSkills.ThickScales), "a level early");
            Assert.IsEmpty(_said);
            int points = vitals.SkillPoints;
            vitals.AddXp(vitals.ExperienceToNextLevel);
            Assert.IsTrue(lizard.Knows(SpeciesSkills.ThickScales));
            Assert.GreaterOrEqual(vitals.SkillPoints, points, "it cost a point");
            Assert.AreEqual(1, _said.Count, "said once");
            StringAssert.Contains("Thick Scales", _said[0]);

            vitals.SetLevel(30);
            Assert.AreEqual(1, _said.Count(s => s.Contains("Thick Scales")), "said again, though it had it");
            vitals.SetLevel(5);
            Assert.IsFalse(lizard.Knows(SpeciesSkills.ThickScales), "the console took the level back, and it stayed");
            Assert.IsTrue(lizard.Knows(SkillCatalog.Climb), "what it is born with went too");
        }

        [Test]
        public void ItIsThereWhenTheCharacterIsLoadedAndNeverSaved()
        {
            PlayerSkills lizard = Somebody(Species.Lizard, 12, SpeciesSkills.ThickScales);
            Assert.IsTrue(lizard.Knows(SpeciesSkills.ThickScales));
            Assert.IsEmpty(_said, "nothing is new to somebody who had it");
            CharacterSave save = CharacterSave.Create("Somebody", Color.white);
            lizard.Save(save);
            CollectionAssert.DoesNotContain(save.LearnedSkills, SpeciesSkills.ThickScales);
            lizard.ResetAll();
            Assert.IsTrue(lizard.Knows(SpeciesSkills.ThickScales), "a reset took it away");
        }

        /// <summary>A character past the level before there was such a skill had it and was never told, nor was it on any key.</summary>
        [Test]
        public void SomebodyPastTheLevelIsToldOnceAndHasItOnAKey()
        {
            PlayerSkills lizard = Somebody(Species.Lizard, 25);
            Assert.AreEqual(1, _said.Count(s => s.Contains("Camouflage")), "not told");
            int slot = lizard.Bar.SlotOf(SpeciesSkills.Camouflage);
            Assert.GreaterOrEqual(slot, 0, "it is on no key");

            CharacterSave save = CharacterSave.Create("Somebody", Color.white);
            (save.Species, save.Level) = (Species.Lizard, 25);
            lizard.ClearSlot(slot);
            lizard.Save(save);
            _said.Clear();
            lizard.Load(save);
            Assert.IsEmpty(_said, "told again every time it is played");
            Assert.Less(lizard.Bar.SlotOf(SpeciesSkills.Camouflage), 0, "taken off the bar, it was put back");
        }

        [Test]
        public void OnlyALizardsScalesThickenAndTheyStopBlowsAndBulletsButNoSpell()
        {
            foreach (Species.Entry species in Species.All)
            {
                Assert.AreEqual(species.Key == Species.Lizard, SpeciesSkills.ArmourOf(species.Key, 10) > 0.0f, species.Key);
            }
            Assert.AreEqual(0.0f, SpeciesSkills.ArmourOf(Species.Lizard, 9));
            Assert.AreEqual(SpeciesSkills.ThickScalesRating, SpeciesSkills.ArmourOf(Species.Lizard, 10), 1e-4f);
            Assert.Greater(SpeciesSkills.ArmourOf(Species.Lizard, 40), SpeciesSkills.ArmourOf(Species.Lizard, 10), "they never grow");

            PlayerVitals lizard = Somebody(Species.Lizard, level: 10).GetComponent<PlayerVitals>();
            PlayerVitals human = Somebody(Species.Human, level: 10).GetComponent<PlayerVitals>();
            Assert.Greater(lizard.ResistanceTo(DamageKind.Physical, 0.0f), human.ResistanceTo(DamageKind.Physical, 0.0f));
            Assert.Greater(lizard.ResistanceTo(DamageKind.Bullet, 0.0f), human.ResistanceTo(DamageKind.Bullet, 0.0f));
            Assert.AreEqual(human.ResistanceTo(DamageKind.Magic, 0.0f), lizard.ResistanceTo(DamageKind.Magic, 0.0f), 1e-5f);
        }

        [Test]
        public void ASpeciesHasItsConstellationBeforeTheTreesAndNobodyElseSeesIt()
        {
            Assert.AreSame(SkillCatalog.Trees, SkillCatalog.TreesFor(Species.Human));
            Assert.AreSame(SkillCatalog.Trees, SkillCatalog.TreesFor(null));
            foreach (Species.Entry species in Species.All.Where(s => SpeciesSkills.TreeOf(s.Key) != null))
            {
                IReadOnlyList<SkillTree> trees = SkillCatalog.TreesFor(species.Key);
                Assert.AreEqual(SkillCatalog.Trees.Count + 1, trees.Count, species.Key);
                Assert.AreSame(SpeciesSkills.TreeOf(species.Key), trees[0]);
                var layout = new SkillMapLayout(trees);
                foreach (SkillNode star in SkillCatalog.InTree(trees[0].Id))
                {
                    Assert.Less(Mathf.Abs(layout.StarPosition(star).x - layout.TreeCentre(trees[0].Id)), trees[0].Width * 0.5f, star.Id);
                }
            }
        }

        /// <summary>A drink put on the bar was gone when the character was loaded again, and after a reset: only skills were looked for.</summary>
        [Test]
        public void ADrinkOnTheBarStaysThroughALoadAndAReset()
        {
            PlayerSkills skills = Somebody(Species.Human);
            string drink = CityX.Items.ItemRegistry.Ids.First(Hotbar.IsBarItem);
            Assert.IsTrue(skills.PutOnBar(4, drink));
            skills.ResetAll();
            Assert.AreEqual(drink, skills.Bar[4], "the reset took it");
            CharacterSave save = CharacterSave.Create("Somebody", Color.white);
            skills.Save(save);
            skills.Load(save);
            Assert.AreEqual(drink, skills.Bar[4], "the load took it");
        }
    }
}
