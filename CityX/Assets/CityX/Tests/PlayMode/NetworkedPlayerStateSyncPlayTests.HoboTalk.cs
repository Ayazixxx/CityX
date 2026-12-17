using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using FishNet.Object;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A HOBO IS THE SAME MAN ON EVERY SCREEN (docs/HOBO_TALK.md; owner, 2026-11-27: "work on the netcoding of all these new features make sure
    /// the hobos give the same dialogue to different players"): spawned by player A, B's copy of him wears the same random outfit and tells the
    /// same story; B talking to him is heard on A's machine, which runs him (so he stops and faces B on every screen); a trade B makes with him
    /// goes through the server, and both machines then agree on what he carries, wears and fights with, as B's bag does.
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        /// <summary>B hits a hobo A's machine runs, A standing nearer to him: told of it, B's machine knows it was B, so its own hobos turn on nobody else.</summary>
        [UnityTest]
        public IEnumerator WhoHitAHoboIsKnownOnEveryMachineNotGuessedFromWhoStandsNearest()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            yield return StartEnemyNetworks();
            NetworkObject onA = null, onB = null;
            yield return SpawnFromA("hobo_1_bottle", new Vector3(0.0f, 0.0f, 3.0f), (a, b) => { onA = a; onB = b; });
            onA.GetComponent<SwordsmanBrain>().enabled = false;
            GameObject blamed = null;
            void Heard(GameObject hobo, GameObject attacker, bool byGun)
            {
                if (hobo == onB.gameObject) blamed = attacker;
            }
            StreetNews.HoboHurt += Heard;
            try
            {
                DamageContext.Strike(onB.GetComponent<PlayerVitals>(), 5.0f, _bOnB.transform.position, 0.2f, DamageKind.Physical, 0.0f, null, _bOnB.gameObject);
                yield return WaitUntil(() => blamed != null, "B's machine to hear that the hobo was hurt");
                Assert.AreEqual(_bOnB.gameObject, blamed);
            }
            finally
            {
                StreetNews.HoboHurt -= Heard;
            }
#else
            Assert.Ignore("needs the editor to load the networked prefabs.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AHoboWearsTheSameOutfitAndTellsTheSameStoryOnEveryScreenAndATradeWithHimReachesThemAll()
        {
#if UNITY_EDITOR
            // (The talk waits on the network, which is real time: on an idle machine seconds of the game's clock went by in that wait, and
            // in two full runs of four B's talk had ended by itself before A's machine had heard of it.)
            PaceFramesInRealTime();
            yield return StartTwoPlayers();
            yield return StartEnemyNetworks();
            NetworkObject onA = null, onB = null;
            yield return SpawnFromA("hobo_1_bottle", new Vector3(0.0f, 0.0f, 4.0f), (a, b) => { onA = a; onB = b; });
            onA.GetComponent<SwordsmanBrain>().enabled = false;
            NpcPersona personaOnA = onA.GetComponent<NpcPersona>(), personaOnB = onB.GetComponent<NpcPersona>();
            Assert.IsNotNull(personaOnA, "the networked hobo has no persona -- rebuild the massing scene");
            yield return WaitUntil(() => personaOnA.Settled && personaOnB.Settled, "his persona to settle on both machines");
            Assert.AreEqual(personaOnA.Seed, personaOnB.Seed, "the two machines made two different men of him");

            RandomOutfit outfitOnA = onA.GetComponent<RandomOutfit>(), outfitOnB = onB.GetComponent<RandomOutfit>();
            CollectionAssert.AreEqual(outfitOnA.Worn, outfitOnB.Worn, "B sees him in other clothes");
            Assert.AreEqual(outfitOnA.HoodIsUp, outfitOnB.HoodIsUp);
            Assert.Greater(outfitOnA.Worn.Length, 2, "he is dressed in next to nothing");
            NpcTalk talkOnA = onA.GetComponent<NpcTalk>(), talkOnB = onB.GetComponent<NpcTalk>();
            Assert.AreEqual(talkOnA.Story, talkOnB.Story, "he tells B a different story than A");

            // B trades a brick for one of his bottles, through B's own talker, as a tap of E would.
            var inventoryOnB = _bOnB.GetComponent<Inventory>();
            Assert.IsTrue(inventoryOnB.AddItem(ThrowingStoneKinds.Brick, 1), "setup: B's bag would not take a brick");
            _bOnB.transform.position = onB.transform.position + new Vector3(0.0f, 0.0f, -2.0f);
            var talker = _bOnB.GetComponent<NpcTalker>() ?? _bOnB.gameObject.AddComponent<NpcTalker>();
            talker.Talk(talkOnB);
            // A's machine runs him: it must know B is talking to him, or he would not stop and face B there (or on anyone's screen).
            yield return WaitUntil(() => talkOnA.Listener == _bOnA.transform, "A's machine to hear that B is talking to the hobo");
            // (B hears it from the server too, as everybody does, and not always in the frame A's machine does.)
            yield return WaitUntil(() => talkOnB.Listener == _bOnB.transform, "B's own machine to have the hobo listening to B");
            talker.StartTrade();
            List<string> mine = talker.Mine;
            Assert.IsTrue(talker.PutMine(mine.IndexOf(ThrowingStoneKinds.Brick)), "the brick would not go in B's offer");
            int bottlesBefore = onA.GetComponent<CarriedLoot>().Count(GlassBottleKinds.Classic);
            Assert.Greater(bottlesBefore, 0, "setup: he carries no bottle to trade");
            Assert.IsTrue(talker.PutHis(new List<string>(talker.His).IndexOf(GlassBottleKinds.Classic)), "his bottle would not go in the offer");
            talker.MakeOffer();
            yield return WaitUntil(() => !talker.Waiting, "the server to answer B's trade");
            Assert.AreEqual("Trade accepted", talker.Outcome, "he did not accept the trade");
            Assert.IsTrue(inventoryOnB.HasItem(GlassBottleKinds.Classic), "B's bag did not get the bottle");
            Assert.IsFalse(inventoryOnB.HasItem(ThrowingStoneKinds.Brick), "B kept the brick");
            yield return WaitUntil(() => onA.GetComponent<CarriedLoot>().Count(ThrowingStoneKinds.Brick) == 1,
                "the hobo, as A's machine runs him, to carry the brick");
            Assert.AreEqual(bottlesBefore - 1, onA.GetComponent<CarriedLoot>().Count(GlassBottleKinds.Classic), "A's hobo still has the bottle B took");
            CollectionAssert.AreEquivalent(onA.GetComponent<CarriedLoot>().Items, onB.GetComponent<CarriedLoot>().Items, "the two machines disagree on what he carries");

            // His weapon and clothes are his to trade too (owner, 2026-12-02), and every screen sees what he uses then: a machete for his coat or his trousers.
            string trousers = System.Array.Find(outfitOnB.Worn, id => ItemRegistry.TryGet(id, out ItemDefinition item) && item.EquipSlot == EquipSlots.Legs);
            Assert.IsNotNull(trousers, "setup: he wears no trousers");
            Assert.IsTrue(inventoryOnB.AddItem(ItemRegistry.Machete, 1), "setup: B's bag would not take a machete");
            talker.StartTrade();
            Assert.IsTrue(talker.PutMine(talker.Mine.IndexOf(ItemRegistry.Machete)), "the machete would not go in B's offer");
            Assert.IsTrue(talker.PutHis(new List<string>(talker.His).IndexOf(trousers)), "the trousers he wears are not in his list to ask for");
            talker.MakeOffer();
            yield return WaitUntil(() => !talker.Waiting, "the server to answer B's second trade");
            Assert.AreEqual("Trade accepted", talker.Outcome, "he did not trade his trousers");
            yield return WaitUntil(() => System.Array.IndexOf(outfitOnA.Worn, trousers) < 0 && System.Array.IndexOf(outfitOnB.Worn, trousers) < 0,
                "his trousers to come off him on both screens");
            CollectionAssert.AreEqual(outfitOnA.Worn, outfitOnB.Worn, "the trade dressed him differently on the two screens");
            Assert.AreEqual(ItemRegistry.Machete, onA.GetComponent<SwordsmanBrain>().BladeItemId, "A's machine, which runs him, has him fight with his old weapon");
            Assert.AreEqual(ItemRegistry.Machete, onB.GetComponent<SwordsmanBrain>().BladeItemId, "B sees him with his old weapon");
            talker.Close();
            yield return WaitUntil(() => talkOnA.Listener == null, "A's machine to hear that B stopped talking, so the hobo wanders on");

            // Threatened by him and going on, B is the one he turns on, on A's machine, which runs him.
            Transform provokedOnA = null;
            talkOnA.Provoked += by => provokedOnA = by;
            talkOnB.Provoke(_bOnB.gameObject);
            yield return WaitUntil(() => provokedOnA != null, "A's machine to hear that the hobo turned on B");
            Assert.AreEqual(_bOnA.transform, provokedOnA, "on A's machine he turned on someone other than B");
#else
            Assert.Ignore("needs the editor to load the networked prefabs.");
            yield break;
#endif
        }
    }
}
