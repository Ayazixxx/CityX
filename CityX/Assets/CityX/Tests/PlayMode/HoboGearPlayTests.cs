using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Wearables;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A hobo's weapon and clothes are his to trade, and he uses the best he has (docs/HOBO_TALK.md; owner, 2026-12-02: "make it so hobos outfits and
    /// weapons are in their items list when trading and you can give them new ones and takes their old ones and they will use whatever is strongest as
    /// their primary. and same with clothes"): given a stronger weapon it is in his hand, given trousers for his he wears them, a bottle comes over as
    /// broken as it was, with no weapon left he fights with his fists, and on his body each thing is found once.
    /// </summary>
    public sealed class HoboGearPlayTests
    {
        private const float Dt = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();
        private GameObject _player, _hobo;
        private SwordsmanBrain _brain;
        private CarriedLoot _carried;
        private Inventory _bag;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            foreach (ThrownBottle thrown in Object.FindObjectsByType<ThrownBottle>(FindObjectsSortMode.None))
            {
                Object.Destroy(thrown.gameObject);
            }
        }

        private void SetUp(string hobo, float apart, float armedShare)
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            _made.Add(ground);
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f),
                Quaternion.identity);
            _made.Add(_player);
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerVitals>().InfiniteHealth = true;
            _bag = _player.GetComponent<Inventory>() ?? _player.AddComponent<Inventory>();
            _bag.ItemPrefabs = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>().ItemPrefabs;
            if (_player.GetComponent<NpcTalker>() == null) _player.AddComponent<NpcTalker>();
            _hobo = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Character/Hobos/{hobo}.prefab"),
                new Vector3(0.0f, 0.05f, apart), Quaternion.LookRotation(Vector3.back));
            _made.Add(_hobo);
            _brain = _hobo.GetComponent<SwordsmanBrain>();
            _brain.Seed = 20261203;
            _brain.CalmArmedShare = armedShare;
            _carried = _hobo.GetComponent<CarriedLoot>();
            _hobo.GetComponent<NpcPersona>().Settle(4242);
#endif
        }

        private IEnumerator Run(float seconds)
        {
            var vitals = _player.GetComponent<PlayerVitals>();
            for (float clock = 0.0f; clock < seconds; clock += Dt)
            {
                vitals.TickHitstun(Dt);
                yield return null;
            }
        }

        /// <summary>The weapon's model in his hand, or null.</summary>
        private Component InHand() => _hobo.GetComponentInChildren<ISwordBlade>() as Component;

        private void Trade(string give, string take)
        {
            var talker = _player.GetComponent<NpcTalker>();
            talker.Talk(_hobo.GetComponent<NpcTalk>());
            talker.StartTrade();
            if (give != null)
            {
                Assert.IsTrue(_bag.AddItem(give, 1), $"setup: the bag would not take {give}");
                Assert.IsTrue(talker.PutMine(talker.Mine.IndexOf(give)), $"{give} would not go in the offer");
            }
            if (take != null)
            {
                int at = new List<string>(talker.His).IndexOf(take);
                Assert.GreaterOrEqual(at, 0, $"{take} is not in his items list: {string.Join(", ", talker.His)}");
                Assert.IsTrue(talker.PutHis(at), $"his {take} would not go in the offer");
            }
            talker.MakeOffer();
            Assert.AreEqual("Trade accepted", talker.Outcome);
            talker.Close();
        }

        [UnityTest]
        public IEnumerator HisWeaponAndClothesAreInHisListAndHeUsesTheBestHeIsGiven()
        {
#if UNITY_EDITOR
            SetUp("Hobo_1_Pole", 2.5f, 1.0f);
            yield return Run(0.2f);
            var outfit = _hobo.GetComponent<RandomOutfit>();
            Assert.AreEqual(ItemRegistry.BoStaff, _carried.Items[0], "his weapon is not in his list");
            Assert.Greater(outfit.Worn.Length, 2, "setup: he wears next to nothing");
            foreach (string worn in outfit.Worn)
            {
                Assert.AreEqual(1, _carried.Count(worn), $"his {worn} is not in his list once");
            }
            Assert.IsNotNull(InHand(), "setup: nothing in his hand");

            // The chain: the one weapon that ranks above his pole (MeleeRanking, the tournament's order).
            Trade(ItemRegistry.Chain, null);
            yield return Run(0.1f);
            Assert.AreEqual(ItemRegistry.Chain, _brain.BladeItemId, "given a chain, he kept to his pole");
            Assert.IsNotNull(InHand(), "nothing in his hand after the trade");
            Assert.IsTrue(InHand() is ChainWeapon, "the chain is not in his hand");
            Assert.AreEqual(1, _hobo.GetComponentsInChildren<ISwordBlade>().Length, "he holds two weapons");

            Trade(GlassBottleKinds.Beer, ItemRegistry.Chain);
            yield return Run(0.1f);
            Assert.AreEqual(ItemRegistry.BoStaff, _brain.BladeItemId, "his chain taken again, he did not go back to his pole");
            Assert.IsTrue(_bag.HasItem(ItemRegistry.Chain));

            string trousers = System.Array.Find(outfit.Worn, id => ItemRegistry.TryGet(id, out ItemDefinition item) && item.EquipSlot == EquipSlots.Legs);
            string other = trousers == "khakis" ? "black_jeans" : "khakis";
            Trade(other, trousers);
            yield return Run(0.1f);
            CollectionAssert.Contains(outfit.Worn, other, "given other trousers for his, he does not wear them");
            CollectionAssert.DoesNotContain(outfit.Worn, trousers);
            var garments = new List<string>();
            foreach (SkinnedGarment garment in _hobo.GetComponentsInChildren<SkinnedGarment>()) garments.Add(garment.ItemId);
            CollectionAssert.Contains(garments, other, "the trousers he was given are not on him");
            CollectionAssert.DoesNotContain(garments, trousers, "the trousers taken from him are still on him");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator HisBrokenBottleComesOverBrokenAndWithNoWeaponLeftHeUsesHisFists()
        {
#if UNITY_EDITOR
            SetUp("Hobo_1_Bottle", 2.5f, 1.0f);
            _brain.RollsHowManyBottles = false;
            yield return Run(0.2f);
            string broken = _carried.Items[0];
            Assert.AreEqual(GlassBottleKinds.Classic, ItemToken.IdOf(broken));
            Assert.AreNotEqual(GlassBottleKinds.Classic, broken, "setup: the bottle he fights with is whole");
            Assert.AreEqual(3, _carried.Count(GlassBottleKinds.Classic));

            Trade(null, broken);
            yield return Run(0.1f);
            Inventory.StorageSlot got = System.Array.Find(_bag.Storage, slot => slot.ItemId == GlassBottleKinds.Classic);
            Assert.AreEqual((int)BottleWeapon.DurabilityState.Broken, got.InstanceData.Durability, "his broken bottle was whole in the player's bag");
            Assert.IsNotNull(InHand(), "his broken bottle taken, he has a whole one and nothing in his hand");
            Assert.AreEqual(BottleWeapon.DurabilityState.Intact, ((BottleWeapon)InHand()).State);

            for (int i = 0; i < 3; i++) Trade(null, GlassBottleKinds.Classic);
            yield return Run(0.1f);
            Assert.IsNull(InHand(), "all his bottles taken, he holds one still");
            Assert.IsTrue(_brain.FightsWithFists);

            int hits = 0;
            var vitals = _player.GetComponent<PlayerVitals>();
            vitals.Hit += from => hits++;
            _brain.Target = vitals;
            var fists = _hobo.GetComponent<MeleeAttacker>();
            bool punched = false;
            for (float clock = 0.0f; clock < 15.0f && hits == 0; clock += Dt)
            {
                vitals.TickHitstun(Dt);
                yield return null;
                punched |= fists.IsSwinging;
            }
            Assert.IsTrue(punched, "with no weapon left he never threw a punch");
            Assert.Greater(hits, 0, "his punches never reached a player standing still");

            Trade(ItemRegistry.Machete, null);
            yield return Run(1.5f);   // (a punch under way is finished first)
            Assert.IsNotNull(InHand(), "given a machete in the middle of a fist fight, it is not in his hand");
            Assert.IsFalse(_brain.FightsWithFists);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ABottleBrokenToNothingIsFollowedByTheNextHeHas()
        {
#if UNITY_EDITOR
            SetUp("Hobo_1_Bottle", 8.0f, 1.0f);
            _brain.RollsHowManyBottles = false;
            yield return Run(0.2f);
            Object.Destroy(InHand().gameObject);   // broken to nothing (BottleWeapon takes itself away so)
            yield return Run(0.2f);
            Assert.IsNotNull(InHand(), "his bottle gone, he did not take out the next");
            Assert.AreEqual(BottleWeapon.DurabilityState.Intact, ((BottleWeapon)InHand()).State);
            Assert.AreEqual(GlassBottleKinds.Classic, _carried.Items.Find(token => MeleeRanking.IsWeapon(ItemToken.IdOf(token))), "the gone bottle is still in his list");
            Assert.AreEqual(3, _carried.Count(GlassBottleKinds.Classic), "the one in his hand and two to throw");

            ((BottleWeapon)InHand()).RegisterLandedMeleeHit();   // whole till the first thing it hits
            yield return Run(0.1f);
            Assert.AreEqual(2, _carried.Count(GlassBottleKinds.Classic), "broken in his hand, his list has it whole");
            Assert.IsNotNull(InHand(), "his bottle broke and he put it away");
            Assert.AreEqual(BottleWeapon.DurabilityState.Broken, ((BottleWeapon)InHand()).State, "he swapped the bottle that broke for another");
#else
            yield break;
#endif
        }

        /// <summary>The weapon in his hand falls; everything else is on his body, once each, the weapon not drawn too.</summary>
        [UnityTest]
        public IEnumerator OnHisBodyEachThingIsFoundOnceAndNotTheWeaponThatFell([Values(0.0f, 1.0f)] float armedShare)
        {
#if UNITY_EDITOR
            SetUp("Hobo_2_Machete", 3.0f, armedShare);
            yield return Run(0.2f);
            Trade(ItemRegistry.ButterKnife, null);   // (a weapon he has no use for is only carried)
            yield return Run(0.1f);
            Assert.AreEqual(armedShare >= 1.0f, _brain.WeaponDrawn, "setup");
            var expected = new List<string>(_carried.Items);
            _hobo.GetComponent<PlayerVitals>().TakeDamage(10000.0f);
            yield return null;
            yield return null;
            if (_brain.WeaponDrawn) expected.Remove(ItemRegistry.Machete);
            CollectionAssert.AreEquivalent(expected, _hobo.GetComponent<CorpseLoot>().Container.Items);
            foreach (DroppedItem dropped in Object.FindObjectsByType<DroppedItem>(FindObjectsSortMode.None)) _made.Add(dropped.gameObject);
#else
            yield break;
#endif
        }
    }
}
