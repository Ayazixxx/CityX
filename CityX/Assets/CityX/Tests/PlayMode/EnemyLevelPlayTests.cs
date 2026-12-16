using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// What a level makes of a real enemy (docs/ENEMY_LEVELS.md): a body with stats gets a player's points for it and pays more XP, any enemy's
    /// blows land harder, and the Wraith and the Crimson Claw, with no stats, grow their health.
    /// </summary>
    public sealed class EnemyLevelPlayTests
    {
        private readonly System.Collections.Generic.List<GameObject> _made = new System.Collections.Generic.List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
            {
                if (made != null)
                {
                    Object.Destroy(made);
                }
            }
            _made.Clear();
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        [UnityTest]
        public IEnumerator ABodyWithStatsGetsAPlayersPointsForItsLevelAndItsKillPaysMore()
        {
            var vitals = Make("LevelledBody").AddComponent<PlayerVitals>();
            vitals.XpRewardOnDeath = 60;
            yield return null;
            float baseHealth = vitals.MaxHealth;

            EnemyLevel.Give(vitals.gameObject, 6);
            Assert.AreEqual(6, EnemyLevel.Of(vitals));
            Assert.AreEqual(EnemyLevels.HealthPoints(6), vitals.Stats[StatId.MaxHealth]);
            Assert.AreEqual(EnemyLevels.ArmourPoints(6), vitals.Stats[StatId.Armor]);
            Assert.Greater(vitals.MaxHealth, baseHealth + 1.0f, "its health did not grow");
            Assert.AreEqual(vitals.MaxHealth, vitals.Health, 0.01f, "it does not start at its full health");
            Assert.AreEqual(360, vitals.XpRewardOnDeath);

            EnemyLevel.Give(vitals.gameObject, 6);   // given again (a copy told twice): not strengthened twice
            Assert.AreEqual(EnemyLevels.HealthPoints(6), vitals.Stats[StatId.MaxHealth]);
            Assert.AreEqual(360, vitals.XpRewardOnDeath);
        }

        [UnityTest]
        public IEnumerator AnEnemysBlowLandsHarderAtItsLevelAndAPlayersDoesNot()
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _made.Add(target);
            var dummy = target.AddComponent<SparringDummy>();
            dummy.Reset();
            GameObject enemy = Make("LevelledStriker");
            EnemyLevel.Give(enemy, 11);
            GameObject player = Make("UnlevelledStriker");
            yield return null;

            float before = dummy.Health;
            DamageContext.Strike(dummy, 10.0f, Vector3.zero, 0.0f, DamageKind.Physical, 0.0f, null, enemy);
            Assert.AreEqual(10.0f * EnemyLevels.DamageTimes(11), before - dummy.Health, 0.01f, "the enemy's blow was not at its level");

            before = dummy.Health;
            DamageContext.Strike(dummy, 10.0f, Vector3.zero, 0.0f, DamageKind.Physical, 0.0f, null, player);
            Assert.AreEqual(10.0f, before - dummy.Health, 0.01f, "a blow from someone with no level was changed");

            // Its level is penetration too, so that a player's endless armour does not put it out of the fight.
            var vitals = Make("ArmouredPlayer").AddComponent<PlayerVitals>();
            vitals.Stats[StatId.MaxHealth] = 100;
            vitals.Stats[StatId.Armor] = 40;
            vitals.Revive();
            before = vitals.Health;
            DamageContext.Strike(vitals, 10.0f, Vector3.forward, 0.0f, DamageKind.Physical, 0.0f, null, enemy);
            Assert.AreEqual(10.0f * EnemyLevels.DamageTimes(11) * (1.0f - ArmourRules.Stopped(200.0f, EnemyLevels.Penetration(11))), before - vitals.Health, 0.01f);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator TheWraithAndTheCrimsonClawGrowTheirHealthWithTheirLevel()
        {
            var wraith = Spawn<Wraith>("Assets/CityX/Character/Wraith.prefab");
            var claw = Spawn<CrimsonClaw>("Assets/CityX/Character/CrimsonClaw.prefab");
            yield return null;

            EnemyLevel.Give(wraith.gameObject, 5);
            EnemyLevel.Give(claw.gameObject, 5);
            float times = EnemyLevels.BodyHealthTimes(5);
            Assert.AreEqual(Wraith.MaxHealth * times, ((IHealthBar)wraith).MaxHealth, 0.01f);
            Assert.AreEqual(Wraith.MaxHealth * times, wraith.Health, 0.01f, "the Wraith does not start at its full health");
            Assert.AreEqual(Wraith.XpForKill * 5, ((IXpReward)wraith).XpReward);
            Assert.AreEqual(CrimsonClaw.MaxHealth * times, ((IHealthBar)claw).MaxHealth, 0.01f);
            Assert.AreEqual(CrimsonClaw.MaxHealth * times, claw.Health, 0.01f, "the Claw does not start at its full health");
        }

        private T Spawn<T>(string path) where T : Component
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            GameObject made = Object.Instantiate(prefab, new Vector3(0.0f, -300.0f, 0.0f), Quaternion.identity);
            _made.Add(made);
            return made.GetComponent<T>();
        }
#endif
    }
}
