using System.IO;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>The settings page and the file behind it: opening the page changes nothing on file, and the saved volume holds before it is opened.</summary>
    public sealed class SettingsPageTests
    {
        private sealed class Page : SettingsPage
        {
            public void Wake()
            {
                HookSettings();
                LoadSettings();
            }
        }

        private string _directory;
        private GameObject _made;
        private float _volumeBefore;
        private int _fpsBefore, _vSyncBefore;

        [SetUp]
        public void SetUp()
        {
            _volumeBefore = AudioListener.volume;
            _fpsBefore = Application.targetFrameRate;
            _vSyncBefore = QualitySettings.vSyncCount;
            _directory = Path.Combine(Path.GetTempPath(), "CityXTests", Path.GetRandomFileName());
            Directory.CreateDirectory(_directory);
            GameSettings.DirectoryOverride = _directory;
            _made = new GameObject("Settings");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_made);
            AudioListener.volume = _volumeBefore;
            Application.targetFrameRate = _fpsBefore;
            QualitySettings.vSyncCount = _vSyncBefore;
            GameSettings.DirectoryOverride = ScratchDataFixture.Folder;
            Directory.Delete(_directory, recursive: true);
        }

        private Slider FullSlider()
        {
            var slider = new GameObject("Slider", typeof(RectTransform)).AddComponent<Slider>();
            slider.transform.SetParent(_made.transform, false);
            slider.value = 1.0f;
            return slider;
        }

        [Test]
        public void WakingThePageLeavesWhatIsOnFile()
        {
            GameSettings.Save(new GameSettingsData { MasterVolume = 0.5f, MusicVolume = 0.25f, InputDevice = "My headset", Fullscreen = true });
            string before = File.ReadAllText(GameSettings.Path_);

            var page = _made.AddComponent<Page>();
            page.MasterSlider = FullSlider();
            page.MusicSlider = FullSlider();
            page.Wake();

            Assert.AreEqual(0.5f, page.MasterSlider.value, 1e-3f, "setup: the page does not show the saved volume");
            Assert.AreEqual(before, File.ReadAllText(GameSettings.Path_), "opening the settings saved the page before all of it was set");

            page.MasterSlider.value = 0.75f;
            Assert.AreEqual(0.75f, GameSettings.Load().MasterVolume, 1e-3f, "a volume the player sets is not saved");
        }

        [Test]
        public void TheSavedVolumeHoldsBeforeASettingsPageIsOpened()
        {
            GameSettings.Save(new GameSettingsData { MasterVolume = 0.1f });
            AudioListener.volume = 1.0f;

            SettingsPage.ApplySavedVolume();   // what the game runs once, before any scene loads

            Assert.AreEqual(0.1f, AudioListener.volume, 1e-3f, "the title plays louder than the player set");
        }
    }
}
