using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The monorail (World/Plan/MonorailPlanner, docs/LAYERED_CITY_PLAN.md): one line through every district centre along one side of
    /// the streets, high enough over them and over the expressways, never too steep, level through its stations; stations a walk apart,
    /// against the fronts of one side, with stair towers on the pavements; every column on a pavement, none in a carriageway or a
    /// building; the same on every machine.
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
                    Assert.Less((station.P - Plan.Data.Centres[station.Centre]).Length, MonorailPlanner.StationSlide * MonorailPlanner.FurtherSlide + 80.0,
                        $"station {id}: far from the centre it is the station of");
                }
            }
            // Every centre has a station of its own; or, where an interchange left it no ground to stand on, one of the line's a walk away.
            for (int c = 0; c < Plan.Data.Centres.Count; c++)
            {
                double nearest = double.MaxValue;
                foreach (int id in line.Stations)
                {
                    nearest = Math.Min(nearest, (monorail.Stations[id].P - Plan.Data.Centres[c]).Length);
                }
                Assert.Less(nearest, served.Contains(c) ? MonorailPlanner.StationSlide * MonorailPlanner.FurtherSlide + 80.0 : MonorailPlanner.StationSpacing * 1.5,
                    $"district centre {c}: no station near it");
            }
            Assert.GreaterOrEqual(served.Count, Plan.Data.Centres.Count - 1, "more than one district centre with no station of its own");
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
        public void StationsAreLevelAWalkApartAndTheirStairsComeDownOntoTheirOwnGround()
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
                    // (A station that found no ground of its own is left out, and the walk past where it would have stood is twice as long.)
                    Assert.That(apart, Is.InRange(MonorailPlanner.StationLength * 2.0, MonorailPlanner.StationSpacing * 3.2), where + ": too near the one before, or too far");
                }
                before = station;

                StationShape shape = monorail.ShapeOf(Plan, id);
                Assert.AreEqual(station.Top + StationShape.CarFloor, shape.PlatformTop, 1e-6);
                Assert.That(shape.Columns.Count, Is.InRange(3, StationShape.Frames), where + ": too few frames under it");
                for (int k = 1; k < shape.Columns.Count; k++)
                {
                    Assert.That(shape.Columns[k] - shape.Columns[k - 1], Is.InRange(6.0, 45.0), where + ": its frames are too near each other or too far apart");
                }
                for (int side = 0; side < 2; side++)
                {
                    // The stair stands beyond one end of its platform, on the station's own ground: the platform runs on onto its
                    // head, in the lane by the cars; the cars pass clear of it.
                    double sign = side == 0 ? 1.0 : -1.0;
                    int end = shape.StairEnd(side);
                    Assert.AreEqual(StationShape.HalfLength, end > 0 ? shape.TowerFrom[side] : -shape.TowerTo[side], 1e-6, where + ": its stair does not begin at an end of its platform");
                    Assert.LessOrEqual(shape.TowerTo[side] - shape.TowerFrom[side], MonorailPlanner.StationStairs, where + ": its stair reaches past the ground the station keeps for it");
                    Assert.GreaterOrEqual(shape.StairOut[side] - StationShape.StairWidth, shape.Edge - 1e-6, where + ": its stair is in the cars' way");
                    Assert.LessOrEqual(shape.StairOut[side] + StationShape.StairWidth, line.HalfAt(station.S) - StationShape.StripMargin + 1e-6, where + ": its stair reaches off the station's ground");
                    List<StationStair> stair = shape.Stairs[side];
                    Assert.Greater(stair.Count, 1, where + ": a platform with no stair");
                    Assert.AreEqual(shape.PlatformTop, stair[0].FromY, 1e-6, where + ": the stair's head is not level with the platform");
                    Assert.IsTrue(stair[0].IsLanding, where + ": the platform does not run on onto a landing at its stair's head");
                    Vec2 head = shape.At(end * StationShape.HalfLength, sign * (shape.Edge + StationShape.StairWidth * 0.5));
                    Assert.Less((stair[0].From - head).Length, 0.01, where + ": its stair's head is not at the end of its platform, in the lane by the cars");
                    int flights = 0;
                    for (int k = 0; k < stair.Count; k++)
                    {
                        StationStair part = stair[k];
                        if (k > 0)
                        {
                            // (Where the stair turns, its landing is two stretches side by side.)
                            double apart = (part.From - stair[k - 1].To).Length;
                            Assert.AreEqual(part.IsLanding && stair[k - 1].IsLanding ? StationShape.StairWidth : 0.0, apart, 0.01, where + $": a gap in the stair before part {k}");
                            Assert.AreEqual(stair[k - 1].ToY, part.FromY, 0.001, where + $": a step in the stair before part {k}");
                        }
                        // Every stretch on the line's own strip: off every street and its pavements, in no building.
                        for (double t = 0.0; t <= 1.0; t += 0.25)
                        {
                            Vec2 q = part.From + (part.To - part.From) * t;
                            Assert.IsTrue(MonorailPlanner.OwnGround(Plan, q, StationShape.StairWidth * 0.5 - 0.1), where + $": part {k} of its stair is over a street or its pavement");
                            Assert.Less(Plan.BuildingAt(q.X, q.Y, StationShape.StairWidth * 0.5 - 0.1), 0, where + $": part {k} of its stair is in a building");
                        }
                        if (part.IsLanding)
                        {
                            Assert.AreEqual(part.FromY, part.ToY, 1e-6, where + ": a landing that slopes");
                            Assert.AreEqual(StationShape.Landing, (part.To - part.From).Length, 0.01, where + $": landing {k} is not a landing's length (room to turn at a run)");
                            continue;
                        }
                        flights++;
                        Assert.AreEqual(shape.Risers[side], part.Risers, where + ": a flight of another length than the one it is under");
                        double rise = (part.FromY - part.ToY) / part.Risers;
                        Assert.That(rise, Is.InRange(0.12, StationShape.MaxRiser + 0.004), where + $": a step {rise:F2} m high in part {k}");
                        // Each flight comes down a body's height and more: whoever walks under the landing it leaves has headroom.
                        Assert.GreaterOrEqual(part.FromY - part.ToY, StationShape.Headroom - 0.05, where + $": the landing over part {k} is too low to walk under");
                        Assert.AreEqual(part.Risers * StationShape.Tread, (part.To - part.From).Length, 0.01, where + ": treads of another depth");
                    }
                    StationStair last = stair[stair.Count - 1];
                    Assert.IsFalse(last.IsLanding, where + ": its stair ends on a landing in the air");
                    Assert.AreEqual(Plan.GroundHeight(last.To.X, last.To.Y), last.ToY, 0.02, where + ": its stair does not end on the ground");
                    // As few flights as its height asks for: a turn is what slows a run.
                    Assert.AreEqual(shape.Flights[side], flights, where);
                    Assert.LessOrEqual(flights, (int)Math.Ceiling((shape.PlatformTop - last.ToY) / StationShape.MostFlightRise + 0.02), where + ": more flights, and more turns, than its height asks for");
                }
                // Its frames: a column under each platform, on the station's own ground, in no building.
                foreach (double along in shape.Columns)
                {
                    foreach (double left in new[] { shape.ColumnOut[0], -shape.ColumnOut[1] })
                    {
                        Vec2 foot = shape.At(along, left);
                        Assert.IsTrue(MonorailPlanner.OwnGround(Plan, foot, MonorailPlanner.ColumnSize * 0.5), where + ": a column of its frames stands on a street or its pavement");
                        Assert.AreEqual(shape.Edge + StationShape.PlatformWidth * 0.5, Math.Abs(left), 1e-6, where + ": a column of its frames is not under its platform");
                        Assert.Less(Plan.BuildingAt(foot.X, foot.Y, MonorailPlanner.ColumnSize * 0.5), 0, where + ": a column of its frames stands in a building");
                    }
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
                Assert.AreEqual(StationShape.PlatformWidth, shape.Width, 1e-9, where);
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
        public void NoFootbridgeCrossesAStation()
        {
            MonorailNetwork monorail = Monorail;
            int bridges = 0;
            foreach (MonorailStation station in monorail.Stations)
            {
                StationShape shape = monorail.ShapeOf(Plan, station.Id);
                // The buildings either side of it, just behind their fronts, and every bridge they have.
                var asked = new HashSet<int>();
                double reach = Math.Max(shape.StairOut[0], shape.StairOut[1]) + StationShape.StairWidth;
                for (double along = -StationShape.HalfLength; along <= StationShape.HalfLength; along += 6.0)
                {
                    for (double out_ = reach + 3.0; out_ <= reach + 12.0; out_ += 3.0)
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vec2 p = shape.At(along, side * out_);
                            int id = Plan.BuildingAt(p.X, p.Y, 0.0);
                            if (id < 0 || !asked.Add(id))
                            {
                                continue;
                            }
                            foreach (Footbridge bridge in Footbridges.For(World, World.Building(id)))
                            {
                                bridges++;
                                for (int k = 0; k <= 10; k++)
                                {
                                    UnityEngine.Vector3 q = UnityEngine.Vector3.Lerp(bridge.StartWorld, bridge.EndWorld, k / 10.0f);
                                    double dx = q.x - station.P.X, dz = q.z - station.P.Y;
                                    double a = dx * station.Along.X + dz * station.Along.Y, across = dx * station.Along.Perp.X + dz * station.Along.Perp.Y;
                                    Assert.IsFalse(Math.Abs(a) < StationShape.HalfLength && Math.Abs(across) < shape.Outer,
                                        $"station {station.Id} at ({station.P.X:F0}, {station.P.Y:F0}): a footbridge crosses it");
                                }
                            }
                        }
                    }
                }
            }
            TestContext.WriteLine($"{bridges} footbridges of the buildings beside the stations looked at");
        }

        [Test]
        public void TheLineRunsOnAStripOfItsOwnBehindThePavementAndItsStationsStandOnIt()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            double pavement = Plan.Data.Config.SidewalkWidth;
            double onItsStrip = 0.0, overTheStreet = 0.0;
            for (int i = 1; i < line.P.Length; i++)
            {
                double step = line.S[i] - line.S[i - 1];
                // On its strip: its middle behind the pavement by half the strip's width (wider through a station).
                Assert.GreaterOrEqual(line.Half[i], MonorailNetwork.StripHalf - 1e-6, $"{line.S[i]:F0} m along: a strip narrower than the line");
                if (Math.Abs(line.Off[i]) >= line.RoadHalf[i] + pavement + line.Half[i] - 0.5)
                {
                    onItsStrip += step;
                    // No building on it, from one of its edges to the other.
                    Vec2 across = (line.P[Math.Min(line.P.Length - 1, i + 1)] - line.P[i - 1]).Normalized.Perp;
                    for (double left = -(line.Half[i] - 0.5); left <= line.Half[i] - 0.5 + 1e-6; left += (line.Half[i] - 0.5) / 3.0)
                    {
                        Vec2 q = line.P[i] + across * left;
                        Assert.Less(Plan.BuildingAt(q.X, q.Y, 0.4), 0, $"{line.S[i]:F0} m along: a building stands on the line's strip, {left:F1} m to the left of its middle");
                    }
                }
                else if (Math.Abs(line.Off[i]) < line.RoadHalf[i] - MonorailNetwork.BeamOut - 3.5)
                {
                    overTheStreet += step;
                }
                Assert.LessOrEqual(Math.Abs(line.Off[i] - line.Off[i - 1]) / step, 0.5, $"{line.S[i]:F0} m along: the line moves sideways too sharply for a train");
            }
            UnityEngine.Debug.Log($"[Monorail] of {line.Length:F0} m: {onItsStrip:F0} m on its own strip, {overTheStreet:F0} m over the street's lanes (crossing it), "
                + $"{line.Length - onItsStrip - overTheStreet:F0} m at the kerb or coming to and from it");
            // (The tests' city is one of short blocks and corner after corner, each of which the line passes at the kerb or crossing: in the
            // game's it is on its strip for more than four fifths of its way.)
            Assert.Greater(onItsStrip / line.Length, 0.4, "the line is hardly ever on a strip of its own");
            Assert.Less(overTheStreet / line.Length, 0.2, "the line runs down the middle of its streets");
            foreach (MonorailStation station in monorail.Stations)
            {
                StationShape shape = monorail.ShapeOf(Plan, station.Id);
                string where = $"station {station.Id} at ({station.P.X:F0}, {station.P.Y:F0})";
                // All of it behind the pavement of the side it is on: its platforms, and the outer lanes of its stairs.
                double wide = StationShape.StripHalf(station.BeamOut);
                Assert.AreEqual(wide, line.HalfAt(station.S), 0.05, where + ": the line's strip is not a station's width here");
                Assert.GreaterOrEqual(Math.Abs(station.Off), station.RoadHalf + pavement + wide - 0.3, where + ": it does not stand behind its street's pavement");
                Assert.LessOrEqual(shape.Outer, wide - StationShape.StripMargin + 1e-6, where + ": its platforms reach off its ground");
                for (double along = -StationShape.HalfLength; along <= StationShape.HalfLength + 1e-6; along += 4.0)
                {
                    foreach (double left in new[] { -(shape.Outer - 0.5), -(shape.Edge + 0.5), shape.Edge + 0.5, shape.Outer - 0.5 })
                    {
                        Vec2 under = shape.At(along, left);
                        Assert.IsFalse(MonorailPlanner.OnACarriageway(Plan, under, 0.3), where + $": a platform is over a carriageway {along:F0} m along it");
                        Assert.Less(Plan.BuildingAt(under.X, under.Y, 0.3), 0, where + $": a platform is in a building {along:F0} m along it");
                    }
                }
            }
        }

        [Test]
        public void PiersStandOnThePavementsClearOfBuildingsDecksAndStations()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            Assert.Greater(monorail.Piers.Count, line.Length / 60.0, "hardly a pier under the line");
            MonorailPier before = null;
            int frames = 0, arches = 0;
            foreach (MonorailPier pier in monorail.Piers)
            {
                string where = $"the pier at ({pier.P.X:F0}, {pier.P.Y:F0})";
                Assert.That(pier.Feet.Length, Is.InRange(1, 2), where);
                frames += pier.IsFrame ? 1 : 0;
                for (int k = 0; k < pier.Feet.Length; k++)
                {
                    Vec2 foot = pier.Foot(k);
                    Assert.IsFalse(MonorailPlanner.OnACarriageway(Plan, foot, MonorailPlanner.ColumnSize * 0.5), where + " has a column in a carriageway");
                    Assert.Less(Plan.BuildingAt(foot.X, foot.Y, MonorailPlanner.ColumnSize * 0.5), 0, where + " has a column in a building");
                    Assert.IsTrue(double.IsNaN(Plan.Data.Expressways.DeckOver(foot, 1.0, out _)), where + " has a column under an expressway's deck");
                    Assert.AreEqual(Plan.GroundHeight(foot.X, foot.Y), pier.FeetGround[k], 0.01, where);
                }
                // Its head is under both beams; from one column it reaches no further than a head does, and a frame's columns are either side of the beams.
                Assert.LessOrEqual(pier.HeadFrom, -pier.Out - 0.5, where + ": its head stops short of a beam");
                Assert.GreaterOrEqual(pier.HeadTo, pier.Out + 0.5, where + ": its head stops short of a beam");
                Assert.LessOrEqual(pier.HeadFrom, pier.Feet[0], where);
                Assert.GreaterOrEqual(pier.HeadTo, pier.Feet[pier.Feet.Length - 1], where);
                if (pier.IsFrame)
                {
                    Assert.LessOrEqual(pier.Feet[0], -pier.Out, where + ": a frame with both columns on one side of the beams");
                    Assert.GreaterOrEqual(pier.Feet[1], pier.Out, where + ": a frame with both columns on one side of the beams");
                }
                else
                {
                    Assert.LessOrEqual(Math.Abs(pier.Feet[0]) + pier.Out, MonorailPlanner.MostReach + 1e-6, where + ": one column with a head longer than a head is");
                }
                Assert.IsTrue(double.IsNaN(Plan.Data.Expressways.DeckOver(pier.P, 1.0, out _)), where + " stands under an expressway's deck");
                // (The beam is laid so high over the ground at its points, three metres apart: between two of them, on a bank, the ground
                // can stand a hand higher.)
                Assert.Greater(pier.Underside, pier.Ground + MonorailPlanner.RailHeight - MonorailNetwork.BeamDepth - 0.4, where + ": the beam on it is too low");
                foreach (MonorailStation station in monorail.Stations)
                {
                    Assert.Greater((pier.P - station.P).Length, MonorailPlanner.StationLength * 0.5, where + $" stands in station {station.Id}");
                    // Nor in a stair tower: on the tower's pavement, along the tower's length.
                    StationShape shape = monorail.ShapeOf(Plan, station.Id);
                    for (int k = 0; k < pier.Feet.Length; k++)
                    {
                        Vec2 from = pier.Foot(k) - station.P;
                        double along = Vec2.Dot(from, station.Along), left = Vec2.Dot(from, station.Along.Perp);
                        for (int side = 0; side < 2; side++)
                        {
                            bool beside = along > shape.TowerFrom[side] - 0.5 && along < shape.TowerTo[side] + 0.5;
                            bool inLanes = Math.Abs((side == 0 ? left : -left) - shape.StairOut[side]) < StationShape.StairWidth + MonorailPlanner.ColumnSize * 0.5;
                            Assert.IsFalse(beside && inLanes, where + $" has a column in station {station.Id}'s stair");
                        }
                    }
                }
                if (before != null)
                {
                    // A span longer than a beam carries hangs from an arch. (Not across a station: its own frames carry the beams there.)
                    bool station = false;
                    foreach (MonorailStation s in monorail.Stations)
                    {
                        station |= s.S > before.S && s.S < pier.S;
                    }
                    Assert.Greater(pier.S, before.S, where + ": the piers are not in order along the line");
                    if (!station)
                    {
                        bool arch = line.ArchAt((before.S + pier.S) * 0.5, out double from, out double to);
                        // (The arch stands between the two beams: where they are coming together into one, by an end station, there is none.)
                        bool twoBeams = line.Out(before.S) > MonorailNetwork.BeamOut - 0.01 && line.Out(pier.S) > MonorailNetwork.BeamOut - 0.01;
                        Assert.AreEqual(pier.S - before.S > MonorailNetwork.ArchFrom && twoBeams, arch, where + $": a span of {pier.S - before.S:F0} m with no arch over it, or an arch over a short one");
                        Assert.IsTrue(arch || pier.S - before.S < 100.0, where + $": a span of {pier.S - before.S:F0} m that nothing carries");
                        if (arch)
                        {
                            arches++;
                            Assert.AreEqual(before.S, from, 1e-6, where + ": an arch that does not spring from its pier");
                            Assert.AreEqual(pier.S, to, 1e-6, where + ": an arch that does not spring from its pier");
                            Assert.That(MonorailLine.ArchRise(to - from), Is.InRange(MonorailNetwork.ArchLowest, MonorailNetwork.ArchHighest));
                            Assert.AreEqual(MonorailLine.ArchRise(to - from), MonorailLine.ArchOver(from, to, (from + to) * 0.5), 1e-6);
                            Assert.AreEqual(0.0, MonorailLine.ArchOver(from, to, from), 1e-6);
                        }
                    }
                }
                before = pier;
            }
            // Some stretches' piers are steel and the rest concrete: from one station to the next they are all alike.
            int steel = 0;
            for (int i = 0; i < monorail.Piers.Count; i++)
            {
                steel += monorail.Piers[i].Steel ? 1 : 0;
                if (i > 0)
                {
                    bool station = false;
                    foreach (MonorailStation s in monorail.Stations)
                    {
                        station |= s.S > monorail.Piers[i - 1].S && s.S < monorail.Piers[i].S;
                    }
                    Assert.IsTrue(station || monorail.Piers[i].Steel == monorail.Piers[i - 1].Steel, "a steel pier and a concrete one in the same stretch");
                }
            }
            Assert.That(steel, Is.InRange(monorail.Piers.Count / 8, monorail.Piers.Count * 2 / 3), "the piers are all of one kind");
            Assert.AreEqual(arches, line.Arches.Count, "an arch between no two piers");
            Assert.Less(arches, monorail.Piers.Count / 8, "arch after arch: the piers are too few");
            Assert.Less(frames, monorail.Piers.Count / 5, "most of the piers are frames astride the street, not columns on a pavement");
        }

        [Test]
        public void WhatStandsAlongThePavementsKeepsOffTheMonorail()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            Assert.AreEqual(StreetFurniture.CornerClear, MonorailPlanner.CornerClear, 1e-9, "the monorail keeps another distance off the corners than the street's furniture does");
            // Every column is on a pavement, off the corners (where the signals and the signs stand), or on the line's own strip; every stair on the strip.
            double column = MonorailPlanner.ColumnSize * 0.5;
            foreach (MonorailPier pier in monorail.Piers)
            {
                for (int k = 0; k < pier.Feet.Length; k++)
                {
                    Vec2 foot = pier.Foot(k);
                    // (On a pavement; or, where the line goes through a block, on the block's own ground under it.)
                    Assert.IsTrue(MonorailPlanner.FreeGround(Plan, foot, column) || MonorailPlanner.OwnGround(Plan, foot, column),
                        $"the pier at ({pier.P.X:F0}, {pier.P.Y:F0}) has a column on a carriageway or at a corner");
                    Assert.IsTrue(monorail.Takes(foot, 0.0), "a pier's column is not among what the monorail takes of the ground");
                }
            }
            foreach (MonorailStation station in monorail.Stations)
            {
                StationShape shape = monorail.ShapeOf(Plan, station.Id);
                for (int side = 0; side < 2; side++)
                {
                    double sign = side == 0 ? 1.0 : -1.0, middle = (shape.TowerFrom[side] + shape.TowerTo[side]) * 0.5;
                    foreach (double lane in new[] { -0.5, 0.5 })
                    {
                        Vec2 p = shape.At(middle, sign * (shape.StairOut[side] + lane * StationShape.StairWidth));
                        Assert.IsTrue(MonorailPlanner.OwnGround(Plan, p, StationShape.StairWidth * 0.5 - 0.1), $"station {station.Id}: a stair off the line's own strip");
                        Assert.IsTrue(monorail.Takes(p, 0.0), "a stair tower is not among what the monorail takes of the ground");
                    }
                }
            }

            // The lamps and the furniture of the streets the line runs along: none in a column or a tower.
            var roads = new HashSet<int>();
            for (int i = 0; i < line.P.Length; i += 4)
            {
                foreach (int id in Plan.EdgesIn(PlanWorld.ChunkOf(line.P[i].X), PlanWorld.ChunkOf(line.P[i].Y)))
                {
                    roads.Add(id);
                }
            }
            int lamps = 0, things = 0;
            var lampsOf = new List<StreetLamp>();
            var thingsOf = new List<StreetFurnishing>();
            foreach (int id in roads)
            {
                EdgeGeometry road = Plan.Geometry.Edges[id];
                lampsOf.Clear();
                thingsOf.Clear();
                StreetLights.Along(Plan, road, lampsOf);
                StreetFurniture.Along(Plan, road, thingsOf);
                foreach (StreetLamp lamp in lampsOf)
                {
                    lamps++;
                    Assert.IsFalse(monorail.Takes(lamp.At, 0.5), $"a street lamp at ({lamp.At.X:F0}, {lamp.At.Y:F0}) stands in the monorail");
                }
                foreach (StreetFurnishing thing in thingsOf)
                {
                    things++;
                    Assert.IsFalse(monorail.Takes(thing.At, 0.5), $"a {thing.Kind} at ({thing.At.X:F0}, {thing.At.Y:F0}) stands in the monorail");
                }
            }
            Assert.Greater(lamps, 100, "setup: hardly a lamp along the line's streets");
            Assert.Greater(things, 100, "setup: hardly anything standing along the line's streets");

            // The footbridges of the buildings by the piers: none through a column.
            int bridges = 0;
            var asked = new HashSet<int>();
            for (int i = 0; i < monorail.Piers.Count; i += 4)
            {
                MonorailPier pier = monorail.Piers[i];
                int cx = PlanWorld.ChunkOf(pier.P.X), cy = PlanWorld.ChunkOf(pier.P.Y);
                for (int x = cx - 1; x <= cx + 1; x++)
                {
                    for (int y = cy - 1; y <= cy + 1; y++)
                    {
                        foreach (int id in Plan.BuildingsOwnedBy(x, y))
                        {
                            if (!asked.Add(id))
                            {
                                continue;
                            }
                            foreach (Footbridge bridge in Footbridges.For(World, World.Building(id)))
                            {
                                bridges++;
                                UnityEngine.Vector3[] points = bridge.Path.Points;
                                for (int k = 0; k + 1 < points.Length; k++)
                                {
                                    for (int step = 0; step <= 4; step++)
                                    {
                                        UnityEngine.Vector3 q = UnityEngine.Vector3.Lerp(points[k], points[k + 1], step / 4.0f);
                                        Assert.IsFalse(monorail.Takes(new Vec2(q.x, q.z), 1.0), $"a footbridge of building {id} goes through the monorail at ({q.x:F0}, {q.z:F0})");
                                        if (monorail.BeamOver(new Vec2(q.x, q.z), 2.5, out double top))
                                        {
                                            Assert.IsFalse(q.y > top - 3.5 && q.y < top + 5.0, $"a footbridge of building {id} goes through the monorail's beams or its cars at ({q.x:F0}, {q.z:F0})");
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            TestContext.WriteLine($"{lamps} lamps, {things} things on the pavements and {bridges} footbridges looked at");
        }

        [Test]
        public void TheFrontsBesideAStationKeepClearOfItsPlatform()
        {
            MonorailNetwork monorail = Monorail;
            int walls = 0;
            foreach (MonorailStation station in monorail.Stations)
            {
                StationShape shape = monorail.ShapeOf(Plan, station.Id);
                // The buildings whose fronts the platform over the pavement stands against.
                double sign = station.Off >= 0.0 ? 1.0 : -1.0;
                var asked = new HashSet<int>();
                for (double along = -StationShape.HalfLength + 2.0; along <= StationShape.HalfLength - 2.0; along += 4.0)
                {
                    // (The nearest wall within a balcony's reach of the canopy's edge: a building set further back has nothing to keep clear.)
                    int id = -1;
                    for (double beyond = 0.3; beyond <= MonorailFronts.Reach - 0.2 && id < 0; beyond += 0.25)
                    {
                        Vec2 behind = shape.At(along, sign * (shape.Outer + 0.3 + beyond));
                        id = Plan.BuildingAt(behind.X, behind.Y, 0.0);
                    }
                    if (id < 0 || !asked.Add(id))
                    {
                        continue;
                    }
                    BuildingSite site = World.Building(id);
                    if (site.BaseHeight + site.Params.Height < shape.PlatformTop)
                    {
                        continue;   // lower than the platform: nothing of it is beside it
                    }
                    (WindowGrid.Wall Wall, FacadeClearing Clearing)[] clear = MonorailFronts.For(Plan, site);
                    Assert.IsNotEmpty(clear, $"station {station.Id}: building {id} has its platform against it and keeps none of its front clear");
                    bool covers = false;
                    foreach ((WindowGrid.Wall wall, FacadeClearing c) in clear)
                    {
                        covers |= c.Y0 + site.BaseHeight <= shape.PlatformTop - 0.3 && c.Y1 + site.BaseHeight >= shape.PlatformTop + StationShape.CanopyHeight && c.U1 - c.U0 > 2.0;
                    }
                    Assert.IsTrue(covers, $"station {station.Id}: building {id}'s clear stretch does not cover the platform and its canopy");
                    // And the facade is given it with its bridges' clearings.
                    MonorailFronts.Note(World, site);
                    var given = new List<FacadeClearing>();
                    foreach ((WindowGrid.Wall wall, FacadeClearing _) in clear)
                    {
                        given.Clear();
                        Footbridges.ClearingsOn(site, wall, given, 0.25f);
                        Assert.IsNotEmpty(given, $"building {id}: the facade is not told of the station against its wall");
                        walls++;
                    }
                }
            }
            TestContext.WriteLine($"{walls} walls with a platform against them looked at");
            // A building far from the line keeps nothing clear for it.
            MonorailLine line = monorail.Lines[0];
            int far = 0;
            foreach (BuildingSite site in Plan.Buildings)
            {
                bool away = true;
                for (int i = 0; i < line.P.Length && away; i += 8)
                {
                    away = (line.P[i] - new Vec2(site.CentreX, site.CentreZ)).Length > 150.0;
                }
                if (away)
                {
                    Assert.IsEmpty(MonorailFronts.For(Plan, site), $"building {site.Id}, far from the line, keeps a stretch of wall clear for it");
                    if (++far >= 40)
                    {
                        break;
                    }
                }
            }
        }

        [Test]
        public void TheLineTakesACornerWithRoomThroughTheBlockOnGroundTheLotsKeepClear()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            Assert.IsNotEmpty(line.Corners, "setup: a line with no corner");
            int through = 0;
            double before = 0.0;
            for (int c = 0; c < line.Corners.Count; c++)
            {
                (double s, double reach, bool inside) = line.Corners[c];
                double after = c + 1 < line.Corners.Count ? line.Corners[c + 1].S : line.Length;
                string where = $"the corner {s:F0} m along";
                // Through the block only where the corners either side are far enough off for the line to cross its street between them.
                if (inside)
                {
                    Assert.GreaterOrEqual(Math.Min(s - before, after - s), MonorailPlanner.ThroughApart * 0.8, where + " is taken through its block with no room either side");
                    Assert.AreEqual(MonorailPlanner.ThroughReach, reach, 1e-6, where);
                }
                else
                {
                    Assert.LessOrEqual(reach, MonorailPlanner.CornerReach + 1e-6, where);
                }
                before = s;
                if (!inside)
                {
                    continue;
                }
                through++;
                // At the middle of its curve the line is over the block's own ground, off every street; nothing is built on the strip
                // under it all the way; its columns there stand under its middle.
                // (It comes off its street's kerb and goes back onto the next one's, and in a city of small blocks it crosses a street or
                // two on its way: a tenth of the curve and more is over the blocks' own ground.)
                int own = 0, all = 0;
                for (double at = s - reach; at <= s + reach; at += 3.0)
                {
                    line.At(at, out Vec2 p, out _, out _);
                    all++;
                    own += MonorailPlanner.OwnGround(Plan, p, MonorailNetwork.BeamOut) ? 1 : 0;
                    Assert.Less(Plan.BuildingAt(p.X, p.Y, MonorailNetwork.StripHalf - 0.4), 0, where + $": a building stands on the line's strip {at:F0} m along");
                }
                Assert.Greater(own, all / 10, where + ": the line stays over its streets there, not through the block");
                int under = 0;
                foreach (MonorailPier pier in monorail.Piers)
                {
                    // (Where the curve crosses a street inside the block, a pier there is one of the street's: on its pavement.)
                    if (Math.Abs(pier.S - s) < reach * 0.5 && pier.Feet.Length == 1 && Math.Abs(pier.Feet[0]) < 1e-9)
                    {
                        under++;
                        Assert.IsTrue(MonorailPlanner.OwnGround(Plan, pier.P, MonorailPlanner.ColumnSize * 0.5), where + ": a column under the line's middle on a street");
                    }
                }
                Assert.Greater(under, 1, where + ": hardly a column under the line's middle on its curve");
                // No station on the curve.
                foreach (MonorailStation station in monorail.Stations)
                {
                    Assert.Greater(Math.Abs(station.S - s), reach + MonorailPlanner.StationLength * 0.5, where + $": station {station.Id} stands on its curve");
                }
            }
            Assert.Greater(through, 0, "no corner of the line is taken through its block");

            // The ground the lots gave up is kept as strips, and the strips are dead garden.
            int strips = 0, gardens = 0;
            for (int b = 0; b < Plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = Plan.Data.Blocks[b];
                if (block.Strips == null)
                {
                    continue;
                }
                strips += block.Strips.Count;
                Assert.IsTrue(monorail.CrossesOnItsStrip(block.Outer) || block.Strips.Count == 0, $"block {b} keeps a strip clear and the line does not go through it");
                Assert.IsFalse(block.Mall, $"block {b}: a mall where the line goes through the block");
                foreach (GroundPatch patch in BlockGrounds.For(Plan, b))
                {
                    foreach (Vec2[] strip in block.Strips)
                    {
                        if (ReferenceEquals(patch.Poly, strip))
                        {
                            gardens++;
                            Assert.AreEqual(GroundUse.Garden, patch.Use, $"block {b}: the strip under the line is not a garden");
                        }
                    }
                }
            }
            Assert.Greater(strips, 0, "no lot gave up ground to the line");
            Assert.Greater(gardens, 0, "no strip under the line is given a use");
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
