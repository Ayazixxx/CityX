using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// How the pieces of a conversation come on screen (owner, 2026-12-01: "make the dialogue and options slide into frame from the right side
    /// and the guy on the left who you are talking to slide up from the bottom of the screen"). Each piece has a presence, 0 off screen and 1 in
    /// place, that runs up while the conversation shows and down while it goes; where it is drawn eases out of that, fast at first and settling
    /// into place. A conversation closed and opened again in one frame (an answer leading straight on) only turns its pieces round, so nothing
    /// slides out and back in between two stretches of one talk.
    /// </summary>
    public static class DialogueSlide
    {
        /// <summary>Seconds for the text box and the answers to come in, and for the speaker to rise.</summary>
        public const float InSeconds = 0.35f, RiseSeconds = 0.45f;

        /// <summary>Seconds for everything to leave.</summary>
        public const float OutSeconds = 0.2f;

        /// <summary>Seconds each answer waits after the one above it, so they come in one after another.</summary>
        public const float AnswerStagger = 0.06f;

        /// <summary>A presence after <paramref name="seconds"/> more of coming in (<paramref name="showing"/>) or going, taking <paramref name="inSeconds"/> to come in.</summary>
        public static float Step(float presence, bool showing, float seconds, float inSeconds)
        {
            return showing ? Mathf.Min(1.0f, presence + seconds / inSeconds) : Mathf.Max(0.0f, presence - seconds / OutSeconds);
        }

        /// <summary>How far in a piece is drawn, 0 to 1, for its presence: eased out, so it arrives quickly and settles.</summary>
        public static float Eased(float presence)
        {
            float t = 1.0f - Mathf.Clamp01(presence);
            return 1.0f - t * t * t;
        }

        /// <summary>The presence answer <paramref name="index"/> starts from, so each comes in <see cref="AnswerStagger"/> after the one above.</summary>
        public static float AnswerStart(int index)
        {
            return -index * AnswerStagger / InSeconds;
        }
    }
}
