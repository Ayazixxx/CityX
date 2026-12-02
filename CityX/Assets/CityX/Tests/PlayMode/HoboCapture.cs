using System.Collections;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: a hobo look (3, brack guy; 4, hobo4) standing with nothing in hand, from the front, the side and behind, from under the chin
    /// (where the bob cut showed the sky under its hem), then hit, with his machete out. Written to Logs/CityShots/hobo<look>-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HoboCapture
    {
        [UnityTest]
        public IEnumerator RenderAHobo([Values(3, 4, 5, 6, 7, 8, 9, 10, 11)] int look)
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 35.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            string folder = BuildingShapeCapture.ShotsFolder;

            GameObject hobo = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Character/Hobos/Hobo_{look}_Machete.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            var brain = hobo.GetComponent<SwordsmanBrain>();
            brain.CalmArmedShare = 0.0f;
            brain.enabled = false;   // standing still for the pictures
            for (int i = 0; i < 40; i++) yield return null;
            Vector3 chest = hobo.transform.position + Vector3.up * 1.5f;
            BuildingShapeCapture.Shoot(camera, folder, $"hobo{look}-front", chest + new Vector3(0.0f, 0.3f, 6.0f), chest);
            BuildingShapeCapture.Shoot(camera, folder, $"hobo{look}-side", chest + new Vector3(6.0f, 0.3f, 0.0f), chest);
            BuildingShapeCapture.Shoot(camera, folder, $"hobo{look}-back", chest + new Vector3(0.0f, 0.3f, -6.0f), chest);
            Vector3 head = hobo.transform.position + Vector3.up * 2.3f;
            BuildingShapeCapture.Shoot(camera, folder, $"hobo{look}-face", head + new Vector3(0.6f, 0.1f, 2.4f), head);
            BuildingShapeCapture.Shoot(camera, folder, $"hobo{look}-under", head + new Vector3(0.3f, -1.1f, 1.0f), head + Vector3.up * 0.2f);

            var rolled = hobo.GetComponent<RandomHair>();
            for (int shade = 0; rolled != null && rolled.Colours.Length > 0 && shade <= 2; shade++)
            {
                Color colour = RandomHair.Along(rolled.Colours, shade * 0.5f);
                hobo.GetComponentInChildren<CharacterHair>().SetColour(colour);
                if (rolled.Painted != null)
                {
                    // Back on the plain skin first: Dye looks for that one.
                    Material plain = rolled.Painted.Skin;
                    foreach (Renderer renderer in hobo.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.sharedMaterials = System.Array.ConvertAll(renderer.sharedMaterials, m => m != null && m.name == plain.name ? plain : m);
                    }
                    rolled.Painted.Dye(hobo, colour);
                }
                yield return null;
                BuildingShapeCapture.Shoot(camera, folder, $"hobo{look}-face-shade{shade}", head + new Vector3(0.6f, 0.1f, 2.4f), head);
            }
            foreach (string style in rolled != null ? rolled.Styles : new string[0])
            {
                hobo.GetComponentInChildren<CharacterHair>().SetStyle(style);
                yield return null;
                BuildingShapeCapture.Shoot(camera, folder, $"hobo{look}-face-{style}", head + new Vector3(0.6f, 0.1f, 2.4f), head);
            }

            brain.enabled = true;
            ((IDamageable)hobo.GetComponent<PlayerVitals>()).ApplyHit(5.0f, hobo.transform.position + Vector3.forward * 2.0f, 0.0f);
            for (int i = 0; i < 30; i++) yield return null;
            chest = hobo.transform.position + Vector3.up * 1.5f;
            BuildingShapeCapture.Shoot(camera, folder, $"hobo{look}-drawn", chest + new Vector3(4.0f, 0.5f, 4.0f), chest);

            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            Object.Destroy(hobo);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sunObject);
            Object.Destroy(ground);
#else
            yield break;
#endif
        }
    }
}
