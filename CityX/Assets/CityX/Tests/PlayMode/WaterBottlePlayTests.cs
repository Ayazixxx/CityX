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
    /// WATER DRUNK (docs/PHIZZ_CAN.md "The water bottle"; owner, 2026-12-16: "have the liquid move around inside the bottle like the other liquid bottles
    /// we have made"): on the game's own body its mouth is where the small bottle's is, so the one animation is for it too; the cap comes off, the
    /// water moves and goes down, it heals, and the empty bottle is left in the bag.
    /// </summary>
    public sealed class WaterBottlePlayTests
    {
#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/" + path + ".prefab");

        private static Inventory.ItemPrefabEntry Entry(string itemId) => new Inventory.ItemPrefabEntry { ItemId = itemId, Prefab = Load("Weapons/Cans/" + itemId) };

        [UnityTest]
        public IEnumerator ItsCapComesOffItsWaterMovesAndGoesDownItHealsAndItsEmptyGoesInTheBag()
        {
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(50.0f, 1.0f, 50.0f);
            GameObject body = Object.Instantiate(Load("Character/Player"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            try
            {
                body.GetComponent<PlayerInputReader>().enabled = false;
                if (body.GetComponent<Drinker>() == null)
                {
                    body.AddComponent<Drinker>();
                }
                var inventory = body.GetComponent<Inventory>() ?? body.AddComponent<Inventory>();
                inventory.ItemPrefabs = new[] { Entry(ItemRegistry.PhizzPlasticBottle), Entry(ItemRegistry.WaterBottle), Entry(ItemRegistry.EmptyWaterBottle) };
                Transform Held() => inventory.EquippedInstance(inventory.ActiveWeaponSlot).transform;
                Vector3 MouthFromTheHand(float height) => Held().parent.InverseTransformPoint(Held().TransformPoint(Vector3.up * height * PlasticBottleShape.Scale));

                Assert.IsTrue(inventory.EquipItemId(ItemRegistry.PhizzPlasticBottle, body));
                yield return null;
                Vector3 small = MouthFromTheHand(PlasticBottleShape.Height);
                Assert.IsTrue(inventory.UnequipToSlot(inventory.ActiveWeaponSlot, body), "the small bottle could not be put away");
                yield return null;
                Assert.IsTrue(inventory.EquipItemId(ItemRegistry.WaterBottle, body));
                yield return null;
                Assert.AreEqual(WaterBottle.Wider, Vector3.Distance(small, MouthFromTheHand(WaterBottleShape.Height)), 0.005f,
                    "its mouth is not where the small bottle's is from the hand: the drinking animation would not bring it to the mouth");
                var bottle = Held().GetComponent<WaterBottle>();
                Assert.IsFalse(bottle.CanThrow, "the water bottle can be thrown: it is no weapon");

                Assert.IsTrue(bottle.Drink(), "the click did not begin a drink");
                float lowest = float.MaxValue, steepest = 0.0f;
                bool capOff = false;
                for (float seconds = 0.0f; seconds < Drinker.Seconds + 0.3f; seconds += 1.0f / 60.0f)
                {
                    yield return null;
                    if (bottle == null)
                    {
                        continue;
                    }
                    capOff |= !bottle.Cap.activeSelf;
                    steepest = Mathf.Max(steepest, bottle.Lean.magnitude);
                    if (seconds > Drinker.HealFromSeconds && seconds < Drinker.DrunkBySeconds)
                    {
                        lowest = Mathf.Min(lowest, bottle.Left);
                    }
                }
                Assert.IsTrue(capOff, "the cap never came off");
                Assert.Less(lowest, 0.3f, "the water did not go down as it was drunk");
                Assert.Greater(steepest, 0.02f, "raised to the mouth and tipped, the water in it never moved");
                Assert.AreEqual(WaterBottle.Heal, body.GetComponent<PlayerVitals>().HealingToCome, 0.01f, "it does not heal");
                Assert.AreEqual(1, inventory.CountInStorage(ItemRegistry.EmptyWaterBottle), "its empty bottle is not in the bag");
                Assert.IsNull(inventory.EquippedInstance(inventory.ActiveWeaponSlot), "the hand holds something after it: the empty one is no weapon");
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
