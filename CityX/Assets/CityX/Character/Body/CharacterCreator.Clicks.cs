using System;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A click on a part of the face brings up its page (owner, 2026-12-16: "if you click the eyes or mouth, then the eye tab would pop up or the mouth
    /// tab"), the nose too. A click is a press let go where it was made: one that moves turns the body, drags the part or paints, as it does beside the face. On the WAR
    /// PAINT tab a press on a part therefore waits to see which it is, and the stroke then begins where the press was.
    /// </summary>
    public sealed partial class CharacterCreator
    {
        /// <summary>How far a press may move and still be a click, as a share of the screen's height.</summary>
        private const float ClickMoves = 0.006f;

        /// <summary>A part of the face was clicked whose page is not up.</summary>
        public event Action<Part> PartClicked;

        private Part _pressedPart;
        private Vector2 _pressedAt;
        private bool _strokeWaits, _strokeAdds;

        private void PressOnAPart(Vector2 screenPosition, bool adding)
        {
            _pressedAt = screenPosition;
            _pressedPart = PartClicked != null ? PartAt(screenPosition) : Part.None;
            if (_pressedPart == Placing) _pressedPart = Part.None;
            _strokeWaits = PaintEnabled && _pressedPart != Part.None;
            _strokeAdds = adding;
        }

        /// <summary>The press has moved to <paramref name="screenPosition"/>: too far for a click, and the stroke that waited begins.</summary>
        private void MoveThePress(Vector2 screenPosition)
        {
            if (_pressedPart == Part.None || Vector2.Distance(_pressedAt, screenPosition) <= ClickMoves * Screen.height)
            {
                return;
            }
            _pressedPart = Part.None;
            if (_strokeWaits)
            {
                _strokeWaits = false;
                UseTheTool(_pressedAt, _strokeAdds);
            }
        }

        private void EndThePress()
        {
            Part clicked = _pressedPart;
            _pressedPart = Part.None;
            _strokeWaits = false;
            if (clicked != Part.None)
            {
                PartClicked?.Invoke(clicked);
            }
        }

        /// <summary>The part of the face seen at a screen point, whichever page is up; none behind an arm, or where there is nothing but painted head.</summary>
        private Part PartAt(Vector2 screenPosition)
        {
            bool met = Raycast(screenPosition, out _, out int triangle);
            if (_onTheNose)
            {
                return Part.Nose;
            }
            if (!met || !IsOnTheHead(triangle) || !OnTheHead(screenPosition, out Vector3 way))
            {
                return Part.None;
            }
            if (HasAnEyeball)
            {
                return Vector3.Angle(way, Vector3.forward) <= Iris.HalfAngle ? Part.Eyes : Part.None;
            }
            return IsAt(Part.Eyes, way) ? Part.Eyes : IsAt(Part.Nose, way) ? Part.Nose : IsAt(Part.Mouth, way) ? Part.Mouth : Part.None;   // (as they lie over each other)
        }

        /// <summary>Whether a triangle, as the brush counts them, is the skull's: they come after the skin's and before those of what a species has beyond it.</summary>
        private bool IsOnTheHead(int triangle)
        {
            return triangle >= _paint.BodyTriangleCount && (_surfaces.Count <= 2 || triangle < _surfaces[2].FirstTriangle);
        }
    }
}
