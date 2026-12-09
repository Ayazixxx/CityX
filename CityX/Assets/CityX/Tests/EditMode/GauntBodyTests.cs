using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE BODY MADE THIN (owner, 2026-12-08, of the Plastivores: "a skinny mal nuirished look"): the skin comes in toward its bones' lines,
    /// never along them, a joint's skin goes smoothly from one bone's thickness to the next's, and the real body thinned is the same
    /// mesh (its triangles, its paint, its weights), as tall, with thinner limbs and its hands and feet as they were.
    /// </summary>
    public sealed class GauntBodyTests
    {
        private const string PlayerPath = "Assets/CityX/Character/Player.prefab";

        private static BoneWeight On(int bone) => new BoneWeight { boneIndex0 = bone, weight0 = 1.0f };

        [Test]
        public void TheSkinComesInTowardItsBonesLineAndNoFurtherAlongIt()
        {
            var limb = new GauntBody.Part(new Vector3(0.5f, 1.0f, 0.0f), Vector3.down, 0.6f, 0.6f);
            var vertices = new[] { new Vector3(0.6f, 0.4f, 0.0f), new Vector3(0.5f, 0.7f, -0.2f) };
            var normals = new[] { Vector3.right, Vector3.back };
            GauntBody.Thin(vertices, normals, new[] { On(0), On(0) }, new[] { limb });

            Assert.AreEqual(0.56f, vertices[0].x, 1e-5f);
            Assert.AreEqual(0.4f, vertices[0].y, 1e-5f, "the skin moved along the limb");
            Assert.AreEqual(-0.12f, vertices[1].z, 1e-5f);
            Assert.AreEqual(0.7f, vertices[1].y, 1e-5f);
            Assert.Less(Vector3.Angle(Vector3.right, normals[0]), 0.01f, "a limb thinned evenly all round faces as it did");
        }

        [Test]
        public void ATrunkPulledInMoreFromTheFrontIsFlatterAndFacesMoreToTheFront()
        {
            var trunk = new GauntBody.Part(new Vector3(0.0f, 1.2f, 0.0f), Vector3.up, 0.8f, 0.5f);
            var vertices = new[] { new Vector3(0.2f, 1.5f, 0.2f) };
            var normals = new[] { new Vector3(1.0f, 0.0f, 1.0f).normalized };
            GauntBody.Thin(vertices, normals, new[] { On(0) }, new[] { trunk });

            Assert.AreEqual(0.16f, vertices[0].x, 1e-5f);
            Assert.AreEqual(0.1f, vertices[0].z, 1e-5f);
            Assert.Greater(normals[0].z, normals[0].x, "a flattened front did not turn its skin toward the front");
            Assert.AreEqual(1.0f, normals[0].magnitude, 1e-4f);
        }

        [Test]
        public void SkinSharedByTwoBonesLiesBetweenWhatEachWouldMakeOfItAndAnUntouchedBoneLeavesItsSkin()
        {
            var thin = new GauntBody.Part(Vector3.zero, Vector3.up, 0.5f, 0.5f);
            var vertices = new[] { new Vector3(0.2f, 0.0f, 0.0f), new Vector3(0.2f, 0.3f, 0.0f) };
            var normals = new[] { Vector3.right, Vector3.right };
            var shared = new BoneWeight { boneIndex0 = 0, weight0 = 0.5f, boneIndex1 = 1, weight1 = 0.5f };
            GauntBody.Thin(vertices, normals, new[] { shared, On(1) }, new[] { thin, GauntBody.Part.Untouched });

            Assert.AreEqual(0.15f, vertices[0].x, 1e-5f);
            Assert.AreEqual(0.2f, vertices[1].x, 1e-6f);
        }

#if UNITY_EDITOR
        [Test]
        public void TheRealBodyThinnedIsTheSameMeshWithThinnerLimbsAndItsHandsAndFeetAsTheyWere()
        {
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath));
            try
            {
                var skin = (SkinnedMeshRenderer)BodySurface.Renderers(body.transform).Find(r => r.name == BodySurface.SkinName);
                Mesh whole = skin.sharedMesh;
                body.AddComponent<GauntSkin>().Wear();
                Mesh thin = skin.sharedMesh;

                Assert.AreNotSame(whole, thin, "the body was not thinned");
                Assert.AreEqual(whole.name, thin.name);
                CollectionAssert.AreEqual(whole.triangles, thin.triangles);
                CollectionAssert.AreEqual(whole.uv, thin.uv, "a thin body's paint is not where the creator's is");
                Assert.AreEqual(whole.boneWeights.Length, thin.boneWeights.Length);
                Assert.AreEqual(whole.bounds.size.y, thin.bounds.size.y, 0.01f, "a thin body is not as tall");
                Assert.AreEqual(whole.bounds.min.y, thin.bounds.min.y, 0.005f, "its feet are not on the ground");

                // Across a forearm, a shin and the chest, and over a hand and a foot.
                Vector3[] before = whole.vertices, after = thin.vertices;
                Assert.Less(Width(after, BodyRig.HandY + 0.35f, BodyRig.HandY + 0.45f, armsOnly: true), Width(before, BodyRig.HandY + 0.35f, BodyRig.HandY + 0.45f, armsOnly: true) * 0.75f, "the forearm");
                Assert.Less(Depth(after, 0.35f, 0.5f), Depth(before, 0.35f, 0.5f) * 0.75f, "the shin");
                Assert.Less(Depth(after, 1.3f, 1.5f), Depth(before, 1.3f, 1.5f) * 0.75f, "the chest");
                Assert.AreEqual(Depth(before, 0.0f, 0.05f), Depth(after, 0.0f, 0.05f), 0.01f, "the feet");

                // And a second body with the same amounts wears the same mesh.
                GameObject twin = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath));
                twin.AddComponent<GauntSkin>().Wear();
                Assert.AreSame(thin, ((SkinnedMeshRenderer)BodySurface.Renderers(twin.transform).Find(r => r.name == BodySurface.SkinName)).sharedMesh);
                Object.DestroyImmediate(twin);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        /// <summary>How far front to back the skin reaches, between two heights.</summary>
        private static float Depth(Vector3[] vertices, float from, float to)
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (Vector3 v in vertices)
            {
                if (v.y >= from && v.y <= to)
                {
                    min = Mathf.Min(min, v.z);
                    max = Mathf.Max(max, v.z);
                }
            }
            return max - min;
        }

        /// <summary>How far front to back the hanging arms' skin reaches, between two heights (outside the trunk).</summary>
        private static float Width(Vector3[] vertices, float from, float to, bool armsOnly)
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (Vector3 v in vertices)
            {
                if (v.y >= from && v.y <= to && (!armsOnly || Mathf.Abs(v.x) > BodyRig.ShoulderX))
                {
                    min = Mathf.Min(min, v.z);
                    max = Mathf.Max(max, v.z);
                }
            }
            return max - min;
        }
#endif
    }
}
