using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the body made thin (GauntSkin; owner, 2026-12-08, of the Plastivores: "a skinny mal nuirished look") beside the body as
    /// it is, in the real city at noon, all three in the same pale plastic paint (Logs/CityShots/gaunt-*.png): the body as it is, thin,
    /// and thinner still, from in front and from one side; and the Plastivores' stand-in look (NpcLooks/Plastivore.json) on the thin body,
    /// with a close look at its face (plastivore-*.png). Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class GauntBodyCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const string PlayerPath = "Assets/CityX/Character/Player.prefab";

        private static readonly Color Pale = new Color(0.86f, 0.84f, 0.74f);

        /// <summary>The Plastivores' stand-in look on the thin body, by day and by night under a lamp.</summary>
        [UnityTest]
        public IEnumerator RenderAPlastivore()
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
            BuildingShapeCapture.UseTheScenesAir();

            GameObject body = vitals.gameObject;
            var look = JsonUtility.FromJson<CharacterSave>(UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(LookPath).text);
            Assert.IsTrue(body.GetComponent<CharacterIdentity>().WearPaint(look.GetPaint()), "the Plastivore's look would not load");
            body.AddComponent<GauntSkin>();
            for (int i = 0; i < 30; i++) yield return null;

            var cameraObject = new GameObject("PlastivoreCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 50.0f;   // the game's own
            camera.farClipPlane = 800.0f;
            camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            Transform player = body.transform;
            Vector3 middle = player.position + Vector3.up * 1.4f;
            Vector3 face = player.position + Vector3.up * (BodyRig.HeadCentreY * player.lossyScale.y);
            (string Name, float Time)[] times = { ("noon", SkyCycle.DaySeconds * 0.5f), ("night", SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f) };
            foreach ((string time, float seconds) in times)
            {
                cycle.TimeOfDay = seconds;
                cycle.Apply(SkyCycle.At(seconds));
                DynamicGI.UpdateEnvironment();
                for (int i = 0; i < 20; i++) yield return null;
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"plastivore-{time}", middle + (player.forward + player.right * 0.5f).normalized * 4.5f + Vector3.up * 0.3f, middle);
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"plastivore-{time}-face", face + (player.forward + player.right * 0.3f).normalized * 1.6f, face);
            }
            Object.Destroy(cameraObject);
#endif
            yield return null;
        }

        private const string LookPath = "Assets/CityX/Character/NpcLooks/Plastivore.json";

        [UnityTest]
        public IEnumerator RenderAThinBodyBesideTheBodyAsItIs()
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
            cycle.TimeOfDay = SkyCycle.DaySeconds * 0.5f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            BuildingShapeCapture.UseTheScenesAir();

            Transform player = vitals.transform;
            var bodies = new List<GameObject> { vitals.gameObject };
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
            foreach (float aside in new[] { -1.7f, 1.7f })
            {
                GameObject twin = Object.Instantiate(prefab, player.position + player.right * aside + Vector3.up * 0.1f, player.rotation);
                if (twin.TryGetComponent(out PlayerInputReader reader))
                {
                    reader.enabled = false;
                }
                bodies.Add(twin);
            }
            yield return null;
            PaintFinish plastic = PaintFinish.Percent(0, 0, 0, plastic: 70);
            foreach (GameObject body in bodies)
            {
                body.GetComponent<CharacterIdentity>().WearPaint(PaintFinishCityCapture.Painted(body, Pale, plastic));
            }
            bodies[1].AddComponent<GauntSkin>();
            GauntSkin thinner = bodies[2].AddComponent<GauntSkin>();
            thinner.TrunkAcross = 0.72f;
            thinner.TrunkDeep = 0.48f;
            thinner.Neck = 0.58f;
            thinner.Arms = 0.46f;
            thinner.Legs = 0.48f;
            thinner.Wear();
            for (int i = 0; i < 60; i++) yield return null;

            var cameraObject = new GameObject("GauntCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 50.0f;   // the game's own
            camera.farClipPlane = 800.0f;
            camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            Vector3 middle = player.position + Vector3.up * 1.4f;
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "gaunt-front", middle + player.forward * 5.5f + Vector3.up * 0.3f, middle);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "gaunt-side", middle + (player.forward + player.right * 1.6f).normalized * 6.0f + Vector3.up * 0.4f, middle);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "gaunt-back", middle - player.forward * 5.5f + Vector3.up * 0.3f, middle);

            Object.Destroy(cameraObject);
            for (int i = 1; i < bodies.Count; i++) Object.Destroy(bodies[i]);
#endif
            yield return null;
        }
    }
}
