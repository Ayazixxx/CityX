using System.Collections;
using CityX.Character;
using CityX.Items;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the player with the Plastic Bag over the head (docs/PLASTIC_BAG.md), standing, from in front, three-quarters, the side,
    /// behind and as a whole figure. Written to Logs/CityShots/plasticbag-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class PlasticBagCapture
    {
        [UnityTest]
        public IEnumerator RenderThePlayerInThePlasticBag()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -150.0f, 0.0f);   // on the face
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.42f, 0.48f, 0.56f);
            string folder = BuildingShapeCapture.ShotsFolder;

            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/PlasticBag.prefab"),
                new Vector3(30.0f, 0.5f, 30.0f), Quaternion.identity).GetComponent<IEquippableItem>().OnEquip(player, ItemInstanceData.None);
            for (int i = 0; i < 90; i++)
            {
                locomotion.Tick(new LocomotionInput(), 1.0f / 60.0f);
                yield return null;
            }
            Vector3 head = player.transform.position + Vector3.up * 2.1f;
            BuildingShapeCapture.Shoot(camera, folder, "plasticbag-front", head + new Vector3(0.0f, 0.2f, 4.2f), head);
            BuildingShapeCapture.Shoot(camera, folder, "plasticbag-threequarter", head + new Vector3(3.0f, 0.6f, 3.0f), head);
            BuildingShapeCapture.Shoot(camera, folder, "plasticbag-side", head + new Vector3(4.2f, 0.2f, 0.0f), head);
            BuildingShapeCapture.Shoot(camera, folder, "plasticbag-behind", head + new Vector3(-1.5f, 0.6f, -4.0f), head);
            Vector3 hips = player.transform.position + Vector3.up * 1.4f;
            BuildingShapeCapture.Shoot(camera, folder, "plasticbag-whole", hips + new Vector3(1.5f, 0.6f, 8.0f), hips);

            Object.Destroy(player);
            Object.Destroy(camera.gameObject);
            Object.Destroy(ground);
            Object.Destroy(sunObject);
#else
            yield break;
#endif
        }
    }
}
