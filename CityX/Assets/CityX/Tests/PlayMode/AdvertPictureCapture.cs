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
    /// Not a test: a roof billboard that carries the PHIZZ advert (AdvertArt, BillboardPosters) in the game's city, from the street
    /// before it and from close by on its own roof's level, by day and by night (on a building given power, so a floodlit one glows).
    /// Written to Logs/CityShots/advert-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class AdvertPictureCapture
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderABoardWithThePhizzAdvert()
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
            GameObject player = LocalPlayerBody.Find();
            player.GetComponent<PlayerInputReader>().enabled = false;
            var camera = new GameObject("AdvertCam").AddComponent<Camera>();
            camera.fieldOfView = 55.0f;
            camera.farClipPlane = 2000.0f;
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            // The biggest floodlit board with a picture near the spawn.
            BuildingSite site = default;
            RoofBillboard board = default;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 80))
            {
                RoofBillboard b = RoofBillboards.For(candidate);
                if (b.Poster != 0 && b.Floodlit && candidate.Params.Height < 40.0f && (!board.Exists || b.Width * b.Height > board.Width * board.Height))
                {
                    site = candidate;
                    board = b;
                }
            }
            Assert.IsTrue(board.Exists, "no floodlit board with a picture near the spawn");
            PowerGrid.Restore(site.Id);
            float roof = site.BaseHeight + site.Params.Height;
            Vector3 outward = CityMeshBuilder.WallNormal(site, WindowGrid.Wall.North);
            Vector3 face = TestSites.At(site, site.CentreX, roof, site.CentreZ)
                + Quaternion.Euler(0.0f, CityMeshBuilder.YawDegreesOf(site), 0.0f) * RoofBillboards.FaceMiddle(site, board);
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            player.transform.position = face + outward * 30.0f - Vector3.up * (face.y - site.BaseHeight - 0.3f);
            streamer.StreamAround(face, int.MaxValue);
            streamer.Rebuild();
            streamer.StreamAround(face, int.MaxValue);
            Physics.SyncTransforms();
            var posters = BillboardPosters.Of(streamer);
            for (int pass = 0; pass < 2; pass++)
            {
                bool night = pass == 1;
                cycle.TimeOfDay = night ? SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f : SkyCycle.DaySeconds * 0.45f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
                DynamicGI.UpdateEnvironment();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                posters.Look(face, night);
                string when = night ? "night" : "day";
                BuildingShapeCapture.Shoot(camera, folder, $"advert-1-board-from-the-street-{when}", face + outward * 34.0f + side * 9.0f - Vector3.up * (face.y - site.BaseHeight - 2.2f), face);
                BuildingShapeCapture.Shoot(camera, folder, $"advert-2-board-close-{when}", face + outward * (board.Width * 0.95f) + Vector3.up * 0.5f, face);
            }
            Object.Destroy(camera.gameObject);
            PowerGrid.Reset();
            CityScale.Active = before;
#else
            yield break;
#endif
        }
    }
}
