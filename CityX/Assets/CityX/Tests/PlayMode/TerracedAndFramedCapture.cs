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
    /// Not a test: the two shapes of 2026-12-10 in the game's own city (docs/BUILDING_SHAPES.md) -- a terraced block (stone stages stepping
    /// back from one end under a glass box) and a framed one (a dark slab, a white block, a low glass wing) -- each rebuilt alone high above the
    /// city (BuildingShapeCapture's studio: a camera in a street of towers sees the next tower), from before it, behind it and above, to Logs/CityShots/shape-terraced-*.png and shape-framed-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class TerracedAndFramedCapture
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
        public IEnumerator RenderTheTerracedAndTheFramedBlocks()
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
            RenderSettings.fog = false;   // (no haze between a studio's camera and its building)
            if (cycle != null)
            {
                cycle.Running = false;
                cycle.TimeOfDay = SkyCycle.DaySeconds * 0.42f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            }

            var cameraObject = new GameObject("ShapeCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 55.0f;
            camera.farClipPlane = 2000.0f;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            foreach ((string name, int facade) in new[] { ("terraced", FacadeKinds.StoneGrid), ("framed", FacadeKinds.WhiteFrame) })
            {
                int shot = 0;
                foreach (BuildingSite site in TestSites.NearSpawn(world, 40))
                {
                    // The block on the street: a terraced one's first stage, a framed one's main block.
                    if (!site.Exists || site.Params.FacadeIndex != facade || site.OnRoof)
                    {
                        continue;
                    }
                    GameObject alone = BuildingShapeCapture.BuildAlone(world, streamer, site.Id, new Vector3(0.0f, 3000.0f, 0.0f), out float top, out float size);
                    var mid = new Vector3(0.0f, 3000.0f + top * 0.5f, 0.0f);
                    Vector3 front = CityMeshBuilder.WallNormal(site, WindowGrid.Wall.North);
                    Vector3 side = Vector3.Cross(Vector3.up, front);
                    yield return null;
                    BuildingShapeCapture.Shoot(camera, directory, $"shape-{name}-{shot}-front", mid + (front + side * 0.7f).normalized * size * 2.2f + Vector3.up * size * 0.45f, mid);
                    BuildingShapeCapture.Shoot(camera, directory, $"shape-{name}-{shot}-other", mid + (front - side * 0.8f).normalized * size * 2.2f + Vector3.up * size * 0.3f, mid);
                    BuildingShapeCapture.Shoot(camera, directory, $"shape-{name}-{shot}-back", mid + (-front + side * 0.6f).normalized * size * 2.2f + Vector3.up * size * 0.8f, mid);
                    Object.Destroy(alone);
                    Debug.Log($"CityX shape capture: {name} {shot}: building {site.Id} {site.Zone} {site.Params.Width:F0} x {site.Params.Depth:F0} x {site.Params.Height:F0} m");
                    if (++shot >= 3)
                    {
                        break;
                    }
                }
                if (shot == 0)
                {
                    Debug.Log($"CityX shape capture: no {name} block near the spawn");
                }
            }
            Object.Destroy(cameraObject);
#else
            yield break;
#endif
        }
    }
}
