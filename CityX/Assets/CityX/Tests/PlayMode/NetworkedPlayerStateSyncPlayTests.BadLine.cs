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
    /// WHAT PLAYERS DO TO EACH OTHER AND ASK OF THE SERVER OVER A BAD LINE (BadLine; docs/MULTIPLAYER_MOVEMENT.md, "A bad line"): nothing counts
    /// twice, is lost, or is left waiting for an answer.
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
#if UNITY_EDITOR
        private void SpoilTheLine() => _clientGos.Add(BadLine.Between(_server, _clients[0], _clients[1]));

        /// <summary>A hobo A spawned, dressed and calmed on both machines, as each holds him.</summary>
        private IEnumerator SpawnCalmHobo(System.Action<NetworkObject, NetworkObject> found)
        {
            NetworkObject onA = null, onB = null;
            yield return SpawnFromA("hobo_1_bottle", new Vector3(1.0f, 0.0f, 3.0f), (a, b) => { onA = a; onB = b; });
            onA.GetComponent<SwordsmanBrain>().enabled = false;
            yield return WaitUntil(() => onA.GetComponent<NpcPersona>().Settled && onB.GetComponent<NpcPersona>().Settled, "him to be dressed on both machines");
            found(onA, onB);
        }

        /// <summary>The player's trade window open on him, a brick of theirs against his bottle.</summary>
        private static NpcTalker OfferABrickForHisBottle(NetworkObject player, NetworkObject him)
        {
            Assert.IsTrue(player.GetComponent<Inventory>().AddItem(ThrowingStoneKinds.Brick, 1), "setup: no room for a brick");
            var talker = player.GetComponent<NpcTalker>();
            talker.Talk(him.GetComponent<NpcTalk>());
            talker.StartTrade();
            Assert.IsTrue(talker.PutMine(talker.Mine.IndexOf(ThrowingStoneKinds.Brick)), "setup: the brick would not go in the offer");
            Assert.IsTrue(talker.PutHis(new List<string>(talker.His).IndexOf(GlassBottleKinds.Classic)), "setup: his bottle would not go in the offer");
            return talker;
        }
#endif

        [UnityTest]
        public IEnumerator OverABadLineEveryBlowCountsOnceAndWhatTheAttackerDoesIsSeenInOrder()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            var real = _bOnB.GetComponent<PlayerVitals>();
            var copy = _bOnA.GetComponent<PlayerVitals>();
            real.Roll = () => 1.0f;   // nothing turned aside
            var driver = _aOnA.GetComponent<PlayerAnimationDriver>();
            var copyDriver = _aOnB.GetComponent<PlayerAnimationDriver>();
            List<float> struck = new List<float>(), taken = new List<float>(), numbers = new List<float>();
            List<string> done = new List<string>(), seen = new List<string>();
            real.Damaged += taken.Add;
            copyDriver.RemoteWeaponDrawn += () => seen.Add(PlayerAnimationDriver.WeaponDrawnName);
            copyDriver.RemoteGlinted += () => seen.Add(AttackGlint.StateName);
            ListenForDamage(hit =>
            {
                if (ReferenceEquals(hit.Target, copy)) numbers.Add(hit.Amount);
            });

            SpoilTheLine();
            for (int blow = 1; blow <= 12; blow++)
            {
                done.Add(blow % 3 == 0 ? AttackGlint.StateName : PlayerAnimationDriver.WeaponDrawnName);
                driver.AnnounceState(done[done.Count - 1]);
                struck.Add(blow);
                DamageContext.Strike(copy, blow, _aOnA.transform.position, 0.0f, DamageKind.Physical, 0.0f, null, _aOnA.gameObject);
                yield return new WaitForSeconds(0.15f);
            }
            yield return WaitUntil(() => numbers.Count >= struck.Count && seen.Count >= done.Count, "the last blow's number to come back to A, and the last thing A did to be seen by B");
            yield return new WaitForSeconds(0.5f);
            Assert.That(taken, Is.EqualTo(struck).Within(0.01f), "B did not take each of A's blows once, in order");
            Assert.That(numbers, Is.EqualTo(struck).Within(0.01f), "A's numbers are not what B took");
            Assert.AreEqual(0, _bOnA.GetComponent<NetworkedDamage>().AwaitingAnswers, "a blow's number still waits for B's answer");
            CollectionAssert.AreEqual(done, seen, "B saw what A did out of order, twice or not at all");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        /// <summary>The thrower's two and the other player's copies of them: each goes off once, the copy where the real one did.</summary>
        [UnityTest]
        public IEnumerator OverABadLineTwoGrenadesInTheAirGoOffOnceEachAndInTheSamePlacesForBoth()
        {
#if UNITY_EDITOR
            // (The line's delays are real time and the fuses the game's clock: the two keep pace, or the copies go off long after the count.)
            PaceFramesInRealTime();
            yield return StartTwoPlayers();
            SpoilTheLine();
            var thrower = _aOnA.GetComponent<GrenadeThrower>();
            var hand = new Vector3(0.0f, 1.5f, 30.0f);   // well away from both bodies, near enough for the server to pass it on
            thrower.Throw(thrower.ThrownPrefab, hand, new Vector3(-3.0f, 4.0f, 4.0f));
            yield return new WaitForSeconds(0.4f);
            thrower.Throw(thrower.ThrownPrefab, hand, new Vector3(3.0f, 4.0f, 4.0f));
            var counted = new HashSet<Explosion>();
            var places = new List<Vector3>();
            for (float t = 0.0f; t < GrenadeRules.FuseSeconds + ThrownGrenade.CopyGraceSeconds + 1.0f; t += Time.deltaTime)
            {
                foreach (Explosion explosion in Object.FindObjectsByType<Explosion>(FindObjectsSortMode.None))
                {
                    if (counted.Add(explosion)) places.Add(explosion.transform.position);
                }
                yield return null;
            }
            Assert.AreEqual(4, places.Count, "two grenades on two machines are four explosions");
            foreach (Vector3 place in places)
            {
                Assert.AreEqual(2, places.FindAll(other => Vector3.Distance(place, other) < 0.05f).Count, "one went off somewhere else on the other machine");
            }
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        /// <summary>Both press "take all" on the same body at once, A with room in the bag for one thing only.</summary>
        [UnityTest]
        public IEnumerator OverABadLineABodyTwoPlayersEmptyAtOnceGivesEachThingOnceAndLosesNone()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            yield return StartEnemyNetworks();
            NetworkObject onA = null, onB = null;
            yield return SpawnCalmHobo((a, b) => { onA = a; onB = b; });
            SpoilTheLine();
            onA.GetComponent<PlayerVitals>().TakeDamage(10000.0f);
            CorpseLoot lootOnA = onA.GetComponent<CorpseLoot>(), lootOnB = onB.GetComponent<CorpseLoot>();
            yield return WaitUntil(() => lootOnA.Container != null && lootOnB.Container != null, "his body to be searchable on both machines");
            yield return new WaitForSeconds(1.0f);   // his weapon falls from his hand, and both machines hear that he is without it
            string[] onHim = lootOnA.Container.Items.ToArray();
            CollectionAssert.AreEquivalent(onHim, lootOnB.Container.Items, "setup: the two machines list other things on him");
            Assert.Greater(onHim.Length, 3, "setup: he has next to nothing on him");

            Inventory bagOfA = _aOnA.GetComponent<Inventory>(), bagOfB = _bOnB.GetComponent<Inventory>();
            FullBagPlayTests.Fill(bagOfA, free: 1);
            int Things() => FullBagPlayTests.Things(bagOfA) + FullBagPlayTests.Things(bagOfB) + DroppedItems.Shared.Count;
            int had = Things();
            foreach (string token in onHim)
            {
                lootOnA.Give(token, bagOfA);
                lootOnB.Give(token, bagOfB);
            }
            yield return WaitUntil(() => lootOnA.Container.Items.Count == 0 && lootOnB.Container.Items.Count == 0, "his body to be empty on both machines");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(had + onHim.Length, Things(), "a thing off his body went to both players, or to neither");
#else
            Assert.Ignore("needs the editor to load the networked prefabs.");
            yield break;
#endif
        }

        /// <summary>Both players offer a brick for his last bottle at once; then the one who was refused is still waiting for an answer when he is gone from the session.</summary>
        [UnityTest]
        public IEnumerator OverABadLineATradeIsAnsweredOnceForEachPlayerAndFallsThroughWhenHeIsGone()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            yield return StartEnemyNetworks();
            NetworkObject onA = null, onB = null;
            yield return SpawnCalmHobo((a, b) => { onA = a; onB = b; });
            CarriedLoot carriedOnA = onA.GetComponent<CarriedLoot>(), carriedOnB = onB.GetComponent<CarriedLoot>();
            while (carriedOnA.Count(GlassBottleKinds.Classic) > 1)
            {
                carriedOnA.Spend(GlassBottleKinds.Classic);
            }
            yield return WaitUntil(() => carriedOnB.Count(GlassBottleKinds.Classic) == 1, "B's copy of him to have one bottle left");
            SpoilTheLine();

            NpcTalker ofA = OfferABrickForHisBottle(_aOnA, onA), ofB = OfferABrickForHisBottle(_bOnB, onB);
            ofA.MakeOffer();
            ofB.MakeOffer();
            yield return WaitUntil(() => !ofA.Waiting && !ofB.Waiting, "both to be answered");
            NpcTalker lucky = ofA.Outcome == "Trade accepted" ? ofA : ofB, late = lucky == ofA ? ofB : ofA;
            Assert.AreEqual("Trade accepted", lucky.Outcome, "neither player got his bottle");
            Assert.AreEqual("Trade fell through", late.Outcome, "both players got his last bottle");
            Inventory bagOfLucky = lucky.GetComponent<Inventory>(), bagOfLate = late.GetComponent<Inventory>();
            Assert.IsTrue(bagOfLucky.HasItem(GlassBottleKinds.Classic) && !bagOfLucky.HasItem(ThrowingStoneKinds.Brick), "the bottle and the brick did not change hands");
            Assert.IsTrue(bagOfLate.HasItem(ThrowingStoneKinds.Brick) && !bagOfLate.HasItem(GlassBottleKinds.Classic), "the player refused did not get their brick back");

            late.StartTrade();
            Assert.IsTrue(late.PutMine(late.Mine.IndexOf(ThrowingStoneKinds.Brick)), "setup: the brick would not go in the second offer");
            late.MakeOffer();
            Assert.IsTrue(late.Waiting, "setup: the second offer was not made");
            _server.ServerManager.Objects.Spawned[onA.ObjectId].Despawn();
            yield return WaitUntil(() => !late.Waiting, "the trade to end with him");
            Assert.AreEqual("Trade fell through", late.Outcome);
            Assert.IsTrue(bagOfLate.HasItem(ThrowingStoneKinds.Brick), "the brick went with him");
#else
            Assert.Ignore("needs the editor to load the networked prefabs.");
            yield break;
#endif
        }
    }
}
