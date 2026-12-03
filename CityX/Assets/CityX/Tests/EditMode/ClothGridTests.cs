using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The grid a garment's cloth is read on (ClothGrid): one number a cell, none where no cloth is.</summary>
    public sealed class ClothGridTests
    {
        [Test]
        public void ACellKeepsTheSmallestOrTheLargestPutInItAndTheRestHaveNothing()
        {
            var grid = new ClothGrid(-3, 5, 4, 9);
            Assert.IsFalse(grid.TryGet(-3, 5, out _), "something in a new grid");
            grid.KeepSmallest(-3, 5, 2.0f);
            grid.KeepSmallest(-3, 5, 3.0f);
            grid.KeepSmallest(-3, 5, -1.0f);
            grid.KeepLargest(4, 9, 2.0f);
            grid.KeepLargest(4, 9, 3.0f);
            grid.KeepLargest(4, 9, -1.0f);
            Assert.IsTrue(grid.TryGet(-3, 5, out float smallest));
            Assert.AreEqual(-1.0f, smallest);
            Assert.IsTrue(grid.TryGet(4, 9, out float largest));
            Assert.AreEqual(3.0f, largest);
            Assert.AreEqual(2, grid.Count);
            Assert.IsFalse(grid.TryGet(0, 7, out _), "a cell nothing was put in");
        }

        [Test]
        public void ThereIsNothingOutsideItAndPuttingThereDoesNothing()
        {
            var grid = new ClothGrid(0, 0, 1, 1);
            foreach ((int x, int y) in new[] { (-1, 0), (2, 0), (0, -1), (0, 2) })
            {
                grid.KeepLargest(x, y, 1.0f);
                Assert.IsFalse(grid.TryGet(x, y, out _), $"({x}, {y})");
            }
            Assert.AreEqual(0, grid.Count);
        }

        [Test]
        public void LaidOverPointsItHoldsEveryOneOfThem()
        {
            var points = new[] { new Vector3(-0.31f, 1.02f, 0.0f), new Vector3(0.44f, 0.18f, 1.0f), new Vector3(0.0f, 1.5f, 2.0f) };
            ClothGrid grid = ClothGrid.Over(points, 0.02f);
            foreach (Vector3 p in points)
            {
                grid.KeepLargest(Mathf.FloorToInt(p.x / 0.02f), Mathf.FloorToInt(p.y / 0.02f), p.z);
            }
            Assert.AreEqual(points.Length, grid.Count);
            Assert.AreEqual(0, ClothGrid.Over(new Vector3[0], 0.02f).Count);
        }
    }
}
