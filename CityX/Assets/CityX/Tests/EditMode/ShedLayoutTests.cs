using System.Collections.Generic;
using System.IO;
using CityX.Character;
using CityX.Core;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.Tests
{
    /// <summary>
    /// Warehouses and workshops laid out by a floor plan (docs/BUILDING_TYPES.md, step 6): a hall either side of an aisle and open to it,
    /// a washroom walled off it, on the ground floor an office and a locker room or a tool store; racks in a warehouse's hall, machines
    /// and benches on a workshop's floor. No lift, and nobody lives in one.
    /// </summary>
    public sealed class ShedLayoutTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private static readonly BuildingType[] Sheds = { BuildingType.Warehouse, BuildingType.Workshop };

        private static IEnumerable<BuildingSite> Of(BuildingType type, int stride = 1)
        {
            int seen = 0;
            for (int id = 0; id < World.BuildingCount; id++)
            {
                BuildingSite site = World.Building(id);
                if (site.Exists && !site.Shell && site.Sides < 3 && !site.Params.IsSpecial && BuildingTypes.For(site) == type && seen++ % stride == 0)
                {
                    yield return site;
                }
            }
        }

        private static RoomType HallOf(BuildingType type) => type == BuildingType.Warehouse ? RoomType.WarehouseHall : RoomType.WorkshopFloor;

        [Test]
        public void WarehousesAndWorkshopsBigEnoughHaveAPlanWithNothingWrongWithIt()
        {
            foreach (BuildingType type in Sheds)
            {
                int all = 0, planned = 0;
                foreach (BuildingSite site in Of(type))
                {
                    all++;
                    InteriorPlan plan = InteriorPlan.For(site);
                    if (plan == null)
                    {
                        continue;
                    }
                    planned++;
                    Assert.AreEqual(type == BuildingType.Warehouse ? FloorProgramme.Warehouse : FloorProgramme.Workshop, plan.Programme, $"building {site.Id}");
                    Assert.AreEqual(EntranceKind.Plain, plan.Entrance, $"building {site.Id}: mailboxes in a shed's entrance");
                    Assert.IsFalse(plan.HasLift, $"building {site.Id}: a lift in a {type}");
                    foreach (string problem in FloorPlanFaults.Of(site, plan))
                    {
                        Assert.Fail($"building {site.Id} ({type}, {site.Params.Width:0.#} x {site.Params.Depth:0.#} m): {problem}");
                    }
                    foreach (FloorPlan floor in new[] { plan.Ground, plan.Typical, plan.Top })
                    {
                        Assert.IsEmpty(floor.Flats, $"building {site.Id}: a flat in a {type}");
                        Assert.IsEmpty(floor.Balconies, $"building {site.Id}: a balcony on a {type}");
                    }
                }
                Assert.Greater(all, 10, $"hardly a {type} in the city");
                Assert.Greater(planned, all * 0.8f, $"{type}: few of them have a plan");
            }
        }

        [Test]
        public void AShedsFloorIsAHallOpenToItsAisleWithItsSmallRoomsWalledOffIt()
        {
            foreach (BuildingType type in Sheds)
            {
                RoomType hall = HallOf(type), other = HallOf(type == BuildingType.Warehouse ? BuildingType.Workshop : BuildingType.Warehouse);
                int sheds = 0, halls = 0, openToAisle = 0, washrooms = 0, offices = 0, sideRooms = 0, officesUpstairs = 0;
                foreach (BuildingSite site in Of(type))
                {
                    InteriorPlan plan = InteriorPlan.For(site);
                    if (plan == null)
                    {
                        continue;
                    }
                    sheds++;
                    FloorPlan typical = plan.Typical, ground = plan.Ground;
                    Assert.IsTrue(typical.Rooms.Exists(room => room.Type == hall), $"building {site.Id}: a {type} with no hall on its floors");
                    Assert.IsFalse(typical.Rooms.Exists(room => room.Type == other), $"building {site.Id}: a {other} in a {type}");
                    if (typical.Rooms.Exists(room => room.Type == RoomType.Washroom)) washrooms++;
                    if (ground.Rooms.Exists(room => room.Type == RoomType.Office)) offices++;
                    if (typical.Rooms.Exists(room => room.Type == RoomType.Office)) officesUpstairs++;
                    if (ground.Rooms.Exists(room => room.Type == (type == BuildingType.Warehouse ? RoomType.LockerRoom : RoomType.Storage))) sideRooms++;
                    // A hall has no wall between it and its aisle (where the aisle runs past it).
                    for (int i = 0; i < typical.Rooms.Count; i++)
                    {
                        if (typical.Rooms[i].Type != hall)
                        {
                            continue;
                        }
                        halls++;
                        Rect area = typical.Rooms[i].Area;
                        bool open = typical.Open.Exists(span => span.AlongX
                            ? (Mathf.Abs(span.At - area.yMin) < 0.01f || Mathf.Abs(span.At - area.yMax) < 0.01f) && span.From >= area.xMin - 0.01f && span.To <= area.xMax + 0.01f
                            : (Mathf.Abs(span.At - area.xMin) < 0.01f || Mathf.Abs(span.At - area.xMax) < 0.01f) && span.From >= area.yMin - 0.01f && span.To <= area.yMax + 0.01f);
                        if (open) openToAisle++;
                    }
                }
                Assert.Greater(sheds, 8, $"hardly a {type} with a plan");
                Assert.Greater(openToAisle, halls * 0.9f, $"{type}: halls walled off their aisles");
                Assert.Greater(washrooms, sheds * 0.7f, $"{type}: floors with no washroom");
                Assert.Greater(offices, sheds * 0.6f, $"{type}: ground floors with no office");
                Assert.Greater(sideRooms, sheds * 0.5f, $"{type}: ground floors with no locker room, or no tool store");
                Assert.AreEqual(0, officesUpstairs, $"{type}: an office on the floors above (the office is at the door)");
            }
        }

        [Test]
        public void AShedsRoomsAreFurnishedAsWhatTheyAre()
        {
            int warehouseHalls = 0, withRacks = 0, workshopFloors = 0, withMachines = 0, withBenches = 0, lockerRooms = 0, withLockers = 0,
                washrooms = 0, withToilet = 0, docks = 0, withSomething = 0;
            foreach (BuildingType type in Sheds)
            {
                foreach (BuildingSite site in Of(type))
                {
                    InteriorPlan plan = InteriorPlan.For(site);
                    if (plan == null)
                    {
                        continue;
                    }
                    foreach (int floor in new SortedSet<int> { 0, Mathf.Min(1, plan.FloorCount - 1), plan.FloorCount - 1 })
                    {
                        FloorPlan layout = plan.Floor(floor);
                        for (int index = 0; index < layout.Rooms.Count; index++)
                        {
                            RoomType room = layout.Rooms[index].Type;
                            if (!HomeRoom.Furnished(room))
                            {
                                continue;
                            }
                            RoomShell shell = RoomShell.Of(site, plan, floor, index);
                            List<PlacedFurniture> found = RoomFurnishing.In(shell, plan);
                            string where = $"building {site.Id} floor {floor} room {index} ({room})";
                            foreach (PlacedFurniture piece in found)
                            {
                                Assert.IsFalse(piece.What.IsBed, where + ": a bed in a shed");
                                Assert.IsTrue(shell.Holds(piece.Middle, piece.Reach, 0.03f), where + $": a {piece.What.Kind} off the room's floor");
                            }
                            int Count(Kind kind) => found.FindAll(piece => piece.What.Kind == kind).Count;
                            switch (room)
                            {
                                case RoomType.WarehouseHall: warehouseHalls++; if (Count(Kind.PalletRack) >= 2) withRacks++; break;
                                case RoomType.WorkshopFloor:
                                    workshopFloors++;
                                    if (Count(Kind.Lathe) > 0) withMachines++;
                                    if (Count(Kind.Workbench) > 0) withBenches++;
                                    break;
                                case RoomType.LockerRoom: lockerRooms++; if (Count(Kind.Locker) >= 2) withLockers++; break;
                                case RoomType.Washroom: washrooms++; if (Count(Kind.Toilet) > 0) withToilet++; break;
                                case RoomType.EntranceHall: docks++; if (found.Count > 0) withSomething++; break;
                            }
                        }
                    }
                }
            }
            Assert.Greater(warehouseHalls, 20);
            Assert.Greater(withRacks, warehouseHalls * 0.85f, "warehouse halls with no rows of racks");
            Assert.Greater(workshopFloors, 20);
            Assert.Greater(withMachines, workshopFloors * 0.8f, "workshop floors with no machine");
            Assert.Greater(withBenches, workshopFloors * 0.8f, "workshop floors with no bench");
            Assert.Greater(lockerRooms, 4);
            Assert.Greater(withLockers, lockerRooms * 0.9f, "locker rooms with no lockers");
            Assert.Greater(withToilet, washrooms * 0.9f, "washrooms with no toilet");
            Assert.Greater(withSomething, docks * 0.7f, "sheds with nothing set down inside their street door");
        }

        [Test]
        public void EveryThingAShedHoldsCanBeCarriedOffAndPutDown()
        {
            foreach (Kind kind in new[] { Kind.PalletRack, Kind.Pallet, Kind.Lathe, Kind.OilDrum })
            {
                HomeFurniture piece = HomeFurniture.Find(HomeFurniture.IdOf(kind));
                Assert.IsNotNull(piece, $"a {kind} is nothing a room can have");
                Assert.IsTrue(CityX.Items.FurnitureItems.Is(piece.ItemId), $"a {kind} has no item to be carried as");
            }
        }

        [Test]
        public void NobodyLivesInAShed()
        {
            string folder = Path.Combine(Path.GetTempPath(), "CityXTests", Path.GetRandomFileName());
            try
            {
                var book = new HomeBook(() => new HomeFile(folder), new TakenFurniture());
                int tried = 0;
                foreach (BuildingType type in Sheds)
                {
                    foreach (BuildingSite site in Of(type, 4))
                    {
                        InteriorPlan plan = InteriorPlan.For(site);
                        if (plan == null)
                        {
                            continue;
                        }
                        var homes = new List<HomeRoom>();
                        HomeRoom.OnStorey(site, 0, homes);
                        foreach (HomeRoom home in homes)
                        {
                            tried++;
                            Assert.IsFalse(home.Claimable, $"{home.Key}: a {home.Rooms[0].Type} of a {type} can be claimed");
                            var bed = new PlacedFurniture(HomeFurniture.Find("furniture_bed"), home.Rooms[0].Inside.center, 0.0f);
                            Assert.AreEqual("Nobody can live here.", book.WhyNotPlace(World, home, bed, "me"));
                        }
                    }
                }
                Assert.Greater(tried, 10);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }
        }
    }
}
