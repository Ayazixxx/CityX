using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        /// <summary>
        /// A punch the other player parries on their own machine staggers whoever threw it, as it does with both on one machine: the attacker's
        /// machine only saw it land on the copy, and the parry won nothing.
        /// </summary>
        [UnityTest]
        public IEnumerator APunchAnotherPlayerParriesStaggersWhoThrewIt()
        {
#if UNITY_EDITOR
            PaceFramesInRealTime();
            yield return StartTwoPlayers();
            var attacker = _aOnA.GetComponent<PlayerVitals>();
            var fists = _aOnA.GetComponent<MeleeAttacker>();
            var defender = _bOnB.GetComponent<PlayerVitals>();
            _aOnA.GetComponent<PlayerInputReader>().enabled = false;   // both stepped here
            _bOnB.GetComponent<PlayerInputReader>().enabled = false;

            // Every machine's bodies stand in this one scene: A's fists find the B of A's machine alone, as they do there.
            const int theirLayer = 30;
            foreach (Collider part in _bOnA.GetComponentsInChildren<Collider>(true))
            {
                part.gameObject.layer = theirLayer;
            }
            fists.TargetLayers = 1 << theirLayer;
            _bOnA.GetComponent<CharacterController>().enabled = true;
            _aOnA.transform.SetPositionAndRotation(_bOnB.transform.position + _bOnB.transform.forward * 1.2f, Quaternion.LookRotation(-_bOnB.transform.forward));
            Physics.SyncTransforms();

            float before = defender.Health;
            defender.BlockDrainsStamina = true;
            Assert.IsTrue(fists.TryAttack(), "setup: the punch was refused");
            yield return WaitUntil(() =>
            {
                defender.StartBlock();
                defender.BeginPerfectGuard(1.0f);
                fists.Tick(Time.deltaTime);
                return attacker.IsStunned;
            }, "B's parry to stagger A");
            Assert.AreEqual(before, defender.Health, 0.001f, "the parried punch hurt B");
            Assert.IsFalse(fists.IsSwinging, "staggered, A's punch goes on");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }
    }
}
