using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>A double jump (docs/SKILLS.md) is seen on another player's copy: both jumps' animation, and the body going up again.</summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        [UnityTest]
        public IEnumerator ADoubleJumpShowsOnAnotherPlayersCopy()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            _aOnA.GetComponent<PlayerInputReader>().enabled = false;   // driven by the test, not the (empty) keyboard
            var owner = _aOnA.GetComponent<PlayerLocomotion>();
            var copyAnimator = _aOnB.GetComponent<NetworkedAnimatorSync>();
            const float Step = 1.0f / 60.0f;
            yield return WaitUntil(() =>
            {
                owner.Tick(new LocomotionInput(), Step);
                return owner.IsGrounded;
            }, "A to stand on the ground");
            int jumpsBefore = copyAnimator.RemoteJumps;

            owner.Tick(new LocomotionInput { JumpReleased = true }, Step);
            float peakOfTheFirst = float.MinValue;
            for (int i = 0; i < 20; i++)
            {
                owner.Tick(new LocomotionInput(), Step);
                peakOfTheFirst = Mathf.Max(peakOfTheFirst, _aOnB.transform.position.y);
                yield return null;
            }
            Assert.IsFalse(owner.IsGrounded, "setup: A's first jump did not leave the ground");
            owner.Tick(new LocomotionInput { DoubleJump = true }, Step);
            float highest = float.MinValue;
            yield return WaitUntil(() =>
            {
                owner.Tick(new LocomotionInput(), Step);
                highest = Mathf.Max(highest, _aOnB.transform.position.y);
                return copyAnimator.RemoteJumps >= jumpsBefore + 2 && owner.IsGrounded;
            }, "both of A's jumps to reach the copy");
            Assert.Greater(highest, peakOfTheFirst + 0.3f, "the copy did not go up again with A's second jump");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }
    }
}
