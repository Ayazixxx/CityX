using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE CONVERSATION ON SCREEN, whoever's it is (Old Guy's dialogue box, a hobo's talk). Talking never takes the controls (owner, 2026-12-01:
    /// "you shouldnt be movement locked that would be bad for pvp, you should be able to transition into fighting or running away quickly"):
    /// the body walks, dashes and fights while one is up, and it ends on Escape or by walking away. So nothing holds the keys while it shows,
    /// and the menus that also read Escape or Enter (the pause menu, the chat) ask here instead whether that press was the conversation's.
    /// </summary>
    public static class Conversation
    {
        private static Object _open;

        /// <summary>A conversation is on screen.</summary>
        public static bool IsOpen => _open != null;

        /// <summary>The frame the last one ended on: the Escape or Enter that ended it is not also read by another menu.</summary>
        public static int EndedOnFrame { get; private set; } = -1;

        /// <summary>Escape and Enter belong to the conversation this frame: one is up, or one has just ended on them.</summary>
        public static bool HasTheKeys => IsOpen || EndedOnFrame == Time.frameCount;

        public static void Began(Object who)
        {
            _open = who;
        }

        public static void Ended(Object who)
        {
            if (_open == who || _open == null)
            {
                _open = null;
                EndedOnFrame = Time.frameCount;
            }
        }

        /// <summary>The answer <paramref name="step"/> on from <paramref name="index"/>, rolling round past either end of <paramref name="count"/>.</summary>
        public static int Step(int index, int step, int count)
        {
            return count <= 0 ? 0 : ((index + step) % count + count) % count;
        }
    }
}
