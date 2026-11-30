using System.Collections;
using CityX.Character;
using CityX.Items;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the twin rocket pack and its straps (docs/JETPACK_MODEL.md) on the bare body and over a T-shirt, a parka and a coat, from behind,
    /// in front, the side and three-quarters behind; and lying on the ground. Written to Logs/CityShots/jetpack-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class JetpackCapture
    {
        [UnityTest]
        public IEnumerator RenderTheJetpack()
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
            camera.fieldOfView = 30.0f;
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
            Assert.IsTrue(inventory.EquipItemId(ItemRegistry.Jetpack, player), "the jetpack could not be put on");

            foreach (string top in new[] { "", ItemRegistry.TShirt, ItemRegistry.GreenFurHoodedParka, ItemRegistry.MidnightCoat, ItemRegistry.HoodedCloak })
            {
                if (top.Length > 0) Assert.IsTrue(inventory.EquipItemId(top, player), $"{top} could not be put on");
                for (int i = 0; i < 60; i++)
                {
                    body.Tick(new LocomotionInput(), 1.0f / 60.0f);
                    yield return null;
                }
                string name = top.Length > 0 ? top : "bare";
                Vector3 chest = player.transform.position + Vector3.up * 1.6f;
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-behind", chest + new Vector3(0.0f, 0.8f, -6.0f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-front", chest + new Vector3(0.0f, 0.4f, 6.0f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-side", chest + new Vector3(6.0f, 0.3f, 0.0f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-threequarter", chest + new Vector3(4.2f, 1.4f, -4.2f), chest);
                Vector3 shoulders = player.transform.position + Vector3.up * 1.95f;
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-shoulders-front", shoulders + new Vector3(0.9f, 0.6f, 2.4f), shoulders);
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-shoulders-behind", shoulders + new Vector3(1.0f, 1.0f, -2.4f), shoulders);
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-shoulder-close", shoulders + new Vector3(0.25f, 0.0f, 0.0f) + new Vector3(0.5f, 0.9f, -0.9f), shoulders + new Vector3(0.25f, -0.05f, -0.1f));
                if (top.Length > 0) inventory.UnequipToSlot(EquipSlots.Torso, player);
            }

            // Walking and sprinting over the T-shirt, from behind and the side (the straps bend with the shoulders).
            Assert.IsTrue(inventory.EquipItemId(ItemRegistry.TShirt, player));
            foreach ((string name, bool sprint, int frames) in new[] { ("walk", false, 50), ("sprint", true, 70) })
            {
                for (int i = 0; i < frames; i++)
                {
                    body.Tick(new LocomotionInput { Move = Vector2.up, Sprint = sprint }, 1.0f / 60.0f);
                    yield return null;
                }
                Vector3 chest = player.transform.position + Vector3.up * 1.6f;
                Vector3 side = player.transform.right, ahead = player.transform.forward;
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-side", chest + side * 6.0f + Vector3.up * 0.3f, chest);
                BuildingShapeCapture.Shoot(camera, folder, $"jetpack-{name}-behind", chest - ahead * 6.0f + side * 1.5f + Vector3.up * 1.0f, chest);
            }

            GameObject lying = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Jetpack.prefab"),
                new Vector3(30.0f, 0.43f, 30.0f), Quaternion.Euler(0.0f, 30.0f, 0.0f));
            for (int i = 0; i < 40; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "jetpack-lying", lying.transform.position + new Vector3(1.6f, 1.4f, 2.4f), lying.transform.position);

            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            Object.Destroy(lying);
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
