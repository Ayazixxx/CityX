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
    /// Not a test: the car parks of the blocks' grounds nearest the spawn in the game's own city (BlockGrounds.CarParks.cs; owner, 2026-12-01:
    /// "make it so parking spots cant overlap with eachother. and make it so they have to have a entrance that connects to a street"): each
    /// from the road at its drive, and from over it, to Logs/CityShots/carpark-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class CarParkCapture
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
        public IEnumerator RenderTheCarParks()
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
            if (cycle != null)
            {
                cycle.Running = false;
                cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            }
            RenderSettings.fog = false;
            var cameraObject = new GameObject("CarParkCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 62.0f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 2500.0f;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            Transform viewer = new GameObject("CarParkViewer").transform;
            streamer.Viewer = viewer;
            plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            Vector3 World(Vec2 p, double over) => new Vector3((float)p.X, (float)(plan.GroundHeight(p.X, p.Y) + over), (float)p.Y);

            var found = new System.Collections.Generic.List<(GroundPatch patch, CarParkEntrance way, double away)>();
            for (int b = 0; b < plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = plan.Data.Blocks[b];
                if (block.Outer == null || (PlanMath.Centroid(block.Outer) - spawn).Length > 900.0) continue;
                foreach (GroundPatch patch in BlockGrounds.For(plan, b))
                {
                    if (patch.Bays.Count < 10) continue;
                    foreach (CarParkEntrance way in patch.Entrances)
                    {
                        if (way.OntoStreet) found.Add((patch, way, (way.Middle - spawn).Length));
                    }
                }
            }
            found.Sort((p, q) => p.away.CompareTo(q.away));
            int shot = 0;
            foreach ((GroundPatch patch, CarParkEntrance way, double away) in found)
            {
                if (shot >= 4) break;
                viewer.position = World(way.Middle, 0.0);
                streamer.Rebuild();
                streamer.StreamAround(viewer.position, int.MaxValue);
                yield return new WaitForSecondsRealtime(2.0f);
                Vec2 road = way.Middle + way.Out * (way.KerbOut + 4.0);
                BuildingShapeCapture.Shoot(camera, directory, $"carpark-{shot}-road", World(road + way.Out.Perp * 3.0, 2.2), World(way.Middle - way.Out * 8.0, 0.5));
                BuildingShapeCapture.Shoot(camera, directory, $"carpark-{shot}-drive", World(way.Middle + way.Out * (way.KerbOut * 0.5) + way.Out.Perp * 5.0, 1.6), World(way.Middle + way.Out * (way.KerbOut * 0.5) - way.Out.Perp * 2.0, 0.0));
                Vec2 middle = PlanMath.Centroid(patch.Poly);
                BuildingShapeCapture.Shoot(camera, directory, $"carpark-{shot}-above", World(way.Middle + way.Out * 14.0, 28.0), World(middle, 0.0));
                Debug.Log($"CityX car park capture {shot}: {patch.Bays.Count} bays, {patch.Entrances.Count} way(s), {away:F0} m from the spawn");
                shot++;
            }
            Assert.Greater(shot, 0, "no car park with a drive onto a street near the spawn");
            Object.Destroy(cameraObject);
            Object.Destroy(viewer.gameObject);
#else
            yield break;
#endif
        }
    }
}
