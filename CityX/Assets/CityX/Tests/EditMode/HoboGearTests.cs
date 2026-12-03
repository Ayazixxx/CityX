using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// What a hobo wears and fights with, of what he carries (docs/HOBO_TALK.md; owner, 2026-12-02): everything on him is in his list, each thing with
    /// its state; of the clothes the first of each place is worn, of the weapons the strongest is fought with; and a server takes only what can be.
    /// </summary>
    public sealed class HoboGearTests
    {
        private static readonly string BrokenBottle = ItemToken.Write(GlassBottleKinds.Classic, new ItemInstanceData { HasDurability = true, Durability = 1 });

        [Test]
        public void AThingIsItsIdWithItsStateAfterIt()
        {
            Assert.AreEqual(ItemRegistry.Machete, ItemToken.Write(ItemRegistry.Machete));
            Assert.AreEqual(GlassBottleKinds.Classic, ItemToken.Write(GlassBottleKinds.Classic, new ItemInstanceData { HasDurability = true, Durability = 0 }),
                "a whole bottle is told apart from one that never had a state");
            var states = new[]
            {
                new ItemInstanceData { HasDurability = true, Durability = 2 },
                new ItemInstanceData { HasAmmo = true, Magazine = 12, Reserve = 60 },
                new ItemInstanceData { HasContents = true, Contents = 3.25f },
                new ItemInstanceData { DesignId = "0123456789abcdef" },
            };
            foreach (ItemInstanceData state in states)
            {
                string token = ItemToken.Write("thing", state);
                Assert.AreEqual("thing", ItemToken.IdOf(token), token);
                Assert.IsTrue(ItemToken.TryRead(token, out string id, out ItemInstanceData read), token);
                Assert.AreEqual("thing", id);
                Assert.AreEqual(state, read, $"{token} does not read as it was written");
            }
        }

        [Test]
        public void ABrokenBottleIsCalledOne()
        {
            StringAssert.EndsWith("(broken)", ItemToken.NameOf(BrokenBottle));
            StringAssert.DoesNotContain("(", ItemToken.NameOf(GlassBottleKinds.Classic));
            StringAssert.DoesNotContain("~", ItemToken.NameOf(BrokenBottle));
        }

        [Test]
        public void OfHisClothesTheFirstOfEachPlaceIsWorn()
        {
            var items = new List<string> { ItemRegistry.Machete, "khakis", ItemRegistry.TShirt, ItemRegistry.BrownCoat, "black_jeans", ItemRegistry.BlackCoat, "black_t_shirt" };
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, NpcGear.Worn(items), "not the first trousers, shirt and coat");
            items.Remove("khakis");
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, NpcGear.Worn(items), "his trousers taken, he did not put on the others he had");
            Assert.AreEqual("black_jeans", items[3]);
        }

        /// <summary>Owner, 2026-12-01: "make it so hobos wear either parka or hoodie not both".</summary>
        [Test]
        public void AHoodieAndACoatAreNeverWornTogether()
        {
            CollectionAssert.AreEqual(new[] { 0 }, NpcGear.Worn(new[] { HoodieColourways.GreyItemId, ItemRegistry.BrownCoat }));
            CollectionAssert.AreEqual(new[] { 0 }, NpcGear.Worn(new[] { ItemRegistry.BrownCoat, HoodieColourways.GreyItemId }));
        }

        [Test]
        public void TheStrongestWeaponIsFoughtWithAndNoneWhenThereIsNone()
        {
            var items = new List<string> { GlassBottleKinds.Classic, ItemRegistry.BoStaff, "khakis", ItemRegistry.Sledgehammer };
            Assert.AreEqual(3, NpcGear.WeaponOf(items));
            CollectionAssert.AreEqual(new[] { null, null, NpcGear.Wearing, NpcGear.Weapon }, NpcGear.UsesOf(items));
            items.RemoveAt(3);
            Assert.AreEqual(1, NpcGear.WeaponOf(items));
            Assert.AreEqual(-1, NpcGear.WeaponOf(new[] { "khakis", ItemRegistry.AK47 }), "a gun is not swung");
            Assert.AreEqual(0, NpcGear.WeaponOf(new[] { BrokenBottle, GlassBottleKinds.Classic, GlassBottleKinds.Classic }), "his broken bottle is used up before a whole one");
        }

        [Test]
        public void AListIsChangedInPlaceAndSaysSo()
        {
            var body = new GameObject("body");
            var carried = body.AddComponent<CarriedLoot>();
            int told = 0;
            carried.Changed += () => told++;
            carried.Insert(0, GlassBottleKinds.Classic, "khakis");
            carried.Restate(GlassBottleKinds.Classic, BrokenBottle);
            CollectionAssert.AreEqual(new[] { BrokenBottle, "khakis" }, carried.Items);
            Assert.AreEqual(2, told);
            carried.Replace(new[] { BrokenBottle, "khakis" });
            Assert.AreEqual(2, told, "told of a change that was none");
            Assert.IsFalse(carried.Spend(GlassBottleKinds.Classic), "a broken bottle was spent as a whole one");
            Assert.IsTrue(carried.SpendOne(GlassBottleKinds.Classic));
            CollectionAssert.AreEqual(new[] { "khakis" }, carried.Items);
            Object.DestroyImmediate(body);
        }

        [Test]
        public void ABottleWearingInHisHandIsNoNewThing()
        {
            Assert.IsTrue(NetworkedCorpseLoot.CarriesNoMoreThan(new[] { BrokenBottle }, new List<string> { GlassBottleKinds.Classic }));
            Assert.IsFalse(NetworkedCorpseLoot.CarriesNoMoreThan(new[] { BrokenBottle, GlassBottleKinds.Classic }, new List<string> { GlassBottleKinds.Classic }));
        }

        [Test]
        public void TheServerTakesOnlyThingsThereAreInStatesTheyCanBeIn()
        {
            Assert.IsTrue(NetworkedCorpseLoot.IsSane(ItemRegistry.Machete));
            Assert.IsTrue(NetworkedCorpseLoot.IsSane(BrokenBottle));
            foreach (string bad in new[] { null, "", "no_such_thing", ItemRegistry.AK47 + "~a99999,99999", ItemRegistry.AK47 + "~a1", GlassBottleKinds.Classic + "~d-3",
                GlassBottleKinds.Classic + "~d999999", GlassBottleKinds.Classic + "~x1", GlassBottleKinds.Classic + "~", ItemRegistry.TShirt + "~pnot a design/../id" })
            {
                Assert.IsFalse(NetworkedCorpseLoot.IsSane(bad), $"the server would take '{bad}'");
            }
        }

#if UNITY_EDITOR
        /// <summary>A melee weapon not ranked would be left in a hobo's pocket while he boxed.</summary>
        [Test]
        public void EveryWeaponSwungIsRanked()
        {
            var inventory = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>();
            int ranked = 0;
            foreach (Inventory.ItemPrefabEntry entry in inventory.ItemPrefabs)
            {
                bool swung = entry.Prefab != null && entry.Prefab.GetComponent<ISwordBlade>() != null;
                Assert.AreEqual(swung, MeleeRanking.IsWeapon(entry.ItemId), swung ? $"{entry.ItemId} is swung and not in MeleeRanking" : $"{entry.ItemId} is ranked and cannot be swung");
                if (swung) ranked++;
            }
            Assert.Greater(ranked, 12, "setup: hardly any weapon found");
        }
#endif
    }
}
