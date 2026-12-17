using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// A page of the settings that lies over them, on the title screen and in the pause menu alike (graphics, controls and sound): one row an
    /// option, each stepped with its arrows, put into force at once and saved. A line under the rows says what the row last pointed at or changed
    /// does. Opened, it hides the panel's own controls; BACK shows them again. Built by SettingsPanelBuilder.
    /// </summary>
    public abstract class SteppedSettingsPanel : MonoBehaviour
    {
        public Text[] Values;
        public Button[] PreviousButtons;
        public Button[] NextButtons;
        public Text Description;
        public Button BackButton;

        private readonly List<GameObject> _hidden = new List<GameObject>();

        protected abstract int RowCount { get; }

        /// <summary>Reads what is saved, as the page opens.</summary>
        protected abstract void Read();

        /// <summary>The row's choice one step along, put into force and saved.</summary>
        protected abstract void StepRow(int row, int direction);

        protected abstract string ValueOf(int row);

        protected abstract string DescriptionOf(int row);

        private void Awake()
        {
            for (int row = 0; row < Values.Length; row++)
            {
                int stepped = row;
                if (PreviousButtons[row] != null)
                {
                    PreviousButtons[row].onClick.AddListener(() => Step(stepped, -1));
                    Describes(PreviousButtons[row].gameObject, stepped);
                }
                if (NextButtons[row] != null)
                {
                    NextButtons[row].onClick.AddListener(() => Step(stepped, 1));
                    Describes(NextButtons[row].gameObject, stepped);
                }
            }
            if (BackButton != null)
            {
                BackButton.onClick.AddListener(Close);
            }
        }

        /// <summary>Shows the page over its settings panel, with the options saved.</summary>
        public void Open()
        {
            Read();
            _hidden.Clear();
            foreach (Transform sibling in transform.parent)
            {
                if (sibling != transform && sibling.gameObject.activeSelf)
                {
                    sibling.gameObject.SetActive(false);
                    _hidden.Add(sibling.gameObject);
                }
            }
            gameObject.SetActive(true);
            Show();
            Describe(0);
        }

        /// <summary>Back to the settings panel's own controls (nothing when the page is not open).</summary>
        public void Close()
        {
            foreach (GameObject hidden in _hidden)
            {
                if (hidden != null)
                {
                    hidden.SetActive(true);
                }
            }
            _hidden.Clear();
            gameObject.SetActive(false);
        }

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>The row's choice one step along, put into force and saved.</summary>
        public void Step(int row, int direction)
        {
            StepRow(row, direction);
            Show();
            Describe(row);
        }

        public void Describe(int row)
        {
            if (Description != null && row >= 0 && row < RowCount)
            {
                Description.text = DescriptionOf(row);
            }
        }

        private void Show()
        {
            for (int row = 0; row < Values.Length && row < RowCount; row++)
            {
                if (Values[row] != null)
                {
                    Values[row].text = ValueOf(row);
                }
            }
        }

        /// <summary>Pointing at (or selecting) <paramref name="target"/> describes <paramref name="row"/>.</summary>
        private void Describes(GameObject target, int row)
        {
            var trigger = target.AddComponent<EventTrigger>();
            foreach (EventTriggerType type in new[] { EventTriggerType.PointerEnter, EventTriggerType.Select })
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ => Describe(row));
                trigger.triggers.Add(entry);
            }
        }
    }
}
