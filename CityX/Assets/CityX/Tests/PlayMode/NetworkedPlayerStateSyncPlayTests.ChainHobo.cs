using System.Collections;
using CityX.Character;
using CityX.Weapons;
using FishNet.Object;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A chain hobo's leap is seen on another player's copy of him as a player's is (docs/CHAIN.md; owner, 2026-12-02: "make chain users use jump
    /// attacks"): the jump's animation, the body going up, the chain thrown out and brought down out of the air.
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        [UnityTest]
        public IEnumerator AChainHobosLeapAndItsBlowShowOnAnotherPlayersCopy()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            yield return StartEnemyNetworks();
            NetworkObject onA = null, onB = null;
            yield return SpawnFromA("hobo_1_chain", new Vector3(0.0f, 0.0f, 5.2f), (a, b) => { onA = a; onB = b; });
            yield return WaitUntil(() => onA.GetComponent<NpcPersona>().Settled && onB.GetComponent<NpcPersona>().Settled, "him to be dressed on both machines");
            yield return WaitUntil(() => onA.GetComponent<PlayerLocomotion>().IsGrounded, "him to stand on the ground");
            onA.transform.position = _aOnA.transform.position + new Vector3(0.0f, 0.0f, 5.2f);   // outside his lash's reach, inside his leap's (he may have wandered)
            Physics.SyncTransforms();

            var brain = onA.GetComponent<SwordsmanBrain>();
            DuelistStyle leaper = DuelistStyle.Chain.Copy();
            leaper.LeapInChance = 1.0f;   // sure to, whenever he may
            brain.FightBy(leaper);
            brain.Target = _aOnA.GetComponent<PlayerVitals>();
            var copyAnimator = onB.GetComponent<NetworkedAnimatorSync>();
            int jumpsBefore = copyAnimator.RemoteJumps;
            float stoodAt = onB.transform.position.y, highest = stoodAt;
            bool broughtDown = false;
            yield return WaitUntil(() =>
            {
                highest = Mathf.Max(highest, onB.transform.position.y);
                var swing = onB.GetComponent<SwordPoseDriver>();   // (there from his first blow on)
                var chain = onB.GetComponentInChildren<ChainWeapon>();   // (in the copy's hand once he has taken it out)
                broughtDown |= swing != null && swing.IsStriking && swing.Kind == SwordStrikeKind.ChainAir && chain != null && chain.IsOut;
                return broughtDown && copyAnimator.RemoteJumps > jumpsBefore && highest > stoodAt + 0.4f;
            }, "his jump, and the chain brought down out of it, to show on B's copy");
#else
            Assert.Ignore("needs the editor to load the networked prefabs.");
            yield break;
#endif
        }
    }
}
