using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Walks down the real city's streets (docs/HOBO.md; owner, 2026-12-02: "make them walk down the sidewalks and wait for traffic lights to turn green to
    /// cross streets"), and how a hobo takes trouble (HoboNerves).
    /// </summary>
    public sealed class StreetStrollTests
    {
        private const float Dt = 0.1f, WalkSpeed = 2.0f;

        private static PlanWorld _plan;

        private static PlanWorld Plan => _plan ??= new CityWorld(CitySeed.Default).Plan;

        [Test]
        public void NobodyWaitsToCrossStandingInAnotherRoad()
        {
            var crossings = new List<StreetCrossing>();
            int seen = 0;
            for (int block = 0; block < Plan.Data.Blocks.Count; block++)
            {
                PlanBlock at = Plan.Data.Blocks[block];
                if (at.Inner == null || at.Inner.Count != at.Poly.Count) continue;
                for (int corner = 0; corner < at.Poly.Count; corner++)
                {
                    StreetCrossings.At(Plan, block, corner, crossings);
                    foreach (StreetCrossing crossing in crossings)
                    {
                        seen++;
                        Assert.LessOrEqual(StreetCrossings.OntoARoad(Plan, crossing.From), 0.1, $"block {block}, corner {corner}");
                        Assert.LessOrEqual(StreetCrossings.OntoARoad(Plan, crossing.To), 0.1, $"block {block}, corner {corner}");
                    }
                }
            }
            Assert.Greater(seen, 100);
        }

        [Test]
        public void WalkersKeepToThePavementsAndCrossOnlyWhenTheyMay()
        {
            int crossings = 0, atLights = 0, waits = 0, strayed = 0, steps = 0;
            var junctions = new List<TrafficJunction>();
            foreach (TrafficJunction junction in Plan.Traffic.Junctions)
            {
                if (junction != null && junction.Control == JunctionControl.Signal) junctions.Add(junction);
            }
            Assert.Greater(junctions.Count, 10, "setup: no lights in the city");
            for (int walker = 0; walker < 40; walker++)
            {
                Vec2 start = junctions[walker * 7 % junctions.Count].Node.P;
                if (!StreetCrossings.TryNearestPavement(Plan, start, 40.0, 0.5, out _, out _, out Vec2 at)) continue;
                var stroll = new StreetStroll(Plan, 1000 + walker);
                var position = new Vector2((float)at.X, (float)at.Y);
                var before = StreetStroll.Stage.Lost;
                float waited = 0.0f;
                for (int i = 0; i < 6000; i++)   // ten minutes
                {
                    double clock = walker * 13.0 + i * Dt;
                    bool street = stroll.Tick(position, true, clock, false, Dt);
                    if (stroll.Now == StreetStroll.Stage.Waiting) waited += Dt;
                    if (stroll.Now == StreetStroll.Stage.Crossing && before == StreetStroll.Stage.Waiting)
                    {
                        Assert.IsTrue(stroll.At.MayStepOff(clock, false), "he stepped off against the lights");
                        crossings++;
                        if (stroll.At.HasLights)
                        {
                            atLights++;
                            Assert.AreEqual(WalkLamp.Walk, stroll.At.Junction.Timing.PedestrianAt(stroll.At.Junction.Major[stroll.At.Leg], clock));
                            if (waited > StreetStroll.LookSecondsMax + 1.0f) waits++;
                        }
                        waited = 0.0f;
                    }
                    before = stroll.Now;
                    if (!street || !stroll.Walks) continue;
                    position = Vector2.MoveTowards(position, stroll.Aim(position), WalkSpeed * Dt);
                    steps++;
                    if (stroll.Now != StreetStroll.Stage.Crossing && StreetCrossings.OntoARoad(Plan, new Vec2(position.x, position.y)) > 0.3) strayed++;
                }
            }
            Debug.Log($"CityX: {crossings} crossings, {atLights} at lights, {waits} after a wait; {strayed} of {steps} steps on a road outside a crossing");
            Assert.Greater(crossings, 100, "they hardly ever cross");
            Assert.Greater(atLights, 20, "they hardly ever cross at lights");
            Assert.Greater(waits, 10, "nobody ever waits for the lights");
            Assert.Less(strayed, steps * 0.01f, "they walk in the road");
        }

        /// <summary>Pushed to the kerb by something in his way, he is back on his line a few strides on.</summary>
        [Test]
        public void PushedAsideHeComesBackToTheMiddleOfThePavement()
        {
            TrafficJunction junction = System.Array.Find(Plan.Traffic.Junctions, j => j != null && j.Control == JunctionControl.Signal);
            Assert.IsTrue(StreetCrossings.TryNearestPavement(Plan, junction.Node.P, 40.0, 0.5, out _, out _, out Vec2 at));
            for (int seed = 0; seed < 50; seed++)
            {
                var stroll = new StreetStroll(Plan, seed);
                var position = new Vector2((float)at.X, (float)at.Y);
                stroll.Tick(position, true, 0.0, false, Dt);
                Vector2 line = stroll.Goal - position;
                if (line.magnitude < 30.0f) continue;
                for (int i = 0; i < 30; i++) position = Vector2.MoveTowards(position, stroll.Aim(position), WalkSpeed * Dt);
                Vector2 across = Vector2.Perpendicular(line.normalized);
                Vector2 pushed = position + across * 2.0f;
                for (int i = 0; i < 60; i++) pushed = Vector2.MoveTowards(pushed, stroll.Aim(pushed), WalkSpeed * Dt);   // six seconds
                Assert.Less(Mathf.Abs(Vector2.Dot(pushed - position, across)), 0.6f, "he goes on beside his line");
                return;
            }
            Assert.Fail("setup: no long side from here");
        }

        [Test]
        public void NobodyStepsOffOnTheHandOrTheFlashingHand()
        {
            foreach (TrafficJunction junction in Plan.Traffic.Junctions)
            {
                if (junction == null || junction.Control != JunctionControl.Signal) continue;
                for (int leg = 0; leg < junction.Legs.Length; leg++)
                {
                    if (!junction.Signalled(leg)) continue;
                    var crossing = new StreetCrossing { Junction = junction, Leg = leg };
                    for (double clock = 0.0; clock < junction.Timing.Cycle; clock += 0.5)
                    {
                        Assert.AreEqual(junction.Timing.PedestrianAt(junction.Major[leg], clock) == WalkLamp.Walk, crossing.MayStepOff(clock, false));
                    }
                }
                return;
            }
            Assert.Fail("no lights in the city");
        }

        [Test]
        public void SomethingInTheWayTurnsHimRoundAndThreeTimesHeGivesTheStreetUp()
        {
            TrafficJunction junction = System.Array.Find(Plan.Traffic.Junctions, j => j != null && j.Control == JunctionControl.Signal);
            Assert.IsTrue(StreetCrossings.TryNearestPavement(Plan, junction.Node.P, 40.0, 0.5, out _, out _, out Vec2 at));
            var stroll = new StreetStroll(Plan, 5);
            var held = new Vector2((float)at.X, (float)at.Y);
            stroll.Tick(held, true, 0.0, false, Dt);
            Vector2 first = stroll.Goal;
            bool turned = false, gaveUp = false;
            for (float t = 0.0f; t < 60.0f && !gaveUp; t += Dt)
            {
                gaveUp = !stroll.Tick(held, true, t, false, Dt);
                turned |= stroll.Goal != first;
            }
            Assert.IsTrue(turned, "he pushed on at what he could not pass");
            Assert.IsTrue(gaveUp, "he never gave up a street he cannot walk");
        }

        [Test]
        public void MostHobosRunFromGunfireAndAFewAreBold()
        {
            int bold = 0, fights = 0;
            for (int seed = 0; seed < 10000; seed++)
            {
                if (HoboNerves.IsBold(seed))
                {
                    bold++;
                    Assert.IsTrue(HoboNerves.FightsWhenShot(seed), "a bold one runs when he is shot himself");
                }
                if (HoboNerves.FightsWhenShot(seed)) fights++;
            }
            Assert.AreEqual(HoboNerves.BoldShare, bold / 10000.0f, 0.015f);
            Assert.AreEqual(HoboNerves.FightsWhenShotShare, fights / 10000.0f, 0.02f);
            Assert.Less(HoboNerves.JoinsInShare, 0.5f, "most of the time they just watch");
        }

        [Test]
        public void TheWayOutIsAwayFromTheShotAndRoundAWall()
        {
            Assert.AreEqual(0.0f, Mathf.DeltaAngle(0.0f, HoboNerves.WayOut(Vector3.zero, Vector3.back * 5.0f, _ => 1.0f)), 0.1f, "not straight away");
            float way = HoboNerves.WayOut(Vector3.zero, Vector3.back * 5.0f, direction => direction.z > 0.9f ? 0.0f : 1.0f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0.0f, way)), 20.0f, "into the wall");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0.0f, way)), 100.0f, "back at the shooter");
        }
    }
}
