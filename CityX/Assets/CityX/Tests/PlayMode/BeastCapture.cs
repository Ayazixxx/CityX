using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the Beast (SourceArt/BeastPerson) as the game draws it (Logs/CityShots/beast-*): bare from every side and close up, with a
    /// face, and dressed (no fur through the clothes). Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class BeastCapture
    {
        [UnityTest]
        public IEnumerator RenderTheBeast()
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
            paint.StandOn(SpeciesPaint.Of(Species.Beast));
            var save = new CharacterSave { Name = "beast", Species = Species.Beast };
            save.SetPaint(paint.Encode());
            player.GetComponent<CharacterIdentity>().ApplyLook(save);
            yield return Move(body, 40, Vector2.zero);

            Vector3 whole = new Vector3(0.0f, 1.3f, 0.0f), head = new Vector3(0.0f, 2.25f, 0.0f), chest = new Vector3(0.0f, 1.45f, 0.0f);
            Shoot(camera, "beast-whole", new Vector3(1.8f, 1.7f, 5.0f), whole);
            Shoot(camera, "beast-front", new Vector3(0.0f, 1.5f, 5.6f), whole);
            Shoot(camera, "beast-side", new Vector3(-5.4f, 1.5f, 1.0f), whole);
            Shoot(camera, "beast-chest", chest + new Vector3(0.5f, 0.3f, 2.2f), chest + Vector3.up * 0.1f);
            Shoot(camera, "beast-head", head + new Vector3(0.6f, 0.15f, 2.2f), head);
            Shoot(camera, "beast-arm", new Vector3(-2.3f, 1.25f, 0.9f), new Vector3(-0.5f, 1.2f, 0.0f));
            Shoot(camera, "beast-legs", new Vector3(0.7f, 0.9f, 3.0f), new Vector3(0.0f, 0.6f, 0.0f));
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            Shoot(camera, "beast-back", new Vector3(-1.8f, 1.7f, -5.0f), whole);
            sun.transform.rotation = Quaternion.Euler(40.0f, 150.0f, 0.0f);

            save.Face = new FaceLook { Eyes = Eyes.Slant, Mouth = Mouths.Slit };
            player.GetComponent<CharacterIdentity>().ApplyLook(save);
            yield return Move(body, 10, Vector2.zero);
            Shoot(camera, "beast-face", head + new Vector3(0.6f, 0.15f, 2.2f), head);
            Shoot(camera, "beast-face-front", head + new Vector3(0.0f, 0.0f, 2.3f), head);
            Shoot(camera, "beast-face-whole", new Vector3(1.8f, 1.7f, 5.0f), whole);

            foreach (string worn in new[] { "TShirt", "BlueJeans", "BWSneakers" })
            {
                Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Wearables/{worn}.prefab"))
                    .GetComponent<Items.IEquippableItem>().OnEquip(player, Items.ItemInstanceData.None);
            }
            yield return Move(body, 10, Vector2.zero);
            Shoot(camera, "beast-dressed", new Vector3(1.8f, 1.7f, 5.0f), whole);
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
