using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// WHAT A PLAYER DOES IS SHOWN WHERE THEY DID IT (docs/MULTIPLAYER_MOVEMENT.md, "In step"): a copy is shown a little in the past, so a swing shown
    /// the moment it was heard of started before the body had got to where it was swung from. A walks on and does things; B's copy of A is measured,
    /// each time one is shown, against where A stood when it was done. (The two names used here are only words on a player's body: nothing plays.)
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        private GameObject _pacer;

        /// <summary>
        /// Frames as long in real time as the steady test clock makes them (RealTimeFramePacer): FishNet ticks in real time, and a batch-mode
        /// frame takes a fraction of a millisecond, so a copy shown by the game clock heard of its body in bursts a third of a second apart, and
        /// its delay stood at its longest from the start. Set before the session starts (the delay shrinks slowly); taken away in the tear-down.
        /// </summary>
        private void PaceFramesInRealTime()
        {
            if (_pacer == null)
            {
                _pacer = new GameObject("RealTimeFramePacer", typeof(RealTimeFramePacer));
            }
        }

        private void StopPacingFrames()
        {
            if (_pacer != null)
            {
                Object.DestroyImmediate(_pacer);
                _pacer = null;
            }
        }

#if UNITY_EDITOR
        /// <summary>How far the copy may be past or short of the place when a thing is shown, as the time the walk takes: two frames, less than any delay it is shown with.</summary>
        private const float InStepSeconds = 0.035f;

        private static float Middle(List<float> numbers)
        {
            numbers.Sort();
            return numbers[numbers.Count / 2];
        }

        /// <summary>A, driven by the test, at the start of a walk past B, all of it near enough to be told in full.</summary>
        private LocomotionInput StartWalkingPastB()
        {
            _aOnA.GetComponent<PlayerInputReader>().enabled = false;
            PutA(-20.0f);
            return new LocomotionInput { Move = Vector2.up, YawDegrees = 0.0f };
        }
#endif

        [UnityTest]
        public IEnumerator WhatAPlayerDoesOnTheMoveIsShownWhereTheyDidItAndATellAtOnce()
        {
#if UNITY_EDITOR
            PaceFramesInRealTime();
            yield return StartTwoPlayers();
            LocomotionInput walk = StartWalkingPastB();
            var owner = _aOnA.GetComponent<PlayerLocomotion>();
            var driver = _aOnA.GetComponent<PlayerAnimationDriver>();
            var copyDriver = _aOnB.GetComponent<PlayerAnimationDriver>();
            var doneAt = new Queue<float>();
            var toldAt = new Queue<float>();
            var done = new List<float>();   // metres the copy was past the place when it was shown
            var told = new List<float>();
            copyDriver.RemoteWeaponDrawn += () => done.Add(_aOnB.transform.position.z - doneAt.Dequeue());
            copyDriver.RemoteGlinted += () => told.Add(_aOnB.transform.position.z - toldAt.Dequeue());

            yield return Drive(owner, 1.5f, _ => walk);
            float speed = owner.Velocity.z, next = 0.0f;
            bool tell = false;
            for (float t = 0.0f; t < 6.0f; t += Time.unscaledDeltaTime)
            {
                owner.Tick(walk, Mathf.Min(Time.unscaledDeltaTime, 0.1f));
                if (t >= next)
                {
                    (tell ? toldAt : doneAt).Enqueue(_aOnA.transform.position.z);
                    driver.AnnounceState(tell ? AttackGlint.StateName : PlayerAnimationDriver.WeaponDrawnName);
                    tell = !tell;
                    next = t + 0.3f;   // apart: a tell brings out what was done before it
                }
                yield return null;
            }
            yield return WaitUntil(() => doneAt.Count == 0 && toldAt.Count == 0, "everything A did to be shown on B's copy of A");

            float doneMiddle = Middle(done), toldMiddle = Middle(told);
            Debug.Log($"CityX in step: at {speed:F1} m/s, {done.Count} things shown {doneMiddle * 100.0f:F0} cm past where they were done typically " +
                      $"({done[0] * 100.0f:F0} to {done[done.Count - 1] * 100.0f:F0}), {told.Count} tells {toldMiddle * 100.0f:F0} cm past");
            Assert.Greater(speed, 2.0f, "setup: A does not walk");
            Assert.Less(Mathf.Abs(doneMiddle), speed * InStepSeconds, "what A did is not shown where A did it");
            Assert.Less(toldMiddle, -speed * InStepSeconds, "a tell waited for the body: there is less time left to answer it");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator APunchThrownOnTheMoveStartsWhereItWasThrownOnAnotherPlayersCopy()
        {
#if UNITY_EDITOR
            PaceFramesInRealTime();
            yield return StartTwoPlayers();
            LocomotionInput walk = StartWalkingPastB();
            var owner = _aOnA.GetComponent<PlayerLocomotion>();
            var melee = _aOnA.GetComponent<MeleeAttacker>();
            var copyFists = _aOnB.GetComponent<FistPoseDriver>();
            bool WalkOn()
            {
                float step = Mathf.Min(Time.unscaledDeltaTime, 0.1f);   // as A's input reader ticks them; there is no keyboard here
                owner.Tick(walk, step);
                melee.Tick(step);
                return true;
            }
            var past = new List<float>();
            for (int punch = 0; punch < 5; punch++)
            {
                for (float t = 0.0f; t < 1.0f; t += Time.unscaledDeltaTime)
                {
                    WalkOn();
                    yield return null;
                }
                yield return WaitUntil(() => WalkOn() && !copyFists.IsStriking && !melee.IsSwinging, "the last punch to be over");
                float thrownAt = _aOnA.transform.position.z;
                Assert.IsTrue(melee.TryAttack(), $"A's punch {punch} was refused");
                yield return null;
                yield return WaitUntil(() => copyFists.IsStriking || !WalkOn(), $"punch {punch} to show on B's copy of A");
                past.Add(_aOnB.transform.position.z - thrownAt);
            }
            float middle = Middle(past);
            Debug.Log($"CityX in step: punches start {middle * 100.0f:F0} cm past where they were thrown typically ({past[0] * 100.0f:F0} to {past[past.Count - 1] * 100.0f:F0})");
            Assert.Less(Mathf.Abs(middle), owner.WalkSpeed * InStepSeconds, "B sees A's punch start somewhere else than A threw it");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator WhatABodyStandingStillDoesIsShownSoonInOrderAndNotByItsCorpse()
        {
#if UNITY_EDITOR
            PaceFramesInRealTime();
            yield return StartTwoPlayers();
            _aOnA.GetComponent<PlayerInputReader>().enabled = false;   // driven by the test, not the (empty) keyboard
            var driver = _aOnA.GetComponent<PlayerAnimationDriver>();
            var copyDriver = _aOnB.GetComponent<PlayerAnimationDriver>();
            var copyVitals = _aOnB.GetComponent<PlayerVitals>();
            var shown = new List<string>();
            copyDriver.RemoteWeaponDrawn += () => shown.Add(copyVitals.IsDead ? "done by a corpse" : "done");
            copyDriver.RemoteGlinted += () => shown.Add("told");
            yield return Drive(_aOnA.GetComponent<PlayerLocomotion>(), 1.0f, _ => default);

            // A body standing still is told of only five times a second: what it does must not wait for that.
            float from = Time.unscaledTime;
            driver.AnnounceState(PlayerAnimationDriver.WeaponDrawnName);
            yield return WaitUntil(() => shown.Count == 1, "what A did standing still to show on B's copy");
            Assert.Less(Time.unscaledTime - from, NetworkedBodyMotion.MostWaitSeconds + 0.3f, "what a body standing still did was shown long after");

            // A tell does not wait, but what was done before it comes before it.
            shown.Clear();
            driver.AnnounceState(PlayerAnimationDriver.WeaponDrawnName);
            driver.AnnounceState(AttackGlint.StateName);
            yield return WaitUntil(() => shown.Count == 2, "both to show on B's copy");
            CollectionAssert.AreEqual(new[] { "done", "told" }, shown);

            // Done in the instant of its death, it is shown before the body falls.
            shown.Clear();
            driver.AnnounceState(PlayerAnimationDriver.WeaponDrawnName);
            var vitals = _aOnA.GetComponent<PlayerVitals>();
            vitals.TakeDamage(vitals.MaxHealth * 10.0f);
            Assert.IsTrue(vitals.IsDead, "setup: A did not die");
            yield return WaitUntil(() => copyVitals.IsDead, "B's copy of A to fall dead");
            CollectionAssert.AreEqual(new[] { "done" }, shown);
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }
    }
}
