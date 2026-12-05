using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// WHAT A CONVERSATION LOOKS LIKE, any NPC's (owner, 2026-12-01, with a picture: "the dude you are talking to on the left side with like
    /// the robot and grey boxes maybe transparent grey. and the dialogue options how they are as well with orange being the selecting
    /// indicator"): the speaker cut out at the bottom left, standing over a wide see-through grey box along the bottom with what he says, his
    /// name on a grey tab above it and a triangle at its corner while there is more to read; the player's answers stacked in grey boxes at the
    /// right above it, the chosen one orange. The box and the answers slide in from the right, the speaker rises from the bottom
    /// (<see cref="DialogueSlide"/>).
    ///
    /// Only the look: what is said and which answer is chosen belong to whoever shows it (Old Guy's DialogueBox, a hobo's TalkWindowView).
    /// Built in code on its own canvas when it wakes. Nothing on it takes a click: the cursor stays the camera's while the player talks
    /// (Conversation), and the answers are chosen with the arrows and Enter.
    /// </summary>
    public sealed class DialogueFrame : MonoBehaviour
    {
        public const int SortingOrder = 46;

        // Design pixels on the 1152 x 648 canvas: everything about 10 % smaller than the owner's picture (owner, 2026-12-01: "make the chat
        // boxes take up less of the screen though make them like 10% smaller than the image i showed you"); the box spans 90 % of the width.
        public const float Margin = 90.0f, BottomMargin = 16.0f, BoxHeight = 118.0f;
        public const float PortraitLeft = 70.0f, PortraitWidth = 210.0f, PortraitHeight = 280.0f;
        public const float TabHeight = 27.0f, TabGap = 5.0f, TabPadding = 14.0f;
        public const float AnswerWidth = 296.0f, AnswerHeight = 31.0f, AnswerGap = 7.0f, AnswersAboveBox = 12.0f;
        public const int LineSize = 18, NameSize = 16, AnswerSize = 15;

        /// <summary>How round the name tab's and the answers' corners are beside the text box's (HudArt.BoxCorner): they are smaller boxes.</summary>
        public const float TabCorner = 0.7f, AnswerCorner = 0.7f;

        /// <summary>Where the text starts inside the box: clear of the speaker standing over its left end.</summary>
        public const float TextLeft = PortraitLeft + PortraitWidth - Margin + 18.0f;

        public static readonly Color Grey = new Color(0.33f, 0.34f, 0.37f, 0.80f);
        public static readonly Color Orange = new Color(1.0f, 0.55f, 0.10f, 0.96f);
        public static readonly Color Ink = new Color(0.96f, 0.96f, 0.97f);
        public static readonly Color ChosenInk = new Color(0.12f, 0.09f, 0.06f);

        /// <summary>An answer already taken (Spend): the grey fainter and its words dim; chosen, a paler orange.</summary>
        public static readonly Color SpentGrey = new Color(0.24f, 0.25f, 0.27f, 0.55f);
        public static readonly Color SpentInk = new Color(0.62f, 0.63f, 0.65f);
        public static readonly Color SpentOrange = new Color(0.78f, 0.50f, 0.25f, 0.85f);

        private readonly HashSet<int> _spent = new HashSet<int>();

        private RectTransform _canvas;
        private Canvas _canvasComponent;
        private RectTransform _box;
        private RectTransform _tab;
        private Text _name;
        private Text _line;
        private RectTransform _more;
        private RawImage _portrait;
        private RenderTexture _portraitTexture;
        private RectTransform _answers;
        private readonly List<Image> _answerBoxes = new List<Image>();
        private readonly List<Text> _answerLabels = new List<Text>();
        private readonly List<float> _answerPresence = new List<float>();

        private bool _showing;
        private bool _hasMore;
        private int _offered;
        private int _chosen;
        private int _painted = -1;
        private Transform _speaker;

        /// <summary>
        /// The picture is taken again this long after the talk opens, and again at the second, seconds (real time). Taken in the frame that opens
        /// the talk alone, it once showed a hobo's hair and nothing of his body or face, and the next talk with him was whole (owner,
        /// 2026-12-04): whatever he was in the middle of then, a second and a third picture are taken once it has passed.
        /// </summary>
        public static readonly float[] RetakeAfter = { 0.2f, 0.8f };

        private float _takenAt;
        private int _retakes;

        /// <summary>How many times the speaker's picture has been taken since the talk opened: for tests.</summary>
        public int PicturesTaken { get; private set; }

        /// <summary>The box's and the speaker's presence (<see cref="DialogueSlide"/>), 0 gone to 1 in place.</summary>
        public float BoxPresence { get; private set; }
        public float SpeakerPresence { get; private set; }

        public bool Showing => _showing;

        /// <summary>Shown or on its way out.</summary>
        public bool OnScreen => _showing || BoxPresence > 0.0f || SpeakerPresence > 0.0f;

        /// <summary>Whether a picture of the speaker stands at the left.</summary>
        public bool HasPortrait => _portrait != null && _portrait.enabled;

        public int AnswersShown => _offered;

        private void Awake()
        {
            Build();
        }

        private void OnDestroy()
        {
            if (_portraitTexture != null)
            {
                _portraitTexture.Release();
                Destroy(_portraitTexture);
            }
        }

        /// <summary>Shows the conversation with <paramref name="speaker"/>; opened again on its way out (an answer leading straight on), it only turns round.</summary>
        public void Show(Transform speaker, string speakerName)
        {
            if (_canvas == null)
            {
                return;
            }
            _name.text = speakerName;
            _tab.sizeDelta = new Vector2(_name.preferredWidth + TabPadding * 2.0f, TabHeight);
            if (speaker != _speaker || SpeakerPresence <= 0.0f)
            {
                _speaker = speaker;
                _portrait.enabled = SpeakerPortrait.Take(speaker, _portraitTexture);
                _takenAt = Time.unscaledTime;
                _retakes = 0;
                PicturesTaken = 1;
            }
            _showing = true;
            _canvasComponent.enabled = true;
        }

        public void Hide()
        {
            _showing = false;
        }

        /// <summary>What he says now, and whether there is more to read after it (the triangle).</summary>
        public void Say(string line, bool more)
        {
            if (_line == null)
            {
                return;
            }
            _line.text = line;
            _hasMore = more;
        }

        /// <summary>The player's answers, top to bottom (none: no answers shown). Each comes in a moment after the one above.</summary>
        public void Offer(IReadOnlyList<string> answers)
        {
            if (_answers == null)
            {
                return;
            }
            int count = answers?.Count ?? 0;
            bool same = count == _offered;
            for (int i = 0; same && i < count; i++)
            {
                same = _answerLabels[i].text == answers[i];
            }
            if (same)
            {
                return;
            }
            while (_answerBoxes.Count < count)
            {
                AddAnswerBox();
            }
            for (int i = 0; i < count; i++)
            {
                _answerLabels[i].text = answers[i];
                _answerPresence[i] = DialogueSlide.AnswerStart(i);
                ((RectTransform)_answerBoxes[i].transform).anchoredPosition = new Vector2(0.0f, (count - 1 - i) * (AnswerHeight + AnswerGap));
            }
            _offered = count;
            _painted = -1;
            Choose(_chosen < count ? _chosen : 0);
        }

        /// <summary>Marks answer <paramref name="index"/> as the chosen one: orange, the rest grey (a spent one fainter).</summary>
        public void Choose(int index)
        {
            _chosen = index;
            if (_painted == index)
            {
                return;
            }
            _painted = index;
            for (int i = 0; i < _answerBoxes.Count; i++)
            {
                bool chosen = i == index;
                bool spent = _spent.Contains(i);
                _answerBoxes[i].color = chosen ? (spent ? SpentOrange : Orange) : spent ? SpentGrey : Grey;
                _answerLabels[i].color = chosen ? ChosenInk : spent ? SpentInk : Ink;
                _answerLabels[i].fontStyle = chosen ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        /// <summary>
        /// Shows answer <paramref name="index"/> as already taken (<paramref name="spent"/>): its box faded and its words dimmed; the orange still
        /// marks it when it is the chosen one, a paler orange, and it can still be taken.
        /// </summary>
        public void Spend(int index, bool spent)
        {
            if (spent == _spent.Contains(index))
            {
                return;
            }
            if (spent) _spent.Add(index);
            else _spent.Remove(index);
            _painted = -1;
            Choose(_chosen);
        }

        /// <summary>Whether answer <paramref name="index"/> is shown spent: for tests.</summary>
        public bool IsSpent(int index) => _spent.Contains(index);

        /// <summary>The colour answer <paramref name="index"/> is drawn in: for tests.</summary>
        public Color AnswerColour(int index) => index < _answerBoxes.Count ? _answerBoxes[index].color : Color.clear;

        private void Update()
        {
            if (_canvas == null || !_canvasComponent.enabled)
            {
                return;
            }
            // At most a 30th of a second a frame: the frame that opens a talk is long (the speaker's picture is taken in it), and the slide is
            // still seen rather than skipped over.
            float dt = Mathf.Min(Time.deltaTime, 1.0f / 30.0f);
            if (_showing && _speaker != null && _retakes < RetakeAfter.Length && Time.unscaledTime - _takenAt >= RetakeAfter[_retakes])
            {
                _retakes++;
                PicturesTaken++;
                _portrait.enabled = SpeakerPortrait.Take(_speaker, _portraitTexture) || _portrait.enabled;
            }
            BoxPresence = DialogueSlide.Step(BoxPresence, _showing, dt, DialogueSlide.InSeconds);
            SpeakerPresence = DialogueSlide.Step(SpeakerPresence, _showing, dt, DialogueSlide.RiseSeconds);
            float across = _canvas.rect.width;
            _box.anchoredPosition = new Vector2((1.0f - DialogueSlide.Eased(BoxPresence)) * across, BottomMargin);
            ((RectTransform)_portrait.transform).anchoredPosition =
                new Vector2(PortraitLeft, -(1.0f - DialogueSlide.Eased(SpeakerPresence)) * (PortraitHeight + BottomMargin));

            for (int i = 0; i < _answerBoxes.Count; i++)
            {
                bool wanted = _showing && i < _offered;
                // Waiting its turn (below zero) counts as coming in; leaving starts from where it is.
                _answerPresence[i] = wanted ? Mathf.Min(1.0f, _answerPresence[i] + dt / DialogueSlide.InSeconds)
                    : DialogueSlide.Step(Mathf.Max(0.0f, _answerPresence[i]), false, dt, DialogueSlide.InSeconds);
                var rect = (RectTransform)_answerBoxes[i].transform;
                rect.gameObject.SetActive(_answerPresence[i] > 0.0f);
                rect.anchoredPosition = new Vector2((1.0f - DialogueSlide.Eased(_answerPresence[i])) * across, rect.anchoredPosition.y);
            }

            _more.gameObject.SetActive(_hasMore && _offered == 0);
            _more.anchoredPosition = new Vector2(-16.0f, 12.0f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.0f)) * 3.0f);

            if (!OnScreen)
            {
                _canvasComponent.enabled = false;   // nothing drawn or laid out while no one talks
            }
        }

        private void Build()
        {
            _canvas = UiKit.OverlayCanvas(transform, "DialogueCanvas", SortingOrder, clickable: false);
            _canvasComponent = _canvas.GetComponent<Canvas>();

            Image box = UiKit.MakeImage("Box", _canvas, Grey);
            HudArt.Round(box);
            _box = box.rectTransform;
            _box.anchorMin = new Vector2(0.0f, 0.0f);
            _box.anchorMax = new Vector2(1.0f, 0.0f);
            _box.pivot = new Vector2(0.5f, 0.0f);
            _box.offsetMin = new Vector2(Margin, BottomMargin);
            _box.offsetMax = new Vector2(-Margin, BottomMargin + BoxHeight);

            Image tab = UiKit.MakeImage("NameTab", _box, Grey);
            HudArt.Round(tab, TabCorner);
            _tab = tab.rectTransform;
            _tab.anchorMin = _tab.anchorMax = new Vector2(0.0f, 1.0f);
            _tab.pivot = new Vector2(0.0f, 0.0f);
            _tab.anchoredPosition = new Vector2(TextLeft - TabPadding, TabGap);
            _name = UiKit.MakeLabel("Name", _tab, "", NameSize, TextAnchor.MiddleCenter, Ink);
            UiKit.Stretch(_name.rectTransform);

            _line = UiKit.MakeText(_box, "Line", "", LineSize, Ink);
            _line.alignment = TextAnchor.UpperLeft;
            _line.horizontalOverflow = HorizontalWrapMode.Wrap;
            _line.verticalOverflow = VerticalWrapMode.Truncate;
            RectTransform line = _line.rectTransform;
            line.anchorMin = Vector2.zero;
            line.anchorMax = Vector2.one;
            line.offsetMin = new Vector2(TextLeft, 18.0f);
            line.offsetMax = new Vector2(-28.0f, -16.0f);

            Image more = UiKit.MakeImage("More", _box, Ink);
            more.sprite = HudArt.MoreMark;
            _more = more.rectTransform;
            _more.anchorMin = _more.anchorMax = new Vector2(1.0f, 0.0f);
            _more.pivot = new Vector2(1.0f, 0.0f);
            _more.sizeDelta = new Vector2(18.0f, 13.0f);

            _answers = UiKit.NewChild("Answers", _canvas);
            _answers.anchorMin = _answers.anchorMax = new Vector2(1.0f, 0.0f);
            _answers.pivot = new Vector2(1.0f, 0.0f);
            _answers.anchoredPosition = new Vector2(-Margin, BottomMargin + BoxHeight + AnswersAboveBox);
            _answers.sizeDelta = new Vector2(AnswerWidth, AnswerHeight);

            // Last, so the speaker stands over the box's end.
            _portraitTexture = SpeakerPortrait.NewTarget();
            _portrait = UiKit.MakeRaw("Speaker", _canvas, _portraitTexture, Color.white);
            RectTransform portrait = _portrait.rectTransform;
            portrait.anchorMin = portrait.anchorMax = Vector2.zero;
            portrait.pivot = Vector2.zero;
            portrait.sizeDelta = new Vector2(PortraitWidth, PortraitHeight);
            _portrait.enabled = false;

            _canvasComponent.enabled = false;
        }

        private void AddAnswerBox()
        {
            Image box = UiKit.MakeImage("Answer" + _answerBoxes.Count, _answers, Grey);
            HudArt.Round(box, AnswerCorner);
            RectTransform rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1.0f, 0.0f);
            rect.pivot = new Vector2(1.0f, 0.0f);
            rect.sizeDelta = new Vector2(AnswerWidth, AnswerHeight);
            Text label = UiKit.MakeText(rect, "Label", "", AnswerSize, Ink);
            label.alignment = TextAnchor.MiddleLeft;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(14.0f, 0.0f);
            labelRect.offsetMax = new Vector2(-10.0f, 0.0f);
            box.gameObject.SetActive(false);
            _answerBoxes.Add(box);
            _answerLabels.Add(label);
            _answerPresence.Add(0.0f);
        }
    }
}
