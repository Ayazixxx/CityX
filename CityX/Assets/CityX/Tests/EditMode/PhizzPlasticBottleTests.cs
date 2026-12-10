using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE PLASTIC PHIZZ BOTTLE (docs/PHIZZ_CAN.md; owner, 2026-12-09: "make a plastic bottle version of phizz complete with drinking
    /// animation and moving liquid on the inside. reuse the same opening sound from the glass bottle for now"; "the plastic bottle isnt a
    /// weapon its a bargaining tool you can collect for trading with plastivores"): a drink and no weapon, the glass bottle's size so the
    /// same hands hold and open it, its drink shown in its wall, its label and cap on it, the glass bottle's opening sound; and emptied,
    /// a thing only carried.
    /// </summary>
    public sealed class PhizzPlasticBottleTests
    {
        private const string PrefabPath = "Assets/CityX/Weapons/Cans/phizz_plastic_bottle.prefab";
        private const string EmptyPrefabPath = "Assets/CityX/Weapons/Cans/plastic_bottle.prefab";

        [Test]
        public void ItIsADrinkAndItsEmptyIsAThingOnlyCarried()
        {
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.PhizzPlasticBottle, out ItemDefinition full));
            Assert.AreEqual("PHIZZ Plastic Bottle", full.DisplayName);
            Assert.AreEqual(ItemRegistry.DrinkCategory, full.Category);
            Assert.AreEqual(ItemRegistry.EndlessStack, full.StackSize);
            Assert.IsTrue(Hotbar.IsBarItem(ItemRegistry.PhizzPlasticBottle), "it does not go on the hotbar as the other drinks do");

            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.PlasticBottle, out ItemDefinition empty));
            Assert.AreEqual("Plastic Bottle", empty.DisplayName);
            Assert.AreEqual(ItemRegistry.JunkCategory, empty.Category);
            Assert.IsEmpty(empty.EquipSlot, "the empty plastic bottle can be held: it is no weapon (owner)");
            Assert.Greater(empty.StackSize, 1);
            Assert.IsFalse(MeleeRanking.IsWeapon(ItemRegistry.PlasticBottle));
            CollectionAssert.DoesNotContain(BottleThrower.Throwables, ItemRegistry.PhizzPlasticBottle, "the plastic bottle is thrown: it is no weapon (owner)");
            CollectionAssert.DoesNotContain(BottleThrower.Throwables, ItemRegistry.PlasticBottle);
        }

        [Test]
        public void ItIsTheGlassBottlesSizeSoTheSameHandsHoldAndOpenIt()
        {
            BottleShape glass = BottleShape.For(GlassBottleKinds.Soda);
            Assert.AreEqual(glass.Height, PlasticBottleShape.Height, 1e-4f, "its lip is not where the glass bottle's is: the hand pulls the cap off the air");
            Assert.AreEqual(glass.Scale, PlasticBottleShape.Scale, 1e-5f);
            // Round its ribbed half, where the fist goes, it is no thicker than the glass one.
            Assert.LessOrEqual(PlasticBottleShape.BodyRadius, glass.BodyRadius + 1e-5f);
            float top = 0.0f;
            for (int i = 0; i < PlasticBottleShape.Profile.Length; i++)
            {
                Vector2 point = PlasticBottleShape.Profile[i];
                if (i > 0) Assert.GreaterOrEqual(point.y, PlasticBottleShape.Profile[i - 1].y - 0.004f, "its wall doubles back on itself");
                if (point.y >= PlasticBottleShape.RibsFrom && point.y <= PlasticBottleShape.RibsTo)
                {
                    Assert.LessOrEqual(point.x, PlasticBottleShape.BodyRadius + 1e-5f);
                }
                top = Mathf.Max(top, point.y);
            }
            Assert.AreEqual(PlasticBottleShape.Height, top, 1e-5f);
            Assert.Greater(PlasticBottleShape.Cap[PlasticBottleShape.Cap.Length - 1].y, PlasticBottleShape.Height, "the cap does not cover the lip");
            Assert.Less(PlasticBottleShape.FilledTo, PlasticBottleShape.Height - 0.02f);
            Assert.That(PlasticBottleShape.LabelArcDegrees, Is.InRange(80.0f, 130.0f));
        }

        [Test]
        public void ThePrefabShowsItsDrinkWearsTheLabelAndOpensWithTheGlassBottlesSound()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "no phizz_plastic_bottle.prefab: rebuild the scene (CityMassingSceneBuilder)");
            var bottle = prefab.GetComponent<PhizzPlasticBottle>();
            Assert.IsNotNull(bottle);
            Assert.AreEqual(ItemRegistry.PhizzPlasticBottle, bottle.DrinkItemId);
            Assert.AreEqual(FullBottle.DrinkClip, bottle.Clip, "it is not drunk with the bottle's drinking animation");
            Assert.AreEqual(1, bottle.Glass.Length);
            Assert.IsTrue(bottle.Glass[0].sharedMaterial.IsKeywordEnabled("_CITYX_LIQUID"), "its wall does not show the drink in it");
            Assert.IsNotNull(bottle.Cap);
            Assert.IsNotNull(bottle.CapPrefab);
            Assert.IsNull(bottle.ThrownPrefab, "it has a thrown bottle: it is no weapon (owner)");
            var glass = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Cans/phizz_bottle.prefab").GetComponent<FullBottle>();
            Assert.IsNotNull(bottle.OpenSound);
            Assert.AreSame(glass.OpenSound, bottle.OpenSound, "it does not open with the glass bottle's sound (owner: \"reuse the same opening sound\")");
            Transform print = prefab.transform.Find("Print");
            Assert.IsNotNull(print, "it has no label");
            Assert.AreSame(glass.transform.Find("Print").GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap"),
                print.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap"), "its label is not PHIZZ's");
            int triangles = 0;
            foreach (MeshFilter part in prefab.GetComponentsInChildren<MeshFilter>())
            {
                triangles += part.sharedMesh.triangles.Length / 3;
            }
            Assert.LessOrEqual(triangles, 5000, "a one-handed thing's most");

            var empty = AssetDatabase.LoadAssetAtPath<GameObject>(EmptyPrefabPath);
            Assert.IsNotNull(empty, "no plastic_bottle.prefab: rebuild the scene");
            Assert.IsNull(empty.GetComponent<HeldDrink>(), "the empty bottle is still a drink");
            Assert.IsNull(empty.transform.Find("Cap"), "the empty bottle has its cap on");
            Assert.IsNotNull(empty.transform.Find("Wall"));
            Assert.IsFalse(empty.transform.Find("Wall").GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_CITYX_LIQUID"), "the empty bottle shows a drink");

            var body = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>();
            Assert.IsNotNull(body.PrefabForItem(ItemRegistry.PhizzPlasticBottle), "a player's body has no plastic PHIZZ bottle: rebuild the scene");
            Assert.IsNotNull(body.PrefabForItem(ItemRegistry.PlasticBottle), "a player's body has no empty plastic bottle: rebuild the scene");
            Assert.AreEqual("Junk / In the bag", ItemCards.Describe(ItemRegistry.PlasticBottle, body.PrefabForItem(ItemRegistry.PlasticBottle)).TypeLine);
        }
    }
}
