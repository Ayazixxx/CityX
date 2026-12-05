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
            var said = new List<AbilityEvent>();
            rider.AddComponent<MonorailRiderSync>().Fired += said.Add;
            LocalPlayerBody.Claim(rider);
            Physics.SyncTransforms();
            trains.Run(rider.transform.position, clock);
            Assert.AreSame(second, trains.Ridden, "a body standing in a car is not riding it");
            // It says which car it rides, and how the session's clock stands to its own: for its copies on the other machines.
            Assert.AreEqual(1, said.Count, "the rider did not say, once, which car it rides");
            Assert.IsTrue(MonorailRiderSync.TryUnpack(said[0].N, out int saidLine, out int saidTrain, out int saidCar));
            Assert.AreEqual((0, 0, 1), (saidLine, saidTrain, saidCar), "the rider named another car than the one it is in");
            Assert.AreEqual(clock - Time.timeAsDouble, MonorailRiderSync.JoinClock(said[0].A, said[0].B), 0.002, "the rider's word for the clocks is off");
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

            // Whoever stands on something of the city over the line (a bridge, a floor) is not taken along by the train passing
            // under them; with nothing between them and the roof, as high over it as a jump goes, they are the roof's.
            Physics.SyncTransforms();
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.transform.SetPositionAndRotation(second.TransformPoint(0.0f, MonorailCarKit.RoofTop + 3.0f, 0.0f), second.rotation);
            deck.transform.localScale = new Vector3(6.0f, 0.4f, 6.0f);
            GameObject above = Body(second.TransformPoint(0.0f, MonorailCarKit.RoofTop + 3.25f, 0.0f));
            LocalPlayerBody.Claim(above);
            Physics.SyncTransforms();
            Vector3 stoodAt = above.transform.position;
            trains.Run(stoodAt, clock);
            Assert.IsNull(trains.Ridden, "a body standing on a deck over the line rides the train passing under it");
            clock += 0.1;
            trains.Run(stoodAt, clock);
            Assert.Less(Vector3.Distance(stoodAt, above.transform.position), 0.01f, "a body on a deck over the line was taken along by the train under it");
            deck.SetActive(false);
            above.transform.position = second.TransformPoint(0.0f, MonorailCarKit.RoofTop + 3.25f, 0.0f);
            Physics.SyncTransforms();
            trains.Run(above.transform.position, clock);
            Assert.AreSame(second, trains.Ridden, "a body in the air over a car's roof, as high as a jump goes, has lost the train");
            Assert.AreEqual(0, trains.Hits);

            // A train hits what it comes at: nobody a step behind its last car as it leaves them.
            TrainState leaving = timetable.At(0, clock);
            Assert.Greater(leaving.Speed, MonorailTrains.HitSpeed, "setup: the train is not moving");
            Transform last = leaving.Direction > 0 ? cars[0] : cars[cars.Length - 1];
            GameObject behind = Body(last.TransformPoint(0.0f, 0.05f, -leaving.Direction * (MonorailCarKit.HalfLength + 0.2f)));
            LocalPlayerBody.Claim(behind);
            Physics.SyncTransforms();
            Assert.IsTrue(MonorailTrains.IsInTheWay(last.InverseTransformPoint(behind.transform.position)), "setup: the body is not at the car's end");
            trains.Run(behind.transform.position, clock);
            Assert.AreEqual(0, trains.Hits, "a body a step behind a train that is leaving it was hit by it");
            Assert.IsNull(trains.Ridden);

            // The cars are joined: from one roof to the next there is something to stand on the whole way.
            Physics.SyncTransforms();
            for (float along = MonorailCarKit.HalfLength - 0.5f; along <= MonorailCarKit.HalfLength + (float)MonorailTimetable.CarGap + 0.5f; along += 0.1f)
            {
                Vector3 over = second.TransformPoint(0.0f, MonorailCarKit.RoofTop + 1.0f, along);
                Assert.IsTrue(Physics.Raycast(over, -second.up, out RaycastHit roof, 3.0f, ~0, QueryTriggerInteraction.Ignore), $"nothing under a foot {along:F1} m along the roof");
                // (On a grade the next car's roof stands a few centimetres off this one's: a step a foot takes.)
                Assert.AreEqual(1.0f, roof.distance, 0.12f, $"the roofs are not one level {along:F1} m along: a foot goes down between the cars");
            }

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

            // ANOTHER PLAYER'S COPY THAT RIDES: shown where its owner was a quarter of a second ago, it is put where that was IN ITS
            // CAR, in the car as it stands now; left where the network has it, it would stand metres behind its place.
            for (int i = 0; i < 600 && timetable.At(0, clock).Speed < MonorailTimetable.Cruise - 0.5; i++)
            {
                clock += 0.1;
            }
            double speed = timetable.At(0, clock).Speed;
            Assert.Greater(speed, MonorailTimetable.Cruise - 0.5, "setup: the train never got up to speed again");
            const double Late = 0.25, OwnersClockBehind = 5000.25;
            MonorailTrains.CarPose(line, timetable.At(0, clock - Late), 2, out Vector3 wasAt, out Quaternion wasTurned);
            var place = new Vector3(0.4f, MonorailCarKit.Floor + 0.02f, -2.0f);
            Vector3 shownAt = wasAt + wasTurned * place;
            GameObject copy = Body(shownAt);
            var sync = copy.AddComponent<MonorailRiderSync>();
            sync.Shown = () => new BodyMoment { Time = clock - Late - OwnersClockBehind, Position = shownAt, Rotation = wasTurned, Scale = Vector3.one };
            MonorailRiderSync.SplitClock(OwnersClockBehind, out float whole, out float rest);
            var word = new AbilityEvent(0, shownAt, Vector3.zero, whole, rest, MonorailRiderSync.Pack(0, 0, 2));
            Assert.IsTrue(NetworkedAbilitySync.IsPlausible(word.Origin, word.Direction, word.A, word.B, word.N, shownAt), "the rider's word would not pass the server");
            sync.PlayRemote(word);
            trains.Run(shownAt, clock);
            Transform third = trains.CarsOf(0, 0)[2];
            Vector3 put = third.InverseTransformPoint(copy.transform.position);
            Assert.Less(Vector3.Distance(place, put), 0.05f, $"a rider's copy is not where its owner stood in the car: {put}, not {place}");
            Assert.Greater(Vector3.Distance(shownAt, copy.transform.position), (float)(0.8 * Late * speed), "setup: the copy was shown late by nothing");
            Assert.Less(Quaternion.Angle(third.rotation, copy.transform.rotation), 0.5f, "a rider's copy does not face as its owner did in the car");
            // A place the clocks' disagreement would put through the car's end is brought back into the car.
            Vector3 through = wasAt + wasTurned * new Vector3(0.0f, MonorailCarKit.Floor + 0.02f, -MonorailCarKit.HalfLength - 2.0f);
            sync.Shown = () => new BodyMoment { Time = clock - Late - OwnersClockBehind, Position = through, Rotation = wasTurned, Scale = Vector3.one };
            trains.Run(shownAt, clock);
            put = third.InverseTransformPoint(copy.transform.position);
            Assert.Greater(put.z, -MonorailCarKit.HalfLength + 0.3f, $"a rider's copy stands through its car's end: {put}");
            // Told that its owner has left the train, it is the network's alone again.
            sync.PlayRemote(new AbilityEvent(0, shownAt, Vector3.zero));
            copy.transform.position = shownAt;
            trains.Run(shownAt, clock);
            Assert.Less(Vector3.Distance(shownAt, copy.transform.position), 0.001f, "a copy that has left the train is still put in it");
            Assert.AreEqual(0, MonorailRiderSync.Copies.Count, "a copy that rides nothing is still on the riders' list");
        }
    }
}
