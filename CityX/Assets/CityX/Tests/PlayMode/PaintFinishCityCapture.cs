using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: metal paint in the real city, through the game's own camera settings, grade and bloom, at noon, at dusk and at night
    /// (Logs/CityShots/finish-city-*.png): three bodies side by side where the player starts, yellow in plain paint, yellow polished metal
    /// and white polished metal, seen from in front and from one side; and at night again with a street lamp's orange and a sign's pink
    /// beside them. Explicit; needs -Graphics. docs/PAINT_FINISH.md.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class PaintFinishCityCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const string PlayerPath = "Assets/CityX/Character/Player.prefab";

        private static readonly Color Yellow = new Color(0.92f, 0.8f, 0.2f);
        private static readonly Color White = new Color(0.92f, 0.92f, 0.94f);

        /// <summary>A whole body's paint in one colour and finish, as it is saved.</summary>
        internal static byte[] Painted(GameObject body, Color colour, PaintFinish finish)
        {
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Renderer head = BodySurface.Renderers(body.transform).Find(r => r.name == BodySurface.HeadName);
            var paint = new BodyPaint(Color.white);
            paint.Bind(skin.sharedMesh, head.GetComponent<MeshFilter>().sharedMesh,
                skin.transform.worldToLocalMatrix * head.transform.localToWorldMatrix);
            paint.BrushFinish = finish;
            Vector3 chest = skin.sharedMesh.bounds.center;
            int triangle = paint.FindTriangle(chest, 1.0f);
            Vector3 onIt = skin.sharedMesh.vertices[skin.sharedMesh.triangles[triangle * 3]];
            paint.BucketFillAt(onIt, triangle, colour);
            return paint.Encode();
        }

        [UnityTest]
        public IEnumerator RenderMetalPaintInTheCityByDayDuskAndNight()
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
            bodies[1].GetComponent<CharacterIdentity>().WearPaint(Painted(bodies[1], Yellow, PaintFinish.None));
            bodies[0].GetComponent<CharacterIdentity>().WearPaint(Painted(bodies[0], Yellow, PaintFinish.Percent(100, 0, 0)));
            bodies[2].GetComponent<CharacterIdentity>().WearPaint(Painted(bodies[2], White, PaintFinish.Percent(100, 0, 0)));
            for (int i = 0; i < 60; i++) yield return null;

            var cameraObject = new GameObject("FinishCityCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 50.0f;   // the game's own
            camera.farClipPlane = 800.0f;
            camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            Vector3 middle = player.position + Vector3.up * 1.5f;
            (string Name, Vector3 Eye)[] views =
            {
                ("front", middle + player.forward * 5.5f + Vector3.up * 0.4f),
                ("side", middle + (player.forward + player.right).normalized * 6.5f + Vector3.up * 0.6f),
            };
            (string Name, float Time)[] times =
            {
                ("noon", SkyCycle.DaySeconds * 0.5f),
                ("dusk", SkyCycle.DaySeconds * 0.92f),
                ("night", SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f),
            };
            foreach ((string time, float seconds) in times)
            {
                cycle.TimeOfDay = seconds;
                cycle.Apply(SkyCycle.At(seconds));
                DynamicGI.UpdateEnvironment();
                for (int i = 0; i < 20; i++) yield return null;
                foreach ((string view, Vector3 eye) in views)
                {
                    BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"finish-city-{time}-{view}", eye, middle);
                }
            }

            // Still night: a street lamp's orange up to one side and a sign's pink low on the other.
            var lamps = new List<GameObject>();
            (Vector3 At, Color Colour, float Intensity)[] lit =
            {
                (middle + player.forward * 3.0f - player.right * 3.0f + Vector3.up * 3.5f, new Color(1.0f, 0.62f, 0.3f), 30.0f),
                (middle + player.forward * 2.5f + player.right * 3.5f + Vector3.up * 0.8f, new Color(1.0f, 0.25f, 0.7f), 14.0f),
            };
            foreach ((Vector3 at, Color colour, float intensity) in lit)
            {
                Light lamp = new GameObject("FinishLamp").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = colour;
                lamp.intensity = intensity;
                lamp.range = 14.0f;
                lamp.transform.position = at;
                lamps.Add(lamp.gameObject);
            }
            for (int i = 0; i < 5; i++) yield return null;
            foreach ((string view, Vector3 eye) in views)
            {
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"finish-city-night-lamps-{view}", eye, middle);
            }

            foreach (GameObject lamp in lamps) Object.Destroy(lamp);
            Object.Destroy(cameraObject);
            Object.Destroy(bodies[1]);
            Object.Destroy(bodies[2]);
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(ScenePath));
#else
            yield break;
#endif
        }
    }
}
