using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the Phantom (SourceArt/PhantomPerson) as the game draws it (Logs/CityShots/phantom-*): bare from every side, its tail close
    /// up, on the dark as the creator shows it with four seconds of the tail waving, two seconds of it hanging and two of it going along, twelve
    /// pictures a second, with a face, and dressed. Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class PhantomCapture
    {
        private const int FramesApart = 5, Frames = 24, WaveFrames = 48;

        [UnityTest]
        public IEnumerator RenderThePhantom()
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
            var paint = new BodyPaint(CharacterCreator.EraseColour);
            paint.StandOn(SpeciesPaint.Of(Species.Phantom));
            var save = new CharacterSave { Name = "phantom", Species = Species.Phantom };
            save.SetPaint(paint.Encode());
            player.GetComponent<CharacterIdentity>().ApplyLook(save);
            yield return Move(body, 40, Vector2.zero);

            Vector3 whole = new Vector3(0.0f, 1.3f, 0.0f), head = new Vector3(0.0f, 2.25f, 0.0f), tail = new Vector3(0.0f, 0.7f, -0.25f);
            Shoot(camera, "phantom-whole", new Vector3(1.8f, 1.7f, 5.0f), whole);
            Shoot(camera, "phantom-front", new Vector3(0.0f, 1.5f, 5.6f), whole);
            Shoot(camera, "phantom-side", new Vector3(-5.4f, 1.5f, 1.0f), whole);
            Shoot(camera, "phantom-tail", tail + new Vector3(-2.2f, 0.5f, 1.4f), tail);
            Shoot(camera, "phantom-tail-below", tail + new Vector3(-1.2f, -0.45f, -2.0f), tail);
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            Shoot(camera, "phantom-back", new Vector3(-1.8f, 1.7f, -5.0f), whole);
            Shoot(camera, "phantom-tail-back", tail + new Vector3(0.9f, 0.6f, -2.4f), tail);
            sun.transform.rotation = Quaternion.Euler(40.0f, 150.0f, 0.0f);

            // As the creator shows it, nothing behind it but the dark: where the tail turns see-through is plainest there.
            Color sky = camera.backgroundColor;
            ground.GetComponent<Renderer>().enabled = false;
            camera.backgroundColor = new Color(0.11f, 0.12f, 0.15f);
            Shoot(camera, "phantom-dark", new Vector3(-3.4f, 1.5f, 3.6f), new Vector3(0.0f, 1.1f, -0.2f));
            Shoot(camera, "phantom-dark-tail", tail + new Vector3(-2.2f, 0.5f, 1.4f), tail);
            Shoot(camera, "phantom-dark-back", tail + new Vector3(1.6f, 0.7f, -2.0f), tail);
            for (int i = 0; i < WaveFrames; i++)
            {
                yield return Move(body, FramesApart, Vector2.zero);
                Shoot(camera, $"phantom-wave-{i:00}", tail + new Vector3(-2.4f, 0.45f, -1.5f), tail + new Vector3(0.0f, 0.0f, -0.25f));
            }
            ground.GetComponent<Renderer>().enabled = true;
            camera.backgroundColor = sky;

            for (int i = 0; i < Frames; i++)
            {
                yield return Move(body, FramesApart, Vector2.zero);
                Shoot(camera, $"phantom-idle-{i:00}", new Vector3(-3.3f, 1.5f, -2.9f), new Vector3(0.0f, 1.0f, -0.2f));
            }
            yield return Move(body, 50, Vector2.up);
            for (int i = 0; i < Frames; i++)
            {
                yield return Move(body, FramesApart, Vector2.up);
                Vector3 at = player.transform.position;
                Shoot(camera, $"phantom-run-{i:00}", at + new Vector3(-4.6f, 1.4f, 1.6f), at + new Vector3(0.0f, 1.1f, -0.3f));
            }
            yield return Move(body, 60, Vector2.zero);
            Vector3 stands = player.transform.position;

            save.Face = new FaceLook { Eyes = Eyes.Slant, Mouth = Mouths.Slit };
            player.GetComponent<CharacterIdentity>().ApplyLook(save);
            yield return Move(body, 10, Vector2.zero);
            Shoot(camera, "phantom-face-whole", stands + new Vector3(1.8f, 1.7f, 5.0f), stands + whole);

            foreach (string worn in new[] { "TShirt", "BlueJeans", "BWSneakers" })
            {
                Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Wearables/{worn}.prefab"))
                    .GetComponent<Items.IEquippableItem>().OnEquip(player, Items.ItemInstanceData.None);
            }
            yield return Move(body, 10, Vector2.zero);
            Shoot(camera, "phantom-dressed", stands + new Vector3(1.8f, 1.7f, 5.0f), stands + whole);
            Shoot(camera, "phantom-dressed-back", stands + new Vector3(-1.8f, 1.7f, -5.0f), stands + whole);
            foreach (Object made in new Object[] { player, camera.gameObject, sun.gameObject, ground }) Object.Destroy(made);
#endif
            yield return null;
        }

        private static IEnumerator Move(PlayerLocomotion body, int frames, Vector2 way)
        {
            for (int i = 0; i < frames; i++)
            {
                body.Tick(new LocomotionInput { Move = way }, 1.0f / 60.0f);
                yield return null;
            }
        }

        private static void Shoot(Camera camera, string name, Vector3 from, Vector3 at) =>
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, from, at);
    }
}
