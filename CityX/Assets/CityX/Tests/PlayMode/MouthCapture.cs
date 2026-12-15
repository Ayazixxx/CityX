using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: every mouth (docs/FACE_PARTS.md) on the species that can have it, at rest, half way and as far from its rest as it goes,
    /// from in front, from the side and from where the game is played (Logs/CityShots/mouth-*); and the creator's MOUTH page with each worn, and
    /// with a beard (mouth-creator-*). Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class MouthCapture
    {
        private Scene _title;

        [UnityTearDown]
        public IEnumerator CloseTheTitle()
        {
            if (_title.IsValid() && _title.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_title);
            }
        }

        [UnityTest]
        public IEnumerator RenderTheMouthsInTheCreator()
        {
            CaptureGuard.NeedsGraphics();
            Time.captureFramerate = 60;
            CharacterCreator creator = null;
            Canvas canvas = null;
            yield return CreatorShots.Open((title, opened, panel) => (_title, creator, canvas) = (title, opened, panel));
            Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Face);
            var chips = Object.FindFirstObjectByType<FacePartChips>();
            chips.Show(System.Array.FindIndex(chips.ChipFaces, f => f.name == $"Face{FacePage.MouthKey}Chip"));
            foreach ((string species, string mouth, string beard) in new[]
            {
                (Species.Human, Mouths.None, CharacterHair.None), (Species.Human, Mouths.Slit, CharacterHair.None), (Species.Human, Mouths.Grin, CharacterHair.None),
                (Species.Human, Mouths.Slit, CharacterHair.ValidBeards[1]), (Species.Human, Mouths.Grin, CharacterHair.ValidBeards[1]),
                (Species.Lizard, Mouths.Grin, CharacterHair.None), (Species.Robot, Mouths.Slit, CharacterHair.None),
            })
            {
                creator.SetSpecies(species);
                creator.SetMouth(mouth);
                creator.SetBeard(beard);
                creator.TurnToFront(1.0f);
                for (int i = 0; i < 90; i++) yield return null;   // long enough for the new mouth to have shown itself and gone back to rest
                CreatorShots.Shoot($"mouth-creator-{species}-{mouth}{(beard == CharacterHair.None ? "" : "-bearded")}", creator.Camera, canvas);
            }
        }

        [UnityTest]
        public IEnumerator RenderTheMouths()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            var stage = new FaceStage();
            foreach (string species in new[] { Species.Human, Species.Lizard })
            {
                foreach (FacePart mouth in Mouths.All)
                {
                    if (mouth.Key == Mouths.None || !mouth.Fits(species)) continue;
                    GameObject player = stage.Stand(species, new FaceLook { Mouth = mouth.Key });
                    for (int i = 0; i < 20; i++) yield return null;
                    FaceMouth worn = FaceMouth.On(player);
                    MeshFilter head = worn.GetComponent<MeshFilter>();
                    worn.enabled = false;
                    foreach ((string state, float open) in new[] { ("shut", 0.0f), ("half", 0.5f), ("open", 1.0f) })
                    {
                        head.sharedMesh = MouthShape.Load(mouth.Key).At(open);
                        stage.Shoot(player, $"mouth-{species}-{mouth.Key}-{state}");
                    }
                    Object.Destroy(player);
                    yield return null;
                }
            }
            stage.Close();
#endif
            yield return null;
        }
    }
}
