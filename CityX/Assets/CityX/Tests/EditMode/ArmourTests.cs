using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Gear armour (docs/ARMOUR.md; owner, 2026-11-06: "there should certainly be stronger armor than others", "make sure it isnt too op for
    /// pvp"): worn pieces add a rating by slot and tier, a full heavy set stops about 40%, penetration answers armour point for point with no
    /// cap on either (owner, 2026-12-15); the sledgehammer goes through a share of it.
    /// </summary>
    public sealed class ArmourTests
    {
        private GameObject _body;

        [TearDown]
        public void TearDown()
        {
            if (_body != null) Object.DestroyImmediate(_body);
        }

        [Test]
        public void AFullHeavySetStopsAboutFortyPercent()
        {
            float stopped = ArmourRules.Stopped(ArmourRatings.BestSetRating);
            Assert.That(stopped, Is.InRange(0.38f, 0.42f), $"the best set stops {stopped:P0}");
        }

        [Test]
        public void HeavierPiecesProtectMoreAndClothesNotAtAll()
        {
            Assert.Less(ArmourRatings.TierShare(ArmourTier.Light), ArmourRatings.TierShare(ArmourTier.Medium));
            Assert.Less(ArmourRatings.TierShare(ArmourTier.Medium), ArmourRatings.TierShare(ArmourTier.Heavy));
            Assert.AreEqual(ArmourTier.Heavy, ArmourRatings.TierOf(ItemRegistry.KnightHelmet));
            Assert.AreEqual(ArmourRatings.HelmetBest, ArmourRatings.RatingOf(ItemRegistry.KnightHelmet));
            foreach (string clothing in new[] { ItemRegistry.TShirt, ItemRegistry.BlackJeans, ItemRegistry.WhiteSneaker, ItemRegistry.FarmerHat })
            {
                Assert.AreEqual(0.0f, ArmourRatings.RatingOf(clothing), $"{clothing} is clothing, not armour");
            }
            Assert.AreEqual(0.0f, ArmourRatings.RatingOf(ItemRegistry.Sledgehammer), "a weapon is not worn armour");
            Assert.AreEqual(0.0f, ArmourRatings.RatingOf(""));
        }

        [Test]
        public void ArmourHasNoCapYetNeverStopsEverything()
        {
            Assert.AreEqual(0.5f, ArmourRules.Stopped(ArmourRules.HalfPoint), 1e-5f, "100 armour stops half");
            Assert.Greater(ArmourRules.Stopped(10000.0f), 0.98f, "armour is still capped");
            Assert.Less(ArmourRules.Stopped(1e6f), 1.0f, "armour stops everything");
        }

        [Test]
        public void PenetrationAnswersArmourSoThatEqualsStayEven()
        {
            Assert.AreEqual(100.0f / 300.0f, ArmourRules.Stopped(100.0f, 100.0f), 1e-5f);
            float before = 0.0f;
            foreach (float both in new[] { 50.0f, 500.0f, 5000.0f, 50000.0f })
            {
                float stopped = ArmourRules.Stopped(both, both);
                Assert.Greater(stopped, before);
                Assert.Less(stopped, 0.5f, "as much armour as penetration stops half or more");
                before = stopped;
            }
            Assert.Greater(ArmourRules.Stopped(100.0f, 10000.0f), 0.0f, "penetration goes through everything");
            Assert.AreEqual(ArmourRules.Stopped(100.0f), ArmourRules.Stopped(100.0f, float.NaN), 1e-5f, "a broken number is no penetration");
            Assert.AreEqual(ArmourRules.Stopped(100.0f), ArmourRules.Stopped(100.0f, -50.0f), 1e-5f);
        }

        [Test]
        public void TheHammerGoesThroughAShareOfArmourOnTopOfTheStat()
        {
            var hammer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Sledgehammer.prefab").GetComponent<SwordWeapon>();
            var sword = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/CombatSword.prefab").GetComponent<SwordWeapon>();
            Assert.IsTrue(ArmourRules.Crushes(hammer));
            Assert.IsFalse(ArmourRules.Crushes(sword), "a sword goes through no armour by itself");
            Assert.AreEqual(ArmourRules.Stopped(100.0f * (1.0f - ArmourRules.HammerPierce), 40.0f), ArmourRules.Stopped(100.0f, 40.0f, crushing: true), 1e-5f);
            Assert.Less(ArmourRules.BlockChance(100.0f, 0.0f, crushing: true), ArmourRules.BlockChance(100.0f), "a hammer is blocked as easily as a sword");
            ItemCard card = ItemCards.Describe(ItemRegistry.Sledgehammer, hammer.gameObject);
            Assert.Contains($"Ignores {Mathf.RoundToInt(ArmourRules.HammerPierce * 100.0f)}% of armour and block chance", card.Notes, "the hammer's card does not say it");
        }

        [Test]
        public void AWornHelmetStopsBlowsAndBulletsButNotSpells()
        {
            PlayerVitals vitals = Body(wearHelmet: true);
            float stops = ArmourRules.Stopped(ArmourRatings.HelmetBest);
            Assert.AreEqual(ArmourRatings.HelmetBest, vitals.GearArmour, 1e-4f);
            Assert.AreEqual(20.0f * (1.0f - stops), Hit(vitals, DamageKind.Physical), 1e-3f);
            Assert.AreEqual(20.0f * (1.0f - stops), Hit(vitals, DamageKind.Bullet), 1e-3f);
            Assert.AreEqual(20.0f, Hit(vitals, DamageKind.Magic), 1e-3f, "a helmet stops spells: that is magic resistance's job");
        }

        [Test]
        public void TheStatAndTheGearAreOneRatingAndAHammerGoesThroughMoreOfIt()
        {
            PlayerVitals vitals = Body(wearHelmet: true);
            vitals.Stats[StatId.Armor] = 20;   // 100 armour from the stat
            float rating = 100.0f + ArmourRatings.HelmetBest;
            Assert.AreEqual(20.0f * (1.0f - ArmourRules.Stopped(rating)), Hit(vitals, DamageKind.Physical), 1e-3f);
            using (DamageContext.WithWeight(true))
            {
                Assert.AreEqual(20.0f * (1.0f - ArmourRules.Stopped(rating, 0.0f, crushing: true)), Hit(vitals, DamageKind.Physical), 1e-3f, "a hammer's blow");
            }
            Assert.IsFalse(DamageContext.Crushing, "the scope leaked");
        }

        [Test]
        public void TheHelmetsCardSaysItsTierAndRating()
        {
            ItemCard helmet = ItemCards.Describe(ItemRegistry.KnightHelmet, null);
            Assert.AreEqual("Heavy Armour", helmet.Style);
            Assert.AreEqual(1, helmet.Rows.Count);
            Assert.AreEqual("Armour", helmet.Rows[0].Label);
            StringAssert.StartsWith(ArmourRatings.HelmetBest.ToString("0.#"), helmet.Rows[0].Text);
            Assert.AreEqual(0, ItemCards.Describe(ItemRegistry.TShirt, null).Rows.Count, "a T-shirt is no armour");
        }

        private PlayerVitals Body(bool wearHelmet)
        {
            _body = new GameObject("Body");
            var inventory = _body.AddComponent<Inventory>();
            inventory.ItemPrefabs = new[]
            {
                new Inventory.ItemPrefabEntry
                {
                    ItemId = ItemRegistry.KnightHelmet,
                    Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/KnightHelmet.prefab"),
                },
            };
            PlayerVitals vitals = _body.AddComponent<PlayerVitals>();
            vitals.Revive();
            if (wearHelmet)
            {
                Assert.IsTrue(inventory.EquipItemId(ItemRegistry.KnightHelmet, _body), "the helmet could not be put on");
            }
            return vitals;
        }

        private static float Hit(PlayerVitals vitals, DamageKind kind)
        {
            float before = vitals.Health;
            DamageContext.Strike(vitals, 20.0f, vitals.transform.position + Vector3.forward, 0.0f, kind, 0.0f);
            return before - vitals.Health;
        }
    }
}
