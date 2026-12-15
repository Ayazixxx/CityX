using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A MONORAIL STATION'S LIFTS (World.LiftPlan.ForStation, StationShape.PlaceLift; docs/LAYERED_CITY_PLAN.md, "A station's lifts"): a
    /// shaft of its own beyond the end of each platform its stair does not leave from, on the line's strip, its doorway toward the
    /// platform; the same lift as a building's to the shared state, the buttons and the session.
    /// </summary>
    public sealed class StationLiftTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        [SetUp]
        public void SetUp()
        {
            PowerGrid.Reset();
            Lifts.Shared.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            PowerGrid.Reset();
            Lifts.Shared.Clear();
        }

        private static IEnumerable<(PlanWorld Plan, StationShape Shape, int Side, LiftPlan Lift)> AllLifts(PlanWorld plan)
        {
            MonorailNetwork monorail = MonorailPlan.For(plan);
            foreach (MonorailStation station in monorail.Stations)
            {
                StationShape shape = monorail.ShapeOf(plan, station.Id);
                for (int side = 0; side < 2; side++)
                {
                    LiftPlan lift = LiftPlan.ForStation(plan, station.Id, side);
                    Assert.AreEqual(shape.HasLift[side], lift != null, $"station {station.Id}, platform {side}: the plan and the lift disagree on whether there is one");
                    if (lift != null)
                    {
                        yield return (plan, shape, side, lift);
                    }
                }
            }
        }

        private static (StationShape Shape, int Side, LiftPlan Lift) ALift()
        {
            foreach ((PlanWorld _, StationShape shape, int side, LiftPlan lift) in AllLifts(World.Plan))
            {
                return (shape, side, lift);
            }
            Assert.Fail("setup: no station in the city has a lift");
            return default;
        }

        private static Vector3 InWorld(LiftPlan lift, Vector2 local, float y)
        {
            lift.LocalToWorld(local.x, local.y, out double x, out double z);
            return new Vector3((float)x, y, (float)z);
        }

        /// <summary>A place in the world as the station has it: how far along the line from its middle, how far to the left.</summary>
        private static void InStation(StationShape shape, Vector3 p, out double along, out double left)
        {
            Vec2 from = new Vec2(p.x, p.z) - shape.Station.P;
            along = from.X * shape.Station.Along.X + from.Y * shape.Station.Along.Y;
            Vec2 perp = shape.Station.Along.Perp;
            left = from.X * perp.X + from.Y * perp.Y;
        }

        [Test]
        public void AStationsLiftIsBuiltWithABuildingsWallsAndDoorway()
        {
            Assert.AreEqual(FloorPlan.WallThickness, (float)StationShape.LiftWall, 1e-6f, "the shaft's walls are not a building's (AddLiftShaft builds them so)");
            Assert.AreEqual(ApartmentLayout.LiftDoor, (float)StationShape.LiftDoor, 1e-6f, "the doorway is not as wide as a building's lift's");
        }

        [Test]
        public void EveryPlatformHasALiftOnTheStripBeyondTheEndItsStairDoesNotLeaveFrom()
        {
            // In the tests' city and in the one that is played.
            foreach (PlanWorld plan in new[] { World.Plan, PlanWorld.Create(CitySeed.Default, PlanConfig.For(CityScale.Default)) })
            {
                MonorailNetwork monorail = MonorailPlan.For(plan);
                Assert.IsNotEmpty(monorail.Stations, "setup: this city has no stations");
                int lifts = 0;
                foreach ((PlanWorld _, StationShape shape, int side, LiftPlan lift) in AllLifts(plan))
                {
                    lifts++;
                    string where = $"station {shape.Station.Id}, platform {side}";
                    double sign = side == 0 ? 1.0 : -1.0, half = StationShape.LiftOuterHalf, halfLong = StationShape.LiftOuterHalfLong;
                    Assert.AreEqual(2, lift.Floors, where);
                    Assert.AreEqual(shape.Station.Id, lift.Station, where);
                    Assert.AreEqual(side, lift.Platform, where);
                    Assert.AreEqual((float)shape.PlatformTop, lift.FloorY(1), 1e-4f, where + ": its upper storey is not the platform");

                    // The shaft: beyond the end the stair does not leave from, under the platform's own width, clear of the cars.
                    InStation(shape, InWorld(lift, Vector2.zero, 0.0f), out double along, out double left);
                    Assert.AreEqual(-shape.StairEnd(side), System.Math.Sign(along), where + ": the lift stands at the stair's end of the platform");
                    Assert.AreEqual(StationShape.HalfLength + StationShape.LiftGangway + halfLong, System.Math.Abs(along), 1e-3, where);
                    Assert.Greater(sign * left - half, shape.Edge + 0.2, where + ": the shaft stands in the way of the cars");
                    Assert.Less(sign * left + half, shape.Outer, where + ": the shaft is wider than the platform it serves");
                    for (int a = -1; a <= 1; a += 2)
                    {
                        for (int b = -1; b <= 1; b += 2)
                        {
                            Vector3 corner = InWorld(lift, new Vector2(a * (float)half, b * (float)halfLong), 0.0f);
                            var p = new Vec2(corner.x, corner.z);
                            Assert.IsTrue(MonorailPlanner.OwnGround(plan, p, 0.1), where + $": a corner of the shaft at {p.X:F0}, {p.Y:F0} is on a street or its pavement");
                            Assert.Less(plan.BuildingAt(p.X, p.Y, 0.1), 0, where + ": a corner of the shaft is in a building");
                        }
                    }

                    // The doorway: out of it and over the gangway is onto the platform, on both levels the same wall.
                    Vector2 door = lift.OnDoorWall((lift.DoorFrom + lift.DoorTo) * 0.5f, 0.0f);
                    Vector3 before = InWorld(lift, door + lift.DoorOut * ((float)StationShape.LiftGangway + 1.0f), lift.FloorY(1));
                    InStation(shape, before, out double onAlong, out double onLeft);
                    Assert.Less(System.Math.Abs(onAlong), StationShape.HalfLength, where + ": a metre past the gangway out of the doorway is not over the platform");
                    Assert.That(sign * onLeft, Is.InRange(shape.Edge + 0.7, shape.Outer - 0.7), where + ": the doorway does not open onto the platform's floor");

                    // The street: no ground shows through the cabin's floor; the apron slopes from the doorway down to the ground at its
                    // foot, no steeper than a ramp is walked.
                    for (float x = -(float)half; x <= (float)half; x += (float)half * 0.5f)
                    {
                        for (float z = -(float)halfLong; z <= (float)halfLong; z += (float)halfLong * 0.5f)
                        {
                            Vector3 under = InWorld(lift, new Vector2(x, z), 0.0f);
                            Assert.LessOrEqual(plan.GroundHeight(under.x, under.z) + PlanBuildings.PavingRise, lift.FloorY(0) + 1e-3,
                                where + $": the strip's paving under the shaft at {x:F1}, {z:F1} of it is over its floor");
                        }
                    }
                    double length = shape.LiftApronLength[side];
                    Assert.That(length, Is.InRange(StationShape.LiftApron - 1e-6, StationShape.LiftApronMost + 1e-6), where);
                    Assert.Less(length, StationShape.LiftGangway + StationShape.EndFrame - MonorailPlanner.ColumnSize * 0.5, where + ": the apron runs into the frame under the platform's end");
                    for (int corner = 0; corner < 2; corner++)
                    {
                        Vector3 foot = InWorld(lift, new Vector2((corner == 0 ? -1.0f : 1.0f) * (float)half, -(float)halfLong - (float)length), 0.0f);
                        double ground = plan.GroundHeight(foot.x, foot.z) + PlanBuildings.PavingRise;
                        double nearest = System.Math.Min(System.Math.Abs(shape.LiftApronFoot[side][0] - ground), System.Math.Abs(shape.LiftApronFoot[side][1] - ground));
                        Assert.Less(nearest, 0.06, where + ": a corner of the apron's foot is not at the strip's paving");
                        Assert.Less(shape.LiftApronFoot[side][corner], lift.FloorY(0) + 0.1, where + ": the apron climbs from the doorway (the doorway is in a dip)");
                        // (A third of what the body's own slope limit lets it walk; the hilliest station of the game's city has 32 in 100.)
                        Assert.Less((lift.FloorY(0) - ground) / length, 0.4, where + $": the apron falls {lift.FloorY(0) - ground:F2} m in {length:F1} m");
                    }
                    Assert.Greater(lift.FloorY(1) - lift.FloorY(0), LiftPlan.CabinHeight + 1.0f, where + ": the platform is no storey over the street");

                    // Its number is its own, and finds it again.
                    Assert.AreEqual(LiftPlan.StationId(shape.Station.Id, side), lift.Id, where);
                    Assert.AreSame(lift, LiftPlan.ForStation(plan, shape.Station.Id, side), where + ": asked for twice, two lifts");
                }
                Assert.GreaterOrEqual(lifts, monorail.Stations.Count, "fewer lifts than stations: most platforms have none");
            }
        }

        [Test]
        public void AStationsLiftRunsBetweenTheStreetAndThePlatformAndNeedsNoPower()
        {
            (StationShape _, int _, LiftPlan lift) = ALift();
            var lifts = new Lifts();
            var carried = new List<(int, int, int)>();
            lifts.Carried += (id, from, to) => carried.Add((id, from, to));
            Assert.IsTrue(lift.Powered, "a station's lift has no power");
            Assert.AreEqual(0, lift.HomeFloor);
            Assert.AreEqual(0, lifts.FloorOf(lift), "it waits at the street");
            Assert.AreEqual("G", lift.NameOf(0));
            Assert.AreEqual("P", lift.NameOf(1));
            Assert.IsFalse(lift.TryLadder(out _), "a ladder in a shaft that is never open");
            Assert.IsFalse(lifts.Do(lift, 0, LiftAsk.Pry, 1.0f), "the doors of a lift that runs were forced");
            Assert.IsFalse(lifts.Do(lift, 2, LiftAsk.Call, 1.0f), "a storey it has not got");

            // Called from the platform: it comes, and whoever is in it is carried up.
            float now = 10.0f;
            Assert.IsTrue(lifts.Do(lift, 1, LiftAsk.Call, now));
            float ride = Lifts.RideSeconds(1);
            lifts.Tick(now += ride * 0.5f + 0.05f);
            Assert.AreEqual(1, lifts.FloorOf(lift));
            CollectionAssert.AreEqual(new[] { (lift.Id, 0, 1) }, carried);
            lifts.Tick(now += ride * 0.5f + Lifts.DoorSeconds + 0.05f);
            Assert.AreEqual(LiftPhase.Open, lifts.PhaseOf(lift));
            Assert.AreEqual(1.0f, lifts.DoorOpen(lift, 1, now), 1e-3f, "the platform's doors are not open with the cabin there");
            Assert.AreEqual(0.0f, lifts.DoorOpen(lift, 0, now), "the street's doors stand open with the cabin at the platform");

            // In the cabin is riding it; before its doorway is not.
            Vector3 inCabin = InWorld(lift, lift.Inside.center, lift.FloorY(1) + 0.05f);
            Assert.IsTrue(lift.IsRiding(1, inCabin));
            Assert.IsFalse(lift.IsRiding(0, inCabin), "a body at the platform rides a cabin at the street");
            Vector2 door = lift.OnDoorWall((lift.DoorFrom + lift.DoorTo) * 0.5f, 0.0f);
            Assert.IsFalse(lift.IsRiding(1, InWorld(lift, door + lift.DoorOut * 1.0f, lift.FloorY(1) + 0.05f)));
            Assert.AreEqual(1, lift.NearestFloor(lift.FloorY(1) - 2.0f));
            Assert.AreEqual(0, lift.NearestFloor(lift.FloorY(0) + 2.0f));
        }

        [Test]
        public void AHandFindsTheCallButtonOnBothLevelsAndThePanelInTheCabin()
        {
            (StationShape _, int _, LiftPlan lift) = ALift();
            Vector2 door = lift.OnDoorWall((lift.DoorFrom + lift.DoorTo) * 0.5f, 0.0f);
            for (int floor = 0; floor < 2; floor++)
            {
                Vector3 feet = InWorld(lift, door + lift.DoorOut * 1.2f, lift.FloorY(floor) + 0.05f);
                Assert.AreSame(lift, LiftPlan.StationLiftAt(World.Plan, feet), $"storey {floor}: a body before the doorway is at no lift");
                Vector3 button = LiftInteractor.InWorld(lift, lift.CallButton(floor));
                Vector3 eye = feet + Vector3.up * 2.2f;
                Assert.IsTrue(LiftInteractor.TryFind(World, feet, eye, (button - eye).normalized, out LiftPlan found, out int at, out LiftSpot spot, out Vector3 point),
                    $"storey {floor}: looking at the call button from before the doorway finds nothing");
                Assert.AreSame(lift, found);
                Assert.AreEqual(floor, at);
                Assert.AreEqual(LiftSpot.CallButton, spot);
                Assert.Less(Vector3.Distance(button, point), 0.01f);
                // The button is on the shaft's front, outside it.
                lift.WorldToLocal(button.x, button.z, out double bx, out double bz);
                Assert.Less(bz, lift.Shaft.yMin, $"storey {floor}: the call button is not before the door wall");
                Assert.Less(System.Math.Abs(bx), StationShape.LiftOuterHalf - 0.1, $"storey {floor}: the call button is off the shaft's front");
            }

            // In the cabin (at the street, where it waits): the panel.
            Vector3 inside = InWorld(lift, lift.Inside.center, lift.FloorY(0) + 0.05f);
            Vector3 panel = LiftInteractor.InWorld(lift, lift.Panel(0));
            Vector3 head = inside + Vector3.up * 2.2f;
            Assert.IsTrue(LiftInteractor.TryFind(World, inside, head, (panel - head).normalized, out LiftPlan mine, out int here, out LiftSpot what, out _),
                "in the cabin, looking at its panel finds nothing");
            Assert.AreSame(lift, mine);
            Assert.AreEqual(0, here);
            Assert.AreEqual(LiftSpot.Panel, what);
            lift.WorldToLocal(panel.x, panel.z, out double px, out double pz);
            Assert.IsTrue(lift.Cabin.Contains(new Vector2((float)px, (float)pz)), "the panel is not in the cabin");

            // Far from any station: no lift.
            Assert.IsNull(LiftPlan.StationLiftAt(World.Plan, InWorld(lift, door + lift.DoorOut * 12.0f, lift.FloorY(0))), "a body 12 m off is at the lift");
        }

        [Test]
        public void TheServerLetsAStationsLiftThroughAndRefusesOneThatCannotExist()
        {
            CityWorld was = CurrentWorld.Instance;
            CurrentWorld.Instance = World;
            try
            {
                (StationShape _, int _, LiftPlan lift) = ALift();
                Assert.GreaterOrEqual(lift.Id, LiftPlan.FirstStationId);
                Assert.Less(World.BuildingCount, LiftPlan.FirstStationId, "a building's number could be taken for a station lift's");
                Assert.IsTrue(LiftsNetwork.Acceptable(new LiftMessage { Building = lift.Id, Floor = 1, Ask = (byte)LiftAsk.Call }, out LiftPlan found));
                Assert.AreSame(lift, found);
                Assert.IsTrue(LiftsNetwork.Acceptable(new LiftMessage { Building = lift.Id, Floor = 0, Ask = (byte)LiftAsk.Send }, out _));
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = lift.Id, Floor = 2, Ask = (byte)LiftAsk.Call }, out _), "a storey over the platform");
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = lift.Id, Floor = -1 }, out _));
                int stations = MonorailPlan.For(World.Plan).Stations.Count;
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = LiftPlan.StationId(stations, 0) }, out _), "a station the line has not got");
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = int.MaxValue }, out _));

                // What a joining player is told of it is what the server has: a cabin sent to the platform is among the moved.
                Lifts.Shared.Do(lift, 1, LiftAsk.Call, 5.0f);
                CollectionAssert.Contains(Lifts.Shared.AllMoved(), (lift.Id, 1));
                Lifts.Shared.Clear();
                Lifts.Shared.Place(lift, 1);
                Assert.AreEqual(1, Lifts.Shared.FloorOf(lift));
            }
            finally
            {
                CurrentWorld.Instance = was;
            }
        }
    }
}
