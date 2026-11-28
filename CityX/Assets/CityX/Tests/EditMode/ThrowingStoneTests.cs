using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The brick and the rock (docs/BRICK_AND_ROCK.md; owner, 2026-11-27): items one to a slot, thrown by the bottle's thrower after everything
    /// it threw before; each model closed, facing out and the size it is meant to be, the rock a little bigger than the brick; held on the palm's
    /// side of the fist and never through the back of the hand.
    /// </summary>
    public sealed class ThrowingStoneTests
    {
        [Test]
        public void EachIsACommonOneToASlotWeaponThrownAfterEverythingThrownBefore()
        {
            int firstStone = BottleThrower.Throwables.Length - ThrowingStoneKinds.All.Length;
            Assert.AreEqual(GlassBottleKinds.Classic, BottleThrower.Throwables[0], "the bottles no longer come first: their throws' numbers moved");
            for (int i = 0; i < ThrowingStoneKinds.All.Length; i++)
            {
                (string id, string name) = ThrowingStoneKinds.All[i];
                Assert.IsTrue(ItemRegistry.TryGet(id, out ItemDefinition item), id + " is no item");
                Assert.AreEqual(name, item.DisplayName);
                Assert.AreEqual(1, item.StackSize, id + " is not one to a slot");
                Assert.AreEqual(Rarity.Common, ItemRarity.Of(id));
                Assert.AreEqual(id, BottleThrower.Throwables[firstStone + i], id + " is not thrown last, after the bottles and the drinks");
                Assert.IsNotNull(StoneShape.For(id), id + " has no shape");
            }
        }

        [Test]
        public void EachModelIsClosedFacesOutAndIsItsSize([Values(ThrowingStoneKinds.Brick, ThrowingStoneKinds.Rock)] string id)
        {
            StoneShape shape = StoneShape.For(id);
            StoneShape.Model model = shape.Build();
            Assert.AreEqual(0, model.Triangles.Count % 3);
            Assert.Less(model.Triangles.Count / 3, 2000, "too many triangles for a thing in the hand");
            float volume = 0.0f;
            for (int t = 0; t < model.Triangles.Count; t += 3)
            {
                Vector3 a = model.Vertices[model.Triangles[t]], b = model.Vertices[model.Triangles[t + 1]], c = model.Vertices[model.Triangles[t + 2]];
                Vector3 face = Vector3.Cross(b - a, c - a);
                Vector3 middle = (a + b + c) / 3.0f;
                if (!shape.IsRock)
                {
                    Assert.GreaterOrEqual(Vector3.Dot(face, middle - shape.Centre), -1e-6f, $"{id}: a face looks in, at {middle}");
                }
                volume += Vector3.Dot(a - shape.Centre, Vector3.Cross(b - shape.Centre, c - shape.Centre)) / 6.0f;
            }
            // (Its faces wound outward as a whole: a lump may look a touch inward, never the skin.)
            Assert.Greater(volume, 0.0f, id + " is inside out");
            foreach (Vector3 n in model.Normals)
            {
                Assert.AreEqual(1.0f, n.magnitude, 1e-3f, id + ": a normal is not of length one");
            }
            Vector3 size = model.Bounds.size;
            if (id == ThrowingStoneKinds.Brick)
            {
                Assert.AreEqual(StoneShape.BrickWidth, size.x, 1e-3f);
                Assert.AreEqual(StoneShape.BrickLength, size.y, 1e-3f);
                Assert.AreEqual(StoneShape.BrickThickness, size.z, 1e-3f);
            }
        }

        /// <summary>Owner: "a large rock around the same size maybe a bit bigger".</summary>
        [Test]
        public void TheRockIsAboutTheBricksSizeAndALittleBigger()
        {
            Bounds brick = StoneShape.For(ThrowingStoneKinds.Brick).Build().Bounds;
            Bounds rock = StoneShape.For(ThrowingStoneKinds.Rock).Build().Bounds;
            float brickBulk = brick.size.x * brick.size.y * brick.size.z;
            float rockBulk = rock.size.x * rock.size.y * rock.size.z;
            Assert.Greater(rock.size.magnitude, brick.size.magnitude * 0.9f, "the rock is much smaller than the brick");
            Assert.Greater(rockBulk, brickBulk, "the rock is not bigger than the brick");
            Assert.Less(rockBulk, brickBulk * 5.0f, "the rock is far bigger than the brick");
        }

        [Test]
        public void ItIsHeldOnThePalmsSideAndNeverThroughTheBackOfTheHand([Values(ThrowingStoneKinds.Brick, ThrowingStoneKinds.Rock)] string id)
        {
            StoneShape shape = StoneShape.For(id);
            Bounds bounds = shape.Build().Bounds;
            Assert.LessOrEqual(bounds.max.z, StoneShape.PalmAt + 0.01f, id + " goes through the palm into the back of the hand");
            Assert.Greater(bounds.max.z, StoneShape.PalmAt - 0.03f, id + " does not touch the palm: it floats off the hand");
            Assert.IsTrue(bounds.Contains(shape.Centre), id + "'s middle is outside it");
            Assert.Greater(Vector3.Distance(shape.Tip, Vector3.zero), Vector3.Distance(shape.Centre, Vector3.zero), id + "'s far end is nearer the fist than its middle");
        }

        /// <summary>The owner's brick, made in Meshy lying any way round: turned to the hand, at the brick's length, its faces still looking out.</summary>
        [Test]
        public void AModelMadeElsewhereIsTurnedIntoTheHandAtTheBricksLengthAndStillFacesOut()
        {
            StoneShape shape = StoneShape.For(ThrowingStoneKinds.Brick);
            // Long along X, deep along Y, thin along Z: Meshy's brick lay so (1.90 x 0.95 x 0.60).
            StoneShape.Model lying = StoneShape.RoundedBox(new Vector3(0.95f, 0.475f, 0.3f), 0.02f, new Vector3(5.0f, 1.0f, -2.0f));
            StoneShape.Model held = shape.Fitted(lying.Vertices.ToArray(), lying.Normals.ToArray(), lying.Triangles.ToArray());
            Bounds bounds = held.Bounds;
            Assert.AreEqual(StoneShape.BrickLength, bounds.size.y, 1e-3f, "its longest side is not along the hand's Y at the brick's length");
            Assert.AreEqual(StoneShape.BrickLength * 0.5f, bounds.size.x, 1e-3f, "its proportions changed");
            Assert.AreEqual(StoneShape.BrickLength * 0.6f / 1.9f, bounds.size.z, 1e-3f, "its thinnest side is not against the palm");
            Assert.Less(Vector3.Distance(bounds.center, shape.Centre), 1e-3f, "its middle is not where the brick goes");
            float volume = 0.0f;
            for (int t = 0; t < held.Triangles.Count; t += 3)
            {
                Vector3 a = held.Vertices[held.Triangles[t]] - shape.Centre, b = held.Vertices[held.Triangles[t + 1]] - shape.Centre,
                    c = held.Vertices[held.Triangles[t + 2]] - shape.Centre;
                volume += Vector3.Dot(a, Vector3.Cross(b, c));
            }
            Assert.Greater(volume, 0.0f, "turned into the hand it was mirrored: inside out");
        }

#if UNITY_EDITOR
        /// <summary>Owner: "lower the face count to a reasonable amount", "as low as possible while maintaining the brick shape".</summary>
        [Test]
        public void TheBrickInTheGameIsTheOwnersModelTrimmedLow()
        {
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ThrowingStoneKinds.PrefabPath(ThrowingStoneKinds.Brick));
            Assert.IsNotNull(prefab, "no brick -- rebuild the scene");
            Mesh mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            TestContext.WriteLine($"the brick is {mesh.triangles.Length / 3} triangles");
            Assert.LessOrEqual(mesh.triangles.Length / 3, 400, "the brick is not trimmed low");
            Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(StoneShape.For(ThrowingStoneKinds.Brick).ModelPath), "the owner's brick is missing");
            Assert.AreEqual(StoneShape.BrickLength, mesh.bounds.size.y, 0.01f);
        }
#endif

        [Test]
        public void TheRockIsTheSameRockEveryTime()
        {
            StoneShape.Model one = StoneShape.For(ThrowingStoneKinds.Rock).Build();
            StoneShape.Model two = StoneShape.For(ThrowingStoneKinds.Rock).Build();
            Assert.AreEqual(one.Vertices.Count, two.Vertices.Count);
            for (int i = 0; i < one.Vertices.Count; i++)
            {
                Assert.AreEqual(one.Vertices[i], two.Vertices[i]);
            }
        }
    }
}
