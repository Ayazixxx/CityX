using System.Collections;
using CityX.Character;
using CityX.Items;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A BAT SWING TURNED BY THE KEYS IS TURNED ON EVERY SCREEN (owner, 2026-11-28, "like saints row"; SwingAim): A swings, the keys steer the swing a
    /// quarter turn round, and B's copy of A ends the swing facing that way too.
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        [UnityTest]
        public IEnumerator ABatSwingTurnedByTheKeysTurnsOnAnotherPlayersScreen()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            Assert.IsTrue(_aOnA.GetComponent<Inventory>().EquipItemId(ItemRegistry.BaseballBat, _aOnA.gameObject), "A's bat could not be equipped");
            var combat = _aOnA.GetComponent<SoulsSwordCombat>();
            Assert.IsTrue(combat.KeysAimSwings, "the keys do not aim A's bat swings");
            _aOnA.GetComponent<PlayerInputReader>().enabled = false;   // driven by the test, not the (empty) keyboard
            for (int i = 0; i < 10; i++) yield return null;
            float start = _aOnA.transform.eulerAngles.y, turned = Mathf.Repeat(start + 90.0f, 360.0f);
            combat.RequestLight(start);
            combat.Tick(Time.deltaTime);
            yield return null;
            Assert.IsTrue(combat.IsCommitted, "setup: A's bat did not swing");
            for (int i = 0; i < 60 && combat.Phase == SoulsPhase.Startup; i++)
            {
                combat.Tick(Time.deltaTime);
                yield return null;
            }
            // (D held after the click, as A's input does each frame while the key is down.)
            for (int i = 0; i < 120 && combat.IsCommitted; i++)
            {
                combat.SteerSwing(turned);
                combat.Tick(Time.deltaTime);
                yield return null;
            }
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(_aOnA.transform.eulerAngles.y, turned)), 5.0f, "setup: the steered swing did not turn A round");
            yield return WaitUntil(() => Mathf.Abs(Mathf.DeltaAngle(_aOnB.transform.eulerAngles.y, turned)) < 5.0f,
                "B's copy of A to face where A's steered swing turned A");
#else
            Assert.Ignore("needs the editor to load the networked prefabs.");
            yield break;
#endif
        }
    }
}
