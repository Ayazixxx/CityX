using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The open blocks cut level into the hills (docs/OPEN_SPACE.md section 14; owner, 2026-12-10: "plazas like this really shouldnt be on
    /// slanted parts of the terrain ... dont be afraid to dig into or flatten parts of the terrain"): a block that rises across is one or
    /// more level terraces stepping up its fall line; each lies at the lowest its street stands along the terrace's own stretch of the
    /// block's edge, so it meets the pavement there and stands under it everywhere else; the ground inside the block is the terrace's
    /// level and the ground outside it is untouched.
    /// </summary>
    public sealed class OpenTerraceTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));
        private static PlanWorld Plan => World.Plan;

        /// <summary>Points round a block's edge a metre apart, a hair inside it.</summary>
        private static IEnumerable<Vec2> RoundTheEdge(BlockTerraces block, double inside)
        {
            Vec2 middle = PlanMath.Centroid(block.Ring);
            for (int i = 0; i < block.Ring.Length; i++)
            {
                Vec2 a = block.Ring[i], b = block.Ring[(i + 1) % block.Ring.Length];
                int steps = Mathf.Max(1, Mathf.CeilToInt((float)(b - a).Length));
                for (int k = 0; k < steps; k++)
                {
                    Vec2 p = a + (b - a) * ((double)k / steps);
                    Vec2 inward = middle - p;
                    yield return p + inward / inward.Length * inside;
                }
            }
        }

        [Test]
        public void ABlockThatRisesIsLevelTerracesAndOneThatHardlyDoesIsLeft()
        {
            OpenTerraces terraces = Plan.Fields.Terraces;
            Assert.IsNotNull(terraces, "the plan levels no open block");
            int levelled = 0, left = 0, stepped = 0;
            foreach (int index in Plan.Data.PlazaBlocks)
            {
                PlanBlock block = Plan.Data.Blocks[index];
                if (block.Outer == null) continue;
                double low = double.MaxValue, high = double.MinValue;
                foreach (Vec2 p in block.Outer)
                {
                    double h = Plan.Fields.StreetHeight(p.X, p.Y);
                    low = System.Math.Min(low, h);
                    high = System.Math.Max(high, h);
                }
                BlockTerraces of = terraces.Of(index);
                if (of == null)
                {
                    left++;
                    Assert.Less(high - low, OpenTerraces.LeastRise + 0.3, $"block {index} rises {high - low:0.0} m and is not levelled");
                    continue;
                }
                levelled++;
                if (of.Count > 1) stepped++;
                for (int k = 1; k < of.Count; k++)
                {
                    double step = of.Heights[k] - of.Heights[k - 1];
                    Assert.IsTrue(step == 0.0 || step >= OpenTerraces.SameLevel, $"block {index}: terrace {k} stands {step:0.00} m over the one below: neither a level nor a wall");
                    Assert.Greater(of.Edges[k], of.Edges[k - 1], $"block {index}: terrace {k} has no depth");
                }
            }
            Debug.Log($"[Terraces] {levelled} open blocks levelled ({stepped} in more than one terrace), {left} left as they lie");
            Assert.Greater(levelled, 10, "hardly an open block levelled in a city of hills");
            Assert.Greater(stepped, 0, "no block steep enough to step: nothing checks the terraces");
        }

        [Test]
        public void EveryTerraceMeetsItsStreetAtItsLowEndAndStandsUnderItElsewhere()
        {
            foreach (BlockTerraces block in Plan.Fields.Terraces.Blocks)
            {
                var nearest = new double[block.Count];
                for (int k = 0; k < block.Count; k++) nearest[k] = double.MaxValue;
                foreach (Vec2 p in RoundTheEdge(block, 0.0))
                {
                    int k = block.TerraceAt(p);
                    double over = Plan.Fields.StreetHeight(p.X, p.Y) - block.Heights[k];
                    Assert.GreaterOrEqual(over, -0.02, $"block {block.Block}: terrace {k} stands over its street at ({p.X:0.0}, {p.Y:0.0})");
                    nearest[k] = System.Math.Min(nearest[k], over);
                }
                // Every level is at grade with the street somewhere along its edge: each terrace is, or one of the bands lying at its
                // level beside it (two bands of one terrace) is.
                for (int k = 0; k < block.Count; k++)
                {
                    bool atGrade = false;
                    for (int j = 0; j < block.Count && !atGrade; j++)
                    {
                        bool oneLevel = true;
                        for (int m = System.Math.Min(j, k); m < System.Math.Max(j, k) && oneLevel; m++) oneLevel = block.Heights[m] == block.Heights[m + 1];
                        atGrade = oneLevel && nearest[j] <= 0.05;
                    }
                    Assert.IsTrue(atGrade, $"block {block.Block}: terrace {k} is {nearest[k]:0.00} m under its street at the nearest: no way onto it without stairs");
                }
            }
        }

        [Test]
        public void TheGroundInALevelledBlockIsItsTerraceAndTheGroundOutsideIsTheStreets()
        {
            int inside = 0, outside = 0;
            foreach (BlockTerraces block in Plan.Fields.Terraces.Blocks)
            {
                foreach (Vec2 p in RoundTheEdge(block, 0.5))
                {
                    if (!block.Holds(p)) continue;   // a hair inside a concave corner can be outside
                    Assert.AreEqual(block.HeightAt(p), Plan.GroundHeight(p.X, p.Y), 1e-9, $"block {block.Block}: the ground is not its terrace's level");
                    inside++;
                }
                foreach (Vec2 p in RoundTheEdge(block, -0.5))
                {
                    if (block.Holds(p) || Plan.Fields.Terraces.At(p.X, p.Y) != null) continue;
                    Assert.AreEqual(Plan.Fields.StreetHeight(p.X, p.Y), Plan.GroundHeight(p.X, p.Y), 1e-9, $"block {block.Block}: the pavement outside it moved");
                    outside++;
                }
                Vec2 middle = PlanMath.Centroid(block.Ring);
                if (block.Holds(middle))
                {
                    Assert.AreSame(block, Plan.Fields.Terraces.At(middle.X, middle.Y));
                }
            }
            Assert.Greater(inside, 1000);
            Assert.Greater(outside, 1000);
        }

        [Test]
        public void EveryMachineCutsTheSameTerraces()
        {
            PlanWorld again = new CityWorld(CitySeed.Default).Plan;
            IReadOnlyList<BlockTerraces> a = Plan.Fields.Terraces.Blocks, b = again.Fields.Terraces.Blocks;
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Block, b[i].Block);
                CollectionAssert.AreEqual(a[i].Heights, b[i].Heights);
                CollectionAssert.AreEqual(a[i].Edges, b[i].Edges);
            }
        }
    }
}
