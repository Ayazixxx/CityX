using System;
using CityX.Character;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// Putting the eyes, the mouth or the nose where they are wanted, on the page of each (FacePage; owner, 2026-12-15: "get rid of the height and apart slider
    /// and just make it so i can hold click and drag it around wherever i want, and some way to rotate it as well as flip it"). While its page is up the
    /// part on the head is dragged (CharacterCreator.Placing), and has a box round it with knobs: one over an eye that turns them, one on the corner that
    /// sizes the part. FLIP and RESET are under the parts.
    /// </summary>
    [DefaultExecutionOrder(1000)]   // after the body has been posed for this frame
    public sealed class FacePlacing : MonoBehaviour
    {
        public CharacterCreator Creator;

        public CharacterCreator.Part Part;

        public FaceBox Box;

        [Tooltip("The knob that turns the part; only the eyes have one.")]
        public FaceKnob Turn;

        [Tooltip("The knob that sizes it.")]
        public FaceKnob Size;

        [Tooltip("Only the eyes have one: both halves of a mouth or a nose are alike.")]
        public Button Flip;

        public Button Reset;

        /// <summary>How far off the box the knobs' middles are, in canvas units: however small the head is on the screen, they cover neither the part nor each other.</summary>
        private const float TurnOff = 26.0f, SizeOff = 14.0f;

        /// <summary>The box is faint, and bright with the pointer on the part or the part in hand.</summary>
        private static readonly Color Faint = new Color(1.0f, 1.0f, 1.0f, 0.45f), Bright = CreatorKit.Gold;

        private readonly Vector3[] _round = new Vector3[CharacterCreator.BoxPoints];

        private CanvasGroup[] _pages;
        private RectTransform _canvas;
        private Func<Vector3, Vector2> _seen;

        private void Awake()
        {
            _pages = GetComponentsInParent<CanvasGroup>(true);
            _canvas = (RectTransform)GetComponentInParent<Canvas>(true).rootCanvas.transform;
            _seen = OnTheCanvas;
            Show(false);
        }

        private void OnDisable() => PutAway();

        private void PutAway()
        {
            if (Creator != null && Creator.Placing == Part)
            {
                Creator.Placing = CharacterCreator.Part.None;
            }
            Show(false);
        }

        private void LateUpdate()
        {
            if (Creator == null || !Array.TrueForAll(_pages, page => page.interactable))
            {
                PutAway();
                return;
            }
            Creator.Placing = Part;
            if (Flip != null) Flip.interactable = Creator.EyesCanTurn;
            Reset.interactable = Creator.PartIsMoved;
            Follow();
        }

        /// <summary>Lays the box and its knobs over the part as the creator's camera sees it now.</summary>
        public void Follow()
        {
            if (Creator.Placing != Part || Creator.InputBlocked || !Creator.BoxRound(_round))
            {
                Show(false);
                return;
            }
            Show(true);
            Box.HasAStem = Hang(Turn, TurnOff, out Box.StemFrom, out Box.StemTo);
            Hang(Size, SizeOff, out Vector2 corner, out Vector2 at);
            Size.transform.localRotation = Quaternion.FromToRotation(Vector2.one, at - corner);   // its arrow points the way it is pulled
            bool pointed = Size.Pointed || (Turn != null && Turn.Pointed);
            Box.color = Creator.PartHeld || Creator.PartUnderPointer || pointed ? Bright : Faint;
            Box.Lay(_round, _seen);
        }

        /// <summary>Puts a knob beside the box where it hangs; false for one the part does not have now.</summary>
        private bool Hang(FaceKnob knob, float off, out Vector2 from, out Vector2 to)
        {
            from = to = default;
            if (knob == null)
            {
                return false;
            }
            bool has = Creator.PartHas(knob.Does);
            if (knob.gameObject.activeSelf != has) knob.gameObject.SetActive(has);
            if (has)
            {
                (Vector3 hangs, Vector3 beyond) = Creator.KnobHangs(knob.Does);
                from = OnTheCanvas(hangs);
                to = from + (OnTheCanvas(beyond) - from).normalized * off;
                knob.transform.localPosition = to;
                knob.Face.color = Creator.Holds(knob.Does) || knob.Pointed ? Bright : Color.white;
            }
            return has;
        }

        private void Show(bool shown)
        {
            if (Box.gameObject.activeSelf != shown)
            {
                Box.gameObject.SetActive(shown);
            }
        }

        /// <summary>Where a place in the world is seen, in the box's own space. (The creator's camera has the whole screen, as its canvas has.)</summary>
        private Vector2 OnTheCanvas(Vector3 place)
        {
            Vector2 seen = Creator.Camera.WorldToViewportPoint(place);
            Rect whole = _canvas.rect;
            return Box.transform.InverseTransformPoint(_canvas.TransformPoint(whole.min + Vector2.Scale(seen, whole.size)));
        }
    }
}
