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
