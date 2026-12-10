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
    /// TWO LITRES OF PHIZZ DRUNK (docs/PHIZZ_CAN.md "The two-litre PHIZZ"; owner, 2026-12-10: "make a phizz 2 liter plastic bottle
    /// version, make it drinkable with moving liquid and turn into an empty plastic bottle after"): on the game's own body it is held
    /// round its body with its mouth where the small bottle's is (so the one animation brings it to the lips), a click drinks it, its cap
    /// comes off, the drink in it moves and goes down, it heals; it is never thrown; and drunk it leaves its big empty bottle in the
    /// bag, a plastic thing to trade, and nothing in the hand.
    /// </summary>
    public sealed class PhizzTwoLitrePlayTests
    {
#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        [UnityTest]
        public IEnumerator HeldRoundItsBodyDrunkItsDrinkMovesAndGoesDownAndItsEmptyGoesInTheBag()
        {
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(50.0f, 1.0f, 50.0f);
            GameObject body = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            try
            {
                body.GetComponent<PlayerInputReader>().enabled = false;
                if (body.GetComponent<Drinker>() == null)
                {
                    body.AddComponent<Drinker>();
                }
                var inventory = body.GetComponent<Inventory>() ?? body.AddComponent<Inventory>();
                inventory.ItemPrefabs = new[]
                {
                    new Inventory.ItemPrefabEntry { ItemId = ItemRegistry.PhizzPlasticBottle, Prefab = Load("Assets/CityX/Weapons/Cans/phizz_plastic_bottle.prefab") },
                    new Inventory.ItemPrefabEntry { ItemId = ItemRegistry.PlasticBottle, Prefab = Load("Assets/CityX/Weapons/Cans/plastic_bottle.prefab") },
                    new Inventory.ItemPrefabEntry { ItemId = ItemRegistry.PhizzTwoLitre, Prefab = Load("Assets/CityX/Weapons/Cans/phizz_two_litre.prefab") },
                    new Inventory.ItemPrefabEntry { ItemId = ItemRegistry.TwoLitreBottle, Prefab = Load("Assets/CityX/Weapons/Cans/two_litre_bottle.prefab") },
                };
                var vitals = body.GetComponent<PlayerVitals>();

                // The small bottle in the hand: where its mouth is from the hand.
                Assert.IsTrue(inventory.EquipItemId(ItemRegistry.PhizzPlasticBottle, body));
                yield return null;
                Transform small = inventory.EquippedInstance(inventory.ActiveWeaponSlot).transform;
                Vector3 smallMouth = small.parent.InverseTransformPoint(small.TransformPoint(Vector3.up * (PlasticBottleShape.Height * PlasticBottleShape.Scale)));
                Assert.IsTrue(inventory.UnequipToSlot(inventory.ActiveWeaponSlot, body), "the small bottle could not be put away");
                yield return null;

                Assert.IsTrue(inventory.EquipItemId(ItemRegistry.PhizzTwoLitre, body));
                yield return null;
                var bottle = inventory.EquippedInstance(inventory.ActiveWeaponSlot)?.GetComponent<PhizzTwoLitre>();
                Assert.IsNotNull(bottle, "no two-litre bottle in the hand");
                Vector3 mouth = bottle.transform.parent.InverseTransformPoint(bottle.transform.TransformPoint(Vector3.up * (TwoLitreBottleShape.Height * TwoLitreBottleShape.Scale)));
                // Its mouth is where the small bottle's is from the hand, but for how much wider it is (it stands that much further off
                // the palm): the drinking animation brings it to the lips.
                Assert.AreEqual(PhizzTwoLitre.Wider, Vector3.Distance(smallMouth, mouth), 0.01f, "its mouth is not where the small bottle's is from the hand: the drinking animation would not bring it to the lips");
                Assert.Less(PhizzTwoLitre.Wider, 0.1f);
                Assert.AreEqual((TwoLitreBottleShape.LabelRadius - PlasticBottleShape.BodyRadius) * TwoLitreBottleShape.Scale, PhizzTwoLitre.Wider, 0.01f);
                Assert.AreSame(bottle, body.GetComponent<PlayerInputReader>().EquippedDrink, "a click would not reach the bottle");
                Assert.IsFalse(bottle.CanThrow, "the two-litre can be thrown: it is no weapon");
                yield return null;
                Assert.IsFalse(float.IsInfinity(bottle.Level), "a full bottle shows no drink");
                Assert.IsTrue(bottle.Drink(), "the click did not begin a drink");
                float seconds = 0.0f, lowest = float.MaxValue, steepest = 0.0f;
                bool capOff = false;
                while (seconds < Drinker.Seconds + 0.3f)
                {
                    yield return null;
                    seconds += 1.0f / 60.0f;
                    if (bottle != null)
                    {
                        capOff |= !bottle.Cap.activeSelf;
                        steepest = Mathf.Max(steepest, bottle.Lean.magnitude);
                        if (seconds > Drinker.HealFromSeconds && seconds < Drinker.DrunkBySeconds)
                        {
                            lowest = Mathf.Min(lowest, bottle.Left);
                        }
                    }
                }
                Assert.IsTrue(capOff, "the cap never came off");
                Assert.Less(lowest, 0.3f, "the drink did not go down as it was drunk");
                Assert.Greater(steepest, 0.02f, "raised to the mouth and tipped, the drink in it never moved");
                Assert.AreEqual(PhizzTwoLitre.Heal, vitals.HealingToCome, 0.01f, "it does not heal what two litres heal");
                Assert.Greater(PhizzTwoLitre.Heal, PhizzPlasticBottle.Heal, "two litres heal no more than the small bottle");
                Assert.AreEqual(1, inventory.CountInStorage(ItemRegistry.TwoLitreBottle), "its empty bottle is not in the bag");
                Assert.AreEqual(0, inventory.CountInStorage(ItemRegistry.PlasticBottle), "it left the small bottle's empty");
                Assert.IsNull(inventory.EquippedInstance(inventory.ActiveWeaponSlot), "the hand holds something after it: the empty one is no weapon");
                Assert.IsFalse(inventory.EquipItemId(ItemRegistry.TwoLitreBottle, body), "an empty two-litre bottle was taken in hand");
            }
            finally
            {
                Object.Destroy(body);
                Object.Destroy(ground);
                foreach (DroppedCan dropped in Object.FindObjectsByType<DroppedCan>(FindObjectsSortMode.None))
                {
                    Object.Destroy(dropped.gameObject);
                }
                Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            }
        }
#endif
    }
}
