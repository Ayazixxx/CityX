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
    /// THE PLASTIC PHIZZ BOTTLE DRUNK (docs/PHIZZ_CAN.md; owner, 2026-12-09: "complete with drinking animation and moving liquid on the
    /// inside"; "isnt a weapon its a bargaining tool you can collect"): on the game's own body a click drinks it with the bottle's
    /// animation, its cap comes off, the drink in it moves and goes down, it heals; it is never thrown; and each one drunk leaves an
    /// empty Plastic Bottle in the bag and nothing in the hand.
    /// </summary>
    public sealed class PhizzPlasticBottlePlayTests
    {
#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        [UnityTest]
        public IEnumerator DrunkItsDrinkMovesAndGoesDownItHealsAndItsEmptyGoesInTheBag()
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
                };
                Assert.IsTrue(inventory.AddItem(ItemRegistry.PhizzPlasticBottle, 2));
                Assert.IsTrue(inventory.RemoveFromStorage(ItemRegistry.PhizzPlasticBottle, 1, out ItemInstanceData taken));
                Assert.IsTrue(inventory.EquipItemId(ItemRegistry.PhizzPlasticBottle, body, taken));
                var vitals = body.GetComponent<PlayerVitals>();
                PhizzPlasticBottle Held() => inventory.EquippedInstance(inventory.ActiveWeaponSlot)?.GetComponent<PhizzPlasticBottle>();

                for (int drink = 0; drink < 2; drink++)
                {
                    PhizzPlasticBottle bottle = Held();
                    Assert.IsNotNull(bottle, $"drink {drink + 1}: no plastic bottle in the hand");
                    Assert.AreSame(bottle, body.GetComponent<PlayerInputReader>().EquippedDrink, "a click would not reach the bottle");
                    Assert.IsFalse(bottle.CanThrow, "the plastic bottle can be thrown: it is no weapon (owner)");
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
                    Assert.AreEqual(PhizzPlasticBottle.Heal * (drink + 1), vitals.HealingToCome, 0.01f, "it does not heal as the glass bottle does");
                    Assert.AreEqual(drink + 1, inventory.CountInStorage(ItemRegistry.PlasticBottle), $"drink {drink + 1}: its empty bottle is not in the bag");
                }
                Assert.IsNull(inventory.EquippedInstance(inventory.ActiveWeaponSlot), "the hand holds something after the last bottle: the empty one is no weapon");
                Assert.AreEqual(0, inventory.CountInStorage(ItemRegistry.PhizzPlasticBottle));
                Assert.IsFalse(inventory.EquipItemId(ItemRegistry.PlasticBottle, body), "an empty plastic bottle was taken in hand");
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
