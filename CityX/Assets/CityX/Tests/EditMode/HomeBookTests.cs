using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>Claimed rooms and their furniture (docs/HOMES.md): the rooms the plan has, what fits where, who may do what, and what is kept and saved.</summary>
    public sealed class HomeBookTests
    {
        private const string Me = "me", Other = "other";

        private static CityWorld _world;
        private static HomeRoom _empty, _withBed;

        private string _folder;
        private TakenFurniture _taken;
        private HomeBook _book;

        [OneTimeSetUp]
        public void FindRooms()
        {
            _world = new CityWorld(CitySeed.Default);
            _empty = _withBed = null;
            foreach (HomeRoom room in Rooms(400))
            {
                List<PlacedFurniture> found = FoundFurniture.In(room);
                if (_empty == null && found.Count == 0 && room.Inside.width > 5.0f && room.Inside.height > 5.0f) _empty = room;
                if (_withBed == null && found.Count > 1 && found.Exists(piece => piece.What.IsBed)) _withBed = room;
            }
            Assert.IsNotNull(_empty, "no empty corner room");
            Assert.IsNotNull(_withBed, "no corner room with a bed");
        }

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CityXTests", Path.GetRandomFileName());
            _taken = new TakenFurniture();
            _book = Book();
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        }

        private HomeBook Book() => new HomeBook(() => new HomeFile(_folder), _taken);

        private static IEnumerable<HomeRoom> Rooms(int buildings)
        {
            for (int id = 0; id < _world.BuildingCount && buildings > 0; id++)
            {
                BuildingSite site = _world.Plan.Buildings[id];
                if (HomeRoom.Of(site, 0) == null) continue;
                buildings--;
                for (int floor = 0; floor < BuildingInterior.FloorCountFor(site.Params.Height); floor++)
                {
                    HomeRoom room = HomeRoom.Of(site, floor);
                    if (room != null) yield return room;
                }
            }
        }

        private static HomeRequest Request(HomeAsk ask, HomeRoom room, int piece = 0) =>
            new HomeRequest { Ask = ask, Building = room.Key.Building, Floor = room.Key.Floor, Piece = piece };

        /// <summary>Puts a piece down against the middle of a wall (0: the back one, 1: the plain inner one), pushed along it.</summary>
        private HomeReply Place(string itemId, string who, HomeRoom room, int wall = 0, float along = 0.5f)
        {
            Vector2 aim = new Vector2(Mathf.Lerp(room.Inside.xMin, room.Inside.xMax, along), wall == 0 ? room.Inside.yMin : room.Inside.yMax);
            PlacedFurniture piece = room.Settle(HomeFurniture.Find(itemId), aim, wall == 0 ? 0.0f : 180.0f, true);
            HomeRequest request = Request(HomeAsk.Place, room);
            request.ItemId = itemId;
            request.X = piece.At.x;
            request.Z = piece.At.y;
            request.Yaw = piece.Yaw;
            return _book.Do(_world, request, who, who + "'s name");
        }

        private int IdOf(string itemId) => _book.Of(_world, Me).Pieces.Find(piece => piece.ItemId == itemId).Id;

        // ---- rooms ----

        [Test]
        public void ARoomIsFoundByStandingInItAndIsTheLightsRoom()
        {
            int tried = 0;
            foreach (HomeRoom room in Rooms(60))
            {
                Vector3 feet = room.ToWorld(room.Inside.center);
                HomeRoom at = HomeRoom.At(_world, feet);
                Assert.IsNotNull(at, $"nobody stands in {room.Key}");
                Assert.AreEqual(room.Key, at.Key);
                RoomLightPlan lights = RoomLighting.PlansFor(room.Site).Find(plan => plan.Key.Equals(room.Key));
                Assert.IsNotNull(lights, $"{room.Key} is no room to the lights");
                Assert.AreEqual(lights.FloorY, room.FloorY, 0.001f);
                Assert.IsTrue(lights.Area.Contains(room.Inside.center));
                Assert.Greater(room.Inside.width, 1.8f);
                Assert.Greater(room.Inside.height, 1.8f);
                tried++;
            }
            Assert.Greater(tried, 60);
            BuildingSite site = _empty.Site;
            site.LocalToWorld(-_empty.Inside.center.x, -_empty.Inside.center.y, out double x, out double z);
            Assert.IsNull(HomeRoom.At(_world, new Vector3((float)x, _empty.FloorY, (float)z)), "the hall is nobody's room");
        }

        [Test]
        public void FoundFurnitureStandsInItsRoomTheSameEveryTime()
        {
            int rooms = 0, furnished = 0, beds = 0;
            foreach (HomeRoom room in Rooms(200))
            {
                rooms++;
                List<PlacedFurniture> found = FoundFurniture.In(room), again = FoundFurniture.In(room);
                Assert.AreEqual(found.Count, again.Count);
                if (found.Count > 0) furnished++;
                if (found.Exists(piece => piece.What.IsBed)) beds++;
                for (int i = 0; i < found.Count; i++)
                {
                    Assert.AreSame(found[i].What, again[i].What);
                    Assert.AreEqual(found[i].At, again[i].At);
                    Assert.IsNull(room.WhyNot(found[i], found.Where((_, j) => j != i)), $"{found[i].What.ItemId} in {room.Key}");
                }
            }
            Debug.Log($"corner rooms {rooms}, furnished {furnished}, with a bed {beds}");
            Assert.That(furnished / (float)rooms, Is.InRange(0.4f, 0.8f));
            Assert.Greater(beds, rooms / 50);
        }

        // ---- furniture ----

        [Test]
        public void EveryPieceIsAnItemAndStandsOnTheFloorItIsSaidToTake()
        {
            CollectionAssert.AreEquivalent(FurnitureItems.All.Select(item => item.Id), HomeFurniture.All.Select(piece => piece.ItemId));
            foreach (HomeFurniture piece in HomeFurniture.All)
            {
                Assert.IsTrue(ItemRegistry.TryGet(piece.ItemId, out ItemDefinition item), piece.ItemId);
                Assert.IsEmpty(item.EquipSlot);
                Bounds drawn = FurnitureModel.BoundsOf(piece);
                Assert.That(drawn.min.x, Is.EqualTo(piece.Foot.xMin).Within(0.06f), piece.ItemId);
                Assert.That(drawn.max.x, Is.EqualTo(piece.Foot.xMax).Within(0.06f), piece.ItemId);
                Assert.That(drawn.min.z, Is.EqualTo(piece.Foot.yMin).Within(0.06f), piece.ItemId);
                Assert.That(drawn.max.z, Is.EqualTo(piece.Foot.yMax).Within(0.06f), piece.ItemId);
                Assert.That(drawn.max.y, Is.EqualTo(piece.Height).Within(0.06f), piece.ItemId);
                Assert.AreEqual(FurnitureItems.SlotsOf(piece.ItemId) > 0, FurnitureKit.PartsOf(piece.Kind, piece.Tint).Count > 0,
                    $"{piece.ItemId}: what opens keeps things, and what keeps things opens");
                Assert.LessOrEqual(FurnitureItems.SlotsOf(piece.ItemId), Inventory.StorageSlotCount, "more than the window shows");
            }
        }

        [Test]
        public void ABackGoesToTheWallAndNothingStandsInTheDoorwayOrInAnother()
        {
            HomeFurniture dresser = HomeFurniture.Find("furniture_dresser");
            PlacedFurniture piece = _empty.Settle(dresser, new Vector2(_empty.Inside.center.x, _empty.Inside.yMin + 0.5f), 90.0f, false);
            Assert.AreEqual(_empty.Inside.yMin, piece.At.y, 0.001f);
            Assert.AreEqual(0.0f, piece.Yaw);
            Assert.IsNull(_empty.WhyNot(piece, new PlacedFurniture[0]));
            Assert.IsNotNull(_empty.WhyNot(piece, new[] { piece }), "one in another");
            var rug = new PlacedFurniture(HomeFurniture.Find("furniture_rug"), piece.At + new Vector2(0.0f, 1.2f), 0.0f);
            Assert.IsNull(_empty.WhyNot(rug, new[] { piece }), "a rug under a dresser");
            Assert.IsNull(_empty.WhyNot(piece, new[] { rug }), "a dresser on a rug");
            var crate = new PlacedFurniture(HomeFurniture.Find("furniture_crate"), _empty.Doorway.center, 45.0f);
            Assert.IsNotNull(_empty.WhyNot(crate, new PlacedFurniture[0]), "the doorway is blocked");
            Assert.IsNotNull(_empty.WhyNot(new PlacedFurniture(dresser, _empty.Inside.max, 0.0f), new PlacedFurniture[0]), "through the wall");
            Assert.IsNotNull(_empty.WhyNot(new PlacedFurniture(dresser, new Vector2(float.NaN, 0.0f), 0.0f), new PlacedFurniture[0]), "nowhere");
        }

        [Test]
        public void TurnedPiecesOverlapOnlyWhereTheyReallyDo()
        {
            HomeFurniture crate = HomeFurniture.Find("furniture_crate");
            var still = new PlacedFurniture(crate, Vector2.zero, 0.0f);
            Assert.IsTrue(PlacedFurniture.Overlap(still, new PlacedFurniture(crate, new Vector2(1.1f, 0.0f), 45.0f), 0.0f), "corner into side");
            Assert.IsFalse(PlacedFurniture.Overlap(still, new PlacedFurniture(crate, new Vector2(1.0f, 1.0f), 45.0f), 0.0f), "past the corner");
        }

        // ---- claiming ----

        [Test]
        public void ABedMakesARoomOnesOwnAndNothingElseDoes()
        {
            Assert.IsFalse(Place("furniture_dresser", Me, _empty).Ok, "a dresser claimed it");
            HomeReply bed = Place("furniture_bed", Me, _empty);
            Assert.IsTrue(bed.Ok && bed.Claimed, bed.Text);
            HomeReply dresser = Place("furniture_dresser", Me, _empty, 1);
            Assert.IsTrue(dresser.Ok, dresser.Text);
            Assert.IsFalse(dresser.Claimed);
            Assert.IsFalse(Place("furniture_chair", Other, _empty, 1, 0.1f).Ok, "another player furnished it");
            Assert.IsFalse(Place("furniture_bed", Me, _withBed).Ok, "a second room");
            Assert.AreEqual(2, _book.Of(_world, Me).Pieces.Count);
        }

        [Test]
        public void AFoundBedClaimsTheRoomWithWhatIsInIt()
        {
            List<PlacedFurniture> found = FoundFurniture.In(_withBed);
            int bed = found.FindIndex(piece => piece.What.IsBed), other = found.FindIndex(piece => !piece.What.IsBed);
            Assert.IsFalse(_book.Do(_world, Request(HomeAsk.Claim, _withBed, other), Me, Me).Ok, "claimed by a chair");
            HomeReply taken = _book.Do(_world, Request(HomeAsk.TakeFound, _withBed, other), Other, Other);
            Assert.AreEqual(found[other].What.ItemId, taken.Given.ItemId);
            Assert.IsFalse(_book.Do(_world, Request(HomeAsk.TakeFound, _withBed, other), Me, Me).Ok, "taken twice");
            Assert.IsTrue(_book.Do(_world, Request(HomeAsk.Claim, _withBed, bed), Me, Me).Claimed);
            Assert.AreEqual(found.Count - 1, _book.Of(_world, Me).Pieces.Count);
            Assert.IsFalse(_book.Do(_world, Request(HomeAsk.TakeFound, _withBed, bed), Other, Other).Ok, "the bed taken from under them");
            Assert.IsFalse(_book.Do(_world, Request(HomeAsk.Claim, _withBed, bed), Other, Other).Ok, "claimed twice");
        }

        [Test]
        public void TheBedLeavesLastAndAFullDresserNotAtAll()
        {
            Place("furniture_bed", Me, _empty);
            Place("furniture_dresser", Me, _empty, 1);
            int bed = IdOf("furniture_bed"), dresser = IdOf("furniture_dresser");
            Assert.IsFalse(_book.Do(_world, Request(HomeAsk.TakeUp, _empty, bed), Me, Me).Ok, "the bed left first");
            Assert.IsFalse(_book.Do(_world, Request(HomeAsk.TakeUp, _empty, dresser), Other, Other).Ok, "another player took it");
            HomeRequest put = Request(HomeAsk.Put, _empty, dresser);
            put.Entry = new BagEntry { ItemId = ItemRegistry.TShirt };
            Assert.IsTrue(_book.Do(_world, put, Me, Me).Ok);
            Assert.IsFalse(_book.Do(_world, Request(HomeAsk.TakeUp, _empty, dresser), Me, Me).Ok, "taken up with a shirt in it");
            HomeRequest take = Request(HomeAsk.Take, _empty, dresser);
            take.ItemId = ItemRegistry.TShirt;
            Assert.AreEqual(ItemRegistry.TShirt, _book.Do(_world, take, Me, Me).Given.ItemId);
            Assert.IsTrue(_book.Do(_world, Request(HomeAsk.TakeUp, _empty, dresser), Me, Me).Gives);
            Assert.AreEqual("furniture_bed", _book.Do(_world, Request(HomeAsk.TakeUp, _empty, bed), Me, Me).Given.ItemId);
            Assert.IsNull(_book.Of(_world, Me), "the room is still theirs with nothing in it");
            Assert.IsTrue(Place("furniture_bed", Other, _empty).Claimed, "nobody else can have it after");
        }

        // ---- keeping ----

        [Test]
        public void ThingsKeepTheirStateAndPlainOnesStack()
        {
            var stored = new List<BagEntry>();
            Assert.IsNull(StoredThings.Put(stored, 2, new BagEntry { ItemId = ItemRegistry.PistolAmmo, Count = 30 }));
            Assert.IsNull(StoredThings.Put(stored, 2, new BagEntry { ItemId = ItemRegistry.PistolAmmo, Count = 40 }));
            Assert.IsNull(StoredThings.Put(stored, 2, new BagEntry { ItemId = ItemRegistry.Pistol, HasAmmo = true, Magazine = 7, Reserve = 11 }));
            Assert.AreEqual(2, stored.Count);
            Assert.AreEqual(70, stored[0].Count);
            Assert.AreEqual(7, stored[1].Magazine);
            Assert.IsNotNull(StoredThings.Put(stored, 2, new BagEntry { ItemId = ItemRegistry.TShirt }), "it was full");
            Assert.IsNotNull(StoredThings.Put(stored, 9, new BagEntry { ItemId = "golden_minigun" }));
            Assert.IsNotNull(StoredThings.Put(stored, 9, new BagEntry { ItemId = ItemRegistry.TShirt, Count = 50 }), "fifty shirts in one place");
            Assert.IsNotNull(StoredThings.Put(stored, 9, new BagEntry { ItemId = ItemRegistry.Pistol, HasAmmo = true, Magazine = 5000 }));
        }

        [Test]
        public void TheBagGivesAndTakesWholeStacks()
        {
            var body = new GameObject("Body");
            try
            {
                var bag = body.AddComponent<Inventory>();
                bag.AddItem(ItemRegistry.PistolAmmo, 50);
                BagEntry rounds = bag.TakeStack(0);
                Assert.AreEqual(50, rounds.Count);
                Assert.IsTrue(bag.Storage[0].IsEmpty);
                bag.AddItem(ItemRegistry.PistolAmmo, ItemRegistry.PistolAmmoStack - 10);
                Assert.IsTrue(bag.PutStack(rounds));
                Assert.AreEqual(ItemRegistry.PistolAmmoStack - 10, bag.Storage[0].Count, "more than a stack in one slot");
                Assert.AreEqual(50, bag.Storage[1].Count);
                while (bag.AddItem(ItemRegistry.TShirt, 1))
                {
                }
                Assert.IsFalse(bag.PutStack(new BagEntry { ItemId = ItemRegistry.Pistol }), "into a full bag");
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        // ---- saving ----

        [Test]
        public void HomesAreThereAfterARestartAndAnotherCitysAreLeftAlone()
        {
            new HomeFile(_folder).Save(new List<HomeSave>
            {
                new HomeSave { Seed = _world.Seed + 1, Building = _empty.Key.Building, Floor = _empty.Key.Floor, Room = 1, OwnerId = Other, Pieces = { new HomePiece { ItemId = "furniture_bed" } } },
                // (And one of this very seed's city as an older version of the game laid it out: its building is another one now.)
                new HomeSave { Seed = CitySeed.SavedKey(_world.Seed, CitySeed.PlanRevision - 1), Building = _empty.Key.Building, Floor = _empty.Key.Floor, Room = _empty.Key.Room, OwnerId = Other,
                    Pieces = { new HomePiece { ItemId = "furniture_bed" } } },
            });
            Assert.Greater(CitySeed.PlanRevision, 0, "setup: no older laying-out to have saved under");
            Assert.AreEqual(_world.Seed, CitySeed.SavedKey(_world.Seed, 0), "what was saved before there were revisions is no longer found under its seed");
            Assert.AreNotEqual(CitySeed.SavedKey(_world.Seed, 0), CitySeed.SavedKey(_world.Seed), "this laying-out's homes are kept under the last one's number");
            Assert.IsNull(_book.At(_world, _empty.Key), "a home of another city, or of this one as it was laid out before, is in this one");
            Place("furniture_bed", Me, _empty);
            Place("furniture_dresser", Me, _empty, 1);
            HomeRequest put = Request(HomeAsk.Put, _empty, IdOf("furniture_dresser"));
            put.Entry = new BagEntry { ItemId = ItemRegistry.Pistol, HasAmmo = true, Magazine = 3, Reserve = 9 };
            _book.Do(_world, put, Me, Me);

            _book = Book();
            HomeSave home = _book.Of(_world, Me);
            Assert.AreEqual("me's name", home.OwnerName);
            Assert.AreEqual(2, home.Pieces.Count);
            Assert.AreEqual(3, home.Pieces.Find(piece => piece.ItemId == "furniture_dresser").Stored[0].Magazine);
            Assert.AreEqual(3, new HomeFile(_folder).Load().Count, "the other city's home, or the one of this city as it was laid out before, was lost");
            Assert.IsEmpty(HomeBook.ForOthers(home).Pieces.SelectMany(piece => piece.Stored), "others are told what is kept");
            Assert.IsNotEmpty(home.Pieces.SelectMany(piece => piece.Stored));
        }
    }
}
