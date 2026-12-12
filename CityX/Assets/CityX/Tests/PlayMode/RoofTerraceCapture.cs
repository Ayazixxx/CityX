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
    /// Not a test: the roof terraces (World/Buildings/RoofTerrace) in the game's own city -- one roof of each kind (a garden, a fire lounge, a pool
    /// lounge, a green roof) and one on a setback under a tower, each from over its corner and from a body's eye on the roof, by day, and
    /// the ones with power again by night -- to Logs/CityShots/roof-terrace-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class RoofTerraceCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        private CityScale _scaleBefore;

        [SetUp]
        public void SetUp()
        {
            _scaleBefore = CityScale.Active;
        }

        [TearDown]
        public void TearDown()
        {
            CityScale.Active = _scaleBefore;
        }

        [UnityTest]
        public IEnumerator RenderTheRoofTerraces()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(directory);
            CityScale.Active = CityScale.Default;   // the city that is played
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            var world = new CityWorld(streamer.WorldSeed);
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            BuildingShapeCapture.UseTheScenesAir();

            var cameraObject = new GameObject("TerraceCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 55.0f;
            camera.farClipPlane = 1500.0f;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            var viewer = new GameObject("TerraceViewer");
            streamer.Viewer = viewer.transform;

            (string name, RoofTerraceKind kind, bool setback)[] wanted =
            {
                ("garden", RoofTerraceKind.Garden, false), ("fire", RoofTerraceKind.FireLounge, false), ("pool", RoofTerraceKind.PoolLounge, false),
                ("green", RoofTerraceKind.GreenRoof, false), ("setback", RoofTerraceKind.None, true),
            };
            foreach ((string name, RoofTerraceKind kind, bool setback) in wanted)
            {
                // A wide roof of the kind, with power when there is one (its fire and pool glow), not too high to see the street from.
                BuildingSite site = default;
                bool found = false;
                for (int pass = 0; pass < 3 && !found; pass++)
                {
                    foreach (BuildingSite s in TestSites.NearSpawn(world, 40))
                    {
                        RoofTerraceKind k = RoofTerraces.KindFor(s);
                        if (k == RoofTerraceKind.None || k == RoofTerraceKind.GreenRoof && setback || !setback && k != kind || s.HasRoofObstacle != setback)
                        {
                            continue;
                        }
                        // A setback's terrace is the widest strip of roof beside the tower: one wide enough to be furnished.
                        if (setback && Strip(s).height < RoofTerraces.LeastShort + 2.0f)
                        {
                            continue;
                        }
                        float least = pass == 0 ? 16.0f : 11.0f;
                        if (Mathf.Min(s.Params.Width, s.Params.Depth) < least || Mathf.Max(s.Params.Width, s.Params.Depth) < least + 6.0f)
                        {
                            continue;
                        }
                        if (pass < 2 && !PowerGrid.IsOn(s))
                        {
                            continue;
                        }
                        site = s;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    Debug.Log($"CityX roof terrace capture: no {name} roof near the spawn");
                    continue;
                }
                site.LocalToWorld(0.0, 0.0, out double wx, out double wz);
                var middle = new Vector3((float)wx, site.Top, (float)wz);
                Vector3 front = CityMeshBuilder.WallNormal(site, WindowGrid.Wall.North);
                Vector3 side = Vector3.Cross(Vector3.up, front);
                float wide = Mathf.Max(site.Params.Width, site.Params.Depth);

                viewer.transform.position = middle;
                streamer.Rebuild();
                streamer.StreamAround(middle, int.MaxValue);
                float waited = 0.0f;
                while (waited < 25.0f && !Physics.Raycast(middle + Vector3.up * 30.0f, Vector3.down, 40.0f, ~0, QueryTriggerInteraction.Ignore))
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.5f);

                Vector3 over = middle + (front * site.Params.Depth + side * site.Params.Width).normalized * (wide * 0.75f + 5.0f) + Vector3.up * (wide * 0.45f + 5.0f);
                Vector3 eye = middle + front * (site.Params.Depth * 0.5f - 2.0f) + side * (site.Params.Width * 0.5f - 2.0f) + Vector3.up * 2.6f;
                Vector3 across = middle - front * (site.Params.Depth * 0.2f) - side * (site.Params.Width * 0.2f) + Vector3.up * 1.2f;
                if (setback)
                {
                    // The strip beside the tower, from out past the roof's edge above it and from one end of it.
                    Rect strip = Strip(site);
                    Vector3 at = middle + side * strip.x + front * strip.y;
                    Vector3 outward = (side * strip.x + front * strip.y).normalized;
                    Vector3 alongIt = Vector3.Cross(Vector3.up, outward);
                    over = at + outward * (strip.height * 0.5f + 9.0f) + alongIt * (strip.width * 0.25f) + Vector3.up * 11.0f;
                    middle = at;
                    eye = at - alongIt * (strip.width * 0.5f - 2.0f) + Vector3.up * 2.6f;
                    across = at + alongIt * (strip.width * 0.2f) + Vector3.up * 1.2f;
                }
                foreach (bool night in new[] { false, true })
                {
                    if (night && !PowerGrid.IsOn(site))
                    {
                        continue;
                    }
                    if (cycle != null)
                    {
                        cycle.Running = false;
                        cycle.TimeOfDay = night ? SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f : SkyCycle.DaySeconds * 0.42f;
                        cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
                        DynamicGI.UpdateEnvironment();
                    }
                    yield return null;
                    string when = night ? "night" : "day";
                    BuildingShapeCapture.Shoot(camera, directory, $"roof-terrace-{name}-over-{when}", over, middle + Vector3.up * 1.0f);
                    BuildingShapeCapture.Shoot(camera, directory, $"roof-terrace-{name}-eye-{when}", eye, across);
                }
                Debug.Log($"CityX roof terrace capture: {name}: building {site.Id} {site.Zone} {RoofTerraces.KindFor(site)} " +
                    $"{site.Params.Width:F0} x {site.Params.Depth:F0} x {site.Params.Height:F0} m, powered {PowerGrid.IsOn(site)}, setback {site.HasRoofObstacle}");
            }
            Object.Destroy(cameraObject);
            Object.Destroy(viewer);
#else
            yield break;
#endif
        }

        /// <summary>
        /// The widest strip of a roof beside the block standing on it: its middle (x, y: in the roof's frame, off the roof's middle), its
        /// length (width) and how wide it is across (height).
        /// </summary>
        private static Rect Strip(BuildingSite site)
        {
            float hx = site.Params.Width * 0.5f, hz = site.Params.Depth * 0.5f;
            Rect best = new Rect(0.0f, (hz + site.ObstacleZ1) * 0.5f, site.Params.Width, hz - site.ObstacleZ1);          // before it
            Rect back = new Rect(0.0f, (-hz + site.ObstacleZ0) * 0.5f, site.Params.Width, site.ObstacleZ0 + hz);
            Rect right = new Rect((hx + site.ObstacleX1) * 0.5f, 0.0f, site.Params.Depth, hx - site.ObstacleX1);
            Rect left = new Rect((-hx + site.ObstacleX0) * 0.5f, 0.0f, site.Params.Depth, site.ObstacleX0 + hx);
            foreach (Rect strip in new[] { back, right, left })
            {
                if (strip.width * strip.height > best.width * best.height)
                {
                    best = strip;
                }
            }
            return best;
        }
    }
}
