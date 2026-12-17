using System;
using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// What a player sets about looking round and listening (docs/PLAY_SETTINGS.md): each in hundredths, 100 being the game as it was made. The
    /// settings' CONTROLS AND SOUND page changes them, the settings file keeps them, and whoever they touch reads <see cref="InForce"/>.
    /// </summary>
    [Serializable]
    public sealed class PlayOptions
    {
        public static readonly int[] SensitivityChoices = { 25, 50, 75, 100, 125, 150, 200, 300, 400 };

        public static readonly int[] PartChoices = { 0, 10, 25, 50, 75, 100 };

        public int MouseSensitivity = 100;
        public int StickSensitivity = 100;

        /// <summary>Up looks down and down looks up, with the mouse and a controller's stick alike.</summary>
        public bool InvertLook;

        /// <summary>Everything heard but the music and the voices (<see cref="GameVolumes"/>).</summary>
        public int EffectsVolume = 100;

        public int VoiceVolume = 100;
        public int CameraShake = 100;

        /// <summary>The options the game is being played with.</summary>
        public static PlayOptions InForce { get; set; } = new PlayOptions();

        public float MouseFactor => MouseSensitivity * 0.01f;
        public float StickFactor => StickSensitivity * 0.01f;
        public float UpFactor => InvertLook ? -1.0f : 1.0f;
        public float ShakeFactor => CameraShake * 0.01f;

        /// <summary>A copy with every value one the page offers: an older game's file, or one edited by hand, may hold others.</summary>
        public PlayOptions Clean()
        {
            var clean = (PlayOptions)MemberwiseClone();
            clean.MouseSensitivity = Offered(SensitivityChoices, MouseSensitivity);
            clean.StickSensitivity = Offered(SensitivityChoices, StickSensitivity);
            clean.EffectsVolume = Offered(PartChoices, EffectsVolume);
            clean.VoiceVolume = Offered(PartChoices, VoiceVolume);
            clean.CameraShake = Offered(PartChoices, CameraShake);
            return clean;
        }

        private static int Offered(int[] choices, int value)
        {
            int best = choices[0];
            foreach (int choice in choices)
            {
                if (Mathf.Abs(choice - value) < Mathf.Abs(best - value))
                {
                    best = choice;
                }
            }
            return best;
        }
    }
}
