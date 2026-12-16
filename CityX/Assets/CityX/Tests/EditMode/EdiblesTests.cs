using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>What can be eaten and how it looks bitten (docs/SPECIES.md "Eating"), as rules; on the body itself: EaterPlayTests.</summary>
    public sealed class EdiblesTests
    {
        private const string Wardrobe = "Assets/CityX/Character/NetworkedPlayer.prefab";

        private static IEnumerable<Edible> Every() => Enumerable.Range(0, Edibles.Count).Select(Edibles.At);

        private static Inventory Bag => AssetDatabase.LoadAssetAtPath<GameObject>(Wardrobe).GetComponent<Inventory>();

        [Test]
        public void EveryPlasticThingIsEatenAndNothingElse()
        {
            foreach (string itemId in ItemRegistry.Ids)
            {
                bool eaten = Edibles.TryGet(itemId, out Edible edible);
                Assert.AreEqual(ItemRegistry.IsPlastic(itemId), eaten, itemId);
                if (!eaten) continue;
                Assert.AreEqual(Nourishment.Plastic, edible.Nourishes, itemId);
                Assert.Greater(edible.Heal, 0.0f, itemId);
                Assert.AreEqual(itemId, Edibles.At(Edibles.IndexOf(itemId)).ItemId);
                Assert.IsTrue(Hotbar.IsBarItem(itemId), $"{itemId} does not go on the hotbar");
            }
        }

        /// <summary>It is cut up as it is eaten, which a mesh the game cannot read would not allow in the built game.</summary>
        [Test]
        public void EachHasAModelThatCanBeBitten()
        {
            Inventory bag = Bag;
            foreach (Edible edible in Every())
            {
                GameObject prefab = bag.PrefabForItem(edible.LooksLike);
                Assert.IsNotNull(prefab, $"nothing to show for {edible.ItemId}");
                MeshFilter[] parts = prefab.GetComponentsInChildren<MeshFilter>(true);
                Assert.Greater(parts.Length, 0, edible.ItemId);
                foreach (MeshFilter part in parts) Assert.IsTrue(part.sharedMesh.isReadable, $"{edible.ItemId}: {part.sharedMesh.name}");
            }
        }

        [Test]
        public void ItsCardSaysWhoEatsItAndAnEmptyBottleIsNotCalledSnapped()
        {
            foreach (Edible edible in Every())
            {
                ItemCard card = ItemCards.Describe(edible.ItemId, Bag.PrefabForItem(edible.ItemId));
                Assert.IsTrue(card.Notes.Exists(n => n.Contains("Plastivore") && n.Contains(edible.Heal.ToString("0"))), edible.ItemId);
                bool snapped = edible.ItemId == ItemRegistry.BrokenPlasticFork || edible.ItemId == ItemRegistry.BrokenPlasticSpoon || edible.ItemId == ItemRegistry.BrokenPlasticKnife;
                Assert.AreEqual(snapped, card.Notes.Exists(n => n.Contains("Snapped")), edible.ItemId);
            }
            Assert.IsFalse(ItemCards.Describe(ItemRegistry.PhizzCan, null).Notes.Exists(n => n.Contains("Plastivore")));
        }

        private static Mesh Cube()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);
            return mesh;
        }

        /// <summary>What is inside a closed mesh; a hole in it, or a triangle turned about, gives another number for another place to measure from.</summary>
        private static float Inside(Mesh mesh, Vector3 from)
        {
            Vector3[] at = mesh.vertices;
            int[] corners = mesh.triangles;
            float sum = 0.0f;
            for (int i = 0; i < corners.Length; i += 3)
            {
                sum += Vector3.Dot(at[corners[i]] - from, Vector3.Cross(at[corners[i + 1]] - from, at[corners[i + 2]] - from)) / 6.0f;
            }
            return sum;
        }

        [TestCase(0.0f, 0.5f)]
        [TestCase(0.2f, 0.7f)]
        [TestCase(0.9f, 1.0f)]
        [TestCase(-0.9f, 0.0f)]
        public void ABiteThroughASolidThingLeavesWhatIsBehindItClosed(float at, float left)
        {
            Mesh bitten = BittenMesh.Behind(Cube(), new Plane(Vector3.up, Vector3.up * at), true);
            foreach (Vector3 from in new[] { Vector3.zero, new Vector3(3.0f, -2.0f, 5.0f) })
            {
                Assert.AreEqual(left, Inside(bitten, from), 1e-3f);
            }
            Assert.LessOrEqual(bitten.vertices.Select(v => v.y).DefaultIfEmpty(-1.0f).Max(), at + 1e-4f);
            Object.DestroyImmediate(bitten);
        }

        [Test]
        public void ASlantedBiteIsClosedTooAndAHollowThingsIsLeftOpen()
        {
            var slanted = new Plane(Quaternion.Euler(14.0f, 0.0f, 14.0f) * Vector3.up, Vector3.up * 0.1f);
            Mesh solid = BittenMesh.Behind(Cube(), slanted, true), hollow = BittenMesh.Behind(Cube(), slanted, false);
            Assert.AreEqual(0.6f, Inside(solid, Vector3.right * 4.0f), 1e-3f);
            Assert.AreEqual(Inside(solid, Vector3.zero), Inside(solid, Vector3.one * 9.0f), 1e-3f);
            Assert.Less(hollow.triangles.Length, solid.triangles.Length);
            Object.DestroyImmediate(solid);
            Object.DestroyImmediate(hollow);
        }

        [Test]
        public void PlacedItIsTheSameThingElsewhereThisWayOutEvenMirrored()
        {
            foreach (Vector3 scale in new[] { new Vector3(2.0f, 1.0f, 0.5f), new Vector3(-2.0f, 1.0f, 0.5f) })
            {
                Mesh placed = BittenMesh.Placed(Cube(), Matrix4x4.TRS(Vector3.up * 3.0f, Quaternion.Euler(0.0f, 0.0f, 90.0f), scale));
                Assert.AreEqual(1.0f, Inside(placed, Vector3.zero), 1e-3f, $"{scale}: turned inside out");
                Assert.AreEqual(3.0f, placed.bounds.center.y, 1e-3f);
                Object.DestroyImmediate(placed);
            }
        }
    }
}
