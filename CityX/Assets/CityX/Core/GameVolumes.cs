using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// How loud the three kinds of sound are (docs/PLAY_SETTINGS.md). Nearly everything heard is an effect, so the listener's own volume is the
    /// effects'; the few sources of music and of voices are told to pass it by (<see cref="Apart"/>) and are turned down by their own.
    /// </summary>
    public static class GameVolumes
    {
        /// <summary>The volume of it all; it is in the two below already.</summary>
        public static float Master { get; private set; } = 1.0f;

        public static float Music { get; private set; } = 1.0f;

        public static float Voices { get; private set; } = 1.0f;

        public static void Use(float master, float music, PlayOptions options)
        {
            Master = master;
            Music = master * music;
            Voices = master * options.VoiceVolume * 0.01f;
            AudioListener.volume = master * options.EffectsVolume * 0.01f;
        }

        /// <summary>Music or a voice: the effects' volume passes <paramref name="source"/> by, which follows <see cref="Music"/> or <see cref="Voices"/> itself.</summary>
        public static void Apart(AudioSource source) => source.ignoreListenerVolume = true;
    }
}
