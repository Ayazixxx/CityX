using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: every species there is to play (docs/SPECIES.md), as the creator shows it with its SPECIES page (Logs/CityShots/species-creator-*),
    /// and played: standing, running, crouched, and dressed (species-*). Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class SpeciesCapture
    {
        private Scene _title;

        [UnityTearDown]
        public IEnumerator CloseTheTitle()
        {
            Time.captureFramerate = 60;
            if (_title.IsValid() && _title.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_title);
            }
        }

        [UnityTest]
        public IEnumerator RenderTheSpeciesInTheCreator()
        {
            CaptureGuard.NeedsGraphics();
            Time.captureFramerate = 60;
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var stage = Object.FindFirstObjectByType<TitleStage>();
            for (int i = 0; i < 20000 && (!stage.Placed || stage.Curtain.alpha > 0.0f); i++) yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            creator.EaseIntoPaintingView(1.0f);
            creator.Camera.aspect = (float)BuildingShapeCapture.ShotWidth / BuildingShapeCapture.ShotHeight;
            Canvas canvas = Object.FindFirstObjectByType<CreatorTabs>().GetComponentInParent<Canvas>().rootCanvas;
            foreach (Species.Entry species in Species.All)
            {
                if (!species.Playable) continue;
                Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Species);
                creator.SetSpecies(species.Key);
                creator.TurnToFront(1.0f);
                for (int i = 0; i < 30; i++) yield return null;
                Shoot($"species-creator-{species.Key}", creator.Camera, canvas);
                CharacterCreatorPlayTests.OpenTheDrawing();
                var beside = new Vector2(Screen.width - 4.0f, Screen.height * 0.5f);
                creator.PressAt(beside);
                creator.Drag(beside, new Vector2(560.0f, 0.0f));
                creator.Release();
                yield return null;
                Shoot($"species-creator-{species.Key}-turned", creator.Camera, canvas);
            }
        }

        [UnityTest]
        public IEnumerator RenderTheSpeciesPlayed()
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

            foreach (Species.Entry species in Species.All)
            {
                if (!species.Playable) continue;
                GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                    new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
                player.GetComponent<PlayerInputReader>().enabled = false;
                var inventory = player.GetComponent<Inventory>();
                if (inventory == null) inventory = player.AddComponent<Inventory>();
                inventory.ItemPrefabs = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab")
                    .GetComponentInChildren<Inventory>(true).ItemPrefabs;
                inventory.Storage = new Inventory.StorageSlot[Inventory.StorageSlotCount];
                var paint = new BodyPaint(CharacterCreator.EraseColour);
                paint.StandOn(SpeciesPaint.Of(species.Key));
                var save = new CharacterSave { Name = species.Key, Species = species.Key };
                save.SetPaint(paint.Encode());
                player.GetComponent<CharacterIdentity>().ApplyLook(save);

                var body = player.GetComponent<PlayerLocomotion>();
                yield return Move(body, new LocomotionInput(), 60);
                Round(camera, player.transform, $"species-{species.Key}-stand", behindToo: true);
                Close(camera, player.transform, $"species-{species.Key}-close-shoulder", new Vector3(0.45f, 1.85f, 0.0f));
                Close(camera, player.transform, $"species-{species.Key}-close-hip", new Vector3(0.1f, 0.85f, 0.0f));
                Close(camera, player.transform, $"species-{species.Key}-close-knee", new Vector3(0.15f, 0.4f, 0.0f));
                yield return Move(body, new LocomotionInput { Crouch = true }, 40);
                Round(camera, player.transform, $"species-{species.Key}-crouch", behindToo: false);
                yield return Move(body, new LocomotionInput { Move = Vector2.up, Sprint = true }, 70);
                Round(camera, player.transform, $"species-{species.Key}-run", behindToo: false);
                yield return Move(body, new LocomotionInput(), 60);
                foreach ((string name, string[] worn) in new[]
                {
                    ("dressed", new[] { ItemRegistry.TShirt, ItemRegistry.BlackJeans, ItemRegistry.WhiteSneaker }),
                    ("cloak", new[] { ItemRegistry.HoodedCloak }),
                    ("pack", new[] { ItemRegistry.TShirt, ItemRegistry.Jetpack }),
                })
                {
                    foreach (string item in worn) Assert.IsTrue(inventory.EquipItemId(item, player), $"{item} could not be put on");
                    yield return Move(body, new LocomotionInput(), 30);
                    Round(camera, player.transform, $"species-{species.Key}-{name}", behindToo: true);
                    Close(camera, player.transform, $"species-{species.Key}-close-{name}", new Vector3(0.0f, 1.9f, 0.0f));
                }
                Object.Destroy(player);
                yield return null;
            }
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
#endif
            yield return null;
        }

        private static IEnumerator Move(PlayerLocomotion body, LocomotionInput input, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                body.Tick(input, 1.0f / 60.0f);
                yield return null;
            }
        }

        private static void Close(Camera camera, Transform player, string name, Vector3 at)
        {
            Vector3 point = player.TransformPoint(at);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, point + player.forward * 1.5f + player.right * 0.8f + Vector3.up * 0.2f, point);
        }

        private static void Round(Camera camera, Transform player, string name, bool behindToo)
        {
            Vector3 middle = player.position + Vector3.up * 1.3f;
            Vector3 ahead = player.forward, side = player.right;
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, middle + ahead * 5.0f + side * 1.8f + Vector3.up * 0.4f, middle);
            if (behindToo)
            {
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name + "-behind", middle - ahead * 4.6f + side * 2.6f + Vector3.up * 0.6f, middle);
            }
        }

        /// <summary>A camera's picture with the creator's panel drawn into it.</summary>
        private static void Shoot(string name, Camera camera, Canvas canvas)
        {
            RenderMode modeWas = canvas.renderMode;
            Transform[] drawn = canvas.GetComponentsInChildren<Transform>(true);
            var layersWere = new int[drawn.Length];
            for (int i = 0; i < drawn.Length; i++)
            {
                layersWere[i] = drawn[i].gameObject.layer;
                drawn[i].gameObject.layer = camera.gameObject.layer;
            }
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1.0f;
            Canvas.ForceUpdateCanvases();
            Vector3 place = camera.transform.position;
            Quaternion turn = camera.transform.rotation;
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, place, place + turn * Vector3.forward);
            camera.transform.SetPositionAndRotation(place, turn);
            for (int i = 0; i < drawn.Length; i++)
            {
                drawn[i].gameObject.layer = layersWere[i];
            }
            canvas.renderMode = modeWas;
        }
    }
}
