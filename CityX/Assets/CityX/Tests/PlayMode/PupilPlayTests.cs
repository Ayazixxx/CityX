using System.Collections;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>
    /// Detailed and drawn pupils worn (docs/FACE_PARTS.md), and coloured and drawn in the title's creator: the colour on the eyes as it is picked, the
    /// pencil, the pad it opens, the drawing on the head as it is made, and a drawing kept while the round pupil is worn. By mouse: RedrawRealInputPlayTests.
    /// </summary>
    public sealed class PupilPlayTests
    {
        private GameObject _player, _other;
        private Scene _title;

        [UnityTearDown]
        public IEnumerator Clear()
        {
            if (_player != null) Object.Destroy(_player);
            if (_other != null) Object.Destroy(_other);
            if (_title.IsValid() && _title.isLoaded) yield return SceneManager.UnloadSceneAsync(_title);
            yield return null;
        }

        /// <summary>A drawing with one dot, a quarter of the eye to the right of its middle as it is looked at.</summary>
        internal static string ADot(Color32 colour)
        {
            var drawing = new PupilDrawing();
            drawing.Begin();
            drawing.Draw(new Vector2(96.0f, 64.0f), new Vector2(96.0f, 64.0f), 12.0f, colour);
            return drawing.Pack();
        }

        /// <summary>What is drawn on a body's eyes at a place on the pad, in its pixels.</summary>
        internal static Color32 OnTheEyes(GameObject body, int x, int y)
        {
            Material[] worn = EyePlayTests.Drawn(body).Select(e => e.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
            Assert.AreEqual(2, worn.Length);
            Assert.AreSame(worn[0], worn[1], "the two eyes are not alike");
            return ((Texture2D)worn[0].mainTexture).GetPixel(x, y);
        }

#if UNITY_EDITOR
        private static GameObject Spawn()
        {
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            player.GetComponent<PlayerInputReader>().enabled = false;
            player.GetComponent<PlayerLocomotion>().enabled = false;
            return player;
        }

        [UnityTest]
        public IEnumerator ADrawnPupilIsOnBothEyesBlinksWithThemAndIsSharedByEveryHeadThatHasIt()
        {
            _player = Spawn();
            _other = Spawn();
            var red = new Color32(220, 30, 30, 255);
            var look = new FaceLook { Eyes = Eyes.Round, PupilShape = Pupils.Drawn, DrawnPupil = ADot(red), Mouth = Mouths.Slit };
            FaceParts.Wear(_player, look);
            FaceParts.Wear(_other, look);
            yield return null;
            Assert.AreEqual(red, OnTheEyes(_player, 96, 64));
            Assert.AreEqual((Color32)Eyes.White, OnTheEyes(_player, 32, 64));
            Assert.AreEqual(Mouths.Slit, FaceMouth.Of(_player), "the drawing took the mouth's place");
            Assert.AreSame(EyePlayTests.Drawn(_player)[0].GetComponent<MeshRenderer>().sharedMaterial, EyePlayTests.Drawn(_other)[0].GetComponent<MeshRenderer>().sharedMaterial);

            FaceEyes eyes = FaceEyes.On(_player);
            MeshFilter drawn = EyePlayTests.Drawn(_player)[0];
            Assert.AreSame(EyeShape.For(look, -1).At(eyes.Shut), drawn.sharedMesh);
            eyes.Blink();
            for (float waited = 0.0f; eyes.Shut < 1.0f; waited += Time.deltaTime)
            {
                Assert.Less(waited, 2.0f, "they do not blink");
                yield return null;
            }
            Assert.AreSame(EyeShape.For(look, -1).At(1.0f), drawn.sharedMesh);

            look.PupilShape = Pupils.Circle;
            FaceParts.Wear(_player, look);
            yield return null;
            Assert.AreSame(EyeShape.For(look, -1).At(eyes.Shut), drawn.sharedMesh, "the round pupil did not come back");
            Assert.AreEqual(red, OnTheEyes(_other, 96, 64), "the other body lost its drawing");
        }

        [UnityTest]
        public IEnumerator TheDetailedPupilIsOnBothEyesInItsColourAndSharedByEveryHeadLikeIt()
        {
            _player = Spawn();
            _other = Spawn();
            var look = new FaceLook { Eyes = Eyes.Round, PupilShape = Pupils.Iris, Iris = Color.red };
            FaceParts.Wear(_player, look);
            FaceParts.Wear(_other, look);
            yield return null;
            const int Middle = IrisPupil.Size / 2;
            Assert.AreEqual((Color32)Eyes.White, OnTheEyes(_player, IrisPupil.Size - 6, Middle));
            Assert.AreEqual(Iris.Pupil, OnTheEyes(_player, Middle, Middle));
            Color32 iris = OnTheEyes(_player, Middle + Middle / 3, Middle);
            Assert.Greater(iris.r, 100);
            Assert.AreEqual(0, iris.g + iris.b, "the iris is not in the colour it was given");
            MeshFilter drawn = EyePlayTests.Drawn(_player)[0];
            Assert.AreSame(EyeShape.For(look, -1).At(FaceEyes.On(_player).Shut), drawn.sharedMesh);
            Assert.AreSame(drawn.GetComponent<MeshRenderer>().sharedMaterial, EyePlayTests.Drawn(_other)[0].GetComponent<MeshRenderer>().sharedMaterial);

            look.Iris = Color.green;
            FaceParts.Wear(_player, look);
            Assert.Greater(OnTheEyes(_player, Middle + Middle / 3, Middle).g, 100);
            Assert.AreEqual(iris, OnTheEyes(_other, Middle + Middle / 3, Middle), "one player's colour changed another's");
        }

        /// <summary>The hue strip colours the pupil that is worn as it is dragged, the black one too, and each pupil keeps the colour it was given.</summary>
        [UnityTest]
        public IEnumerator InTheCreatorAHueColoursThePupilThatIsWorn()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            var colour = Object.FindFirstObjectByType<PupilColourControls>(FindObjectsInactive.Include);
            yield return null;
            Assert.IsFalse(colour.Card.interactable, "a face with no eyes is asked their pupils' colour");

            creator.SetEyes(Eyes.Round);
            yield return null;
            Assert.IsTrue(colour.Card.interactable, "there is nowhere to pick the pupil's colour");
            Material worn = EyePlayTests.Drawn(creator.gameObject)[0].GetComponent<MeshRenderer>().sharedMaterial;
            Color32 OnThePlainEye() => ((Texture2D)worn.mainTexture).GetPixelBilinear(FaceColours.PlaceOf(FaceColours.Part.Pupil).x, 0.5f);
            Assert.AreEqual((Color32)Eyes.Black, OnThePlainEye());
            colour.Hue.value = 1.0f / 3.0f;
            Assert.Greater(OnThePlainEye().g, 150, "the black pupil stays black whatever the hue");
            Assert.Less(OnThePlainEye().r, 100);
            Color green = creator.Face.Pupil;

            creator.SetPupil(Pupils.Iris);
            yield return null;
            Assert.AreEqual(Eyes.Blue.b, colour.Current.b, 0.01f, "the picker does not show the iris's own colour");
            const int Middle = IrisPupil.Size / 2;
            Color32 Ring() => OnTheEyes(creator.gameObject, Middle + Middle / 3, Middle);
            Assert.Greater(Ring().b, Ring().r * 2);
            colour.Hue.value = 0.0f;
            Assert.Greater(Ring().r, Ring().b * 2, "the hue is not on the iris");
            Color red = creator.Face.Iris;

            creator.SetPupil(Pupils.Circle);
            yield return null;
            Assert.AreEqual(green, creator.Face.PupilColour, "the iris's colour is on the plain pupil too");
            Assert.AreEqual(green.g, colour.Current.g, 0.01f);
            creator.SetPupil(Pupils.Drawn);
            yield return null;
            Assert.IsFalse(colour.Card.interactable, "two pickers are up");
            creator.SetPupil(Pupils.Iris);
            yield return null;
            Assert.AreEqual(red, creator.Face.PupilColour);

            // A cyclops's own eye, which is the same iris: in the same colour, and picked in the same place.
            creator.SetPupil(Pupils.Circle);
            creator.SetSpecies(Species.Cyclops);
            yield return null;
            Assert.IsTrue(colour.Card.interactable, "a cyclops cannot pick its eye's colour");
            Color32 ball = CyclopsPlayTests.IrisOf(creator.gameObject);
            Assert.Greater(ball.r, ball.b * 2, "becoming a cyclops lost the iris's colour");
            colour.Hue.value = 1.0f / 3.0f;
            ball = CyclopsPlayTests.IrisOf(creator.gameObject);
            Assert.Greater(ball.g, ball.r * 2, "the hue is not on the cyclops's eye");
            Color picked = creator.Face.Iris;
            creator.SetSpecies(Species.Human);
            yield return null;
            Assert.AreEqual((picked, green), (creator.Face.Iris, creator.Face.PupilColour), "the cyclops's colour went on the plain pupil");
        }

        /// <summary>Choosing an eye's shape brings up the colour of its white, choosing a pupil the pupil's, and the white is on the eyes whatever pupil is.</summary>
        [UnityTest]
        public IEnumerator InTheCreatorTheWhiteOfTheEyeIsColouredWhereItsShapeIsChosen()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            GameObject body = creator.gameObject;
            var tabs = Object.FindFirstObjectByType<EyeBoxTabs>(FindObjectsInactive.Include);
            var white = Object.FindFirstObjectByType<EyeWhiteControls>(FindObjectsInactive.Include);
            var pupil = Object.FindFirstObjectByType<PupilColourControls>(FindObjectsInactive.Include);
            Button Eye(string eyes) => tabs.Eyes.Frames[System.Array.FindIndex(Eyes.All, e => e.Key == eyes)].GetComponent<Button>();
            Button Pupil(string shape) => tabs.Pupils.Frames[System.Array.FindIndex(Pupils.All, p => p.Key == shape)].GetComponent<Button>();
            Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Face);
            Object.FindFirstObjectByType<FacePartChips>().Show(0);
            yield return null;
            Assert.IsFalse(tabs.Tabs.interactable || white.Card.interactable, "a face with no eyes is asked the colour of their white");

            Eye(Eyes.Round).onClick.Invoke();
            yield return null;
            Assert.IsTrue(tabs.Tabs.interactable);
            Assert.IsTrue(white.Hue.IsInteractable(), "choosing an eye does not bring up the colour of its white");
            Assert.IsFalse(pupil.Hue.IsInteractable(), "two boxes are up, one over the other");
            white.Hue.value = 2.0f / 3.0f;
            Material plain = EyePlayTests.Drawn(body)[0].GetComponent<MeshRenderer>().sharedMaterial;
            Color32 blue = ((Texture2D)plain.mainTexture).GetPixel((int)FaceColours.Part.EyeWhite, 0);
            Assert.Greater(blue.b, blue.r * 2, "the hue is not on the white of the eye");
            Assert.AreEqual(blue, (Color32)creator.Face.EyeWhite);

            Pupil(Pupils.Iris).onClick.Invoke();
            yield return null;
            Assert.IsTrue(pupil.Hue.IsInteractable(), "choosing a pupil does not bring up its colour");
            Assert.IsFalse(white.Hue.IsInteractable());
            Assert.AreEqual(blue, OnTheEyes(body, IrisPupil.Size - 6, IrisPupil.Size / 2), "the white is another colour round the detailed pupil");

            Pupil(Pupils.Drawn).onClick.Invoke();
            yield return null;
            Assert.AreEqual(blue, OnTheEyes(body, 64, 64), "nor is it under a drawing");
            tabs.WhiteTab.GetComponent<Button>().onClick.Invoke();
            white.Adopt(Color.yellow);
            Assert.AreEqual((Color32)Color.yellow, OnTheEyes(body, 64, 64), "the white under a drawing cannot be coloured");
            tabs.PupilTab.GetComponent<Button>().onClick.Invoke();
            Pupil(Pupils.Circle).onClick.Invoke();
            Eye(Eyes.Slant).onClick.Invoke();
            white.Adopt(Color.green);
            Pupil(Pupils.Drawn).onClick.Invoke();
            yield return null;
            Assert.AreEqual((Color32)Color.green, OnTheEyes(body, 64, 64), "a drawing put back on has the white it had when it was taken off");

            creator.SetSpecies(Species.Cyclops);
            tabs.Show(pupil: false);
            yield return null;
            Assert.IsFalse(tabs.Tabs.interactable, "a cyclops is offered eyes to colour");
            Assert.IsTrue(pupil.Hue.IsInteractable(), "a cyclops cannot pick its iris's colour");
        }

        [UnityTest]
        public IEnumerator InTheCreatorThePencilOpensThePadAndWhatIsDrawnIsOnTheHeadAndKept()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            GameObject body = creator.gameObject;
            var pad = Object.FindFirstObjectByType<PupilPad>(FindObjectsInactive.Include);
            FacePartTiles tiles = Object.FindObjectsByType<FacePartTiles>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.Of == FacePartTiles.Kind.Pupil);
            Button Tile(string pupil) => tiles.Frames[System.Array.FindIndex(Pupils.All, p => p.Key == pupil)].GetComponent<Button>();
            Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Face);
            Object.FindFirstObjectByType<FacePartChips>().Show(0);
            yield return null;
            Assert.IsFalse(Tile(Pupils.Drawn).IsInteractable(), "a face with no eyes is offered pupils");

            creator.SetEyes(Eyes.Round);
            yield return null;
            Assert.IsTrue(Tile(Pupils.Drawn).IsInteractable());
            Assert.AreEqual(CreatorPageKit.TileLit, tiles.Frames[0].color, "the round pupil is not the one worn at first");
            Assert.IsFalse(pad.Panel.interactable, "the pad is up for the round pupil");

            Tile(Pupils.Drawn).onClick.Invoke();
            yield return null;
            Assert.IsTrue(pad.Panel.interactable, "the pencil does not open the pad");
            Assert.AreEqual((Color32)Eyes.White, OnTheEyes(body, 64, 64), "the pad does not begin with a blank eye");
            Assert.AreSame(creator.PupilPicture, pad.GetComponent<RawImage>().texture, "the pad does not show what is on the head");
            Assert.IsFalse(creator.HasEdits);

            var green = new Color32(20, 200, 60, 255);
            var at = new Vector2(96.0f, 64.0f);
            creator.Pupil.Begin();
            creator.Pupil.Draw(at, at, 12.0f, green);
            creator.ShowThePupil(finished: true);
            Assert.AreEqual(green, OnTheEyes(body, 96, 64), "what is drawn is not on the head");
            Assert.IsTrue(creator.HasEdits, "the drawing would be thrown away without a word");
            string kept = creator.Face.DrawnPupil;
            Assert.IsNotEmpty(kept);

            pad.Use(PupilPad.Tool.Undo);
            Assert.AreEqual((Color32)Eyes.White, OnTheEyes(body, 96, 64));
            Assert.IsEmpty(creator.Face.DrawnPupil, "the undone drawing would be saved");
            pad.Use(PupilPad.Tool.Redo);
            Assert.AreEqual(kept, creator.Face.DrawnPupil);

            Tile(Pupils.Circle).onClick.Invoke();
            yield return null;
            Assert.IsFalse(pad.Panel.interactable, "the pad stays up over the round pupil");
            Assert.AreEqual(Pupils.Circle, creator.Face.PupilShape);
            creator.PlaceEyes(12, 4);
            Tile(Pupils.Drawn).onClick.Invoke();
            yield return null;
            Assert.AreEqual(green, OnTheEyes(body, 96, 64), "the drawing was lost while the round pupil was worn");

            creator.SetSpecies(Species.Cyclops);
            yield return null;
            Assert.IsFalse(pad.Panel.interactable, "a cyclops, who can have no premade eyes, is asked to draw in them");
            creator.SetSpecies(Species.Lizard);
            yield return null;
            Assert.AreEqual(green, OnTheEyes(body, 96, 64), "another species lost the drawing");
        }
#endif
    }
}
