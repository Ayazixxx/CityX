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
    /// The rooms of a block of flats (docs/BUILDING_TYPES.md, step 3): each is furnished as what it is, lit by its own fitting with a switch
    /// by its door, and a whole flat is one home (docs/HOMES.md).
    /// </summary>
    public sealed class FlatFurnishingTests
    {
        private const string Me = "me", Other = "other";

        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private string _folder;
        private TakenFurniture _taken;
        private HomeBook _book;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CityXTests", Path.GetRandomFileName());
            _taken = new TakenFurniture();
            _book = new HomeBook(() => new HomeFile(_folder), _taken);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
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

        /// <summary>The flats and shared rooms of the storeys of a building whose plans differ: the ground floor, the one over it, the top.</summary>
        private static IEnumerable<HomeRoom> Homes(BuildingSite site)
        {
            InteriorPlan plan = InteriorPlan.For(site);
            var homes = new List<HomeRoom>();
            foreach (int floor in new SortedSet<int> { 0, Mathf.Min(1, plan.FloorCount - 1), plan.FloorCount - 1 })
            {
                HomeRoom.OnStorey(site, floor, homes);
            }
            return homes;
        }

        private static bool OnClearFloor(RoomShell room, PlacedFurniture piece)
        {
            foreach (Rect clear in room.KeepClear)
            {
                if (piece.Middle.x + piece.Reach.x > clear.xMin + 0.02f && piece.Middle.x - piece.Reach.x < clear.xMax - 0.02f
                    && piece.Middle.y + piece.Reach.y > clear.yMin + 0.02f && piece.Middle.y - piece.Reach.y < clear.yMax - 0.02f)
                {
                    return true;
                }
            }
            return false;
        }

        // ---- furniture ----

        [Test]
        public void EverythingStandsOnItsRoomsFloorClearOfTheDoorwaysAndOfEachOther()
        {
            int rooms = 0, pieces = 0;
            foreach (BuildingSite site in Planned(7))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                foreach (HomeRoom home in Homes(site))
                {
                    foreach (RoomShell room in home.Rooms)
                    {
                        rooms++;
                        List<PlacedFurniture> found = RoomFurnishing.In(room, plan);
                        for (int i = 0; i < found.Count; i++)
                        {
                            PlacedFurniture piece = found[i];
                            string where = $"building {site.Id} floor {room.Floor} room {room.Index} ({room.Type}): a {piece.What.Kind}";
                            pieces++;
                            Assert.IsTrue(room.Holds(piece.Middle, piece.Reach, 0.03f), where + " is not on the room's floor");
                            if (piece.What.Flat)
                            {
                                continue;
                            }
                            Assert.IsFalse(!piece.What.Hung && OnClearFloor(room, piece), where + " stands on floor kept clear");
                            for (int j = 0; j < i; j++)
                            {
                                Assert.IsFalse(PlacedFurniture.InEachOther(piece, found[j], 0.02f), where + $" stands in a {found[j].What.Kind}");
                            }
                        }
                    }
                }
            }
            Assert.Greater(rooms, 5000);
            Assert.Greater(pieces, rooms, "the rooms are all but empty");
        }

        [Test]
        public void ARoomHasWhatARoomOfItsKindHas()
        {
            int livedIn = 0, withBed = 0, kitchens = 0, withSink = 0, bathrooms = 0, withToilet = 0, mailRooms = 0, withBoxes = 0, bare = 0, bareLoose = 0;
            foreach (BuildingSite site in Planned(5))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                foreach (HomeRoom home in Homes(site))
                {
                    FlatState state = home.Claimable ? RoomFurnishing.StateOf(site, home.Key.Floor, home.Rooms[0].Flat) : FlatState.LivedIn;
                    bool bed = false;
                    foreach (RoomShell room in home.Rooms)
                    {
                        List<PlacedFurniture> found = RoomFurnishing.In(room, plan);
                        bed |= found.Exists(piece => piece.What.IsBed);
                        if (room.Type == RoomType.Kitchen) { kitchens++; if (found.Exists(piece => piece.What.Kind == Kind.Sink)) withSink++; }
                        if (room.Type == RoomType.Bathroom) { bathrooms++; if (found.Exists(piece => piece.What.Kind == Kind.Toilet)) withToilet++; }
                        if (room.Type == RoomType.MailRoom) { mailRooms++; if (found.Exists(piece => piece.What.Kind == Kind.MailboxBank)) withBoxes++; }
                        if (state == FlatState.Bare && (room.Type == RoomType.Bedroom || room.Type == RoomType.FlatHall || room.Type == RoomType.Closet))
                        {
                            bareLoose += found.Count;
                        }
                        // Nothing that belongs to another kind of room.
                        foreach (PlacedFurniture piece in found)
                        {
                            bool plumbing = piece.What.Kind == Kind.Toilet || piece.What.Kind == Kind.Bathtub || piece.What.Kind == Kind.Shower || piece.What.Kind == Kind.Basin;
                            Assert.AreEqual(room.Type == RoomType.Bathroom || room.Type == RoomType.Washroom, plumbing,
                                $"building {site.Id} floor {room.Floor} room {room.Index}: a {piece.What.Kind} in a {room.Type}");
                        }
                    }
                    if (home.Claimable && state == FlatState.LivedIn) { livedIn++; if (bed) withBed++; }
                    if (home.Claimable && state == FlatState.Bare) bare++;
                }
            }
            Assert.Greater(livedIn, 1000);
            Assert.Greater(withBed, livedIn * 0.85f, "flats somebody lived in with no bed");
            Assert.Greater(withSink, kitchens * 0.88f, "kitchens with no sink");
            Assert.Greater(withToilet, bathrooms * 0.93f, "bathrooms with no toilet");
            Assert.Greater(mailRooms, 0, "no mail room among them");
            Assert.AreEqual(mailRooms, withBoxes, "mail rooms with no mailboxes");
            Assert.Greater(bare, 0);
            Assert.AreEqual(0, bareLoose, "a cleared flat has only what is plumbed in");
        }

        [Test]
        public void TheSameIsFoundEveryTime()
        {
            foreach (BuildingSite site in Planned(60))
            {
                foreach (HomeRoom home in Homes(site))
                {
                    List<PlacedFurniture> first = FoundFurniture.In(home);
                    var again = new List<PlacedFurniture>();
                    foreach (RoomShell room in home.Rooms)
                    {
                        again.AddRange(RoomFurnishing.In(RoomShell.Of(site, InteriorPlan.For(site), room.Floor, room.Index), InteriorPlan.For(site)));
                    }
                    Assert.AreEqual(first.Count, again.Count, $"building {site.Id} {home.Key}");
                    for (int i = 0; i < first.Count; i++)
                    {
                        Assert.AreEqual(first[i].What.ItemId, again[i].What.ItemId);
                        Assert.AreEqual(first[i].At, again[i].At);
                        Assert.AreEqual(first[i].Yaw, again[i].Yaw);
                    }
                }
            }
        }

        // ---- lights ----

        [Test]
        public void EveryRoomHasItsOwnFittingAndASwitchOnItsWall()
        {
            int rooms = 0;
            foreach (BuildingSite site in Planned(9))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                foreach (int floor in new SortedSet<int> { 0, Mathf.Min(1, plan.FloorCount - 1), plan.FloorCount - 1 })
                {
                    FloorPlan layout = plan.Floor(floor);
                    var byRoom = new Dictionary<int, RoomLightPlan>();
                    foreach (RoomLightPlan lights in RoomLighting.PlansFor(site, floor))
                    {
                        Assert.IsFalse(byRoom.ContainsKey(lights.Key.Room), $"building {site.Id} floor {floor}: two lights for room {lights.Key.Room}");
                        Assert.AreEqual(site.Id, lights.Key.Building);
                        Assert.AreEqual(floor, lights.Key.Floor);
                        byRoom[lights.Key.Room] = lights;
                    }
                    for (int index = 0; index < layout.Rooms.Count; index++)
                    {
                        string where = $"building {site.Id} floor {floor} room {index} ({layout.Rooms[index].Type})";
                        bool lit = byRoom.TryGetValue(InteriorPlan.RoomNumber(index), out RoomLightPlan lights);
                        Assert.AreEqual(RoomLighting.IsLitByItsStorey(layout.Rooms[index].Type), lit, where);
                        if (!lit)
                        {
                            continue;
                        }
                        rooms++;
                        RoomShell shell = RoomShell.Of(site, plan, floor, index);
                        Assert.Greater(lights.Fixtures.Count, 0, where + ": no fitting");
                        Assert.Greater(lights.LightPoints.Count, 0, where + ": no lamp");
                        Assert.AreEqual(lights.LightPoints.Count, lights.BouncePoints.Count, where);
                        foreach (Fixture fixture in lights.Fixtures)
                        {
                            var middle = new Vector2((fixture.HousingMin.x + fixture.HousingMax.x) * 0.5f, (fixture.HousingMin.z + fixture.HousingMax.z) * 0.5f);
                            var reach = new Vector2((fixture.HousingMax.x - fixture.HousingMin.x) * 0.5f, (fixture.HousingMax.z - fixture.HousingMin.z) * 0.5f);
                            Assert.IsTrue(shell.Holds(middle, reach, 0.03f), where + ": a fitting through a wall");
                            Assert.LessOrEqual(fixture.HousingMax.y, shell.CeilingY + 0.01f, where + ": a fitting in the ceiling");
                            Assert.Greater(fixture.HousingMin.y, shell.FloorY + RoomLighting.HeadroomMetres - 0.3f, where + ": a fitting at head height");
                        }
                        Assert.IsTrue(shell.Contains(new Vector2(lights.Switch.x, lights.Switch.z)), where + ": its switch is not in it");
                        Assert.AreEqual(shell.FloorY + RoomLighting.SwitchHeight, lights.Switch.y, 0.001f, where);
                        // On a wall: within a plate's depth of the side it is on.
                        float off = Mathf.Abs((RoomShell.AlongX(shell.SwitchSide) ? lights.Switch.z : lights.Switch.x) - shell.LineOf(shell.SwitchSide));
                        Assert.Less(off, RoomLighting.SwitchDepth, where + ": its switch is off the wall");
                    }
                }
            }
            Assert.Greater(rooms, 3000);
        }

        // ---- homes ----

        private static BuildingSite ABlock(System.Predicate<HomeRoom> wanted, out HomeRoom found)
        {
            foreach (BuildingSite site in Planned(1))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                var homes = new List<HomeRoom>();
                HomeRoom.OnStorey(site, Mathf.Min(1, plan.FloorCount - 1), homes);
                foreach (HomeRoom home in homes)
                {
                    if (wanted(home))
                    {
                        found = home;
                        return site;
                    }
                }
            }
            found = null;
            return default;
        }

        private static HomeRequest Request(HomeAsk ask, HomeRoom home, int piece = 0) =>
            new HomeRequest { Ask = ask, Building = home.Key.Building, Floor = home.Key.Floor, Room = home.Key.Room, Piece = piece };

        [Test]
        public void AFlatIsOneHomeFoundFromAnyOfItsRooms()
        {
            int tried = 0;
            foreach (BuildingSite site in Planned(40))
            {
                foreach (HomeRoom home in Homes(site))
                {
                    tried++;
                    Assert.AreEqual(home.Key, HomeRoom.Of(World, home.Key)?.Key, $"{home.Key}: not found again by its key");
                    Assert.AreEqual(home.Rooms[0].Flat >= 0, home.Claimable, $"{home.Key}");
                    foreach (RoomShell room in home.Rooms)
                    {
                        Assert.AreEqual(home.Rooms[0].Flat, room.Flat, $"{home.Key}: rooms of two flats");
                        Vector3 feet = home.ToWorld(room.Inside.center) + Vector3.up * 0.05f;
                        Assert.AreEqual(home.Key, HomeRoom.At(World, feet)?.Key, $"{home.Key}: standing in its room {room.Index} ({room.Type})");
                        // A room of a flat that is not its first is no home of its own.
                        if (room != home.Rooms[0])
                        {
                            Assert.IsNull(HomeRoom.Of(site, room.Floor, InteriorPlan.RoomNumber(room.Index)), $"{home.Key}: its room {room.Index} is a home too");
                        }
                    }
                }
            }
            Assert.Greater(tried, 300);
        }

        [Test]
        public void AFoundBedMakesTheWholeFlatSomebodysWithEverythingInIt()
        {
            ABlock(home => home.Claimable && home.Rooms.Count >= 4 && FoundFurniture.In(home).Exists(piece => piece.What.IsBed), out HomeRoom flat);
            Assert.IsNotNull(flat, "no flat with a bed");
            List<PlacedFurniture> found = FoundFurniture.In(flat);
            int bed = found.FindIndex(piece => piece.What.IsBed);

            Assert.IsFalse(_book.Do(World, Request(HomeAsk.Claim, flat, found.FindIndex(piece => !piece.What.IsBed)), Me, "Me").Ok, "claimed by what is not a bed");
            HomeReply reply = _book.Do(World, Request(HomeAsk.Claim, flat, bed), Me, "Me");
            Assert.IsTrue(reply.Ok && reply.Claimed, reply.Text);
            HomeSave home = _book.Of(World, Me);
            Assert.AreEqual(flat.Key, HomeBook.KeyOf(home));
            Assert.AreEqual(found.Count, home.Pieces.Count, "the flat's furniture came with it");
            Assert.AreEqual(found.Count, _book.Standing(World, flat).Count);

            // Somebody else takes nothing from it and puts nothing in it.
            Assert.IsFalse(_book.Do(World, Request(HomeAsk.TakeFound, flat, 0), Other, "Other").Ok);
            RoomShell living = flat.Rooms.Find(room => room.Type == RoomType.LivingRoom);
            var crate = new PlacedFurniture(HomeFurniture.Find("furniture_crate"), living.Inside.center, 0.0f);
            StringAssert.Contains("Me's", _book.WhyNotPlace(World, flat, crate, Other));
        }

        [Test]
        public void ABedPutDownInABareFlatClaimsItAndFurnitureGoesInAnyOfItsRooms()
        {
            ABlock(home => home.Claimable && home.Rooms.Count >= 3 && FoundFurniture.In(home).TrueForAll(piece => !piece.What.IsBed)
                && home.Rooms.Exists(room => room.Type == RoomType.LivingRoom && room.Inside.width > 5.0f && room.Inside.height > 5.0f
                    && RoomFurnishing.In(room, home.Interior).Count == 0), out HomeRoom flat);
            Assert.IsNotNull(flat, "no flat with an empty living room and no bed");
            RoomShell living = flat.Rooms.Find(room => room.Type == RoomType.LivingRoom);

            HomeReply Place(string itemId, Vector2 at, string who)
            {
                PlacedFurniture piece = flat.Settle(HomeFurniture.Find(itemId), at, 0.0f, true);
                HomeRequest request = Request(HomeAsk.Place, flat);
                request.ItemId = itemId;
                request.X = piece.At.x;
                request.Z = piece.At.y;
                request.Yaw = piece.Yaw;
                return _book.Do(World, request, who, who);
            }

            Assert.IsFalse(Place("furniture_crate", living.Inside.center, Me).Ok, "furniture in a flat that is nobody's");
            HomeReply bed = Place("furniture_bed", living.Inside.center, Me);
            Assert.IsTrue(bed.Ok && bed.Claimed, bed.Text);
            Assert.AreEqual(flat.Key, HomeBook.KeyOf(_book.Of(World, Me)));

            // Another of its rooms takes furniture too; a wall between two of them does not.
            RoomShell other = flat.Rooms.Find(room => room != living && room.Inside.width > 1.4f && room.Inside.height > 1.4f
                && !RoomFurnishing.In(room, flat.Interior).Exists(piece => !piece.What.Flat && !piece.What.Hung
                    && Vector2.Distance(piece.Middle, room.Inside.center) < 1.5f));
            if (other != null && !OnClearFloor(other, new PlacedFurniture(HomeFurniture.Find("furniture_crate"), other.Inside.center, 0.0f)))
            {
                Assert.IsTrue(Place("furniture_crate", other.Inside.center, Me).Ok, $"a crate in the flat's {other.Type}");
            }
            var inTheWall = new PlacedFurniture(HomeFurniture.Find("furniture_crate"), new Vector2(living.Inside.xMin - 0.1f, living.Inside.center.y), 0.0f);
            Assert.IsNotNull(flat.WhyNot(inTheWall, new List<PlacedFurniture>()), "a crate standing in a wall");
            // And nothing stands on the floor inside its front door.
            RoomShell hall = flat.Rooms[0];
            var inTheDoor = new PlacedFurniture(HomeFurniture.Find("furniture_crate"), hall.KeepClear[0].center, 0.0f);
            Assert.IsNotNull(flat.WhyNot(inTheDoor, new List<PlacedFurniture>()), "a crate in the doorway");
        }

        [Test]
        public void ACorridorHoldsWhatIsFoundInItAndIsNobodysToClaim()
        {
            ABlock(home => !home.Claimable && home.Rooms[0].Type == RoomType.Corridor && FoundFurniture.In(home).Count > 0, out HomeRoom corridor);
            Assert.IsNotNull(corridor, "no corridor with anything in it");
            var bed = new PlacedFurniture(HomeFurniture.Find("furniture_bed"), corridor.Rooms[0].Inside.center, 0.0f);
            Assert.AreEqual("Nobody can live here.", _book.WhyNotPlace(World, corridor, bed, Me));

            string itemId = FoundFurniture.In(corridor)[0].What.ItemId;
            HomeReply taken = _book.Do(World, Request(HomeAsk.TakeFound, corridor, 0), Me, "Me");
            Assert.IsTrue(taken.Ok, taken.Text);
            Assert.AreEqual(itemId, taken.Given.ItemId);
            Assert.IsTrue(_taken.Is(corridor.Key, 0));
            Assert.IsFalse(_book.Do(World, Request(HomeAsk.TakeFound, corridor, 0), Me, "Me").Ok, "taken twice");
            Assert.AreEqual(FoundFurniture.In(corridor).Count - 1, _book.Standing(World, corridor).Count);
        }
    }
}
