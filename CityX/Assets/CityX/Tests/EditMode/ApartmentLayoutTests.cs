using System.Collections.Generic;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The inside of a block of flats (ApartmentLayout, InteriorPlan; docs/BUILDING_TYPES.md): every block of the city big enough for a
    /// corridor has a plan with nothing wrong with it (FloorPlanFaults: every room walked to, no doorway too narrow, no wall ending in a
    /// window, the street door opening into the hall), every storey of it fitted out with stairs to it, and rooms that are not all boxes.
    /// </summary>
    public sealed class ApartmentLayoutTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private static IEnumerable<BuildingSite> BlocksOfFlats()
        {
            for (int id = 0; id < World.BuildingCount; id++)
            {
                BuildingSite site = World.Building(id);
                if (site.Exists && !site.Shell && site.Sides < 3 && BuildingTypes.For(site) == BuildingType.Apartments)
                {
                    yield return site;
                }
            }
        }

        [Test]
        public void EveryBlockOfFlatsBigEnoughHasAPlanWithNothingWrongWithIt()
        {
            int blocks = 0, planned = 0, flats = 0;
            var faults = new List<string>();
            foreach (BuildingSite site in BlocksOfFlats())
            {
                blocks++;
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    // Only a floor too small for a corridor, a stairwell and a flat goes without; and one whose stairwell would come up
                    // under the volume that stands on its roof.
                    Assert.IsTrue(site.Params.Width * site.Params.Depth < 520.0f || site.HasRoofObstacle, $"building {site.Id}, {site.Params.Width:0.#} x {site.Params.Depth:0.#} m, has no plan");
                    continue;
                }
                planned++;
                flats += plan.Typical.Flats.Count;
                Assert.IsFalse(site.HasRoofObstacle && !site.RoofSealed && plan.Stairs.RoofCovered,
                    $"building {site.Id}: its stairs do not come out on the roof another volume stands on");
                foreach (string fault in FloorPlanFaults.Of(site, plan))
                {
                    if (faults.Count < 12)
                    {
                        faults.Add($"building {site.Id} ({site.Params.Width:0.#} x {site.Params.Depth:0.#} m): {fault}");
                    }
                }
            }
            TestContext.WriteLine($"{blocks} blocks of flats, {planned} with a plan, {flats} flats on their typical floors");
            Assert.IsEmpty(faults, string.Join("\n", faults));
            Assert.Greater(blocks, 500, "the city has hardly a block of flats to try");
            // (Four in five until 2026-12-04: a layout that leaves a block's balconies with no home behind them is no longer taken.)
            Assert.Greater(planned, blocks * 0.77f, "too many blocks of flats go without a plan");
        }

        /// <summary>
        /// A building with another volume on its roof (a tower's podium, a set-back top) and a strip of open roof beside the volume
        /// wide enough for a stairwell has a plan like any other: its stairwell lies along the outer wall in that strip where the
        /// corridor's side is under the volume, so its top flight comes out on the roof, which is the way into the volume.
        /// </summary>
        [Test]
        public void ABuildingWithAVolumeOnItsRoofHasItsStairwellInTheStripOfRoofBesideIt()
        {
            // A stairwell and its walls are 3.8 m across, the volume is kept 0.4 m clear of; a strip this wide takes one wherever
            // the columns of the wall fall.
            const float wideEnough = 5.5f;
            int withRoom = 0, planned = 0, alongTheOuterWall = 0;
            for (int id = 0; id < World.BuildingCount; id++)
            {
                BuildingSite site = World.Building(id);
                if (!site.Exists || site.Shell || site.Sides >= 3 || site.Params.IsSpecial || !site.HasRoofObstacle || site.RoofSealed
                    || !InteriorPlan.HasProgramme(BuildingTypes.For(site), out _))
                {
                    continue;
                }
                float hx = site.Params.Width * 0.5f, hz = site.Params.Depth * 0.5f;
                // The strips of roof along the building's long walls.
                bool alongX = site.Params.Width >= site.Params.Depth;
                float strip = alongX ? Mathf.Max(site.ObstacleZ0 + hz, hz - site.ObstacleZ1) : Mathf.Max(site.ObstacleX0 + hx, hx - site.ObstacleX1);
                InteriorPlan plan = InteriorPlan.For(site);
                if (strip >= wideEnough && Mathf.Min(site.Params.Width, site.Params.Depth) >= 14.0f && Mathf.Max(site.Params.Width, site.Params.Depth) >= 24.0f)
                {
                    withRoom++;
                    if (plan != null) planned++;
                }
                if (plan == null || plan.Stairs.Floors[0] == null)
                {
                    continue;
                }
                Assert.IsFalse(plan.Stairs.RoofCovered, $"building {site.Id}: its stairs do not come out on the roof another volume stands on");
                Rect stair = plan.Stairs.Floors[0].Bounds;
                var volume = Rect.MinMaxRect(site.ObstacleX0, site.ObstacleZ0, site.ObstacleX1, site.ObstacleZ1);
                Assert.IsFalse(stair.Overlaps(volume), $"building {site.Id}: its stairwell stands under the volume on its roof");
                if (stair.xMin < -hx + 1.0f || stair.xMax > hx - 1.0f || stair.yMin < -hz + 1.0f || stair.yMax > hz - 1.0f)
                {
                    alongTheOuterWall++;
                }
            }
            TestContext.WriteLine($"{withRoom} buildings with a volume on their roof and room beside it, {planned} with a plan; {alongTheOuterWall} stairwells at an outer wall");
            Assert.Greater(withRoom, 20, "hardly a building with a volume on its roof to try");
            Assert.Greater(planned, withRoom * 0.85f, "buildings with room on their roof for a stairwell go without a plan");
            Assert.Greater(alongTheOuterWall, 10, "no stairwell stands in the strip of roof beside a volume");
        }

        [Test]
        public void EveryStoreyIsFittedOutAndClimbedTo()
        {
            int tall = 0;
            foreach (BuildingSite site in BlocksOfFlats())
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                Assert.AreEqual(InteriorPlan.StoreysIn(site.Params.Height), plan.FloorCount, $"building {site.Id}");
                Assert.AreEqual(plan.FloorCount, plan.Stairs.Floors.Length, $"building {site.Id}");
                Assert.IsFalse(plan.Stairs.SealedTop, $"building {site.Id} is sealed under its roof");
                if (plan.FloorCount > BuildingInterior.MaxFloors)
                {
                    tall++;
                }
                for (int floor = 0; floor + 1 < plan.FloorCount; floor++)
                {
                    StairPlan flight = plan.Stairs.Floors[floor];
                    Assert.IsNotNull(flight, $"building {site.Id}: no flight up from storey {floor}");
                    Assert.IsTrue(flight.Enclosed, $"building {site.Id}: an open flight in a block of flats");
                    Assert.LessOrEqual(flight.AngleDegrees, BuildingStairs.MaxAngleDegrees, $"building {site.Id}, storey {floor}");
                }
                Assert.AreEqual(BuildingTypes.HasLift(BuildingType.Apartments, plan.FloorCount), plan.HasLift, $"building {site.Id}: its lift");
            }
            Assert.Greater(tall, 0, "no block of flats taller than the old ten fitted-out storeys was tried");
        }

        [Test]
        public void TheStairwellStandsWhereThePlanPutItOnEveryStorey()
        {
            int tried = 0;
            foreach (BuildingSite site in BlocksOfFlats())
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null || plan.FloorCount < 2 || tried++ % 5 != 0)
                {
                    continue;
                }
                int well = plan.Typical.Rooms.FindIndex(room => room.Type == RoomType.Stairwell);
                Assert.GreaterOrEqual(well, 0, $"building {site.Id} has no stairwell");
                Rect shaft = plan.Typical.Rooms[well].Area;
                for (int floor = 0; floor < plan.FloorCount; floor++)
                {
                    StairPlan flight = plan.Stairs.Floors[floor];
                    if (flight == null)
                    {
                        continue;
                    }
                    Rect b = flight.Bounds;
                    float t = BuildingStairs.CoreWall;
                    Assert.That(b.xMin - t, Is.EqualTo(shaft.xMin).Within(0.01f), $"building {site.Id}, storey {floor}");
                    Assert.That(b.xMax + t, Is.EqualTo(shaft.xMax).Within(0.01f), $"building {site.Id}, storey {floor}");
                    Assert.That(b.yMin - t, Is.EqualTo(shaft.yMin).Within(0.01f), $"building {site.Id}, storey {floor}");
                    Assert.That(b.yMax + t, Is.EqualTo(shaft.yMax).Within(0.01f), $"building {site.Id}, storey {floor}");
                    // Its doorway opens onto a corridor.
                    Vector2 outside = flight.EntryPoint + (flight.EntryPoint - flight.Treads[0].center).normalized * 1.6f;
                    int room = plan.Floor(floor).RoomAt(outside);
                    Assert.GreaterOrEqual(room, 0, $"building {site.Id}, storey {floor}: nothing outside the stairwell's doorway");
                    Assert.AreEqual(RoomType.Corridor, plan.Floor(floor).Rooms[room].Type, $"building {site.Id}, storey {floor}: outside the stairwell's doorway");
                }
            }
            Assert.Greater(tried, 50);
        }

        [Test]
        public void RoomsAreNotAllBoxesAndFlatsAreNotAllAlike()
        {
            int rooms = 0, shaped = 0;
            var bedrooms = new int[3];
            var entrances = new int[4];
            int liftBesideStairs = 0, liftElsewhere = 0;
            foreach (BuildingSite site in BlocksOfFlats())
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                entrances[(int)plan.Entrance]++;
                foreach (PlannedRoom room in plan.Typical.Rooms)
                {
                    if (room.Type == RoomType.LivingRoom || room.Type == RoomType.Bedroom)
                    {
                        rooms++;
                        if (room.Parts > 1)
                        {
                            shaped++;
                        }
                    }
                }
                foreach (PlannedFlat flat in plan.Typical.Flats)
                {
                    bedrooms[Mathf.Min(2, flat.Bedrooms)]++;
                }
                int well = plan.Typical.Rooms.FindIndex(room => room.Type == RoomType.Stairwell);
                if (plan.HasLift && well >= 0)
                {
                    Rect shaft = plan.Typical.Rooms[well].Area;
                    float apart = Mathf.Max(Mathf.Max(plan.Lift.xMin - shaft.xMax, shaft.xMin - plan.Lift.xMax),
                        Mathf.Max(plan.Lift.yMin - shaft.yMax, shaft.yMin - plan.Lift.yMax));
                    if (apart < 0.5f) liftBesideStairs++; else liftElsewhere++;
                }
            }
            TestContext.WriteLine($"{shaped} of {rooms} living rooms and bedrooms are not one rectangle; studios {bedrooms[0]}, one bedroom {bedrooms[1]}, "
                + $"two {bedrooms[2]}; lifts beside the stairs {liftBesideStairs}, elsewhere {liftElsewhere}; entrances {string.Join(", ", entrances)}");
            Assert.Greater(shaped, rooms * 0.15f, "nearly every room is a box");
            foreach (int count in bedrooms)
            {
                Assert.Greater(count, 0, "a size of flat never comes up");
            }
            foreach (int count in entrances)
            {
                Assert.Greater(count, 0, "a kind of entrance never comes up");
            }
            Assert.Greater(liftBesideStairs, 0);
            Assert.Greater(liftElsewhere, liftBesideStairs / 4, "the lift is nearly always beside the stairs");
        }

        [Test]
        public void TheSameBuildingAlwaysHasTheSamePlan()
        {
            var input = new ApartmentLayout.Input
            {
                Width = 30.0f, Depth = 22.0f, ColumnsX = 19, ColumnsZ = 14, Seed = 4711, StairLength = 7.94f, StairWidth = 3.4f, Stair = true, Lift = true,
                Balconies = true, EntranceWidth = BuildingInterior.DoorWidth,
            };
            ApartmentLayout.Result one = ApartmentLayout.Plan(input), other = ApartmentLayout.Plan(input);
            Assert.IsNotNull(one);
            Assert.AreEqual(one.Typical.Rooms.Count, other.Typical.Rooms.Count);
            for (int i = 0; i < one.Typical.Rooms.Count; i++)
            {
                Assert.AreEqual(one.Typical.Rooms[i].Area, other.Typical.Rooms[i].Area);
                Assert.AreEqual(one.Typical.Rooms[i].Type, other.Typical.Rooms[i].Type);
            }
            Assert.AreEqual(one.Stair, other.Stair);
            Assert.AreEqual(one.Lift, other.Lift);
            // And a balcony for every flat along the back wall, its door where a living room or a bedroom is.
            Assert.IsNotEmpty(one.Typical.Balconies, "a block with balconies has none planned");
            foreach (BalconyUnit unit in one.Typical.Balconies)
            {
                Assert.IsTrue(unit.HasDoor, "a flat's balcony has nowhere for its door");
                int behind = one.Typical.RoomAt(new Vector2((unit.DoorFrom + unit.DoorTo) * 0.5f, -input.Depth * 0.5f + BuildingInterior.WallThickness + 0.5f));
                Assert.GreaterOrEqual(behind, 0);
                RoomType type = one.Typical.Rooms[behind].Type;
                Assert.IsTrue(type == RoomType.LivingRoom || type == RoomType.Bedroom || type == RoomType.Kitchen, $"a balcony door opens into a {type}");
                Assert.AreEqual(unit.Flat, one.Typical.Rooms[behind].Flat, "a balcony door opens into another flat");
            }
            Assert.IsEmpty(one.Ground.Balconies, "the ground floor has balconies");
        }

        [Test]
        public void AFloorTooSmallForACorridorHasNoPlan()
        {
            var input = new ApartmentLayout.Input
            {
                Width = 8.0f, Depth = 8.0f, ColumnsX = 5, ColumnsZ = 5, Seed = 1, StairLength = 7.94f, StairWidth = 3.4f, Stair = true,
                EntranceWidth = BuildingInterior.DoorWidth,
            };
            Assert.IsNull(ApartmentLayout.Plan(input));
        }

        [Test]
        public void ACorridorsEndPastItsLastDoorIsThatFlatsOwnHallway()
        {
            // Owner, 2026-12-03 (plans of real flats): a hallway inside the bigger flats, and flats round a landing rather than strung
            // along a corridor from end wall to end wall.
            int corridors = 0, shortened = 0, bothEnds = 0;
            foreach (BuildingSite site in BlocksOfFlats())
            {
                InteriorPlan plan = InteriorPlan.For(site);
                if (plan == null)
                {
                    continue;
                }
                FloorPlan floor = plan.Typical;
                foreach (PlannedRoom corridor in floor.Rooms)
                {
                    if (corridor.Type != RoomType.Corridor)
                    {
                        continue;
                    }
                    corridors++;
                    int ends = 0;
                    Rect c = corridor.Area;
                    for (int side = 0; side < 4; side++)
                    {
                        // Just past the middle of this side: a flat's room with a part as wide as the corridor, standing against it.
                        bool alongX = side >= 2;   // the side's line runs along x
                        float line = side == 0 ? c.xMin : side == 1 ? c.xMax : side == 2 ? c.yMin : c.yMax;
                        float step = side % 2 == 0 ? -0.5f : 0.5f;
                        Vector2 beyond = alongX ? new Vector2(c.center.x, line + step) : new Vector2(line + step, c.center.y);
                        int index = floor.RoomAt(beyond);
                        if (index < 0 || floor.Rooms[index].Flat < 0)
                        {
                            continue;
                        }
                        PlannedRoom room = floor.Rooms[index];
                        bool hallway = false;
                        for (int p = 1; p < room.Parts; p++)
                        {
                            Rect part = room.Part(p);
                            hallway |= alongX
                                ? Mathf.Abs(part.xMin - c.xMin) < 0.01f && Mathf.Abs(part.xMax - c.xMax) < 0.01f && part.yMin - 0.01f <= beyond.y && part.yMax + 0.01f >= beyond.y
                                : Mathf.Abs(part.yMin - c.yMin) < 0.01f && Mathf.Abs(part.yMax - c.yMax) < 0.01f && part.xMin - 0.01f <= beyond.x && part.xMax + 0.01f >= beyond.x;
                        }
                        if (!hallway)
                        {
                            continue;
                        }
                        ends++;
                        string where = $"building {site.Id}: the corridor's end at {line:0.##}";
                        Assert.IsTrue(room.Type == RoomType.FlatHall || room.Type == RoomType.LivingRoom, where + $": the hallway is a {room.Type}'s");
                        // The flat's front door is in the corridor's new end wall.
                        bool door = floor.Doors.Exists(d => d.AlongX == alongX && Mathf.Abs(d.At - line) < 0.01f
                            && d.From >= (alongX ? c.xMin : c.yMin) - 0.01f && d.To <= (alongX ? c.xMax : c.yMax) + 0.01f);
                        Assert.IsTrue(door, where + ": no front door in the wall that ends it");
                        Assert.GreaterOrEqual(alongX ? c.height : c.width, 3.0f, where + ": too little of the corridor is left");
                    }
                    if (ends > 0) shortened++;
                    if (ends > 1) bothEnds++;
                }
            }
            Assert.Greater(corridors, 1000);
            Assert.Greater(shortened, corridors / 12, "hardly a corridor ends in a flat's own hallway");
            Assert.Less(shortened, corridors * 3 / 4, "nearly every corridor is cut short: no variety");
            Assert.Greater(bothEnds, 0, "no corridor is a landing between two hallways");
        }
    }
}
