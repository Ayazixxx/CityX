using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Talking to the hobos, trading with them and their random outfits (docs/HOBO_TALK.md; owner, 2026-11-27): the owner's lines all there; a
    /// hobo's story is one for him, kept, and the same wherever his persona is made; his outfit picked a slot at a time from all the hobos'
    /// clothes, the hood up only on the bald one; a trade put together and taken apart item by item; every hobo prefab, networked copy too,
    /// dressed at random, talking, and trading through the server.
    /// </summary>
    public sealed class HoboTalkTests
    {
        [Test]
        public void TheOwnersLinesAreAllThere()
        {
            Assert.AreEqual(22, HoboLines.Greetings.Length, "a greeting is missing");
            Assert.AreEqual(20, HoboLines.Stories.Length, "a story is missing");
            Assert.Contains("My dawg I know you got some space meth on you lemme get some.", HoboLines.Greetings);
            Assert.Contains("That is none of your concern.", HoboLines.Stories);
        }

        [Test]
        public void AHobosStoryIsHisAloneAndTheSameEveryTimeAndHobosHaveManyStories()
        {
            var told = new HashSet<string>();
            for (int id = 1; id <= 60; id++)
            {
                int seed = NpcPersona.Mix(id, 0x2c1b3c6d);
                Assert.AreEqual(HoboLines.StoryOf(seed), HoboLines.StoryOf(seed), "the same hobo told another story");
                told.Add(HoboLines.StoryOf(seed));
            }
            Assert.Greater(told.Count, 12, "sixty hobos tell hardly any different stories");
        }

        [Test]
        public void GreetingsComeAtRandom()
        {
            var random = new System.Random(7);
            var heard = new HashSet<string>();
            for (int i = 0; i < 100; i++)
            {
                heard.Add(HoboLines.AnyGreeting(random));
            }
            Assert.Greater(heard.Count, 12);
        }

        private static readonly RandomOutfit.Slot[] Slots =
        {
            new RandomOutfit.Slot { Key = "gloves", Options = new[] { "black_fingerless_gloves" } },
            new RandomOutfit.Slot { Key = "top", Options = new[] { "black_t_shirt", "t_shirt", "" } },
            new RandomOutfit.Slot { Key = "coat", Options = new[] { ItemRegistry.GreenFurHoodedParka, ItemRegistry.BrownCoat, ItemRegistry.BlackCoat } },
            new RandomOutfit.Slot { Key = "legs", Options = new[] { "black_jeans", "khakis", "grey_jeans" } },
            new RandomOutfit.Slot { Key = "shoes", Options = new[] { "bw_sneakers", "black_sneakers" } },
        };

        /// <summary>Owner, 2026-12-01: "make it so hobos wear either parka or hoodie not both".</summary>
        [Test]
        public void AHoboInAHoodieWearsNoCoatOverIt()
        {
            RandomOutfit.Slot[] slots =
            {
                new RandomOutfit.Slot { Key = "top", Options = new[] { HoodieColourways.GreyItemId, HoodieColourways.BlackItemId, "t_shirt" } },
                new RandomOutfit.Slot { Key = "coat", Options = new[] { ItemRegistry.GreenFurHoodedParka, ItemRegistry.BrownCoat, ItemRegistry.BlackCoat } },
            };
            int hoodies = 0, coats = 0;
            for (int seed = 1; seed < 400; seed++)
            {
                string[] worn = RandomOutfit.Choose(slots, NpcPersona.Mix(seed, 1));
                bool hoodie = System.Array.Exists(worn, id => id.EndsWith("_hoodie"));
                bool coat = System.Array.Exists(worn, ItemRegistry.IsCoat);
                Assert.IsFalse(hoodie && coat, "a hobo wears a coat over his hoodie: " + string.Join(", ", worn));
                if (hoodie) hoodies++;
                if (coat) coats++;
            }
            Assert.Greater(hoodies, 0, "no hobo wears a hoodie");
            Assert.Greater(coats, 0, "no hobo wears a coat");
        }

        [Test]
        public void AnOutfitIsOneOfEachSlotsChoicesAndVariesFromHoboToHobo()
        {
            var outfits = new HashSet<string>();
            int shirtless = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                string[] worn = RandomOutfit.Choose(Slots, NpcPersona.Mix(seed, 1));
                CollectionAssert.AreEqual(worn, RandomOutfit.Choose(Slots, NpcPersona.Mix(seed, 1)), "the same persona dressed differently");
                Assert.Contains("black_fingerless_gloves", worn);
                foreach (RandomOutfit.Slot slot in Slots)
                {
                    int inThisSlot = System.Array.FindAll(worn, id => System.Array.IndexOf(slot.Options, id) >= 0).Length;
                    Assert.LessOrEqual(inThisSlot, 1, slot.Key + " has two things in it");
                }
                if (!System.Array.Exists(worn, id => id == "black_t_shirt" || id == "t_shirt"))
                {
                    shirtless++;
                }
                outfits.Add(string.Join(",", worn));
            }
            Assert.Greater(outfits.Count, 30, "hardly any different outfits");
            Assert.Greater(shirtless, 20, "nobody goes without a shirt, as hobo4 does");
        }

        /// <summary>Owner: "only the bald guy can have the hood on version of the browncoat or blackcoat".</summary>
        [Test]
        public void OnlyTheBaldLookWearsAHoodUpAndOnlyInTheBrownOrBlackCoat()
        {
            int up = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                Assert.IsFalse(RandomOutfit.HoodUpFor(seed, false, new[] { ItemRegistry.BrownCoat }), "a haired hobo has his hood up");
                Assert.IsFalse(RandomOutfit.HoodUpFor(seed, true, new[] { ItemRegistry.GreenFurHoodedParka }), "the parka's hood went up");
                up += RandomOutfit.HoodUpFor(seed, true, new[] { ItemRegistry.BlackCoat }) ? 1 : 0;
            }
            Assert.That(up, Is.InRange(50, 150), "the bald hobo's hood is not up some of the time");
        }

        /// <summary>A box of rounds is one tile, so what lies behind it in the bag has a tile too; and all that is offered is on a tile to take back.</summary>
        [Test]
        public void AStackIsOneTileOfTheTradeAndNothingIsOfferedWithoutOne()
        {
            var mine = new List<string>();
            for (int i = 0; i < TradeOffer.MostASide + 1; i++) mine.Add("rounds");
            mine.Add("bat");
            List<TradeOffer.Stack> tiles = TradeOffer.Stacks(mine);
            Assert.AreEqual(2, tiles.Count, "the rounds fill the window");
            Assert.AreEqual("bat", tiles[1].Token);

            var offer = new TradeOffer();
            Assert.IsTrue(offer.Put(mine, tiles[1].First, true), "the bat behind the rounds cannot be offered");
            Assert.IsTrue(offer.Put(mine, tiles[0].First, true));
            Assert.IsTrue(offer.Put(mine, 0, true));
            tiles = TradeOffer.Stacks(offer.Yours);
            Assert.AreEqual(2, tiles[1].Count, "two rounds offered are not one tile of two");
            Assert.IsTrue(offer.TakeBack(tiles[1].First, true));
            CollectionAssert.AreEquivalent(new[] { "bat", "rounds" }, offer.Yours);

            offer.Clear();
            var kinds = new List<string>();
            for (int i = 0; i <= TradeOffer.MostKindsASide; i++) kinds.Add("kind" + i);
            for (int i = 0; i < TradeOffer.MostKindsASide; i++) Assert.IsTrue(offer.Put(kinds, 0, true));
            Assert.IsFalse(offer.Put(kinds, 0, true), "a thing went in the offer with no tile to show it");
            Assert.IsTrue(TradeOffer.Stacks(new[] { "shirt", "shirt" }, new[] { "wearing", null }).Count == 2, "the shirt he wears and his spare one are one tile");
        }

        [Test]
        public void ATradeIsPutTogetherItemByItemAndTakenApartAgain()
        {
            var offer = new TradeOffer();
            var mine = new List<string> { "brick", "brick", "rock" };
            var his = new List<string> { "glass_bottle" };
            Assert.IsTrue(offer.Put(mine, 0, true));
            Assert.IsTrue(offer.Put(mine, 0, true));
            CollectionAssert.AreEqual(new[] { "rock" }, TradeOffer.NotOffered(mine, offer.Yours), "an offered brick still shows in the bag");
            Assert.IsTrue(offer.Put(his, 0, false));
            Assert.IsFalse(offer.Put(his, 0, false), "he gave a bottle he does not have");
            Assert.IsTrue(offer.TakeBack(1, true));
            CollectionAssert.AreEqual(new[] { "brick" }, offer.Yours);
            offer.KeepTo(new List<string> { "rock" }, his);
            Assert.IsEmpty(offer.Yours, "an item no longer in the bag stayed in the offer");

            CollectionAssert.AreEquivalent(new[] { "glass_bottle", "brick" }, TradeOffer.After(new List<string> { "glass_bottle", "rock" }, new[] { "rock" }, new[] { "brick" }));
            Assert.IsNull(TradeOffer.After(new List<string> { "rock" }, new[] { "glass_bottle" }, new string[0]), "a trade for what he lacked went through");
        }

#if UNITY_EDITOR
        [Test]
        public void EveryHoboIsDressedAtRandomTalksAndTradesThroughTheServer()
        {
            for (int look = 0; look < HoboKinds.Looks.Length; look++)
            {
                for (int weapon = 0; weapon < HoboKinds.Weapons.Length; weapon++)
                {
                    string name = HoboKinds.PrefabNameOf(look, weapon);
                    foreach (string path in new[] { $"Assets/CityX/Character/Hobos/{name}.prefab", $"Assets/CityX/Character/Hobos/Networked{name}.prefab" })
                    {
                        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        Assert.IsNotNull(prefab, $"no {path} -- rebuild the massing scene");
                        var outfit = prefab.GetComponent<RandomOutfit>();
                        Assert.IsNotNull(outfit, path + " is not dressed at random");
                        Assert.IsEmpty(prefab.GetComponent<SwordsmanBrain>().Wearing, path + " still wears his own look's clothes over the random ones");
                        Assert.GreaterOrEqual(outfit.Slots.Length, 5, path + ": a slot of the hobos' clothes is missing");
                        Assert.AreEqual(outfit.ItemIds.Length, outfit.Prefabs.Length);
                        foreach (GameObject piece in outfit.Prefabs)
                        {
                            Assert.IsNotNull(piece, path + ": a piece of clothing has no prefab");
                        }
                        // The hoodies are in the shirt slot's rotation, every colourway but the white (owner, 2026-12-01).
                        RandomOutfit.Slot shirt = System.Array.Find(outfit.Slots, slot => slot.Key == EquipSlots.Torso);
                        Assert.IsNotNull(shirt.Options, path + " has no shirt slot");
                        foreach (ItemColourway hoodie in HoodieColourways.All)
                        {
                            bool white = hoodie.ItemId == HoodieColourways.WhiteItemId;
                            Assert.AreEqual(!white, System.Array.IndexOf(shirt.Options, hoodie.ItemId) >= 0,
                                $"{path}: the {hoodie.ItemId} is {(white ? "" : "not ")}among what he may wear");
                            Assert.AreEqual(!white, System.Array.IndexOf(outfit.ItemIds, hoodie.ItemId) >= 0, $"{path}: the {hoodie.ItemId}'s prefab");
                        }
                        bool bald = look == 2;   // brack guy, the third look (NpcLooks/BrackGuy.json: no hair)
                        Assert.AreEqual(bald, outfit.MayHoodUp, path + ": only the bald look may wear a hood up");
                        Assert.IsNotNull(prefab.GetComponent<NpcTalk>(), path + " does not talk");
                        Assert.IsNotNull(prefab.GetComponent<NpcPersona>());
                        if (path.Contains("Networked"))
                        {
                            Assert.IsNotNull(prefab.GetComponent<NetworkedCorpseLoot>(), path + ": his trades do not go through the server");
                        }
                    }
                }
            }
        }
#endif
    }
}
