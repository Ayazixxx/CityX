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
    /// The monorail's trains in the running game (MonorailTrains; docs/LAYERED_CITY_PLAN.md): a train stands at a station with its doors
    /// open onto its platform, its cars astride its beam; a body in a car goes with it when it leaves, and opens its doors from inside
    /// while it runs; a body on the beam is hit.
    /// </summary>
    public sealed class MonorailTrainPlayTests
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
        public IEnumerator ATrainStandsAtAStationCarriesItsRiderAndHitsWhoeverIsOnTheBeam()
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
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            MonorailLine line = monorail.Lines[0];
            MonorailTimetable timetable = MonorailTimetable.For(monorail, 0);
            MonorailTrains trains = go.GetComponent<MonorailTrains>();
            Assert.IsNotNull(trains, "the city has no trains");
            trains.enabled = false;   // the test runs the clock itself

            // The moment the first train stands, doors open, at a station in the middle of the line.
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
            var middle = new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y);
            viewer.transform.position = middle;
            streamer.StreamAround(middle, int.MaxValue);
            yield return null;

            trains.Run(middle, clock);
            Assert.GreaterOrEqual(trains.ShownCount, 1, "no train stands on the beam near the viewer");
            Transform[] cars = trains.CarsOf(0, 0);
            Assert.IsNotNull(cars, "the first train is not there");
            Assert.AreEqual(MonorailTimetable.Cars, cars.Length);
            Physics.SyncTransforms();

            // Astride the beam, level in a level station, its floor a platform's height.
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            foreach (Transform car in cars)
            {
                Assert.AreEqual((float)station.Top, car.position.y, 0.05f, "a car is not on the beam");
                Assert.Less(Vector3.Angle(car.up, Vector3.up), 1.0f, "a car leans in a level station");
                Vector3 inside = car.TransformPoint(0.0f, MonorailCarKit.Floor + 1.0f, 0.0f);
                Assert.IsTrue(Physics.Raycast(inside, Vector3.down, out RaycastHit floor, 3.0f, ~0, QueryTriggerInteraction.Ignore), "a car has no floor");
                Assert.AreEqual((float)shape.PlatformTop, floor.point.y, 0.06f, "a car's floor is not level with the platform");
            }
            // Its doors are open onto the platform: from the middle of a doorway out to the platform, nothing; through the wall beside it, the wall.
            Transform second = cars[1];
            Vector3 doorway = second.TransformPoint(0.0f, MonorailCarKit.Floor + 1.2f, MonorailCarKit.DoorAt);
            Assert.IsFalse(Physics.Raycast(doorway, second.right, MonorailCarKit.HalfWidth + 0.9f, ~0, QueryTriggerInteraction.Ignore), "an open door is not open");
            Assert.IsTrue(Physics.Raycast(doorway, -second.right, MonorailCarKit.HalfWidth + 0.9f, ~0, QueryTriggerInteraction.Ignore), "the door onto the other beam is open");
            Assert.IsTrue(Physics.Raycast(second.TransformPoint(0.0f, MonorailCarKit.Floor + 0.6f, 0.0f), second.right, MonorailCarKit.HalfWidth + 0.3f, ~0, QueryTriggerInteraction.Ignore), "a car has no side");

            // Some of its advertisement panels carry the game's picture (owner, 2026-12-04): hung inside, over the windows, on a wall.
            int pictures = 0;
            foreach (Transform child in second)
            {
                if (child.name != "Advert")
                {
                    continue;
                }
                pictures++;
                Vector3 local = child.localPosition;
                Assert.That(Mathf.Abs(local.x), Is.InRange(MonorailCarKit.HalfWidth - 0.2f, MonorailCarKit.HalfWidth), "a picture not on one of the car's sides");
                Assert.That(local.y, Is.InRange(MonorailCarKit.Floor + 2.6f, MonorailCarKit.Floor + MonorailCarKit.InsideHeight), "a picture not over the windows");
                Assert.Less(Vector3.Dot(-child.forward, second.right) * Mathf.Sign(local.x), -0.99f, "a picture not facing into the car");
                Assert.AreSame(AdvertArt.Material(RoofBillboards.Phizz, false), child.GetComponent<MeshRenderer>().sharedMaterial);
            }
            Assert.Greater(pictures, 1, "no picture among the car's advertisements");

            // A body in the car goes with it: out of the station and up to speed.
            GameObject rider = Body(second.TransformPoint(0.2f, MonorailCarKit.Floor + 0.05f, 0.5f));
            LocalPlayerBody.Claim(rider);
            Physics.SyncTransforms();
            trains.Run(rider.transform.position, clock);
            Assert.AreSame(second, trains.Ridden, "a body standing in a car is not riding it");
            Vector3 startedAt = second.position, seat = second.InverseTransformPoint(rider.transform.position);
            for (int i = 0; i < 600 && Vector3.Distance(startedAt, second.position) < 100.0f; i++)
            {
                clock += 0.1;
                trains.Run(rider.transform.position, clock);
            }
            Assert.Greater(Vector3.Distance(startedAt, second.position), 80.0f, "the train did not leave");
            Assert.AreSame(second, trains.Ridden, "the rider was left behind");
            Vector3 now = second.InverseTransformPoint(rider.transform.position);
            Assert.Less(new Vector2(now.x - seat.x, now.z - seat.z).magnitude, 0.6f, "the rider slid along the car as it went");
            Assert.That(now.y, Is.InRange(MonorailCarKit.Floor - 0.1f, MonorailCarKit.Floor + 0.5f), "the rider is not on the car's floor");
            Assert.AreEqual(0, trains.Hits, "a rider was hit by their own train");

            // The doors are shut while it runs.
            Physics.SyncTransforms();
            doorway = second.TransformPoint(0.0f, MonorailCarKit.Floor + 1.2f, MonorailCarKit.DoorAt);
            Assert.IsTrue(Physics.Raycast(doorway, second.right, MonorailCarKit.HalfWidth + 0.9f, ~0, QueryTriggerInteraction.Ignore), "a door is open on a moving train");

            // E at the doors from inside opens them while it runs (owner, 2026-12-04: "make it so i can press E to open the doors on the
            // monorail cars from the inside while its moving"): the side looked at, for a few seconds, then shut again by themselves.
            var hand = streamer.GetComponent<MonorailDoorInteractor>();
            Assert.IsNotNull(hand, "nothing to open a car's doors with from inside");
            SignalClock.Shared = () => clock;
            Vector3 nearDoor = second.TransformPoint(0.6f, MonorailCarKit.Floor + 0.05f, MonorailCarKit.DoorAt - 0.8f);
            Assert.IsTrue(MonorailDoorInteractor.TryFind(trains, nearDoor, second.right, out int doorLine, out int doorTrain, out int doorCar, out int doorSide, out Vector3 handAt),
                "a rider looking at the car's side has nothing to open");
            Assert.AreEqual((0, 1, 1), (doorTrain, doorCar, doorSide), "the doors found are not this car's, on the side looked at");
            Assert.IsFalse(MonorailDoorInteractor.TryFind(trains, nearDoor, second.forward, out _, out _, out _, out _, out _), "doors found looking along the car");
            hand.Press(doorLine, doorTrain, doorCar, doorSide, handAt);
            Assert.IsTrue(hand.LastWorked, "the doors did not give");
            for (int i = 0; i < 25; i++)
            {
                clock += 0.1;
                trains.Run(rider.transform.position, clock);
            }
            Assert.Greater(timetable.At(0, clock).Speed, MonorailTrains.HitSpeed, "setup: the train stopped");
            Assert.Greater(trains.DoorsOpen(doorLine, doorTrain, doorCar, doorSide), 0.98f, "the doors did not open on the moving train");
            Assert.Less(trains.DoorsOpen(doorLine, doorTrain, doorCar, -doorSide), 0.02f, "the doors on the other side opened too");
            Physics.SyncTransforms();
            doorway = second.TransformPoint(0.0f, MonorailCarKit.Floor + 1.2f, MonorailCarKit.DoorAt);
            Assert.IsFalse(Physics.Raycast(doorway, second.right, MonorailCarKit.HalfWidth + 0.9f, ~0, QueryTriggerInteraction.Ignore), "something still stands in the opened doorway");
            Assert.AreSame(second, trains.Ridden, "the rider fell out of the car");
            for (int i = 0; i < (int)((MonorailDoors.StayOpen + 2.0 * MonorailTimetable.DoorSeconds) / 0.1) + 5; i++)
            {
                clock += 0.1;
                trains.Run(rider.transform.position, clock);
            }
            Assert.Less(trains.DoorsOpen(doorLine, doorTrain, doorCar, doorSide), 0.02f, "the released doors did not shut by themselves");
            SignalClock.Shared = null;

            // A body standing on the beam ahead of it is hit, and does not ride.
            TrainState state = timetable.At(0, clock);
            Assert.Greater(state.Speed, MonorailTrains.HitSpeed, "setup: the train is not moving");
            line.BeamAt(state.S + state.Direction * 45.0, MonorailLine.SideOf(state.Direction), out Vec2 ahead, out _, out double top);
            GameObject walker = Body(new Vector3((float)ahead.X, (float)top + 0.05f, (float)ahead.Y));
            LocalPlayerBody.Claim(walker);
            for (int i = 0; i < 60 && trains.Hits == 0; i++)
            {
                clock += 0.1;
                trains.Run(walker.transform.position, clock);
            }
            Assert.AreEqual(1, trains.Hits, "a body on the beam was not hit by the train");
            Assert.IsNull(trains.Ridden, "the body the train hit is riding it");
        }
    }
}
