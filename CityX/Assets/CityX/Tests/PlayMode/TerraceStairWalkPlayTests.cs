using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A terraced block's stair is walked (owner, 2026-12-10: "just make it functional and walkable like a real city"): the real player
    /// controller, in a real streamed city, climbs the stair between two terraces nearest the spawn from the lower terrace to its top
    /// landing, steps off it onto the upper terrace through the gap in the parapet, and walks back down.
    /// </summary>
    public sealed class TerraceStairWalkPlayTests
    {
        private const int Seed = CitySeed.Default;
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _made.Clear();
        }

        [UnityTest]
        public IEnumerator TheRealPlayerClimbsAStairFromOneTerraceToTheNextAndWalksBackDown()
        {
            var world = new CityWorld(Seed);
            PlanWorld plan = world.Plan;
            plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            TerraceStair stair = null;
            double nearest = double.MaxValue;
            foreach (BlockTerraces block in plan.Fields.Terraces.Blocks)
            {
                foreach (TerraceStair candidate in TerraceStairs.Of(block, plan.Fields.StreetHeight))
                {
                    double away = (candidate.Top - spawn).Length;
                    if (!candidate.FromStreet && candidate.TopHeight - candidate.BottomHeight > 1.5 && away < nearest)
                    {
                        nearest = away;
                        stair = candidate;
                    }
                }
            }
            Assert.IsNotNull(stair, "no stair between two terraces in the city");
            float lift = CitySurfaceBuilder.RoadLift + CitySurfaceBuilder.KerbHeight;
            Vec2 middle = stair.At(stair.Length * 0.5, stair.Width * 0.5);
            StairLaneWalkPlayTests.City(_made, Seed, new Vector3((float)middle.X, (float)stair.BottomHeight, (float)middle.Y), stair.Length + 40.0);
            yield return null;

            // Along the stair's middle, from two metres past its foot to the middle of its top landing.
            Vec2 origin = stair.At(0.0, stair.Width * 0.5);
            double foot = stair.Length + 2.0, landing = TerraceStairs.Landing * 0.5;
            double Surface(double s)
            {
                if (s >= stair.Length) return stair.BottomHeight + lift;
                foreach (StairTread t in stair.Treads)
                {
                    if (s >= t.S0 && s <= t.S1) return t.Top + lift;
                }
                return stair.TopHeight + lift;
            }
            Vec2 start = origin + stair.Along * foot;
            var body = new PlayerLocomotion[1];
            yield return StairLaneWalkPlayTests.Player(_made, new Vector3((float)start.X, (float)stair.BottomHeight + lift + 0.1f, (float)start.Y), body);
            var result = new float[2];
            yield return StairLaneWalkPlayTests.Walk(body[0], origin, stair.Along, 0.0, foot, landing, Surface, result);
            Assert.Less(result[0], landing + 0.6f, $"the body did not climb the stair: it stopped {result[0]:0.0} m from its head (the stair is {stair.Length:0.0} m long)");
            Assert.Less(result[1], 0.45f, $"climbing, the body stood {result[1]:0.00} m off the steps");
            Assert.AreEqual(stair.TopHeight + lift, body[0].transform.position.y, 0.15f, "at the head of the stair the body is not at the upper terrace's level");

            // Off the landing onto the upper terrace, through the gap in the parapet (the way from the wall is -Out).
            Vec2 onto = stair.At(landing, 0.0);
            yield return StairLaneWalkPlayTests.Walk(body[0], onto, -stair.Out, 0.0, -stair.Width * 0.5, 2.5, s => stair.TopHeight + lift, result);
            Assert.Greater(result[0], 2.0f, $"the body could not step off the landing onto the upper terrace: it got {result[0]:0.0} m past the wall");
            Assert.AreEqual(stair.TopHeight + lift, body[0].transform.position.y, 0.15f, "on the upper terrace the body is not at its level");

            // And back: onto the landing, down the stair to the lower terrace.
            yield return StairLaneWalkPlayTests.Walk(body[0], onto, -stair.Out, 0.0, result[0], -stair.Width * 0.5, s => stair.TopHeight + lift, result);
            yield return StairLaneWalkPlayTests.Walk(body[0], origin, stair.Along, 0.0, landing, foot, Surface, result);
            Assert.Greater(result[0], foot - 0.6f, $"the body did not walk back down: it stopped {result[0]:0.0} m along a stair {stair.Length:0.0} m long");
            Assert.AreEqual(stair.BottomHeight + lift, body[0].transform.position.y, 0.15f, "at the foot of the stair the body is not on the lower terrace");
        }
    }
}
