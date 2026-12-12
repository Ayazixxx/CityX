using System.Collections;
using System.Collections.Generic;
using System.IO;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: a furnished flat seen through its windows from outside (StoreyFurnitureView; owner, 2026-12-11: "instead of furniture
    /// just appearing in a room that was seemingly empty before breaking the window and entering"), with nothing drawn from afar and with
    /// it (Logs/CityShots/farfurniture-*-before.png, -after.png; CITYX_SHOT_TAG names the set); and the same room from just outside its window as it is drawn from afar
    /// and as its own pieces stand in it, which should be one picture: how far apart the two are is logged. Explicit; needs -Graphics.
    /// docs/HOMES.md, "Seen from the street".
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class StoreyFurnitureCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const float EyeHeight = 2.3f;

        /// <summary>How many buildings are pictured.</summary>
        private const int Buildings = 2;

        /// <summary>How much of the day it is, to the glass (DayNightCycle sets it): 0 shows the windows as they are by night, clear at any distance.</summary>
        private static readonly int Daylight = Shader.PropertyToID("_CityXDaylight");

        private Camera _camera;
        private StoreyDetailStreamer _storeys;
        private StoreyFurnitureView _far;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderFurnitureSeenFromOutside()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            Scene before = SceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath(ScenePath));
            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            CityWorld world = streamer.World;
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;
            // Everything near a picture is made where the picture is taken from, not round the player standing at the spawn.
            _storeys = streamer.GetComponent<StoreyDetailStreamer>();
            _storeys.enabled = false;
            _far = streamer.GetComponent<StoreyFurnitureView>();
            _far.enabled = false;
            var pieces = streamer.GetComponent<HomeFurnitureView>();
            pieces.enabled = false;
            BuildingShapeCapture.UseTheScenesAir();

            var cameraObject = new GameObject("FurnitureCam");
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = ThirdPersonCamera.DefaultFieldOfView;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 800.0f;
            _camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            float noon = SkyCycle.DaySeconds * 0.5f;
            cycle.TimeOfDay = noon;
            cycle.Apply(SkyCycle.At(noon));
            DynamicGI.UpdateEnvironment();
            for (int i = 0; i < 20; i++) yield return null;

            // Furnished flats with a window wall nothing stands in front of, on the ground and on the first floor up.
            string tag = System.Environment.GetEnvironmentVariable("CITYX_SHOT_TAG");
            string prefix = string.IsNullOrEmpty(tag) ? "farfurniture" : $"farfurniture-{tag}";
            var homes = new List<HomeRoom>();
            int taken = 0;
            foreach (BuildingSite site in TestSites.NearSpawn(world, 24))
            {
                InteriorPlan interior = InteriorPlan.For(site);
                if (interior == null || interior.FloorCount < 3 || taken >= Buildings)
                {
                    continue;
                }
                Vector3 centre = Local(site, 0.0f, site.BaseHeight, 0.0f);
                streamer.StreamAround(centre, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(centre, int.MaxValue);
                for (int i = 0; i < 10; i++) yield return null;
                Physics.SyncTransforms();
                bool any = false;
                for (int floor = 0; floor < 2; floor++)
                {
                    homes.Clear();
                    HomeRoom.OnStorey(site, floor, homes);
                    foreach (HomeRoom home in homes)
                    {
                        if (!home.Claimable || FoundFurniture.In(home).Count < 8 || !WindowWall(site, home, out Vector2 window, out Vector2 outward))
                        {
                            continue;
                        }
                        Vector3 At(float out_, float up) => Local(site, window.x + outward.x * out_, home.FloorY + up, window.y + outward.y * out_);
                        Vector3 street = Local(site, window.x + outward.x * 15.0f, site.BaseHeight + EyeHeight, window.y + outward.y * 15.0f);
                        Vector3 level = At(9.0f, EyeHeight), close = At(2.2f, EyeHeight), into = At(-3.5f, 1.3f);
                        if (Physics.Linecast(street, At(0.6f, EyeHeight), ~0, QueryTriggerInteraction.Ignore) || Physics.CheckSphere(street, 1.0f)
                            || Physics.CheckSphere(level, 1.0f))
                        {
                            continue;
                        }
                        string name = $"{prefix}-{taken}-floor{floor}";
                        _storeys.BuildAround(street);
                        // (A frame after anything is dropped: what is destroyed is still drawn until its frame ends.)
                        foreach ((string from, Vector3 eye) in new[] { ("street", street), ("level", level) })
                        {
                            _far.Clear();
                            yield return null;
                            Shot($"{name}-{from}-before", eye, into);
                            _far.BuildAround(street);
                            Shot($"{name}-{from}-after", eye, into);
                        }
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        _far.BuildAround(street);
                        double look = watch.Elapsed.TotalMilliseconds;
                        _far.Clear();
                        watch.Restart();
                        _far.BuildAround(street);
                        Debug.Log($"CityX far furniture: {name} from the street, {_far.ShownCount} storeys of {_far.TrianglesDrawn()} triangles drawn from afar; "
                            + $"{watch.Elapsed.TotalMilliseconds / Mathf.Max(1, _far.ShownCount):0.00} ms a storey to make again, {look:0.00} ms a look round.");
                        yield return null;

                        // The glass by day from further off than a room is made at all (everything made as the game would have it from
                        // there): clear at any distance, as it was, and one way. And from the room, looking out: clear.
                        var alongWall = new Vector2(-outward.y, outward.x);
                        foreach ((float away, float aside) in new[] { (50.0f, 0.0f), (44.0f, 26.0f), (44.0f, -26.0f), (26.0f, 44.0f), (26.0f, -44.0f) })
                        {
                            Vector3 off = Local(site, window.x + outward.x * away + alongWall.x * aside, site.BaseHeight + EyeHeight,
                                window.y + outward.y * away + alongWall.y * aside);
                            if (Physics.CheckSphere(off, 1.0f) || Physics.Linecast(off, At(0.6f, EyeHeight), ~0, QueryTriggerInteraction.Ignore))
                            {
                                continue;
                            }
                            _storeys.BuildAround(off);
                            _far.BuildAround(off);
                            yield return null;
                            Shader.SetGlobalFloat(Daylight, 0.0f);
                            Shot($"{name}-glass-away-clear", off, into);
                            Shader.SetGlobalFloat(Daylight, 1.0f);
                            Shot($"{name}-glass-away-one-way", off, into);
                            break;
                        }
                        _storeys.BuildAround(street);
                        _far.BuildAround(street);
                        yield return null;
                        Shot($"{name}-glass-from-the-room", At(-4.0f, EyeHeight), At(30.0f, EyeHeight));

                        // The same room as it is drawn from afar and as its own pieces stand in it: one picture, if the change of hands is not to show.
                        Shot($"{name}-close-from-afar", close, into);
                        pieces.Look(world, home.ToWorld(home.Inside.center));
                        _far.BuildAround(street);
                        Assert.IsTrue(pieces.Shows(home.Key), "the flat's own pieces were not stood");
                        Shot($"{name}-close-own-pieces", close, into);
                        pieces.Look(world, centre + Vector3.up * 4000.0f);   // no room's own pieces stand
                        yield return null;
                        Debug.Log($"CityX far furniture: {name} from afar against its own pieces: "
                            + Difference($"{name}-close-from-afar", $"{name}-close-own-pieces"));
                        any = true;
                        break;
                    }
                }
                if (any) taken++;
            }
            Assert.Greater(taken, 0, "no furnished flat with a clear window wall near the spawn");

            Object.Destroy(cameraObject);
            SceneManager.SetActiveScene(before);
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(ScenePath));
#else
            yield break;
#endif
        }

        /// <summary>
        /// Where a flat meets one of its building's outer walls: the middle of that stretch of the wall and the way out of it, in the
        /// building's frame. The widest stretch it has.
        /// </summary>
        private static bool WindowWall(BuildingSite site, HomeRoom home, out Vector2 window, out Vector2 outward)
        {
            float halfX = site.Params.Width * 0.5f, halfZ = site.Params.Depth * 0.5f, widest = 3.0f;
            window = outward = Vector2.zero;
            foreach (RoomShell room in home.Rooms)
            {
                if (room.Type != RoomType.LivingRoom && room.Type != RoomType.Bedroom)
                {
                    continue;
                }
                Rect area = room.Inside;
                if (area.yMax > halfZ - 0.8f && area.width > widest) { widest = area.width; window = new Vector2(area.center.x, halfZ); outward = Vector2.up; }
                if (area.yMin < -halfZ + 0.8f && area.width > widest) { widest = area.width; window = new Vector2(area.center.x, -halfZ); outward = Vector2.down; }
                if (area.xMax > halfX - 0.8f && area.height > widest) { widest = area.height; window = new Vector2(halfX, area.center.y); outward = Vector2.right; }
                if (area.xMin < -halfX + 0.8f && area.height > widest) { widest = area.height; window = new Vector2(-halfX, area.center.y); outward = Vector2.left; }
            }
            return outward != Vector2.zero;
        }

        private void Shot(string name, Vector3 from, Vector3 to)
        {
            RoomLightDirector.Direct(from);
            _camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from, Vector3.up));
            BuildingShapeCapture.Shoot(_camera, BuildingShapeCapture.ShotsFolder, name, from, to);
        }

        /// <summary>How far apart two pictures are: the mean difference of a pixel's channels out of 255, and the share of pixels over a few levels apart.</summary>
        private static string Difference(string first, string second)
        {
            var a = new Texture2D(2, 2);
            var b = new Texture2D(2, 2);
            a.LoadImage(File.ReadAllBytes(Path.Combine(BuildingShapeCapture.ShotsFolder, first + ".png")));
            b.LoadImage(File.ReadAllBytes(Path.Combine(BuildingShapeCapture.ShotsFolder, second + ".png")));
            Color32[] pa = a.GetPixels32(), pb = b.GetPixels32();
            long sum = 0;
            int over = 0;
            for (int i = 0; i < pa.Length; i++)
            {
                int d = Mathf.Abs(pa[i].r - pb[i].r) + Mathf.Abs(pa[i].g - pb[i].g) + Mathf.Abs(pa[i].b - pb[i].b);
                sum += d;
                if (d > 24) over++;
            }
            Object.Destroy(a);
            Object.Destroy(b);
            return $"mean {sum / (3.0 * pa.Length):0.00} of 255 a channel, {100.0 * over / pa.Length:0.00}% of pixels more than 8 levels apart";
        }

        private static Vector3 Local(BuildingSite site, float x, float y, float z)
        {
            site.LocalToWorld(x, z, out double wx, out double wz);
            return new Vector3((float)wx, y, (float)wz);
        }
    }
}
