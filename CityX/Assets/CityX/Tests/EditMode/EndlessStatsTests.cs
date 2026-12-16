using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// ENDLESS STATS (owner, 2026-12-15: "uncap anything that isnt unbeatable this game is an infinite grind and i want the grind to be worth it, it
    /// should feel op but someone who also put the same amount of hours in should be a reasonable opponent"; docs/STATS.md): every point does
    /// something however many there are, and a fight between equals ends in about the same time at any level.
    /// </summary>
    public sealed class EndlessStatsTests
    {
        private GameObject _me, _them;

        [TearDown]
        public void TearDown()
        {
            if (_me != null) Object.DestroyImmediate(_me);
            if (_them != null) Object.DestroyImmediate(_them);
        }

        private static PlayerVitals Body(out GameObject holder)
        {
            holder = new GameObject("Body");
            PlayerVitals vitals = holder.AddComponent<PlayerVitals>();
            vitals.Revive();
            return vitals;
        }

        [Test]
        public void EveryPointDoesSomethingUntilTheStatIsWhole()
        {
            foreach (StatDefinition stat in StatCatalog.All)
            {
                for (int points = 0; points < Mathf.Min(stat.EndsAt, 600); points++)
                {
                    bool more = stat.Effect(points + 1) > stat.Effect(points) || stat.Past(points + 1) > stat.Past(points);
                    Assert.IsTrue(more, $"point {points + 1} in {stat.Name} does nothing");
                }
                if (stat.EndsAt < int.MaxValue && stat.InGame)
                {
                    Assert.AreEqual(1.0f, stat.Effect(stat.EndsAt), 1e-5f, $"{stat.Name} stops taking points before it is a whole 100%");
                }
            }
        }

        [Test]
        public void SpeedPastItsMostTurnsIntoTheDamageItGoesWith()
        {
            PlayerVitals vitals = Body(out _me);
            vitals.Stats[StatId.MeleeSpeed] = 50;      // 40 fill it
            vitals.Stats[StatId.MeleeDamage] = 5;
            vitals.Stats[StatId.FireRate] = 45;
            vitals.Stats[StatId.CastSpeed] = 42;
            vitals.Stats[StatId.CooldownReduction] = 153;   // 150 fill it
            Assert.AreEqual(0.6f, vitals.Stats.Effect(StatId.MeleeSpeed), 1e-5f);
            Assert.AreEqual(15, vitals.MeleePower);
            Assert.AreEqual(5, vitals.FirearmPower);
            Assert.AreEqual(5.0f, vitals.SpellPower, 1e-5f, "2 from Cast Speed, 3 from Cooldown Reduction");
            Assert.AreEqual(0.25f, PlayerVitals.CooldownFactorOf(vitals), 1e-5f, "a cooldown is never less than a quarter");
            Assert.AreEqual(5, vitals.Strength, "the points handed on are not saved as the stat's own");
            Assert.AreEqual("+60% melee speed, +20% melee damage", StatCatalog.Get(StatId.MeleeSpeed).Describe(50));
        }

        [Test]
        public void AStatThatIsWholeTakesNoMorePoints()
        {
            PlayerVitals vitals = Body(out _me);
            vitals.StatPoints = 200;
            Assert.AreEqual(50, vitals.SpendStatPoints(StatId.RecoilControl, 60));
            Assert.AreEqual(0, vitals.SpendStatPoints(StatId.RecoilControl, 1));
            Assert.AreEqual(150, vitals.StatPoints, "points were lost in a stat that could not use them");
            Assert.AreEqual(100, vitals.SpendStatPoints(StatId.BlockChance, 100));
        }

        /// <summary>Owner, 2026-12-15: "why couldnt we make block chance go to 99? there would still be ways to counter".</summary>
        [Test]
        public void BlockChanceStartsAtTenPercentAndClimbsToNinetyNineWithoutReachingIt()
        {
            StatDefinition block = StatCatalog.Get(StatId.BlockChance);
            Assert.AreEqual("10% block chance", block.Describe(0));
            float before = 0.0f;
            foreach (int points in new[] { 0, 10, 50, 200, 2000, 20000 })
            {
                float chance = ArmourRules.BlockChance(block.Effect(points));
                Assert.Greater(chance, before);
                Assert.Less(chance, ArmourRules.MostBlockChance);
                before = chance;
            }
            Assert.Greater(before, 0.98f);
            Assert.Less(ArmourRules.BlockChance(1000.0f, 1000.0f), 0.5f, "penetration does not answer block chance");
        }

        /// <summary>Seconds for <paramref name="striker"/> to bring <paramref name="target"/> down with bare fists, one who never blocks.</summary>
        private static float SecondsToWin(PlayerVitals striker, PlayerVitals target)
        {
            float blow = CombatTuning.DamageFor(CombatTuning.PunchDamage, striker.MeleePower)
                * (1.0f - target.ResistanceTo(DamageKind.Physical, striker.Stats.Effect(StatId.ArmorPenetration)));
            return target.MaxHealth / (blow * 1.4f * PlayerVitals.SpeedOf(striker, StatId.MeleeSpeed));
        }

        private static void Spread(PlayerVitals vitals, int level)
        {
            int each = PlayerVitals.StatPointsPerLevel * (level - 1) / 6;
            foreach (StatId id in new[] { StatId.MaxHealth, StatId.MeleeDamage, StatId.MeleeSpeed, StatId.ArmorPenetration, StatId.Armor, StatId.BlockChance })
            {
                vitals.Stats[id] = each;
            }
        }

        [Test]
        public void AFightBetweenEqualsLastsAboutAsLongAtAnyLevel()
        {
            PlayerVitals me = Body(out _me), them = Body(out _them);
            float first = SecondsToWin(me, them);
            foreach (int level in new[] { 10, 50, 100, 1000, 10000, 100000 })
            {
                Spread(me, level);
                Spread(them, level);
                float seconds = SecondsToWin(me, them);
                TestContext.WriteLine($"level {level}: {seconds:0.0} s (level 1: {first:0.0} s)");
                Assert.That(seconds, Is.InRange(first, first * 4.0f), $"two players of level {level}");
            }
        }

        [Test]
        public void TwiceTheLevelWinsClearlyButNotInABlow()
        {
            PlayerVitals me = Body(out _me), them = Body(out _them);
            foreach (int level in new[] { 10, 100, 1000 })
            {
                Spread(me, level * 2);
                Spread(them, level);
                float mine = SecondsToWin(me, them), theirs = SecondsToWin(them, me);
                Assert.Greater(theirs, mine * 1.5f, $"level {level * 2} against {level}: the hours are not worth it");
                Assert.Greater(mine, 4.0f, $"level {level * 2} against {level}: over in a blow or two");
            }
        }

        [Test]
        public void ADrinkDoesAsMuchGoodToAStrongerBody()
        {
            PlayerVitals vitals = Body(out _me);
            vitals.AddHealShareOverTime(40.0f, 4.0f);
            Assert.AreEqual(40.0f, vitals.HealingToCome, 0.01f, "on a body with the health everyone starts with it heals what it says");
            vitals.Stats[StatId.MaxHealth] = 20;   // three times the health
            vitals.Revive();
            float before = vitals.HealingToCome;
            vitals.AddHealShareOverTime(40.0f, 4.0f);
            Assert.AreEqual(120.0f, vitals.HealingToCome - before, 0.01f);
        }

        [Test]
        public void AStrongerPlayerMaySendABiggerHitAndAForgedOneIsStillCutDown()
        {
            Assert.AreEqual(1.0f, HitLimits.Times(0));
            Assert.AreEqual(11.0f, HitLimits.Times(500), 1e-4f, "500 points in the one damage stat: eleven times the damage");
            Assert.AreEqual(100.0f, HitLimits.Held(100.0f, NetworkedDamage.MaxHitDamage, null));
            Assert.AreEqual(NetworkedDamage.MaxHitDamage, HitLimits.Held(5000.0f, NetworkedDamage.MaxHitDamage, null), "a hit nobody stands behind");
        }
    }
}
