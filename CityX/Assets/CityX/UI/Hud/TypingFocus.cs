using CityX.Character;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// Tells the game's E key (InteractKey) when a text box has the keyboard (the chat, the console, a name being typed), so an E typed there
    /// is a letter and picks nothing up (bug hunt, 2026-11-06).
    /// </summary>
    public static class TypingFocus
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook()
        {
            InteractKey.IsTyping = AnyTextBoxFocused;
        }

        private static int _putAwayOn = -1;

        /// <summary>A text box has the keys, or had this frame's: Enter and Escape put it away before anybody else reads them (<see cref="Watch"/>).</summary>
        public static bool HasTheKey => _putAwayOn == Time.frameCount || AnyTextBoxFocused();

        /// <summary>Remembers when <paramref name="field"/> is put away, for <see cref="HasTheKey"/>.</summary>
        public static void Watch(InputField field) => field.onEndEdit.AddListener(_ => _putAwayOn = Time.frameCount);

        /// <summary>Whether the selected UI object is a text box taking typing now.</summary>
        public static bool AnyTextBoxFocused()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            if (selected == null)
            {
                return false;
            }
            var field = selected.GetComponent<InputField>();
            return field != null && field.isFocused;
        }
    }
}
