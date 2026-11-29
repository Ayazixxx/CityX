using CityX.Character;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// TALKING TO AN NPC (docs/HOBO_TALK.md): a box low in the middle of the screen with his name, what he said, and the player's answers, "Let's
    /// trade" and "Tell me about yourself" (keys 1 and 2, or a click), and Bye. Built in code on its own canvas, shown while this machine's player
    /// talks to one (<see cref="NpcTalker"/>).
    /// </summary>
    public sealed class TalkWindowView : MonoBehaviour
    {
        private static readonly Color Back = new Color(0.06f, 0.06f, 0.08f, 0.92f);
        private static readonly Color Name = new Color(0.95f, 0.88f, 0.70f);
        private static readonly Color Line = new Color(0.92f, 0.93f, 0.96f);
        private static readonly Color Face = new Color(1.0f, 1.0f, 1.0f, 0.10f);
        private static readonly Color Ink = new Color(1.0f, 0.82f, 0.35f);

        public const float Width = 620.0f, Height = 168.0f;

        private GameObject _panel;
        private Text _name;
        private Text _line;
        private NpcTalker _talker;
        private float _nextLook;

        public bool Showing => _panel != null && _panel.activeSelf;

        private void Awake()
        {
            RectTransform canvas = UiKit.OverlayCanvas(transform, "TalkWindow", 46);
            Image back = UiKit.MakeImage("Panel", canvas, Back);
            back.raycastTarget = true;
            RectTransform panel = back.rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.0f);
            panel.pivot = new Vector2(0.5f, 0.0f);
            panel.anchoredPosition = new Vector2(0.0f, 40.0f);
            panel.sizeDelta = new Vector2(Width, Height);
            _panel = back.gameObject;

            _name = UiKit.MakeText(panel, "Name", "", 17, Name);
            _name.fontStyle = FontStyle.Bold;
            UiKit.Place(_name.rectTransform, new Vector2(0.0f, Height * 0.5f - 18.0f), new Vector2(Width - 32.0f, 24.0f));
            _name.alignment = TextAnchor.MiddleLeft;

            _line = UiKit.MakeText(panel, "Line", "", 16, Line);
            UiKit.Place(_line.rectTransform, new Vector2(0.0f, 8.0f), new Vector2(Width - 32.0f, 76.0f));
            _line.alignment = TextAnchor.UpperLeft;
            _line.horizontalOverflow = HorizontalWrapMode.Wrap;
            _line.verticalOverflow = VerticalWrapMode.Overflow;

            float y = -Height * 0.5f + 22.0f;
            UiKit.MakeButton(panel, "1  " + HoboLines.LetsTrade, new Vector2(-190.0f, y), new Vector2(190.0f, 30.0f), Face, Ink, () => _talker?.StartTrade());
            UiKit.MakeButton(panel, "2  " + HoboLines.TellMeAboutYourself, new Vector2(30.0f, y), new Vector2(230.0f, 30.0f), Face, Ink, () => _talker?.AskAboutHim());
            UiKit.MakeButton(panel, "Bye  [Esc]", new Vector2(230.0f, y), new Vector2(130.0f, 30.0f), Face, Line, () => _talker?.Close());
            _panel.SetActive(false);
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextLook && (_talker == null || _talker.Showing == NpcTalker.Page.Closed))
            {
                _nextLook = Time.unscaledTime + 0.5f;
                _talker = LocalPlayerBody.Find<NpcTalker>();
            }
            bool show = _talker != null && _talker.Showing == NpcTalker.Page.Talking && _talker.Current != null;
            if (_panel.activeSelf != show) _panel.SetActive(show);
            if (!show) return;
            _name.text = _talker.Current.DisplayName;
            _line.text = _talker.Said;
        }
    }
}
