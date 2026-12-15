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
    /// Not a test: every pair of eyes (docs/FACE_PARTS.md) on the species that can have them, open, half shut and shut (Logs/CityShots/eyes-*); and
    /// the creator's EYES page with them put in other places (eyes-creator-*). Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class EyeCapture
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
        public IEnumerator RenderTheEyesInTheCreator()
        {
            CaptureGuard.NeedsGraphics();
            Time.captureFramerate = 60;
            CharacterCreator creator = null;
            Canvas canvas = null;
            yield return CreatorShots.Open((title, opened, panel) => (_title, creator, canvas) = (title, opened, panel));
            Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Face);
            Object.FindFirstObjectByType<FacePartChips>().Show(0);
            foreach ((string name, string species, string mouth, int apart, int up) in new[]
            {
                ("human", Species.Human, Mouths.Slit, 0, 0), ("human-wide-low", Species.Human, Mouths.Slit, 30, -16),
                ("human-close-high", Species.Human, Mouths.Grin, Eyes.Nearest, 30), ("robot", Species.Robot, Mouths.Slit, 0, 0),
                ("lizard", Species.Lizard, Mouths.Grin, 10, 10), ("plastivore", Species.Plastivore, Mouths.None, 0, 0), ("cyclops", Species.Cyclops, Mouths.None, 0, 0),
            })
            {
                creator.SetSpecies(species);
                creator.SetMouth(mouth);
                creator.SetEyes(Eyes.Round);
                creator.PlaceEyes(apart, up);
                creator.TurnToFront(1.0f);
                for (int i = 0; i < 90; i++) yield return null;   // long enough for what was just put on to have shown that it moves
                CreatorShots.Shoot("eyes-creator-" + name, creator.Camera, canvas);
            }
        }

        [UnityTest]
        public IEnumerator RenderTheEyes()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            var stage = new FaceStage();
            foreach (FacePart eyes in Eyes.All)
            {
                foreach (Species.Entry species in Species.All)
                {
                    if (eyes.Key == Eyes.None || !eyes.Fits(species.Key)) continue;
                    GameObject player = stage.Stand(species.Key, new FaceLook { Eyes = eyes.Key, Mouth = Mouths.Slit });
                    for (int i = 0; i < 20; i++) yield return null;
                    FaceEyes worn = FaceEyes.On(player);
                    worn.enabled = false;
                    foreach ((string state, float shut) in new[] { ("open", 0.0f), ("half", 0.5f), ("shut", 1.0f) })
                    {
                        foreach (MeshFilter eye in EyePlayTests.Drawn(player)) eye.sharedMesh = EyeShape.At(shut);
                        stage.Shoot(player, $"eyes-{species.Key}-{eyes.Key}-{state}");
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
