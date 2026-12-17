using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A BODY FURTHER OFF IS TOLD OF LESS OFTEN (docs/MULTIPLAYER_MOVEMENT.md, "Far bodies"): all of A's movement reaches a player near by, half of it
    /// one 30 to 60 m off and a quarter beyond that; B's copy of A walks as steadily there and comes to rest where A does.
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        /// <summary>A BODY THAT STANDS SAYS SO FIVE TIMES A SECOND, NOT TWENTY (docs/MULTIPLAYER_MOVEMENT.md, "Still bodies"), and what it does next is said at once.</summary>
        [UnityTest]
        public IEnumerator ABodyStandingStillSaysItsStateSeldomAndAChangeAtOnce()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            var owner = _aOnA.GetComponent<NetworkedAnimatorSync>();
            Animator onA = _aOnA.GetComponentInChildren<Animator>(), onB = _aOnB.GetComponentInChildren<Animator>();
            yield return new WaitForSecondsRealtime(1.5f);   // landed and come to rest

            int before = owner.StatesSaid;
            double from = Time.timeAsDouble;   // (the game's own clock: a test's may run faster than the one on the wall)
            yield return new WaitForSeconds(4.0f);
            double seconds = Time.timeAsDouble - from;
            Assert.That((owner.StatesSaid - before) / seconds, Is.InRange(3.0, 7.0), "how many times a second a body standing still says its state");

            bool was = onA.GetBool("Aiming");
            for (float until = Time.realtimeSinceStartup + 3.0f; Time.realtimeSinceStartup < until && onB.GetBool("Aiming") == was;)
            {
                onA.SetBool("Aiming", !was);
                yield return null;
            }
            Assert.AreNotEqual(was, onB.GetBool("Aiming"), "what a body does after standing still never reaches the copy");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ABodyFurtherOffIsToldOfLessOftenAndWalksAsSteadilyAndRestsInPlace()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            var onServer = _server.ServerManager.Objects.Spawned[_aOnA.ObjectId].GetComponent<NetworkedBodyMotion>();
            int wasRate = Application.targetFrameRate, wasSync = QualitySettings.vSyncCount;
            try
            {
                // Each walk goes some 22 m towards B and stays in its ring; the body then turns and stands.
                foreach ((float startZ, int least, int most, string where) in new[]
                {
                    (-22.0f, 0, 0, "near by"), (-58.0f, 120, 260, "36 to 58 m off"), (-90.0f, 200, 390, "68 to 90 m off"),
                })
                {
                    WalkSeen seen = default;
                    int before = onServer.MomentsThinned;
                    yield return WalkAndWatch(60, s => seen = s, startZ);
                    int thinned = onServer.MomentsThinned - before;
                    Debug.Log($"CityX copy walk, {where}: {thinned} moments not passed on, {seen}");
                    Assert.That(thinned, Is.InRange(least, most), $"{where}: how many of A's moments were kept from B");
                    Assert.LessOrEqual(seen.Stalls + seen.Lurches, 8, $"{where} the copy stalls and lurches: {seen}");
                    Assert.Less(seen.Behind, FurthestBehindSeconds, $"{where} the copy is far behind its owner: {seen}");
                    Assert.Less(seen.RestError, 0.02f, $"{where} the copy does not stand where its owner stands: {seen}");
                    Assert.Less(seen.ServerRestError, 0.02f, $"{where} the server has the body somewhere else: {seen}");
                }
            }
            finally
            {
                Application.targetFrameRate = wasRate;
                QualitySettings.vSyncCount = wasSync;
            }
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }
    }
}
