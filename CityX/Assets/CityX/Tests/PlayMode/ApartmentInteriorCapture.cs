using System.Collections;
using System.Collections.Generic;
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
    /// a kitchen, a bathroom, the entrance hall, and the back wall's balconies from outside (its plan from above is tools/floorplan's to
    /// draw), furnished as found and lit by its own lights (the block is given power and every switch is flipped). Written to
    /// Logs/CityShots/flats-*.png. Explicit; needs -Graphics.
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

            // A block of a few storeys with balconies and a handful of flats a floor, near the spawn.
            BuildingSite site = BuildingSite.None;
            InteriorPlan plan = null;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 40))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior != null && interior.FloorCount >= 4 && interior.FloorCount <= 12 && interior.Typical.Flats.Count >= 4
                    && interior.Typical.Flats.Count <= 12 && interior.Typical.Balconies.Count > 0 && interior.HasLift
                    && interior.Typical.Flats.Exists(flat => flat.Bedrooms > 0) && interior.Typical.Rooms.Exists(room => room.Type == RoomType.Kitchen))
                {
                    site = candidate;
                    plan = interior;
                    break;
                }
            }
            Assert.IsNotNull(plan, "no block of flats with balconies near the spawn");
            Debug.Log($"flats capture: building {site.Id}, {site.Params.Width:0.#} x {site.Params.Depth:0.#} m, {plan.FloorCount} storeys, "
                + $"{plan.Typical.Flats.Count} flats a floor, at ({site.CentreX:0}, {site.CentreZ:0})");

            // Lit: the block has power, and every switch of its lower storeys is on.
            PowerGrid.Restore(site.Id);
            for (int storey = 0; storey < 3; storey++)
            {
                foreach (RoomLightPlan lights in RoomLighting.PlansFor(site, storey)) RoomLights.Set(lights.Key, true);
            }
            foreach (RoomLightPlan lights in RoomLighting.PlansFor(site)) RoomLights.Set(lights.Key, true);
            var furniture = Object.FindFirstObjectByType<HomeFurnitureView>();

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
            void Shoot(string name, Vector3 from, Vector3 lookAt)
            {
                furniture.Look(world, new Vector3(from.x, from.y - 2.0f, from.z));
                RoomLightDirector.Direct(from);
                BuildingShapeCapture.Shoot(camera, folder, name, from, lookAt);
            }
            Shoot("flats-1-corridor", At(end, 2.4f), At(far, 1.6f));

            ShootRoom(Shoot, "flats-2-living-room", site, plan, Floor, RoomType.LivingRoom, At);
            ShootRoom(Shoot, "flats-3-bedroom", site, plan, Floor, RoomType.Bedroom, At);
            ShootRoom(Shoot, "flats-4-kitchen", site, plan, Floor, RoomType.Kitchen, At);
            ShootRoom(Shoot, "flats-7-bathroom", site, plan, Floor, RoomType.Bathroom, At);

            // The living room again by night: its own lamps are all the light there is.
            cycle.TimeOfDay = 0.0f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();
            ShootRoom(Shoot, "flats-8-living-room-night", site, plan, Floor, RoomType.LivingRoom, At);
            ShootRoom(Shoot, "flats-9-bedroom-night", site, plan, Floor, RoomType.Bedroom, At);
            cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();

            // The entrance hall, from just inside the street door.
            storeys.BuildAround(TestSites.At(site, site.CentreX, site.BaseHeight + 1.0, site.CentreZ));
            float hz = site.Params.Depth * 0.5f;
            Vector3 door = TestSites.At(site, site.CentreX, site.BaseHeight + 2.4, site.CentreZ + hz - 0.8);
            Shoot("flats-5-entrance", door, TestSites.At(site, site.CentreX, site.BaseHeight + 1.6, site.CentreZ));

            // The back wall and its balconies, from outside.
            camera.fieldOfView = 60.0f;
            Vector3 back = TestSites.At(site, site.CentreX + site.Params.Width * 0.35, site.BaseHeight + plan.Storey * 2.2, site.CentreZ - hz - 16.0);
            BuildingShapeCapture.Shoot(camera, folder, "flats-6-balconies", back, TestSites.At(site, site.CentreX, site.BaseHeight + plan.Storey * 2.0, site.CentreZ - hz));

            Object.Destroy(camera.gameObject);
            PowerGrid.Reset();
            RoomLights.Clear();
            CityScale.Active = before;
#else
            yield break;
#endif
        }

        /// <summary>The room of a type on a floor with the most in it, from the corner of it with the least in the way toward the opposite one.</summary>
        private static void ShootRoom(System.Action<string, Vector3, Vector3> shoot, string name, BuildingSite site, InteriorPlan plan, int storey, RoomType type,
            System.Func<Vector2, float, Vector3> at)
        {
            FloorPlan floor = plan.Floor(storey);
            RoomShell best = null;
            List<PlacedFurniture> inBest = null;
            for (int index = 0; index < floor.Rooms.Count; index++)
            {
                if (floor.Rooms[index].Type != type)
                {
                    continue;
                }
                RoomShell room = RoomShell.Of(site, plan, storey, index);
                List<PlacedFurniture> found = RoomFurnishing.In(room, plan);
                if (best == null || found.Count > inBest.Count)
                {
                    best = room;
                    inBest = found;
                }
            }
            if (best == null)
            {
                return;
            }
            Rect area = best.Inside;
            Vector2 from = area.min, to = area.max;
            float clearest = -1.0f;
            for (int corner = 0; corner < 4; corner++)
            {
                var here = new Vector2(corner % 2 == 0 ? area.xMin + 0.45f : area.xMax - 0.45f, corner < 2 ? area.yMin + 0.45f : area.yMax - 0.45f);
                float nearest = float.MaxValue;
                foreach (PlacedFurniture piece in inBest)
                {
                    if (!piece.What.Flat) nearest = Mathf.Min(nearest, Vector2.Distance(piece.Middle, here) - piece.Reach.magnitude);
                }
                if (nearest > clearest)
                {
                    clearest = nearest;
                    from = here;
                    to = new Vector2(area.xMin + area.xMax - here.x, area.yMin + area.yMax - here.y);
                }
            }
            Debug.Log($"flats capture: {name}: room {best.Index}, {area.width:0.#} x {area.height:0.#} m, {inBest.Count} pieces");
            shoot(name, at(from, 2.5f), at(to, 1.0f));
        }
    }
}
