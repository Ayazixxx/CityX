using CityX.Character;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The creator's continuous controls -- the colour wheel and the two
    /// sliders -- and the job of keeping every button on the panel showing the
    /// state it actually represents.
    ///
    /// A COMPONENT, NOT LISTENERS ADDED BY THE BUILDER -- same reason as
    /// ButtonAction. A listener added from an editor script is not serialized,
    /// so a slider wired that way moves and changes nothing.
    /// </summary>
    public sealed class CreatorControls : MonoBehaviour, IPointerClickHandler, IDragHandler, IColourPicker
    {
        public CharacterCreator Creator;

        [Tooltip("Saturation across, value up, for the currently selected hue. Clicking it picks that colour.")]
        public RawImage SVSquare;

        [Tooltip("Picks the hue the square is drawn for.")]
        public Slider Hue;

        public Slider BrushSize;

        [Tooltip("Shows the colour currently being painted with.")]
        public Image Preview;

        [Tooltip("Reads 'BRUSH 4' -- the number lives in the heading, to save a row.")]
        public Text BrushLabel;

        [Tooltip("Metal, plastic, rubber, cloth (CreatorKit.FinishNames), each 0 to 100: what the paint is made of (PaintFinish).")]
        public Slider[] FinishSliders = new Slider[0];

        [Tooltip("Each finish slider's name and amount: 'METAL  50'.")]
        public Text[] FinishLabels = new Text[0];

        [Tooltip("The two lines in the FINISH box: what the sliders do with the tool in hand.")]
        public Text Hint;

        public const string PaintHint = "Set these, then paint: the paint\ngoes on with this finish.";
        public const string SelectHint = "Click paint (it flashes), then move\na slider. Shift-click picks more.";

        [Header("Buttons that show a state")]
        [Tooltip("Brush, Bucket, Eyedropper, Select, in Tool order. Lit for the active one.")]
        public Image[] ToolButtons = new Image[0];

        [Tooltip("The icon on each tool button, so it can be redrawn if it is missing.")]
        public RawImage[] ToolIconImages = new RawImage[0];

        public Image MirrorButton;
        public Image EraserButton;

        public Button UndoButton;
        public Button RedoButton;

        /// <summary>
        /// The square's own resolution. Matches its on-screen size exactly
        /// (128 units), rather than the wheel's old 256 -- unlike the wheel,
        /// which baked every hue into one static ring built once, this square
        /// only ever shows a single hue and has to be rebuilt on every hue
        /// slider drag, so it stays cheap to regenerate at interactive rates.
        /// </summary>
        public const int SquareSize = 128;

        /// <summary>The hue strip's own resolution -- one hue per column.</summary>
        public const int HueStripSize = 256;

        /// <summary>An unlit button. Matches CharacterCreatorBuilder's own default.</summary>
        private static readonly Color Idle = new Color(0.11f, 0.12f, 0.15f, 0.95f);

        /// <summary>A pressed-in toggle, or the tool currently in hand.</summary>
        public static readonly Color Active = new Color(0.30f, 0.26f, 0.12f, 1.0f);

        /// <summary>Each tool's picture (ToolIcons), in Tool order.</summary>
        public static readonly string[] IconKinds = { "brush", "bucket", "eyedropper", "select" };

        private float _hue;
        private float _saturation;

        /// <summary>Matches the Value slider's own old default, so a fresh creator still opens on white.</summary>
        private float _value = 1.0f;

        /// <summary>The colour the picker is on.</summary>
        public Color Current => Color.HSVToRGB(_hue, _saturation, _value);

        public float Saturation => _saturation;

        public float Value => _value;

        /// <summary>The colour this panel last gave the creator: when the creator's differs, something else (the eyedropper) chose it.</summary>
        private Color _shown = Color.white;

        private void Awake()
        {
            if (SVSquare != null && SVSquare.texture == null)
            {
                SVSquare.texture = BuildSquare(_hue);
            }
            // The icons are drawn by the builder and saved into the scene with
            // it, so this is only the fallback for a scene that lost them.
            for (int i = 0; i < ToolIconImages.Length && i < IconKinds.Length; i++)
            {
                if (ToolIconImages[i] != null && ToolIconImages[i].texture == null)
                {
                    ToolIconImages[i].texture = ToolIcons.Build(IconKinds[i]);
                }
            }
            if (Hue != null)
            {
                Hue.onValueChanged.AddListener(OnHueChanged);
            }
            if (BrushSize != null)
            {
                BrushSize.onValueChanged.AddListener(OnBrushSize);
                OnBrushSize(BrushSize.value);
            }
            foreach (Slider slider in FinishSliders)
            {
                if (slider != null)
                {
                    slider.onValueChanged.AddListener(OnFinishChanged);
                }
            }
            Recolour();
        }

        /// <summary>
        /// The square only ever shows ONE hue at a time, unlike the old
        /// wheel's static ring -- so every hue drag has to redraw it, not
        /// just move a slider over a texture that was already correct.
        /// </summary>
        private void OnHueChanged(float hue)
        {
            _hue = hue;
            if (SVSquare != null)
            {
                ShowSquare(SVSquare, _hue);
            }
            Recolour();
        }

        /// <summary>
        /// Keeps the panel honest about what is switched on.
        ///
        /// Polled rather than pushed because the state it reflects is changed
        /// from several places -- a swatch clears the eraser, the eyedropper
        /// switches itself back to the brush after one pick -- and a button
        /// that only repaints when its own listener fires goes stale every time
        /// something else moves it.
        /// </summary>
        private void Update()
        {
            if (Creator == null)
            {
                return;
            }

            // THE EYEDROPPER (owner, 2026-10-17: "particularly the eye dropper tool i noticed wasnt working"): it sets the creator's colour itself,
            // and the square, the hue and the preview went on showing the old one -- the pick looked like it had done nothing. Whatever chose the
            // colour, the panel now shows it.
            if (!SameColour(Creator.Colour, _shown))
            {
                Adopt(Creator.Colour);
            }

            for (int i = 0; i < ToolButtons.Length; i++)
            {
                if (ToolButtons[i] != null)
                {
                    ToolButtons[i].color = (int)Creator.Current == i ? Active : Idle;
                }
            }
            // The [ and ] keys change the size on the creator itself (CharacterCreator.SetBrushSize); the slider follows.
            if (BrushSize != null && Mathf.RoundToInt(BrushSize.value) != Creator.BrushRadiusPixels)
            {
                BrushSize.SetValueWithoutNotify(Creator.BrushRadiusPixels);
                if (BrushLabel != null)
                {
                    BrushLabel.text = CreatorKit.SizeLabel(Creator.BrushRadiusPixels);
                }
            }
            ShowFinish(Creator.Finish);
            if (Hint != null)
            {
                string hint = Creator.Current == CharacterCreator.Tool.Select ? SelectHint : PaintHint;
                if (Hint.text != hint)
                {
                    Hint.text = hint;
                }
            }
            if (MirrorButton != null)
            {
                MirrorButton.color = Creator.Mirroring ? Active : Idle;
            }
            if (EraserButton != null)
            {
                EraserButton.color = Creator.Erasing ? Active : Idle;
            }
            if (UndoButton != null)
            {
                UndoButton.interactable = Creator.CanUndo;
            }
            if (RedoButton != null)
            {
                RedoButton.interactable = Creator.CanRedo;
            }
        }

        /// <summary>A finish slider moved: all of them together are the creator's finish (and that of what its select tool has picked).</summary>
        private void OnFinishChanged(float moved)
        {
            if (Creator == null || FinishSliders.Length < CreatorKit.FinishNames.Length)
            {
                return;
            }
            Creator.SetFinish(PaintFinish.Percent(Amount(CreatorKit.MetalRow), Amount(CreatorKit.RubberRow), Amount(CreatorKit.ClothRow),
                                                  Amount(CreatorKit.PlasticRow)));
            ShowFinish(Creator.Finish);
        }

        private int Amount(int slider) => FinishSliders[slider] != null ? Mathf.RoundToInt(FinishSliders[slider].value) : 0;

        /// <summary>
        /// The sliders and their numbers on the creator's finish: it changes without them when the eyedropper or the select tool reads a
        /// patch's.
        /// </summary>
        private void ShowFinish(PaintFinish finish)
        {
            if (FinishSliders.Length < CreatorKit.FinishNames.Length)
            {
                return;
            }
            Show(CreatorKit.MetalRow, finish.MetalPercent);
            Show(CreatorKit.PlasticRow, finish.PlasticPercent);
            Show(CreatorKit.RubberRow, finish.RubberPercent);
            Show(CreatorKit.ClothRow, finish.ClothPercent);
        }

        private void Show(int row, int percent)
        {
            if (FinishSliders[row] != null && Mathf.RoundToInt(FinishSliders[row].value) != percent)
            {
                FinishSliders[row].SetValueWithoutNotify(percent);
            }
            if (row < FinishLabels.Length && FinishLabels[row] != null)
            {
                string text = CreatorKit.FinishNames[row] + "  " + percent;
                if (FinishLabels[row].text != text)
                {
                    FinishLabels[row].text = text;
                }
            }
        }

        private void OnBrushSize(float value)
        {
            int size = Mathf.RoundToInt(value);
            if (Creator != null)
            {
                Creator.BrushRadiusPixels = size;
            }
            if (BrushLabel != null)
            {
                BrushLabel.text = CreatorKit.SizeLabel(size);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Pick(eventData);
        }

        /// <summary>Dragging across the wheel picks continuously, like a real one.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            Pick(eventData);
        }

        private void Pick(PointerEventData eventData)
        {
            if (SVSquare == null)
            {
                return;
            }
            // This sits on the whole tool column: a click on anything there that takes no click of its own (the brush slider) arrives here
            // too, and clamped onto the square it picked black (owner, 2026-11-10: "when you adjust paint brush size it resets whatever color
            // you had selected to black"). Only a press that began on the square picks.
            GameObject pressed = eventData.pointerPressRaycast.gameObject;
            if (pressed == null || !pressed.transform.IsChildOf(SVSquare.transform))
            {
                return;
            }

            var rect = (RectTransform)SVSquare.transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                return;
            }

            // rect.rect is centred on (0,0) for a middle-pivoted transform, so
            // this normalises into [0,1] regardless of what size the layout
            // gave it -- x is saturation, y is value, matching the texture
            // BuildSquare paints. Clamped rather than rejected outside the
            // bounds: unlike the old wheel's circle-in-a-square, every point
            // in this rect is a real, valid colour, so a drag that slides
            // past the edge should still pick the nearest one on it.
            Rect area = rect.rect;
            _saturation = Mathf.Clamp01((local.x - area.xMin) / area.width);
            _value = Mathf.Clamp01((local.y - area.yMin) / area.height);
            Recolour();
        }

        private static bool SameColour(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;
        }

        private void Recolour()
        {
            Color picked = Color.HSVToRGB(_hue, _saturation, _value);
            _shown = picked;

            if (Creator != null)
            {
                Creator.Colour = picked;
                // Choosing a colour means you want to paint with it. Leaving
                // the eraser on would force every stroke white and make the
                // square look broken.
                Creator.Erasing = false;
            }
            if (Preview != null)
            {
                Preview.color = picked;
            }
        }

        /// <summary>Called by a palette swatch, so the picker keeps up with it.</summary>
        public void Adopt(Color colour)
        {
            Color.RGBToHSV(colour, out _hue, out _saturation, out _value);
            if (Hue != null)
            {
                Hue.SetValueWithoutNotify(_hue);
            }
            if (SVSquare != null)
            {
                ShowSquare(SVSquare, _hue);
            }
            Recolour();
        }

        /// <summary>
        /// Saturation across, value up, for one fixed hue -- Godot's own
        /// default ColorPicker shape (SHAPE_HSV_RECTANGLE), which the
        /// original character creator used unmodified. The wheel this
        /// replaced baked every hue into one static ring; this square only
        /// ever holds the one hue the slider is currently on, so the caller
        /// has to rebuild it whenever that hue changes rather than once.
        /// </summary>
        public static Texture2D BuildSquare(float hue)
        {
            var texture = new Texture2D(SquareSize, SquareSize, TextureFormat.RGB24, false)
            {
                name = SquareName,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[SquareSize * SquareSize];
            for (int y = 0; y < SquareSize; y++)
            {
                float value = (y + 0.5f) / SquareSize;
                for (int x = 0; x < SquareSize; x++)
                {
                    float saturation = (x + 0.5f) / SquareSize;
                    pixels[y * SquareSize + x] = Color.HSVToRGB(hue, saturation, value);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private const string SquareName = "CityXColourSquare";

        /// <summary>
        /// Puts a hue's square on a picker's image and lets go of the square it showed before. A square is made at every step of the hue
        /// slider, and a texture is not collected with whatever last showed it: every picker changes its square through here.
        /// </summary>
        public static void ShowSquare(RawImage image, float hue)
        {
            Texture old = image.texture;
            image.texture = BuildSquare(hue);
            if (old == null || old.name != SquareName)
            {
                return;   // not one of these: somebody else's to keep
            }
            if (Application.isPlaying)
            {
                Destroy(old);
            }
            else
            {
                DestroyImmediate(old);
            }
        }

        /// <summary>Every hue at full saturation and value, left to right -- the strip behind the hue slider's handle.</summary>
        public static Texture2D BuildHueStrip()
        {
            var texture = new Texture2D(HueStripSize, 1, TextureFormat.RGB24, false)
            {
                name = "CityXHueStrip",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[HueStripSize];
            for (int x = 0; x < HueStripSize; x++)
            {
                pixels[x] = Color.HSVToRGB((x + 0.5f) / HueStripSize, 1.0f, 1.0f);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
