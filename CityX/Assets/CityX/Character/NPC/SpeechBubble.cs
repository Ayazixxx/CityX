using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Floating text over a character's head for a chat message. Ported
    /// from character.gd's speech-bubble handling (a billboarded,
    /// no-depth-test Label3D there; a billboarded TextMesh here).
    /// </summary>
    public sealed class SpeechBubble : MonoBehaviour
    {
        public const float DurationSeconds = 6.0f;
        public const float HeightOffset = 0.35f;

        [Tooltip("Followed every frame while a message is showing.")]
        public Transform Anchor;

        [Tooltip("World-space height of the anchor's head, so the bubble sits just above it.")]
        public float AnchorHeadHeight = 1.8f;

        private const float EdgeWidth = 0.022f;
        private static readonly Vector3[] EdgeSides = { new Vector3(1.0f, 1.0f), new Vector3(1.0f, -1.0f), new Vector3(-1.0f, 1.0f), new Vector3(-1.0f, -1.0f) };

        private TextMesh _text;
        private readonly TextMesh[] _edges = new TextMesh[EdgeSides.Length];
        private GameObject _words;
        private float _remaining;

        private void Awake()
        {
            Bind();
        }

        /// <summary>
        /// Builds the child TextMesh if it doesn't exist yet. Public and
        /// idempotent so EditMode tests, which never run Awake, can call it
        /// directly -- same reasoning as Radio.Bind().
        /// </summary>
        public void Bind()
        {
            if (_text != null)
            {
                return;
            }
            var words = new GameObject("Text");
            words.transform.SetParent(transform, false);
            // The dark ones first, then the white over them: white alone was lost against a day's sky.
            for (int i = 0; i < EdgeSides.Length; i++)
            {
                _edges[i] = Line(words.transform, EdgeSides[i] * EdgeWidth, Color.black, 0);
            }
            _text = Line(words.transform, Vector3.zero, Color.white, 1);
            _words = words;
            words.SetActive(false);
        }

        private static TextMesh Line(Transform parent, Vector3 aside, Color colour, int order)
        {
            var made = new GameObject("Line");
            made.transform.SetParent(parent, false);
            made.transform.localPosition = aside;
            var line = made.AddComponent<TextMesh>();
            line.fontSize = 48;
            line.characterSize = 0.09f;
            line.anchor = TextAnchor.LowerCenter;
            line.alignment = TextAlignment.Center;
            line.color = colour;
            line.richText = false;   // another player's words are shown as they typed them, never as markup
            made.GetComponent<MeshRenderer>().sortingOrder = order;
            return line;
        }

        public bool IsShowing => _remaining > 0.0f;

        /// <summary>What the bubble says now (nothing when it is gone).</summary>
        public string Words => IsShowing ? _text.text : string.Empty;

        /// <summary>The longest line of a bubble: a whole message in one was wider than a street.</summary>
        public const int LineLetters = 32;

        /// <summary>The words broken between them into lines of at most <paramref name="letters"/>; a word longer than a line is cut.</summary>
        public static string InLines(string text, int letters)
        {
            var lines = new System.Text.StringBuilder();
            int line = 0;
            foreach (string whole in (text ?? string.Empty).Split(' '))
            {
                string word = whole;
                if (line > 0 && line + 1 + word.Length > letters)
                {
                    lines.Append('\n');
                    line = 0;
                }
                else if (line > 0)
                {
                    lines.Append(' ');
                    line++;
                }
                while (word.Length > letters)
                {
                    lines.Append(word, 0, letters).Append('\n');
                    word = word.Substring(letters);
                }
                lines.Append(word);
                line += word.Length;
            }
            return lines.ToString();
        }

        public void Show(string text)
        {
            Bind();
            _text.text = InLines(text, LineLetters);
            foreach (TextMesh edge in _edges)
            {
                edge.text = _text.text;
            }
            _remaining = DurationSeconds;
            _words.SetActive(true);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// The countdown advanced by one step. Public, and taking its own
        /// deltaTime rather than reading Time.deltaTime, so a test can
        /// fast-forward through the whole duration without waiting on real
        /// wall-clock seconds -- same reasoning as PlayerVitals.TickStamina.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (_remaining <= 0.0f)
            {
                return;
            }
            _remaining -= deltaTime;
            if (_remaining <= 0.0f)
            {
                _words.SetActive(false);
                return;
            }
            Transform anchor = Anchor != null ? Anchor : transform.parent;
            if (anchor != null)
            {
                transform.position = anchor.position + Vector3.up * (AnchorHeadHeight + HeightOffset);
            }
        }

        private void LateUpdate()
        {
            if (_text == null || !_words.activeSelf)
            {
                return;
            }
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            Vector3 toCamera = transform.position - cam.transform.position;
            if (toCamera.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
            }
        }
    }
}
