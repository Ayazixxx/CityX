using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The monorail's timetable (World/Plan/MonorailTimetable): a train is where the clock alone says, runs from end to end and back
    /// stopping at every station, never jumps and never goes faster than a train goes, opens its doors only standing at a station; and
    /// the trains of a line are spread evenly round the trip.
    /// </summary>
    public sealed class MonorailTimetableTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private static MonorailNetwork Monorail => MonorailPlan.For(World.Plan);

        [Test]
        public void ATrainStopsAtEveryStationThereAndBackAndNeverJumps()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            MonorailTimetable timetable = MonorailTimetable.For(monorail, 0);
            Assert.AreSame(timetable, MonorailTimetable.For(monorail, 0), "worked out twice");
            Assert.Greater(timetable.Trains, 0);
            int stations = line.Stations.Count;

            const double Step = 0.25;
            var stops = new List<int>();
            TrainState before = timetable.At(0, 0.0);
            Assert.AreEqual(0, before.Stop, "the first train does not begin at the line's first station");
            stops.Add(0);
            bool opened = false;
            for (double t = Step; t <= timetable.Cycle + Step; t += Step)
            {
                TrainState now = timetable.At(0, t);
                Assert.LessOrEqual(Math.Abs(now.S - before.S), MonorailTimetable.Cruise * Step + 0.01, $"at {t:F2} s the train jumps");
                Assert.LessOrEqual(now.Speed, MonorailTimetable.Cruise + 1e-6, $"at {t:F2} s the train goes too fast");
                Assert.That(now.S, Is.InRange(0.0, line.Length), $"at {t:F2} s the train is off the line");
                if (now.Stop >= 0)
                {
                    Assert.AreEqual(monorail.Stations[line.Stations[now.Stop]].S, now.S, 1e-6, $"at {t:F2} s it stands off its station");
                    Assert.AreEqual(0.0, now.Speed, 1e-9);
                    opened |= now.Doors > 0.999;
                    if (stops[stops.Count - 1] != now.Stop)
                    {
                        stops.Add(now.Stop);
                    }
                }
                else
                {
                    Assert.AreEqual(0.0, now.Doors, 1e-9, $"at {t:F2} s its doors are open between stations");
                    if (before.Stop >= 0)
                    {
                        Assert.IsTrue(opened, $"it left station {before.Stop} without having opened its doors");
                        Assert.AreEqual(0.0, before.Doors, 0.01, $"it left station {before.Stop} with its doors open");
                        opened = false;
                    }
                }
                before = now;
            }
            var expected = new List<int>();
            for (int i = 0; i < stations; i++) expected.Add(i);
            for (int i = stations - 2; i >= 0; i--) expected.Add(i);
            CollectionAssert.AreEqual(expected, stops, "the stations it stands at, in order");
            // And round again the same.
            TrainState again = timetable.At(0, timetable.Cycle * 3.0 + 77.0), first = timetable.At(0, 77.0);
            Assert.AreEqual(first.S, again.S, 1e-6);
        }

        /// <summary>The trains ask for their line's timetable every frame: one already made is handed over with nothing made for the asking.</summary>
        [Test]
        public void AskingForATimetableAlreadyMadeMakesNoGarbage()
        {
            MonorailNetwork monorail = Monorail;
            System.Action ask = () =>
            {
                for (int i = 0; i < 100; i++)
                {
                    MonorailTimetable.For(monorail, 0);
                }
            };
            ask();

            int taken = GarbageMeasure.TimesTakenBy(ask);

            Assert.AreEqual(0, taken, $"asking a hundred times for a timetable already made took from the collector {taken} times");
        }

        [Test]
        public void TheTrainsOfALineAreSpreadEvenlyAndFitTheirStations()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            MonorailTimetable timetable = MonorailTimetable.For(monorail, 0);
            double between = timetable.Cycle / timetable.Trains;
            Assert.That(between, Is.InRange(MonorailTimetable.Headway * 0.6, MonorailTimetable.Headway * 1.6), "the time between two trains");
            for (int train = 1; train < timetable.Trains; train++)
            {
                TrainState mine = timetable.At(train, 123.0), firsts = timetable.At(0, 123.0 + train * between);
                Assert.AreEqual(firsts.S, mine.S, 1e-6, $"train {train} is not the first train so much later");
                Assert.AreEqual(firsts.Direction, mine.Direction);
            }
            // A train fits a station's platforms, and at the line's ends it is still on the line.
            double trainLength = MonorailTimetable.Cars * MonorailTimetable.CarLength + (MonorailTimetable.Cars - 1) * MonorailTimetable.CarGap;
            Assert.LessOrEqual(trainLength, MonorailPlanner.StationLength, "a train longer than a platform");
            Assert.AreEqual(-(trainLength - MonorailTimetable.CarLength) * 0.5, MonorailTimetable.CarAt(0.0, 0), 1e-9);
            Assert.AreEqual((trainLength - MonorailTimetable.CarLength) * 0.5, MonorailTimetable.CarAt(0.0, MonorailTimetable.Cars - 1), 1e-9);
            double firstStop = monorail.Stations[line.Stations[0]].S, lastStop = monorail.Stations[line.Stations[line.Stations.Count - 1]].S;
            Assert.GreaterOrEqual(firstStop - trainLength * 0.5, 0.0, "the train hangs off the line's first end");
            Assert.LessOrEqual(lastStop + trainLength * 0.5, line.Length, "the train hangs off the line's far end");
        }

        [Test]
        public void NoTwoTrainsAreEverOnOneStretchOfBeam()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            MonorailTimetable timetable = MonorailTimetable.For(monorail, 0);
            Assert.Greater(timetable.Trains, 1, "setup: one train meets nobody");
            double trainLength = MonorailTimetable.Cars * MonorailTimetable.CarLength + (MonorailTimetable.Cars - 1) * MonorailTimetable.CarGap;
            var states = new TrainState[timetable.Trains];
            int passings = 0;
            for (double t = 0.0; t < timetable.Cycle; t += 1.0)
            {
                for (int i = 0; i < states.Length; i++) states[i] = timetable.At(i, t);
                for (int i = 0; i < states.Length; i++)
                {
                    for (int j = i + 1; j < states.Length; j++)
                    {
                        TrainState a = states[i], b = states[j];
                        if (Math.Abs(a.S - b.S) > trainLength + 4.0)
                        {
                            continue;
                        }
                        // Side by side: only going opposite ways, each on its own beam, the two beams full apart the length of both.
                        string where = $"at {t:F0} s trains {i} and {j}, {a.S:F0} and {b.S:F0} m along";
                        Assert.AreNotEqual(a.Direction, b.Direction, where + ": one behind the other, touching");
                        foreach (double s in new[] { a.S - trainLength * 0.5, a.S + trainLength * 0.5, b.S - trainLength * 0.5, b.S + trainLength * 0.5 })
                        {
                            Assert.AreEqual(1.0, line.Spread(s), 1e-9, where + ": they pass where the two beams are one");
                        }
                        passings++;
                    }
                }
            }
            Assert.Greater(passings, 0, "setup: no two trains ever pass");
        }

        [Test]
        public void TheWaitForTheNextTrainCountsDownToATrainStandingThere()
        {
            MonorailNetwork monorail = Monorail;
            MonorailLine line = monorail.Lines[0];
            MonorailTimetable timetable = MonorailTimetable.For(monorail, 0);
            int last = line.Stations.Count - 1, middle = last / 2;
            double between = timetable.Cycle / timetable.Trains;
            foreach (int direction in new[] { 1, -1 })
            {
                double before = timetable.NextTrain(middle, direction, 0.0);
                int arrivals = 0;
                for (double t = 0.5; t < timetable.Cycle; t += 0.5)
                {
                    double wait = timetable.NextTrain(middle, direction, t);
                    Assert.That(wait, Is.InRange(0.0, between + 1e-6), $"at {t:F1} s, going {direction}: a wait longer than the time between two trains");
                    if (wait > 0.0)
                    {
                        // Counting down a second a second, or begun again when a train has left.
                        Assert.IsTrue(Math.Abs(before - wait - 0.5) < 1e-6 || before <= 0.5 + 1e-6, $"at {t:F1} s, going {direction}: the wait went from {before:F2} to {wait:F2}");
                    }
                    else
                    {
                        // No wait: a train stands there, going that way.
                        bool stands = false;
                        for (int train = 0; train < timetable.Trains; train++)
                        {
                            TrainState state = timetable.At(train, t);
                            stands |= state.Stop == middle && state.Direction == direction;
                        }
                        Assert.IsTrue(stands, $"at {t:F1} s, going {direction}: no wait and no train");
                        arrivals += before > 0.0 ? 1 : 0;
                    }
                    before = wait;
                }
                Assert.That(arrivals, Is.InRange(timetable.Trains - 1, timetable.Trains + 1), $"going {direction}: as many arrivals in a round as there are trains");
            }
            // At the line's ends trains go one way only.
            Assert.IsTrue(double.IsInfinity(timetable.NextTrain(0, -1, 10.0)), "a train going back from the line's first station");
            Assert.IsTrue(double.IsInfinity(timetable.NextTrain(last, 1, 10.0)), "a train going on from the line's last station");
            Assert.Less(timetable.NextTrain(0, 1, 10.0), between + 1e-6);
            Assert.Less(timetable.NextTrain(last, -1, 10.0), between + 1e-6);
        }

        [Test]
        public void ARunTakesAsLongAsPullingAwayRunningAndBrakingTake()
        {
            double ramp = MonorailTimetable.Cruise * MonorailTimetable.Cruise / MonorailTimetable.Acceleration;
            // A long run: all of the pulling away and braking, the rest at speed.
            Assert.AreEqual(2.0 * MonorailTimetable.Cruise / MonorailTimetable.Acceleration + (1000.0 - ramp) / MonorailTimetable.Cruise, MonorailTimetable.RunSeconds(1000.0), 1e-9);
            // A short one never reaches speed.
            Assert.Less(MonorailTimetable.RunSeconds(ramp * 0.25), MonorailTimetable.Cruise / MonorailTimetable.Acceleration + 1e-9);
            Assert.AreEqual(MonorailTimetable.RunSeconds(ramp), 2.0 * MonorailTimetable.Cruise / MonorailTimetable.Acceleration, 1e-9, "where the two meet");
        }
    }
}
