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
    /// Office buildings laid out by a floor plan (docs/BUILDING_TYPES.md, step 4): an office block's rooms off a corridor, an office
    /// tower's open floors of desks with the directors' rooms at the top, each storey's washroom and break room, and every room furnished
    /// as what it is. Nobody lives in one.
    /// </summary>
    public sealed class OfficeLayoutTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private static IEnumerable<BuildingSite> Offices(BuildingType type, int stride = 1)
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

        private static bool IsWorkRoom(RoomType type) => type == RoomType.Office || type == RoomType.OpenOffice;

        [Test]
        public void OfficeBlocksAndTowersBigEnoughHaveAPlanWithNothingWrongWithIt()
        {
            foreach (BuildingType type in new[] { BuildingType.OfficeBlock, BuildingType.OfficeTower })
            {
                int all = 0, planned = 0;
                foreach (BuildingSite site in Offices(type))
                {
                    all++;
                    InteriorPlan plan = InteriorPlan.For(site);
                    if (plan == null)
                    {
                        continue;
                    }
                    planned++;
                    Assert.AreEqual(type == BuildingType.OfficeTower ? FloorProgramme.OpenOffices : FloorProgramme.Offices, plan.Programme, $"building {site.Id}");
                    Assert.AreEqual(EntranceKind.Plain, plan.Entrance, $"building {site.Id}: mailboxes in an office's entrance");
                    foreach (string problem in FloorPlanFaults.Of(site, plan))
                    {
                        Assert.Fail($"building {site.Id} ({type}, {site.Params.Width:0.#} x {site.Params.Depth:0.#} m): {problem}");
                    }
                    foreach (FloorPlan floor in new[] { plan.Ground, plan.Typical, plan.Top })
                    {
                        Assert.IsEmpty(floor.Flats, $"building {site.Id}: a flat in an office building");
                        Assert.IsEmpty(floor.Balconies, $"building {site.Id}: a balcony on an office building");
                    }
                }
                Assert.Greater(all, 50, $"hardly a {type} in the city");
                Assert.Greater(planned, all * 0.7f, $"{type}: few of them have a plan");
            }
        }

        [Test]
        public void ABlocksOfficesAreRoomsOffACorridorAndATowersFloorsAreOpen()
        {
            int blocks = 0, towers = 0, washrooms = 0, breakRooms = 0, floors = 0, openToAisle = 0, openRooms = 0;
            foreach (BuildingSite site in Offices(BuildingType.OfficeBlock))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                blocks++;
                floors++;
                Assert.IsTrue(plan.Typical.Rooms.Exists(room => room.Type == RoomType.Office), $"building {site.Id}: an office block with no office on its floors");
                Assert.IsFalse(plan.Typical.Rooms.Exists(room => room.Type == RoomType.OpenOffice), $"building {site.Id}: an open floor in an office block");
                if (plan.Typical.Rooms.Exists(room => room.Type == RoomType.Washroom)) washrooms++;
                if (plan.Typical.Rooms.Exists(room => room.Type == RoomType.BreakRoom)) breakRooms++;
            }
            foreach (BuildingSite site in Offices(BuildingType.OfficeTower))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                towers++;
                floors++;
                FloorPlan typical = plan.Typical;
                Assert.IsTrue(typical.Rooms.Exists(room => IsWorkRoom(room.Type)), $"building {site.Id}: a tower floor with nowhere to work");
                if (typical.Rooms.Exists(room => room.Type == RoomType.Washroom)) washrooms++;
                if (typical.Rooms.Exists(room => room.Type == RoomType.BreakRoom)) breakRooms++;
                // An open floor has no wall between it and its aisle (where the aisle runs past it).
                for (int i = 0; i < typical.Rooms.Count; i++)
                {
                    if (typical.Rooms[i].Type != RoomType.OpenOffice)
                    {
                        continue;
                    }
                    openRooms++;
                    Rect area = typical.Rooms[i].Area;
                    bool open = typical.Open.Exists(span => span.AlongX
                        ? (Mathf.Abs(span.At - area.yMin) < 0.01f || Mathf.Abs(span.At - area.yMax) < 0.01f) && span.From >= area.xMin - 0.01f && span.To <= area.xMax + 0.01f
                        : (Mathf.Abs(span.At - area.xMin) < 0.01f || Mathf.Abs(span.At - area.xMax) < 0.01f) && span.From >= area.yMin - 0.01f && span.To <= area.yMax + 0.01f);
                    if (open) openToAisle++;
                }
                // The top floor is the directors': rooms with doors.
                if (plan.FloorCount >= 3)
                {
                    Assert.IsFalse(plan.Top.Rooms.Exists(room => room.Type == RoomType.OpenOffice), $"building {site.Id}: the top floor of a tower is open desks");
                }
            }
            Assert.Greater(blocks, 30);
            Assert.Greater(towers, 30);
            // (Four in five and more: the lots along the monorail are cut back to its strip, and an office that shallow has no room for one.)
            Assert.Greater(washrooms, floors * 0.8f, "office floors with no washroom");
            Assert.Greater(breakRooms, floors * 0.6f, "office floors with no break room");
            Assert.Greater(openRooms, towers / 2, "hardly a tower has an open floor");
            Assert.Greater(openToAisle, openRooms * 0.9f, "open floors walled off their aisles");
        }

        [Test]
        public void AnOfficeFloorsRoomsAreFurnishedAsWhatTheyAre()
        {
            int offices = 0, withDesk = 0, open = 0, withRows = 0, meetings = 0, withTable = 0, washrooms = 0, withToilet = 0, breaks = 0, withSink = 0,
                halls = 0, withReception = 0;
            foreach (BuildingType type in new[] { BuildingType.OfficeBlock, BuildingType.OfficeTower })
            {
                foreach (BuildingSite site in Offices(type, 4))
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
                            int desks = found.FindAll(piece => piece.What.Kind == Kind.Desk).Count;
                            string where = $"building {site.Id} floor {floor} room {index} ({room})";
                            foreach (PlacedFurniture piece in found)
                            {
                                Assert.IsFalse(piece.What.IsBed, where + ": a bed in an office building");
                                Assert.IsTrue(shell.Holds(piece.Middle, piece.Reach, 0.03f), where + $": a {piece.What.Kind} off the room's floor");
                            }
                            switch (room)
                            {
                                case RoomType.Office: offices++; if (desks > 0) withDesk++; break;
                                case RoomType.OpenOffice: open++; if (desks >= 3) withRows++; break;
                                case RoomType.MeetingRoom: meetings++; if (found.Exists(piece => piece.What.Kind == Kind.DiningTable)) withTable++; break;
                                case RoomType.Washroom: washrooms++; if (found.Exists(piece => piece.What.Kind == Kind.Toilet)) withToilet++; break;
                                case RoomType.BreakRoom: breaks++; if (found.Exists(piece => piece.What.Kind == Kind.Sink)) withSink++; break;
                                case RoomType.EntranceHall: halls++; if (desks > 0) withReception++; break;
                            }
                        }
                    }
                }
            }
            Assert.Greater(offices, 300);
            Assert.Greater(withDesk, offices * 0.93f, "offices with no desk");
            Assert.Greater(open, 20);
            Assert.Greater(withRows, open * 0.85f, "open floors with no rows of desks");
            Assert.Greater(withTable, meetings * 0.9f, "meeting rooms with no table");
            Assert.Greater(withToilet, washrooms * 0.9f, "washrooms with no toilet");
            Assert.Greater(withSink, breaks * 0.9f, "break rooms with no sink");
            Assert.Greater(halls, 10);
            Assert.Greater(withReception, halls * 0.5f, "office entrances with no reception desk");
        }

        [Test]
        public void NobodyLivesInAnOffice()
        {
            string folder = Path.Combine(Path.GetTempPath(), "CityXTests", Path.GetRandomFileName());
            try
            {
                var book = new HomeBook(() => new HomeFile(folder), new TakenFurniture());
                int tried = 0;
                foreach (BuildingSite site in Offices(BuildingType.OfficeBlock, 25))
                {
                    InteriorPlan plan = InteriorPlan.For(site);
                    if (plan == null)
                    {
                        continue;
                    }
                    var homes = new List<HomeRoom>();
                    HomeRoom.OnStorey(site, Mathf.Min(1, plan.FloorCount - 1), homes);
                    foreach (HomeRoom home in homes)
                    {
                        tried++;
                        Assert.IsFalse(home.Claimable, $"{home.Key}: a {home.Rooms[0].Type} of an office building can be claimed");
                        Assert.AreEqual(1, home.Rooms.Count);
                        var bed = new PlacedFurniture(HomeFurniture.Find("furniture_bed"), home.Rooms[0].Inside.center, 0.0f);
                        Assert.AreEqual("Nobody can live here.", book.WhyNotPlace(World, home, bed, "me"));
                    }
                }
                Assert.Greater(tried, 30);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }
        }
    }
}
