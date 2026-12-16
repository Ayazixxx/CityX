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
    /// Not a test: every nose (docs/FACE_PARTS.md) on the species that can have it, with eyes and a mouth (Logs/CityShots/nose-*); and the creator's NOSE
    /// page with it put in other places (nose-creator-*). Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class NoseCapture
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
        public IEnumerator RenderTheNosesInTheCreator()
        {
            CaptureGuard.NeedsGraphics();
            Time.captureFramerate = 60;
            CharacterCreator creator = null;
            Canvas canvas = null;
            yield return CreatorShots.Open((title, opened, panel) => (_title, creator, canvas) = (title, opened, panel));
            Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Face);
            Object.FindFirstObjectByType<FacePartChips>().ShowThePageOf(CharacterCreator.Part.Nose);
            foreach ((string name, string species, string mouth, int up, int size) in new[]
            {
                ("usual", Species.Human, Mouths.Slit, 0, 0), ("lizard", Species.Lizard, Mouths.Grin, 0, 0), ("high-biggest", Species.Human, Mouths.Slit, 25, Noses.Largest),
                ("low-smallest", Species.Human, Mouths.None, -15, Noses.Smallest),
            })
            {
                creator.SetSpecies(species);
                creator.SetMouth(mouth);
                creator.SetEyes(Eyes.Slant);
                creator.SetNose(Noses.Slits);
                creator.PlaceNose(up, size);
                creator.TurnToFront(1.0f);
                for (int i = 0; i < 90; i++) yield return null;   // long enough for what was just put on to have shown that it moves
                CreatorShots.Shoot("nose-creator-" + name, creator.Camera, canvas);
            }
        }

        [UnityTest]
        public IEnumerator RenderTheNoses()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            var stage = new FaceStage();
            foreach ((string species, string eyes, string mouth) in new[]
            {
                (Species.Lizard, Eyes.Slant, Mouths.Grin), (Species.Lizard, Eyes.Round, Mouths.Slit), (Species.Human, Eyes.Round, Mouths.Slit), (Species.Robot, Eyes.Round, Mouths.Slit),
                (Species.Plastivore, Eyes.Slant, Mouths.Slit), (Species.Human, Eyes.None, Mouths.None),
            })
            {
                GameObject player = stage.Stand(species, new FaceLook { Nose = Noses.Slits, Eyes = eyes, Mouth = mouth });
                for (int i = 0; i < 20; i++) yield return null;
                stage.Shoot(player, $"nose-{species}-{eyes}-{mouth}");
                Object.Destroy(player);
                yield return null;
            }
            stage.Close();
#endif
            yield return null;
        }
    }
}
