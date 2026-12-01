using System.Collections;
using CityX.Character;
using CityX.Items;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: a hoodie worn over jeans at the waist (owner, 2026-12-01: "fix the belt loops from the jeans clipping through the hoodie"):
    /// from below in front as the camera sees it looking up, from the side, from behind, standing and in a sprint, to
    /// Logs/CityShots/hoodiewaist-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HoodieWaistCapture
    {
        [UnityTest]
        public IEnumerator RenderTheHoodieOverJeans()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(600.0f, 1.0f, 600.0f);
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 40.0f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            string folder = BuildingShapeCapture.ShotsFolder;

            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var inventory = player.GetComponent<Inventory>();
            if (inventory == null) inventory = player.AddComponent<Inventory>();
            inventory.ItemPrefabs = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab")
                .GetComponentInChildren<Inventory>(true).ItemPrefabs;
            inventory.Storage = new Inventory.StorageSlot[Inventory.StorageSlotCount];
            var body = player.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 30; i++) yield return null;

            foreach (string jeans in new[] { ItemRegistry.BlackJeans, ItemRegistry.BlueJeans })
            {
                Assert.IsTrue(inventory.EquipItemId(jeans, player), $"{jeans} could not be put on");
                Assert.IsTrue(inventory.EquipItemId(HoodieColourways.WhiteItemId, player), "the hoodie could not be put on");
                for (int i = 0; i < 30; i++)
                {
                    body.Tick(new LocomotionInput(), 1.0f / 60.0f);
                    yield return null;
                }
                Vector3 waist = player.transform.position + Vector3.up * 0.95f;
                BuildingShapeCapture.Shoot(camera, folder, $"hoodiewaist-{jeans}-below", waist + new Vector3(0.4f, -0.75f, 1.6f), waist + Vector3.up * 0.25f);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodiewaist-{jeans}-front", waist + new Vector3(0.0f, 0.1f, 2.0f), waist);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodiewaist-{jeans}-side", waist + new Vector3(2.0f, 0.0f, 0.2f), waist);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodiewaist-{jeans}-behind", waist + new Vector3(-0.3f, -0.3f, -2.0f), waist);
                for (int i = 0; i < 50; i++)
                {
                    body.Tick(new LocomotionInput { Move = Vector2.up, Sprint = true }, 1.0f / 60.0f);
                    yield return null;
                }
                waist = player.transform.position + Vector3.up * 0.95f;
                Vector3 side = player.transform.right, ahead = player.transform.forward;
                BuildingShapeCapture.Shoot(camera, folder, $"hoodiewaist-{jeans}-sprint-side", waist + side * 2.2f, waist);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodiewaist-{jeans}-sprint-below", waist + ahead * 1.8f - Vector3.up * 0.7f + side * 0.4f, waist + Vector3.up * 0.25f);
            }

            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            Object.Destroy(player);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sunObject);
            Object.Destroy(ground);
#else
            yield break;
#endif
        }
    }
}
