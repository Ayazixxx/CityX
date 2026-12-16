using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>What each species is good and bad at (docs/SPECIES.md), as rules; on the body itself: RobotPlayTests, EaterPlayTests.</summary>
    public sealed class SpeciesTraitsTests
    {
        [Test]
        public void OnlyTheRobotIsPoisonAndFireProofAndWeakToWaterAndElectricity()
        {
            foreach (Species.Entry species in Species.All)
            {
                bool robot = species.Key == Species.Robot;
                Assert.AreEqual(!robot, SpeciesTraits.CanBePoisoned(species.Key), species.Key);
                Assert.AreEqual(!robot, SpeciesTraits.CatchesFire(species.Key), species.Key);
                Assert.AreEqual(1.0f, SpeciesTraits.DamageTimes(species.Key, BlowElement.None), species.Key);
                Assert.AreEqual(robot ? SpeciesTraits.RobotElementTimes : 1.0f, SpeciesTraits.DamageTimes(species.Key, BlowElement.Water), species.Key);
                Assert.AreEqual(robot ? SpeciesTraits.RobotElementTimes : 1.0f, SpeciesTraits.DamageTimes(species.Key, BlowElement.Electricity), species.Key);
            }
        }

        [Test]
        public void EachIsHealedByItsOwnFoodAndTheTwoWithOneOfTheirOwnAreToldSo()
        {
            foreach (Species.Entry species in Species.All)
            {
                bool robot = species.Key == Species.Robot, plastivore = species.Key == Species.Plastivore;
                Assert.AreEqual(robot, SpeciesTraits.IsHealedBy(species.Key, Nourishment.Oil), species.Key);
                Assert.AreEqual(plastivore, SpeciesTraits.IsHealedBy(species.Key, Nourishment.Plastic), species.Key);
                Assert.AreEqual(!robot && !plastivore, SpeciesTraits.IsHealedBy(species.Key, Nourishment.Food), species.Key);
                Assert.AreEqual(robot || plastivore, SpeciesTraits.WhatHeals(species.Key).Length > 0, species.Key);
                Assert.AreEqual(plastivore ? SpeciesTraits.PlastivoreHealthTimes : 1.0f, SpeciesTraits.HealthTimes(species.Key), species.Key);
                Assert.AreEqual(plastivore ? SpeciesTraits.PlastivorePlasticTimes : 1.0f, SpeciesTraits.PlasticWeaponTimes(species.Key), species.Key);
            }
        }

        [Test]
        public void WhatTheCreatorSaysOfThemIsTheirNumbers()
        {
            string said = string.Join("\n", SpeciesTraits.Lines(Species.Robot));
            StringAssert.Contains(Mathf.RoundToInt((SpeciesTraits.RobotElementTimes - 1.0f) * 100.0f) + "% more", said);
            said = string.Join("\n", SpeciesTraits.Lines(Species.Plastivore));
            StringAssert.Contains(Mathf.RoundToInt((1.0f - SpeciesTraits.PlastivoreHealthTimes) * 100.0f) + "% less health", said);
            StringAssert.Contains("double", said);
            Assert.AreEqual(2.0f, SpeciesTraits.PlastivorePlasticTimes);
        }

        [Test]
        public void AForwardedBlowCarriesWhatItIsMadeOfBesideItsChill()
        {
            foreach (BlowElement element in new[] { BlowElement.None, BlowElement.Water, BlowElement.Electricity })
            {
                int flags = NetworkedDamage.Flags(true, true, true, 1.0f, true, true, true, element);
                Assert.AreEqual(element, NetworkedDamage.ElementOf(flags));
                Assert.AreEqual(1.0f, NetworkedDamage.ChillOf(flags), 1e-5f, "the chill was disturbed");
            }
            Assert.AreEqual(BlowElement.None, NetworkedDamage.ElementOf(-1), "a number nobody knows");
        }

        [Test]
        public void TheOilCanIsADrinkThatHealsAsTheSodaDoesAndIsNotThrown()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Cans/oil_can.prefab");
            Assert.IsNotNull(prefab, "no oil_can.prefab -- rebuild the scene");
            var can = prefab.GetComponent<OilCan>();
            Assert.AreEqual(Nourishment.Oil, can.Nourishes);
            Assert.AreEqual(PhizzCan.Heal, can.HealAmount);
            Assert.IsFalse(can.CanThrow);
            Assert.IsTrue(can.TabHinge != null && can.Hole != null && can.EmptyPrefab != null && can.OpenSound != null, "the can is not all there");
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.OilCan, out ItemDefinition item));
            Assert.AreEqual(ItemRegistry.DrinkCategory, item.Category);
            ItemCard card = ItemCards.Describe(ItemRegistry.OilCan, prefab);
            Assert.AreEqual("Drink", card.Kind);
            Assert.IsTrue(card.Notes.Exists(n => n.Contains("robot")), "its card does not say who it is for");
        }
    }
}
