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
            foreach ((string name, string species, string mouth, string eyes, int apart, int up, int turn, bool flipped, int size) in new[]
            {
                ("round", Species.Human, Mouths.Slit, Eyes.Round, 0, 0, 0, false, 0), ("slant", Species.Human, Mouths.Slit, Eyes.Slant, 0, 0, 0, false, 0),
                ("slant-turned", Species.Human, Mouths.Slit, Eyes.Slant, 0, 0, -60, false, 0), ("slant-flipped", Species.Human, Mouths.Grin, Eyes.Slant, 6, 10, 0, true, 0),
                ("slant-upside-down", Species.Human, Mouths.Slit, Eyes.Slant, 4, 0, 180, false, 0), ("slant-in-one-another", Species.Human, Mouths.Slit, Eyes.Slant, Eyes.Nearest, 40, 0, false, 0),
                ("round-biggest", Species.Human, Mouths.Slit, Eyes.Round, 16, 14, 0, false, Eyes.Largest), ("slant-biggest", Species.Human, Mouths.Slit, Eyes.Slant, 18, 16, 0, false, Eyes.Largest),
                ("round-smallest", Species.Human, Mouths.Slit, Eyes.Round, 0, 0, 0, false, Eyes.Smallest), ("slant-smallest", Species.Human, Mouths.Slit, Eyes.Slant, 0, 0, 0, false, Eyes.Smallest),
                ("slant-low", Species.Robot, Mouths.None, Eyes.Slant, 40, -50, 30, false, 0), ("lizard", Species.Lizard, Mouths.Grin, Eyes.Slant, 10, 10, 0, false, 0),
                ("plastivore", Species.Plastivore, Mouths.None, Eyes.Slant, 0, 0, 0, false, 0), ("cyclops", Species.Cyclops, Mouths.None, Eyes.Slant, 0, 0, 0, false, 0),
            })
            {
                creator.SetSpecies(species);
                creator.SetMouth(mouth);
                creator.SetEyes(eyes);
                creator.PlaceEyes(apart, up);
                creator.TurnEyes(turn);
                creator.SizeEyes(size);
                if (creator.Face.EyesFlipped != flipped) creator.FlipEyes();
                creator.TurnToFront(1.0f);
                for (int i = 0; i < 90; i++) yield return null;   // long enough for what was just put on to have shown that it moves
                CreatorShots.Shoot("eyes-creator-" + name, creator.Camera, canvas);
            }
        }

        /// <summary>Holds a body's eyes so far shut.</summary>
        internal static void Shut(GameObject player, FaceLook look, float shut)
        {
            MeshFilter[] eyes = EyePlayTests.Drawn(player);
            for (int i = 0; i < eyes.Length; i++) eyes[i].sharedMesh = EyeShape.For(look, i == 0 ? -1 : 1).At(shut);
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
                    FaceLook look = new FaceLook { Eyes = eyes.Key, Mouth = Mouths.Slit }.On(species.Key);
                    GameObject player = stage.Stand(species.Key, look);
                    for (int i = 0; i < 20; i++) yield return null;
                    FaceEyes worn = FaceEyes.On(player);
                    worn.enabled = false;
                    foreach ((string state, float shut) in new[] { ("open", 0.0f), ("half", 0.5f), ("shut", 1.0f) })
                    {
                        Shut(player, look, shut);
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
