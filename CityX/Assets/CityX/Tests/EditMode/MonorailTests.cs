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
                Assert.Less(Plan.BuildingAtHeight(p.X, line.Top[i] + 1.0, p.Y, 2.0), 0, $"point {i} ({p.X:F0}, {p.Y:F0}): the beam goes through a building");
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
                Assert.Greater(shape.StairOut - StationShape.StairWidth * 0.5, StationShape.PlatformEdge + StationShape.PlatformWidth, where + ": its stairs are in its platforms");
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
