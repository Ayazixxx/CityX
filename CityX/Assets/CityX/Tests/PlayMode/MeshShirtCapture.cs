using System.Collections;
using CityX.Character;
using CityX.Items;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the player in the Mesh Shirt (docs/MESH_SHIRT.md), standing and mid-sprint, near and from the game camera's distance, and the
    /// shirt folded on the ground, so the netting, the bands and the body showing through can be looked at. Written to
    /// Logs/CityShots/meshshirt-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class MeshShirtCapture
    {
        [UnityTest]
        public IEnumerator RenderThePlayerInTheMeshShirt()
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
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);

            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            GameObject shirtObject = Object.Instantiate(
                UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/MeshShirt.prefab"), new Vector3(-3.0f, 0.0f, 3.0f), Quaternion.identity);
            var shirt = shirtObject.GetComponent<MeshShirt>();
            yield return null;
            Vector3 folded = shirtObject.transform.position + Vector3.up * 0.02f;
            Shoot(camera, "folded", folded + new Vector3(0.0f, 2.6f, -1.6f), folded);

            shirt.OnEquip(player, ItemInstanceData.None);
            for (int i = 0; i < 90; i++)
            {
                locomotion.Tick(new LocomotionInput(), 1.0f / 60.0f);
                yield return null;
            }
            Vector3 chest = player.transform.position + Vector3.up * 1.5f;
            Shoot(camera, "front", chest + new Vector3(0.0f, 0.3f, 7.0f), chest);
            Shoot(camera, "chest", chest + new Vector3(0.0f, 0.2f, 3.2f), chest + Vector3.up * 0.1f);
            Shoot(camera, "side", chest + new Vector3(7.0f, 0.3f, 0.0f), chest);
            Shoot(camera, "behind", chest + new Vector3(0.0f, 0.6f, -7.0f), chest);
            Shoot(camera, "threequarter", chest + new Vector3(5.0f, 1.2f, 5.0f), chest);
            Vector3 sleeve = player.transform.position + new Vector3(0.45f, 1.6f, 0.0f);
            Shoot(camera, "sleeve", sleeve + new Vector3(2.2f, 0.3f, 1.6f), sleeve);
            Vector3 neck = player.transform.position + new Vector3(0.0f, 1.95f, 0.0f);
            Shoot(camera, "collar", neck + new Vector3(0.6f, 0.15f, 2.2f), neck);
            // As the game's camera sees it: wider, further back.
            camera.fieldOfView = 50.0f;
            Shoot(camera, "game-behind", chest + new Vector3(0.9f, 1.0f, -5.0f), chest + Vector3.up * 0.6f);
            Shoot(camera, "game-front", chest + new Vector3(-0.9f, 1.0f, 5.0f), chest + Vector3.up * 0.6f);
            Shoot(camera, "far-front", chest + new Vector3(0.0f, 1.0f, 14.0f), chest);
            camera.fieldOfView = 30.0f;

            for (int i = 0; i < 60; i++)
            {
                locomotion.Tick(new LocomotionInput { Move = Vector2.up, Sprint = true }, 1.0f / 60.0f);
                yield return null;
            }
            chest = player.transform.position + Vector3.up * 1.5f;
            Shoot(camera, "sprint-side", chest + player.transform.right * 7.0f + Vector3.up * 0.3f, chest);
            Shoot(camera, "sprint-front", chest + player.transform.forward * 7.0f + Vector3.up * 0.3f, chest);
            Shoot(camera, "sprint-behind", chest - player.transform.forward * 7.0f + Vector3.up * 0.6f, chest);

            Object.Destroy(player);
            Object.Destroy(shirtObject);
            Object.Destroy(camera.gameObject);
            Object.Destroy(ground);
            Object.Destroy(sunObject);
            yield return null;
#else
            yield break;
#endif
        }

        private static void Shoot(Camera camera, string name, Vector3 from, Vector3 at) =>
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "meshshirt-" + name, from, at);
    }
}
