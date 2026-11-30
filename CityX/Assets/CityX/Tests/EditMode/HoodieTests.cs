using System.IO;
using CityX.Character;
using CityX.Items;
using CityX.Wearables;
using CityX.WearablesEditor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The hoodie (docs/HOODIE.md; owner, 2026-11-30: "make a basic hoodie item using this model that we can put images on using the heat press
    /// and make a bunch of color variations easily ... do the best just you can separating the playermodel from the hoodie", "and lower the face
    /// count to a reasonable amount"): each colour its own top in its colour, cut off Meshy's mannequin to a top's budget with its four openings,
    /// its cuffs at the wrists, the body under it hidden but at the wrists and the neck, and lying flat on the ground.
    /// </summary>
    public sealed class HoodieTests
    {
        private const string BodyMeshPath = "Assets/CityX/Character/FusedBody.asset";
        private const string ItemListPath = "Assets/CityX/Character/NetworkedPlayer.prefab";

        /// <summary>
        /// A top's budget, triangles: model_qa's "fine" line for a top (12k at most). Reduced to 8,000, the hoodie has some 600 more for its
        /// pocket's edges, drawn in so they stay crisp.
        /// </summary>
        private const int TopBudget = 10000;

        private static Hoodie Prefab(string itemId)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HoodieColourways.PrefabPath(itemId));
            Assert.IsNotNull(prefab, $"{HoodieColourways.PrefabPath(itemId)} is missing -- rebuild the scene");
            var hoodie = prefab.GetComponent<Hoodie>();
            Assert.IsNotNull(hoodie, $"{itemId} is no hoodie");
            return hoodie;
        }

        [Test]
        public void EveryColourwayIsATopOfItsOwnInItsColour()
        {
            var detail = AssetDatabase.LoadAssetAtPath<Texture2D>(HoodieBuilder.DetailPath);
            Assert.IsNotNull(detail, "the hoodie's detail texture is missing");
            Inventory.ItemPrefabEntry[] bodies = AssetDatabase.LoadAssetAtPath<GameObject>(ItemListPath).GetComponentInChildren<Inventory>(true).ItemPrefabs;
            Assert.Greater(HoodieColourways.All.Length, 1, "one colour is not a bunch");
            foreach (ItemColourway colourway in HoodieColourways.All)
            {
                Assert.IsTrue(ItemRegistry.TryGet(colourway.ItemId, out ItemDefinition item), $"{colourway.ItemId} is not an item");
                Assert.AreEqual(EquipSlots.Torso, item.EquipSlot, $"{colourway.DisplayName} is not worn as a top");
                Assert.AreEqual(ItemDefinition.WearableCategory, item.Category);
                Assert.AreEqual(colourway.DisplayName, item.DisplayName);
                Assert.AreEqual(colourway.ItemId, HoodieColourways.ItemIdForAlias(colourway.Alias));

                Hoodie hoodie = Prefab(colourway.ItemId);
                Assert.AreEqual(colourway.ItemId, hoodie.ItemId);
                Assert.IsTrue(hoodie is IPrintable, "a hoodie cannot be printed on");
                Assert.AreSame(AssetDatabase.LoadAssetAtPath<Mesh>(HoodieBuilder.MeshPath), hoodie.GarmentMesh, $"{colourway.DisplayName} is not the hoodie's mesh");
                Assert.AreSame(detail, hoodie.GarmentMaterial.GetTexture("_BaseMap"), $"{colourway.DisplayName} has not the hoodie's detail");
                Color tint = hoodie.GarmentMaterial.GetColor("_BaseColor");
                Assert.Less(Mathf.Abs(tint.r - colourway.Colour.r) + Mathf.Abs(tint.g - colourway.Colour.g) + Mathf.Abs(tint.b - colourway.Colour.b), 0.01f,
                    $"{colourway.DisplayName} is not tinted its colour");
                Assert.IsTrue(System.Array.Exists(bodies, e => e.ItemId == colourway.ItemId && e.Prefab == hoodie.gameObject),
                    $"{colourway.DisplayName} is not in the bodies' item list: another player could not be seen wearing it");
            }
            Assert.AreEqual(HoodieColourways.GreyItemId, HoodieColourways.ItemIdForAlias("hoodie"));
        }

        [Test]
        public void TheHoodieIsCutToATopsBudgetWithItsCuffsAtTheWrists()
        {
            Mesh mesh = Prefab(HoodieColourways.GreyItemId).GarmentMesh;
            Assert.LessOrEqual(mesh.triangles.Length / 3, TopBudget, "more triangles than a top's budget");
            Assert.AreEqual(4, MeshOpenings.Of(mesh).Rims.Count, "not the neck, the waist and two cuffs: a hole, or a piece of the mannequin left on");
            var cuffs = SleeveCuff.Of(mesh, 0.31f);
            Assert.AreEqual(2, cuffs.Count, "not two cuffs");

            // Each cuff's middle lies at the wrist: past the joint where the hand turns, but not down over the hand (Meshy's reached 5 cm further).
            foreach ((System.Collections.Generic.List<Vector3> rim, Vector3 _) in MeshOpenings.Of(mesh).Rims)
            {
                Vector3 middle = Vector3.zero;
                foreach (Vector3 p in rim) middle += p / rim.Count;
                if (Mathf.Abs(middle.x) < 0.31f) continue;
                float side = Mathf.Sign(middle.x);
                var shoulder = new Vector3(side * BodyRig.ShoulderX, BodyRig.ShoulderY, 0.0f);
                Vector3 arm = new Vector3(side * BodyRig.HandX, BodyRig.HandY, 0.0f) - shoulder;
                float along = Vector3.Dot(middle - shoulder, arm.normalized) / arm.magnitude;
                Assert.Greater(along, BodyRig.WristT - 0.02f, "the cuff ends up the forearm");
                Assert.Less(along, BodyRig.WristT + 0.07f, "the cuff ends down over the hand");
            }
        }

        [Test]
        public void TheDetailIsALightGreySoEachColourStaysItsColour()
        {
            var picture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, HoodieBuilder.DetailPath))));
                Color32[] texels = picture.GetPixels32();
                float sum = 0.0f, darkest = 1.0f, colour = 0.0f;
                foreach (Color32 t in texels)
                {
                    sum += t.g / 255.0f;
                    darkest = Mathf.Min(darkest, t.g / 255.0f);
                    colour = Mathf.Max(colour, Mathf.Max(Mathf.Abs(t.r - t.g), Mathf.Abs(t.b - t.g)) / 255.0f);
                }
                Assert.Greater(sum / texels.Length, 0.85f, "the detail darkens the whole hoodie: its colour would not be its colourway's");
                Assert.Less(darkest, 0.75f, "no folds or creases in the detail");
                Assert.Less(colour, 0.02f, "the detail is not grey: it would tint every colourway");
            }
            finally
            {
                Object.DestroyImmediate(picture);
            }
        }

        [Test]
        public void OnTheGroundItLiesFlatOnItsBackPrintSideUp()
        {
            Hoodie hoodie = Prefab(HoodieColourways.GreyItemId);
            Mesh flat = hoodie.GroundPreview.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreNotSame(hoodie.GarmentMesh, flat, "it lies on the ground standing as worn");
            Transform shown = hoodie.GroundPreview.transform;
            Assert.Less(flat.bounds.size.y * shown.localScale.y, 0.2f, "it is not laid flat");
            Assert.Less(flat.bounds.size.y, 0.3f * Mathf.Min(flat.bounds.size.x, flat.bounds.size.z), "it is not laid flat");
            Assert.GreaterOrEqual(flat.bounds.min.y * shown.localScale.y + shown.localPosition.y, -0.001f, "it lies into the ground");
            CollectionAssert.AreEqual(hoodie.GarmentMesh.uv, flat.uv, "laid down, a print would not show where it was pressed");
            // Its front faces up: the chest's points (front piece) lie above the back's.
            Vector2[] uvs = flat.uv;
            Vector3[] points = flat.vertices;
            float front = 0.0f, back = 0.0f;
            int fronts = 0, backs = 0;
            for (int i = 0; i < points.Length; i++)
            {
                if (ShirtPrintLayout.FrontPiece.Contains(uvs[i])) { front += points[i].y; fronts++; }
                else if (ShirtPrintLayout.BackPiece.Contains(uvs[i])) { back += points[i].y; backs++; }
            }
            Assert.Greater(front / fronts, back / backs, "it lies on its front");
        }

        /// <summary>
        /// The body under the hoodie is not drawn (it cannot come through the cloth), but for what the hoodie leaves bare: the hands past the
        /// cuffs and the neck inside the collar; and the legs below the waistband.
        /// </summary>
        [TestCase(0.57f, 1.315f, 0.0f, true, "the forearm")]
        [TestCase(0.0f, 1.5f, 0.26f, true, "the chest")]
        [TestCase(0.0f, 1.45f, -0.26f, true, "the back")]
        [TestCase(0.2f, 0.98f, 0.2f, true, "the hips under the waistband")]
        [TestCase(0.58f, 0.88f, 0.05f, false, "the hand")]
        [TestCase(0.0f, 1.98f, 0.1f, false, "the front of the neck")]
        [TestCase(0.17f, 0.55f, 0.13f, false, "a thigh")]
        public void TheBodyUnderItIsHiddenButForTheHandsTheNeckAndTheLegs(float x, float y, float z, bool hidden, string what)
        {
            Hoodie hoodie = Prefab(HoodieColourways.GreyItemId);
            var body = AssetDatabase.LoadAssetAtPath<Mesh>(BodyMeshPath);
            Vector3[] vertices = body.vertices;
            int[] triangles = body.triangles;
            Assert.AreEqual(triangles.Length / 3, hoodie.HiddenFromBodyTriangles, "the mask was made for another body -- rebuild the scene");
            var at = new Vector3(x, y, z);
            int nearest = -1;
            float best = float.MaxValue;
            for (int t = 0; t < triangles.Length / 3; t++)
            {
                float d = ((vertices[triangles[t * 3]] + vertices[triangles[t * 3 + 1]] + vertices[triangles[t * 3 + 2]]) / 3.0f - at).sqrMagnitude;
                if (d < best) { best = d; nearest = t; }
            }
            bool isHidden = (hoodie.HiddenBodyTriangles[nearest / 8] & (1 << (nearest % 8))) != 0;
            Assert.AreEqual(hidden, isHidden, hidden ? $"{what} is drawn under the hoodie" : $"{what} is hidden though the hoodie leaves it bare");
        }
    }
}
