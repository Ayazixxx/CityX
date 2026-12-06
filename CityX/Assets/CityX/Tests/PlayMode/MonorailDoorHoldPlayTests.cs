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
    /// A monorail car's doors do not shut on somebody standing in the doorway (owner, 2026-12-06: "if im standing in the way blocking the
    /// monorail doors from closing then they wont close until i have moved out the way"): at the platform past the time they would have
    /// shut, and on as the train leaves; shut once the doorway is clear. Nobody standing elsewhere in the car holds them.
    /// </summary>
    public sealed class MonorailDoorHoldPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            LocalPlayerBody.Claim(null);
            SignalClock.Shared = null;
            MonorailDoors.Shared.Clear();
            yield return null;
        }

        private GameObject Body(Vector3 feet)
        {
            var body = new GameObject("Body");
            _made.Add(body);
            var controller = body.AddComponent<CharacterController>();
            controller.height = 2.6f;
            controller.radius = 0.3f;
            controller.center = Vector3.up * 1.3f;
            body.transform.position = feet;
            return body;
        }

        [UnityTest]
        public IEnumerator DoorsStayOpenWhileSomebodyStandsInTheDoorwayAndShutOnceItIsClear()
        {
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = CitySeed.Default;
            streamer.RadiusChunks = 3;
            streamer.GeneratorThreads = 0;
            streamer.SpawnPreStreamBudget = 0;
            var viewer = new GameObject("Viewer");
            _made.Add(viewer);
            streamer.Viewer = viewer.transform;
            go.SetActive(true);
            MonorailNetwork monorail = MonorailPlan.For(streamer.World.Plan);
            MonorailLine line = monorail.Lines[0];
            MonorailTimetable timetable = MonorailTimetable.For(monorail, 0);
            MonorailTrains trains = go.GetComponent<MonorailTrains>();
            trains.enabled = false;   // the test runs the clock itself

            // The first train standing at a station in the middle of the line, its doors open.
            int stop = line.Stations.Count / 2;
            MonorailStation station = monorail.Stations[line.Stations[stop]];
            double clock = -1.0;
            for (double t = 0.0; t < timetable.Cycle && clock < 0.0; t += 0.5)
            {
                TrainState at = timetable.At(0, t);
                if (at.Stop == stop && at.Direction > 0 && at.Doors > 0.999)
                {
                    clock = t;
                }
            }
            Assert.GreaterOrEqual(clock, 0.0, "the first train never stands at the middle station");
            SignalClock.Shared = () => clock;
            var middle = new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y);
            viewer.transform.position = middle;
            streamer.StreamAround(middle, int.MaxValue);
            yield return null;
            trains.Run(middle, clock);
            Transform second = trains.CarsOf(0, 0)[1];
            Physics.SyncTransforms();

            // Somebody stands in the middle of a car, away from the doors: the doors shut on time all the same.
            GameObject rider = Body(second.TransformPoint(0.0f, MonorailCarKit.Floor + 0.05f, 0.0f));
            LocalPlayerBody.Claim(rider);
            Physics.SyncTransforms();
            Assert.IsFalse(MonorailTrains.InADoorway(second.InverseTransformPoint(rider.transform.position), out _), "setup: the middle of the car is a doorway");
            double shutBy = clock;
            while (timetable.At(0, shutBy).Doors > 0.0)
            {
                shutBy += 0.1;
            }
            double from = clock;
            for (; clock < shutBy + 0.5; clock += 0.1)
            {
                trains.Run(rider.transform.position, clock);
            }
            Assert.Less(trains.DoorsOpen(0, 0, 1, 1), 0.02f, "the doors were held open by somebody nowhere near them");

            // Again, at the next stand, with the rider standing in the doorway onto the platform.
            clock = from + timetable.Cycle;
            MonorailDoors.Shared.Clear();
            trains.Run(middle, clock);
            Physics.SyncTransforms();
            rider.GetComponent<CharacterController>().enabled = false;
            rider.transform.position = second.TransformPoint(MonorailCarKit.HalfWidth - 0.25f, MonorailCarKit.Floor + 0.05f, MonorailCarKit.DoorAt);
            rider.GetComponent<CharacterController>().enabled = true;
            Physics.SyncTransforms();
            Assert.IsTrue(MonorailTrains.InADoorway(second.InverseTransformPoint(rider.transform.position), out int side), "setup: not in a doorway");
            Assert.AreEqual(1, side, "setup: not the doorway onto the platform");
            shutBy = clock;
            while (timetable.At(0, shutBy).Doors > 0.0)
            {
                shutBy += 0.1;
            }
            float least = 1.0f;
            for (; clock < shutBy + 8.0; clock += 0.1)
            {
                trains.Run(rider.transform.position, clock);
                least = Mathf.Min(least, trains.DoorsOpen(0, 0, 1, 1));
            }
            Assert.Greater(least, 0.95f, "the doors shut on somebody standing in the doorway");
            Assert.Greater(timetable.At(0, clock).Speed, 1.0, "setup: the train has not left");
            Assert.AreSame(second, trains.Ridden, "the rider in the doorway was left behind");
            Assert.Less(trains.DoorsOpen(0, 0, 1, -1), 0.02f, "the doors on the other side opened too");

            // Out of the doorway, into the car: they shut by themselves.
            Vector3 inside = second.TransformPoint(0.0f, MonorailCarKit.Floor + 0.05f, 0.0f);
            rider.GetComponent<CharacterController>().enabled = false;
            rider.transform.position = inside;
            rider.GetComponent<CharacterController>().enabled = true;
            Physics.SyncTransforms();
            for (int i = 0; i < (int)((MonorailDoors.StayOpen + 2.0 * MonorailTimetable.DoorSeconds) / 0.1) + 10; i++)
            {
                clock += 0.1;
                trains.Run(rider.transform.position, clock);
            }
            Assert.Less(trains.DoorsOpen(0, 0, 1, 1), 0.02f, "the doors did not shut once the doorway was clear");
        }
    }
}
