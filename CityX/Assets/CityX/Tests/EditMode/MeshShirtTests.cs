using System.Collections.Generic;
using CityX.Items;
using CityX.Wearables;
using CityX.WearablesEditor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The Mesh Shirt (owner, 2026-12-07: "make the transparent part transparent in game with the grid lines not transparent and the collar and
    /// cuffs non transparent as well"; docs/MESH_SHIRT.md): its own item, the T-Shirt's cut, a see-through material, the body drawn under it,
    /// and its netting: solid threads in a diamond grid, nothing between them, solid bands along the collar, the cuffs and the hem.
    /// </summary>
    public sealed class MeshShirtTests
    {
        /// <summary>The netting is painted this size for the tests (the shirt's own is ShirtPrintBaker.TextureSize).</summary>
        private const int Size = 512;

        /// <summary>Cloth this near a band's edge is not checked: a texel there may be either.</summary>
        private const float EdgeSlack = 0.012f;

        private static Mesh Shirt => AssetDatabase.LoadAssetAtPath<Mesh>(TShirtBuilder.MeshPath);

        private static ShirtNetting Netting()
        {
            ShirtNetting netting = MeshShirtBuilder.Netting(Shirt);
            netting.TexelsPerMetre *= Size / (float)ShirtPrintBaker.TextureSize;
            return netting;
        }

        [Test]
        public void TheMeshShirtIsATop()
        {
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.MeshShirt, out ItemDefinition shirt));
            Assert.AreEqual("Mesh Shirt", shirt.DisplayName);
            Assert.AreEqual(EquipSlots.Torso, shirt.EquipSlot);
            Assert.IsTrue(UnderCoat.IsShirt(ItemRegistry.MeshShirt), "it does not go under a coat as a shirt does");
        }

        [Test]
        public void ItIsTheTShirtsCutSeeThroughWithTheBodyDrawnUnderIt()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeshShirtBuilder.PrefabPath);
            Assert.IsNotNull(prefab, "no Mesh Shirt: rebuild the scene (CityMassingSceneBuilder)");
            var shirt = prefab.GetComponent<MeshShirt>();
            Assert.AreEqual(ItemRegistry.MeshShirt, shirt.ItemId);
            Assert.AreSame(Shirt, shirt.GarmentMesh, "the Mesh Shirt is not the T-Shirt's own mesh");
            Assert.IsTrue(shirt.HiddenBodyTriangles == null || shirt.HiddenBodyTriangles.Length == 0, "it hides the body, which shows through it");
            Assert.IsNull(prefab.GetComponent<IPrintable>(), "a design can be pressed on netting");

            Material worn = shirt.GarmentMaterial;
            Assert.AreEqual(MeshShirtBuilder.TexturePath, AssetDatabase.GetAssetPath(worn.GetTexture("_BaseMap")));
            Assert.IsTrue(worn.IsKeywordEnabled("_ALPHATEST_ON"), "the cloth between the threads is drawn");
            Assert.AreEqual(BlenderGarmentMesh.CutoutThreshold, worn.GetFloat("_Cutoff"), 1e-4f);
            var importer = (TextureImporter)AssetImporter.GetAtPath(MeshShirtBuilder.TexturePath);
            Assert.AreEqual(TextureImporterAlphaSource.FromInput, importer.alphaSource, "the texture's transparency is thrown away on import");

            // Between the threads, a sheer cloth 25% see-through, blended over the body and never hiding it.
            Assert.IsNotNull(shirt.Sheer, "no sheer cloth between the threads");
            Assert.AreEqual(1.0f - 0.25f, shirt.Sheer.GetColor("_BaseColor").a, 0.01f, "the cloth between the threads is not 25% see-through");
            Assert.AreEqual(1.0f, shirt.Sheer.GetFloat("_Surface"), "the sheer cloth is not blended");
            Assert.AreEqual(0.0f, shirt.Sheer.GetFloat("_ZWrite"), "the sheer cloth hides what is behind it");

            // Folded on the ground it is solid cloth: the same texture, not cut out.
            Material folded = shirt.GroundPreview.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreNotSame(worn, folded);
            Assert.IsFalse(folded.IsKeywordEnabled("_ALPHATEST_ON"), "the folded shirt is see-through");
        }

        [Test]
        public void AThreadIsSolidAndTheMiddleOfADiamondIsNot()
        {
            ShirtNetting netting = MeshShirtBuilder.Netting(Shirt);
            float cell = netting.CellMetres * netting.TexelsPerMetre;
            Assert.Greater(netting.ThreadMetres * netting.TexelsPerMetre, 3.0f, "a thread is too few texels wide to stay solid");
            Assert.AreEqual(1.0f, netting.ThreadCover(0.0f, 0.0f), "where two threads cross is not solid");
            // Along one diagonal thread, and half a cell off both: the middle of a diamond.
            float step = cell / Mathf.Sqrt(2.0f);
            Assert.AreEqual(1.0f, netting.ThreadCover(step * 0.37f, step * 0.37f), "a point along a thread is not solid");
            Assert.AreEqual(0.0f, netting.ThreadCover(step, 0.0f), "the middle of a diamond is not clear");
            Assert.AreEqual(1.0f, netting.ThreadCover(step * 2.0f, 0.0f), "the next crossing is not solid");
        }

        [Test]
        public void TheCollarTheCuffsAndTheHemAreSolidAndTheRestIsMostlySeeThrough()
        {
            Mesh shirt = Shirt;
            ShirtNetting netting = Netting();
            Color32[] texels = netting.Paint(shirt, Size);
            MeshOpenings openings = MeshOpenings.Of(shirt);
            Assert.AreEqual(4, openings.Rims.Count, "the shirt's openings are not a neck, a hem and two cuffs");

            Vector3[] vertices = shirt.vertices;
            Vector2[] uvs = shirt.uv;
            int[] triangles = shirt.triangles;
            var solidNear = new int[openings.Rims.Count];
            int open = 0, netted = 0;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 centre = (vertices[triangles[t]] + vertices[triangles[t + 1]] + vertices[triangles[t + 2]]) / 3.0f;
                Vector2 uv = (uvs[triangles[t]] + uvs[triangles[t + 1]] + uvs[triangles[t + 2]]) / 3.0f;
                Color32 texel = texels[Mathf.Clamp((int)(uv.y * Size), 0, Size - 1) * Size + Mathf.Clamp((int)(uv.x * Size), 0, Size - 1)];
                int nearest = Nearest(centre, openings, out float distance);
                float reach = nearest == Neck(openings) ? netting.CollarReach : netting.HemReach;
                if (distance < reach - EdgeSlack)
                {
                    Assert.AreEqual(255, texel.a, $"the band along opening {nearest} is see-through {distance:0.000} m from its rim");
                    Assert.AreEqual(netting.Band.r, texel.r, "the band is not its own colour");
                    solidNear[nearest]++;
                }
                else if (distance > reach + EdgeSlack)
                {
                    netted++;
                    if (texel.a < 128)
                    {
                        open++;
                    }
                }
            }
            foreach (int solid in solidNear)
            {
                Assert.Greater(solid, 10, "an opening has no band along it");
            }
            // 6 mm threads 4.5 cm apart both ways cover about a quarter of the cloth.
            Assert.That(open / (float)netted, Is.InRange(0.6f, 0.85f), "the netting is not mostly see-through");
        }

        private static int Neck(MeshOpenings openings)
        {
            int neck = 0;
            float highest = float.MinValue;
            for (int r = 0; r < openings.Rims.Count; r++)
            {
                float y = 0.0f;
                List<Vector3> rim = openings.Rims[r].Rim;
                rim.ForEach(p => y += p.y / rim.Count);
                if (y > highest)
                {
                    highest = y;
                    neck = r;
                }
            }
            return neck;
        }

        /// <summary>The opening whose rim is nearest <paramref name="point"/>, and how far its rim is.</summary>
        private static int Nearest(Vector3 point, MeshOpenings openings, out float distance)
        {
            int nearest = 0;
            distance = float.MaxValue;
            for (int r = 0; r < openings.RimEdges.Count; r++)
            {
                foreach ((Vector3 from, Vector3 to) in openings.RimEdges[r])
                {
                    Vector3 along = to - from;
                    float t = along.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(point - from, along) / along.sqrMagnitude) : 0.0f;
                    float away = Vector3.Distance(point, from + along * t);
                    if (away < distance)
                    {
                        distance = away;
                        nearest = r;
                    }
                }
            }
            return nearest;
        }
    }
}
