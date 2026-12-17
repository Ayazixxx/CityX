using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Putting the parts of a face where they are wanted, on the head itself (owner, 2026-12-15: "just make it so i can hold click and drag it around
    /// wherever i want, and some way to rotate it as well as flip it"): a part is taken hold of and dragged, and the knobs on the box round it
    /// (UI.FacePlacing) turn it and size it. What each part does of that is in CharacterCreator.Eyes, .Mouth and .Nose.
    /// </summary>
    public sealed partial class CharacterCreator
    {
        /// <summary>A part of the face that is put by hand.</summary>
        public enum Part
        {
            None,
            Eyes,
            Mouth,
            Nose,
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

        /// <summary>From the angle up the head a mouth or a nose is held by to how far up it is, degrees.</summary>
        private float _upGrip;

        /// <summary>How far from the middle of the eye, or the nose, on the screen the knob that sizes it was taken hold of, and how many times its first size it was.</summary>
        private float _knobGrip, _scaleThen;

        /// <summary>Whether the part is held, or a knob of its.</summary>
        public bool PartHeld => _grip != Grip.None;

        public bool Holds(Knob knob) => _grip == (knob == Knob.Turn ? Grip.ItsTurn : Grip.ItsSize);

        /// <summary>Whether a press at the pointer would take hold of the part.</summary>
        public bool PartUnderPointer { get; private set; }

        /// <summary>Whether the body has the part whose page is up.</summary>
        public bool HasThePart => Placing switch { Part.Eyes => HasEyes, Part.Mouth => HasAMouth, Part.Nose => HasANose, _ => false };

        /// <summary>Whether the part has that knob: one that looks the same however it is turned is only sized.</summary>
        public bool PartHas(Knob knob) => HasThePart && (knob == Knob.Size || (Placing == Part.Eyes && EyesCanTurn));

        /// <summary>Whether it is anywhere but where, and as, it is first put.</summary>
        public bool PartIsMoved => Placing switch
        {
            Part.Eyes => EyesAreMoved,
            Part.Mouth => Face.MouthUp != 0 || Face.MouthSize != 0,
            Part.Nose => Face.NoseUp != 0 || Face.NoseSize != 0,
            _ => false,
        };

        /// <summary>Whether the body has <paramref name="part"/> and it is where <paramref name="way"/> goes to on the head.</summary>
        private bool IsAt(Part part, Vector3 way) => part switch
        {
            Part.Eyes => HasEyes && EyeAt(way) != 0,
            Part.Mouth => HasAMouth && IsTheMouthAt(way),
            Part.Nose => HasANose && IsTheNoseAt(way),
            _ => false,
        };

        /// <summary>Whether the part whose page is up is at a screen point; <paramref name="way"/> is where on the head that is.</summary>
        private bool ItIsAt(Vector2 screenPosition, out Vector3 way)
        {
            return (OnTheHead(screenPosition, out way) && IsAt(Placing, way)) || (Placing == Part.Nose && MeetsTheNose(Camera.ScreenPointToRay(screenPosition), out _));
        }

        private bool TakeAPart(Vector2 screenPosition)
        {
            if (!ItIsAt(screenPosition, out Vector3 way))
            {
                return false;
            }
            if (Placing == Part.Eyes) TakeAnEye(way);
            else _upGrip = (Placing == Part.Mouth ? Face.MouthUp : Face.NoseUp) - AsideAndUp(way).y;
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
            else if (Placing == Part.Mouth) TakeTheMouthsSize(screenPosition);
            else TakeItsSize(screenPosition, Placing == Part.Eyes ? Face.EyesSize : Face.NoseSize);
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
                case Part.Eyes: SizeEyes(SizeAt(screenPosition, Eyes.Smallest, Eyes.Largest)); break;
                case Part.Mouth when _grip == Grip.ThePart: PlaceMouth(UpAt(way, Mouths.Lowest, Mouths.Highest), Face.MouthSize); break;
                case Part.Mouth: SizeTheMouth(screenPosition); break;
                case Part.Nose when _grip == Grip.ThePart: PlaceNose(UpAt(way, Noses.Lowest, Noses.Highest), Face.NoseSize); break;
                case Part.Nose: PlaceNose(Face.NoseUp, SizeAt(screenPosition, Noses.Smallest, Noses.Largest)); break;
            }
            return true;
        }

        private int UpAt(Vector3 way, int lowest, int highest) => Mathf.Clamp(Mathf.RoundToInt(AsideAndUp(way).y + _upGrip), lowest, highest);

        /// <summary>From the middle of the held eye, or of the nose, to a screen point.</summary>
        private Vector2 FromItsMiddle(Vector2 screenPosition) => screenPosition - (Vector2)Camera.WorldToScreenPoint(InTheWorld(Vector2.zero));

        private void TakeItsSize(Vector2 screenPosition, int size)
        {
            _knobGrip = Mathf.Max(1.0f, FromItsMiddle(screenPosition).magnitude);
            _scaleThen = FacePart.ScaleOf(size);
        }

        private int SizeAt(Vector2 screenPosition, int smallest, int largest)
        {
            return Mathf.Clamp(FacePart.StepsTo(_scaleThen * FromItsMiddle(screenPosition).magnitude / _knobGrip), smallest, largest);
        }

        /// <summary>Puts the part back where it is first put, as big and as upright as it is then.</summary>
        public void ResetThePart()
        {
            if (Placing == Part.Eyes) ResetTheEyes();
            else if (Placing == Part.Mouth) PlaceMouth(0, 0);
            else if (Placing == Part.Nose) PlaceNose(0, 0);
        }

        private void LookUnderThePointer(Vector2 screenPosition)
        {
            PartUnderPointer = !PaintEnabled && ItIsAt(screenPosition, out _) && !OverInterface();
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

        /// <summary>The place on the box that a knob hangs from, and one beyond it, the way it hangs: over an eye to turn it, at a corner to size the part: a lower
        /// one for the eyes and the nose, so the eyes stay in sight.</summary>
        public (Vector3 From, Vector3 To) KnobHangs(Knob knob)
        {
            Rect around = BoxOfThePart();
            (Vector2 from, Vector2 way) = knob == Knob.Turn ? (new Vector2(0.0f, around.yMax), Vector2.up)
                : Placing == Part.Mouth ? (around.max, Vector2.one)
                : (new Vector2(around.xMax, around.yMin), new Vector2(1.0f, -1.0f));
            return (InTheWorld(from), InTheWorld(from + way * (around.height * 0.1f)));
        }

        private Rect BoxOfThePart() => Placing switch { Part.Eyes => EyeBox(), Part.Mouth => MouthBox(), _ => NoseBox() };

        /// <summary>A place in the part's own box, on the head.</summary>
        private Vector3 InTheWorld(Vector2 at)
        {
            Vector3 way = Placing switch { Part.Eyes => OnTheHeldEye(at), Part.Mouth => OnTheHead(at), _ => NoseShape.TurnTo(Face) * EyeShape.OnTheHead(at) };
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
