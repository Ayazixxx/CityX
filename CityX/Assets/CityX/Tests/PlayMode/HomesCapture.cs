using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.UI;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: rooms and their furniture in the game's city (docs/HOMES.md): found rooms, every piece in a row, a home with the ghost of one more
    /// piece (green, then red), and its storage window. Written to Logs/CityShots/homes-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HomesCapture
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderTheRooms()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            CityScale before = CityScale.Active;
            CityScale.Active = CityScale.Default;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/CityX/Scenes/CityMassing.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            string folder = BuildingShapeCapture.ShotsFolder;
            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            var view = Object.FindFirstObjectByType<HomeFurnitureView>();
            var placer = Object.FindFirstObjectByType<FurniturePlacer>();
            CityWorld world = CurrentWorld.Instance ?? new CityWorld(streamer.WorldSeed);
            BuildingShapeCapture.UseTheScenesAir();
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;
            cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();
            GameObject player = LocalPlayerBody.Find();
            player.GetComponent<PlayerInputReader>().enabled = false;
            var camera = new GameObject("HomesCam").AddComponent<Camera>();
            camera.fieldOfView = 75.0f;
            camera.nearClipPlane = 0.05f;
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            var rooms = new List<HomeRoom>();
            HomeRoom empty = null;
            foreach (BuildingSite site in TestSites.NearSpawn(world, 40))
            {
                HomeRoom room = HomeRoom.Of(site, 1);
                if (room == null || !PowerGrid.IsOn(site)) continue;
                int found = FoundFurniture.In(room).Count;
                if (found > 1 && rooms.Count < 4 && (rooms.Count > 1 || FoundFurniture.In(room).Exists(piece => piece.What.IsBed))) rooms.Add(room);
                if (empty == null && found == 0 && room.Inside.width > 4.5f && room.Inside.height > 4.5f && room.Inside.width < 15.0f && room.Inside.height < 15.0f) empty = room;
                if (rooms.Count == 4 && empty != null) break;
            }
            for (int i = 0; i < rooms.Count; i++)
            {
                GoTo(streamer, rooms[i], player);
                yield return null;
                yield return null;
                view.Look(world, rooms[i].ToWorld(rooms[i].Inside.center));
                Corner(camera, folder, $"homes-found-{i}", rooms[i]);
            }

            GoTo(streamer, empty, player);
            yield return null;
            yield return null;
            var bag = player.GetComponent<Inventory>();
            Place(world, empty, "furniture_bed", 0, empty.DoorOnRight ? 0.75f : 0.25f);
            Place(world, empty, "furniture_dresser", 1, 0.3f);
            Place(world, empty, "furniture_wardrobe", 1, 0.7f);
            Place(world, empty, "furniture_rug", -1, 0.5f);
            view.Look(world, empty.ToWorld(empty.Inside.center));
            Corner(camera, folder, "homes-own", empty);

            bag.AddItem("furniture_sofa", 1);
            Assert.IsTrue(System.Array.Exists(bag.Storage, slot => slot.ItemId == "furniture_sofa"), "no sofa in the bag: " + string.Join(", ", System.Array.ConvertAll(bag.Storage, slot => slot.ItemId)));
            int sofa = System.Array.FindIndex(bag.Storage, slot => slot.ItemId == "furniture_sofa");
            player.transform.position = empty.ToWorld(empty.Inside.center) + Vector3.up * 0.05f;
            Physics.SyncTransforms();
            foreach (bool onBed in new[] { false, true })
            {
                FurniturePlacing.Begin(bag, sofa);
                player.transform.rotation = Quaternion.Euler(0.0f, empty.WorldYaw + (onBed ? 180.0f : empty.DoorOnRight ? -90.0f : 90.0f), 0.0f);
                if (onBed)
                {
                    float bedX = Mathf.Lerp(empty.Inside.xMin, empty.Inside.xMax, empty.DoorOnRight ? 0.75f : 0.25f);
                    player.transform.position = empty.ToWorld(new Vector2(bedX, empty.Inside.yMin + 3.2f)) + Vector3.up * 0.05f;
                    Physics.SyncTransforms();
                }
                player.GetComponent<PlayerInputReader>().YawSource = player.transform;
                placer.Tick(player.transform, false);
                Debug.Log($"homes ghost: {FurniturePlacer.Words}");
                Corner(camera, folder, onBed ? "homes-ghost-bad" : "homes-ghost-good", empty);
            }
            FurniturePlacing.End();

            foreach (string kept in new[] { ItemRegistry.TShirt, ItemRegistry.Pistol, ItemRegistry.SpikeSword, ItemRegistry.Jetpack }) bag.AddItem(kept, 1);
            view.Look(world, empty.ToWorld(empty.Inside.center));
            foreach (HomeThing thing in Object.FindObjectsByType<HomeThing>(FindObjectsSortMode.None))
            {
                if (thing.ItemId != "furniture_dresser" || thing.OwnerId != Homes.Me) continue;
                player.transform.position = thing.transform.TransformPoint(new Vector3(0.0f, 0.05f, 1.8f));
                Physics.SyncTransforms();
                thing.Use(player);
            }
            Assert.IsNotNull(HomeStorage.Current, "the dresser did not open");
            for (int i = 0; i < 2; i++)
            {
                HomeStorage.Current.Pick(true, System.Array.FindIndex(bag.Storage, slot => slot.ItemId == (i == 0 ? ItemRegistry.TShirt : ItemRegistry.Pistol)));
                HomeStorage.Current.Move();
            }
            for (int i = 0; i < 30; i++) yield return null;
            Canvas window = Object.FindFirstObjectByType<StorageWindowView>().GetComponentInChildren<Canvas>();
            window.renderMode = RenderMode.ScreenSpaceCamera;
            window.worldCamera = camera;
            window.planeDistance = 0.3f;
            yield return null;
            Vector3 front = HomeStorage.Current.Thing.TransformPoint(new Vector3(0.8f, 2.2f, 3.0f));
            BuildingShapeCapture.Shoot(camera, folder, "homes-storage", front, HomeStorage.Current.Thing.position + Vector3.up * 0.8f);
            window.enabled = false;
            BuildingShapeCapture.Shoot(camera, folder, "homes-dresser-open", front, HomeStorage.Current.Thing.position + Vector3.up * 0.8f);
            HomeStorage.Close();

            var map = Object.FindFirstObjectByType<MapPanelView>(FindObjectsInactive.Include);
            map.Open();
            player.transform.position += Vector3.right * 60.0f;
            foreach (Transform part in map.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 5;
            Canvas mapCanvas = map.GetComponentInParent<Canvas>(true).rootCanvas;
            mapCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            mapCanvas.worldCamera = camera;
            mapCanvas.planeDistance = 0.3f;
            yield return null;
            CityHaze.Clear();   // a full-screen pass: it lies over a panel shot through a camera
            BuildingShapeCapture.Shoot(camera, folder, "homes-map", new Vector3(0.0f, 900.0f, 0.0f), new Vector3(0.0f, 901.0f, 10.0f));
            map.Close();

            var row = new GameObject("Row").transform;
            for (int i = 0; i < HomeFurniture.All.Length; i++)
            {
                GameObject model = FurnitureModel.Build(row, HomeFurniture.All[i], streamer.StructureMaterial, true, new List<LootContainer>());
                model.transform.position = new Vector3(i % 9 * 3.0f, 900.0f + i / 9 * 3.6f, 0.0f);
            }
            for (int i = 0; i < 3; i++) yield return null;
            CityHaze.Clear();
            camera.fieldOfView = 45.0f;
            BuildingShapeCapture.Shoot(camera, folder, "homes-pieces", new Vector3(12.0f, 909.0f, 22.0f), new Vector3(12.0f, 904.2f, 0.0f));
            Object.Destroy(row.gameObject);
            Object.Destroy(camera.gameObject);
            CityScale.Active = before;
#else
            yield break;
#endif
        }

        private static void GoTo(CityStreamer streamer, HomeRoom room, GameObject player)
        {
            Vector3 middle = room.ToWorld(room.Inside.center);
            streamer.StreamAround(middle, int.MaxValue);
            streamer.Rebuild();
            streamer.StreamAround(middle, int.MaxValue);
            foreach (RoomLightPlan plan in RoomLighting.PlansFor(room.Site))
            {
                if (plan.Key.Equals(room.Key)) RoomLights.Set(plan.Key, true);
            }
            player.transform.position = middle + Vector3.up * 0.05f;
            Physics.SyncTransforms();
        }

        private static void Place(CityWorld world, HomeRoom room, string itemId, int wall, float along)
        {
            float z = wall < 0 ? room.Inside.center.y : wall == 0 ? room.Inside.yMin : room.Inside.yMax;
            PlacedFurniture piece = room.Settle(HomeFurniture.Find(itemId), new Vector2(Mathf.Lerp(room.Inside.xMin, room.Inside.xMax, along), z), wall > 0 ? 180.0f : 0.0f, true);
            HomeReply reply = HomeBook.Shared.Do(world, new HomeRequest
            {
                Ask = HomeAsk.Place, Building = room.Key.Building, Floor = room.Key.Floor, ItemId = itemId, X = piece.At.x, Z = piece.At.y, Yaw = piece.Yaw,
            }, Homes.Me, Homes.MyName);
            Debug.Log($"homes capture: {itemId} {reply.Ok} {reply.Text}");
        }

        private static void Corner(Camera camera, string folder, string name, HomeRoom room)
        {
            Rect inside = room.Inside;
            Vector3 from = room.ToWorld(new Vector2(room.DoorOnRight ? inside.xMin + 0.3f : inside.xMax - 0.3f, inside.yMin + 0.3f)) + Vector3.up * 2.6f;
            Vector3 to = room.ToWorld(new Vector2(inside.center.x, inside.center.y)) + Vector3.up * 0.6f;
            RoomLightDirector.Direct(from);
            BuildingShapeCapture.Shoot(camera, folder, name, from, to);
        }
    }
}
