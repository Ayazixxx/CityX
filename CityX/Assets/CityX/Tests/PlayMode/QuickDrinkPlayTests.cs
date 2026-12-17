using System.Collections;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A drink from the hotbar (owner, 2026-11-23: "drinks can be equipped in the hotbar ant it appears and does the drinking animation immediately"):
    /// with a bottle (a weapon) in the hand and two cans in the bag, the key puts the bottle away, takes a can out and drinks it at once; drunk, the hand
    /// has the bottle back and one can is left in the bag.
    /// </summary>
    public sealed class QuickDrinkPlayTests
    {
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        private GameObject _ground;
        private GameObject _body;
        private Inventory _inventory;

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _ground.transform.localScale = new Vector3(50.0f, 1.0f, 50.0f);
            _body = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _body.GetComponent<PlayerInputReader>().enabled = false;
            if (_body.GetComponent<Drinker>() == null)
            {
                _body.AddComponent<Drinker>();
            }
            _inventory = _body.GetComponent<Inventory>() ?? _body.AddComponent<Inventory>();
            _inventory.ItemPrefabs = new[]
            {
                new Inventory.ItemPrefabEntry { ItemId = ItemRegistry.PhizzCan, Prefab = Load("Assets/CityX/Weapons/Cans/phizz_can.prefab") },
                new Inventory.ItemPrefabEntry { ItemId = GlassBottleKinds.Beer, Prefab = Load(GlassBottleKinds.PrefabPath(GlassBottleKinds.Beer)) },
                new Inventory.ItemPrefabEntry { ItemId = ItemRegistry.PhizzBottle, Prefab = Load("Assets/CityX/Weapons/Cans/phizz_bottle.prefab") },
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_body);
            Object.Destroy(_ground);
            foreach (DroppedCan dropped in Object.FindObjectsByType<DroppedCan>(FindObjectsSortMode.None))
            {
                Object.Destroy(dropped.gameObject);
            }
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        /// <summary>Long enough for a drink begun now to be over.</summary>
        private static IEnumerator ADrinksTime()
        {
            for (float seconds = 0.0f; seconds < Drinker.Seconds + 0.3f; seconds += 1.0f / 60.0f)
            {
                yield return null;
            }
        }

        private HeldDrink InHand(string slot) => _inventory.EquippedInstance(slot).GetComponent<HeldDrink>();

        [UnityTest]
        public IEnumerator TheKeyDrinksOneFromTheBagAtOnceAndGivesTheHandBackWhatItHeld()
        {
            var quick = _body.GetComponent<QuickDrink>() ?? _body.AddComponent<QuickDrink>();
            Assert.IsTrue(_inventory.EquipItemId(GlassBottleKinds.Beer, _body));
            Assert.IsTrue(_inventory.AddItem(ItemRegistry.PhizzCan, 2));
            yield return null;

            Assert.IsTrue(quick.Use(ItemRegistry.PhizzCan), "the key did not drink");
            string slot = _inventory.ActiveWeaponSlot;
            Assert.AreEqual(ItemRegistry.PhizzCan, _inventory.EquippedItemId(slot), "the can is not in the hand");
            Assert.IsTrue(_body.GetComponent<Drinker>().Drinking, "the can is not drunk at once");
            Assert.AreEqual(1, _inventory.CountInStorage(GlassBottleKinds.Beer), "the bottle was not put away in the bag");
            Assert.IsFalse(quick.Use(ItemRegistry.PhizzCan), "a second press began a second drink");

            yield return ADrinksTime();
            Assert.AreEqual(GlassBottleKinds.Beer, _inventory.EquippedItemId(slot), "the hand did not get the bottle back");
            Assert.AreEqual(1, _inventory.CountInStorage(ItemRegistry.PhizzCan), "not one can left in the bag");
            Assert.AreEqual(0, _inventory.CountInStorage(GlassBottleKinds.Beer));
        }

        /// <summary>The weapon in hand is the second slot's, the first is empty, and another of its kind lies before it in the bag: it is the very same that comes back, to its slot.</summary>
        [UnityTest]
        public IEnumerator TheVerySameWeaponComesBackToItsOwnSlot()
        {
            var quick = _body.GetComponent<QuickDrink>() ?? _body.AddComponent<QuickDrink>();
            var broken = new ItemInstanceData { HasDurability = true, Durability = (int)BottleWeapon.DurabilityState.Broken };
            Assert.IsTrue(_inventory.EquipItemId(GlassBottleKinds.Beer, _body, broken));
            Assert.IsTrue(_inventory.EquipItemId(GlassBottleKinds.Beer, _body));
            string first = _inventory.ActiveWeaponSlot;
            Assert.IsTrue(_inventory.CycleWeapon(_body));
            string slot = _inventory.ActiveWeaponSlot;
            Assert.IsTrue(_inventory.UnequipToSlot(first, _body), "setup: the broken one would not go in the bag");
            Assert.IsTrue(_inventory.AddItem(ItemRegistry.PhizzCan, 1));
            yield return null;

            Assert.IsTrue(quick.Use(ItemRegistry.PhizzCan), "the key did not drink with the first slot empty");
            Assert.IsTrue(_body.GetComponent<Drinker>().Drinking);
            yield return ADrinksTime();
            Assert.AreEqual(GlassBottleKinds.Beer, _inventory.EquippedItemId(slot), "the bottle did not come back to its slot");
            Assert.AreEqual((int)BottleWeapon.DurabilityState.Intact, _inventory.EquippedInstance(slot).GetComponent<BottleWeapon>().GetInstanceData().Durability,
                "the hand got the broken bottle out of the bag, not the whole one it held");
        }

        /// <summary>One slot free in the bag: the weapon waits in it, and once it is back in the hand the emptied bottle has that slot.</summary>
        [UnityTest]
        public IEnumerator WhatIsLeftGoesInTheRoomTheWeaponLeaves()
        {
            var quick = _body.GetComponent<QuickDrink>() ?? _body.AddComponent<QuickDrink>();
            Assert.IsTrue(_inventory.EquipItemId(GlassBottleKinds.Beer, _body));
            Assert.IsTrue(_inventory.AddItem(ItemRegistry.PhizzBottle, 2));
            for (int i = 1; i < _inventory.Storage.Length - 1; i++)
            {
                _inventory.Storage[i] = new Inventory.StorageSlot { ItemId = ItemRegistry.CombatSword, Count = 1 };
            }
            yield return null;
            Assert.IsTrue(quick.Use(ItemRegistry.PhizzBottle));
            yield return ADrinksTime();
            Assert.AreEqual(GlassBottleKinds.Beer, _inventory.EquippedItemId(_inventory.ActiveWeaponSlot));
            Assert.AreEqual(1, _inventory.CountInStorage(FullBottle.EmptyItemId), "the emptied bottle is not in the slot the weapon left");
        }

        /// <summary>The wheel turned to the other weapon leaves the drink off: the can goes in the bag, the weapon back in its slot.</summary>
        [UnityTest]
        public IEnumerator TurnedAwayFromMidDrinkTheSlotHasItsWeaponBack()
        {
            var quick = _body.GetComponent<QuickDrink>() ?? _body.AddComponent<QuickDrink>();
            Assert.IsTrue(_inventory.EquipItemId(GlassBottleKinds.Beer, _body));
            Assert.IsTrue(_inventory.EquipItemId(GlassBottleKinds.Beer, _body));
            Assert.IsTrue(_inventory.AddItem(ItemRegistry.PhizzCan, 2));
            string slot = _inventory.ActiveWeaponSlot;
            yield return null;
            Assert.IsTrue(quick.Use(ItemRegistry.PhizzCan));
            yield return null;

            Assert.IsTrue(_inventory.CycleWeapon(_body), "setup: the wheel does not turn mid-drink");
            yield return null;
            yield return null;
            Assert.AreEqual(GlassBottleKinds.Beer, _inventory.EquippedItemId(slot), "the can is in the weapon's slot");
            Assert.AreEqual(0, _inventory.CountInStorage(GlassBottleKinds.Beer), "the weapon is left in the bag");
            Assert.AreEqual(2, _inventory.CountInStorage(ItemRegistry.PhizzCan), "the can left off is lost");
            Assert.AreNotEqual(slot, _inventory.ActiveWeaponSlot, "the weapon turned to was put away again");
        }

        /// <summary>The heal comes with the first mouthful: put away before the last and taken out again, one can healed as often as that was done.</summary>
        [UnityTest]
        public IEnumerator ACanPutAwayHalfDrunkDoesNotHealASecondTime()
        {
            var drinker = _body.GetComponent<Drinker>();
            int heals = 0;
            drinker.Healed += () => heals++;
            Assert.IsTrue(_inventory.EquipItemId(ItemRegistry.PhizzCan, _body));
            string slot = _inventory.ActiveWeaponSlot;
            yield return null;
            Assert.IsTrue(InHand(slot).Drink(), "setup: the can could not be drunk");
            for (float seconds = 0.0f; seconds < Drinker.Seconds && heals == 0; seconds += 1.0f / 60.0f)
            {
                yield return null;
            }
            Assert.AreEqual(1, heals, "setup: the drink never healed");

            Assert.IsTrue(_inventory.UnequipToSlot(slot, _body), "setup: it could not be put away");
            Assert.IsTrue(_inventory.RemoveFromStorage(ItemRegistry.PhizzCan, 1, out ItemInstanceData halfDrunk), "setup: it is not in the bag");
            yield return null;
            Assert.IsTrue(_inventory.EquipItemId(ItemRegistry.PhizzCan, _body, halfDrunk));
            yield return null;
            InHand(slot).Drink();
            yield return ADrinksTime();
            Assert.AreEqual(1, heals, "the same can healed twice");
            Assert.IsTrue(string.IsNullOrEmpty(_inventory.EquippedItemId(slot)), "the empty can is still in the hand");
            Assert.AreEqual(0, _inventory.CountInStorage(ItemRegistry.PhizzCan), "the empty can went back to the bag");
        }
    }
}
