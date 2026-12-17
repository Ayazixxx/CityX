using System.Collections;
using CityX.Core;
using CityX.Net;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE LAST SAVE OF SOMEONE PLAYING ON A FRIEND'S GAME (docs/SERVER_SAVING.md). A save there goes over the network, and a session ended in the same
    /// frame, or the window closed, took it along: what had been earned and picked up since the last half minute's save was gone. So leaving waits for
    /// the server to say it has it, and not for long: the friend may have gone first.
    /// </summary>
    public static class LastSave
    {
        public const float LongestWaitSeconds = 1.5f;

        private static bool _quitting;

        /// <summary>Writes the character being played, and is done when the server has it (at once for this PC's own).</summary>
        public static IEnumerator Sent()
        {
            if (CharacterIdentity.Ours != null)
            {
                CharacterIdentity.Ours.Write();
            }
            float until = Time.unscaledTime + LongestWaitSeconds;
            while (CharacterSources.Current is RemoteCharacterSource far && far.SavesOnTheWay > 0 && Time.unscaledTime < until)
            {
                yield return null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Listen()
        {
            _quitting = false;
            Application.wantsToQuit -= MayClose;
            Application.wantsToQuit += MayClose;
        }

        /// <summary>The window closed, or Alt+F4, on a friend's game: it closes once the save has arrived.</summary>
        private static bool MayClose()
        {
            if (_quitting || CharacterIdentity.Ours == null || !(CharacterSources.Current is RemoteCharacterSource))
            {
                return true;
            }
            _quitting = true;   // (asked again, it closes at once)
            CharacterIdentity.Ours.StartCoroutine(ThenClose());
            return false;
        }

        private static IEnumerator ThenClose()
        {
            yield return Sent();
            Application.Quit();
        }
    }
}
