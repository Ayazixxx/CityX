using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// A monorail car's doors opened from inside (World.Plan.MonorailDoors; owner, 2026-12-04: "make it so i can press E to open the
    /// doors on the monorail cars from the inside while its moving"): they slide open, stand open, shut by themselves; pressed again they
    /// stay open; a release is told to the session and checked by its server.
    /// </summary>
    public sealed class MonorailDoorsTests
    {
        private sealed class Heard : IMonorailDoorRelay
        {
            public readonly List<(int, int, int, int, double)> Sent = new List<(int, int, int, int, double)>();

            public void Send(int line, int train, int car, int side, double clock) => Sent.Add((line, train, car, side, clock));
        }

        [Test]
        public void ReleasedDoorsSlideOpenStandOpenAndShutByThemselves()
        {
            double slide = MonorailTimetable.DoorSeconds;
            Assert.AreEqual(0.0, MonorailDoors.Openness(0.0), 1e-9);
            Assert.AreEqual(0.5, MonorailDoors.Openness(slide * 0.5), 1e-9);
            Assert.AreEqual(1.0, MonorailDoors.Openness(slide + MonorailDoors.StayOpen * 0.5), 1e-9);
            Assert.AreEqual(0.5, MonorailDoors.Openness(slide + MonorailDoors.StayOpen + slide * 0.5), 1e-9);
            Assert.AreEqual(0.0, MonorailDoors.Openness(2.0 * slide + MonorailDoors.StayOpen + 0.1), 1e-9);
            double before = 0.0;
            for (double t = 0.0; t < slide; t += 0.05)
            {
                double open = MonorailDoors.Openness(t);
                Assert.GreaterOrEqual(open, before, "the doors close again while opening");
                before = open;
            }
        }

        [Test]
        public void ADoorReleasedIsThatCarsThatSidesAndPressedAgainStaysOpen()
        {
            var doors = new MonorailDoors();
            var relay = new Heard();
            doors.Relay = relay;
            Assert.IsTrue(doors.Release(0, 3, 2, 1, 100.0));
            Assert.AreEqual(1, relay.Sent.Count, "the session was not told");
            Assert.AreEqual((0, 3, 2, 1, 100.0), relay.Sent[0]);
            Assert.AreEqual(1.0, doors.Open(0, 3, 2, 1, 100.0 + MonorailTimetable.DoorSeconds + 1.0), 1e-9);
            Assert.AreEqual(0.0, doors.Open(0, 3, 2, -1, 103.0), 1e-9, "the other side opened");
            Assert.AreEqual(0.0, doors.Open(0, 3, 1, 1, 103.0), 1e-9, "another car's doors opened");
            Assert.AreEqual(0.0, doors.Open(0, 4, 2, 1, 103.0), 1e-9, "another train's doors opened");

            // Pressed again just before they would shut: open from then on for as long again.
            double again = 100.0 + MonorailTimetable.DoorSeconds + MonorailDoors.StayOpen - 0.5;
            Assert.IsTrue(doors.Release(0, 3, 2, 1, again));
            Assert.AreEqual(1.0, doors.Open(0, 3, 2, 1, again + MonorailDoors.StayOpen - 0.5), 1e-9, "pressed again, the doors did not stay open");
            // Pressed while shutting: they open again from where they are, no snap.
            double shutting = again + MonorailDoors.StayOpen + MonorailTimetable.DoorSeconds * 0.5;
            double was = doors.Open(0, 3, 2, 1, shutting);
            Assert.That(was, Is.InRange(0.3, 0.7), "setup: not half shut");
            Assert.IsTrue(doors.Do(0, 3, 2, 1, shutting, shutting));
            Assert.AreEqual(was, doors.Open(0, 3, 2, 1, shutting), 1e-9, "the doors jumped when pressed while shutting");
            Assert.Greater(doors.Open(0, 3, 2, 1, shutting + 0.3), was, "pressed while shutting, the doors went on shutting");

            doors.ForgetShut(shutting + 60.0);
            Assert.AreEqual(0, doors.Count, "shut doors are kept for ever");
        }

        [Test]
        public void NoReleaseOfACarSideThatCannotBeOrFromAnotherTime()
        {
            var doors = new MonorailDoors();
            Assert.IsFalse(doors.Do(0, 0, MonorailTimetable.Cars, 1, 10.0, 10.0), "a car past the train's last");
            Assert.IsFalse(doors.Do(0, 0, -1, 1, 10.0, 10.0));
            Assert.IsFalse(doors.Do(0, 0, 0, 0, 10.0, 10.0), "no side");
            Assert.IsFalse(doors.Do(0, 0, 0, 2, 10.0, 10.0));
            Assert.IsFalse(doors.Do(-1, 0, 0, 1, 10.0, 10.0));
            Assert.IsFalse(doors.Do(0, 0, 0, 1, 10.0, 10.0 + MonorailDoors.MostLate + 1.0), "a release from long ago");
            Assert.AreEqual(0, doors.Count);
        }

        [Test]
        public void TheServerTakesOnlyAReleaseOfATrainThatRuns()
        {
            CityWorld before = CurrentWorld.Instance;
            System.Func<double> clockBefore = SignalClock.Shared;
            try
            {
                CurrentWorld.Instance = new CityWorld(CitySeed.Default);
                SignalClock.Shared = () => 500.0;
                MonorailNetwork monorail = MonorailPlan.For(CurrentWorld.Instance.Plan);
                int trains = MonorailTimetable.For(monorail, 0).Trains;
                MonorailDoorMessage Message(int line, int train, int car, int side, double clock) =>
                    new MonorailDoorMessage { Line = line, Train = train, Car = (byte)car, Side = (sbyte)side, Clock = clock };
                Assert.IsTrue(MonorailDoorsNetwork.Acceptable(Message(0, trains - 1, 3, -1, 499.0)));
                Assert.IsFalse(MonorailDoorsNetwork.Acceptable(Message(0, trains, 0, 1, 500.0)), "a train that does not run");
                Assert.IsFalse(MonorailDoorsNetwork.Acceptable(Message(monorail.Lines.Count, 0, 0, 1, 500.0)), "a line that is not");
                Assert.IsFalse(MonorailDoorsNetwork.Acceptable(Message(0, 0, 4, 1, 500.0)), "a car past the last");
                Assert.IsFalse(MonorailDoorsNetwork.Acceptable(Message(0, 0, 0, 0, 500.0)), "no side");
                Assert.IsFalse(MonorailDoorsNetwork.Acceptable(Message(0, 0, 0, 1, 400.0)), "a release from long ago");
            }
            finally
            {
                CurrentWorld.Instance = before;
                SignalClock.Shared = clockBefore;
            }
        }
    }
}
