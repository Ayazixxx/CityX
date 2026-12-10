using System.Collections;
using CityX.Character;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The city's wall and ground textures as they are played (owner, 2026-12-09: "improve upon the textures of the city make them look
    /// cooler look at half life textures keep that early 2000s game look"): a street both ways, the nearest wall from four metres, the
    /// pavement and the road underfoot, and the city from over the roofs. The pictures are named with CITYX_SHOT_TAG, so one set of
    /// textures can be laid beside another. Explicit: run alone with -Graphics.
    /// </summary>
    [Explicit]
    public sealed class CityTextureCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        [UnityTest]
        public IEnumerator RenderTheCitysTextures()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            var vitals = Object.FindFirstObjectByType<PlayerVitals>();
            var locomotion = vitals.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 400 && !locomotion.IsGrounded; i++) yield return null;
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;
            cycle.TimeOfDay = SkyCycle.DaySeconds * 0.42f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            BuildingShapeCapture.UseTheScenesAir();
            foreach (MobSpawner spawner in Object.FindObjectsByType<MobSpawner>(FindObjectsSortMode.None))
            {
                spawner.Spawning = false;
            }
            for (int i = 0; i < 120; i++) yield return null;

            var cameraObject = new GameObject("TextureCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 50.0f;   // the game's own
            camera.farClipPlane = 1500.0f;
            camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            string tag = System.Environment.GetEnvironmentVariable("CITYX_SHOT_TAG");
            string name = string.IsNullOrEmpty(tag) ? "city-textures" : $"city-textures-{tag}";
            Transform player = vitals.transform;
            Vector3 eye = player.position + Vector3.up * 2.4f, ahead = player.forward;
            string folder = BuildingShapeCapture.ShotsFolder;
            BuildingShapeCapture.Shoot(camera, folder, name + "-street", eye - ahead * 6.0f, eye + ahead * 40.0f);
            BuildingShapeCapture.Shoot(camera, folder, name + "-street-back", eye + ahead * 6.0f, eye - ahead * 40.0f + Vector3.up * 4.0f);
            BuildingShapeCapture.Shoot(camera, folder, name + "-underfoot", eye + Vector3.up * 2.0f, player.position + ahead * 7.0f);
            BuildingShapeCapture.Shoot(camera, folder, name + "-roofs", eye + Vector3.up * 70.0f - ahead * 40.0f, eye + ahead * 80.0f);

            // The nearest walls: whatever of the world a level line from the eye meets, round the compass, the four nearest of them.
            var walls = new System.Collections.Generic.List<RaycastHit>();
            for (int i = 0; i < 16; i++)
            {
                Vector3 way = Quaternion.Euler(0.0f, i * 22.5f, 0.0f) * Vector3.forward;
                if (Physics.Raycast(eye + Vector3.up, way, out RaycastHit hit, 120.0f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.2f
                    && hit.collider.attachedRigidbody == null && hit.distance > 5.0f)
                {
                    walls.Add(hit);
                }
            }
            walls.Sort((a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < walls.Count && i < 4; i++)
            {
                Vector3 at = walls[i].point, off = walls[i].normal;
                Vector3 along = Vector3.Cross(Vector3.up, off);
                BuildingShapeCapture.Shoot(camera, folder, $"{name}-wall-{i}", at + off * 4.5f + along * 2.5f + Vector3.up * 0.5f, at + Vector3.up * 0.8f);
                BuildingShapeCapture.Shoot(camera, folder, $"{name}-wall-{i}-far", at + off * 16.0f + along * 8.0f + Vector3.up * 1.0f, at + Vector3.up * 5.0f);
            }
            Object.Destroy(cameraObject);
#endif
            yield return null;
        }
    }
}
