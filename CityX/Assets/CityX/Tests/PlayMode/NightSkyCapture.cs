using System.Collections;
using System.IO;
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
    /// Not a test: the night sky over the game's own city (owner, 2026-12-01: "make the sky a blue black gradient like this instead of just
    /// dark"; SkyCycle.DomeHorizonNight). From the street looking up between the towers, from high over the roofs looking at the horizon, and
    /// straight up, at midnight and at the end of dusk, to Logs/CityShots/nightsky-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class NightSkyCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        private CityScale _scaleBefore;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CityScale.Active = _scaleBefore;
            yield break;
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RenderTheNightSky() => Render("nightsky",
            ("midnight", SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.5f), ("late-dusk", SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.06f));

        /// <summary>The day's sky over the same city (owner, 2026-12-15: "make it like the real world blue sky"); CITYX_SHOT_TAG names the set.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RenderTheDaySky() => Render("daysky" + (System.Environment.GetEnvironmentVariable("CITYX_SHOT_TAG") ?? ""),
            ("noon", SkyCycle.DaySeconds * 0.5f), ("morning", SkyCycle.DaySeconds * 0.2f), ("sunset", SkyCycle.DaySeconds * 0.97f));

        private IEnumerator Render(string prefix, params (string name, float seconds)[] times)
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            _scaleBefore = CityScale.Active;
            CityScale.Active = CityScale.Default;
            Time.captureFramerate = 60;
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(directory);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            PlanWorld plan = new CityWorld(streamer.WorldSeed).Plan;
            BuildingShapeCapture.UseTheScenesAir();
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;

            var cameraObject = new GameObject("NightSkyCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 60.0f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2500.0f;
            camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vector3((float)sx, (float)plan.GroundHeight(sx, sz), (float)sz);
            Transform viewer = new GameObject("NightSkyViewer").transform;
            viewer.position = spawn;
            streamer.Viewer = viewer;
            streamer.Rebuild();
            streamer.StreamAround(spawn, int.MaxValue);
            yield return new WaitForSecondsRealtime(3.0f);

            // Along the street out of the spawn junction: the longest road from it.
            Vector3 along = Vector3.forward;
            foreach (EdgeGeometry g in plan.Geometry.Edges)
            {
                if (g == null || !g.Edge.Alive) continue;
                if ((g.A - new Vec2(sx, sz)).Length < 30.0)
                {
                    along = new Vector3((float)g.Dir.X, 0.0f, (float)g.Dir.Y);
                    break;
                }
            }
            Vector3 street = spawn + Vector3.up * 2.4f;
            Vector3 high = spawn + Vector3.up * 320.0f;   // over the roofs: the far city against the horizon

            foreach ((string name, float seconds) in times)
            {
                cycle.TimeOfDay = seconds;
                cycle.Apply(SkyCycle.At(seconds));
                DynamicGI.UpdateEnvironment();
                StreetLampDirector.Direct(street);
                WallLampDirector.Direct(street);
                yield return null;
                yield return null;
                BuildingShapeCapture.Shoot(camera, directory, $"{prefix}-{name}-street", street, street + along * 30.0f + Vector3.up * 14.0f);
                BuildingShapeCapture.Shoot(camera, directory, $"{prefix}-{name}-horizon", high, high + along * 400.0f - Vector3.up * 20.0f);
                BuildingShapeCapture.Shoot(camera, directory, $"{prefix}-{name}-up", street, street + along * 8.0f + Vector3.up * 20.0f);
            }
            Object.Destroy(cameraObject);
            Object.Destroy(viewer.gameObject);
#else
            yield break;
#endif
        }
    }
}
