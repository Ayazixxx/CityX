using System.Collections;
using System.Linq;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// PLASTIC CUTLERY IN THE HAND (docs/PLASTIC_CUTLERY.md; owner, 2026-12-09: "snap and break after 3 hits are are rendered unusable. it
    /// still stays in your inventory though as \"broken plastic fork/spoon/knife\"", "make them also break after 1 block"): on the game's
    /// own body, the third blow landed snaps it, the blows are remembered while it is put away, one blow stopped by its guard snaps it,
    /// and what is left goes into the bag and cannot be held.
    /// </summary>
    public sealed class PlasticCutleryPlayTests
    {
#if UNITY_EDITOR
        private const string PlayerPath = "Assets/CityX/Character/Player.prefab";

        private GameObject _floor, _body;
        private Inventory _bag;

        [SetUp]
        public void SetUp()
        {
            _floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _floor.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _floor.transform.localScale = new Vector3(40.0f, 1.0f, 40.0f);
            _body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath), Vector3.up * 0.05f, Quaternion.identity);
            if (_body.TryGetComponent(out PlayerInputReader reader))
            {
                reader.enabled = false;
            }
            _bag = _body.GetComponent<Inventory>() ?? _body.AddComponent<Inventory>();
            _bag.ItemPrefabs = ItemRegistry.PlasticCutlery.SelectMany(id => new[] { id, ItemRegistry.BrokenOf(id) })
                .Select(id => new Inventory.ItemPrefabEntry { ItemId = id, Prefab = Prefab(id) }).ToArray();
        }

        /// <summary>"plastic_fork" is Weapons/PlasticFork.prefab (PlasticCutleryBuilder.PrefabPath).</summary>
        private static GameObject Prefab(string itemId)
        {
            string name = string.Concat(itemId.Split('_').Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/" + name + ".prefab");
            Assert.IsNotNull(prefab, $"no {name}.prefab: rebuild the scene");
            return prefab;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_body);
            Object.Destroy(_floor);
            foreach (Rigidbody loose in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (loose.name.EndsWith("(snapped off)")) Object.Destroy(loose.gameObject);
            }
        }

        private SwordWeapon InHand()
        {
            GameObject held = _bag.EquippedInstance(_bag.ActiveWeaponSlot);
            return held != null ? held.GetComponent<SwordWeapon>() : null;
        }

        private int Carried(string itemId) => _bag.Storage.Where(slot => !slot.IsEmpty && slot.ItemId == itemId).Sum(slot => slot.Count);

        [UnityTest]
        public IEnumerator TheThirdBlowSnapsItAndTheBlowsAreRememberedWhileItIsPutAway([ValueSource(typeof(ItemRegistry), nameof(ItemRegistry.PlasticCutlery))] string itemId)
        {
            yield return null;
            Assert.IsTrue(_bag.EquipItemId(itemId, _body), $"the body could not take up a {itemId}");
            SwordWeapon weapon = InHand();
            Assert.IsNotNull(weapon);
            Assert.AreSame(weapon, _body.GetComponent<MeleeAttacker>().EquippedWeapon);

            weapon.RegisterLandedMeleeHit();
            weapon.RegisterLandedMeleeHit();
            yield return null;
            yield return null;
            Assert.IsNotNull(InHand(), "it snapped on its second blow");
            Assert.AreEqual(2, weapon.BlowsLanded);

            // Put away and taken out again, it is no stronger.
            Assert.IsTrue(_bag.UnequipToSlot(_bag.ActiveWeaponSlot, _body));
            yield return null;
            Assert.AreEqual(1, Carried(itemId));
            Assert.IsTrue(_bag.RemoveFromStorage(itemId, 1, out ItemInstanceData kept));
            Assert.IsTrue(kept.HasDurability && kept.Durability == 2, "the bag forgot the blows it had landed");
            Assert.IsTrue(_bag.EquipItemId(itemId, _body, kept));
            weapon = InHand();
            Assert.AreEqual(2, weapon.BlowsLanded);

            weapon.RegisterLandedMeleeHit();
            Assert.IsNotNull(InHand(), "it snapped in the middle of the blow, under whoever was swinging it");
            yield return null;
            yield return null;
            Assert.IsNull(InHand(), "the third blow did not snap it");
            Assert.IsEmpty(_bag.EquippedItemId(_bag.ActiveWeaponSlot) ?? string.Empty, "the hand is not empty");
            Assert.IsNull(_body.GetComponent<MeleeAttacker>().EquippedWeapon, "the body still fights with it");
            Assert.AreEqual(0, Carried(itemId));
            Assert.AreEqual(1, Carried(ItemRegistry.BrokenOf(itemId)), "what is left of it is not in the bag");
            Assert.IsTrue(Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Any(r => r.name.EndsWith("(snapped off)")), "nothing flew off it");

            // And what is left cannot be held.
            Assert.IsFalse(_bag.EquipItemId(ItemRegistry.BrokenOf(itemId), _body), "a snapped one was taken in hand");
            Assert.IsFalse(_bag.EquipsOnPickUp(ItemRegistry.BrokenOf(itemId)));
            Assert.IsNull(InHand());
        }

        [UnityTest]
        public IEnumerator OneBlowStoppedByItsGuardSnapsIt()
        {
            yield return null;
            Assert.IsTrue(_bag.EquipItemId(ItemRegistry.PlasticSpoon, _body));
            var vitals = _body.GetComponent<PlayerVitals>();
            vitals.Roll = () => 1.0f;   // no chance rolls
            bool struck = false;
            vitals.GuardStruck += from => struck = true;
            vitals.BlockDrainsStamina = true;
            vitals.StartBlock();
            ((IDamageable)vitals).ApplyHit(4.0f, _body.transform.position + _body.transform.forward * 1.2f + Vector3.up, 0.0f);
            Assert.IsTrue(struck, "the guard did not meet the blow: the test's own set-up is wrong");
            yield return null;
            yield return null;
            Assert.IsNull(InHand(), "it stopped a blow and did not snap");
            Assert.AreEqual(1, Carried(ItemRegistry.BrokenPlasticSpoon));
        }

        [UnityTest]
        public IEnumerator FreshOnesStackInTheBagAndAUsedOneDoesNot()
        {
            yield return null;
            Assert.IsTrue(_bag.AddItem(ItemRegistry.PlasticKnife, 3));
            Assert.AreEqual(1, _bag.Storage.Count(slot => !slot.IsEmpty), "three fresh plastic knives took more than one slot");
            Assert.IsTrue(_bag.RemoveFromStorage(ItemRegistry.PlasticKnife, 1, out ItemInstanceData fresh));
            Assert.IsTrue(_bag.EquipItemId(ItemRegistry.PlasticKnife, _body, fresh));
            Assert.IsTrue(_bag.UnequipToSlot(_bag.ActiveWeaponSlot, _body), "one never used did not go back");
            Assert.AreEqual(3, Carried(ItemRegistry.PlasticKnife));
            Assert.AreEqual(1, _bag.Storage.Count(slot => !slot.IsEmpty), "one taken out and put back unused no longer stacks with the others");

            // One that has landed a blow keeps to itself: it is nearer snapping than they are.
            Assert.IsTrue(_bag.RemoveFromStorage(ItemRegistry.PlasticKnife, 1, out fresh));
            Assert.IsTrue(_bag.EquipItemId(ItemRegistry.PlasticKnife, _body, fresh));
            InHand().RegisterLandedMeleeHit();
            Assert.IsTrue(_bag.UnequipToSlot(_bag.ActiveWeaponSlot, _body));
            Assert.AreEqual(3, Carried(ItemRegistry.PlasticKnife));
            Assert.AreEqual(2, _bag.Storage.Count(slot => !slot.IsEmpty), "a used plastic knife went back among the fresh ones");
        }
#endif
    }
}
