using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the two PHIZZ cans of the "TASTE THE PHIZZ" advert (docs/PHIZZ_CAN.md, the advert), as the game draws them, on a flat
    /// key colour for CityX/SourceArt/Phizz/phizz_taste_advert.ps1 to cut them out of. Written to Logs/CityShots/phizz-advert-cans.png.
    /// Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class PhizzAdvertCapture
    {
        [UnityTest]
        public IEnumerator RenderTheCans()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.4f;
            sun.transform.rotation = Quaternion.Euler(28.0f, 150.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 16.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(1.0f, 0.0f, 1.0f);
            string folder = BuildingShapeCapture.ShotsFolder;

            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Cans/phizz_can.prefab");
            Assert.IsNotNull(prefab, "run CityX/Rebuild PHIZZ Can");
            // High over an empty world: nothing but the cans and the key colour in the picture. The big can leans left, the small one
            // stands a little behind it and leans the other way, both with their labels to the camera.
            var middle = new Vector3(0.0f, 500.0f, 0.0f);
            GameObject big = Object.Instantiate(prefab, middle + new Vector3(0.115f, -0.115f, 0.0f), Quaternion.Euler(0.0f, 180.0f, 0.0f) * Quaternion.Euler(0.0f, 0.0f, -13.0f));
            GameObject small = Object.Instantiate(prefab, middle + new Vector3(-0.135f, -0.125f, -0.36f), Quaternion.Euler(0.0f, 180.0f, 0.0f) * Quaternion.Euler(0.0f, 0.0f, 9.0f));
            foreach (GameObject can in new[] { big, small })
            {
                foreach (Rigidbody body in can.GetComponentsInChildren<Rigidbody>()) body.isKinematic = true;
                foreach (Collider collider in can.GetComponentsInChildren<Collider>()) collider.enabled = false;
                foreach (MonoBehaviour script in can.GetComponentsInChildren<MonoBehaviour>()) script.enabled = false;
            }
            yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "phizz-advert-cans", middle + new Vector3(0.0f, 0.01f, 1.7f), middle);
            Object.Destroy(big);
            Object.Destroy(small);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
#else
            Assert.Ignore("needs the editor to load the prefab.");
            yield break;
#endif
        }
    }
}
