using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: a human's bare body with the soft lines of its chest, belly and back (SourceArt/HumanSkin), beside the same body without them
    /// (Logs/CityShots/human-skin-*: three skin colours before and after, and on the tan one the whole body from both sides before and after, the
    /// chest, an arm, the hips and the legs close up, the light from the side).
    /// Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HumanSkinCapture
    {
        [UnityTest]
        public IEnumerator RenderTheHumanSkin()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(600.0f, 1.0f, 600.0f);
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40.0f, 150.0f, 0.0f);
            Camera camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 34.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var body = player.GetComponent<PlayerLocomotion>();
            Vector3 chest = new Vector3(0.0f, 1.45f, 0.0f);

            foreach ((string name, Color skin) in new[]
            {
                ("pale", CharacterCreator.EraseColour), ("tan", new Color(0.80f, 0.60f, 0.46f)), ("dark", new Color(0.36f, 0.24f, 0.18f)),
            })
            {
                var save = new CharacterSave { Name = "human", Species = Species.Human };
                save.SetPaint(new BodyPaint(skin).Encode());
                player.GetComponent<CharacterIdentity>().ApplyLook(save);
                yield return Stand(body, 30);
                Vector3 front = chest + new Vector3(0.6f, 0.3f, 3.4f);
                Show(player, false);
                Shoot(camera, $"human-skin-{name}-before", front, chest);
                Show(player, true);
                Shoot(camera, $"human-skin-{name}-after", front, chest);
                if (name == "tan")
                {
                    Show(player, false);
                    Shoot(camera, "human-skin-whole-before", new Vector3(1.8f, 1.7f, 5.0f), new Vector3(0.0f, 1.3f, 0.0f));
                    Show(player, true);
                    Shoot(camera, "human-skin-whole", new Vector3(1.8f, 1.7f, 5.0f), new Vector3(0.0f, 1.3f, 0.0f));
                    Shoot(camera, "human-skin-chest", chest + new Vector3(0.3f, 0.25f, 1.7f), chest + Vector3.up * 0.1f);
                    Shoot(camera, "human-skin-arm", new Vector3(-3.0f, 1.75f, 1.7f), new Vector3(-0.25f, 1.45f, 0.0f));
                    Shoot(camera, "human-skin-legs", new Vector3(0.7f, 0.9f, 3.0f), new Vector3(0.0f, 0.6f, 0.0f));
                    Shoot(camera, "human-skin-hips", new Vector3(0.5f, 1.2f, 2.0f), new Vector3(0.0f, 0.85f, 0.0f));
                    sun.transform.rotation = Quaternion.Euler(25.0f, 250.0f, 0.0f);
                    Shoot(camera, "human-skin-side-light", front, chest);
                    sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
                    Shoot(camera, "human-skin-back", chest + new Vector3(-0.6f, 0.3f, -3.4f), chest);
                    Show(player, false);
                    Shoot(camera, "human-skin-whole-back-before", new Vector3(-1.8f, 1.7f, -5.0f), new Vector3(0.0f, 1.3f, 0.0f));
                    Shoot(camera, "human-skin-legs-back-before", new Vector3(-0.7f, 0.9f, -3.0f), new Vector3(0.0f, 0.6f, 0.0f));
                    Show(player, true);
                    Shoot(camera, "human-skin-legs-back", new Vector3(-0.7f, 0.9f, -3.0f), new Vector3(0.0f, 0.6f, 0.0f));
                    Shoot(camera, "human-skin-whole-back", new Vector3(-1.8f, 1.7f, -5.0f), new Vector3(0.0f, 1.3f, 0.0f));
                    sun.transform.rotation = Quaternion.Euler(40.0f, 150.0f, 0.0f);
                }
            }
            foreach (Object made in new Object[] { player, camera.gameObject, sun.gameObject, ground }) Object.Destroy(made);
#endif
            yield return null;
        }

        private static void Show(GameObject player, bool lines)
        {
            foreach (Renderer surface in BodySurface.Renderers(player.transform))
            {
                if (lines) surface.material.EnableKeyword(SpeciesBody.ScalesKeyword);
                else surface.material.DisableKeyword(SpeciesBody.ScalesKeyword);
            }
        }

        private static IEnumerator Stand(PlayerLocomotion body, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                body.Tick(new LocomotionInput(), 1.0f / 60.0f);
                yield return null;
            }
        }

        private static void Shoot(Camera camera, string name, Vector3 from, Vector3 at) =>
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, from, at);
    }
}
