using System.Collections;
using CityX.Character;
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
    /// Not a test: the inside of a block of flats in the game's city (docs/BUILDING_TYPES.md, step 3): its corridor, a living room, a bedroom,
    /// a kitchen, the entrance hall, and the back wall's balconies from outside (its plan from above is tools/floorplan's to draw). Written to
    /// Logs/CityShots/flats-*.png. A lamp is carried with the camera indoors (rooms have no lights of their own yet). Explicit; needs
    /// -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class ApartmentInteriorCapture
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderABlockOfFlats()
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
            CityWorld world = CurrentWorld.Instance ?? new CityWorld(streamer.WorldSeed);
            BuildingShapeCapture.UseTheScenesAir();
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;
            cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();
            GameObject player = LocalPlayerBody.Find();
            player.GetComponent<PlayerInputReader>().enabled = false;
            var camera = new GameObject("FlatsCam").AddComponent<Camera>();
            camera.fieldOfView = 75.0f;
            camera.nearClipPlane = 0.05f;
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            var lamp = new GameObject("FlatsLamp").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 30.0f;
            lamp.intensity = 40.0f;
            lamp.transform.SetParent(camera.transform, false);

            // A block of a few storeys with balconies and a handful of flats a floor, near the spawn.
            BuildingSite site = BuildingSite.None;
            InteriorPlan plan = null;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 40))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior != null && interior.FloorCount >= 4 && interior.FloorCount <= 12 && interior.Typical.Flats.Count >= 4
                    && interior.Typical.Flats.Count <= 12 && interior.Typical.Balconies.Count > 0 && interior.HasLift)
                {
                    site = candidate;
                    plan = interior;
                    break;
                }
            }
            Assert.IsNotNull(plan, "no block of flats with balconies near the spawn");
            Debug.Log($"flats capture: building {site.Id}, {site.Params.Width:0.#} x {site.Params.Depth:0.#} m, {plan.FloorCount} storeys, "
                + $"{plan.Typical.Flats.Count} flats a floor, at ({site.CentreX:0}, {site.CentreZ:0})");

            const int Floor = 1;
            float floorY = site.BaseHeight + Floor * plan.Storey;
            Vector3 At(Vector2 p, float above) => TestSites.At(site, site.CentreX + p.x, floorY + above, site.CentreZ + p.y);
            Vector3 middle = At(Vector2.zero, 1.0f);
            streamer.StreamAround(middle, int.MaxValue);
            streamer.Rebuild();
            streamer.StreamAround(middle, int.MaxValue);
            StoreyDetailStreamer storeys = StoreyDetailStreamer.Of(streamer);
            storeys.BuildAround(middle);
            player.transform.position = At(Vector2.zero, 0.05f);
            Physics.SyncTransforms();
            for (int i = 0; i < 3; i++) yield return null;
            CityHaze.Clear();

            FloorPlan floor = plan.Floor(Floor);
            PlannedRoom corridor = floor.Rooms.Find(room => room.Type == RoomType.Corridor);
            bool alongX = corridor.Area.width >= corridor.Area.height;
            Vector2 end = alongX ? new Vector2(corridor.Area.xMin + 0.6f, corridor.Area.center.y) : new Vector2(corridor.Area.center.x, corridor.Area.yMin + 0.6f);
            Vector2 far = alongX ? new Vector2(corridor.Area.xMax, corridor.Area.center.y) : new Vector2(corridor.Area.center.x, corridor.Area.yMax);
            BuildingShapeCapture.Shoot(camera, folder, "flats-1-corridor", At(end, 2.4f), At(far, 1.6f));

            ShootRoom(camera, folder, "flats-2-living-room", floor, RoomType.LivingRoom, At);
            ShootRoom(camera, folder, "flats-3-bedroom", floor, RoomType.Bedroom, At);
            ShootRoom(camera, folder, "flats-4-kitchen", floor, RoomType.Kitchen, At);

            // The entrance hall, from just inside the street door.
            storeys.BuildAround(TestSites.At(site, site.CentreX, site.BaseHeight + 1.0, site.CentreZ));
            float hz = site.Params.Depth * 0.5f;
            Vector3 door = TestSites.At(site, site.CentreX, site.BaseHeight + 2.4, site.CentreZ + hz - 0.8);
            BuildingShapeCapture.Shoot(camera, folder, "flats-5-entrance", door, TestSites.At(site, site.CentreX, site.BaseHeight + 1.6, site.CentreZ));

            // The back wall and its balconies, from outside.
            lamp.gameObject.SetActive(false);
            camera.fieldOfView = 60.0f;
            Vector3 back = TestSites.At(site, site.CentreX + site.Params.Width * 0.35, site.BaseHeight + plan.Storey * 2.2, site.CentreZ - hz - 16.0);
            BuildingShapeCapture.Shoot(camera, folder, "flats-6-balconies", back, TestSites.At(site, site.CentreX, site.BaseHeight + plan.Storey * 2.0, site.CentreZ - hz));

            Object.Destroy(camera.gameObject);
            CityScale.Active = before;
#else
            yield break;
#endif
        }

        /// <summary>The first room of a type on a floor, from one of its corners toward the opposite one.</summary>
        private static void ShootRoom(Camera camera, string folder, string name, FloorPlan floor, RoomType type, System.Func<Vector2, float, Vector3> at)
        {
            int index = floor.Rooms.FindIndex(room => room.Type == type);
            if (index < 0)
            {
                return;
            }
            Rect area = floor.Rooms[index].Area;
            BuildingShapeCapture.Shoot(camera, folder, name, at(new Vector2(area.xMin + 0.4f, area.yMin + 0.4f), 2.5f),
                at(new Vector2(area.xMax - 0.5f, area.yMax - 0.5f), 1.0f));
        }
    }
}
