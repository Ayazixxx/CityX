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
    /// EVERY WAY OF FIGHTING HAS A WAY THROUGH A GUARD (owner, 2026-12-15: "why couldnt we make block chance go to 99? there would still be ways to
    /// counter"; docs/SOULSLIKE_COMBAT.md, 2026-12-16): the fists' overhand, a blast close by, a giant's slam, a fireball or an orb charged to the
    /// full, an arrow at full draw to the head. The blades' heavies are in SoulsSwordCombatPlayTests, the chain's slam in ChainTests, the spikes and
    /// the lightning with their own spells.
    /// </summary>
    public sealed class GuardBreakersPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        /// <summary>Remembers of the last blow whether it broke guards.</summary>
        private sealed class Taker : MonoBehaviour, IDamageable
        {
            public int Hits;
            public bool BrokeGuards;

            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Hits++;
                BrokeGuards = DamageContext.BreaksGuard;
                return HitResponse.Landed;
            }
        }

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
        }

        private Taker Stand(Vector3 feet)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = feet + Vector3.up * 1.3f;
            go.transform.localScale = new Vector3(1.0f, 1.3f, 1.0f);
            _made.Add(go);
            Physics.SyncTransforms();
            return go.AddComponent<Taker>();
        }

        private static IEnumerator UntilHit(Taker taker, int hits = 1)
        {
            for (int i = 0; i < 180 && taker.Hits < hits; i++)
            {
                yield return null;
            }
            Assert.AreEqual(hits, taker.Hits, "setup: it did not land");
        }

        [Test]
        public void ABlastCloseByBreaksAGuardAndItsEdgeDoesNot()
        {
            Taker near = Stand(new Vector3(1.0f, 0.0f, 0.0f)), far = Stand(new Vector3(0.0f, 0.0f, GrenadeRules.Radius * 0.9f));
            Explosion.Blast(Vector3.up, null);
            Assert.AreEqual(1, near.Hits);
            Assert.AreEqual(1, far.Hits, "setup: the blast's edge reached nobody");
            Assert.IsTrue(near.BrokeGuards, "a guard holds a grenade going off against it");
            Assert.IsFalse(far.BrokeGuards, "the edge of a blast breaks guards");
        }

        [Test]
        public void AGiantsSlamCloseByBreaksAGuardAndItsEdgeDoesNot()
        {
            Taker near = Stand(new Vector3(2.0f, 0.0f, 0.0f)), far = Stand(new Vector3(0.0f, 0.0f, GiantRules.SlamRadius * 0.9f));
            GiantSlam.Land(Vector3.zero, GiantRules.Scale, null);
            Assert.IsTrue(near.Hits == 1 && near.BrokeGuards, "a guard holds a giant landing on it");
            Assert.IsTrue(far.Hits == 1 && !far.BrokeGuards, "the edge of a slam breaks guards");
        }

        [UnityTest]
        public IEnumerator AnArrowAtFullDrawToTheHeadBreaksAGuardAndNoOtherDoes()
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Arrow.prefab");
            Assert.IsNotNull(prefab, "setup: the arrow's prefab has moved");
            Taker taker = Stand(new Vector3(0.0f, 0.0f, 6.0f));
            var head = new GameObject("head");
            head.transform.SetParent(taker.transform, false);
            head.transform.position = new Vector3(0.0f, 2.2f, 6.0f);
            foreach ((float height, bool fullDraw, bool breaks) in new[] { (2.2f, true, true), (2.2f, false, false), (0.9f, true, false) })
            {
                int hits = taker.Hits;
                ArrowProjectile arrow = ArrowProjectile.Fly(prefab, new Vector3(0.0f, height, 0.0f), Vector3.forward * 60.0f, 5.0f, 0.0f, null, null,
                    cosmetic: false, burning: false, fullDraw: fullDraw);
                _made.Add(arrow.gameObject);
                yield return UntilHit(taker, hits + 1);
                Assert.AreEqual(breaks, taker.BrokeGuards, $"an arrow at {height} m, full draw {fullDraw}");
            }
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AFireballOrAnOrbChargedToTheFullBreaksAGuardAndAClicksDoesNot()
        {
#if UNITY_EDITOR
            var ball = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/FireballProjectile.prefab");
            Assert.IsNotNull(ball, "setup: the fireball's prefab has moved");
            foreach (bool full in new[] { true, false })
            {
                Taker burnt = Stand(new Vector3(-6.0f, 0.0f, 6.0f)), cursed = Stand(new Vector3(6.0f, 0.0f, 6.0f));
                FireballProjectile.Spawn(ball, new Vector3(-6.0f, 1.3f, 0.0f), Vector3.forward * 20.0f, 0, null, breaksGuard: full);
                ArcaneOrbProjectile.Spawn(new Vector3(6.0f, 1.3f, 0.0f), Vector3.forward * ArcaneOrbRules.BallSpeed, full ? ArcaneOrbRules.MaxOrbsPerShot : 1,
                    5.0f, 1.0f, 0.0f, null, null);
                for (int i = 0; i < 180 && (burnt.Hits == 0 || cursed.Hits == 0); i++)
                {
                    yield return null;
                }
                Assert.Greater(burnt.Hits, 0, "setup: the fireball missed");
                Assert.Greater(cursed.Hits, 0, "setup: the orb missed");
                Assert.AreEqual(full, burnt.BrokeGuards, "the fireball");
                Assert.AreEqual(full, cursed.BrokeGuards, "the orb");
                Object.Destroy(burnt.gameObject);
                Object.Destroy(cursed.gameObject);
                yield return null;
            }
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator TheOverhandBreaksAGuardAndAStraightDoesNot()
        {
#if UNITY_EDITOR
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(60.0f, 1.0f, 60.0f);
            _made.Add(ground);
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            _made.Add(player);
            var fists = player.GetComponent<MeleeAttacker>();
            Taker taker = Stand(new Vector3(0.0f, 0.0f, 1.4f));
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }
            foreach (bool heavy in new[] { false, true })
            {
                int hits = taker.Hits;
                Assert.IsTrue(fists.TryAttack(heavy), "setup: no punch");
                for (int i = 0; i < 180 && fists.IsSwinging; i++)
                {
                    fists.Tick(1.0f / 60.0f);
                    yield return null;
                }
                Assert.Greater(taker.Hits, hits, $"setup: the punch (heavy {heavy}) missed");
                Assert.AreEqual(heavy, taker.BrokeGuards, $"heavy {heavy}");
                for (int i = 0; i < 90; i++)
                {
                    fists.Tick(1.0f / 60.0f);   // the chain's window closes
                    yield return null;
                }
            }
#else
            yield break;
#endif
        }
    }
}
