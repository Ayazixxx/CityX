using System.Collections;
using CityX.Character;
using CityX.View;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the sky hub in the real city (docs/SKY_HUB.md), to Logs/CityShots/skyhub-*.png: from the street at the spawn looking up, from far off
    /// across the city, from above, and on the island: across it and over its edge. Explicit; run by name with -Graphics:
    /// ./tools/unity_tests.ps1 -Platform PlayMode -Graphics -Filter CityX.Tests.SkyHubCapture
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class SkyHubCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        [UnityTest]
        public IEnumerator RenderTheHub()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            CityScale saved = CityScale.Active;
            CityScale.Active = CityScale.Default;   // the game's own city
            Time.captureFramerate = 60;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            BuildingShapeCapture.UseTheScenesAir();
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            if (cycle != null)
            {
                cycle.Running = false;
                cycle.TimeOfDay = SkyCycle.DaySeconds * 0.42f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            }
            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            Assert.IsNotNull(streamer, "no streamer in the real scene");
            for (int i = 0; i < 10; i++) yield return null;
            var vitals = Object.FindFirstObjectByType<PlayerVitals>();
            vitals.GetComponent<PlayerInputReader>().enabled = false;
            SkyHubPlan hub = streamer.World.Plan.SkyHub;
            Assert.IsTrue(hub.Found, "this world has no hub");
            Assert.IsNotNull(streamer.SkyHub, "no hub in the scene -- rebuild the scene");
            Assert.IsNotNull(streamer.SkyHub.Built, "the hub was not built");
            Debug.Log($"CityX sky hub: middle ({hub.CentreX:F1}, {hub.CentreZ:F1}), top {hub.IslandTop:F1}");

            Camera scene = Camera.main;
            if (scene != null) scene.enabled = false;
            var camera = new GameObject("HubCam").AddComponent<Camera>();
            camera.fieldOfView = 50.0f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 3000.0f;
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            var viewer = new GameObject("HubViewer");
            streamer.Viewer = viewer.transform;

            Vector3 centre = new Vector3((float)hub.CentreX, (float)hub.GroundHeight, (float)hub.CentreZ);
            Assert.IsTrue(streamer.World.Plan.TryFindSpawn(out double sx, out double sz), "the world has no start");
            Vector3 spawn = new Vector3((float)sx, (float)hub.GroundHeight + 1.6f, (float)sz);
            Vector3 islandTop = centre + Vector3.up * (float)SkyHubPlan.IslandHeight;
            Vector3 outside = (spawn - centre).normalized;
            outside.y = 0.0f;

            // The city round the spawn first, so it is there behind everything from the ground.
            yield return Streamed(streamer, viewer, spawn, 2500);
            Shoot(camera, "skyhub-1-up-from-the-spawn", spawn, centre + Vector3.up * 1100.0f);
            Shoot(camera, "skyhub-2-under-the-island", centre + Vector3.up * 2.0f + outside * 40.0f, islandTop - Vector3.up * 200.0f);
            Shoot(camera, "skyhub-3-whole-from-afar", centre + outside * 2100.0f + Vector3.up * 900.0f, centre + Vector3.up * 1300.0f);
            Shoot(camera, "skyhub-4-whole-from-high-up", centre + outside * 1400.0f + new Vector3(outside.z, 0.0f, -outside.x) * 700.0f + Vector3.up * 2300.0f, centre + Vector3.up * 1300.0f);

            // On the island, where the tutorial's ending sets the player down.
            yield return Streamed(streamer, viewer, islandTop, 300);
            Shoot(camera, "skyhub-5-arriving-in-the-middle", islandTop + Vector3.up * 2.2f, islandTop + outside * 200.0f + Vector3.up * 2.0f);
            Shoot(camera, "skyhub-6-across-the-island", islandTop + outside * 250.0f + Vector3.up * 2.2f, islandTop + Vector3.up * 2.0f);
            Shoot(camera, "skyhub-7-over-the-edge", islandTop + outside * 299.0f + Vector3.up * 3.0f, islandTop + outside * 700.0f - Vector3.up * 1200.0f);

            streamer.Viewer = null;
            CityScale.Active = saved;
            Object.Destroy(camera.gameObject);
            Object.Destroy(viewer);
            if (scene != null) scene.enabled = true;
#else
            yield break;
#endif
        }

        /// <summary>Moves the viewer and lets the city stream in round it, by the clock.</summary>
        private static IEnumerator Streamed(CityStreamer streamer, GameObject viewer, Vector3 at, int frames)
        {
            viewer.transform.position = at;
            float until = Time.realtimeSinceStartup + 40.0f;
            for (int i = 0; i < frames && Time.realtimeSinceStartup < until; i++)
            {
                yield return null;
            }
        }

        private static void Shoot(Camera camera, string name, Vector3 from, Vector3 at)
        {
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, from, at);
        }
    }
}
