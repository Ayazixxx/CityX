using System;
using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CityX.Tests
{
    /// <summary>
    /// NOTHING IS LOST WHILE THE SERVER IS ASKED (docs/MULTIPLAYER_MOVEMENT.md, "A bad line"): each thing fitted in the bag when it was asked for, and the
    /// bag was full before the answer came. What is given then, or was refused and comes back, lies in front of the body or takes the place of
    /// something that does; and a furniture window closed before the answer leaves the bag saved as it is. The server is a stand-in here, which
    /// answers when the test says so.
    /// </summary>
    public sealed class FullBagPlayTests
    {
        private sealed class SlowBody : ICorpseLootRelay
        {
            public readonly List<string> Asked = new List<string>();

            public bool IsShared => true;

            public void AskToTake(string token) => Asked.Add(token);
        }

        private sealed class SlowDrops : IDroppedItemRelay
        {
            private long _last = 1L << 32;

            public long NewId() => ++_last;

            public void SendDrop(ItemDrop drop)
            {
            }

            public void RequestTake(long id)
            {
            }
        }

        private sealed class SlowHomes : IHomeRelay
        {
            private readonly Queue<Action<HomeReply>> _waiting = new Queue<Action<HomeReply>>();

            public void Ask(HomeRequest request, Action<HomeReply> answered) => _waiting.Enqueue(answered);

            public void Answer(HomeReply reply) => _waiting.Dequeue()(reply);
        }

        private const string Bed = "furniture_bed", Dresser = "furniture_dresser";

        private static readonly RoomKey Room = new RoomKey(1, 1, HomeRoom.RoomNumber);

        private readonly List<Object> _made = new List<Object>();
        private readonly SlowHomes _homes = new SlowHomes();

        [SetUp]
        public void SetUp()
        {
            DroppedItems.Shared.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            HomeStorage.Close();
            Homes.Relay = null;
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            DroppedItems.Shared.Clear();
            PlaySession.Clear();
        }

#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        /// <summary>A player with a bat in hand (so that a weapon taken goes into the bag) and <paramref name="free"/> storage slots left.</summary>
        private Inventory Player(int free)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _made.Add(ground);
            GameObject player = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _made.Add(player);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var bag = player.GetComponent<Inventory>();
            if (bag == null) bag = player.AddComponent<Inventory>();
            bag.ItemPrefabs = Load("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>().ItemPrefabs;
            Assert.IsTrue(bag.EquipItemId(ItemRegistry.BaseballBat, player), "setup: the bat could not be held");
            Fill(bag, free);
            return bag;
        }

        internal static void Fill(Inventory bag, int free)
        {
            for (int i = 0; i < bag.Storage.Length; i++)
            {
                bag.Storage[i] = i < free ? default : new Inventory.StorageSlot { ItemId = ItemRegistry.Pistol, Count = 1 };
            }
        }

        private GameObject Hobo()
        {
            GameObject hobo = Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_1_Bottle.prefab"), new Vector3(0.0f, 0.05f, 2.5f), Quaternion.LookRotation(Vector3.back));
            _made.Add(hobo);
            hobo.GetComponent<SwordsmanBrain>().enabled = false;
            hobo.GetComponent<NpcPersona>().Settle(4242);
            return hobo;
        }

        /// <summary>How many things are in the bag, worn and held.</summary>
        internal static int Things(Inventory bag)
        {
            int things = 0;
            foreach (BagEntry entry in bag.ToBag())
            {
                things += entry.Count;
            }
            return things;
        }
#endif

        [UnityTest]
        public IEnumerator EverythingTakenOffABodyAtOnceIsInTheBagOrAtThePlayersFeet()
        {
#if UNITY_EDITOR
            Inventory bag = Player(free: 1);
            GameObject hobo = Hobo();
            yield return null;
            yield return null;
            var server = new SlowBody();
            var loot = hobo.GetComponent<CorpseLoot>();
            loot.Relay = server;
            hobo.GetComponent<PlayerVitals>().TakeDamage(10000.0f);
            yield return null;
            foreach (string token in loot.Container.Items.ToArray())
            {
                loot.Give(token, bag);   // as "take all" asks
            }
            Assert.Greater(server.Asked.Count, 2, "setup: he has next to nothing on him");
            int had = Things(bag), lying = DroppedItems.Shared.Count;
            foreach (string token in server.Asked)
            {
                loot.Taken(token, byThisMachine: true);
            }
            Assert.Greater(DroppedItems.Shared.Count, lying, "setup: everything fitted");
            Assert.AreEqual(had + server.Asked.Count, Things(bag) + DroppedItems.Shared.Count - lying, "something the server gave is nowhere");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        /// <summary>A pair of pistols in hand makes way as a whole, or not at all: a weapon, or a shield, that would send back more than the bag takes.</summary>
        [UnityTest]
        public IEnumerator WhatWouldSendAPairOfPistolsBackToAFullBagLeavesEverythingAsItWas()
        {
#if UNITY_EDITOR
            Inventory bag = Player(free: 1);
            PlayerSkills.On(bag.gameObject).LearnEverything();
            yield return null;
            Assert.IsTrue(bag.UnequipToSlot(Inventory.PrimarySlot, bag.gameObject), "setup: the bat stayed in hand");
            foreach (string weapon in new[] { ItemRegistry.Pistol, ItemRegistry.Pistol, ItemRegistry.Machete })
            {
                Assert.IsTrue(bag.EquipItemId(weapon, bag.gameObject), $"setup: {weapon}");
            }
            Assert.AreEqual(ItemRegistry.Pistol, bag.PairedItemId(Inventory.PrimarySlot), "setup: no pair in hand");

            // Clicked in the full bag, it leaves its slot: room for one of the two pistols.
            bag.Storage[3] = default;
            int had = Things(bag);
            Assert.IsFalse(bag.EquipItemId(ItemRegistry.AK47, bag.gameObject), "a pair went into one slot");
            Assert.AreEqual(had, Things(bag));
            Assert.AreEqual(ItemRegistry.Pistol, bag.PairedItemId(Inventory.PrimarySlot), "refused, and the left pistol is out of the hand all the same");

            // Off the street, with no room at all: it stays lying there.
            bag.Storage[3] = new Inventory.StorageSlot { ItemId = ItemRegistry.Pistol, Count = 1 };
            DroppedItem shield = DroppedItems.Shared.Drop(
                new ItemDrop { ItemId = ItemRegistry.RoundShield, Position = Vector3.up, Rotation = Quaternion.identity }, shared: false);
            Assert.IsFalse(DroppedItems.Shared.Take(shield.Id, bag), "taken with no room for the pistol it drives out");
            Assert.IsTrue(DroppedItems.Shared.Has(shield.Id), "the shield is nowhere");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator OfTwoThingsPickedUpAtOnceWithRoomForOneTheOtherIsSetDownAgain()
        {
#if UNITY_EDITOR
            Inventory bag = Player(free: 1);
            yield return null;
            var lying = new DroppedItems { Relay = new SlowDrops() };
            try
            {
                long machete = lying.Drop(new ItemDrop { ItemId = ItemRegistry.Machete, Position = Vector3.up, Rotation = Quaternion.identity }, shared: true).Id;
                long plank = lying.Drop(new ItemDrop { ItemId = ItemRegistry.WoodPlank, Position = Vector3.up, Rotation = Quaternion.identity }, shared: true).Id;
                Assert.IsTrue(lying.Take(machete, bag) && lying.Take(plank, bag), "setup: they could not be asked for");
                lying.Taken(machete, byThisMachine: true);
                lying.Taken(plank, byThisMachine: true);
                Assert.IsTrue(bag.HasItem(ItemRegistry.Machete));
                Assert.AreEqual(1, DroppedItems.Shared.Count, "the plank is nowhere");
                foreach (DroppedItem item in DroppedItems.Shared.Shown)
                {
                    Assert.AreEqual(ItemRegistry.WoodPlank, item.ItemId);
                }
            }
            finally
            {
                lying.Clear();
            }
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        /// <summary>Not only in a session: one of a stack given leaves its slot full.</summary>
        [UnityTest]
        public IEnumerator AThingTradedForOneOfAStackWithTheBagFullLiesAtThePlayersFeet()
        {
#if UNITY_EDITOR
            Inventory bag = Player(free: 0);
            bag.Storage[0] = new Inventory.StorageSlot { ItemId = ItemRegistry.Grenade, Count = 3 };
            GameObject hobo = Hobo();
            var talker = bag.GetComponent<NpcTalker>();
            if (talker == null) talker = bag.gameObject.AddComponent<NpcTalker>();
            yield return null;
            yield return null;
            talker.Talk(hobo.GetComponent<NpcTalk>());
            talker.StartTrade();
            Assert.IsTrue(talker.PutMine(talker.Mine.IndexOf(ItemRegistry.Grenade)), "setup: the grenade would not go in the offer");
            Assert.IsTrue(talker.PutHis(new List<string>(talker.His).IndexOf(GlassBottleKinds.Classic)), "setup: his bottle would not go in the offer");
            talker.MakeOffer();
            Assert.AreEqual("Trade accepted", talker.Outcome);
            Assert.AreEqual(2, bag.CountInStorage(ItemRegistry.Grenade));
            Assert.AreEqual(1, DroppedItems.Shared.Count, "the bottle is nowhere");
            talker.Close();
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator FurnitureGivenOrComingBackToAFullBagTakesThePlaceOfAThingThatCanLieInTheStreet()
        {
#if UNITY_EDITOR
            Inventory bag = Player(free: 1);
            yield return null;
            Homes.Relay = _homes;
            Homes.TakeUp(bag, HomeAsk.TakeFound, Room, 0, Bed);
            Assert.IsTrue(bag.AddItem(ItemRegistry.Machete, 1), "setup: the last slot");
            _homes.Answer(new HomeReply { Ok = true, Given = new BagEntry { ItemId = Bed } });
            Assert.IsTrue(bag.HasItem(Bed), "the bed the server gave is nowhere");
            Assert.AreEqual(1, DroppedItems.Shared.Count, "nothing was set down to make room for it");

            // Put into a dresser, refused, and the slot it left is taken by then.
            Open(bag);
            int had = Things(bag);
            HomeStorage.Current.Pick(true, Array.FindIndex(bag.Storage, slot => slot.ItemId == Bed));
            HomeStorage.Current.Move();
            Assert.IsTrue(bag.AddItem(ItemRegistry.WoodPlank, 1), "setup: the slot it left");
            _homes.Answer(HomeReply.No(string.Empty));
            Assert.IsTrue(bag.HasItem(Bed), "the refused bed did not come back");
            Assert.AreEqual(had + 1, Things(bag) + DroppedItems.Shared.Count - 1);
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AFurnitureWindowClosedBeforeTheAnswerLeavesTheBagSavedWithWhatWasTaken()
        {
#if UNITY_EDITOR
            CharacterSave character = CharacterSave.Create("Tester", Color.white);
            LocalServer.Database.For(PlayerKey.Local).Add(character);
            PlaySession.Begin(character, isNew: false);
            Inventory bag = Player(free: 1);
            yield return null;
            yield return null;
            Assert.IsNotNull(CharacterIdentity.Ours, "setup: the body is not the character's");
            Fill(bag, free: 1);   // (the character's own bag, an empty one, was put on it)
            Homes.Relay = _homes;
            Open(bag, new BagEntry { ItemId = ItemRegistry.TShirt });
            HomeStorage.Current.Pick(false, 0);
            HomeStorage.Current.Move();
            HomeStorage.Close();
            _homes.Answer(new HomeReply { Ok = true, Given = new BagEntry { ItemId = ItemRegistry.TShirt } });
            Assert.IsTrue(bag.HasItem(ItemRegistry.TShirt));
            Assert.IsTrue(character.Bag.Exists(entry => entry.ItemId == ItemRegistry.TShirt), "the server's dresser is without the shirt, and so is the saved bag: a crash now loses it");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        private void Open(Inventory bag, params BagEntry[] stored)
        {
            var thing = new GameObject("Dresser");
            _made.Add(thing);
            HomeStorage.Open(bag, thing.transform, Room, 0, Dresser);
            _homes.Answer(new HomeReply { Ok = true, Stored = new List<BagEntry>(stored) });
            Assert.IsNotNull(HomeStorage.Current, "setup: the dresser did not open");
        }
    }
}
