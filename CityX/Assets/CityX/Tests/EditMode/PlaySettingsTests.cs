using System;
using System.IO;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The settings' CONTROLS AND SOUND page (docs/PLAY_SETTINGS.md): what it offers, what it keeps, and that untouched the game is as it was.</summary>
    public sealed class PlaySettingsTests
    {
        private string _directoryBefore, _directory;
        private float _volumeBefore;

        [SetUp]
        public void OnAFolderOfItsOwn()
        {
            _directoryBefore = GameSettings.DirectoryOverride;
            _volumeBefore = AudioListener.volume;
            _directory = Path.Combine(Path.GetTempPath(), "CityXPlaySettings_" + Guid.NewGuid().ToString("N"));
            GameSettings.DirectoryOverride = _directory;
        }

        [TearDown]
        public void PutBack()
        {
            new GameSettingsData().UsePlay();
            AudioListener.volume = _volumeBefore;
            GameSettings.DirectoryOverride = _directoryBefore;
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void UntouchedTheGameIsAsItWasMade()
        {
            var options = new PlayOptions();
            Assert.AreEqual(1.0f, options.MouseFactor, 1e-6f);
            Assert.AreEqual(1.0f, options.StickFactor, 1e-6f);
            Assert.AreEqual(1.0f, options.UpFactor);
            Assert.AreEqual(1.0f, options.ShakeFactor, 1e-6f);
            foreach (MenuRow<PlayOptions> row in PlayMenu.Rows)
            {
                Assert.That(row.ValueOf(options), Is.EqualTo("100%").Or.EqualTo("OFF"), row.Name);
                Assert.IsFalse(string.IsNullOrEmpty(row.Description), $"{row.Name} has no description");
            }
        }

        [Test]
        public void EveryRowStepsThroughItsChoicesAndStopsAtTheEnds()
        {
            for (int row = 0; row < PlayMenu.Rows.Length; row++)
            {
                MenuRow<PlayOptions> stepped = PlayMenu.Rows[row];
                if (stepped.Steps == 2)
                {
                    continue;
                }
                var options = new PlayOptions();
                for (int step = 0; step < 20; step++)
                {
                    PlayMenu.Step(options, row, 1);
                    Assert.AreNotEqual("?", stepped.ValueOf(options), stepped.Name);
                }
                Assert.AreEqual(stepped.Steps - 1, stepped.Get(options), $"{stepped.Name} goes round past its highest");
                for (int step = 0; step < 20; step++)
                {
                    PlayMenu.Step(options, row, -1);
                }
                Assert.AreEqual(0, stepped.Get(options), $"{stepped.Name} goes round past its lowest");
            }
        }

        [Test]
        public void EitherArrowTurnsTheLookOverAndBack()
        {
            int row = Array.FindIndex(PlayMenu.Rows, r => r.Name == "INVERT LOOK");
            var options = new PlayOptions();
            PlayMenu.Step(options, row, -1);
            Assert.AreEqual(-1.0f, options.UpFactor);
            PlayMenu.Step(options, row, -1);
            Assert.AreEqual(1.0f, options.UpFactor);
        }

        [Test]
        public void TheChoicesAreKeptAndAnOlderFileHasTheGameAsItWas()
        {
            var data = new GameSettingsData();
            data.Play.MouseSensitivity = 150;
            data.Play.InvertLook = true;
            data.Play.CameraShake = 0;
            Assert.IsTrue(GameSettings.Save(data));
            PlayOptions kept = GameSettings.Load().Play;
            Assert.AreEqual(150, kept.MouseSensitivity);
            Assert.IsTrue(kept.InvertLook);
            Assert.AreEqual(0, kept.CameraShake);

            File.WriteAllText(GameSettings.Path_, "{\"MasterVolume\":0.5,\"MusicVolume\":0.25}");
            GameSettingsData old = GameSettings.Load();
            Assert.AreEqual(0.5f, old.MasterVolume);
            Assert.AreEqual(100, old.Play.MouseSensitivity);
            Assert.AreEqual(100, old.Play.EffectsVolume);

            File.WriteAllText(GameSettings.Path_, "{\"Play\":{\"MouseSensitivity\":-900,\"VoiceVolume\":5000}}");
            PlayOptions odd = GameSettings.Load().Play;
            Assert.AreEqual(25, odd.MouseSensitivity, "a view that cannot be turned");
            Assert.AreEqual(100, odd.VoiceVolume);
        }

        [Test]
        public void EffectsTurnedDownLeaveMusicAndVoicesAndMasterTurnsDownAll()
        {
            var data = new GameSettingsData { MasterVolume = 0.5f, MusicVolume = 0.8f };
            data.Play.EffectsVolume = 0;
            data.Play.VoiceVolume = 50;
            data.UsePlay();
            Assert.AreEqual(0.0f, AudioListener.volume, 1e-5f);
            Assert.AreEqual(0.4f, GameVolumes.Music, 1e-5f);
            Assert.AreEqual(0.25f, GameVolumes.Voices, 1e-5f);
        }
    }
}
