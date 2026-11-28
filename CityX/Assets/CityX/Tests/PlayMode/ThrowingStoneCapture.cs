using System.Collections;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the brick and the rock (docs/BRICK_AND_ROCK.md) lying side by side, and each in the player's hand, carried, from the front,
    /// the side and close on the fist. Written to Logs/CityShots/stone-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class ThrowingStoneCapture
    {
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        [UnityTest]
        public IEnumerator RenderTheBrickAndTheRock()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 200.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            string folder = BuildingShapeCapture.ShotsFolder;

            // ---- side by side on the ground ----
            float x = 40.0f;
            foreach ((string id, _) in ThrowingStoneKinds.All)
            {
                GameObject lying = Object.Instantiate(Load(ThrowingStoneKinds.PrefabPath(id)), new Vector3(x, 0.4f, 40.0f), Quaternion.Euler(90.0f, 0.0f, 0.0f));
                lying.GetComponent<Rigidbody>().isKinematic = true;
                x += 0.9f;
            }
            yield return null;
            var middle = new Vector3(40.45f, 0.3f, 40.0f);
            BuildingShapeCapture.Shoot(camera, folder, "stone-row", middle + new Vector3(0.0f, 1.2f, 4.0f), middle);

            // ---- in the hand ----
            GameObject player = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            Animator animator = player.GetComponentInChildren<Animator>();
            foreach ((string id, _) in ThrowingStoneKinds.All)
            {
                GameObject held = Object.Instantiate(Load(ThrowingStoneKinds.PrefabPath(id)), new Vector3(30.0f, 0.5f, 30.0f), Quaternion.identity);
                held.GetComponent<IEquippableItem>().OnEquip(player, ItemInstanceData.None);
                for (int i = 0; i < 60; i++)
                {
                    locomotion.Tick(new LocomotionInput(), 1.0f / 60.0f);
                    yield return null;
                }
                Vector3 chest = player.transform.position + Vector3.up * 1.7f;
                Vector3 hand = animator.GetBoneTransform(HumanBodyBones.RightHand).position;
                BuildingShapeCapture.Shoot(camera, folder, $"stone-held-{id}-front", chest + new Vector3(0.6f, 0.3f, 6.0f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"stone-held-{id}-side", chest + new Vector3(6.0f, 0.3f, 0.6f), chest);
                BuildingShapeCapture.Shoot(camera, folder, $"stone-held-{id}-hand", hand + new Vector3(1.0f, 0.2f, 1.3f), hand + Vector3.up * 0.15f);
                BuildingShapeCapture.Shoot(camera, folder, $"stone-held-{id}-inner", hand + new Vector3(-0.8f, 0.25f, 0.5f), hand + Vector3.up * 0.1f);
                held.GetComponent<IEquippableItem>().OnUnequip(player);
                yield return null;
            }
            Object.Destroy(player);
            Object.Destroy(ground);
            Object.Destroy(sun.gameObject);
            Object.Destroy(camera.gameObject);
#else
            yield break;
#endif
        }
    }
}
