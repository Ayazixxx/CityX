using System.Collections;
using System.Collections.Generic;
using System.IO;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.UI;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>One player making a room their own (docs/HOMES.md): a bed put down with the ghost, a dresser filled through its window, emptied and taken up.</summary>
    public sealed class HomesPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private CityWorld _before, _world;

        [SetUp]
        public void SetUp()
        {
            _before = CurrentWorld.Instance;
            CurrentWorld.Instance = _world = new CityWorld(CitySeed.Default);
            StartOver();
        }

        [TearDown]
        public void TearDown()
        {
            FurniturePlacing.End();
            HomeStorage.Close();
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            StartOver();
            CurrentWorld.Instance = _before;
        }

        private static void StartOver()
        {
            string file = Path.Combine(LocalServer.Database.Root, "homes.json");
            if (File.Exists(file)) File.Delete(file);
            HomeBook.Shared.BeCopy(true);   // (drops what it knew)
            HomeBook.Shared.BeCopy(false);
            TakenFurniture.Shared.Clear();
        }

        private T Make<T>(string name) where T : Component
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made.AddComponent<T>();
        }

        /// <summary>An empty room with space for two pieces across from each other.</summary>
        internal static HomeRoom EmptyRoom(CityWorld world)
        {
            for (int id = 0; id < world.BuildingCount; id++)
            {
                HomeRoom room = HomeRoom.Of(world.Plan.Buildings[id], 1);
                if (room != null && room.Inside.width > 5.0f && room.Inside.height > 5.0f && FoundFurniture.In(room).Count == 0) return room;
            }
            Assert.Fail("no empty corner room");
            return null;
        }

        /// <summary>Stands 2 m from the back (or the far) wall, looking at it.</summary>
        private static void StandBefore(Transform body, HomeRoom room, bool backWall)
        {
            float x = Mathf.Lerp(room.Inside.xMin, room.Inside.xMax, room.DoorOnRight ? 0.3f : 0.7f);
            float wall = backWall ? room.Inside.yMin : room.Inside.yMax;
            Vector3 feet = room.ToWorld(new Vector2(x, wall + (backWall ? 2.0f : -2.0f)));
            body.SetPositionAndRotation(feet, Quaternion.LookRotation(room.ToWorld(new Vector2(x, wall)) - feet));
        }

        private static void PutDown(Inventory bag, FurniturePlacer placer, string itemId)
        {
            int slot = System.Array.FindIndex(bag.Storage, s => s.ItemId == itemId);
            Assert.IsTrue(FurniturePlacing.Begin(bag, slot), itemId);
            placer.Tick(bag.transform, false);
            Assert.That(FurniturePlacer.Words, Does.StartWith("[E] Put down"));
            placer.Tick(bag.transform, true);
            Assert.IsFalse(FurniturePlacing.Active, "still in hand");
        }

        private static HomeThing Shown(string itemId)
        {
            foreach (HomeThing thing in Object.FindObjectsByType<HomeThing>(FindObjectsSortMode.None))
            {
                if (thing.ItemId == itemId && thing.OwnerId == Homes.Me) return thing;   // (the rooms near it have found ones)
            }
            return null;
        }

        [UnityTest]
        public IEnumerator ABedClaimsARoomAndADresserKeepsAShirt()
        {
            HomeRoom room = EmptyRoom(_world);
            var bag = Make<Inventory>("Body");
            var placer = Make<FurniturePlacer>("Placer");
            var view = Make<HomeFurnitureView>("View");
            var window = Make<StorageWindowView>("Window");
            bool claimed = false;
            void OnClaimed() => claimed = true;
            Homes.RoomClaimed += OnClaimed;
            bag.AddItem("furniture_bed", 1);
            bag.AddItem("furniture_dresser", 1);
            bag.AddItem(ItemRegistry.TShirt, 1);

            StandBefore(bag.transform, room, true);
            PutDown(bag, placer, "furniture_bed");
            Homes.RoomClaimed -= OnClaimed;
            Assert.IsTrue(claimed, "nothing was said of the room being claimed");
            Assert.IsFalse(bag.HasItem("furniture_bed"));
            Assert.AreEqual(room.Key, HomeBook.KeyOf(Homes.Mine));

            StandBefore(bag.transform, room, false);
            PutDown(bag, placer, "furniture_dresser");
            view.Look(_world, bag.transform.position);
            yield return null;
            Assert.IsNotNull(Shown("furniture_bed"), "the bed is not seen");
            HomeThing dresser = Shown("furniture_dresser");
            Assert.IsNotNull(dresser, "the dresser is not seen");
            Assert.Less(Vector3.Distance(dresser.transform.position, room.ToWorld(new Vector2(room.ToLocal(dresser.transform.position).x, room.Inside.yMax))), 0.05f, "not against the wall");

            dresser.Use(bag.gameObject);
            yield return null;
            Assert.IsTrue(window.Showing);
            int shirt = System.Array.FindIndex(bag.Storage, s => s.ItemId == ItemRegistry.TShirt);
            HomeStorage.Current.Pick(true, shirt);
            HomeStorage.Current.Move();
            Assert.IsFalse(bag.HasItem(ItemRegistry.TShirt));
            Assert.AreEqual(1, HomeStorage.Current.Stored.Count);
            HomeStorage.Close();
            yield return null;
            Assert.IsFalse(window.Showing);

            dresser.Hold(bag.gameObject);
            Assert.IsFalse(bag.HasItem("furniture_dresser"), "taken up with a shirt in it");
            dresser.Use(bag.gameObject);
            HomeStorage.Current.Pick(false, 0);
            HomeStorage.Current.Move();
            Assert.IsTrue(bag.HasItem(ItemRegistry.TShirt), "the shirt did not come back");
            bag.transform.position += Vector3.up * 20.0f;
            yield return null;
            Assert.IsNull(HomeStorage.Current, "still open from far off");
            dresser.Hold(bag.gameObject);
            Assert.IsTrue(bag.HasItem("furniture_dresser"));
            view.Look(_world, room.ToWorld(room.Inside.center));
            yield return null;
            Assert.IsNull(Shown("furniture_dresser"), "still seen after it was taken up");
            Assert.IsNotNull(Homes.Mine, "the room went with the dresser");
        }

        [UnityTest]
        public IEnumerator OutOfARoomTheFurnitureStaysInTheBag()
        {
            var bag = Make<Inventory>("Body");
            var placer = Make<FurniturePlacer>("Placer");
            HomeRoom room = EmptyRoom(_world);
            bag.transform.position = room.ToWorld(-room.Inside.center);   // the hall
            bag.AddItem("furniture_bed", 1);
            Assert.IsTrue(FurniturePlacing.Begin(bag, 0));
            placer.Tick(bag.transform, true);
            Assert.IsTrue(FurniturePlacing.Active);
            Assert.That(FurniturePlacer.Words, Does.StartWith("Go into"));
            Assert.IsTrue(bag.HasItem("furniture_bed"));
            Assert.IsNull(Homes.Mine);
            yield return null;
        }
    }
}
