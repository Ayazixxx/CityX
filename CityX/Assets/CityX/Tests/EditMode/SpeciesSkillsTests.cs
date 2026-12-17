using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// What a species learns by itself (docs/SPECIES.md "By level"; owner, 2026-12-16: "lizards start with climbing"): there without a point, beside
    /// what was learnt, never saved and never given back by a reset.
    /// </summary>
    public sealed class SpeciesSkillsTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) Object.DestroyImmediate(go);
            _made.Clear();
        }

        private static CharacterSave New(string species)
        {
            CharacterSave save = CharacterSave.Create("Somebody", Color.white);
            save.Species = species;
            return save;
        }

        private PlayerSkills Loaded(CharacterSave save)
        {
            var go = new GameObject(save.Species);
            _made.Add(go);
            go.AddComponent<PlayerVitals>().SkillPoints = save.SkillPoints;
            PlayerSkills skills = PlayerSkills.On(go);
            skills.Load(save);
            return skills;
        }

        [Test]
        public void EverythingGivenIsASkillOfTheGameAndComesInOrder()
        {
            foreach (Species.Entry species in Species.All)
            {
                int level = 1;
                foreach (SpeciesSkills.Gift gift in SpeciesSkills.Of(species.Key))
                {
                    Assert.IsNotNull(SkillCatalog.Find(gift.Skill), $"{species.Key}: {gift.Skill}");
                    Assert.GreaterOrEqual(gift.Level, level, $"{species.Key}: {gift.Skill} is out of order");
                    level = gift.Level;
                    Assert.IsTrue(SpeciesSkills.Gives(species.Key, gift.Level, gift.Skill));
                    Assert.IsFalse(SpeciesSkills.Gives(species.Key, gift.Level - 1, gift.Skill), $"{gift.Skill} a level early");
                }
            }
        }

        [Test]
        public void ANewLizardClimbsWithItsPointUnspentAndNobodyElseDoes()
        {
            foreach (Species.Entry species in Species.All)
            {
                PlayerSkills skills = Loaded(New(species.Key));
                Assert.AreEqual(species.Key == Species.Lizard, skills.Knows(SkillCatalog.Climb), species.Key);
                Assert.AreEqual(CharacterSave.StartingSkillPoints, skills.Points, $"{species.Key}: it was paid for");
            }
        }

        [Test]
        public void ItIsNeitherSavedNorPaidBackAndComesBackWithTheCharacter()
        {
            CharacterSave save = New(Species.Lizard);
            PlayerSkills skills = Loaded(save);
            Assert.AreEqual(SkillBook.Refusal.AlreadyLearnt, skills.WhyNot(SkillCatalog.Climb));
            Assert.AreEqual(0, skills.ResetAll(), "a reset paid for it");
            Assert.IsTrue(skills.Knows(SkillCatalog.Climb), "a reset took it away");
            skills.Save(save);
            CollectionAssert.DoesNotContain(save.LearnedSkills, SkillCatalog.Climb);
            Assert.IsTrue(Loaded(save).Knows(SkillCatalog.Climb));
        }

        /// <summary>Wall Stick sits above Climb in the tree: a lizard can learn it at once, and the server takes such a save.</summary>
        [Test]
        public void WhatStandsOnItCanBeLearntAtOnceAndTheServerTakesIt()
        {
            CharacterSave stored = New(Species.Lizard);
            PlayerSkills skills = Loaded(stored);
            skills.Save(stored);
            Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.WallStick));
            CharacterSave reported = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(stored));
            skills.Save(reported);
            reported.SkillPoints = skills.Points;
            Assert.IsNull(new ProgressRules().Refusal(stored, reported, 10.0));

            CharacterSave human = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(stored));
            human.Species = Species.Human;
            Assert.IsNotNull(new ProgressRules().Refusal(human, reported, 10.0), "a human learnt it without learning to climb");
        }

        [Test]
        public void OneThatHadPaidForItHasThePointBackOnceAndTheServerTakesThat()
        {
            CharacterSave save = New(Species.Lizard);
            save.SkillPoints = 0;
            save.LearnedSkills.Add(SkillCatalog.Climb);
            int budget = ProgressRules.SkillBudget(save);
            PlayerSkills skills = Loaded(save);
            Assert.AreEqual(SkillCatalog.LearnCost, skills.Points);
            skills.Save(save);
            save.SkillPoints = skills.Points;
            Assert.AreEqual(budget, ProgressRules.SkillBudget(save), "the server would take it for points out of nowhere");
            Assert.AreEqual(SkillCatalog.LearnCost, Loaded(save).Points, "it was paid back twice");
        }
    }
}
