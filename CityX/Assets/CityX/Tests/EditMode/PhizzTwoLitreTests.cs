using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE TWO-LITRE PHIZZ (docs/PHIZZ_CAN.md "The two-litre PHIZZ"; owner, 2026-12-10: "make a phizz 2 liter plastic bottle version,
    /// make it drinkable with moving liquid and turn into an empty plastic bottle after"): a drink and its empty, both plastic to a
    /// Plastivore; a bottle far bigger than the small one with a waist the same hand goes round; built with a wall that shows its drink,
    /// a band, the label, a cap that comes off.
    /// </summary>
    public sealed class PhizzTwoLitreTests
    {
        [Test]
        public void ItIsADrinkAndItsEmptyIsAThingOnlyCarriedAndBothArePlastic()
        {
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.PhizzTwoLitre, out ItemDefinition drink));
            Assert.AreEqual(ItemRegistry.DrinkCategory, drink.Category);
            Assert.AreEqual(EquipSlots.Primary, drink.EquipSlot);
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.TwoLitreBottle, out ItemDefinition empty));
            Assert.AreEqual(ItemRegistry.JunkCategory, empty.Category);
            Assert.IsTrue(string.IsNullOrEmpty(empty.EquipSlot), "the empty bottle can be held");
            Assert.IsTrue(ItemRegistry.IsPlastic(ItemRegistry.PhizzTwoLitre) && ItemRegistry.IsPlastic(ItemRegistry.TwoLitreBottle), "a Plastivore would not take it");
            Assert.AreEqual(PhizzTwoLitre.EmptyItemId, ItemRegistry.TwoLitreBottle);
            Assert.IsTrue(PlastivoreLines.Takes(new[] { ItemRegistry.TwoLitreBottle }, new[] { ItemRegistry.PhizzCan }));
        }

        [Test]
        public void ItIsOneAndAHalfTimesTheSmallBottleEveryWayWithAWaistTheSameHandGoesRound()
        {
            // Two litres is 3.38 times 20 oz (591 ml), and the two bottles are one shape: the cube root, 1.5 times each way (owner,
            // 2026-12-10: "figure out how much larger the 2 liter bottle should be in comparison to the 20oz and make it look right").
            Assert.AreEqual(2000.0f / 591.0f, Mathf.Pow(TwoLitreBottleShape.TimesTheSmall, 3.0f), 0.05f);
            Assert.AreEqual(PlasticBottleShape.Height * TwoLitreBottleShape.TimesTheSmall, TwoLitreBottleShape.Height, 1e-5f);
            Assert.AreEqual(PlasticBottleShape.BodyRadius * TwoLitreBottleShape.TimesTheSmall, TwoLitreBottleShape.BodyRadius, 1e-5f);
            Assert.AreEqual(PlasticBottleShape.NeckRadius, TwoLitreBottleShape.NeckRadius, 1e-6f, "the two sizes do not take one cap");
            Assert.AreEqual(PlasticBottleShape.BodyRadius, TwoLitreBottleShape.WaistRadius, 1e-6f, "the fist closed round the small bottle does not fit its waist");
            // The waist is where the hand is: the small bottle's ribbed half, as much higher as the bottle is taller.
            Assert.AreEqual(PlasticBottleShape.RibsFrom + TwoLitreBottleShape.Taller, TwoLitreBottleShape.WaistFrom, 1e-6f);
            Assert.AreEqual(PlasticBottleShape.RibsTo + TwoLitreBottleShape.Taller, TwoLitreBottleShape.WaistTo, 1e-6f);
            // The wall goes up all the way, never wider than its body, and is at its waist's radius all down the waist.
            float last = -1.0f, widest = 0.0f;
            foreach (Vector2 point in TwoLitreBottleShape.Profile)
            {
                Assert.GreaterOrEqual(point.y, last - 0.0101f, "the wall doubles back down");
                last = Mathf.Max(last, point.y);
                widest = Mathf.Max(widest, point.x);
                if (point.y >= TwoLitreBottleShape.WaistFrom && point.y <= TwoLitreBottleShape.WaistTo)
                {
                    Assert.AreEqual(TwoLitreBottleShape.WaistRadius, point.x, 1e-6f);
                }
            }
            Assert.AreEqual(TwoLitreBottleShape.LabelRadius, widest, 1e-6f);
            Assert.AreEqual(TwoLitreBottleShape.Height, last, 1e-6f);
            Assert.Less(TwoLitreBottleShape.FilledTo, TwoLitreBottleShape.Height);
        }

        [Test]
        public void ThePrefabsAreABottleThatShowsItsDrinkWithACapThatComesOffAndItsEmpty()
        {
            var full = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Cans/phizz_two_litre.prefab");
            var empty = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Cans/two_litre_bottle.prefab");
            Assert.IsNotNull(full, "no two-litre prefab: rebuild the scene");
            Assert.IsNotNull(empty, "no empty two-litre prefab: rebuild the scene");
            var bottle = full.GetComponent<PhizzTwoLitre>();
            Assert.IsNotNull(bottle);
            Assert.AreEqual(1, bottle.Glass.Length);
            Assert.IsTrue(bottle.Glass[0].sharedMaterial.IsKeywordEnabled("_CITYX_LIQUID"), "its wall does not show the drink in it");
            Assert.IsNotNull(bottle.Cap, "no cap on it");
            Assert.IsNotNull(bottle.CapPrefab, "no cap to fall from it");
            Assert.IsNotNull(bottle.OpenSound, "it opens without a sound");
            Assert.IsNotNull(full.transform.Find("Band"), "no label band round it");
            Assert.IsNotNull(full.transform.Find("Print"), "no label on it");
            Assert.IsNull(empty.GetComponent<HeldDrink>(), "the empty one is a drink");
            Assert.IsNull(empty.transform.Find("Cap"), "the empty one has its cap on");
            Assert.IsFalse(empty.transform.Find("Wall").GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_CITYX_LIQUID"), "the empty one shows a drink");
            int triangles = 0;
            foreach (MeshFilter filter in full.GetComponentsInChildren<MeshFilter>())
            {
                triangles += filter.sharedMesh.triangles.Length / 3;
            }
            Assert.Less(triangles, 3500, "the two-litre is heavier than it need be");
        }
    }
}
