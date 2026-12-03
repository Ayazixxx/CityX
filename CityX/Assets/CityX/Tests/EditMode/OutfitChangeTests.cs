using System.Collections.Generic;
using CityX.Character;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Several garments put on at once (OutfitChange; docs/PERFORMANCE.md, 2026-12-03): what is made of them all is made once, at the end, and is what
    /// putting them on one by one would have made.
    /// </summary>
    public sealed class OutfitChangeTests
    {
        private sealed class Made : OutfitChange.IMadeOfAllWorn
        {
            public int Times;

            public void Make() => Times++;
        }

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

        [Test]
        public void WhatIsMadeOfAllThatIsWornIsMadeOnceAtTheEnd()
        {
            var made = new Made();
            Assert.IsFalse(OutfitChange.Waits(made), "with no change under way it has to be made at once");
            OutfitChange.Begin();
            OutfitChange.Begin();
            Assert.IsTrue(OutfitChange.Waits(made));
            Assert.IsTrue(OutfitChange.Waits(made));
            OutfitChange.End();
            Assert.AreEqual(0, made.Times, "made before the outermost change was over");
            OutfitChange.End();
            Assert.AreEqual(1, made.Times);
            Assert.IsFalse(OutfitChange.Waits(made));
        }

        [Test]
        public void WhatWaitsCanBeMadeInTheMiddleAndThenAgainAtTheEnd()
        {
            var made = new Made();
            OutfitChange.Begin();
            OutfitChange.Waits(made);
            OutfitChange.CatchUp();
            Assert.AreEqual(1, made.Times);
            OutfitChange.End();
            Assert.AreEqual(1, made.Times, "nothing changed since, and it was made again");
        }

        /// <summary>A body of eight triangles, its skin under a <see cref="WornBodyCover"/>.</summary>
        private SkinnedMeshRenderer Skin(out Mesh whole)
        {
            var vertices = new Vector3[24];
            var triangles = new int[24];
            for (int i = 0; i < 24; i++)
            {
                vertices[i] = new Vector3(i, i % 3, 0.0f);
                triangles[i] = i;
            }
            whole = new Mesh { vertices = vertices, triangles = triangles };
            _made.Add(whole);
            var body = new GameObject("Skin");
            _made.Add(body);
            var skin = body.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = whole;
            return skin;
        }

        [Test]
        public void GarmentsSwappedInOneChangeLeaveTheSkinCutByWhatIsWornAndTheBodyWholeUnderThem()
        {
            SkinnedMeshRenderer skin = Skin(out Mesh whole);
            Object coat = new GameObject("Coat"), shirt = new GameObject("Shirt");
            _made.Add(coat);
            _made.Add(shirt);
            byte[] underTheCoat = { 0b00001111 }, underTheShirt = { 0b00000011 };

            WornBodyCover.Hide(skin, coat, underTheCoat, 8);
            Assert.AreEqual(4, skin.sharedMesh.triangles.Length / 3);
            OutfitChange.Begin();
            WornBodyCover.Show(skin, coat);
            Assert.AreSame(whole, WornBodyCover.Whole(skin), "between two garments the body's whole mesh is taken to be what the last one left of it");
            WornBodyCover.Hide(skin, shirt, underTheShirt, 8);
            OutfitChange.End();
            Assert.AreEqual(6, skin.sharedMesh.triangles.Length / 3, "the skin is not cut by the shirt alone");
            Assert.AreSame(whole, WornBodyCover.Whole(skin));

            WornBodyCover.Show(skin, shirt);
            Assert.AreSame(whole, skin.sharedMesh, "undressed, the body is not whole again");
        }

        [Test]
        public void ClothesPutOnInOneChangeAreCombinedAsTheyAreOneByOne()
        {
            Mesh Garment()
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

            var body = new GameObject("Body");
            _made.Add(body);
            var combiner = body.AddComponent<SkinnedGarmentCombiner>();
            OutfitChange.Begin();
            combiner.Register("legs", Garment(), null);
            combiner.Register("top", Garment(), null);
            Assert.IsNull(combiner.CombinedMesh, "combined before everything was on");
            OutfitChange.End();
            Assert.AreEqual(2, combiner.CombinedMesh.subMeshCount);
            Assert.AreEqual(6, combiner.CombinedMesh.vertexCount);
        }
    }
}
