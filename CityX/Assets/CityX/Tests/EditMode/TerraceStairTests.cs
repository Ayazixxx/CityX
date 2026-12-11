using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The stairs of the terraced blocks (docs/OPEN_SPACE.md section 14; owner, 2026-12-10: "perhaps cool staircases like the images
    /// attached"; "just make it functional and walkable like a real city"): each goes from what it comes down from (the terrace above,
    /// or the street's pavement) to the terrace below in steps a body climbs, lies on the lower terrace's ground inside its block, and
    /// has nothing of the square's standing on it.
    /// </summary>
    public sealed class TerraceStairTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));
        private static PlanWorld Plan => World.Plan;

        [Test]
        public void EveryStairGoesFromTheTopOfItsWallToTheTerraceBelowInStepsABodyClimbs()
        {
            int between = 0, fromStreet = 0, blocksWithWalls = 0, blocksWithStairs = 0;
            foreach (BlockTerraces block in Plan.Fields.Terraces.Blocks)
            {
                List<TerraceStair> stairs = TerraceStairs.Of(block, Plan.Fields.StreetHeight);
                bool walls = false;
                for (int k = 1; k < block.Count; k++) walls |= block.Heights[k] - block.Heights[k - 1] >= TerraceStairs.LeastWall;
                if (walls) blocksWithWalls++;
                if (walls && stairs.Exists(stair => !stair.FromStreet)) blocksWithStairs++;
                foreach (TerraceStair stair in stairs)
                {
                    string which = $"block {block.Block}, the stair at ({stair.Top.X:0.0}, {stair.Top.Y:0.0})";
                    if (stair.FromStreet) fromStreet++;
                    else between++;
                    Assert.Greater(stair.TopHeight - stair.BottomHeight, TerraceStairs.LeastWall - 1e-9, $"{which}: a stair down a wall a body steps");
                    Assert.AreEqual(1.0, stair.Along.Length, 1e-9);
                    Assert.AreEqual(0.0, Vec2.Dot(stair.Along, stair.Out), 1e-9, $"{which}: not square to its wall");
                    // The top landing is level with what it comes down from; each step after it is one rise down; the last is one rise
                    // over the terrace.
                    Assert.AreEqual(stair.TopHeight, stair.Treads[0].Top, 1e-9, $"{which}: its top landing is not level with the top of its wall");
                    Assert.AreEqual(TerraceStairs.Landing, stair.Treads[0].S1 - stair.Treads[0].S0, 1e-9);
                    for (int i = 1; i < stair.Treads.Count; i++)
                    {
                        StairTread above = stair.Treads[i - 1], t = stair.Treads[i];
                        Assert.AreEqual(above.S1, t.S0, 1e-9, $"{which}: a gap between two steps");
                        double down = above.Top - t.Top;
                        Assert.IsTrue(down >= -1e-9 && down <= TerraceStairs.MostRise + 1e-9, $"{which}: step {i} is {down:0.000} m down from the one before");
                    }
                    double last = stair.Treads[stair.Treads.Count - 1].Top - stair.BottomHeight;
                    Assert.IsTrue(last > 0.0 && last <= TerraceStairs.MostRise + 1e-9, $"{which}: its lowest step stands {last:0.000} m over the terrace");
                    // It lies on the lower terrace, inside the block.
                    int lower = block.TerraceAt(stair.At(stair.Length * 0.5, stair.Width * 0.5));
                    Assert.AreEqual(stair.BottomHeight, block.Heights[lower], 1e-9, $"{which}: not on the terrace it goes down to");
                    foreach ((double s, double w) in new[] { (0.2, 0.2), (stair.Length - 0.2, 0.2), (stair.Length - 0.2, stair.Width - 0.2), (0.2, stair.Width - 0.2), (stair.Length + 1.2, stair.Width * 0.5) })
                    {
                        Vec2 p = stair.At(s, w);
                        Assert.IsTrue(block.Holds(p), $"{which}: it reaches out of its block at ({p.X:0.0}, {p.Y:0.0})");
                        Assert.AreEqual(stair.BottomHeight, block.HeightAt(p), 1e-9, $"{which}: it lies across onto another terrace");
                    }
                    // What it comes down from is there, behind the wall at its head.
                    Vec2 head = stair.At(TerraceStairs.Landing * 0.5, -0.4);
                    double behind = stair.FromStreet ? Plan.Fields.StreetHeight(head.X, head.Y) : Plan.GroundHeight(head.X, head.Y);
                    Assert.AreEqual(stair.TopHeight, behind, stair.FromStreet ? 0.35 : 1e-6, $"{which}: its head is not at the level of what lies behind its wall");
                }
            }
            Debug.Log($"[TerraceStairs] {between} stairs between terraces ({blocksWithStairs} of {blocksWithWalls} blocks with a wall between two have one), {fromStreet} down from the street");
            Assert.Greater(between, 10, "hardly a stair between two terraces");
            Assert.Greater(fromStreet, 3, "hardly a stair down from the street");
        }

        [Test]
        public void NothingOfASquareStandsOnItsStairs()
        {
            int checkedStairs = 0;
            foreach (BlockTerraces block in Plan.Fields.Terraces.Blocks)
            {
                OpenSpaceLayout layout = OpenSpace.LayoutFor(Plan, block.Block);
                if (layout == null) continue;
                foreach (TerraceStair stair in TerraceStairs.Of(block, Plan.Fields.StreetHeight))
                {
                    checkedStairs++;
                    foreach (OpenPiece piece in layout.Pieces)
                    {
                        Assert.IsFalse(stair.Covers(piece.At, 0.3, 1.5), $"block {block.Block}: a {piece.Kind} stands on a stair or at its foot, at ({piece.At.X:0.0}, {piece.At.Y:0.0})");
                    }
                }
            }
            Assert.Greater(checkedStairs, 10);
        }
    }
}
