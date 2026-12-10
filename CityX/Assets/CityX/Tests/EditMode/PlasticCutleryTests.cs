using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using CityX.WeaponsEditor;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// PLASTIC CUTLERY (docs/PLASTIC_CUTLERY.md; owner, 2026-12-09: "basic plastic cutlery as usable weapons that snap and break after 3 hits
    /// ... it still stays in your inventory though as \"broken plastic fork/spoon/knife\" ... very low damage like the butter knife but slightly
    /// less"): what the three are and what each leaves, as the registry, their prefabs, their cards and another player's copy have them.
    /// </summary>
    public sealed class PlasticCutleryTests
    {
        private static SwordWeapon Whole(string itemId)
        {
            GameObject prefab = PlasticCutleryBuilder.Prefab(itemId);
            Assert.IsNotNull(prefab, $"no prefab for {itemId}: rebuild the scene");
            return prefab.GetComponent<SwordWeapon>();
        }

        [Test]
        public void EachIsAWeakKnifeThatSnapsAndLeavesAThingOnlyCarried()
        {
            Assert.Less(KnifeRules.PlasticDamage, KnifeRules.DullDamage, "plastic hits as hard as the butter knife");
            Assert.Greater(KnifeRules.PlasticDamage, 0.0f);
            Assert.AreEqual(3, KnifeRules.PlasticBlows);
            Assert.AreEqual(3, ItemRegistry.PlasticCutlery.Length);
            foreach (string itemId in ItemRegistry.PlasticCutlery)
            {
                Assert.IsTrue(ItemRegistry.TryGet(itemId, out ItemDefinition whole));
                Assert.AreEqual("weapon", whole.Category);
                Assert.AreEqual(EquipSlots.Primary, whole.EquipSlot);
                Assert.AreEqual(Rarity.Common, ItemRarity.Of(itemId));
                Assert.AreSame(DuelistStyle.Knife, DuelistStyle.ForWeapon(itemId));

                string brokenId = ItemRegistry.BrokenOf(itemId);
                Assert.IsTrue(ItemRegistry.TryGet(brokenId, out ItemDefinition broken), $"{whole.DisplayName} leaves nothing");
                Assert.AreEqual("Broken " + whole.DisplayName, broken.DisplayName);
                Assert.AreEqual(ItemRegistry.JunkCategory, broken.Category);
                Assert.IsEmpty(broken.EquipSlot, $"{broken.DisplayName} can be held");
                Assert.Greater(broken.StackSize, 1, "snapped ones do not stack: they are for trading");
                Assert.IsNull(ItemRegistry.BrokenOf(brokenId));
            }
            Assert.IsNull(ItemRegistry.BrokenOf(ItemRegistry.ButterKnife), "the butter knife snaps");
        }

        [Test]
        public void TheirPrefabsAreBrittlePlasticKnivesAndTheSnappedOnesAreModelsAlone()
        {
            foreach (string itemId in ItemRegistry.PlasticCutlery)
            {
                SwordWeapon weapon = Whole(itemId);
                Assert.IsNotNull(weapon, $"{itemId}'s prefab is no weapon");
                Assert.AreEqual(itemId, weapon.ItemId);
                Assert.IsTrue(weapon.IsOneHanded && weapon.IsKnife && weapon.Dull && weapon.Plastic);
                Assert.AreEqual(KnifeRules.PlasticDamage, weapon.GetMeleeDamage(), 1e-5f);
                Assert.IsTrue(weapon.IsBrittle);
                Assert.AreEqual(KnifeRules.PlasticBlows, weapon.BlowsToSnap);
                Assert.AreEqual(ItemRegistry.BrokenOf(itemId), weapon.BrokenItemId);
                Assert.IsNotNull(weapon.SnapsOff, $"{itemId}: nothing flies off when it snaps");
                Assert.IsTrue(weapon.SnapsOff.IsChildOf(weapon.transform));
                Assert.IsNotNull(weapon.SnapsOff.GetComponent<MeshFilter>().sharedMesh);
                // Its head reaches up from the fist, its handle down through it.
                Bounds head = weapon.SnapsOff.GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.Greater(head.max.y, 0.07f);
                Assert.GreaterOrEqual(head.min.y, -1e-4f);

                GameObject snapped = PlasticCutleryBuilder.Prefab(ItemRegistry.BrokenOf(itemId));
                Assert.IsNotNull(snapped, $"no prefab for the snapped {itemId}: rebuild the scene");
                Assert.IsNull(snapped.GetComponent<SwordWeapon>(), "a snapped one is still a weapon");
                Assert.AreEqual(2, snapped.GetComponentsInChildren<MeshRenderer>().Length, "a snapped one is its handle and a stub");
            }
            Assert.IsFalse(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/ButterKnife.prefab").GetComponent<SwordWeapon>().IsBrittle);
        }

        [Test]
        public void AnotherPlayersCopyAndTheBagKnowAllSixAndTheirCardsSayWhatTheyAre()
        {
            var body = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>();
            foreach (string itemId in ItemRegistry.PlasticCutlery)
            {
                string brokenId = ItemRegistry.BrokenOf(itemId);
                Assert.IsNotNull(body.PrefabForItem(itemId), $"a player's body has no {itemId}: rebuild the scene");
                Assert.IsNotNull(body.PrefabForItem(brokenId), $"a player's body has no {brokenId}: rebuild the scene");

                ItemCard whole = ItemCards.Describe(itemId, body.PrefabForItem(itemId));
                Assert.AreEqual("Knife / One Hand", whole.TypeLine);
                Assert.IsTrue(whole.Notes.Exists(n => n.Contains("Snaps after 3 blows")), $"{whole.Name}'s card does not say it snaps");
                Assert.IsNotEmpty(whole.Hits);

                ItemCard broken = ItemCards.Describe(brokenId, body.PrefabForItem(brokenId));
                Assert.AreEqual("Junk / In the bag", broken.TypeLine);
                Assert.IsEmpty(broken.Hits, "a snapped one has hits");
            }
        }
    }
}
