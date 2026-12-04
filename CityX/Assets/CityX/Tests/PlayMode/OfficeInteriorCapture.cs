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
    /// Not a test: the inside of an office tower in the game's city (docs/BUILDING_TYPES.md, step 4): an open floor of desks, a meeting
    /// room, the break room, the washroom, a director's office on the top floor and the reception on the ground floor, furnished as found
    /// and lit by its own lights (the tower is given power and every switch is flipped). Written to Logs/CityShots/offices-*.png.
    /// Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class OfficeInteriorCapture
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderAnOfficeTower()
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
            var camera = new GameObject("OfficesCam").AddComponent<Camera>();
            camera.fieldOfView = 75.0f;
            camera.nearClipPlane = 0.05f;
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            // A tower of a middling size with an open floor, a meeting room, a break room and a washroom on its typical floor.
            BuildingSite site = BuildingSite.None;
            InteriorPlan plan = null;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 60))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior != null && interior.Programme == FloorProgramme.OpenOffices && interior.FloorCount >= 5 && interior.FloorCount <= 30
                    && candidate.Params.Width * candidate.Params.Depth < 2600.0f
                    && interior.Typical.Rooms.Exists(room => room.Type == RoomType.OpenOffice && room.Area.width * room.Area.height > 120.0f)
                    && interior.Typical.Rooms.Exists(room => room.Type == RoomType.MeetingRoom)
                    && interior.Typical.Rooms.Exists(room => room.Type == RoomType.BreakRoom)
                    && interior.Typical.Rooms.Exists(room => room.Type == RoomType.Washroom))
                {
                    site = candidate;
                    plan = interior;
                    break;
                }
            }
            Assert.IsNotNull(plan, "no office tower with an open floor near the spawn");
            Debug.Log($"offices capture: building {site.Id}, {site.Params.Width:0.#} x {site.Params.Depth:0.#} m, {plan.FloorCount} storeys, at ({site.CentreX:0}, {site.CentreZ:0})");

            PowerGrid.Restore(site.Id);
            int top = plan.FloorCount - 1;
            foreach (int storey in new[] { 0, 1, top })
            {
                foreach (RoomLightPlan lights in RoomLighting.PlansFor(site, storey)) RoomLights.Set(lights.Key, true);
            }
            foreach (RoomLightPlan lights in RoomLighting.PlansFor(site)) RoomLights.Set(lights.Key, true);
            var furniture = Object.FindFirstObjectByType<HomeFurnitureView>();
            StoreyDetailStreamer storeys = StoreyDetailStreamer.Of(streamer);

            int floor = 1;
            System.Func<Vector2, float, Vector3> at = (p, above) =>
                TestSites.At(site, site.CentreX + p.x, site.BaseHeight + floor * plan.Storey + above, site.CentreZ + p.y);
            void Shoot(string name, Vector3 from, Vector3 lookAt)
            {
                furniture.Look(world, new Vector3(from.x, from.y - 2.0f, from.z));
                RoomLightDirector.Direct(from);
                BuildingShapeCapture.Shoot(camera, folder, name, from, lookAt);
            }
            IEnumerator GoTo(int storey)
            {
                floor = storey;
                Vector3 middle = at(Vector2.zero, 1.0f);
                streamer.StreamAround(middle, int.MaxValue);
                storeys.BuildAround(middle);
                player.transform.position = at(Vector2.zero, 0.05f);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
            }

            Vector3 first = at(Vector2.zero, 1.0f);
            streamer.StreamAround(first, int.MaxValue);
            streamer.Rebuild();
            yield return GoTo(1);
            ApartmentInteriorCapture.ShootRoom(Shoot, "offices-1-open-floor", site, plan, 1, RoomType.OpenOffice, at);
            ApartmentInteriorCapture.ShootRoom(Shoot, "offices-2-meeting-room", site, plan, 1, RoomType.MeetingRoom, at);
            ApartmentInteriorCapture.ShootRoom(Shoot, "offices-3-break-room", site, plan, 1, RoomType.BreakRoom, at);
            ApartmentInteriorCapture.ShootRoom(Shoot, "offices-4-washroom", site, plan, 1, RoomType.Washroom, at);
            yield return GoTo(top);
            ApartmentInteriorCapture.ShootRoom(Shoot, "offices-5-directors-office", site, plan, top, RoomType.Office, at);
            yield return GoTo(0);
            ApartmentInteriorCapture.ShootRoom(Shoot, "offices-6-reception", site, plan, 0, RoomType.EntranceHall, at);

            Object.Destroy(camera.gameObject);
            PowerGrid.Reset();
            RoomLights.Clear();
            CityScale.Active = before;
#else
            yield break;
#endif
        }
    }
}
