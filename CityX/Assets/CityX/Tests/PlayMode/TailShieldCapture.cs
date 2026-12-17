using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: a lizard person crouched with its tail before it (docs/SPECIES.md), bare-handed, with a rifle and with a sword, whole and spent, and coming
    /// round, to Logs/CityShots/tail-*.png. Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class TailShieldCapture
    {
        private const float Frame = 1.0f / 60.0f;

        [UnityTest]
        public IEnumerator RenderTheTail()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, 150.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            foreach (string weapon in new[] { null, ItemRegistry.AK47, ItemRegistry.CombatSword })
            {
                bool gun = weapon == ItemRegistry.AK47, sword = weapon == ItemRegistry.CombatSword;
                GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab"),
                    new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
                player.GetComponent<PlayerInputReader>().enabled = false;
                if (player.GetComponent<TailShield>() == null) player.AddComponent<TailShield>();
                SpeciesBody.Wear(player, Species.Lizard);
                FaceParts.Wear(player, new FaceLook { Eyes = Eyes.Slant, Mouth = Mouths.Grin, Nose = Noses.Slits });
                if (weapon != null) player.GetComponent<Inventory>().EquipItemId(weapon, player);
                var locomotion = player.GetComponent<PlayerLocomotion>();
                var held = new LocomotionInput { GunEquipped = gun, Aiming = gun, Sword1HEquipped = sword, AimCameraPosition = new Vector3(0.9f, 2.4f, -4.0f), AimCameraForward = Vector3.forward };
                yield return Hold(locomotion, held, 0.6f);
                held.Crouch = true;
                string name = "tail-" + (weapon ?? "bare");
                if (weapon == null)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        Views(camera, $"{name}-round{i}");
                        yield return Hold(locomotion, held, 4.0f * Frame);
                    }
                }
                yield return Hold(locomotion, held, 0.8f);
                Views(camera, name);   // (a tail no camera has seen yet is not posed: these only show it to one)
                yield return Hold(locomotion, held, Frame);
                Views(camera, name);
                var vitals = player.GetComponent<PlayerVitals>();
                DamageContext.Strike(vitals, 0.85f * TailShield.HealthShare * vitals.MaxHealth, new Vector3(0.0f, 1.5f, 8.0f), 0.0f, DamageKind.Bullet, 0.0f);
                yield return Hold(locomotion, held, 2.0f * Frame);
                Views(camera, name + "-struck");
                yield return Hold(locomotion, held, 0.8f);
                Views(camera, name + "-spent");
                held.Move = Vector2.up;
                yield return Hold(locomotion, held, 0.5f);
                Object.Destroy(player);
                yield return null;
            }
            Object.Destroy(ground);
            Object.Destroy(sun.gameObject);
            Object.Destroy(camera.gameObject);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }

        private static IEnumerator Hold(PlayerLocomotion body, LocomotionInput input, float seconds)
        {
            for (float t = 0.0f; t < seconds - 0.5f * Frame; t += Frame)
            {
                body.Tick(input, Frame);
                yield return null;
            }
        }

        private static void Views(Camera camera, string name)
        {
            var middle = new Vector3(0.0f, 1.05f, 0.1f);
            void From(string view, Vector3 place) => BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name + view, place, middle);
            From("-ahead", new Vector3(0.4f, 1.7f, 6.5f));
            From("-left", new Vector3(-6.5f, 1.7f, 0.6f));
            From("-right", new Vector3(5.2f, 2.0f, 4.0f));
            From("-game", new Vector3(0.87f, 2.9f, -5.0f));
            From("-over", new Vector3(0.01f, 7.5f, 0.0f));
        }
    }
}
