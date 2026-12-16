using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// A colour picker that is a saturation/value square and a hue strip, the same shape as the paint's (CreatorControls), so they read the same:
    /// the hair's (HairColourControls) and the drawn pupil's (PupilColours). It LIVES ON THE SQUARE ITSELF, because the square is what takes the
    /// clicks and drags.
    ///
    /// A COMPONENT, NOT LISTENERS ADDED BY A BUILDER, for the reason ButtonAction gives: a listener added from an editor script does not survive the
    /// scene being saved.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public abstract class SquarePicker : MonoBehaviour, IPointerClickHandler, IDragHandler, IColourPicker
    {
        [Tooltip("Picks the hue the square is drawn for.")]
        public Slider Hue;

        [Tooltip("Shows the picked colour.")]
        public Image Preview;

        private RawImage _square;

        /// <summary>The square, fetched on first use so it also works where Awake has not run (the editor screenshot tool).</summary>
        private RawImage Square => _square != null ? _square : (_square = GetComponent<RawImage>());

        private float _hue;
        private float _saturation;
        private float _value = 1.0f;

        /// <summary>The colour the picker is showing.</summary>
        public Color Current => Color.HSVToRGB(_hue, _saturation, _value);

        public float Saturation => _saturation;

        public float Value => _value;

        /// <summary>The colour of what is being coloured, as it is now; null where there is nothing yet.</summary>
        protected abstract Color? Worn { get; }

        /// <summary>Colours it.</summary>
        protected abstract void Use(Color picked);

        /// <summary>Whether a hue picked while the colour is all but black, white or grey makes it a clear one, so that the hue is seen; the hair's stays as dark as it was.</summary>
        protected virtual bool HueAlwaysShows => false;

        /// <summary>Saturation times value under which no hue is seen, and the colour one is made then.</summary>
        private const float Colourless = 0.2f, ClearSaturation = 0.75f, ClearValue = 0.85f;

        private void Awake()
        {
            if (Square.texture == null)
            {
                Square.texture = CreatorControls.BuildSquare(_hue);
            }
            if (Hue != null)
            {
                var strip = Hue.GetComponent<RawImage>();
                if (strip != null && strip.texture == null)
                {
                    strip.texture = CreatorControls.BuildHueStrip();
                }
                Hue.onValueChanged.AddListener(OnHueChanged);
            }
            Refresh();
        }

        private void OnEnable()
        {
            Refresh();
        }

        /// <summary>
        /// Makes the picker show whatever colour the thing is now, WITHOUT changing it: for when the creator opens on a character who already has a
        /// colour (ReDraw), so the picker does not sit on the colour it was built with while the hair wears another.
        /// </summary>
        public void Refresh()
        {
            Color? worn = Worn;
            if (worn.HasValue)
            {
                Color.RGBToHSV(worn.Value, out _hue, out _saturation, out _value);
                Show();
            }
        }

        /// <summary>Called by a swatch: picks that colour, and moves the picker to it.</summary>
        public void Adopt(Color colour)
        {
            Color.RGBToHSV(colour, out _hue, out _saturation, out _value);
            Show();
            Apply();
        }

        private void RedrawSquare() => CreatorControls.ShowSquare(Square, _hue);

        private void Show()
        {
            RedrawSquare();
            if (Hue != null)
            {
                Hue.SetValueWithoutNotify(_hue);
            }
            if (Preview != null)
            {
                Preview.color = Current;
            }
        }

        private void OnHueChanged(float hue)
        {
            _hue = hue;
            if (HueAlwaysShows && _saturation * _value < Colourless)
            {
                (_saturation, _value) = (ClearSaturation, ClearValue);
            }
            RedrawSquare();
            Apply();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Pick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            Pick(eventData);
        }

        private void Pick(PointerEventData eventData)
        {
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                return;
            }

            // x is saturation, y is value, clamped: a drag that slides past the edge still picks
            // the nearest colour on it (every point in the square is a real colour).
            Rect area = rect.rect;
            _saturation = Mathf.Clamp01((local.x - area.xMin) / area.width);
            _value = Mathf.Clamp01((local.y - area.yMin) / area.height);
            Apply();
        }

        private void Apply()
        {
            Color picked = Current;
            Use(picked);
            if (Preview != null)
            {
                Preview.color = picked;
            }
        }
    }
}
