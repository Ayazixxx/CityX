using System.Collections;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A REAL SHOT AT A PLAYER WHO HOLDS A SWORD'S GUARD, over real sockets (owner, 2026-11-27: "blocking bullets didnt work in multiplayer"): A's
    /// pistol is fired at A's copy of B, as in a game, and B's own body holds the guard. Nothing is struck by hand here, as the older tests do.
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        /// <summary>Makes A's copy of B the one a shot from A meets, as in a game (each machine has its own scene; this test's machines share one).</summary>
        private void ShootAtTheCopyOfB()
        {
            foreach (Collider c in _bOnB.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
            }
            foreach (Collider c in _bOnA.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = true;
            }
        }

        /// <summary>
        /// Listens to the blows that land until the test's tear-down. A <c>finally</c> is not enough: when a wait inside a [UnityTest] fails, the
        /// runner drops the test's enumerator and its <c>finally</c> never runs, and a listener left on DamageDealt.Landed, holding players
        /// since destroyed, threw in every later test that landed a blow (73 failures after one wait timed out, the full run of 2026-12-01).
        /// </summary>
        private void ListenForDamage(System.Action<DamageDealt> listener)
        {
            _damageListeners.Add(listener);
            DamageDealt.Landed += listener;
        }

        private void StopListeningForDamage()
        {
            foreach (System.Action<DamageDealt> listener in _damageListeners)
            {
                DamageDealt.Landed -= listener;
            }
            _damageListeners.Clear();
        }

        private readonly System.Collections.Generic.List<System.Action<DamageDealt>> _damageListeners = new System.Collections.Generic.List<System.Action<DamageDealt>>();

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator APistolShotAtAPlayerHoldingASwordsGuardIsTurnedAsideOnTheirMachineAndShownSoOnTheShooters()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            _aOnA.GetComponent<PlayerInputReader>().enabled = false;
            _bOnB.GetComponent<PlayerInputReader>().enabled = false;

            // B, 8 m in front of A, faces A with a sword's guard up.
            _bOnB.transform.SetPositionAndRotation(_aOnA.transform.position + new Vector3(0.0f, 0.0f, 8.0f), Quaternion.Euler(0.0f, 180.0f, 0.0f));
            Assert.IsTrue(_bOnB.GetComponent<Inventory>().EquipItemId(ItemRegistry.SpikeSword, _bOnB.gameObject), "B's sword could not be equipped");
            var guard = _bOnB.GetComponent<SoulsSwordCombat>();
            var vitals = _bOnB.GetComponent<PlayerVitals>();
            var ricochet = _bOnB.GetComponent<BulletRicochet>();
            var copyPoser = _bOnA.GetComponent<SwordPoseDriver>();
            var copySparks = _bOnA.GetComponent<BlockDeflectEffect>();
            vitals.Roll = () => 0.0f;   // every roll is won
            yield return WaitUntil(() =>
            {
                guard.SetBlockHeld(true);
                return copyPoser.IsGuarding && Vector3.Distance(_bOnA.transform.position, _bOnB.transform.position) < 0.05f;
            }, "B's copy on A to stand where B stands with its guard up");
            yield return Frames(20);   // past the parry's instant: the roll decides

            Assert.IsTrue(_aOnA.GetComponent<Inventory>().EquipItemId(ItemRegistry.Pistol, _aOnA.gameObject), "A's pistol could not be equipped");
            yield return null;
            PistolWeapon pistol = _aOnA.GetComponentInChildren<PistolWeapon>();
            Assert.IsNotNull(pistol);
            ShootAtTheCopyOfB();

            int numbers = 0;
            void Count(DamageDealt hit)
            {
                if (hit.Striker == _aOnA.gameObject && ReferenceEquals(hit.Target, _bOnA.GetComponent<PlayerVitals>()))
                {
                    numbers++;
                }
            }
            ListenForDamage(Count);
            try
            {
                float health = vitals.Health;
                int sparks = copySparks.Shown;
                int turned = ricochet.Ricochets + ricochet.Dropped;
                Vector3 eye = _aOnA.transform.position + new Vector3(0.0f, 1.9f, 0.0f);
                Vector3 chest = _bOnA.transform.position + new Vector3(0.0f, 1.5f, 0.0f);
                guard.SetBlockHeld(true);
                Assert.IsTrue(pistol.Fire(eye, (chest - eye).normalized, true, _aOnA.gameObject), "the pistol did not fire");

                yield return WaitUntil(() =>
                {
                    guard.SetBlockHeld(true);
                    return ricochet.Ricochets + ricochet.Dropped > turned;
                }, "B's guard to turn the bullet aside on B's machine");
                Assert.AreEqual(health, vitals.Health, 0.01f, "the bullet B's guard turned aside hurt B");
                yield return WaitUntil(() =>
                {
                    guard.SetBlockHeld(true);
                    return copySparks.Shown > sparks;
                }, "the bullet glancing off B's guard to show on A's screen");
                Assert.AreEqual(0, numbers, "A's screen showed a damage number for a bullet B's guard turned aside");
                Assert.AreEqual(0, _bOnA.GetComponent<NetworkedDamage>().AwaitingAnswers, "the bullet's number still waits for B's answer");

                // With the guard down and armour on, the bullet lands, and A's number shows what B took, not what A fired.
                vitals.Stats[StatId.Armor] = 20;
                guard.SetBlockHeld(false);
                yield return Frames(10);
                float shownAmount = 0.0f;
                void Amount(DamageDealt hit)
                {
                    if (hit.Striker == _aOnA.gameObject)
                    {
                        shownAmount += hit.Amount;
                    }
                }
                ListenForDamage(Amount);
                try
                {
                    health = vitals.Health;
                    yield return Frames(30);   // the pistol's own pace between shots
                    Assert.IsTrue(pistol.Fire(eye, (chest - eye).normalized, true, _aOnA.gameObject), "the second shot did not fire");
                    turned = ricochet.Ricochets + ricochet.Dropped;
                    float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
                    while (shownAmount <= 0.0f && Time.realtimeSinceStartup < deadline)
                    {
                        yield return null;
                    }
                    // Seen to fail about one full run in five and never alone: the message says which half of the way it was lost on.
                    Assert.Greater(shownAmount, 0.0f, "the number of the bullet that came through never showed on A's screen: B lost " +
                        $"{health - vitals.Health:0.##} health, its guard (up: {vitals.IsBlocking}) turned {ricochet.Ricochets + ricochet.Dropped - turned} aside, " +
                        $"its copy stood {Vector3.Distance(_bOnA.transform.position + new Vector3(0.0f, 1.5f, 0.0f), chest):0.00} m from where A aimed, " +
                        $"answers awaited {_bOnA.GetComponent<NetworkedDamage>().AwaitingAnswers}");
                    float took = health - vitals.Health;
                    Assert.Greater(took, 0.0f, "the bullet that came through the guard did nothing");
                    Assert.AreEqual(took, shownAmount, 0.01f, "A's number is not what B took");
                    Assert.Less(took, pistol.Profile.Damage * 0.95f, "B's armour stopped none of it");
                }
                finally
                {
                    DamageDealt.Landed -= Amount;
                }
            }
            finally
            {
                DamageDealt.Landed -= Count;
            }
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }
    }
}
