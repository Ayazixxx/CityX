using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The lifts (docs/BUILDING_TYPES.md "Elevators"): where a building's shaft, doorways and buttons are, the rules a cabin and its doors
    /// follow, what a dead lift is (doors to force, a ladder up the shaft with landings), and what the session's server lets through.
    /// </summary>
    public sealed class LiftTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private Lifts _lifts;
        private readonly List<(int Building, int From, int To)> _carried = new List<(int, int, int)>();

        [SetUp]
        public void SetUp()
        {
            PowerGrid.Reset();
            Lifts.Shared.Clear();
            _lifts = new Lifts();
            _carried.Clear();
            _lifts.Carried += (building, from, to) => _carried.Add((building, from, to));
        }

        [TearDown]
        public void TearDown()
        {
            PowerGrid.Reset();
            Lifts.Shared.Clear();
        }

        /// <summary>
        /// The lift's music (owner, 2026-12-04): all of it in the cabin whether the doors are open or shut; out of the open doorway only,
        /// less the further off; nothing through shut doors, behind the shaft's other walls, or on another storey.
        /// </summary>
        [Test]
        public void ALiftsMusicIsHeardInTheCabinAndJustOutsideItsOpenDoors()
        {
            LiftPlan lift = null;
            foreach (LiftPlan candidate in AllLifts())
            {
                lift = candidate;
                break;
            }
            Assert.IsNotNull(lift, "setup: no lift in the city");
            float middle = (lift.DoorFrom + lift.DoorTo) * 0.5f;
            UnityEngine.Vector3 At(UnityEngine.Vector2 p, float y) => new UnityEngine.Vector3(p.x, y, p.y);
            UnityEngine.Vector3 inCabin = At(lift.Inside.center, 0.05f);
            Assert.AreEqual(1.0f, LiftMusic.Loudness(lift, inCabin, 0.0f), "in the cabin with its doors shut");
            Assert.AreEqual(1.0f, LiftMusic.Loudness(lift, inCabin, 1.0f), "in the cabin with its doors open");
            Assert.AreEqual(1.0f, LiftMusic.Loudness(lift, At(lift.Inside.center, 2.6f), 0.0f), "a head's height up the cabin");

            float before = float.MaxValue;
            for (float outside = 0.4f; outside < LiftMusic.OutsideReach + 2.0f; outside += 0.4f)
            {
                UnityEngine.Vector3 landing = At(lift.OnDoorWall(middle, outside), 0.05f);
                Assert.AreEqual(0.0f, LiftMusic.Loudness(lift, landing, 0.0f), $"{outside} m outside shut doors");
                float open = LiftMusic.Loudness(lift, landing, 1.0f);
                Assert.LessOrEqual(open, LiftMusic.AtTheDoorway, $"{outside} m outside: as loud as in the cabin");
                Assert.LessOrEqual(open, before, $"{outside} m outside: louder than nearer the doorway");
                Assert.LessOrEqual(LiftMusic.Loudness(lift, landing, 0.5f), open, "louder through doors half open than open");
                if (outside < LiftMusic.OutsideReach - 0.5f) Assert.Greater(open, 0.0f, $"{outside} m outside the open doors: nothing");
                if (outside >= LiftMusic.OutsideReach) Assert.AreEqual(0.0f, open, $"{outside} m outside: still heard");
                before = open;
            }
            // Behind the shaft, and on the storeys over and under: nothing, doors open or not.
            Assert.AreEqual(0.0f, LiftMusic.Loudness(lift, At(lift.OnDoorWall(middle, -(lift.Shaft.width + lift.Shaft.height)), 0.05f), 1.0f), "behind the shaft");
            Assert.AreEqual(0.0f, LiftMusic.Loudness(lift, At(lift.Inside.center, LiftPlan.CabinHeight + 1.0f), 1.0f), "over the cabin");
            Assert.AreEqual(0.0f, LiftMusic.Loudness(lift, At(lift.OnDoorWall(middle, 1.0f), -lift.Interior.Storey), 1.0f), "on the landing below");

            // The song is where the clock says, and comes round.
            Assert.AreEqual(12.5f, LiftMusic.SongTime(12.5, 200.0f), 1e-4f);
            Assert.AreEqual(12.5f, LiftMusic.SongTime(200.0 * 37 + 12.5, 200.0f), 1e-3f);
            Assert.AreEqual(0.0f, LiftMusic.SongTime(55.0, 0.0f));
        }

        private static IEnumerable<LiftPlan> AllLifts(int stride = 1)
        {
            int seen = 0;
            for (int id = 0; id < World.BuildingCount; id++)
            {
                BuildingSite site = World.Building(id);
                LiftPlan lift = site.Exists ? LiftPlan.For(site) : null;
                if (lift != null && seen++ % stride == 0)
                {
                    yield return lift;
                }
            }
        }

        private static LiftPlan ALift(bool powered, int leastFloors = 5)
        {
            foreach (LiftPlan lift in AllLifts())
            {
                if (lift.Floors >= leastFloors && PowerGrid.HasPowerFromTheStart(lift.Site) == powered)
                {
                    return lift;
                }
            }
            Assert.Fail($"no lift of {leastFloors} storeys {(powered ? "with" : "without")} power");
            return null;
        }

        /// <summary>Runs a lift's time on in small steps, as frames do.</summary>
        private void Run(ref float now, float seconds)
        {
            for (float until = now + seconds; now < until;)
            {
                now = Mathf.Min(until, now + 0.05f);
                _lifts.Tick(now);
            }
        }

        // ---- the plan ----

        /// <summary>
        /// Every lift in the city has room in its cabin (owner, 2026-12-04, from inside one with 1.8 m of floor across: "make it so the
        /// smallest elevators can be is a bit bigger, this is pretty tight"): the shaft is ApartmentLayout.LiftShaft both ways at the
        /// least, a lift across a corridor's end included, and the cabin's floor 3 m across and more.
        /// </summary>
        [Test]
        public void EveryLiftHasACabinABodyTurnsRoundIn()
        {
            int lifts = 0;
            float least = float.MaxValue;
            foreach (LiftPlan lift in AllLifts())
            {
                lifts++;
                string where = $"building {lift.Site.Id}";
                Assert.GreaterOrEqual(lift.Shaft.width, ApartmentLayout.LiftShaft - 0.01f, where + ": a shaft narrower than a lift's");
                Assert.GreaterOrEqual(lift.Shaft.height, ApartmentLayout.LiftShaft - 0.01f, where + ": a shaft narrower than a lift's");
                least = Mathf.Min(least, Mathf.Min(lift.Cabin.width, lift.Cabin.height));
                Assert.GreaterOrEqual(lift.Cabin.width, 3.0f, where + ": a cramped cabin");
                Assert.GreaterOrEqual(lift.Cabin.height, 3.0f, where + ": a cramped cabin");
            }
            Assert.Greater(lifts, 100, "setup: hardly a lift in the city");
            TestContext.WriteLine($"{lifts} lifts, the narrowest cabin {least:F2} m across");
        }

        [Test]
        public void ALiftsDoorwayButtonsAndCabinAreWhereItsShaftIs()
        {
            int tried = 0;
            foreach (LiftPlan lift in AllLifts(5))
            {
                tried++;
                string where = $"building {lift.Site.Id}";
                InteriorPlan plan = lift.Interior;
                Assert.IsTrue(plan.HasLift, where);
                Assert.Greater(lift.Floors, 3, where + ": a lift in a building of three storeys");
                Assert.Greater(lift.Inside.width, 2.0f, where);
                Assert.Greater(lift.Inside.height, 2.0f, where);
                // The doorway is in the door wall, between the shaft's corners, the same on every storey.
                bool alongZ = lift.DoorSide < 2;
                float low = alongZ ? lift.Inside.yMin : lift.Inside.xMin, high = alongZ ? lift.Inside.yMax : lift.Inside.xMax;
                Assert.GreaterOrEqual(lift.DoorFrom, low - 0.01f, where + ": the doorway begins before the shaft");
                Assert.LessOrEqual(lift.DoorTo, high + 0.01f, where + ": the doorway ends past the shaft");
                Assert.That(lift.DoorTo - lift.DoorFrom, Is.EqualTo(ApartmentLayout.LiftDoor).Within(0.01f), where);
                foreach (int floor in new[] { 0, lift.Floors / 2, lift.Floors - 1 })
                {
                    FloorPlan rooms = plan.Floor(floor);
                    Assert.GreaterOrEqual(rooms.LiftDoor, 0, where + $": no lift doorway on storey {floor}");
                    PlannedSpan door = rooms.Doors[rooms.LiftDoor];
                    Assert.AreEqual(lift.DoorFrom, door.From, 0.001f, where + $": the doorway moves on storey {floor}");
                    Assert.AreEqual(lift.DoorLine, door.At, 0.001f, where);
                    // The call button: outside the shaft, on the landing; the panel: in the cabin.
                    Vector3 button = lift.CallButton(floor);
                    Vector2 landing = new Vector2(button.x, button.z) + lift.DoorOut * 0.4f;
                    int room = rooms.RoomAt(landing);
                    Assert.GreaterOrEqual(room, 0, where + $": the call button of storey {floor} is over nothing");
                    Assert.AreNotEqual(RoomType.LiftShaft, rooms.Rooms[room].Type, where + ": the call button is in the shaft");
                    Assert.AreEqual(lift.FloorY(floor) + LiftPlan.ButtonHeight, button.y, 0.001f, where);
                    Vector3 panel = lift.Panel(floor);
                    Assert.IsTrue(lift.Cabin.Contains(new Vector2(panel.x, panel.z)), where + ": the panel is not in the cabin");
                }
                Rect cabin = lift.Cabin;
                Assert.IsTrue(cabin.xMin > lift.Inside.xMin && cabin.yMin > lift.Inside.yMin && cabin.xMax < lift.Inside.xMax && cabin.yMax < lift.Inside.yMax,
                    where + ": the cabin does not fit its shaft");
                Assert.AreEqual(PowerGrid.HasPowerFromTheStart(lift.Site) ? 0 : lift.Floors - 1, lift.HomeFloor, where);
            }
            Assert.Greater(tried, 200);
        }

        [Test]
        public void AStoreysWallsLeaveTheShaftToTheChunkAndItsFloorsAreHoled()
        {
            var buffer = new MeshBuffer();
            int tried = 0;
            foreach (LiftPlan lift in AllLifts(60))
            {
                tried++;
                buffer.Clear();
                CityMeshBuilder.BuildStorey(lift.Site, 1, buffer);
                // Nothing of the storey's own stands across the doorway (the lift's doors are objects of their own), no wall of the storey
                // lies along the shaft's sides (they are the chunk's), and only the ladder is inside the shaft. By where each triangle's
                // middle is.
                float half = FloorPlan.WallThickness * 0.5f, floorY = lift.FloorY(1);
                Rect inside = Rect.MinMaxRect(lift.Inside.xMin + 0.05f, lift.Inside.yMin + 0.05f, lift.Inside.xMax - 0.05f, lift.Inside.yMax - 0.05f);
                Vector2 ladder = lift.LadderLine;
                for (int t = 0; t < buffer.Triangles.Count; t += 3)
                {
                    Vector3 middle = (buffer.Vertices[buffer.Triangles[t]] + buffer.Vertices[buffer.Triangles[t + 1]] + buffer.Vertices[buffer.Triangles[t + 2]]) / 3.0f;
                    var p = new Vector2(middle.x, middle.z);
                    string where = $"building {lift.Site.Id}: a triangle of the storey at {middle}";
                    if (inside.Contains(p))
                    {
                        Assert.Less(Vector2.Distance(p, ladder), Ladders.RungHalfWidth + 0.1f, where + " is inside the lift's shaft");
                        continue;
                    }
                    // On one of the shaft's four lines, between its corners.
                    bool onX = (Mathf.Abs(p.x - lift.Shaft.xMin) < half - 0.01f || Mathf.Abs(p.x - lift.Shaft.xMax) < half - 0.01f)
                        && p.y > lift.Shaft.yMin + 0.2f && p.y < lift.Shaft.yMax - 0.2f;
                    bool onZ = (Mathf.Abs(p.y - lift.Shaft.yMin) < half - 0.01f || Mathf.Abs(p.y - lift.Shaft.yMax) < half - 0.01f)
                        && p.x > lift.Shaft.xMin + 0.2f && p.x < lift.Shaft.xMax - 0.2f;
                    Assert.IsFalse((onX || onZ) && middle.y < floorY + lift.Interior.Storey - 0.5f, where + " is in the shaft's own wall");
                }
            }
            Assert.Greater(tried, 20);
        }

        // ---- the rules ----

        [Test]
        public void ACalledCabinComesOpensWaitsAndShuts()
        {
            LiftPlan lift = ALift(powered: true);
            Assert.AreEqual(0, _lifts.FloorOf(lift), "a live lift waits at the street");
            float now = 10.0f;
            Assert.IsTrue(_lifts.Do(lift, 3, LiftAsk.Call, now));
            Assert.AreEqual(LiftPhase.Moving, _lifts.PhaseOf(lift));
            Assert.AreEqual(0.0f, _lifts.DoorOpen(lift, 3, now), "the landing's doors open before the cabin is there");

            float ride = Lifts.RideSeconds(3);
            Run(ref now, ride * 0.5f - 0.1f);
            Assert.AreEqual(0, _lifts.FloorOf(lift), "the cabin left before half its ride");
            Assert.IsEmpty(_carried);
            Run(ref now, 0.2f);
            Assert.AreEqual(3, _lifts.FloorOf(lift));
            CollectionAssert.AreEqual(new[] { (lift.Site.Id, 0, 3) }, _carried, "whoever is in it is carried once, as it changes storey");
            Assert.AreEqual(0.0f, _lifts.DoorOpen(lift, 3, now), "the doors open before the ride is over");

            Run(ref now, ride * 0.5f);
            Assert.AreEqual(LiftPhase.Opening, _lifts.PhaseOf(lift));
            Run(ref now, Lifts.DoorSeconds + 0.1f);
            Assert.AreEqual(LiftPhase.Open, _lifts.PhaseOf(lift));
            Assert.AreEqual(1.0f, _lifts.DoorOpen(lift, 3, now));
            Assert.AreEqual(0.0f, _lifts.DoorOpen(lift, 2, now), "another landing's doors opened");

            Run(ref now, Lifts.OpenSeconds);
            Assert.AreEqual(LiftPhase.Closing, _lifts.PhaseOf(lift));
            Run(ref now, Lifts.DoorSeconds + 0.1f);
            Assert.AreEqual(LiftPhase.Shut, _lifts.PhaseOf(lift));
            Assert.AreEqual(0.0f, _lifts.DoorOpen(lift, 3, now));
            Assert.AreEqual(3, _lifts.FloorOf(lift), "it stays where it was last sent");
            Assert.AreEqual(1, _carried.Count);

            // Called where it stands: it only opens.
            Assert.IsTrue(_lifts.Do(lift, 3, LiftAsk.Call, now));
            Assert.AreEqual(LiftPhase.Opening, _lifts.PhaseOf(lift));
        }

        [Test]
        public void TheStoreyPickedInTheCabinIsWhereItGoesThenWhoeverWaits()
        {
            LiftPlan lift = ALift(powered: true);
            float now = 0.0f;
            _lifts.Do(lift, 0, LiftAsk.Call, now);
            Run(ref now, Lifts.DoorSeconds + 0.2f);
            Assert.AreEqual(LiftPhase.Open, _lifts.PhaseOf(lift));
            Assert.IsFalse(_lifts.Do(lift, 0, LiftAsk.Send, now), "sent to where it stands");

            Assert.IsTrue(_lifts.Do(lift, 4, LiftAsk.Send, now));
            Assert.AreEqual(LiftPhase.Closing, _lifts.PhaseOf(lift), "the doors do not shut before it goes");
            Assert.IsFalse(_lifts.Do(lift, 4, LiftAsk.Send, now), "the same press heard twice (its echo from the server) did something");
            // Somebody on the second storey calls while it is busy.
            Assert.IsTrue(_lifts.Do(lift, 2, LiftAsk.Call, now));

            Run(ref now, Lifts.DoorSeconds + Lifts.RideSeconds(4) + 0.2f);
            Assert.AreEqual(4, _lifts.FloorOf(lift));
            Assert.AreEqual(LiftPhase.Opening, _lifts.PhaseOf(lift));
            Run(ref now, Lifts.DoorSeconds + Lifts.OpenSeconds + Lifts.DoorSeconds + Lifts.RideSeconds(2) + 0.3f);
            Assert.AreEqual(2, _lifts.FloorOf(lift), "it did not go on to who was waiting");
            CollectionAssert.AreEqual(new[] { (lift.Site.Id, 0, 4), (lift.Site.Id, 4, 2) }, _carried);
            Run(ref now, 30.0f);
            Assert.AreEqual(LiftPhase.Shut, _lifts.PhaseOf(lift));
            Assert.AreEqual(2, _lifts.FloorOf(lift));
        }

        [Test]
        public void ADeadLiftDoesNotComeItsDoorsAreForcedAndPowerBringsItBack()
        {
            LiftPlan lift = ALift(powered: false);
            Assert.AreEqual(lift.Floors - 1, _lifts.FloorOf(lift), "a dead lift is stuck at the top");
            float now = 5.0f;
            Assert.IsFalse(_lifts.Do(lift, 0, LiftAsk.Call, now), "a lift with no power came");
            Assert.IsFalse(_lifts.Do(lift, 2, LiftAsk.Send, now));
            Assert.IsFalse(_lifts.IsPried(lift.Site.Id, 0));

            Assert.IsTrue(_lifts.Do(lift, 0, LiftAsk.Pry, now));
            Assert.IsFalse(_lifts.Do(lift, 0, LiftAsk.Pry, now), "forced twice");
            Assert.IsTrue(_lifts.IsPried(lift.Site.Id, 0));
            Assert.Less(_lifts.DoorOpen(lift, 0, now + 0.1f), 0.5f, "the doors fly apart");
            Assert.AreEqual(1.0f, _lifts.DoorOpen(lift, 0, now + Lifts.PrySeconds + 0.1f));
            Assert.AreEqual(0.0f, _lifts.DoorOpen(lift, 1, now + 5.0f), "the storey above's doors came apart too");
            CollectionAssert.AreEquivalent(new[] { (lift.Site.Id, 0) }, _lifts.AllPried());

            // With the power back it runs, and its doors hold.
            PowerGrid.Restore(lift.Site.Id);
            Assert.IsFalse(_lifts.Do(lift, 2, LiftAsk.Pry, now), "a live lift's doors were forced");
            Assert.IsTrue(_lifts.Do(lift, 1, LiftAsk.Call, now));
            Run(ref now, Lifts.RideSeconds(lift.Floors - 2) + 0.2f);
            Assert.AreEqual(1, _lifts.FloorOf(lift));
            CollectionAssert.Contains(_lifts.AllMoved(), (lift.Site.Id, 1));

            // What a joining player is told puts theirs the same.
            var theirs = new Lifts();
            foreach ((int building, int floor) in _lifts.AllMoved()) theirs.Place(LiftPlan.For(World.Building(building)), floor);
            foreach ((int building, int floor) in _lifts.AllPried()) theirs.PlacePried(LiftPlan.For(World.Building(building)), floor);
            Assert.AreEqual(1, theirs.FloorOf(lift));
            Assert.AreEqual(1.0f, theirs.DoorOpen(lift, 0, 0.0f), "a door forced before they came stands shut for them");
        }

        // ---- the shaft's ladder ----

        [Test]
        public void ADeadShaftHasALadderToUnderItsCabinWithALandingAtEveryForcedDoor()
        {
            LiftPlan lift = ALift(powered: false, leastFloors: 6);
            Assert.IsTrue(lift.TryLadder(out Ladder ladder), "no ladder up a dead lift's shaft");
            Assert.AreEqual(lift.FloorY(0), ladder.Foot.y, 0.001f, "the ladder does not stand in the pit at the street");
            Assert.That(ladder.Top.y, Is.EqualTo(lift.FloorY(lift.Floors - 1) - LiftPlan.CabinSlab).Within(0.01f), "the ladder does not end under the cabin");
            Assert.IsFalse(ladder.TopOpen, "the cabin over it is no way out");
            Assert.AreEqual(1.0f, ladder.Normal.magnitude, 0.001f);
            Assert.AreEqual(0.0f, ladder.Normal.y, 0.001f);

            // The climber hangs in the shaft, off the cabin's side of it and clear of the door wall.
            lift.Site.WorldToLocal(ladder.Foot.x + ladder.Normal.x * PlayerLadder.Standoff, ladder.Foot.z + ladder.Normal.z * PlayerLadder.Standoff, out double hx, out double hz);
            var hang = new Vector2((float)hx, (float)hz);
            Assert.IsTrue(lift.Inside.Contains(hang), "a climber hangs outside the shaft");
            Assert.Greater(Mathf.Abs((lift.DoorSide < 2 ? hang.x : hang.y) - lift.DoorLine), FloorPlan.WallThickness * 0.5f + 0.3f, "a climber hangs in the door wall");

            // No landing while every door is shut; the one whose doors are forced, from a hang's height under it.
            float third = lift.FloorY(3);
            Assert.IsFalse(PlayerLadder.LandingAt(ladder, third - 1.0f, out _), "stepped off through shut doors");
            Lifts.Shared.Do(lift, 3, LiftAsk.Pry, 0.0f);
            Assert.IsTrue(lift.TryLadder(out ladder));
            Assert.IsTrue(PlayerLadder.LandingAt(ladder, third - 1.0f, out LedgeProbe.Ledge ledge), "no way off at a forced doorway");
            Assert.AreEqual(third, ledge.Height, 0.001f);
            Assert.AreEqual(third, ledge.Stand.y, 0.001f);
            lift.Site.WorldToLocal(ledge.Stand.x, ledge.Stand.z, out double sx, out double sz);
            var stand = new Vector2((float)sx, (float)sz);
            Assert.IsFalse(lift.Inside.Contains(stand), "the landing is stood on inside the shaft");
            FloorPlan rooms = lift.Interior.Floor(3);
            int room = rooms.RoomAt(stand);
            Assert.GreaterOrEqual(room, 0, "the landing is stood on over nothing");
            Assert.AreNotEqual(RoomType.LiftShaft, rooms.Rooms[room].Type);
            float along = lift.DoorSide < 2 ? stand.y : stand.x;
            Assert.IsTrue(along > lift.DoorFrom + 0.3f && along < lift.DoorTo - 0.3f, "the way onto the landing is through the wall, not the doorway");
            Assert.IsFalse(PlayerLadder.LandingAt(ladder, third - PlayerLadder.LandingOver - 0.5f, out _), "a landing out of reach overhead");
            Assert.IsFalse(PlayerLadder.LandingAt(ladder, third + 1.0f, out _), "a landing under the feet");
            Assert.IsFalse(PlayerLadder.LandingAt(ladder, lift.FloorY(2) - 1.0f, out _), "the storey below's doors are shut");

            // A live lift standing at the street has no ladder under it.
            LiftPlan live = ALift(powered: true);
            Assert.IsFalse(live.TryLadder(out _), "a ladder under a cabin that stands in the pit");
        }

        // ---- over the wire ----

        /// <summary>Each machine does its own player's call first: one player's cabin ended at one storey and the other's at another, for good.</summary>
        [Test]
        public void TwoCallsInTheSameMomentEndTheSameOnEveryMachine()
        {
            LiftPlan lift = ALift(powered: true);
            var server = new Lifts();
            var one = new Lifts();
            var other = new Lifts();
            one.Do(lift, 3, LiftAsk.Call, 0.0f);
            other.Do(lift, 4, LiftAsk.Call, 0.0f);
            foreach (int called in new[] { 3, 4 })   // as they reach the server, whose word goes to both
            {
                server.Do(lift, called, LiftAsk.Call, 0.1f);
                (int target, int waiting) = server.ErrandOf(lift);
                one.Hear(lift, called, LiftAsk.Call, target, waiting, 0.2f);
                other.Hear(lift, called, LiftAsk.Call, target, waiting, 0.2f);
            }
            Assert.AreEqual((3, 4), server.ErrandOf(lift), "setup: the first call to reach the server is not the one done first");
            Assert.AreEqual((3, 4), one.ErrandOf(lift));
            Assert.AreEqual((3, 4), other.ErrandOf(lift), "a lift sent elsewhere by its own player's call did not go where the server's went");
            for (float now = 0.2f; now < 60.0f; now += 0.1f)
            {
                server.Tick(now);
                one.Tick(now);
                other.Tick(now);
            }
            Assert.AreEqual(4, server.FloorOf(lift));
            Assert.AreEqual(4, one.FloorOf(lift));
            Assert.AreEqual(4, other.FloorOf(lift));
            Assert.AreEqual(LiftPhase.Shut, other.PhaseOf(lift));
        }

        /// <summary>The server's word is a moment old when it is heard: a copy that has gone on to the next storey since is not called back, one still behind goes on.</summary>
        [Test]
        public void ACopyAMomentAheadOfTheServersWordIsLeftAloneAndOneBehindCatchesUp()
        {
            LiftPlan lift = ALift(powered: true);
            var early = new Lifts();
            var late = new Lifts();
            foreach (Lifts lifts in new[] { early, late })
            {
                lifts.Do(lift, 3, LiftAsk.Call, 0.0f);
                lifts.Do(lift, 4, LiftAsk.Call, 0.0f);
            }
            float leaves = Lifts.RideSeconds(3) + Lifts.DoorSeconds + Lifts.OpenSeconds + Lifts.DoorSeconds;
            early.Tick(leaves + 0.2f);
            late.Tick(leaves - 0.2f);
            Assert.AreEqual((4, -1), early.ErrandOf(lift), "setup: not gone on yet");
            Assert.AreEqual((3, 4), late.ErrandOf(lift), "setup: gone on already");

            early.Hear(lift, 4, LiftAsk.Call, 3, 4, leaves + 0.2f);
            Assert.AreEqual((4, -1), early.ErrandOf(lift), "a cabin on its way was called back to where the server's had been");
            late.Hear(lift, 4, LiftAsk.Call, 4, -1, leaves - 0.2f);
            Assert.AreEqual((4, -1), late.ErrandOf(lift));
            late.Tick(60.0f);
            Assert.AreEqual(4, late.FloorOf(lift));
        }

        [Test]
        public void TheServerRefusesALiftThatCannotExist()
        {
            CityWorld was = CurrentWorld.Instance;
            CurrentWorld.Instance = World;
            try
            {
                LiftPlan lift = ALift(powered: true);
                Assert.IsTrue(LiftsNetwork.Acceptable(new LiftMessage { Building = lift.Site.Id, Floor = lift.Floors - 1, Ask = (byte)LiftAsk.Call }, out LiftPlan found));
                Assert.AreSame(lift, found);
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = lift.Site.Id, Floor = lift.Floors, Ask = (byte)LiftAsk.Call }, out _), "a storey over the roof");
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = lift.Site.Id, Floor = -1 }, out _));
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = lift.Site.Id, Floor = 0, Ask = 9 }, out _), "something no lift is asked");
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = -1 }, out _));
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = World.BuildingCount }, out _));
                int none = -1;
                for (int id = 0; id < World.BuildingCount && none < 0; id++)
                {
                    if (World.Building(id).Exists && LiftPlan.For(World.Building(id)) == null) none = id;
                }
                Assert.IsFalse(LiftsNetwork.Acceptable(new LiftMessage { Building = none, Floor = 0 }, out _), "a building with no lift");
            }
            finally
            {
                CurrentWorld.Instance = was;
            }
        }
    }
}
