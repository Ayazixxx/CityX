using System.Collections.Generic;
using CityX.Character;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    // FINDING A STAT (owner, 2026-12-16: "a more user friendly menu where they are categorized and easily searchable"): a button for each kind of stat
    // over the list, and a box to type in, which looks through all of them (StatSearch says which stats are shown).
    public sealed partial class StatsPanelView
    {
        private static readonly Color PickedColour = new Color(0.36f, 0.43f, 0.72f, 1.0f);
        private static readonly Color BoxColour = new Color(0.1f, 0.11f, 0.145f, 1.0f);

        private static readonly Vector2 TabSize = new Vector2(80.0f, 26.0f), BoxSize = new Vector2(300.0f, 28.0f);
        private const float TabGap = 4.0f, Inset = 24.0f, TabsTop = 146.0f, BoxTop = 90.0f;

        private readonly Dictionary<StatGroup, GameObject> _headings = new Dictionary<StatGroup, GameObject>();
        private readonly List<(StatGroup? Group, Button Button)> _tabs = new List<(StatGroup?, Button)>();
        private InputField _search;
        private ScrollRect _scroll;
        private Text _nothing;

        /// <summary>The kind of stat shown; null for all of them.</summary>
        public StatGroup? Shown { get; private set; }

        /// <summary>What is typed in the search box.</summary>
        public string Searched => _search != null ? _search.text : string.Empty;

        /// <summary>Shows one kind of stat, or all of them, and empties the search box.</summary>
        public void ShowOnly(StatGroup? group)
        {
            Shown = group;
            if (_search != null)
            {
                _search.SetTextWithoutNotify(string.Empty);
            }
            Sift();
        }

        /// <summary>Looks through every stat for <paramref name="typed"/>, as if it had been typed in the box.</summary>
        public void Search(string typed)
        {
            if (_search != null)
            {
                _search.SetTextWithoutNotify(typed);
            }
            Shown = null;
            Sift();
        }

        /// <summary>The rows that are looked for, with the headings over them.</summary>
        private void Sift()
        {
            if (_nothing == null)
            {
                return;   // no page to show them on
            }
            string typed = Searched;
            bool any = false;
            foreach (GameObject heading in _headings.Values)
            {
                heading.SetActive(false);
            }
            foreach (StatRow row in _rows)
            {
                StatDefinition stat = StatCatalog.Get(row.Id);
                bool shows = StatSearch.Shows(stat, Shown, typed);
                row.Root.SetActive(shows);
                if (shows)
                {
                    any = true;
                    _headings[stat.Group].SetActive(Shown == null);   // (one kind alone says what it is on its button)
                }
            }
            _nothing.gameObject.SetActive(!any);
            foreach ((StatGroup? group, Button button) in _tabs)
            {
                button.targetGraphic.color = group == Shown && typed.Length == 0 ? PickedColour : PlusColour;
            }
            _scroll.verticalNormalizedPosition = 1.0f;
        }

        private void MakeFinder(RectTransform panel, RectTransform list)
        {
            var groups = new List<StatGroup?> { null };
            foreach (StatGroup group in System.Enum.GetValues(typeof(StatGroup)))
            {
                groups.Add(group);
            }
            for (int i = 0; i < groups.Count; i++)
            {
                StatGroup? group = groups[i];
                string name = group.HasValue ? group.Value.ToString() : "All";
                Button button = UiKit.MakeButton(panel, name, Vector2.zero, TabSize, PlusColour, NameColour, () => ShowOnly(group));
                button.GetComponentInChildren<Text>().fontSize = 13;
                float fromRight = Inset + (groups.Count - 1 - i) * (TabSize.x + TabGap);
                Anchored((RectTransform)button.transform, Vector2.one, new Vector2(-fromRight, -TabsTop), TabSize);
                _tabs.Add((group, button));
            }

            Image box = UiKit.MakeImage("Search", panel, BoxColour);
            box.raycastTarget = true;
            Anchored(box.rectTransform, Vector2.one, new Vector2(-Inset, -BoxTop), BoxSize);
            Text typed = MakeText(box.transform, "Typed", string.Empty, 14, NameColour, TextAnchor.MiddleLeft);
            typed.supportRichText = false;
            Fill(typed.rectTransform, new Vector2(10.0f, 2.0f), new Vector2(-10.0f, -2.0f));
            Text hint = MakeText(box.transform, "Hint", "Search: gun, speed, mana...", 14, DescriptionColour, TextAnchor.MiddleLeft);
            Fill(hint.rectTransform, new Vector2(10.0f, 2.0f), new Vector2(-10.0f, -2.0f));
            _search = box.gameObject.AddComponent<InputField>();
            _search.targetGraphic = box;
            _search.textComponent = typed;
            _search.placeholder = hint;
            _search.lineType = InputField.LineType.SingleLine;
            _search.characterLimit = 30;
            _search.onValueChanged.AddListener(Search);
            TypingFocus.Watch(_search);

            _nothing = MakeText(list, "Nothing", "No stat says that.", 15, DescriptionColour, TextAnchor.MiddleCenter);
            Fill(_nothing.rectTransform, Vector2.zero, Vector2.zero);
        }
    }
}
