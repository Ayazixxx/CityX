using System.Collections.Generic;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.Tests
{
    /// <summary>
    /// The other kinds of building people sleep in, laid out by a floor plan (docs/BUILDING_TYPES.md, step 5): a hotel's corridors of
    /// guest rooms, each a bedroom with its own bathroom, over a lobby with a reception; a housing block's one-room flats; an old
    /// walk-up's small flats, with no lift.
    /// </summary>
    public sealed class HousingKindsLayoutTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private static IEnumerable<BuildingSite> Buildings(BuildingType type, int stride = 1)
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

        private static FloorProgramme ProgrammeOf(BuildingType type)
        {
            return type == BuildingType.Hotel ? FloorProgramme.Hotel : type == BuildingType.HousingBlock ? FloorProgramme.SmallFlats : FloorProgramme.WalkUp;
        }

        [Test]
        public void HotelsHousingBlocksAndWalkUpsBigEnoughHaveAPlanWithNothingWrongWithIt()
        {
            foreach (BuildingType type in new[] { BuildingType.Hotel, BuildingType.HousingBlock, BuildingType.OldWalkUp })
            {
                int all = 0, planned = 0;
                foreach (BuildingSite site in Buildings(type))
                {
                    all++;
                    InteriorPlan plan = InteriorPlan.For(site);
                    if (plan == null)
                    {
                        continue;
                    }
                    planned++;
                    Assert.AreEqual(ProgrammeOf(type), plan.Programme, $"building {site.Id}");
                    foreach (string problem in FloorPlanFaults.Of(site, plan))
                    {
                        Assert.Fail($"building {site.Id} ({type}, {site.Params.Width:0.#} x {site.Params.Depth:0.#} m): {problem}");
                    }
                    Assert.IsNotEmpty(plan.Typical.Flats, $"building {site.Id}: a {type} with nowhere to sleep on its floors");
                    if (type == BuildingType.Hotel)
                    {
                        Assert.AreEqual(EntranceKind.Plain, plan.Entrance, $"building {site.Id}: mailboxes in a hotel's entrance");
                    }
                    if (type == BuildingType.OldWalkUp)
                    {
                        Assert.IsFalse(plan.HasLift, $"building {site.Id}: a lift in an old walk-up");
                        Assert.IsNull(LiftPlan.For(site), $"building {site.Id}: a lift in an old walk-up");
                    }
                }
                Assert.Greater(all, 50, $"hardly a {type} in the city");
                Assert.Greater(planned, all * 0.7f, $"{type}: few of them have a plan");
            }
        }

        [Test]
        public void AHotelsRoomIsABedroomWithItsOwnBathroomAHousingBlocksFlatOneRoomAWalkUpsOneBedroomAtMost()
        {
            int rooms = 0, flats = 0, walkUps = 0, withBedroom = 0, suites = 0;
            foreach (BuildingSite site in Buildings(BuildingType.Hotel))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                foreach (FloorPlan floor in new[] { plan.Ground, plan.Typical, plan.Top })
                {
                    foreach (PlannedFlat flat in floor.Flats)
                    {
                        rooms++;
                        int bedrooms = 0, bathrooms = 0;
                        for (int i = flat.FirstRoom; i < flat.FirstRoom + flat.RoomCount; i++)
                        {
                            RoomType type = floor.Rooms[i].Type;
                            Assert.IsTrue(type == RoomType.Bedroom || type == RoomType.Bathroom, $"building {site.Id}: a {type} in a hotel's guest room");
                            bedrooms += type == RoomType.Bedroom ? 1 : 0;
                            bathrooms += type == RoomType.Bathroom ? 1 : 0;
                        }
                        Assert.AreEqual(1, bedrooms, $"building {site.Id}: a guest room of {bedrooms} bedrooms");
                        Assert.AreEqual(1, bathrooms, $"building {site.Id}: a guest room of {bathrooms} bathrooms");
                        // (A wide one is a suite: where the windows' columns are that far apart a room cannot be narrower.)
                        Rect bed = floor.Rooms[flat.FirstRoom].Area;
                        suites += Mathf.Min(bed.width, bed.height) > 8.0f ? 1 : 0;
                    }
                }
            }
            foreach (BuildingSite site in Buildings(BuildingType.HousingBlock))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                foreach (PlannedFlat flat in plan.Typical.Flats)
                {
                    flats++;
                    Assert.AreEqual(0, flat.Bedrooms, $"building {site.Id}: a housing block's flat with a bedroom of its own");
                }
            }
            foreach (BuildingSite site in Buildings(BuildingType.OldWalkUp))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                Assert.LessOrEqual(plan.FloorCount, BuildingTypes.WalkUpStoreys + 1, $"building {site.Id}: an old walk-up of {plan.FloorCount} storeys");
                foreach (PlannedFlat flat in plan.Typical.Flats)
                {
                    walkUps++;
                    Assert.LessOrEqual(flat.Bedrooms, 1, $"building {site.Id}: an old walk-up's flat of {flat.Bedrooms} bedrooms");
                    withBedroom += flat.Bedrooms;
                }
            }
            Assert.Greater(rooms, 2000, "hardly a guest room in the city's hotels");
            Assert.Less(suites, rooms * 0.15f, "a hotel's rooms are mostly suites: not rooms a guest crosses in a few steps");
            Assert.Greater(flats, 2000, "hardly a flat in the city's housing blocks");
            Assert.Greater(walkUps, 300, "hardly a flat in the city's old walk-ups");
            Assert.Greater(withBedroom, 0, "no old walk-up's flat has a bedroom");
        }

        [Test]
        public void AGuestRoomHasABedAndItsBathroomAToiletAndAHotelsHallAReception()
        {
            int lived = 0, withBed = 0, bathrooms = 0, withToilet = 0, halls = 0, withDesk = 0, mailboxes = 0;
            foreach (BuildingSite site in Buildings(BuildingType.Hotel, 5))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                foreach (int floor in new SortedSet<int> { 0, Mathf.Min(1, plan.FloorCount - 1) })
                {
                    FloorPlan layout = plan.Floor(floor);
                    for (int index = 0; index < layout.Rooms.Count; index++)
                    {
                        RoomType type = layout.Rooms[index].Type;
                        if (type != RoomType.Bedroom && type != RoomType.Bathroom && type != RoomType.EntranceHall)
                        {
                            continue;
                        }
                        RoomShell shell = RoomShell.Of(site, plan, floor, index);
                        List<PlacedFurniture> found = RoomFurnishing.In(shell, plan);
                        if (type == RoomType.EntranceHall)
                        {
                            halls++;
                            withDesk += found.Exists(piece => piece.What.Kind == Kind.Desk) ? 1 : 0;
                            mailboxes += found.Exists(piece => piece.What.Kind == Kind.Mailbox || piece.What.Kind == Kind.MailboxBank) ? 1 : 0;
                        }
                        else if (type == RoomType.Bathroom)
                        {
                            bathrooms++;
                            withToilet += found.Exists(piece => piece.What.Kind == Kind.Toilet) ? 1 : 0;
                        }
                        else if (RoomFurnishing.StateOf(site, floor, layout.Rooms[index].Flat) == FlatState.LivedIn)
                        {
                            lived++;
                            withBed += found.Exists(piece => piece.What.IsBed) ? 1 : 0;
                        }
                    }
                }
            }
            Assert.Greater(lived, 300, "setup: hardly a guest room looked at");
            Assert.Greater(withBed, lived * 0.9f, "guest rooms with no bed");
            Assert.Greater(withToilet, bathrooms * 0.9f, "guest bathrooms with no toilet");
            Assert.Greater(halls, 30, "setup: hardly a hotel's hall looked at");
            Assert.Greater(withDesk, halls * 0.6f, "hotel halls with no reception desk");
            Assert.AreEqual(0, mailboxes, "mailboxes in a hotel's hall");
        }
    }
}
