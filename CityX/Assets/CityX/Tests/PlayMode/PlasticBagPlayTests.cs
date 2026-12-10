using System.Collections;
using CityX.Character;
using CityX.Items;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE PLASTIC BAG PUT ON (docs/PLASTIC_BAG.md; owner, 2026-12-09: "make a plastic bag wearable on head"): on the game's own body,
    /// through its own bag, it goes into the helmet slot and sits on the Head bone about the head's centre, and taken off it is back
    /// in the bag.
    /// </summary>
    public sealed class PlasticBagPlayTests
    {
#if UNITY_EDITOR
        private GameObject _floor, _body;

        [SetUp]
        public void SetUp()
        {
            _floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _floor.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _floor.transform.localScale = new Vector3(40.0f, 1.0f, 40.0f);
            _body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), Vector3.up * 0.05f, Quaternion.identity);
            if (_body.TryGetComponent(out PlayerInputReader reader))
            {
                reader.enabled = false;
            }
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_body);
            Object.Destroy(_floor);
        }

        [UnityTest]
        public IEnumerator ItGoesOverTheHeadAndComesOffIntoTheBag()
        {
            yield return null;
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/PlasticBag.prefab");
            Assert.IsNotNull(prefab, "no PlasticBag.prefab: rebuild the scene");
            var bag = _body.GetComponent<Inventory>() ?? _body.AddComponent<Inventory>();
            bag.ItemPrefabs = new[] { new Inventory.ItemPrefabEntry { ItemId = ItemRegistry.PlasticBag, Prefab = prefab } };

            Assert.IsTrue(bag.PickUp(ItemRegistry.PlasticBag), "the body could not put the bag on");
            yield return null;
            Assert.AreEqual(ItemRegistry.PlasticBag, bag.EquippedItemId(EquipSlots.Helmet));
            GameObject worn = bag.EquippedInstance(EquipSlots.Helmet);
            Assert.IsNotNull(worn);
            Transform head = _body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            Assert.IsTrue(worn.transform.IsChildOf(head), "the bag is not on the head");
            Assert.Less((worn.transform.position - head.position).magnitude, 0.01f, "the bag is not about the head's centre");
            // Nine parts solid and one seen through, and drawn with the solid world, so the cel look's black lines go round it.
            Material film = worn.transform.Find(PlasticBag.ModelName).GetComponent<MeshRenderer>().sharedMaterial;
            Assert.IsTrue(ThinFilm.Is(film), "the bag on the head is not a film: it is solid, or it has no outline");
            Assert.AreEqual(0.9f, film.GetColor("_BaseColor").a, 1e-3f);
            Assert.LessOrEqual(film.renderQueue, (int)UnityEngine.Rendering.RenderQueue.GeometryLast, "the bag is drawn after the black lines");

            Assert.IsTrue(bag.UnequipToSlot(EquipSlots.Helmet, _body));
            yield return null;
            Assert.IsTrue(string.IsNullOrEmpty(bag.EquippedItemId(EquipSlots.Helmet)));
            Assert.IsTrue(bag.HasItem(ItemRegistry.PlasticBag), "taken off, the bag is not in the bag");
        }
#endif
    }
}
