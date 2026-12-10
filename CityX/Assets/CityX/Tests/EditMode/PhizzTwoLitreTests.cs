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
        public void ItIsARealTwoLitresHeightAgainstTheSmallBottleAndAsStoutAsThePicturesWithStraightSides()
        {
            // A real two-litre stands 316 mm against a 20 oz bottle's 222, and is about 2.9 times as tall as it is wide, as the
            // owner's picture of one is (2026-12-10: "figure out how much larger the 2 liter bottle should be in comparison to the
            // 20oz and make it look right"; "use the inca kola image i sent as a guide for shape").
            Assert.AreEqual(PlasticBottleShape.Height * 316.0f / 222.0f, TwoLitreBottleShape.Height, 1e-4f);
            Assert.AreEqual(TwoLitreBottleShape.TallToWide, TwoLitreBottleShape.Height / (TwoLitreBottleShape.BodyRadius * 2.0f), 0.01f);
            Assert.That(TwoLitreBottleShape.TallToWide, Is.InRange(2.5f, 3.0f), "it is not as stout as a two-litre is");
            // Its label is the picture's: from a fifth of the way up to two thirds, nearly half the bottle; and it stands on feet.
            Assert.AreEqual(0.47f, (TwoLitreBottleShape.LabelTo - TwoLitreBottleShape.LabelFrom) / TwoLitreBottleShape.Height, 0.03f);
            Assert.AreEqual(0.0f, TwoLitreBottleShape.CleftAt(TwoLitreBottleShape.BodyRadius * 0.74f, 0.0f, 0.0f), 1e-6f, "it does not stand on its feet");
            Assert.Greater(TwoLitreBottleShape.CleftAt(TwoLitreBottleShape.BodyRadius * 0.74f, 0.0f, Mathf.PI / TwoLitreBottleShape.Feet), 0.005f, "its base is not drawn up between its feet");
            Assert.AreEqual(0.0f, TwoLitreBottleShape.CleftAt(TwoLitreBottleShape.BodyRadius, TwoLitreBottleShape.FootHeight, 0.3f), 1e-6f, "the feet reach up its side");
            Assert.Greater(TwoLitreBottleShape.TimesAsWide, 1.8f, "it is hardly wider than the small bottle");
            Assert.AreEqual(PlasticBottleShape.NeckRadius, TwoLitreBottleShape.NeckRadius, 1e-6f, "the two sizes do not take one cap");
            // The hand is where the small bottle's is, as much higher as the bottle is taller: on the label's band.
            Assert.AreEqual(PlasticBottleShape.RibsFrom + TwoLitreBottleShape.Taller, TwoLitreBottleShape.HandFrom, 1e-6f);
            Assert.GreaterOrEqual(TwoLitreBottleShape.HandFrom, TwoLitreBottleShape.LabelFrom);
            Assert.LessOrEqual(TwoLitreBottleShape.HandTo, TwoLitreBottleShape.LabelTo);
            // No waist (owner: "shouldnt have that skinny part in the middle"): from its foot to its shoulder the wall is nowhere
            // narrower than its body; above, it only narrows, up to the neck.
            float last = -1.0f, widest = 0.0f, above = float.MaxValue;
            foreach (Vector2 point in TwoLitreBottleShape.Profile)
            {
                Assert.GreaterOrEqual(point.y, last - 0.0101f, "the wall doubles back down");
                last = Mathf.Max(last, point.y);
                widest = Mathf.Max(widest, point.x);
                if (point.y >= 0.022f && point.y <= TwoLitreBottleShape.ShoulderFrom)
                {
                    Assert.GreaterOrEqual(point.x, TwoLitreBottleShape.BodyRadius - 1e-6f, $"the body is pinched in at {point.y} m");
                }
                else if (point.y > TwoLitreBottleShape.ShoulderFrom && point.y < 0.2120f + TwoLitreBottleShape.Taller)
                {
                    Assert.LessOrEqual(point.x, above + 1e-6f, "the shoulder widens again on its way to the neck");
                    above = point.x;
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
            Assert.Less(triangles, 4500, "the two-litre is heavier than it need be");
        }
    }
}
