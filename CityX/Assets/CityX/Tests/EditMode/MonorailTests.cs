using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The monorail (World/Plan/MonorailPlanner, docs/LAYERED_CITY_PLAN.md): one line through every district centre along the streets, high
    /// enough over them and over the expressways, never too steep, level through its stations; stations a walk apart with stairs that
    /// reach the pavement; piers out of the junctions and the buildings; the same on every machine.
    /// </summary>
    public sealed class MonorailTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private static PlanWorld Plan => World.Plan;

        private static MonorailNetwork Monorail => MonorailPlan.For(Plan);

        [Test]
        public void OneLineJoinsEveryDistrictCentre()
        {
            MonorailNetwork monorail = Monorail;
            Assert.GreaterOrEqual(Plan.Data.Centres.Count, 2, "setup: a city of one centre has nothing to join");
            Assert.AreEqual(1, monorail.Lines.Count);
            MonorailLine line = monorail.Lines[0];
            Assert.Greater(line.Length, 1000.0);
            var served = new HashSet<int>();
            foreach (int id in line.Stations)
            {
                MonorailStation station = monorail.Stations[id];
                Assert.AreEqual(id, station.Id);
                if (station.Centre >= 0)
                {
                    served.Add(station.Centre);
                    Assert.Less((station.P - Plan.Data.Centres[station.Centre]).Length, 2.0 * MonorailPlanner.StationSlide,
                        $"station {id}: far from the centre it is the station of");
                }
            }
            Assert.AreEqual(Plan.Data.Centres.Count, served.Count, "a district centre with no station");
            Assert.IsTrue(monorail.Stations[line.Stations[0]].End && monorail.Stations[line.Stations[line.Stations.Count - 1]].End, "the line's ends are not stations");
            for (int i = 1; i < line.S.Length; i++)
            {
                Assert.That(line.S[i] - line.S[i - 1], Is.EqualTo(MonorailPlanner.Step).Within(MonorailPlanner.Step * 0.5), "the line's points are not a step apart");
            }
        }

        [Test]
        public void TheBeamIsOverTheStreetsAndTheDecksNeverTooSteepAndThroughNoBuilding()
        {
            MonorailLine line = Monorail.Lines[0];
            for (int i = 0; i < line.P.Length; i++)
            {
                Vec2 p = line.P[i];
                double ground = Plan.GroundHeight(p.X, p.Y);
                Assert.GreaterOrEqual(line.Top[i], ground + MonorailPlanner.RailHeight - 0.01, $"point {i}: the beam is too low over the street");
                double deck = Plan.Data.Expressways.DeckOver(p, 2.0, out _);
                if (!double.IsNaN(deck))
                {
                    Assert.GreaterOrEqual(line.Top[i] - MonorailNetwork.BeamDepth, deck + 5.0, $"point {i}: the beam is too low over an expressway");
                }
                if (i > 0)
                {
                    double grade = Math.Abs(line.Top[i] - line.Top[i - 1]) / (line.S[i] - line.S[i - 1]);
                    Assert.LessOrEqual(grade, MonorailPlanner.MaxGrade + 0.002, $"point {i}: steeper than a train climbs");
                }
                // (Each beam, with a car's half width and a little more round it.)
                for (int beam = -1; beam <= 1; beam += 2)
                {
                    Vec2 b = line.BeamPoint(i, beam);
                    Assert.Less(Plan.BuildingAtHeight(b.X, line.Top[i] + 1.0, b.Y, 2.0), 0, $"point {i} ({b.X:F0}, {b.Y:F0}): a beam goes through a building");
                }
            }
        }

        [Test]
        public void StationsAreLevelAWalkApartAndTheirStairsReachThePavement()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            double half = MonorailPlanner.StationLength * 0.5;
            MonorailStation before = null;
            foreach (int id in line.Stations)
            {
                MonorailStation station = monorail.Stations[id];
                string where = $"station {id} at ({station.P.X:F0}, {station.P.Y:F0})";
                line.At(station.S - half, out _, out _, out double a);
                line.At(station.S + half, out _, out _, out double b);
                Assert.AreEqual(a, b, 0.05, where + ": not level along its platforms");
                Assert.AreEqual(station.Top, a, 0.05, where);
                Assert.IsTrue(double.IsNaN(Plan.Data.Expressways.DeckOver(station.P, 4.0, out _)), where + ": under an expressway");
                if (before != null)
                {
                    double apart = station.S - before.S;
                    Assert.That(apart, Is.InRange(MonorailPlanner.StationLength * 2.0, MonorailPlanner.StationSpacing * 1.6), where + ": too near the one before, or too far");
                }
                before = station;

                StationShape shape = monorail.ShapeOf(Plan, id);
                Assert.AreEqual(station.Top + StationShape.CarFloor, shape.PlatformTop, 1e-6);
                Assert.Greater(shape.StairOut - StationShape.StairWidth * 0.5, shape.Outer, where + ": its stairs are in its platforms");
                Assert.IsNotEmpty(shape.Columns, where + ": nothing carries it");
                for (int side = 0; side < 2; side++)
                {
                    List<StationStair> stair = shape.Stairs[side];
                    Assert.Greater(stair.Count, 1, where + ": a platform with no stair");
                    Assert.IsTrue(stair[0].IsLanding, where + ": the stair's head is not a landing");
                    Assert.AreEqual(shape.PlatformTop, stair[0].FromY, 1e-6, where + ": the stair's head is not level with the platform");
                    for (int k = 0; k < stair.Count; k++)
                    {
                        StationStair part = stair[k];
                        if (k > 0)
                        {
                            Assert.Less((part.From - stair[k - 1].To).Length, 0.01, where + $": a gap in the stair before part {k}");
                            Assert.AreEqual(stair[k - 1].ToY, part.FromY, 0.001, where + $": a step in the stair before part {k}");
                        }
                        if (part.IsLanding)
                        {
                            Assert.AreEqual(part.FromY, part.ToY, 1e-6, where + ": a landing that slopes");
                            continue;
                        }
                        Assert.LessOrEqual(part.Risers, (int)StationShape.FlightRisers, where + ": a flight too long without a landing");
                        double rise = (part.FromY - part.ToY) / part.Risers;
                        Assert.That(rise, Is.InRange(0.0, StationShape.MaxRiser + 0.001), where + $": a step {rise:F2} m high in part {k}");
                        Assert.AreEqual(part.Risers * StationShape.Tread, (part.To - part.From).Length, 0.01, where + ": treads of another depth");
                    }
                    StationStair last = stair[stair.Count - 1];
                    double ground = Plan.GroundHeight(last.To.X, last.To.Y);
                    Assert.That(last.ToY, Is.InRange(ground - 0.8, ground + 0.25), where + $": its stair ends {last.ToY - ground:F2} m over the street");
                }
            }
        }

        [Test]
        public void TwoBeamsRunBetweenTheEndStationsAndComeTogetherIntoOneAtEach()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            double half = MonorailPlanner.StationLength * 0.5;
            for (int k = 0; k < line.Stations.Count; k++)
            {
                MonorailStation station = monorail.Stations[line.Stations[k]];
                string where = $"station {station.Id}";
                double wanted = station.End ? 0.0 : MonorailNetwork.BeamOut;
                Assert.AreEqual(wanted, station.BeamOut, 1e-9, where + (station.End ? ": an end station with two beams" : ": a station on the way with its beams not full apart"));
                Assert.AreEqual(wanted, line.Out(station.S - half), 1e-9, where + ": its beams move along its platforms");
                Assert.AreEqual(wanted, line.Out(station.S + half), 1e-9, where + ": its beams move along its platforms");
                StationShape shape = monorail.ShapeOf(Plan, station.Id);
                Assert.AreEqual(station.BeamOut + StationShape.PlatformEdge, shape.Edge, 1e-9, where + ": its platforms are not at its beams");
                Assert.That(shape.Width, Is.InRange(StationShape.NarrowPlatform, StationShape.PlatformWidth), where);
            }
            // The two part and meet gently, each a beam's middle either side of the line's; a train's two ways never share a beam between.
            double before = 0.0;
            for (double s = 0.0; s <= line.Length; s += 1.0)
            {
                double out_ = line.Out(s);
                Assert.That(out_, Is.InRange(0.0, MonorailNetwork.BeamOut));
                Assert.LessOrEqual(Math.Abs(out_ - before), 0.08, $"{s:F0} m along: the beams part too sharply for a train");
                before = out_;
                line.At(s, out Vec2 middle, out _, out double top);
                line.BeamAt(s, 1, out Vec2 left, out _, out double leftTop);
                line.BeamAt(s, -1, out Vec2 right, out _, out _);
                Assert.AreEqual(top, leftTop, 1e-9);
                Assert.AreEqual(out_, (left - middle).Length, 0.12, $"{s:F0} m along: the left beam is not where the line says");
                Assert.AreEqual(2.0 * out_, (left - right).Length, 0.24, $"{s:F0} m along: the beams are not either side of the line's middle");
            }
            Assert.AreEqual(-1, MonorailLine.SideOf(1), "a train going on along the line is not on its right");
            Assert.AreEqual(1, MonorailLine.SideOf(-1));
            foreach (MonorailPier pier in monorail.Piers)
            {
                Assert.That(pier.Out, Is.InRange(0.0, MonorailNetwork.BeamOut));
            }
        }

        [Test]
        public void SomeStationsCarryABlockThatFitsItsStreetAndNoFootbridgeCrossesAStation()
        {
            MonorailNetwork monorail = Monorail;
            int blocks = 0, bridgesSeen = 0;
            foreach (MonorailStation station in monorail.Stations)
            {
                StationShape shape = monorail.ShapeOf(Plan, station.Id);
                string where = $"station {station.Id} at ({station.P.X:F0}, {station.P.Y:F0})";
                // No bridge between the buildings either side crosses it, block or no block.
                double front = StationShape.RoadHalfAt(Plan, station.P) + Plan.Data.Config.SidewalkWidth + 4.0;
                var asked = new HashSet<int>();
                for (double along = -StationShape.HalfLength; along <= StationShape.HalfLength; along += 6.0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec2 p = shape.At(along, side * front);
                        int id = Plan.BuildingAt(p.X, p.Y, 0.0);
                        if (id < 0 || !asked.Add(id))
                        {
                            continue;
                        }
                        foreach (Footbridge bridge in Footbridges.For(World, World.Building(id)))
                        {
                            bridgesSeen++;
                            for (int k = 0; k <= 10; k++)
                            {
                                UnityEngine.Vector3 q = UnityEngine.Vector3.Lerp(bridge.StartWorld, bridge.EndWorld, k / 10.0f);
                                double dx = q.x - station.P.X, dz = q.z - station.P.Y;
                                double a = dx * station.Along.X + dz * station.Along.Y, across = dx * station.Along.Perp.X + dz * station.Along.Perp.Y;
                                Assert.IsFalse(Math.Abs(a) < StationShape.HalfLength && Math.Abs(across) < shape.BlockHalf, where + ": a footbridge crosses it");
                            }
                        }
                    }
                }
                if (!shape.HasBlock)
                {
                    Assert.AreEqual(0, station.BlockStoreys);
                    continue;
                }
                blocks++;
                Assert.IsFalse(station.End, where + ": a block over an end station");
                Assert.IsTrue(StationShape.CanCarryABlock(Plan, station), where + ": a block where none can stand");
                Assert.That(station.BlockStoreys, Is.InRange(StationShape.FewestBlockStoreys, StationShape.MostBlockStoreys), where);
                Assert.That(station.BlockLook, Is.InRange(0, StationShape.BlockLooks - 1), where);
                Assert.AreEqual(shape.HallCeiling + StationShape.BlockFloor + station.BlockStoreys * StationShape.BlockStorey, shape.BlockTop, 1e-9);
                Assert.GreaterOrEqual(shape.StairOut - StationShape.StairWidth * 0.5, shape.BlockHalf, where + ": its stairs are in its walls");
                Assert.GreaterOrEqual(shape.PortalHalf, station.BeamOut + MonorailNetwork.CarHalfWidth + 0.3, where + ": the trains' doorway is too narrow for them");
                Assert.Less(shape.PortalHalf, shape.BlockHalf - 1.0, where + ": the trains' doorway is the whole end");
                // Its walls stand clear of every building, from the hall to the roof.
                for (double along = -StationShape.HalfLength; along <= StationShape.HalfLength; along += 4.0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec2 p = shape.At(along, side * shape.BlockHalf);
                        for (double y = shape.PlatformTop; y <= shape.BlockTop; y += 6.0)
                        {
                            Assert.Less(Plan.BuildingAtHeight(p.X, y, p.Y, 1.0), 0, where + $": its wall is in a building {y - station.Ground:F0} m up");
                        }
                    }
                }
            }
            Assert.Greater(blocks, 0, "no station of the city has a block over it");
            Assert.Less(blocks, monorail.Stations.Count - 2, "every station on the way has a block over it: no variety");
            TestContext.WriteLine($"{blocks} blocks; {bridgesSeen} footbridges of the buildings beside the stations looked at");
        }

        [Test]
        public void GateBlocksStandOverStraightLevelStretchesClearOfEverything()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            Assert.IsNotEmpty(monorail.Gates, "no block of the city has the trains running through it between stations");
            MonorailGate before = null;
            foreach (MonorailGate gate in monorail.Gates)
            {
                string where = $"gate {gate.Id} at ({gate.P.X:F0}, {gate.P.Y:F0})";
                Assert.That(gate.HalfLength, Is.InRange(8.0, 20.0), where);
                Assert.That(gate.Storeys, Is.InRange(MonorailGate.FewestStoreys, MonorailGate.MostStoreys), where);
                Assert.That(gate.Look, Is.InRange(0, StationShape.BlockLooks - 1), where);
                if (before != null)
                {
                    Assert.GreaterOrEqual(gate.S - before.S, MonorailGate.Apart - 1e-6, where + ": hard on the one before");
                }
                before = gate;
                foreach (MonorailStation station in monorail.Stations)
                {
                    Assert.Greater(Math.Abs(station.S - gate.S), MonorailPlanner.StationLength * 0.5 + gate.HalfLength + 30.0, where + $": at station {station.Id}");
                }
                // Through it the two beams are full apart, straight along its frame and no higher than its doorway allows.
                for (double d = -gate.HalfLength; d <= gate.HalfLength + 1e-6; d += 2.0)
                {
                    Assert.AreEqual(MonorailNetwork.BeamOut, line.Out(gate.S + d), 1e-9, where + ": the beams are not full apart through it");
                    for (int beam = -1; beam <= 1; beam += 2)
                    {
                        line.BeamAt(gate.S + d, beam, out Vec2 p, out _, out double top);
                        Vec2 expected = gate.At(d, beam * MonorailNetwork.BeamOut);
                        Assert.Less((p - expected).Length, 0.25, where + $": the beam is not where its doorway is, {d:F0} m along it");
                        // (No more than its deck and its doorway have room for: a car's skirts hang 0.85 m under the beam's top, the deck is 1.8 under the highest.)
                        Assert.That(top, Is.InRange(gate.Top - 0.85, gate.Top + 1e-6), where + ": the beam climbs through it");
                    }
                    Assert.IsTrue(double.IsNaN(Plan.Data.Expressways.DeckOver(gate.At(d, 0.0), MonorailGate.HalfWidth, out _)), where + ": under an expressway");
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec2 wall = gate.At(d, side * MonorailGate.HalfWidth);
                        for (double y = gate.Under; y <= gate.BlockTop; y += 5.0)
                        {
                            Assert.Less(Plan.BuildingAtHeight(wall.X, y, wall.Y, 0.4), 0, where + ": its wall is in a building");
                        }
                    }
                }
                Assert.Greater(gate.Under, gate.Ground + 8.0, where + ": nothing drives under it");
                Assert.Greater(gate.DoorTop, gate.Top + MonorailNetwork.CarHeight, where + ": its doorway is lower than a car");
                Assert.Greater(gate.BlockTop, gate.Ceiling + MonorailGate.FewestStoreys * StationShape.BlockStorey - 1e-6, where);
            }
        }

        [Test]
        public void PiersStandOnTheStreetClearOfBuildingsDecksAndStations()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            Assert.Greater(monorail.Piers.Count, line.Length / 60.0, "hardly a pier under the line");
            MonorailPier before = null;
            double longest = 0.0;
            foreach (MonorailPier pier in monorail.Piers)
            {
                string where = $"the pier at ({pier.P.X:F0}, {pier.P.Y:F0})";
                Assert.Less(Plan.BuildingAt(pier.P.X, pier.P.Y, 0.5), 0, where + " stands in a building");
                Assert.IsTrue(double.IsNaN(Plan.Data.Expressways.DeckOver(pier.P, 1.0, out _)), where + " stands under an expressway's deck");
                Assert.AreEqual(Plan.GroundHeight(pier.P.X, pier.P.Y), pier.Ground, 0.01, where);
                Assert.Greater(pier.Underside, pier.Ground + MonorailPlanner.RailHeight - MonorailNetwork.BeamDepth - 0.1, where + ": the beam on it is too low");
                foreach (MonorailStation station in monorail.Stations)
                {
                    Assert.Greater((pier.P - station.P).Length, MonorailPlanner.StationLength * 0.5 - 2.0, where + $" stands in station {station.Id}");
                }
                if (before != null)
                {
                    // (Not across a station: its own columns carry the beam there. Nor over an expressway's deck, where no pier can stand.)
                    Vec2 middle = (pier.P + before.P) * 0.5;
                    double span = (pier.P - before.P).Length;
                    bool station = !double.IsNaN(Plan.Data.Expressways.DeckOver(middle, 2.5, out _));
                    foreach (MonorailStation s in monorail.Stations)
                    {
                        station |= (s.P - middle).Length < span * 0.5;
                    }
                    if (!station)
                    {
                        longest = Math.Max(longest, span);
                    }
                }
                before = pier;
            }
            Assert.Less(longest, 100.0, "a span no beam carries");
        }

        [Test]
        public void TheSameLineIsLaidEveryTime()
        {
            MonorailNetwork one = Monorail, two = MonorailPlanner.Plan(new CityWorld(CitySeed.Default).Plan);
            Assert.AreEqual(one.Lines[0].P.Length, two.Lines[0].P.Length);
            Assert.AreEqual(one.Stations.Count, two.Stations.Count);
            Assert.AreEqual(one.Piers.Count, two.Piers.Count);
            for (int i = 0; i < one.Lines[0].P.Length; i += 7)
            {
                Assert.AreEqual(one.Lines[0].P[i].X, two.Lines[0].P[i].X);
                Assert.AreEqual(one.Lines[0].P[i].Y, two.Lines[0].P[i].Y);
                Assert.AreEqual(one.Lines[0].Top[i], two.Lines[0].Top[i]);
            }
            // And what is in a chunk is found from the chunk.
            MonorailLine line = one.Lines[0];
            int mid = line.P.Length / 2;
            int cx = PlanWorld.ChunkOf(line.P[mid].X), cy = PlanWorld.ChunkOf(line.P[mid].Y);
            Assert.IsTrue(one.BeamsIn(cx, cy).Contains((0, mid)), "a stretch of beam is not in the chunk it begins in");
            MonorailStation station = one.Stations[0];
            Assert.IsTrue(one.StationsIn(PlanWorld.ChunkOf(station.P.X), PlanWorld.ChunkOf(station.P.Y)).Contains(0));
        }
    }
}
