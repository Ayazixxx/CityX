using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Putting the parts of a face where they are wanted, on the head itself (owner, 2026-12-15: "just make it so i can hold click and drag it around
    /// wherever i want, and some way to rotate it as well as flip it"): a part is taken hold of and dragged, and the knobs on the box round it
    /// (UI.FacePlacing) turn it and size it. What each part does of that is in CharacterCreator.Eyes and .Mouth.
    /// </summary>
    public sealed partial class CharacterCreator
    {
        /// <summary>A part of the face that is put by hand.</summary>
        public enum Part
        {
            None,
            Eyes,
            Mouth,
        }

        /// <summary>The knobs on the box round a part.</summary>
        public enum Knob
        {
            Turn,
            Size,
        }

        /// <summary>The part that can be taken hold of now: the one whose page is up (UI.FacePlacing). A press beside it turns the body.</summary>
        public Part Placing;

        /// <summary>How far past its own edge a part can still be taken hold of, metres on the head.</summary>
        private const float Grasp = 0.012f;

        /// <summary>How far the box stands off the part, metres on the head.</summary>
        private const float BoxOff = 0.010f;

        /// <summary>How far round the head's edge the part still has its box, so that one dragged to the very edge keeps it: the sine of the angle.</summary>
        private const float RoundTheEdge = 0.2f;

        /// <summary>The points round the box (<see cref="BoxRound"/>): so many on a side that it lies on the round head.</summary>
        public const int BoxPoints = 4 * BoxSide;

        private const int BoxSide = 6;

        private enum Grip
        {
            None,
            ThePart,
            ItsTurn,
            ItsSize,
        }

        private Grip _grip;

        /// <summary>Whether the part is held, or a knob of its.</summary>
        public bool PartHeld => _grip != Grip.None;

        public bool Holds(Knob knob) => _grip == (knob == Knob.Turn ? Grip.ItsTurn : Grip.ItsSize);

        /// <summary>Whether a press at the pointer would take hold of the part.</summary>
        public bool PartUnderPointer { get; private set; }

        /// <summary>Whether the body has the part whose page is up.</summary>
        public bool HasThePart => Placing == Part.Eyes ? HasEyes : Placing == Part.Mouth && HasAMouth;

        /// <summary>Whether the part has that knob: one that looks the same however it is turned is only sized.</summary>
        public bool PartHas(Knob knob) => HasThePart && (knob == Knob.Size || (Placing == Part.Eyes && EyesCanTurn));

        /// <summary>Whether it is anywhere but where, and as, it is first put.</summary>
        public bool PartIsMoved => Placing == Part.Eyes ? EyesAreMoved : Placing == Part.Mouth && (Face.MouthUp != 0 || Face.MouthSize != 0);

        private bool TakeAPart(Vector2 screenPosition)
        {
            if (!HasThePart || !OnTheHead(screenPosition, out Vector3 way) || !(Placing == Part.Eyes ? TakeAnEye(way) : TakeTheMouth(way)))
            {
                return false;
            }
            _grip = Grip.ThePart;
            return true;
        }

        /// <summary>Takes hold of a knob on the part's box: the mouse then drags that, until the button is let go.</summary>
        public void TakeAKnob(Knob knob, Vector2 screenPosition)
        {
            if (!PartHas(knob))
            {
                return;
            }
            if (knob == Knob.Turn) TakeTheTurn(screenPosition);
            else if (Placing == Part.Eyes) TakeTheEyesSize(screenPosition);
            else TakeTheMouthsSize(screenPosition);
            _grip = knob == Knob.Turn ? Grip.ItsTurn : Grip.ItsSize;
        }

        /// <summary>Drags what is held; false with nothing in hand.</summary>
        private bool DragThePart(Vector2 screenPosition)
        {
            if (_grip == Grip.None)
            {
                return false;
            }
            OnTheHead(screenPosition, out Vector3 way);
            switch (Placing)
            {
                case Part.Eyes when _grip == Grip.ThePart: MoveTheEyes(way); break;
                case Part.Eyes when _grip == Grip.ItsTurn: TurnTheEyes(screenPosition); break;
                case Part.Eyes: SizeTheEyes(screenPosition); break;
                case Part.Mouth when _grip == Grip.ThePart: MoveTheMouth(way); break;
                case Part.Mouth: SizeTheMouth(screenPosition); break;
            }
            return true;
        }

        /// <summary>Puts the part back where it is first put, as big and as upright as it is then.</summary>
        public void ResetThePart()
        {
            if (Placing == Part.Eyes) ResetTheEyes();
            else if (Placing == Part.Mouth) ResetTheMouth();
        }

        private void LookUnderThePointer(Vector2 screenPosition)
        {
            PartUnderPointer = !PaintEnabled && HasThePart && OnTheHead(screenPosition, out Vector3 way)
                && (Placing == Part.Eyes ? EyeAt(way) != 0 : IsTheMouthAt(way)) && !OverInterface();
        }

        /// <summary>Where the box round the part is in the world, for <see cref="BoxPoints"/> points one after another; false with the part round the back of the head.</summary>
        public bool BoxRound(Vector3[] box)
        {
            if (!HasThePart || HeadRenderer == null || Camera == null)
            {
                return false;
            }
            Rect around = BoxOfThePart();
            for (int i = 0; i < BoxPoints; i++)
            {
                float along = i % BoxSide / (float)BoxSide;
                var at = (i / BoxSide) switch
                {
                    0 => new Vector2(along, 0.0f),
                    1 => new Vector2(1.0f, along),
                    2 => new Vector2(1.0f - along, 1.0f),
                    _ => new Vector2(0.0f, 1.0f - along),
                };
                box[i] = InTheWorld(Rect.NormalizedToPoint(around, at));
            }
            Vector3 middle = InTheWorld(around.center);
            return Vector3.Dot((middle - HeadRenderer.transform.position).normalized, (Camera.transform.position - middle).normalized) > -RoundTheEdge;
        }

        /// <summary>The place on the box that a knob hangs from, and one beyond it, the way it hangs: over an eye to turn it, at the outer corner to size the part.</summary>
        public (Vector3 From, Vector3 To) KnobHangs(Knob knob)
        {
            Rect around = BoxOfThePart();
            (Vector2 from, Vector2 way) = knob == Knob.Turn ? (new Vector2(0.0f, around.yMax), Vector2.up)
                : Placing == Part.Eyes ? (new Vector2(around.xMax, around.yMin), new Vector2(1.0f, -1.0f))
                : (around.max, Vector2.one);
            return (InTheWorld(from), InTheWorld(from + way * (around.height * 0.1f)));
        }

        private Rect BoxOfThePart() => Placing == Part.Eyes ? EyeBox() : MouthBox();

        /// <summary>A place in the part's own box, on the head.</summary>
        private Vector3 InTheWorld(Vector2 at)
        {
            Vector3 way = Placing == Part.Eyes ? OnTheHeldEye(at) : OnTheHead(at);
            return HeadRenderer.transform.TransformPoint(way * FusedBodyShape.HeadRadius);
        }

        /// <summary>The way from the head's middle to what a screen point is over, as the head is turned; beside the head, to the nearest of its edge, and false.</summary>
        private bool OnTheHead(Vector2 screenPosition, out Vector3 way)
        {
            Ray ray = Camera.ScreenPointToRay(screenPosition);
            Transform head = HeadRenderer.transform;
            Vector3 from = head.InverseTransformPoint(ray.origin), along = head.InverseTransformDirection(ray.direction);
            float middle = -Vector3.Dot(from, along);
            Vector3 nearest = from + along * middle;
            float inside = FusedBodyShape.HeadRadius * FusedBodyShape.HeadRadius - nearest.sqrMagnitude;
            way = (inside > 0.0f ? nearest - along * Mathf.Sqrt(inside) : nearest).normalized;
            return inside > 0.0f;
        }
    }
}
