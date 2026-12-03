using System.Collections.Generic;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The clothes of one set combined once, for all who wear it (GarmentSets; docs/PERFORMANCE.md, 2026-12-03): every body made its own, one more with each
    /// garment put on, and none was ever destroyed.
    /// </summary>
    public sealed class GarmentSetsTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                if (made != null) Object.DestroyImmediate(made);
            }
            _made.Clear();
        }

        private Mesh Garment()
        {
            var mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
                boneWeights = new[] { new BoneWeight { weight0 = 1.0f }, new BoneWeight { weight0 = 1.0f }, new BoneWeight { weight0 = 1.0f } },
                bindposes = new[] { Matrix4x4.identity },
            };
            _made.Add(mesh);
            return mesh;
        }

        private SkinnedGarmentCombiner Body(params (string id, Mesh mesh)[] worn)
        {
            var body = new GameObject("Body");
            _made.Add(body);
            var combiner = body.AddComponent<SkinnedGarmentCombiner>();
            foreach ((string id, Mesh mesh) in worn)
            {
                combiner.Register(id, mesh, null);
            }
            return combiner;
        }

        [Test]
        public void TwoInTheSameClothesDrawTheSameMeshAndOneInOthersHisOwn()
        {
            Mesh top = Garment(), legs = Garment();
            SkinnedGarmentCombiner one = Body(("top", top), ("legs", legs)), other = Body(("top", top), ("legs", legs));
            Assert.AreSame(one.CombinedMesh, other.CombinedMesh, "the same clothes were combined again for another body");
            Assert.AreEqual(2, one.CombinedMesh.subMeshCount);
            Assert.AreNotSame(one.CombinedMesh, Body(("legs", legs), ("top", top)).CombinedMesh, "put on in another order, the materials would be swapped");
            Assert.AreNotSame(one.CombinedMesh, Body(("top", top), ("legs", Garment())).CombinedMesh);

            other.Unregister("legs");
            Assert.AreEqual(1, other.CombinedMesh.subMeshCount);
            Assert.AreEqual(2, one.CombinedMesh.subMeshCount, "what one took off went off the other");
        }

        [Test]
        public void ASetNobodyWearsIsKeptForTheNextAndOnlyTheLongestUnwornGo()
        {
            int combined = 0;
            Mesh Combine()
            {
                combined++;
                return Garment();
            }

            var first = new[] { Garment() };
            var worn = new[] { Garment() };
            Mesh kept = GarmentSets.Wear(worn, Combine);   // worn all along
            Mesh made = GarmentSets.Wear(first, Combine);
            Assert.AreSame(made, GarmentSets.Wear(first, Combine));
            Assert.AreEqual(2, combined);
            GarmentSets.TakeOff(made);
            GarmentSets.TakeOff(made);
            Assert.AreSame(made, GarmentSets.Wear(new[] { first[0] }, Combine), "a set was combined again as soon as nobody wore it");
            Assert.AreEqual(2, combined);
            GarmentSets.TakeOff(made);

            for (int i = 0; i < GarmentSets.Spares; i++)
            {
                GarmentSets.TakeOff(GarmentSets.Wear(new[] { Garment() }, Combine));
            }
            Assert.IsTrue(made == null, "the set unworn the longest is never let go of: they pile up");
            Assert.IsTrue(kept != null, "a set was destroyed with somebody in it");
            GarmentSets.TakeOff(kept);
        }
    }
}
