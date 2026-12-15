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
            // A tower of a middling size with an open floor, a meeting room, a break room and a washroom on its typical floor.
            yield return Render("offices", "OfficesCam",
                (candidate, interior) => interior.Programme == FloorProgramme.OpenOffices && interior.FloorCount >= 5 && interior.FloorCount <= 30
                    && candidate.Params.Width * candidate.Params.Depth < 2600.0f
                    && interior.Typical.Rooms.Exists(room => room.Type == RoomType.OpenOffice && room.Area.width * room.Area.height > 120.0f)
                    && interior.Typical.Rooms.Exists(room => room.Type == RoomType.MeetingRoom)
                    && interior.Typical.Rooms.Exists(room => room.Type == RoomType.BreakRoom)
                    && interior.Typical.Rooms.Exists(room => room.Type == RoomType.Washroom),
                (Typical, RoomType.OpenOffice, "1-open-floor"), (Typical, RoomType.MeetingRoom, "2-meeting-room"), (Typical, RoomType.BreakRoom, "3-break-room"),
                (Typical, RoomType.Washroom, "4-washroom"), (Top, RoomType.Office, "5-directors-office"), (Ground, RoomType.EntranceHall, "6-reception"));
        }

        /// <summary>Which storey a picture is taken on.</summary>
        internal const int Ground = 0, Typical = 1, Top = -1;

        /// <summary>
        /// Pictures of the rooms of the first building near the spawn that is <paramref name="wanted"/>: given power, every switch
        /// flipped, each room of <paramref name="shots"/> (storey, type, the picture's name after <paramref name="prefix"/>) from inside its door.
        /// </summary>
        internal static IEnumerator Render(string prefix, string cameraName, System.Func<BuildingSite, InteriorPlan, bool> wanted,
            params (int Storey, RoomType Type, string Name)[] shots) => RenderLit(prefix, cameraName, wanted, Afternoon, null, shots);

        /// <summary>The time of day the rooms are seen at: in daylight, and in the dead of night (their lamps alone).</summary>
        internal const float Afternoon = SkyCycle.DaySeconds * 0.45f, Night = SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f;

        /// <summary>The same at a time of day, with the switches flipped only of the rooms whose kind is <paramref name="lit"/> (null: all).</summary>
        internal static IEnumerator RenderLit(string prefix, string cameraName, System.Func<BuildingSite, InteriorPlan, bool> wanted, float time,
            System.Predicate<RoomType> lit, params (int Storey, RoomType Type, string Name)[] shots)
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
            cycle.TimeOfDay = time;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();
            GameObject player = LocalPlayerBody.Find();
            player.GetComponent<PlayerInputReader>().enabled = false;
            var camera = new GameObject(cameraName).AddComponent<Camera>();
            camera.fieldOfView = 75.0f;
            camera.nearClipPlane = 0.05f;
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            BuildingSite site = BuildingSite.None;
            InteriorPlan plan = null;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 60))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior != null && wanted(candidate, interior))
                {
                    site = candidate;
                    plan = interior;
                    break;
                }
            }
            Assert.IsNotNull(plan, $"{prefix}: no such building near the spawn");
            Debug.Log($"{prefix} capture: building {site.Id}, {site.Params.Width:0.#} x {site.Params.Depth:0.#} m, {plan.FloorCount} storeys, at ({site.CentreX:0}, {site.CentreZ:0})");

            PowerGrid.Restore(site.Id);
            int top = plan.FloorCount - 1;
            foreach (int storey in new[] { 0, 1, top })
            {
                FloorPlan rooms = plan.Floor(storey);
                for (int index = 0; index < rooms.Rooms.Count; index++)
                {
                    if (lit == null || lit(rooms.Rooms[index].Type))
                    {
                        RoomLights.Set(new RoomKey(site.Id, storey, InteriorPlan.RoomNumber(index)), true);
                    }
                }
            }
            if (lit == null)
            {
                foreach (RoomLightPlan lights in RoomLighting.PlansFor(site)) RoomLights.Set(lights.Key, true);
            }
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
            int standing = int.MinValue;
            foreach ((int storey, RoomType type, string name) in shots)
            {
                int on = storey == Top ? top : Mathf.Min(storey, top);
                if (on != standing)
                {
                    standing = on;
                    yield return GoTo(on);
                }
                ApartmentInteriorCapture.ShootRoom(Shoot, $"{prefix}-{name}", site, plan, on, type, at);
            }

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
