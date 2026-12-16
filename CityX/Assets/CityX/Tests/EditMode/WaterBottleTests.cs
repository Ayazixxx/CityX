using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE WATER BOTTLE (docs/PHIZZ_CAN.md "The water bottle"; owner, 2026-12-16): a drink and its empty, both plastic to a Plastivore; shaped as the
    /// owner's picture, its waist where the hand goes; built with a wall that shows its water and a cap that comes off.
    /// </summary>
    public sealed class WaterBottleTests
    {
        private static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Weapons/Cans/{name}.prefab");

        [Test]
        public void ItIsADrinkAndItsEmptyIsAThingOnlyCarriedAndBothArePlastic()
        {
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.WaterBottle, out ItemDefinition drink));
            Assert.AreEqual(ItemRegistry.DrinkCategory, drink.Category);
            Assert.IsTrue(Hotbar.IsBarItem(ItemRegistry.WaterBottle), "it does not go on the hotbar as the other drinks do");
            CollectionAssert.DoesNotContain(BottleThrower.Throwables, ItemRegistry.WaterBottle);
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.EmptyWaterBottle, out ItemDefinition empty));
            Assert.AreEqual(ItemRegistry.JunkCategory, empty.Category);
            Assert.IsTrue(string.IsNullOrEmpty(empty.EquipSlot), "the empty bottle can be held");
            Assert.IsTrue(ItemRegistry.IsPlastic(ItemRegistry.WaterBottle) && ItemRegistry.IsPlastic(ItemRegistry.EmptyWaterBottle), "a Plastivore would not take it");
        }

        [Test]
        public void ItIsAsStoutAsThePicturesAndItsWaistIsInTheMiddleOfTheHand()
        {
            float tall = WaterBottleShape.Cap[WaterBottleShape.Cap.Length - 1].y;
            Assert.AreEqual(3.32f, tall / (WaterBottleShape.LabelRadius * 2.0f), 0.05f, "it is not as tall for its width as the picture's");
            float handFrom = PlasticBottleShape.RibsFrom + WaterBottleShape.Taller, handTo = PlasticBottleShape.RibsTo + WaterBottleShape.Taller;
            Assert.AreEqual((handFrom + handTo) * 0.5f, WaterBottleShape.WaistAt, 0.01f, "the hand is not round its waist");
            Assert.AreEqual(WaterBottleShape.WaistRadius, BottleMesh.RadiusAt(WaterBottleShape.Profile, WaterBottleShape.WaistAt, 0.008f), 0.001f);
            float last = -1.0f;
            foreach (Vector2 point in WaterBottleShape.Profile)
            {
                Assert.GreaterOrEqual(point.y, last - 0.0081f, "the wall doubles back down");
                Assert.LessOrEqual(point.x, WaterBottleShape.LabelRadius);
                last = Mathf.Max(last, point.y);
            }
            Assert.AreEqual(WaterBottleShape.Height, last, 1e-6f);
        }

        [Test]
        public void ThePrefabsAreABottleThatShowsItsWaterWithACapThatComesOffAndItsEmpty()
        {
            GameObject full = Load("water_bottle"), empty = Load("empty_water_bottle");
            Assert.IsNotNull(full, "no water bottle prefab: rebuild the scene");
            Assert.IsNotNull(empty, "no empty water bottle prefab: rebuild the scene");
            var bottle = full.GetComponent<WaterBottle>();
            Assert.AreEqual(1, bottle.Glass.Length);
            Assert.IsTrue(bottle.Glass[0].sharedMaterial.IsKeywordEnabled("_CITYX_LIQUID"), "its wall does not show the water in it");
            Assert.IsTrue(bottle.Cap != null && bottle.CapPrefab != null && bottle.OpenSound != null, "no cap to come off it, or no sound to it");
            Assert.IsNotNull(full.transform.Find("Print").GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap"), "no label on it");
            Assert.IsNull(empty.GetComponent<HeldDrink>(), "the empty one is a drink");
            Assert.IsNull(empty.transform.Find("Cap"), "the empty one has its cap on");
            Assert.IsFalse(empty.transform.Find("Wall").GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_CITYX_LIQUID"), "the empty one shows water");
            int triangles = 0;
            foreach (MeshFilter filter in full.GetComponentsInChildren<MeshFilter>())
            {
                triangles += filter.sharedMesh.triangles.Length / 3;
            }
            Assert.Less(triangles, 4500, "the water bottle is heavier than it need be");
        }

        [Test]
        public void EveryPlayersBodyHasIt()
        {
            var body = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>();
            Assert.IsNotNull(body.PrefabForItem(ItemRegistry.WaterBottle), "a player's body has no water bottle: rebuild the scene");
            Assert.IsNotNull(body.PrefabForItem(ItemRegistry.EmptyWaterBottle), "a player's body has no empty water bottle: rebuild the scene");
        }
    }
}
