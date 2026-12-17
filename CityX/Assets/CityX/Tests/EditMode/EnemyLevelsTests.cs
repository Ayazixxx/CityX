using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Enemy levels (owner, 2026-12-07: "the level comes from where it is"; docs/ENEMY_LEVELS.md): a place's level from how far it is from the
    /// start, an enemy's roll in its place's band, what a level makes of an enemy, and when it shows a skull.
    /// </summary>
    public sealed class EnemyLevelsTests
    {
        private static PlanWorld _plan;

        private static PlanWorld Plan => _plan ??= new CityWorld(CitySeed.Default).Plan;

        [Test]
        public void APlaceIsLevelOneRoundTheStartAndRisesTheFurtherOutUpToTheSurfacesTop()
        {
            Assert.AreEqual(1, AreaLevels.ForDistance(0.0));
            Assert.AreEqual(1, AreaLevels.ForDistance(AreaLevels.StartMetres));
            Assert.AreEqual(1, AreaLevels.ForDistance(AreaLevels.StartMetres + AreaLevels.MetresPerLevel - 1.0));
            Assert.AreEqual(2, AreaLevels.ForDistance(AreaLevels.StartMetres + AreaLevels.MetresPerLevel));
            Assert.AreEqual(11, AreaLevels.ForDistance(AreaLevels.StartMetres + AreaLevels.MetresPerLevel * 10.0 + 5.0));
            Assert.AreEqual(AreaLevels.SurfaceTop, AreaLevels.ForDistance(1.0e6));
            for (double metres = 0.0; metres < 6000.0; metres += 37.0)
            {
                Assert.LessOrEqual(AreaLevels.ForDistance(metres), AreaLevels.ForDistance(metres + 37.0), "a place further out is lower");
            }
        }

        [Test]
        public void ThePlansStartIsLevelOneAndAPlaceTwoKilometresOutIsHigher()
        {
            Assert.IsTrue(Plan.TryFindSpawn(out double x, out double z));
            Assert.AreEqual(1, AreaLevels.At(Plan, x, z));
            Assert.AreEqual(AreaLevels.ForDistance(2000.0), AreaLevels.At(Plan, x + 2000.0, z));
            Assert.AreEqual(1, AreaLevels.At(null, x + 2000.0, z), "with no city, level 1");
        }

        [Test]
        public void AnEnemyIsItsPlacesLevelOrUpToTwoAboveAndEveryOneOfThoseComesUp()
        {
            var seen = new bool[AreaLevels.Spread + 1];
            for (int i = 0; i < 300; i++)
            {
                int level = AreaLevels.Roll(5, i / 300.0);
                Assert.That(level, Is.InRange(5, 5 + AreaLevels.Spread));
                seen[level - 5] = true;
            }
            CollectionAssert.DoesNotContain(seen, false, "a level in the band never comes up");
            Assert.AreEqual(1 + AreaLevels.Spread, AreaLevels.Roll(1, 1.0), "a roll of 1 is still in the band");
        }

        [Test]
        public void ALevelIsAPlayersPointsForItAndLevelOneIsTheEnemyAsItWas()
        {
            Assert.AreEqual(PlayerVitals.StatPointsPerLevel,
                EnemyLevels.HealthPointsPerLevel + EnemyLevels.ArmourPointsPerLevel + EnemyLevels.DamagePointsPerLevel);
            Assert.AreEqual(0, EnemyLevels.HealthPoints(1));
            Assert.AreEqual(0, EnemyLevels.ArmourPoints(1));
            Assert.AreEqual(1.0f, EnemyLevels.DamageTimes(1));
            Assert.AreEqual(1.0f, EnemyLevels.BodyHealthTimes(1));
            Assert.AreEqual(18, EnemyLevels.HealthPoints(10));
            Assert.AreEqual(9, EnemyLevels.ArmourPoints(10));
            Assert.AreEqual(1.0f + 9 * 2 * 0.02f, EnemyLevels.DamageTimes(10), 1e-5f);
            Assert.AreEqual(0.0f, EnemyLevels.Penetration(1));
            Assert.AreEqual(9.0f * EnemyLevels.PenetrationPerLevel, EnemyLevels.Penetration(10), 1e-5f);
            Assert.AreEqual(600, EnemyLevels.XpFor(60, 10), "a kill pays its XP times the level");
        }

        /// <summary>The server lets no more through than the dearest kill there is, at the highest level the world gives: an enemy that paid more would not be paid, or saved.</summary>
        [Test]
        public void NoEnemyPaysMoreThanTheDearestKillTheServerLetsThrough()
        {
            var pays = new Dictionary<string, int> { ["the wraith"] = Wraith.XpForKill, ["a civilian"] = Civilian.XpRewardAmount };
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/CityX/Character" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab.TryGetComponent(out SwordsmanBrain swordsman)) pays[path] = swordsman.XpReward;
                if (prefab.TryGetComponent(out ShootaBrain shoota)) pays[path] = shoota.XpReward;
                if (prefab.TryGetComponent(out SquirrelBoyBrain squirrel)) pays[path] = squirrel.XpReward;
            }
            Assert.Greater(pays.Count, 10, "setup: the enemies' prefabs were not found");
            foreach (KeyValuePair<string, int> enemy in pays)
            {
                Assert.LessOrEqual(enemy.Value, EnemyLevels.DearestXp, enemy.Key);
            }
            Assert.AreEqual(GiantRules.XpReward, EnemyLevels.DearestXp, "the giant is the dearest");
            Assert.AreEqual(AreaLevels.SurfaceTop + AreaLevels.Spread, EnemyLevels.HighestInTheWorld);
            Assert.GreaterOrEqual(EnemyNetwork.MaxKillXp, EnemyLevels.XpFor(GiantRules.XpReward, EnemyLevels.HighestInTheWorld));
        }

        [Test]
        public void AnEnemyTenOrMoreLevelsAboveYouShowsASkull()
        {
            Assert.IsFalse(EnemyLevels.ShowsSkull(14, 5));
            Assert.IsTrue(EnemyLevels.ShowsSkull(15, 5));
            Assert.IsTrue(EnemyLevels.ShowsSkull(40, 5));
            Assert.IsFalse(EnemyLevels.ShowsSkull(3, 20));
            Assert.AreEqual(1, EnemyLevels.Sane(-4));
            Assert.AreEqual(EnemyLevels.Highest, EnemyLevels.Sane(int.MaxValue));
        }
    }
}
