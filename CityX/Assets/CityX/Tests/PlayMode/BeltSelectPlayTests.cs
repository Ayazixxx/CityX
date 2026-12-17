using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>
    /// The character list on the conveyor belt (CharacterSelect, docs/CHARACTER_SELECT.md; owner, 2026-11-11: "build the conveyer belt
    /// character select", "make it so a create new button is on screen always and when you press it ... it just rolls in an empty character
    /// to the center of the screen for you and you start the customizing", "make it so i can still boot from the first start scene where you
    /// control the conveyer belt somehow (for test purposes)"), in the real title scene with real keys and a real pointer.
    /// </summary>
    public sealed class BeltSelectPlayTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Mouse _mouse;
        private Scene _scene;
        private TitleScreen _title;
        private CharacterSelect _select;
        private BeltIntro _belt;
        private BeltIntroPlayTests.Server _server;
        private ICharacterSource _sourceWas;
        private bool _firstStartWas;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _sourceWas = CharacterSources.Current;
            _firstStartWas = TitleScreen.BeltOnFirstStart;
            Time.captureFramerate = 60;
        }

        [UnityTearDown]
        public IEnumerator CloseTheTitle()
        {
            CharacterSources.Current = _sourceWas;
            TitleScreen.BeltOnFirstStart = _firstStartWas;
            PlayerPrefs.DeleteKey(TitleScreen.FirstStartRequest);
            if (_scene.IsValid() && _scene.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
        }

        /// <summary>The title scene on a server with <paramref name="characters"/> made, Made0 the first; on the character list unless not.</summary>
        private IEnumerator Open(int characters, bool showList = true)
        {
            _server = new BeltIntroPlayTests.Server();
            for (int i = 0; i < characters; i++)
            {
                _server.Characters.Add(CharacterSave.Create("Made" + i, CharacterSave.DefaultSkin));
            }
            CharacterSources.Current = _server;
            TitleScreen.BeltOnFirstStart = false;
            yield return CharacterCreatorPlayTests.LoadTitle();
            _scene = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            _title = Object.FindFirstObjectByType<TitleScreen>();
            Assert.IsNotNull(_title, "the title scene has no TitleScreen");
            _select = _title.Select;
            _belt = _title.CreatorPanel.GetComponent<BeltIntro>();
            Assert.IsNotNull(_select.Lineup, "the character list stands nobody on the belt: rebuild the title scene");
            if (showList)
            {
                _title.Show(TitleScreen.Panel.CharacterSelect);
                yield return Frames(3);
            }
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        private IEnumerator UntilSettled()
        {
            for (float waited = 0.0f; waited < 4.0f && !_select.Line.Settled; waited += Time.deltaTime)
            {
                yield return null;
            }
            Assert.IsTrue(_select.Line.Settled, "the belt never came to rest");
        }

        private float AcrossTheScreen(Transform thing) => _belt.MakingCamera.WorldToViewportPoint(thing.position).x;

        private void PressButton(string name)
        {
            Transform found = TransformSearch.FindDeep(_select.transform, name);
            Assert.IsNotNull(found, $"no {name} on the character list");
            Assert.IsTrue(found.gameObject.activeInHierarchy, $"{name} is not on the screen");
            found.GetComponent<Button>().onClick.Invoke();
        }

        /// <summary>
        /// Owner, 2026-11-15: "add a pencil icon next to the trash icon to redraw". The pencil on the card opens the chosen character in the redraw
        /// creator with its own look; CANCEL changes nothing; SAVE sends the new look to the server and the figure on the belt wears it.
        /// </summary>
        [UnityTest]
        public IEnumerator ThePencilRedrawsTheChosenCharacterAndSaveKeepsTheNewLook()
        {
            yield return Open(2);
            CharacterSave chosen = _server.Characters[0];
            chosen.HairStyle = CharacterHair.ValidStyles[1];
            chosen.Beard = CharacterHair.FullBeard;
            _select.Refresh();
            yield return Frames(3);
            yield return Tap(_keyboard.enterKey);
            yield return Frames(30);
            Assert.AreEqual(CharacterSelect.Mode.Inspecting, _select.Showing);

            PressButton("PencilButton");
            yield return Frames(3);
            Assert.AreEqual(CharacterSelect.Mode.Redrawing, _select.Showing, "the pencil did not open the redraw");
            Assert.IsNotNull(_select.RedrawOverlay, "no redraw creator");
            Assert.IsFalse(_select.CardPanel.activeSelf, "the card is still up under the redraw creator");
            CreatorOverlays overlays = _select.RedrawOverlay.GetComponent<CreatorOverlays>();
            Assert.AreEqual(chosen.HairStyle, overlays.Creator.HairStyle, "the redraw does not open on the character's own hair");
            // Owner, 2026-11-15: "make sure there isnt a new hair overlapping with the old one".
            Transform redrawnHead = TransformSearch.FindDeep(overlays.Creator.RotationPivot, "head");
            int hairs = 0, beards = 0;
            foreach (Transform child in redrawnHead)
            {
                if (child.name == CharacterHair.WornName) hairs++;
                if (child.name == CharacterHair.BeardWornName) beards++;
            }
            Assert.AreEqual(1, hairs, "the redrawn body wears its copied hair and a new one, one inside the other");
            // Owner, 2026-11-23: "it shows an orange version of the beard clipping through the one where you selected the colorway".
            Assert.AreEqual(CharacterHair.FullBeard, overlays.Creator.Beard, "the redraw does not open on the character's own beard");
            Assert.AreEqual(1, beards, "the redrawn body wears its copied beard and a new one, one inside the other");
            int beltLayer = _select.Lineup.gameObject.layer;
            Assert.AreEqual(0, overlays.Creator.Camera.cullingMask & (1 << beltLayer), "the redraw sees the belt and the characters on it");
            foreach (Light light in _select.Lineup.GetComponentsInChildren<Light>())
            {
                Assert.AreEqual(0, light.cullingMask & (1 << overlays.Creator.Camera.gameObject.layer), $"the belt's {light.name} lights the redrawn body");
            }

            // CANCEL with nothing changed: back to the card, nothing saved.
            overlays.TryGoBack();
            yield return Frames(2);
            Assert.IsNull(_select.RedrawOverlay, "CANCEL left the redraw creator up");
            Assert.AreEqual(CharacterSelect.Mode.Inspecting, _select.Showing, "CANCEL did not go back to the card");
            Assert.IsEmpty(_server.Saved, "CANCEL saved something");

            PressButton("PencilButton");
            yield return Frames(3);
            overlays = _select.RedrawOverlay.GetComponent<CreatorOverlays>();
            string newStyle = CharacterHair.ValidStyles[2];
            overlays.Creator.SetHairStyle(newStyle);
            overlays.SaveRedraw();
            yield return Frames(3);
            Assert.IsNull(_select.RedrawOverlay, "SAVE left the redraw creator up");
            Assert.AreEqual(CharacterSelect.Mode.Inspecting, _select.Showing, "SAVE did not go back to the card");
            Assert.AreEqual(1, _server.Saved.Count, "SAVE did not send the character to the server");
            Assert.AreEqual(chosen.Id, _server.Saved[0].Id, "SAVE sent another character");
            Assert.AreEqual(newStyle, _server.Saved[0].HairStyle, "the new hair was not saved");
            CharacterHair worn = _select.Lineup.FigureAt(0).GetComponent<CharacterHair>();
            Assert.AreEqual(newStyle, worn.Style, "the figure on the belt does not wear the new hair");
        }

        [UnityTest]
        public IEnumerator TheCharactersStandInARowOnTheBeltTheChosenOneInTheMiddle()
        {
            yield return Open(3);
            Assert.AreEqual(CharacterSelect.Mode.List, _select.Showing);
            GameObject first = _select.Lineup.FigureAt(0), second = _select.Lineup.FigureAt(1);
            Assert.IsNotNull(first, "the chosen character is not on the belt");
            Assert.IsNotNull(second, "the next character is not on the belt");
            Assert.AreEqual(0.5f, AcrossTheScreen(first.transform), 0.01f, "the chosen one is not in the middle");
            Assert.That(AcrossTheScreen(second.transform), Is.InRange(0.6f, 0.97f), "the next one does not stand in sight on the right");
            Assert.AreEqual(_belt.Belt.transform.position.y, first.transform.position.y, 0.01f, "the chosen one does not stand on the belt");
            Assert.Less(AcrossTheScreen(_belt.Rider), -0.05f, "the creator's own body is in sight on the character list");
            Assert.IsTrue(_belt.MakingCamera.enabled, "the belt is not seen");
            Assert.AreEqual(0, _title.Backdrop.cullingMask, "the city is still drawn under the belt");
            Assert.AreEqual("Made0", _select.TagName.text, "the name over the middle one is not theirs");
        }

        /// <summary>
        /// Owner, 2026-11-11: "make the scroll go the same speed as the first boot screen scroll, instead of it locking onto characters make it so
        /// you can freely scroll across and when the character is on the center of the screen his name and stuff fade in, but fade away as you
        /// scroll away".
        /// </summary>
        [UnityTest]
        public IEnumerator HoldingDRunsTheBeltFreelyAndTheNameFadesAwayFromTheMiddle()
        {
            yield return Open(3);
            yield return Frames(20);
            Assert.Greater(_select.Tag.alpha, 0.95f, "the name over the one in the middle is not up");
            Press(_keyboard.dKey);
            bool ranLeft = false, heard = false;
            float fastest = 0.0f;
            for (float held = 0.0f; held < 0.8f; held += Time.deltaTime)
            {
                yield return null;
                ranLeft |= _belt.Belt.Speed < 0.0f;
                heard |= _belt.Hum.isPlaying && _belt.Hum.volume > 0.0f;
                fastest = Mathf.Max(fastest, Mathf.Abs(_belt.Belt.Speed));
            }
            Release(_keyboard.dKey);
            Assert.IsTrue(ranLeft, "the belt did not run left to bring in the ones on the right");
            Assert.IsTrue(heard, "the belt was not heard running");
            Assert.LessOrEqual(fastest, BeltRide.Speed + 1e-3f, "the belt runs faster than on the first boot");
            yield return UntilSettled();
            float scroll = _select.Line.Scroll;
            Assert.That(scroll, Is.InRange(0.2f, 0.8f), "let go between two, it locked onto a character");
            Assert.Less(_select.Tag.alpha, 0.05f, "the name stays up over a character carried away from the middle");
            yield return null;
            Assert.IsFalse(_belt.Hum.isPlaying, "the belt is still heard at rest");
        }

        [UnityTest]
        public IEnumerator HeldItRunsOnToTheLastOneAndStopsThere()
        {
            yield return Open(3);
            Press(_keyboard.rightArrowKey);
            for (float held = 0.0f; held < 8.0f; held += Time.deltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(2.0f, _select.Line.Scroll, 1e-3f, "held, it did not run on to the last and stop there");
            Release(_keyboard.rightArrowKey);
            yield return UntilSettled();
            Assert.AreEqual(2, _select.SelectedIndex, "the last one in the middle is not the one chosen");
            Assert.IsFalse(_select.NextButton.activeSelf, "the right arrow is offered past the last one");
            Assert.IsTrue(_select.PreviousButton.activeSelf, "the left arrow is not offered");
        }

        [UnityTest]
        public IEnumerator EnterClosesInOnTheChosenOneWithItsCardAndEscapeDrawsBack()
        {
            yield return Open(2);
            Vector3 home = _belt.Creator.CameraHome;
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(CharacterSelect.Mode.Inspecting, _select.Showing, "Enter did not choose the middle one");
            yield return Frames(40);
            Assert.IsTrue(_select.CardPanel.activeInHierarchy, "no card");
            Assert.AreEqual("Made0", _select.NameLabel.text);
            Assert.Less(Vector3.Distance(_belt.MakingCamera.transform.localPosition, CharacterSelect.InspectView), 0.01f, "the view did not close in");
            Assert.Less(AcrossTheScreen(_select.Lineup.FigureAt(0).transform), 0.45f, "the chosen one does not stand left of its card");
            Vector3 nextOnesNearSide = _select.Lineup.transform.TransformPoint(
                new Vector3(-(_select.Lineup.Along(1) - BeltLineup.HalfWidth), BodyRig.StandingHeight * 0.5f, 0.0f));
            Assert.Greater(_belt.MakingCamera.WorldToViewportPoint(nextOnesNearSide).x, 1.0f, "the next one stands in sight in the card's way");
            Assert.IsTrue(TransformSearch.FindDeep(_select.CardPanel.transform, "PlayButton").gameObject.activeInHierarchy, "no PLAY");
            Assert.IsTrue(TransformSearch.FindDeep(_select.CardPanel.transform, "TrashButton").gameObject.activeInHierarchy, "no bin");

            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(CharacterSelect.Mode.List, _select.Showing, "Escape did not go back to the row");
            Assert.AreEqual(TitleScreen.Panel.CharacterSelect, _title.Showing, "Escape left the character list");
            yield return Frames(40);
            Assert.Less(Vector3.Distance(_belt.MakingCamera.transform.localPosition, home), 0.01f, "the view did not draw back");
            Assert.IsFalse(_select.CardPanel.activeInHierarchy, "the card stayed up");
        }

        [UnityTest]
        public IEnumerator ClickingTheOneOnTheRightGlidesItToTheMiddleAndClosesInOnIt()
        {
            yield return Open(3);
            Vector3 middleOfTheNext = _select.Lineup.FigureAt(1).transform.position + Vector3.up * (BodyRig.StandingHeight * 0.5f);
            Set(_mouse.position, (Vector2)_belt.MakingCamera.WorldToScreenPoint(middleOfTheNext));
            yield return null;
            yield return Tap(_mouse.leftButton);
            for (float waited = 0.0f; waited < 3.0f && _select.Showing != CharacterSelect.Mode.Inspecting; waited += Time.deltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(CharacterSelect.Mode.Inspecting, _select.Showing, "clicking the one on the right did not choose it");
            Assert.AreEqual(1, _select.SelectedIndex, "clicking the one on the right chose another");
            Assert.AreEqual(1.0f, _select.Line.Scroll, 1e-4f, "it was not set down in the middle before the view closed in");
            Assert.AreEqual("Made1", _select.NameLabel.text);
        }

        /// <summary>
        /// CREATE NEW: the belt runs right by itself, no key, no prompt; the row rides off the screen's right and a blank body comes in behind
        /// it, nobody ever between it and the middle; set down in the middle, the tools fade in.
        /// </summary>
        [UnityTest]
        public IEnumerator CreateNewRollsABlankBodyInBehindTheRowAndTheToolsComeUp()
        {
            yield return Open(3);
            PressButton("NewButton");
            for (int i = 0; i < 60 && _title.Showing != TitleScreen.Panel.Creator; i++)
            {
                yield return null;
            }
            Assert.AreEqual(TitleScreen.Panel.Creator, _title.Showing, "CREATE NEW did not hand the belt to the creator");
            Assert.IsNotNull(_belt.Ride);
            Assert.AreEqual(BeltRide.Stage.RollingIn, _belt.Ride.Now);
            Assert.IsFalse(_belt.PromptKey.gameObject.activeSelf, "the empty belt's key prompt came up");
            GameObject chosen = _select.Lineup.FigureAt(0);
            Assert.IsNotNull(chosen, "the row was taken away before it rode off");
            float chosenWas = AcrossTheScreen(chosen.transform);

            float waited = 0.0f;
            bool movedRight = false;
            while (_belt.Ride.Now == BeltRide.Stage.RollingIn && waited < 6.0f)
            {
                float bodyAlong = -_belt.Rider.localPosition.x;
                for (int slot = 0; slot < _select.Lineup.Count; slot++)
                {
                    if (_select.Lineup.FigureAt(slot) != null)
                    {
                        Assert.Greater(_select.Lineup.Along(slot), bodyAlong + 0.9f * _select.Lineup.Spacing,
                            $"a character stands between the new body and the middle ({slot})");
                    }
                }
                if (chosen != null)
                {
                    movedRight |= AcrossTheScreen(chosen.transform) > chosenWas + 0.1f;
                }
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(BeltRide.Stage.Making, _belt.Ride.Now, "the new body was never brought to the middle with no key held");
            Assert.Less(waited, 4.0f, "bringing the new body in takes too long");
            Assert.IsTrue(movedRight, "the row did not ride off to the right");
            Assert.AreEqual(0.5f, AcrossTheScreen(_belt.Rider), 0.01f, "the new body is not in the middle");
            yield return null;
            Assert.AreEqual(0, _select.Lineup.Count, "the row is still on the belt the character is made on");
            yield return Frames(45);
            Assert.AreEqual(1.0f, _belt.Tools.alpha, 1e-3f, "the tools did not come up");
            Assert.IsTrue(_belt.Creator.enabled, "the body cannot be made");
        }

        [UnityTest]
        public IEnumerator CreateNewFromTheCardDrawsTheViewBackFirst()
        {
            yield return Open(2);
            yield return Tap(_keyboard.enterKey);
            yield return Frames(40);
            PressButton("NewButton");
            yield return Frames(2);
            Assert.AreEqual(TitleScreen.Panel.CharacterSelect, _title.Showing, "the belt was handed over with the view still closed in");
            Assert.AreEqual(CharacterSelect.Mode.List, _select.Showing, "the card stayed up");
            for (int i = 0; i < 60 && _title.Showing != TitleScreen.Panel.Creator; i++)
            {
                yield return null;
            }
            Assert.AreEqual(TitleScreen.Panel.Creator, _title.Showing, "CREATE NEW from the card never reached the creator");
            Assert.Less(Vector3.Distance(_belt.MakingCamera.transform.localPosition, _belt.Creator.CameraHome), 0.01f,
                "the creator took over with the view somewhere else");
        }

        [UnityTest]
        public IEnumerator DeletingLeavesItsPlaceEmptyAndRollsTheNextOneIn()
        {
            yield return Open(3);
            yield return Tap(_keyboard.enterKey);
            PressButton("TrashButton");
            Assert.AreEqual(CharacterSelect.Mode.Confirming, _select.Showing, "the bin did not ask first");
            yield return null;
            PressButton("DeleteButton");
            Assert.AreEqual(2, _server.Characters.Count, "the server still has the character");
            Assert.IsTrue(_select.Lineup.FigureAt(0) == null, "the deleted character still stands on the belt");
            yield return UntilSettled();
            Assert.AreEqual("Made1", _select.Selected.Name, "the next one was not rolled in");
            Assert.AreEqual(0.5f, AcrossTheScreen(_select.Lineup.FigureAt(1).transform), 0.01f);
            Assert.IsFalse(_select.PreviousButton.activeSelf, "the empty place is offered to roll back to");
        }

        [UnityTest]
        public IEnumerator BackFromTheRowIsTheMenuAndTheBeltGoes()
        {
            yield return Open(2);
            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(TitleScreen.Panel.Menu, _title.Showing);
            Assert.IsFalse(_select.Lineup.gameObject.activeInHierarchy, "the belt stayed up behind the menu");
        }

        [UnityTest]
        public IEnumerator BackingOutOfTheCreatorStandsTheRowAgain()
        {
            yield return Open(2);
            _select.CreateNew();
            Assert.IsTrue(_select.Lineup.OnlyInSight, "the rest of the row goes on being made while the new body is brought in");
            for (int i = 0; i < 60 && _title.Showing != TitleScreen.Panel.Creator; i++)
            {
                yield return null;
            }
            for (float waited = 0.0f; waited < 6.0f && _belt.Ride.Now != BeltRide.Stage.Making; waited += Time.deltaTime)
            {
                yield return null;
            }
            TransformSearch.FindDeep(_belt.transform, "BackButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames(3);
            Assert.AreEqual(TitleScreen.Panel.CharacterSelect, _title.Showing, "BACK did not return to the character list");
            Assert.IsNotNull(_select.Lineup.FigureAt(0), "the row was not stood on the belt again");
            Assert.IsFalse(_select.Lineup.OnlyInSight, "the row stood again is still held back from being made");
            Assert.AreEqual(0.5f, AcrossTheScreen(_select.Lineup.FigureAt(0).transform), 0.01f);
            Assert.Less(AcrossTheScreen(_belt.Rider), -0.05f, "the creator's body stayed in sight");
            Assert.IsFalse(_belt.Creator.enabled, "the creator still answers the pointer on the character list");
        }

        /// <summary>CityX > Play Title As First Start sets the request: the empty belt with its prompt, characters made or not.</summary>
        [UnityTest]
        public IEnumerator AFirstStartRequestOpensTheEmptyBeltWithCharactersMade()
        {
            PlayerPrefs.SetInt(TitleScreen.FirstStartRequest, 1);
            yield return Open(2, showList: false);
            yield return null;
            Assert.AreEqual(TitleScreen.Panel.Creator, _title.Showing, "the first start's belt did not come up");
            Assert.AreEqual(BeltRide.Stage.RollingIn, _belt.Ride.Now);
            Assert.IsTrue(_belt.PromptKey.gameObject.activeSelf, "the empty belt has no key prompt");
            Assert.IsFalse(PlayerPrefs.HasKey(TitleScreen.FirstStartRequest), "the request was kept: every start would be a first one");
        }

        /// <summary>On a controller A chooses the one in the middle and starts no new character; the D-pad up goes to CREATE NEW, and A then is its.</summary>
        [UnityTest]
        public IEnumerator AOnAControllerChoosesTheMiddleOneAndUpGoesToTheButtons()
        {
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            yield return Open(2);
            // Saved with its actions bound before this test's controller existed: bound afresh, the buttons hear it.
            UnityEngine.EventSystems.EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
            Cursor.lockState = CursorLockMode.None;
            yield return Tap(pad.dpad.left);
            yield return UntilSettled();
            yield return Tap(pad.buttonSouth);
            yield return Frames(3);
            Assert.IsFalse(_select.Creating, "A on the list began a new character");
            Assert.AreEqual(CharacterSelect.Mode.Inspecting, _select.Showing, "A did not choose the one in the middle");

            yield return Tap(pad.buttonEast);
            yield return Frames(60);
            Assert.AreEqual(CharacterSelect.Mode.List, _select.Showing, "setup: B did not go back to the row");
            yield return Tap(pad.dpad.up);
            yield return Frames(2);
            GameObject chosen = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
            Assert.IsNotNull(chosen, "up chose none of the buttons");
            yield return Tap(pad.buttonSouth);
            yield return Frames(2);
            Assert.IsTrue(_select.Creating || _title.Showing == TitleScreen.Panel.Creator, $"up and A did not press CREATE NEW: it was {chosen.name} that was chosen");
        }

        [UnityTest]
        public IEnumerator F8OpensTheFirstBootBelt()
        {
            yield return Open(2, showList: false);
            _title.Show(TitleScreen.Panel.Menu);
            yield return null;
            yield return Tap(_keyboard.f8Key);
            Assert.AreEqual(TitleScreen.Panel.Creator, _title.Showing, "F8 did not open the first boot's belt");
            Assert.AreEqual(BeltRide.Stage.RollingIn, _belt.Ride.Now);
            Assert.IsTrue(_belt.PromptKey.gameObject.activeSelf, "the empty belt has no key prompt");
        }
    }
}
