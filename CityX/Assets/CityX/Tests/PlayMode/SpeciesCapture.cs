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
            CharacterCreator creator = null;
            Canvas canvas = null;
            yield return CreatorShots.Open((title, opened, panel) => (_title, creator, canvas) = (title, opened, panel));
            foreach (Species.Entry species in Species.All)
            {
                if (!species.Playable) continue;
                Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Species);
                creator.SetSpecies(species.Key);
                creator.TurnToFront(1.0f);
                for (int i = 0; i < 30; i++) yield return null;
                CreatorShots.Shoot($"species-creator-{species.Key}", creator.Camera, canvas);
                CharacterCreatorPlayTests.OpenTheDrawing();
                var beside = new Vector2(Screen.width - 4.0f, Screen.height * 0.5f);
                creator.PressAt(beside);
                creator.Drag(beside, new Vector2(560.0f, 0.0f));
                creator.Release();
                yield return null;
                CreatorShots.Shoot($"species-creator-{species.Key}-turned", creator.Camera, canvas);
            }
        }

        /// <summary>A lizard with its belly and scales poured other colours (belly-*.png), from the front and turned: the fade between them.</summary>
        [UnityTest]
        public IEnumerator RenderTheLizardsBellyPoured()
        {
            CaptureGuard.NeedsGraphics();
            Time.captureFramerate = 60;
            CharacterCreator creator = null;
            Canvas canvas = null;
            yield return CreatorShots.Open((title, opened, panel) => (_title, creator, canvas) = (title, opened, panel));
            CharacterCreatorPlayTests.OpenTheDrawing();
            creator.SetSpecies(Species.Lizard);
            creator.Current = CharacterCreator.Tool.Bucket;
            creator.HoldingStill = true;
            var gold = new Color(0.95f, 0.75f, 0.2f);
            foreach ((string name, Color? belly, Color? scales) in new (string, Color?, Color?)[]
            {
                ("own", null, null), ("gold", gold, null), ("red-black", new Color(0.8f, 0.1f, 0.08f), new Color(0.08f, 0.08f, 0.1f)),
                ("white-blue", new Color(0.95f, 0.95f, 0.95f), new Color(0.1f, 0.3f, 0.8f)), ("purple-orange", new Color(0.4f, 0.15f, 0.6f), new Color(0.95f, 0.45f, 0.08f)),
            })
            {
                creator.TurnToFront(1.0f);
                yield return null;
                if (belly != null) yield return SpeciesPlayTests.PourAt(creator, belly.Value, CharacterCreatorPlayTests.ChestOnScreen(creator));
                if (scales != null) yield return SpeciesPlayTests.PourAt(creator, scales.Value, SpeciesPlayTests.OnTheHead(creator));
                for (int notch = 0; notch < 7; notch++) creator.ZoomAt(CharacterCreatorPlayTests.ChestOnScreen(creator), closer: true);
                for (int i = 0; i < 10; i++) yield return null;
                CreatorShots.Shoot($"belly-{name}", creator.Camera, canvas);
                var beside = new Vector2(Screen.width - 4.0f, Screen.height * 0.5f);
                creator.PressAt(beside);
                creator.Drag(beside, new Vector2(150.0f, 0.0f));
                creator.Release();
                yield return null;
                CreatorShots.Shoot($"belly-{name}-turned", creator.Camera, canvas);
                creator.PressAt(beside);
                creator.Drag(beside, new Vector2(120.0f, 140.0f));
                creator.Release();
                yield return null;
                CreatorShots.Shoot($"belly-{name}-below", creator.Camera, canvas);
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
    }
}
