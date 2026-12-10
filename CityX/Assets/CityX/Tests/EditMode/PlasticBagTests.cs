using CityX.Character;
using CityX.Items;
using CityX.Wearables;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE PLASTIC BAG (docs/PLASTIC_BAG.md; owner, 2026-12-09, with a picture of one over the game's body's head: "make a plastic bag
    /// wearable on head, something like this"): it fills the helmet slot; its shape covers the whole head and none of the head comes
    /// through any face of it; its ridge has a corner standing at each end, its hem is higher at the throat, and a handle hangs in front
    /// of each shoulder; it is light enough for a crowd, and its crumpling is drawn on it.
    /// </summary>
    public sealed class PlasticBagTests
    {
        private const string PrefabPath = "Assets/CityX/Wearables/PlasticBag.prefab";

        /// <summary>A helmet's most (docs: the equippables' budgets, 2026-10-18).</summary>
        private const int TriangleBudget = 5000;

        private const float Head = FusedBodyShape.HeadRadius;

        [Test]
        public void ThePlasticBagFillsTheHelmetSlot()
        {
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.PlasticBag, out ItemDefinition bag));
            Assert.AreEqual(EquipSlots.Helmet, bag.EquipSlot);
            Assert.AreEqual("Plastic Bag", bag.DisplayName);
            Assert.IsTrue(bag.IsWearable);
            Assert.AreEqual(Rarity.Common, ItemRarity.Of(ItemRegistry.PlasticBag));
        }

        [Test]
        public void NoneOfTheHeadComesThroughAnyFaceOfIt()
        {
            PlasticBagShape.Build(out Vector3[] vertices, out Vector3[] normals, out Vector2[] uv, out int[] triangles);
            Assert.AreEqual(vertices.Length, normals.Length);
            Assert.AreEqual(vertices.Length, uv.Length);
            Assert.LessOrEqual(triangles.Length / 3, TriangleBudget);
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 a = vertices[triangles[t]], b = vertices[triangles[t + 1]], c = vertices[triangles[t + 2]];
                // The nearest a flat face comes to the head's centre is at a corner, the middle of an edge or its own middle.
                foreach (Vector3 point in new[] { a, b, c, (a + b) * 0.5f, (b + c) * 0.5f, (c + a) * 0.5f, (a + b + c) / 3.0f })
                {
                    // (The handles hang under the head, and are no part of this.)
                    if (point.y > -Head * 0.9f)
                    {
                        Assert.Greater(point.magnitude, Head * 1.005f, $"a face of the bag at {point} is inside the head");
                    }
                }
            }
        }

        [Test]
        public void ItIsABagUpsideDownOverTheWholeHead()
        {
            // Its ridge is over the head, and the corner at each end of it stands higher than its middle.
            Vector3 middle = PlasticBagShape.Skin(0.0f, 0.0f), corner = PlasticBagShape.Skin(0.25f, 0.0f);
            Assert.Greater(middle.y, Head, "the bag's ridge is inside the head");
            Assert.Greater(corner.y, middle.y + Head * 0.1f, "no corner stands at the end of the ridge");
            Assert.Greater(Mathf.Abs(corner.x), Head * 0.9f);

            // Its hem hangs under the chin all round, higher at the throat than at the sides and the back.
            float front = PlasticBagShape.Skin(0.0f, 1.0f).y, side = PlasticBagShape.Skin(0.25f, 1.0f).y, back = PlasticBagShape.Skin(0.5f, 1.0f).y;
            foreach (float hem in new[] { front, side, back })
            {
                Assert.Less(hem, -Head * 0.5f, "the bag does not come down over the face");
            }
            Assert.Greater(front, side + Head * 0.1f, "the hem is no higher at the throat");
            Assert.Greater(front, back + Head * 0.1f);

            // A handle hangs in front of each shoulder, well under the hem.
            PlasticBagShape.Build(out Vector3[] vertices, out _, out _, out _);
            foreach (float way in new[] { -1.0f, 1.0f })
            {
                float lowest = 0.0f;
                Vector3 at = Vector3.zero;
                foreach (Vector3 v in vertices)
                {
                    if (v.x * way > 0.0f && v.y < lowest)
                    {
                        lowest = v.y;
                        at = v;
                    }
                }
                Assert.Less(lowest, -PlasticBagShape.HandleDrop + 0.03f, "no handle hangs on one side");
                Assert.Greater(at.z, 0.1f, "a handle hangs through the shoulder, not in front of it");
                Assert.That(Mathf.Abs(at.x), Is.InRange(Head * 0.5f, Head * 1.2f));
            }
        }

        [Test]
        public void ItsCrumplingIsDrawnOnItInAFewTones()
        {
            int bright = 0, dim = 0, creased = 0;
            const int samples = 60;
            for (int j = 0; j < samples; j++)
            {
                for (int i = 0; i < samples; i++)
                {
                    float shade = PlasticBagShape.Shade((i + 0.5f) / samples, (j + 0.5f) / samples);
                    Assert.That(shade, Is.InRange(PlasticBagShape.Crease - 1e-4f, PlasticBagShape.Bright + 1e-4f));
                    if (shade > 0.97f) bright++;
                    else if (shade < PlasticBagShape.Crease + 0.1f) creased++;
                    else if (shade < PlasticBagShape.Dim + 0.02f) dim++;
                }
            }
            Assert.Greater(bright, samples * samples / 6, "hardly any of the bag is its bright tone");
            Assert.Greater(dim, samples * samples / 8, "hardly any of the bag is its dim tone");
            Assert.That(creased, Is.InRange(samples * samples / 100, samples * samples / 4), "the creases' lines are missing, or all over it");
            // The picture meets itself round the back.
            Assert.AreEqual(PlasticBagShape.Shade(0.0005f, 0.4f), PlasticBagShape.Shade(0.9995f, 0.4f), 0.2f);
        }

        [Test]
        public void ThePrefabIsTheShapeInItsPictureAndAPlayersBodyHasIt()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "no PlasticBag.prefab: rebuild the scene (CityMassingSceneBuilder)");
            Assert.IsNotNull(prefab.GetComponent<PlasticBag>());
            Transform model = prefab.transform.Find(PlasticBag.ModelName);
            Mesh mesh = model.GetComponent<MeshFilter>().sharedMesh;
            PlasticBagShape.Build(out Vector3[] vertices, out _, out _, out int[] triangles);
            Assert.AreEqual(vertices.Length, mesh.vertexCount, "the prefab's mesh is not the shape as it is drawn now: rebuild the scene");
            Assert.AreEqual(triangles.Length, mesh.triangles.Length);
            Texture texture = model.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap");
            Assert.IsNotNull(texture, "the bag has no picture of its crumpling");
            Assert.LessOrEqual(texture.width, 512, "the bag's picture is bigger than it needs to be");
            // Nine parts solid, one part seen through (owner, 2026-12-09: "make it 90% solid 10% transparent"): its colour's alpha.
            Assert.AreEqual(0.9f, model.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor").a, 1e-3f);
            var body = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>();
            Assert.IsNotNull(body.PrefabForItem(ItemRegistry.PlasticBag), "a player's body has no plastic bag: rebuild the scene");
        }
    }
}
