using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the cyclops's eyeball looking about (Logs/CityShots/cyclops-look-*), close up (cyclops-eye, -veins, -flesh), and by night, when
    /// its slime must not shine of itself (cyclops-night). Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class CyclopsCapture
    {
        [UnityTest]
        public IEnumerator RenderTheCyclops()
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
            var gaze = player.AddComponent<PlayerGaze>();
            var paint = new BodyPaint(CharacterCreator.EraseColour);
            paint.StandOn(SpeciesPaint.Of(Species.Cyclops));
            var save = new CharacterSave { Name = "cyclops", Species = Species.Cyclops };
            save.SetPaint(paint.Encode());
            player.GetComponent<CharacterIdentity>().ApplyLook(save);

            var body = player.GetComponent<PlayerLocomotion>();
            Vector3 eye = new Vector3(0.0f, 2.2f, 0.0f);
            foreach ((string name, Vector3 look) in new[]
            {
                ("ahead", Vector3.forward), ("left", new Vector3(-1.0f, 0.1f, 0.5f)), ("right-down", new Vector3(0.8f, -0.5f, 0.7f)),
                ("up", new Vector3(0.1f, 0.8f, 0.6f)), ("down", new Vector3(0.15f, -1.0f, 0.2f)), ("behind", new Vector3(0.2f, 0.0f, -1.0f)),
            })
            {
                gaze.PlayRemote(new AbilityEvent(PlayerGaze.Looked, player.transform.position, look));
                yield return Stand(body, 50);
                Shoot(camera, "cyclops-look-" + name, eye + new Vector3(0.5f, 0.1f, 2.6f), eye + Vector3.down * 0.25f);
            }
            gaze.PlayRemote(new AbilityEvent(PlayerGaze.Looked, player.transform.position, new Vector3(0.1f, -1.0f, 0.2f)));
            yield return Stand(body, 50);
            Shoot(camera, "cyclops-look-down-seen", eye + new Vector3(0.5f, -0.5f, 1.4f), eye + Vector3.down * 0.15f);
            gaze.PlayRemote(new AbilityEvent(PlayerGaze.Looked, player.transform.position, new Vector3(0.2f, 0.0f, -1.0f)));
            yield return Stand(body, 50);
            Shoot(camera, "cyclops-look-behind-seen", eye + new Vector3(0.9f, 0.1f, -2.4f), eye + Vector3.down * 0.25f);
            gaze.PlayRemote(new AbilityEvent(PlayerGaze.Looked, player.transform.position, new Vector3(0.25f, 0.0f, 1.0f)));
            yield return Stand(body, 50);
            Shoot(camera, "cyclops-eye", eye + new Vector3(0.6f, 0.0f, 1.3f), eye);
            Shoot(camera, "cyclops-veins", eye + new Vector3(0.5f, -0.55f, 1.0f), eye + Vector3.down * 0.25f);
            Shoot(camera, "cyclops-flesh", new Vector3(0.5f, 1.9f, 1.7f), new Vector3(0.05f, 1.5f, 0.0f));
            Shoot(camera, "cyclops-whole", new Vector3(1.8f, 1.7f, 5.0f), new Vector3(0.0f, 1.3f, 0.0f));
            sun.enabled = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.02f, 0.025f, 0.04f);
            camera.backgroundColor = new Color(0.01f, 0.012f, 0.02f);
            yield return Stand(body, 5);
            Shoot(camera, "cyclops-night", new Vector3(1.8f, 1.7f, 5.0f), new Vector3(0.0f, 1.3f, 0.0f));
            foreach (Object made in new Object[] { player, camera.gameObject, sun.gameObject, ground }) Object.Destroy(made);
#endif
            yield return null;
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
