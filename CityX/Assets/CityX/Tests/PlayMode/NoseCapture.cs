using System.Collections;
using System.Linq;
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
            foreach (string nose in Noses.All.Skip(1).Select(n => n.Key))
            foreach ((string name, string species, string mouth, int up, int size) in new[]
            {
                ("usual", Species.Human, Mouths.Slit, 0, 0), ("lizard", Species.Lizard, Mouths.Grin, 0, 0), ("high-biggest", Species.Human, Mouths.Slit, 25, Noses.Largest),
                ("low-smallest", Species.Human, Mouths.None, -15, Noses.Smallest),
            })
            {
                creator.SetSpecies(species);
                creator.SetMouth(mouth);
                creator.SetEyes(Eyes.Slant);
                creator.SetNose(nose);
                creator.PlaceNose(up, size);
                creator.TurnToFront(1.0f);
                for (int i = 0; i < 90; i++) yield return null;   // long enough for what was just put on to have shown that it moves
                CreatorShots.Shoot($"nose-creator-{nose}-{name}", creator.Camera, canvas);
            }
        }

        /// <summary>The nose that stands out, from the side and from below and close to, and with everything on that comes near it (nose-with-*).</summary>
        [UnityTest]
        public IEnumerator RenderTheHumanNoseWithThingsOn()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            var stage = new FaceStage();
            var styles = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponentInChildren<CharacterHair>(true);
            foreach ((string name, string beard, string worn) in new[]
            {
                ("nothing", CharacterHair.None, null), ("moustache", CharacterHair.Moustache, null), ("full-beard", CharacterHair.FullBeard, null), ("glasses", CharacterHair.None, "ThreeDGlasses"),
                ("knight-helmet", CharacterHair.None, "KnightHelmet"), ("claw-skull", CharacterHair.None, "ClawSkull"), ("squirrel-mask", CharacterHair.None, "SquirrelMask"),
                ("plastic-bag", CharacterHair.None, "PlasticBag"), ("farmer-hat", CharacterHair.None, "FarmerHat"),
            })
            {
                GameObject player = stage.Stand(Species.Human, new FaceLook { Nose = Noses.Human, Eyes = Eyes.Round, Mouth = Mouths.Slit });
                var hair = player.AddComponent<CharacterHair>();
                hair.Head = BodySurface.Head(player.transform).transform.parent;
                hair.HairMaterial = styles.HairMaterial;
                hair.SetBeard(beard);
                if (worn != null)
                {
                    Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Wearables/{worn}.prefab"), new Vector3(30.0f, 0.5f, 30.0f), Quaternion.identity)
                        .GetComponent<IEquippableItem>().OnEquip(player, ItemInstanceData.None);
                }
                for (int i = 0; i < 20; i++) yield return null;
                stage.Shoot(player, "nose-with-" + name);
                stage.ShootClose(player, "nose-with-" + name);
                Object.Destroy(player);
                yield return null;
            }
            stage.Close();
#endif
            yield return null;
        }

        [UnityTest]
        public IEnumerator RenderTheNoses()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            var stage = new FaceStage();
            foreach (string nose in Noses.All.Skip(1).Select(n => n.Key))
            foreach ((string species, string eyes, string mouth) in new[]
            {
                (Species.Lizard, Eyes.Slant, Mouths.Grin), (Species.Lizard, Eyes.Round, Mouths.Slit), (Species.Human, Eyes.Round, Mouths.Slit), (Species.Robot, Eyes.Round, Mouths.Slit),
                (Species.Plastivore, Eyes.Slant, Mouths.Slit), (Species.Human, Eyes.None, Mouths.None),
            })
            {
                GameObject player = stage.Stand(species, new FaceLook { Nose = nose, Eyes = eyes, Mouth = mouth });
                for (int i = 0; i < 20; i++) yield return null;
                stage.Shoot(player, $"nose-{nose}-{species}-{eyes}-{mouth}");
                Object.Destroy(player);
                yield return null;
            }
            stage.Close();
#endif
            yield return null;
        }
    }
}
