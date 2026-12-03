using CityX.Character;
using CityX.View;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The words of homes and furniture (docs/HOMES.md): under the crosshair, the furniture being put down with its keys or why it cannot stand there
    /// (FurniturePlacer); above them, for a moment, what came of something asked ("You already have a room."). Built in code, hidden with nothing to say.
    /// </summary>
    public sealed class HomePromptView : MonoBehaviour
    {
        public const float SaidSeconds = 3.5f;

        private static readonly Color Plain = new Color(0.95f, 0.95f, 0.95f), Keys = new Color(0.90f, 0.91f, 0.94f), Told = new Color(1.0f, 0.82f, 0.35f);

        private Text _name, _words, _said;
        private float _saidUntil;

        public string SaidText => _said.enabled ? _said.text : string.Empty;

        public string WordsText => _words.text;

        private void Awake()
        {
            RectTransform canvas = UiKit.OverlayCanvas(transform, "HomePrompt", 46, clickable: false);
            _name = Line(canvas, "Name", 20, Plain, -58.0f);
            _words = Line(canvas, "Words", 16, Keys, -92.0f);
            _said = Line(canvas, "Said", 18, Told, 70.0f);
            _said.enabled = false;
        }

        private static Text Line(RectTransform canvas, string name, int size, Color colour, float y)
        {
            Text text = UiKit.MakeLabel(name, canvas, string.Empty, size, TextAnchor.MiddleCenter, colour);
            UiKit.Place(text.rectTransform, new Vector2(0.0f, y), new Vector2(520.0f, 46.0f));
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.0f, 0.0f, 0.0f, 0.85f);
            return text;
        }

        private void OnEnable()
        {
            Homes.Said += Say;
        }

        private void OnDisable()
        {
            Homes.Said -= Say;
        }

        private void Say(string text)
        {
            _said.text = text;
            _said.enabled = true;
            _saidUntil = Time.unscaledTime + SaidSeconds;
        }

        private void Update()
        {
            if (_said.enabled && Time.unscaledTime > _saidUntil) _said.enabled = false;
            if (_name.text != FurniturePlacer.Name) _name.text = FurniturePlacer.Name;
            if (_words.text != FurniturePlacer.Words) _words.text = FurniturePlacer.Words;
        }
    }
}
