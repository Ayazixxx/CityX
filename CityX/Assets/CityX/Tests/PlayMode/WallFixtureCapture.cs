using System.Collections;
using System.Collections.Generic;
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
    /// Not a test: what hangs on the service walls nearest the spawn in the game's own city (World/Buildings/WallFixtures: pipes, ducts, lamps, meter
    /// cabinets): along each wall by day, square on from across its yard or alley, and along it after dark for the lamps, to
    /// Logs/CityShots/walls-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class WallFixtureCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        private CityScale _scaleBefore;
        private PlanWorld _plan;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CityScale.Active = _scaleBefore;
            yield break;
        }

        private Vector3 World(Vec2 p, double over) => new Vector3((float)p.X, (float)(_plan.GroundHeight(p.X, p.Y) + over), (float)p.Y);

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RenderTheAlleysWalls()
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
            var world = new CityWorld(streamer.WorldSeed);
            _plan = world.Plan;
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            BuildingShapeCapture.UseTheScenesAir();
            void Hour(float share)   // a share of the day; negative: the night
            {
                if (cycle == null) return;
                cycle.Running = false;
                cycle.TimeOfDay = share < 0.0f ? SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f : SkyCycle.DaySeconds * share;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            }
            Hour(0.45f);
            RenderSettings.fog = false;
            var cameraObject = new GameObject("WallsCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 62.0f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 2500.0f;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            Transform viewer = new GameObject("WallsViewer").transform;
            streamer.Viewer = viewer;
            _plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);

            // The walls with the most on them, nearest the spawn first: along each from its end, square on from across its yard or alley, and
            // along it again after dark.
            var walls = new List<(BuildingSite site, WindowGrid.Wall wall, int count, double away)>();
            foreach (BuildingSite site in TestSites.NearSpawn(world, 10))
            {
                // (With power and two lamps lit or more: the night's shots are of walls that have light to show.)
                if (!PowerGrid.IsOn(site)) continue;
                var perWall = new Dictionary<WindowGrid.Wall, int>();
                var litOn = new Dictionary<WindowGrid.Wall, int>();
                foreach (WallFixture f in WallFixtures.For(world, site))
                {
                    perWall.TryGetValue(f.Wall, out int n);
                    perWall[f.Wall] = n + 1;
                    litOn.TryGetValue(f.Wall, out int l);
                    litOn[f.Wall] = l + (f.Kind == WallFixtureKind.Lamp && f.Lit ? 1 : 0);
                }
                foreach (KeyValuePair<WindowGrid.Wall, int> pair in perWall)
                {
                    if (pair.Value >= 4 && litOn[pair.Key] >= 2) walls.Add((site, pair.Key, pair.Value, (new Vec2(site.CentreX, site.CentreZ) - spawn).Length));
                }
            }
            walls.Sort((p, q) => p.away.CompareTo(q.away));
            int shot = 0;
            foreach ((BuildingSite site, WindowGrid.Wall wall, int count, double away) in walls)
            {
                if (shot >= 4) break;
                float half = WallFixtures.HalfOf(site, wall);
                // Room to stand back from it: the open ground before the wall's middle, up to 12 m.
                double room = 2.0;
                while (room < 12.0 && _plan.BuildingAt(WallFixtures.WorldAt(site, wall, 0.0, room + 1.0).X, WallFixtures.WorldAt(site, wall, 0.0, room + 1.0).Y, 0.5) < 0) room += 1.0;
                if (room < 3.5) continue;
                viewer.position = World(WallFixtures.WorldAt(site, wall, 0.0, 2.0), 0.0);
                streamer.Rebuild();
                streamer.StreamAround(viewer.position, int.MaxValue);
                yield return new WaitForSecondsRealtime(2.0f);
                double back = System.Math.Min(room - 1.0, 2.6);
                Vector3 eye = World(WallFixtures.WorldAt(site, wall, -half - 1.5, back), 2.4), ahead = World(WallFixtures.WorldAt(site, wall, half * 0.4, 0.3), 4.5);
                BuildingShapeCapture.Shoot(camera, directory, $"walls-{shot}-along", eye, ahead);
                BuildingShapeCapture.Shoot(camera, directory, $"walls-{shot}-face", World(WallFixtures.WorldAt(site, wall, half * 0.3, room - 0.8), 2.4), World(WallFixtures.WorldAt(site, wall, -half * 0.2, 0.0), 5.5));
                // After dark, with the real light lent to the lamps nearest the eye (the street's and the walls').
                Hour(-1.0f);
                StreetLampDirector.Direct(eye);
                WallLampDirector.Direct(eye);
                yield return null;
                BuildingShapeCapture.Shoot(camera, directory, $"walls-{shot}-night", eye, ahead);
                BuildingShapeCapture.Shoot(camera, directory, $"walls-{shot}-night-face", World(WallFixtures.WorldAt(site, wall, half * 0.3, room - 0.8), 2.4), World(WallFixtures.WorldAt(site, wall, -half * 0.2, 0.0), 5.5));
                Hour(0.45f);
                StreetLampDirector.Direct(eye);
                WallLampDirector.Direct(eye);
                yield return null;
                Debug.Log($"CityX wall capture {shot}: building {site.Id} ({site.Zone}), its {wall} wall, {count} things on it, {room:F0} m of room before it, {away:F0} m from the spawn");
                shot++;
            }
            Assert.Greater(shot, 0, "no dressed wall near the spawn to look at");
            Object.Destroy(cameraObject);
            Object.Destroy(viewer.gameObject);
#else
            yield break;
#endif
        }
    }
}
