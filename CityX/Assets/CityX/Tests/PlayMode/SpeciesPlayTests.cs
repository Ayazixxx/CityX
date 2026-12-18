using System.Collections;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The species worn (docs/SPECIES.md): on the body played, going to one and back to human; under clothes, which hide a robot's shells as they
    /// hide the skin; and in the creator, where choosing one changes the body, keeps what is drawn, and lets its tail or its shells be painted.
    /// </summary>
    public sealed class SpeciesPlayTests
    {
        private GameObject _player;
        private Scene _title;

        [UnityTearDown]
        public IEnumerator Clear()
        {
            if (_player != null) Object.Destroy(_player);
            if (_title.IsValid() && _title.isLoaded) yield return SceneManager.UnloadSceneAsync(_title);
            yield return null;
        }

#if UNITY_EDITOR
        private SkinnedMeshRenderer SpawnThePlayer()
        {
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerLocomotion>().enabled = false;
            return BodySurface.Skin(_player.transform);
        }

        private static T PutOn<T>(GameObject player, string prefab) where T : MonoBehaviour, Items.IEquippableItem
        {
            var worn = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Wearables/{prefab}.prefab")).GetComponent<T>();
            Assert.IsNotNull(worn, $"{prefab} is not what this test wears");
            worn.OnEquip(player, Items.ItemInstanceData.None);
            return worn;
        }

        private static long Triangles(SkinnedMeshRenderer skin) => skin.sharedMesh.GetIndexCount(0) / 3;

        [UnityTest]
        public IEnumerator EachSpeciesCanBePutOnAndHumanLeavesTheBodyAsItWasBuilt()
        {
            SkinnedMeshRenderer skin = SpawnThePlayer();
            Mesh built = skin.sharedMesh;
            int bones = _player.GetComponentsInChildren<Transform>(true).Length;
            foreach (string species in new[] { Species.Lizard, Species.Cyclops, Species.Cactarian, Species.Robot, Species.Plastivore, Species.Cyclops, Species.Robot, Species.Cactarian, Species.Lizard })
            {
                SpeciesBody.Wear(_player, species);
                yield return null;
                Assert.AreEqual(species, SpeciesBody.Of(_player));
                Assert.AreNotSame(built, skin.sharedMesh, $"a {species} is drawn as a human");
                Assert.AreEqual(built.GetIndexCount(0), skin.sharedMesh.GetIndexCount(0));
                SpeciesBody worn = SpeciesBody.On(_player);
                Assert.AreEqual(species != Species.Plastivore, worn.Parts != null, $"{species}'s parts");
                Assert.AreEqual(species == Species.Lizard, worn.Parts != null && worn.Parts.GetComponent<TailSway>() != null);
                foreach (Renderer surface in BodySurface.Renderers(_player.transform))
                {
                    Assert.AreEqual(species != Species.Robot, surface.material.IsKeywordEnabled(SpeciesBody.ScalesKeyword), $"what is under the paint of {species}'s {surface.name}");
                    if (species != Species.Robot)
                    {
                        string picture = species == Species.Lizard ? "LizardScales" : species == Species.Cyclops ? "CyclopsFlesh" : species == Species.Cactarian ? "CactarianSkin" : "PlastivoreBones";
                        Assert.AreEqual(picture, surface.material.GetTexture(SpeciesBody.ScalesProperty).name, $"{species}'s {surface.name}");
                    }
                }
            }
            SpeciesBody.Wear(_player, Species.Human);
            yield return null;
            Assert.AreSame(built, skin.sharedMesh, "going back to human did not give the body back");
            Assert.AreEqual("HumanSkin", skin.material.GetTexture(SpeciesBody.ScalesProperty).name, "a human kept what another species has under its paint");
            Assert.IsTrue(skin.material.IsKeywordEnabled(SpeciesBody.ScalesKeyword), "going back to human lost the lines of a human's skin");
            Assert.AreEqual(bones, _player.GetComponentsInChildren<Transform>(true).Length, "something of another species was left hanging on the body");
        }

        /// <summary>The soft lines of a human's chest, belly and limbs (SourceArt/HumanSkin) are on a body that was never anything else, which needs no component for them.</summary>
        [UnityTest]
        public IEnumerator AHumanWhoWasNeverAnotherSpeciesShowsTheLinesOfTheirSkin()
        {
            SkinnedMeshRenderer skin = SpawnThePlayer();
            Mesh built = skin.sharedMesh;
            SpeciesBody.Wear(_player, Species.Human);
            yield return null;
            Assert.IsNull(SpeciesBody.On(_player), "a human needs no species component");
            Assert.AreSame(built, skin.sharedMesh, "the lines are a picture: no point of the body moves, so clothes fit as they did");
            foreach (Renderer surface in BodySurface.Renderers(_player.transform))
            {
                Assert.IsTrue(surface.sharedMaterial.IsKeywordEnabled(SpeciesBody.ScalesKeyword), $"{surface.name} shows no lines");
                Assert.AreEqual("HumanSkin", surface.sharedMaterial.GetTexture(SpeciesBody.ScalesProperty).name, surface.name);
            }
        }

        [UnityTest]
        public IEnumerator AShirtHidesTheRobotsShellsUnderItAndTakenOffGivesThemBack()
        {
            SkinnedMeshRenderer skin = SpawnThePlayer();
            SpeciesBody.Wear(_player, Species.Robot);
            SkinnedMeshRenderer parts = SpeciesBody.On(_player).Parts;
            long wholeParts = Triangles(parts), wholeSkin = Triangles(skin);
            var shirt = PutOn<SkinnedGarment>(_player, "TShirt");
            yield return null;
            Assert.Less(Triangles(skin), wholeSkin);
            Assert.Less(Triangles(parts), wholeParts * 0.9f, "the shells under the shirt are still drawn");
            Assert.Greater(Triangles(parts), wholeParts * 0.3f, "the shirt hid the robot's legs as well");
            shirt.OnUnequip(_player);
            yield return null;
            Assert.AreEqual(wholeParts, Triangles(parts), "the shells did not come back when the shirt came off");
            Assert.AreEqual(wholeSkin, Triangles(skin));
        }

        [UnityTest]
        public IEnumerator ChangingSpeciesWhileDressedKeepsWhatTheClothesHideHidden()
        {
            SkinnedMeshRenderer skin = SpawnThePlayer();
            Mesh built = skin.sharedMesh;
            var shirt = PutOn<SkinnedGarment>(_player, "TShirt");
            yield return null;
            long covered = Triangles(skin);
            foreach (string species in new[] { Species.Robot, Species.Lizard, Species.Cyclops, Species.Plastivore })
            {
                SpeciesBody.Wear(_player, species);
                yield return null;
                Assert.AreEqual(covered, Triangles(skin), $"a dressed {species} is cut otherwise than a human");
            }
            SpeciesBody.Wear(_player, Species.Human);
            shirt.OnUnequip(_player);
            yield return null;
            Assert.AreSame(built, skin.sharedMesh, "undressed and human again, the body is not the one it was");
        }

        [UnityTest]
        public IEnumerator UnderACloakOnlyTheHeadsCollarTheHandsAndTheFeetAreDrawnOnEverySpecies()
        {
            SkinnedMeshRenderer skin = SpawnThePlayer();
            long whole = Triangles(skin);
            var cloak = PutOn<HoodedCloak>(_player, "HoodedCloak");
            yield return null;
            long cloaked = Triangles(skin);
            Assert.Less(cloaked, whole);
            Assert.Greater(cloaked, whole / 4, "the cloak hid the hands or the feet");
            AssertNoShoulders(skin);
            SpeciesBody.Wear(_player, Species.Robot);
            yield return null;
            Assert.AreEqual(cloaked, Triangles(skin), "a cloaked robot's skin is cut otherwise than a human's");
            SkinnedMeshRenderer parts = SpeciesBody.On(_player).Parts;
            AssertNoShoulders(parts);
            cloak.OnUnequip(_player);
            yield return null;
            Assert.AreEqual(whole, Triangles(skin), "the body did not come back from under the cloak");
            Assert.AreSame(SpeciesBody.On(_player).WholeParts, parts.sharedMesh);
        }

        /// <summary>The neck is drawn as far out as the hood lies over it, the shoulders beside it are not.</summary>
        private static void AssertNoShoulders(SkinnedMeshRenderer drawn)
        {
            const float neck = 0.36f;
            Vector3[] points = drawn.sharedMesh.vertices;
            Assert.IsFalse(drawn.sharedMesh.triangles.Any(v => Mathf.Abs(points[v].x) > neck && points[v].y > 1.6f), $"the {drawn.name}'s shoulders are drawn under the cloak");
        }

        [UnityTest]
        public IEnumerator TheTailStaysOffTheFloor()
        {
            SpawnThePlayer();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_player.transform, false);
            floor.transform.SetParent(null, true);
            floor.transform.position = _player.transform.position + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(20.0f, 1.0f, 20.0f);
            SpeciesBody.Wear(_player, Species.Lizard);
            var look = new GameObject("Cam").AddComponent<Camera>();
            look.transform.position = _player.transform.position + new Vector3(0.0f, 2.0f, -6.0f);
            look.transform.LookAt(_player.transform.position + Vector3.up);
            Transform root = SpeciesBody.On(_player).Parts.GetComponent<TailSway>().Root;
            for (int i = 0; i < 90; i++) yield return null;
            foreach (Transform bone in root.GetComponentsInChildren<Transform>())
            {
                Assert.Greater(bone.position.y, _player.transform.position.y, $"{bone.name} is under the floor");
            }
            Object.Destroy(look.gameObject);
            Object.Destroy(floor);
        }

        private IEnumerator OpenTheCreator(System.Action<CharacterCreator> got)
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            got(Object.FindFirstObjectByType<CharacterCreator>());
        }

        [UnityTest]
        public IEnumerator TheCreatorOpensOnTheSpeciesAndPressingOneMakesTheBodyItWithTheDrawingKept()
        {
            CharacterCreator creator = null;
            yield return OpenTheCreator(c => creator = c);
            var tabs = Object.FindFirstObjectByType<CreatorTabs>();
            Assert.AreEqual(CreatorTabs.Species, tabs.Current, "the creator does not open on the species");
            Assert.AreEqual(Species.Human, creator.Species);

            CharacterCreatorPlayTests.OpenTheDrawing();
            creator.Colour = Color.red;
            creator.BrushRadiusPixels = 8;
            creator.PressAt(CharacterCreatorPlayTests.ChestOnScreen(creator));
            creator.Release();
            yield return null;
            int red = Reds(creator);
            Assert.Greater(red, 0, "nothing was drawn, so this would prove nothing");

            foreach (string species in new[] { Species.Lizard, Species.Robot, Species.Cyclops, Species.Plastivore, Species.Human })
            {
                ButtonAction row = Object.FindObjectsByType<ButtonAction>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .First(b => b.Action == ButtonAction.Kind.CreatorSpecies && Species.All[b.Value].Key == species);
                row.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual(species, creator.Species, $"pressing {species} made the body something else");
                Assert.AreEqual(species, SpeciesBody.Of(creator.gameObject));
                Assert.AreEqual(red, Reds(creator), $"becoming a {species} changed what had been drawn");
                UnityEngine.UI.Text traits = Object.FindFirstObjectByType<SpeciesRows>().Traits;
                Assert.AreEqual(SpeciesTraits.Lines(species).Length > 0, traits.gameObject.activeInHierarchy, $"what a {species} is good and bad at");
            }
        }

        private static int Reds(CharacterCreator creator)
        {
            creator.Paint.Apply();
            return creator.Paint.Atlas.GetPixels32().Count(t => t.r == 255 && t.g == 0 && t.b == 0);
        }

        /// <summary>
        /// Owner, 2026-12-16: "have whatever color you put as the tummy gradient blend into whatever color you select as the outer scales color". With the
        /// creator's own clicks, the tail on the body: its underside takes the belly's colour with it ("yes fill the tail strip too").
        /// </summary>
        [UnityTest]
        public IEnumerator TheBucketFillsALizardsBellyAndItsScalesAndMixesTheFadeBetweenThem()
        {
            CharacterCreator creator = null;
            yield return OpenTheCreator(c => creator = c);
            CharacterCreatorPlayTests.OpenTheDrawing();
            creator.SetSpecies(Species.Lizard);
            creator.HoldingStill = true;
            yield return null;
            creator.Current = CharacterCreator.Tool.Bucket;
            Color32 red = Color.red, blue = Color.blue;
            yield return PourAt(creator, red, CharacterCreatorPlayTests.ChestOnScreen(creator));
            yield return PourAt(creator, blue, OnTheHead(creator));

            SpeciesPaint lizard = SpeciesPaint.Of(Species.Lizard);
            Color32[] texels = creator.Paint.Atlas.GetPixels32();
            int fade = 0, underTheTail = 0, wrong = 0;
            for (int i = 0; i < texels.Length; i++)
            {
                float belly = lizard.BellyAt(i, out bool tail);
                if (belly <= 0.0f || (tail && i / PaintAtlas.Width < 512)) continue;   // (the tail's strip starts there; the rows before it are a margin nothing draws)
                fade++;
                if (tail) underTheTail++;
                Color32 mixed = SpeciesPaint.Mix(blue, red, belly);
                if (Mathf.Abs(mixed.r - texels[i].r) + Mathf.Abs(mixed.g - texels[i].g) + Mathf.Abs(mixed.b - texels[i].b) > 6) wrong++;
            }
            Assert.Greater(fade, 10000, "the lizard has no belly");
            Assert.Greater(underTheTail, fade / 50, "too little of it is under the tail for this to notice that going wrong");
            Assert.Less(wrong, fade / 100, $"{wrong} of the {fade} places on the belly and its fade are not the two colours mixed");
        }

        /// <summary>The bone of the head, on the screen: the face is all scales.</summary>
        internal static Vector2 OnTheHead(CharacterCreator creator) => creator.Camera.WorldToScreenPoint(creator.HeadRenderer.bounds.center);

        internal static IEnumerator PourAt(CharacterCreator creator, Color colour, Vector2 screen)
        {
            creator.Colour = colour;
            creator.PressAt(screen);
            creator.Release();
            while (creator.Paint.BucketFilling) yield return null;
        }

        [UnityTest]
        public IEnumerator TheBrushPaintsALizardsTailAndARobotsShells()
        {
            CharacterCreator creator = null;
            yield return OpenTheCreator(c => creator = c);
            CharacterCreatorPlayTests.OpenTheDrawing();
            creator.EaseIntoPaintingView(1.0f);
            creator.Colour = Color.red;
            creator.BrushRadiusPixels = 4;

            creator.SetSpecies(Species.Lizard);
            creator.HoldingStill = true;
            creator.RotationPivot.localRotation *= Quaternion.Euler(0.0f, 90.0f, 0.0f);
            yield return null;
            Transform tail = SpeciesBody.On(creator.gameObject).Parts.GetComponent<TailSway>().Root;
            Transform middle = tail.GetComponentsInChildren<Transform>().First(b => b.name == "TailBone5");
            creator.PressAt(creator.Camera.WorldToScreenPoint(middle.position));
            creator.Release();
            yield return null;
            Assert.Greater(Reds(creator), 0, "a press on the tail painted nothing");

            creator.Undo();
            creator.RotationPivot.localRotation *= Quaternion.Euler(0.0f, -90.0f, 0.0f);
            creator.SetSpecies(Species.Robot);
            yield return null;
            Assert.AreEqual(0, Reds(creator));
            creator.PressAt(CharacterCreatorPlayTests.ChestOnScreen(creator));
            creator.Release();
            yield return null;
            Assert.Greater(Reds(creator), 0, "a press on the robot's chest painted nothing");
        }
#endif
    }
}
