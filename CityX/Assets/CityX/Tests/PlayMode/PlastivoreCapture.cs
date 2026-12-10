using System.Collections;
using CityX.Character;
using CityX.View;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The Plastivores as the game spawns them (docs/PLASTIVORES.md), in the city beside the player: the civilized one with empty hands,
    /// the feral one with his plastic knife out, by day and by night. Explicit: run alone with -Graphics.
    /// </summary>
    [Explicit]
    public sealed class PlastivoreCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        [UnityTest]
        public IEnumerator RenderThePlastivoresInTheCity()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            var vitals = Object.FindFirstObjectByType<PlayerVitals>();
            vitals.InfiniteHealth = true;
            var locomotion = vitals.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 400 && !locomotion.IsGrounded; i++) yield return null;
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;
            BuildingShapeCapture.UseTheScenesAir();
            foreach (MobSpawner spawner in Object.FindObjectsByType<MobSpawner>(FindObjectsSortMode.None))
            {
                spawner.Spawning = false;
            }

            Transform player = vitals.transform;
            Vector3 side = player.right;
            GameObject civil = Put(PlastivoreKinds.Civil, player.position + side * 1.6f, player.rotation);
            GameObject feral = Put(PlastivoreKinds.Feral, player.position + side * 3.2f, player.rotation);
            for (int i = 0; i < 30; i++) yield return null;
            // Stood still for their picture, facing it: a brain would walk the one off and turn the other on the player.
            civil.GetComponent<SwordsmanBrain>().enabled = false;
            feral.GetComponent<SwordsmanBrain>().enabled = false;
            float yaw = player.eulerAngles.y;
            for (int i = 0; i < 60; i++)
            {
                civil.transform.SetPositionAndRotation(player.position + side * 1.6f, player.rotation);
                feral.transform.SetPositionAndRotation(player.position + side * 3.2f, player.rotation);
                civil.GetComponent<PlayerLocomotion>().Tick(new LocomotionInput { YawDegrees = yaw }, 1.0f / 60.0f);
                feral.GetComponent<PlayerLocomotion>().Tick(new LocomotionInput { YawDegrees = yaw, Sword1HEquipped = true }, 1.0f / 60.0f);
                yield return null;
            }

            var cameraObject = new GameObject("PlastivoreCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 50.0f;   // the game's own
            camera.farClipPlane = 800.0f;
            camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            Vector3 middle = player.position + side * 1.6f + Vector3.up * 1.4f;
            Vector3 feralFace = feral.transform.position + Vector3.up * (BodyRig.HeadCentreY * feral.transform.lossyScale.y - 0.5f);
            (string Name, float Time)[] times = { ("noon", SkyCycle.DaySeconds * 0.5f), ("night", SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f) };
            foreach ((string time, float seconds) in times)
            {
                cycle.TimeOfDay = seconds;
                cycle.Apply(SkyCycle.At(seconds));
                DynamicGI.UpdateEnvironment();
                for (int i = 0; i < 20; i++) yield return null;
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"plastivores-{time}", middle + player.forward * 7.0f + Vector3.up * 0.4f, middle);
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"plastivores-{time}-feral",
                    feralFace + (player.forward + side * 0.4f).normalized * 2.6f, feralFace);
            }
            Object.Destroy(cameraObject);
            Object.Destroy(civil);
            Object.Destroy(feral);
#endif
            yield return null;
        }

#if UNITY_EDITOR
        private static GameObject Put(string kind, Vector3 at, Quaternion facing)
        {
            string path = $"Assets/CityX/Character/Plastivores/{PlastivoreKinds.PrefabNameOf(kind)}.prefab";
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} is missing: rebuild the scene");
            return Object.Instantiate(prefab, at, facing);
        }
#endif
    }
}
