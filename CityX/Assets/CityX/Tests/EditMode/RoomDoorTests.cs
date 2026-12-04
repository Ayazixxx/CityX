using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The doors between rooms (docs/BUILDING_TYPES.md, step 3): one in every doorway but the stairwell's and the lift's, swinging into
    /// the more private room clear of what stands there, left shut or open by the building's seed, moved by whoever opens it.
    /// </summary>
    public sealed class RoomDoorTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        [SetUp]
        public void SetUp()
        {
            RoomDoorState.Shared.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            RoomDoorState.Shared.Clear();
        }

        private static IEnumerable<BuildingSite> Planned(int stride)
        {
            int seen = 0;
            for (int id = 0; id < World.BuildingCount; id++)
            {
                BuildingSite site = World.Building(id);
                if (site.Exists && InteriorPlan.For(site) != null && seen++ % stride == 0)
                {
                    yield return site;
                }
            }
        }

        private static int[] Storeys(InteriorPlan plan) =>
            new List<int>(new SortedSet<int> { 0, Mathf.Min(1, plan.FloorCount - 1), plan.FloorCount - 1 }).ToArray();

        [Test]
        public void EveryDoorwayBetweenTwoRoomsHasADoorThatSwingsIntoTheMorePrivateOne()
        {
            int doors = 0, front = 0, frontShut = 0, inner = 0, innerShut = 0;
            foreach (BuildingSite site in Planned(9))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                foreach (int floor in Storeys(plan))
                {
                    FloorPlan rooms = plan.Floor(floor);
                    List<RoomDoor> found = RoomDoors.Of(site, floor);
                    Assert.AreSame(found, RoomDoors.Of(site, floor), "worked out twice");
                    var byDoorway = new Dictionary<int, RoomDoor>();
                    foreach (RoomDoor door in found) byDoorway.Add(door.Index, door);
                    for (int i = 0; i < rooms.Doors.Count; i++)
                    {
                        FloorWalls.Sides(rooms, rooms.Doors[i], out int a, out int b);
                        RoomType one = rooms.Rooms[a].Type, other = rooms.Rooms[b].Type;
                        bool none = i == rooms.LiftDoor || one == RoomType.Stairwell || other == RoomType.Stairwell || one == RoomType.LiftShaft || other == RoomType.LiftShaft;
                        string where = $"building {site.Id} floor {floor} doorway {i} ({one} / {other})";
                        Assert.AreEqual(!none, byDoorway.ContainsKey(i), where);
                        if (none)
                        {
                            continue;
                        }
                        RoomDoor door = byDoorway[i];
                        doors++;
                        Assert.IsTrue(door.Into == a && door.From == b || door.Into == b && door.From == a, where + ": it opens into neither of its rooms");
                        RoomType into = rooms.Rooms[door.Into].Type, from = rooms.Rooms[door.From].Type;
                        bool intoShared = into == RoomType.Corridor || into == RoomType.EntranceHall, fromShared = from == RoomType.Corridor || from == RoomType.EntranceHall;
                        Assert.IsFalse(intoShared && !fromShared, where + ": a door that swings out into the corridor");
                        if (door.Front)
                        {
                            front++;
                            if (door.ShutAtFirst) frontShut++;
                            Assert.GreaterOrEqual(rooms.Rooms[door.Into].Flat, 0, where + ": a front door that opens into no flat");
                        }
                        else
                        {
                            inner++;
                            if (door.ShutAtFirst) innerShut++;
                        }

                        // Shut it fills its doorway, in the wall's line; open it stands in the room it opens into, at its hinge.
                        Rect shut = door.Leaf(false), open = door.Leaf(true);
                        PlannedSpan span = door.Span;
                        Assert.That(span.AlongX ? shut.width : shut.height, Is.EqualTo(span.Length - 2.0f * RoomDoors.Gap).Within(0.001f), where);
                        Assert.That(span.AlongX ? shut.center.y : shut.center.x, Is.EqualTo(span.At).Within(0.001f), where + ": shut, it is off its wall's line");
                        Vector2 tip = door.Hold(true) + (span.AlongX ? new Vector2(0.0f, door.Swing) : new Vector2(door.Swing, 0.0f)) * (door.Width * 0.4f);
                        Assert.AreEqual(door.Into, rooms.RoomAt(tip), where + ": open, its free edge is not in the room it opens into");
                        float hinge = span.AlongX ? open.center.x : open.center.y;
                        Assert.That(Mathf.Min(Mathf.Abs(hinge - span.From), Mathf.Abs(hinge - span.To)), Is.LessThan(0.06f), where + ": open, it stands in the doorway");
                    }
                }
            }
            Assert.Greater(doors, 3000);
            Assert.That((float)frontShut / front, Is.EqualTo(RoomDoors.FrontShutPercent / 100.0f).Within(0.06f), "front doors left shut");
            Assert.That((float)innerShut / inner, Is.InRange(0.15f, 0.5f), "doors inside the flats left shut");
        }

        [Test]
        public void AnOpenDoorStandsClearOfTheFurniture()
        {
            int tried = 0;
            foreach (BuildingSite site in Planned(11))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                foreach (int floor in Storeys(plan))
                {
                    FloorPlan rooms = plan.Floor(floor);
                    foreach (RoomDoor door in RoomDoors.Of(site, floor))
                    {
                        if (!HomeRoom.Furnished(rooms.Rooms[door.Into].Type))
                        {
                            continue;
                        }
                        tried++;
                        Rect leaf = door.Leaf(true);
                        RoomShell room = RoomShell.Of(site, plan, floor, door.Into);
                        foreach (PlacedFurniture piece in RoomFurnishing.In(room, plan))
                        {
                            if (piece.What.Flat || piece.What.Hung)
                            {
                                continue;
                            }
                            Vector2 middle = piece.Middle, reach = piece.Reach;
                            bool apart = middle.x - reach.x >= leaf.xMax - 0.02f || middle.x + reach.x <= leaf.xMin + 0.02f
                                || middle.y - reach.y >= leaf.yMax - 0.02f || middle.y + reach.y <= leaf.yMin + 0.02f;
                            Assert.IsTrue(apart, $"building {site.Id} floor {floor} doorway {door.Index}: its open leaf stands in a {piece.What.Kind} of the {room.Type}");
                        }
                    }
                }
            }
            Assert.Greater(tried, 2000);
        }

        [Test]
        public void ADoorIsAsItWasLeftUntilSomebodyMovesItAndItsStoreyIsBuiltWithIt()
        {
            BuildingSite site = default;
            foreach (BuildingSite candidate in Planned(1))
            {
                if (RoomDoors.Of(candidate, 1).Exists(d => d.ShutAtFirst) && RoomDoors.Of(candidate, 1).Exists(d => !d.ShutAtFirst))
                {
                    site = candidate;
                    break;
                }
            }
            Assert.IsTrue(site.Exists, "no storey with a door left shut and one left open");
            List<RoomDoor> doors = RoomDoors.Of(site, 1);
            RoomDoor shut = doors.Find(d => d.ShutAtFirst), open = doors.Find(d => !d.ShutAtFirst);
            Assert.IsFalse(RoomDoors.IsOpen(site, 1, shut));
            Assert.IsTrue(RoomDoors.IsOpen(site, 1, open));

            var heard = new List<(int, int, int)>();
            void Hear(int building, int floor, int door) => heard.Add((building, floor, door));
            RoomDoorState.Shared.Changed += Hear;
            try
            {
                RoomDoorState.Shared.Use(site.Id, 1, shut.Index, true);
                RoomDoorState.Shared.Use(site.Id, 1, shut.Index, true);
                Assert.IsTrue(RoomDoors.IsOpen(site, 1, shut), "a shut door moved is still shut");
                CollectionAssert.AreEqual(new[] { (site.Id, 1, shut.Index) }, heard, "told once of one door moved");
                RoomDoorState.Shared.Use(site.Id, 1, open.Index, true);
                Assert.IsFalse(RoomDoors.IsOpen(site, 1, open), "an open door moved is still open");
                CollectionAssert.AreEquivalent(new[] { RoomDoorState.Key(site.Id, 1, shut.Index), RoomDoorState.Key(site.Id, 1, open.Index) }, RoomDoorState.Shared.AllMoved());
            }
            finally
            {
                RoomDoorState.Shared.Changed -= Hear;
            }

            // The storey's mesh has every door in it: a leaf and two handles each; and one left out while it swings.
            var all = new MeshBuffer();
            CityMeshBuilder.BuildStorey(site, 1, all);
            var without = new MeshBuffer();
            CityMeshBuilder.BuildStorey(site, 1, without, null, new List<int> { shut.Index });
            Assert.AreEqual(36 * 3, all.Triangles.Count - without.Triangles.Count, "a door is a leaf and a handle on each face");
            // Open, the leaf is where the door says it stands.
            Rect leaf = shut.Leaf(true);
            var inLeaf = Rect.MinMaxRect(leaf.xMin - 0.001f, leaf.yMin - 0.001f, leaf.xMax + 0.001f, leaf.yMax + 0.001f);
            int corners = 0;
            float floorY = site.BaseHeight + InteriorPlan.For(site).Storey;
            foreach (Vector3 vertex in all.Vertices)
            {
                if (inLeaf.Contains(new Vector2(vertex.x, vertex.z)) && vertex.y > floorY + 2.5f && vertex.y < floorY + FloorPlan.DoorHeight
                    && (Mathf.Abs(vertex.x - leaf.xMin) < 0.002f || Mathf.Abs(vertex.x - leaf.xMax) < 0.002f)
                    && (Mathf.Abs(vertex.z - leaf.yMin) < 0.002f || Mathf.Abs(vertex.z - leaf.yMax) < 0.002f))
                {
                    corners++;
                }
            }
            Assert.GreaterOrEqual(corners, 4, "the opened door's leaf is not built where it stands open");

            RoomDoorState.Shared.Clear();
            Assert.IsFalse(RoomDoors.IsOpen(site, 1, shut), "a new world's doors are not as they were left");
        }

        [Test]
        public void TheServerRefusesADoorThatCannotExist()
        {
            CityWorld was = CurrentWorld.Instance;
            CurrentWorld.Instance = World;
            try
            {
                BuildingSite site = default;
                foreach (BuildingSite candidate in Planned(1))
                {
                    site = candidate;
                    break;
                }
                RoomDoor door = RoomDoors.Of(site, 0)[0];
                Assert.IsTrue(RoomDoorsNetwork.Acceptable(new RoomDoorMessage { Building = site.Id, Floor = 0, Door = door.Index, Moved = true }));
                Assert.IsFalse(RoomDoorsNetwork.Acceptable(new RoomDoorMessage { Building = site.Id, Floor = 0, Door = 4000 }), "a doorway the storey has not got");
                Assert.IsFalse(RoomDoorsNetwork.Acceptable(new RoomDoorMessage { Building = site.Id, Floor = 3000, Door = door.Index }), "a storey over the roof");
                Assert.IsFalse(RoomDoorsNetwork.Acceptable(new RoomDoorMessage { Building = -1, Floor = 0, Door = 0 }));
                Assert.IsFalse(RoomDoorsNetwork.Acceptable(new RoomDoorMessage { Building = World.BuildingCount, Floor = 0, Door = 0 }));
                int lift = InteriorPlan.For(site).Floor(0).LiftDoor;
                if (lift >= 0)
                {
                    Assert.IsFalse(RoomDoorsNetwork.Acceptable(new RoomDoorMessage { Building = site.Id, Floor = 0, Door = lift }), "the lift's doors are not a room's");
                }
            }
            finally
            {
                CurrentWorld.Instance = was;
            }
        }
    }
}
