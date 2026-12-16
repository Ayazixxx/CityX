using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// Where a player draws a pupil (PupilPanel; owner, 2026-12-15: "a pencil icon for draw your own and make a draw your own pupil system"): the white
    /// of the eye, large, drawn on with the mouse, and the same drawing on both eyes of the head as it is drawn. The pad and its tools are up only while
    /// the pupil is the player's own.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class PupilPad : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
    {
        /// <summary>The buttons under the pad (ButtonAction.Kind.CreatorPupilPad).</summary>
        public enum Tool
        {
            Eraser,
            Undo,
            Redo,
            Clear,
        }

        public CharacterCreator Creator;

        [Tooltip("The pad and its tools, all of them.")]
        public CanvasGroup Panel;

        [Tooltip("The black edge round the eye: the eye with it, under the pad.")]
        public RawImage Edge;

        [Tooltip("The brush's radius, in the drawing's pixels.")]
        public Slider Brush;

        public Text BrushLabel;

        [Tooltip("The brush, at the pointer.")]
        public PadRing Ring;

        public Image EraserButton;
        public Button UndoButton, RedoButton;

        public Color Colour = Color.black;

        public bool Erasing;

        /// <summary>The brush's radius: at the most, a click in the middle colours the whole eye.</summary>
        public const int FinestBrush = 1, BroadestBrush = (int)PupilDrawing.Radius + 2, UsualBrush = 5;

        /// <summary>A press this near the middle is one on the middle, pixels: so that a click there is a pupil that is in the middle.</summary>
        private const float MiddleReach = 4.0f;

        private RawImage _pad;
        private bool _drawing;
        private Vector2 _at;

        private void Awake()
        {
            _pad = GetComponent<RawImage>();
            Ring.enabled = false;
            Update();
        }

        private void Update()
        {
            bool up = Creator != null && Creator.Face.HasDrawnPupil;
            CreatorKit.Show(Panel, up);
            if (!up)
            {
                return;
            }
            _pad.texture = Creator.PupilPicture;
            Edge.texture = EyePicture.EdgeOf(Creator.Pupil.Eye);
            UndoButton.interactable = Creator.Pupil.CanUndo;
            RedoButton.interactable = Creator.Pupil.CanRedo;
            EraserButton.color = Erasing ? CreatorControls.Active : CreatorKit.Idle;
            string label = CreatorKit.SizeLabel(Mathf.RoundToInt(Brush.value));
            if (BrushLabel.text != label)
            {
                BrushLabel.text = label;
            }
        }

        public void Use(Tool tool)
        {
            if (Creator == null)
            {
                return;
            }
            switch (tool)
            {
                case Tool.Eraser:
                    Erasing = !Erasing;
                    return;
                case Tool.Undo: Creator.Pupil.Undo(); break;
                case Tool.Redo: Creator.Pupil.Redo(); break;
                case Tool.Clear: Creator.Pupil.Clear(); break;
            }
            Creator.ShowThePupil(finished: true);
        }

        /// <summary>A stroke follows the mouse from its first step, not once it has gone as far as a drag takes to begin.</summary>
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Creator == null || eventData.button != PointerEventData.InputButton.Left || !Find(eventData.position, eventData.pressEventCamera, out Vector2 at))
            {
                return;
            }
            if (!Creator.Pupil.IsOnTheEye(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)))
            {
                return;   // beside the eye, though on the pad
            }
            _drawing = true;
            _at = Vector2.Distance(at, PupilDrawing.Middle) <= MiddleReach ? PupilDrawing.Middle : at;
            Creator.Pupil.Begin();
            StrokeTo(_at);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_drawing && Find(eventData.position, eventData.pressEventCamera, out Vector2 at))
            {
                StrokeTo(at);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_drawing && eventData.button == PointerEventData.InputButton.Left)
            {
                _drawing = false;
                Creator.ShowThePupil(finished: true);
            }
        }

        private void StrokeTo(Vector2 at)
        {
            if (Erasing)
            {
                Creator.Pupil.Erase(_at, at, Brush.value);
            }
            else
            {
                Creator.Pupil.Draw(_at, at, Brush.value, Colour);
            }
            _at = at;
            Creator.ShowThePupil(finished: false);
        }

        public void OnPointerEnter(PointerEventData eventData) => ShowTheRing(eventData);

        public void OnPointerMove(PointerEventData eventData) => ShowTheRing(eventData);

        public void OnPointerExit(PointerEventData eventData)
        {
            Ring.enabled = false;
        }

        private void ShowTheRing(PointerEventData eventData)
        {
            Ring.enabled = Find(eventData.position, eventData.enterEventCamera, out Vector2 at);
            float scale = ((RectTransform)transform).rect.width / PupilDrawing.Size;
            Ring.rectTransform.anchoredPosition = at * scale;   // (anchored at the pad's lower left corner)
            Ring.rectTransform.sizeDelta = Vector2.one * (Brush.value * 2.0f * scale);
        }

        /// <summary>The place in the drawing, in pixels, that a screen point is over.</summary>
        private bool Find(Vector2 screen, Camera camera, out Vector2 at)
        {
            var rect = (RectTransform)transform;
            bool found = RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, camera, out Vector2 local);
            at = (local - rect.rect.min) / rect.rect.width * PupilDrawing.Size;
            return found;
        }
    }
}
