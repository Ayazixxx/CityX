using System.Collections;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The title screen by itself, with the real keyboard: what Escape does on each panel, and that nobody is being played while it is up. (Its
    /// buttons, in the real scene: TitleFlowPlayTests.)
    /// </summary>
    public sealed class TitleScreenPlayTests : InputTestFixture
    {
        private GameObject _object;
        private Keyboard _keyboard;
        private bool _firstStartWas;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _firstStartWas = TitleScreen.BeltOnFirstStart;
            TitleScreen.BeltOnFirstStart = false;
        }

        public override void TearDown()
        {
            if (_object != null) Object.DestroyImmediate(_object);
            TitleScreen.BeltOnFirstStart = _firstStartWas;
            PlaySession.Clear();
            base.TearDown();
        }

        private TitleScreen MakeTitle()
        {
            _object = new GameObject("Title");
            return _object.AddComponent<TitleScreen>();
        }

        private IEnumerator PressEscape()
        {
            Press(_keyboard.escapeKey);
            yield return null;
            Release(_keyboard.escapeKey);
            yield return null;
        }

        /// <summary>In the creator Escape asks before a painted design goes (CreatorOverlays). The title took the same press and left, painting and all.</summary>
        [UnityTest]
        public IEnumerator EscapeGoesBackToTheMenuButLeavesTheCreatorToAskFirst()
        {
            TitleScreen title = MakeTitle();
            yield return null;
            title.Show(TitleScreen.Panel.Settings);
            yield return PressEscape();
            Assert.AreEqual(TitleScreen.Panel.Menu, title.Showing, "Escape does not leave the settings");

            title.Show(TitleScreen.Panel.Creator);
            yield return PressEscape();
            Assert.AreEqual(TitleScreen.Panel.Creator, title.Showing, "the title took the creator's Escape");
        }

        /// <summary>The last one played stood for "the character being played" at the title too, where any body that woke was dressed and saved as them.</summary>
        [UnityTest]
        public IEnumerator NobodyIsBeingPlayedAtTheTitle()
        {
            PlaySession.Begin(CharacterSave.Create("Ayaz", Color.white), isNew: false);
            MakeTitle();
            yield return null;
            Assert.IsNull(PlaySession.Character);
        }
    }
}
