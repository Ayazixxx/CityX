using System.Collections;
using System.IO;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.UI;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the hoodie (docs/HOODIE.md) in every colour from the front, behind and the side; printed front and back; close on the cuffs
    /// and the collar; walking, sprinting, its arms lifted out and forward; lying on the ground; and as the press screen draws it. Written to
    /// Logs/CityShots/hoodie-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HoodieCapture
    {
        [UnityTest]
        public IEnumerator RenderTheHoodie()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            string designs = Path.Combine(Path.GetTempPath(), "cityx-hoodie-shots-" + System.Guid.NewGuid().ToString("N"));
            DesignLibrary.Store = new DesignStore(designs);
            DesignLibrary.Reset();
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
            Animator animator = player.GetComponentInChildren<Animator>();
            for (int i = 0; i < 30; i++) yield return null;

            foreach (ItemColourway colourway in HoodieColourways.All)
            {
                Assert.IsTrue(inventory.EquipItemId(colourway.ItemId, player), $"{colourway.ItemId} could not be put on");
                yield return Stand(body);
                Vector3 chest = player.transform.position + Vector3.up * 1.6f;
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{colourway.ItemId}-front", chest + new Vector3(0.0f, 0.4f, 6.0f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{colourway.ItemId}-behind", chest + new Vector3(0.0f, 0.8f, -6.0f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{colourway.ItemId}-threequarter", chest + new Vector3(4.2f, 1.2f, 4.2f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{colourway.ItemId}-side", chest + new Vector3(6.0f, 0.3f, 0.0f), chest);
            }

            // Printed: a design on the front and the back, as the press leaves it.
            Assert.IsTrue(inventory.EquipItemId(HoodieColourways.GreyItemId, player));
            string design = DesignLibrary.Publish(ShirtDesignBlob.Pack(DesignPng.Encode(FrontDesign()), DesignPng.Encode(BackDesign())));
            var hoodie = inventory.EquippedInstance(TopLayers.Top).GetComponent<Hoodie>();
            hoodie.ShowDesign(design);
            yield return Stand(body);
            Vector3 printed = player.transform.position + Vector3.up * 1.6f;
            BuildingShapeCapture.Shoot(camera, folder, "hoodie-printed-front", printed + new Vector3(0.0f, 0.4f, 6.0f), printed);
            BuildingShapeCapture.Shoot(camera, folder, "hoodie-printed-behind", printed + new Vector3(0.0f, 0.8f, -6.0f), printed);
            BuildingShapeCapture.Shoot(camera, folder, "hoodie-printed-threequarter", printed + new Vector3(-4.2f, 1.2f, 4.2f), printed);

            // Close on the collar and a cuff.
            Vector3 neck = player.transform.position + Vector3.up * 1.95f;
            BuildingShapeCapture.Shoot(camera, folder, "hoodie-collar-front", neck + new Vector3(0.3f, 0.7f, 2.2f), neck);
            BuildingShapeCapture.Shoot(camera, folder, "hoodie-collar-above", neck + new Vector3(0.0f, 2.2f, 1.2f), neck);
            Transform hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            BuildingShapeCapture.Shoot(camera, folder, "hoodie-cuff", hand.position + new Vector3(-0.6f, 0.3f, 1.6f), hand.position + Vector3.up * 0.05f);
            BuildingShapeCapture.Shoot(camera, folder, "hoodie-cuff-below", hand.position + new Vector3(-0.4f, -0.9f, 1.2f), hand.position + Vector3.up * 0.1f);

            // Moving, from the side and behind.
            foreach ((string name, bool sprint, int frames) in new[] { ("walk", false, 50), ("sprint", true, 70) })
            {
                for (int i = 0; i < frames; i++)
                {
                    body.Tick(new LocomotionInput { Move = Vector2.up, Sprint = sprint }, 1.0f / 60.0f);
                    yield return null;
                }
                Vector3 chest = player.transform.position + Vector3.up * 1.6f;
                Vector3 side = player.transform.right, ahead = player.transform.forward;
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{name}-side", chest + side * 6.0f + Vector3.up * 0.3f, chest);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{name}-front", chest + ahead * 6.0f + side * 1.5f + Vector3.up * 0.6f, chest);
            }

            // The arms lifted (the underarms stretch most): out to the sides, then forward, set on the bones after the frame's animation.
            yield return Stand(body);
            foreach ((string name, Vector3 about, float degrees) in new[] { ("arms-out", Vector3.forward, 75.0f), ("arms-forward", Vector3.right, 80.0f) })
            {
                yield return new WaitForEndOfFrame();
                Lift(animator, HumanBodyBones.LeftUpperArm, player.transform.TransformDirection(about), -degrees);
                Lift(animator, HumanBodyBones.RightUpperArm, player.transform.TransformDirection(about), name == "arms-out" ? degrees : -degrees);
                Vector3 chest = player.transform.position + Vector3.up * 1.7f;
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{name}-front", chest + new Vector3(1.5f, 0.5f, 5.5f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{name}-behind", chest + new Vector3(-1.5f, 0.8f, -5.5f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"hoodie-{name}-under", chest + new Vector3(3.0f, -1.2f, 2.0f), chest);
            }

            // Lying on the ground, printed.
            GameObject lying = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(HoodieColourways.PrefabPath(HoodieColourways.BlackItemId)),
                new Vector3(30.0f, 0.0f, 30.0f), Quaternion.Euler(0.0f, 30.0f, 0.0f));
            lying.GetComponent<Hoodie>().ShowDesign(design);
            for (int i = 0; i < 20; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "hoodie-lying", lying.transform.position + new Vector3(1.2f, 2.4f, 1.6f), lying.transform.position);

            // As the press screen draws it to print on.
            foreach (bool front in new[] { true, false })
            {
                int width = Mathf.RoundToInt(HeatPressView.StageSize.x), height = Mathf.RoundToInt(HeatPressView.StageSize.y);
                Color32[] pixels = ShirtSilhouette.Draw(hoodie.GarmentMesh, front, PrintedShirt.Cloth(hoodie.GarmentMaterial), PrintedShirt.TextureSize,
                    Color.white, width, height, HeatPressView.StagePixelsPerMetre, new Vector2(0.0f, HeatPressView.StageMiddleHeight));
                var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                picture.SetPixels32(pixels);
                picture.Apply();
                File.WriteAllBytes(Path.Combine(folder, $"hoodie-press-{(front ? "front" : "back")}.png"), picture.EncodeToPNG());
                Object.Destroy(picture);
            }

            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            Object.Destroy(lying);
            Object.Destroy(player);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sunObject);
            Object.Destroy(ground);
            DesignLibrary.Store = null;
            DesignLibrary.Reset();
            if (Directory.Exists(designs)) Directory.Delete(designs, true);
#else
            yield break;
#endif
        }

        private static IEnumerator Stand(PlayerLocomotion body)
        {
            for (int i = 0; i < 60; i++)
            {
                body.Tick(new LocomotionInput(), 1.0f / 60.0f);
                yield return null;
            }
        }

        private static void Lift(Animator animator, HumanBodyBones arm, Vector3 about, float degrees)
        {
            Transform bone = animator.GetBoneTransform(arm);
            bone.rotation = Quaternion.AngleAxis(degrees, about) * bone.rotation;
        }

        /// <summary>A bold mark on the chest: a red ring with a yellow bar through it, on nothing (see-through round it).</summary>
        private static Color32[] FrontDesign()
        {
            var pixels = new Color32[ShirtDesignArea.Width * ShirtDesignArea.Height];
            var middle = new Vector2(ShirtDesignArea.Width * 0.5f, ShirtDesignArea.Height * 0.72f);
            for (int y = 0; y < ShirtDesignArea.Height; y++)
            {
                for (int x = 0; x < ShirtDesignArea.Width; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), middle);
                    if (r > 70.0f && r < 110.0f) pixels[y * ShirtDesignArea.Width + x] = new Color32(200, 30, 40, 255);
                    else if (Mathf.Abs(y - middle.y) < 18.0f && Mathf.Abs(x - middle.x) < 150.0f) pixels[y * ShirtDesignArea.Width + x] = new Color32(250, 210, 40, 255);
                }
            }
            return pixels;
        }

        /// <summary>Three broad blue bands across the back.</summary>
        private static Color32[] BackDesign()
        {
            var pixels = new Color32[ShirtDesignArea.Width * ShirtDesignArea.Height];
            for (int y = 0; y < ShirtDesignArea.Height; y++)
            {
                if ((y / 50) % 2 != 0 || y < 150 || y > 400) continue;
                for (int x = 30; x < ShirtDesignArea.Width - 30; x++) pixels[y * ShirtDesignArea.Width + x] = new Color32(40, 80, 220, 255);
            }
            return pixels;
        }
    }
}
