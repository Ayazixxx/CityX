using System.Collections;
using CityX.Character;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>
    /// A controller's button pressed on a screen is the screen's alone, with the real input: B that closes a menu is no dash, A that takes an
    /// answer is no jump, and a screen that reads the controller itself has no button chosen under it (docs/CONTROLLER.md).
    /// </summary>
    public sealed class PadOnScreensPlayTests : InputTestFixture
    {
        private Gamepad _pad;
        private GameObject _made;

        public override void Setup()
        {
            base.Setup();
            _pad = InputSystem.AddDevice<Gamepad>();
            _made = new GameObject("PadOnScreens");
        }

        public override void TearDown()
        {
            Conversation.Ended(_made);
            PadMenuSelection.LeaveTheControllerTo(_made, false);
            Object.DestroyImmediate(_made);
            base.TearDown();
        }

        private IEnumerator Down(ButtonControl button)
        {
            Press(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BThatClosesAMenuDoesNotDashAsItIsLetGo()
        {
            var reader = _made.AddComponent<PlayerInputReader>();
            reader.enabled = false;   // only its holds are wanted
            reader.Hold(_made);
            yield return null;

            yield return Down(_pad.buttonEast);
            Assert.IsTrue(GameControls.Now.Cancel.Pressed, "setup: B does not go back");
            reader.Release(_made);
            Release(_pad.buttonEast);
            yield return null;
            Assert.IsFalse(GameControls.Now.Dash.Pressed, "B, let go after it closed the menu, dashed");

            yield return Down(_pad.buttonEast);
            bool crouched = GameControls.Now.Crouch.Held;
            Release(_pad.buttonEast);
            yield return null;
            Assert.IsTrue(!crouched && GameControls.Now.Dash.Pressed, "the next tap of B does not dash");
        }

        [UnityTest]
        public IEnumerator InATalkAAnswersAndTheDPadChoosesAndNeitherIsTheBodys()
        {
            Conversation.Began(_made);
            yield return Down(_pad.buttonSouth);
            GameControls now = GameControls.Now;
            Assert.IsTrue(now.Confirm.Pressed, "A does not take the answer");
            Assert.IsFalse(now.Jump.Pressed || now.Jump.Held, "the answer made the body jump");
            Release(_pad.buttonSouth);
            yield return null;
            yield return Down(_pad.dpad.up);
            now = GameControls.Now;
            Assert.IsTrue(now.ChoiceUp.Pressed, "the D-pad does not move through the answers");
            Assert.IsFalse(now.ShoulderSwap.Pressed, "moving up through the answers swapped the shoulder");
            Release(_pad.dpad.up);
            yield return null;

            Conversation.Ended(_made);
            yield return null;
            yield return Down(_pad.buttonSouth);
            Assert.IsTrue(GameControls.Now.Jump.Pressed, "with the talk over, A does not jump");
            Release(_pad.buttonSouth);
        }

        [UnityTest]
        public IEnumerator NoButtonIsChosenUnderAScreenThatReadsTheControllerItself()
        {
            Cursor.lockState = CursorLockMode.None;
            _made.AddComponent<PadMenuSelection>();
            var events = _made.AddComponent<EventSystem>();
            var canvas = new GameObject("Canvas").AddComponent<Canvas>();
            canvas.transform.SetParent(_made.transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;   // in front of whatever the run has up
            var button = new GameObject("Button", typeof(RectTransform)).AddComponent<Button>();
            button.transform.SetParent(canvas.transform, false);
            EventSystem.current = events;
            yield return Down(_pad.buttonNorth);
            Assert.IsTrue(GameControls.Now.Pad != null && GameControls.PadInUse, "setup: no controller in use");
            yield return null;
            Assert.AreSame(button.gameObject, events.currentSelectedGameObject, "setup: the menu's button was not chosen");

            PadMenuSelection.LeaveTheControllerTo(_made, true);
            yield return null;
            Assert.IsNull(events.currentSelectedGameObject, "A would press a button as well as the screen's own choice");

            PadMenuSelection.LeaveTheControllerTo(_made, false);
            yield return null;
            Assert.AreSame(button.gameObject, events.currentSelectedGameObject, "with the screen closed, no button is chosen again");
        }
    }
}
