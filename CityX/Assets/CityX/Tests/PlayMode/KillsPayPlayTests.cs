using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A kill pays whoever struck it, whatever it was struck with. Each weapon used to pay for itself, and most spells had never been told
    /// to: a kill by a speck, a boomerang, a sword wave or acid rain paid nothing.
    /// </summary>
    public sealed class KillsPayPlayTests
    {
        private const int Reward = 37;

        private readonly List<GameObject> _made = new List<GameObject>();

        private sealed class Mortal : MonoBehaviour, IDamageable, IXpReward
        {
            public bool IsAlive { get; private set; } = true;

            public int XpReward => Reward;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                if (!IsAlive)
                {
                    return HitResponse.Ignored;
                }
                IsAlive = false;
                return HitResponse.Landed;
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
        }

        private PlayerVitals Killer()
        {
#if UNITY_EDITOR
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _made.Add(ground);
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            body.GetComponent<PlayerInputReader>().enabled = false;
            _made.Add(body);
            return body.GetComponent<PlayerVitals>();
#else
            return null;
#endif
        }

        private Mortal MortalAt(Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = at;
            _made.Add(go);
            return go.AddComponent<Mortal>();
        }

        [UnityTest]
        public IEnumerator AKillPaysWhoeverStruckItOnceAndNoMoreForTheCorpse()
        {
            PlayerVitals killer = Killer();
            Mortal mortal = MortalAt(new Vector3(5.0f, 1.0f, 0.0f));
            yield return null;
            int before = killer.Experience;
            DamageContext.Strike(mortal, 10.0f, Vector3.zero, 0.0f, DamageKind.Magic, 0.0f, null, killer.gameObject);
            Assert.AreEqual(before + Reward, killer.Experience, "a kill paid nothing to whoever struck it");
            DamageContext.Strike(mortal, 10.0f, Vector3.zero, 0.0f, DamageKind.Magic, 0.0f, null, killer.gameObject);
            Assert.AreEqual(before + Reward, killer.Experience, "a blow on the corpse was paid for again");
        }

        [UnityTest]
        public IEnumerator ASpeckFromAWandPaysItsCaster()
        {
            PlayerVitals caster = Killer();
            Vector3 from = new Vector3(0.0f, 1.5f, 4.0f);
            Mortal mortal = MortalAt(from + Vector3.forward * 3.0f);
            yield return null;
            Physics.SyncTransforms();
            int before = caster.Experience;
            MagicSpeck.Spawn(from, Vector3.forward * 20.0f, 0.3f, 10.0f, 0.0f, caster.gameObject, new Collider[0]);
            for (int i = 0; i < 120 && mortal.IsAlive; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            Assert.IsFalse(mortal.IsAlive, "setup: the speck never reached it");
            Assert.AreEqual(before + Reward, caster.Experience, "a kill by a speck paid its caster nothing");
        }

        /// <summary>An enemy that wears the player's body, as the hobos do, with one point of health left.</summary>
        private PlayerVitals EnemyAt(Vector3 feet)
        {
            var go = new GameObject("Enemy");
            go.transform.position = feet;
            go.AddComponent<CapsuleCollider>().center = Vector3.up;
            _made.Add(go);
            var enemy = go.AddComponent<PlayerVitals>();
            enemy.Revive();
            enemy.XpRewardOnDeath = Reward;
            enemy.TakeDamage(enemy.Health - 1.0f);
            return enemy;
        }

        /// <summary>Poison kills after its caster has turned to something else: the kill is theirs all the same, whatever wears what body.</summary>
        [UnityTest]
        public IEnumerator PoisonsKillPaysItsCasterOnce()
        {
            PlayerVitals caster = Killer();
            PlayerVitals enemy = EnemyAt(new Vector3(5.0f, 0.0f, 0.0f));
            Mortal mortal = MortalAt(new Vector3(9.0f, 1.0f, 0.0f));
            yield return null;
            int before = caster.Experience;
            PoisonEffect poison = PoisonEffect.Apply(enemy.gameObject, 4.0f, 10.0f, caster: caster.gameObject);
            poison.Tick(3.0f);
            Assert.IsTrue(enemy.IsDead, "setup: the poison did not kill");
            Assert.AreEqual(before + Reward, caster.Experience, "a kill by poison paid its caster wrongly");
            Assert.AreEqual(caster.gameObject, enemy.LastStruckBy, "the poisoned body does not know who did it");

            PoisonEffect.Apply(mortal.gameObject, 4.0f, 10.0f, caster: caster.gameObject).Tick(3.0f);
            Assert.IsFalse(mortal.IsAlive, "setup: the poison did not kill the other");
            Assert.AreEqual(before + Reward * 2, caster.Experience, "a kill by poison of what takes it as a blow paid its caster wrongly");
        }

        [UnityTest]
        public IEnumerator TheGasAndTheAcidRainPayTheirCaster()
        {
#if UNITY_EDITOR
            PlayerVitals caster = Killer();
            PlayerVitals gassed = EnemyAt(new Vector3(20.0f, 0.0f, 0.0f));
            PlayerVitals rainedOn = EnemyAt(new Vector3(-20.0f, 0.0f, 0.0f));
            yield return null;
            int before = caster.Experience;
            PoisonGasCloud cloud = PoisonGasCloud.Spawn(
                UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/PoisonGasCloud.prefab"),
                gassed.transform.position + Vector3.up, Vector3.zero, 0, null, caster: caster.gameObject);
            _made.Add(cloud.gameObject);
            cloud.Tick(0.5f);
            gassed.GetComponent<PoisonEffect>().Tick(3.0f);
            Assert.IsTrue(gassed.IsDead, "setup: the gas did not kill");
            Assert.AreEqual(before + Reward, caster.Experience, "a kill by the gas paid its caster wrongly");

            AcidRainStorm storm = AcidRainStorm.Spawn(null, rainedOn.transform.position, 0, null, striker: caster.gameObject);
            _made.Add(storm.gameObject);
            storm.Tick(AcidRain.WarningSeconds + 0.1f);
            Assert.IsTrue(rainedOn.IsDead, "setup: the acid did not kill");
            Assert.AreEqual(before + Reward * 2, caster.Experience, "a kill by acid rain paid its caster wrongly");
#else
            yield break;
#endif
        }

        /// <summary>The weapons that paid for themselves are paid once, not twice, now the blow itself pays.</summary>
        [UnityTest]
        public IEnumerator AFistsKillIsPaidOnce()
        {
            PlayerVitals killer = Killer();
            var melee = killer.GetComponent<MeleeAttacker>();
            Assert.IsNotNull(melee, "setup: the body has no fists");
            Mortal mortal = MortalAt(new Vector3(0.0f, 1.0f, 1.3f));
            yield return null;
            Physics.SyncTransforms();
            int before = killer.Experience;
            Assert.IsTrue(melee.TryAttack(heavy: false), "setup: no punch was thrown");
            for (float t = 0.0f; t < 1.2f && mortal.IsAlive; t += 1.0f / 60.0f)
            {
                melee.Tick(1.0f / 60.0f);
            }
            Assert.IsFalse(mortal.IsAlive, "setup: the punch never reached it");
            Assert.AreEqual(before + Reward, killer.Experience, "a kill by a punch was paid wrongly");
        }
    }
}
