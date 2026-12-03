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
