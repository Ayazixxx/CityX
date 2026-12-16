using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The eyes on the body being made, and putting them where they are wanted: either is dragged about the head, turned and sized by its knobs or flipped, and the
    /// other does the same as its mirror image (owner, 2026-12-15: "synced up with both left and right eyeballs").
    /// </summary>
    public sealed partial class CharacterCreator
    {
        /// <summary>A turn this near to level, or to a half or a quarter turn from it, is brought there, degrees.</summary>
        private const int Catch = 4;

        /// <summary>The eye the box is round, 1 the body's right and -1 its left: the one last held.</summary>
        private int _eyeSide = -1;

        /// <summary>From the place on the head the eye is held by to its middle, or from where the knob is held to how far round the eye is; degrees.</summary>
        private Vector2 _eyeGrip;
        private float _turnGrip;

        /// <summary>How far from the eye's middle on the screen the knob that sizes it was taken hold of, and how many times its first size it was.</summary>
        private float _eyeSizeGrip, _eyeSizeThen;

        private bool HasEyes => Face.Eyes != Eyes.None;

        /// <summary>Whether turning the eyes or flipping them shows: a round white with a round pupil looks the same.</summary>
        public bool EyesCanTurn => HasEyes && (!EyeOutline.Of(Face.Eyes).Even || Face.HasDrawnPupil);

        private bool EyesAreMoved => Face.EyesApart != 0 || Face.EyesUp != 0 || Face.EyesTurn != 0 || Face.EyesFlipped || Face.EyesSize != 0;

        /// <summary>Gives the body one of Core.Eyes, which blink once to show that they do.</summary>
        public void SetEyes(string eyes)
        {
            _face.Eyes = eyes;
            WearTheFace();
            FaceEyes worn = FaceEyes.On(gameObject);
            if (worn != null)
            {
                worn.Blink();
            }
        }

        /// <summary>Puts both eyes where <see cref="FaceLook.EyesApart"/> and <see cref="FaceLook.EyesUp"/> say.</summary>
        public void PlaceEyes(int apart, int up)
        {
            _face.EyesApart = apart;
            _face.EyesUp = up;
            WearTheEyes();
        }

        /// <summary>Turns both eyes to so many degrees from upright, their outer ends up.</summary>
        public void TurnEyes(int degrees)
        {
            _face.EyesTurn = degrees;
            WearTheEyes();
        }

        /// <summary>Makes each eye its own mirror image: what was its inner end is its outer.</summary>
        public void FlipEyes()
        {
            _face.EyesFlipped = !_face.EyesFlipped;
            WearTheEyes();
        }

        /// <summary>Makes both eyes such a size (<see cref="FaceLook.EyesSize"/>).</summary>
        public void SizeEyes(int size)
        {
            _face.EyesSize = size;
            WearTheEyes();
        }

        private void ResetTheEyes()
        {
            _face.EyesApart = _face.EyesUp = _face.EyesTurn = _face.EyesSize = 0;
            _face.EyesFlipped = false;
            WearTheEyes();
        }

        /// <summary>How an eye stands on the head, before its turn.</summary>
        private Quaternion EyeStands(int side)
        {
            FaceLook face = Face;
            return Eyes.TurnTo(face.EyesApart, face.EyesUp, side);
        }

        /// <summary>The place on an eye, as it is turned, that <paramref name="way"/> goes to on the head (EyeOutline).</summary>
        private Vector2 OnAnEye(Vector3 way, int side)
        {
            Vector2 at = EyeShape.PlaceOn(Quaternion.Inverse(EyeStands(side) * Quaternion.AngleAxis(side * Face.EyesTurn, Vector3.forward)) * way);
            return IsMirrored(side) ? new Vector2(-at.x, at.y) : at;
        }

        private Vector3 OnTheHeldEye(Vector2 at)
        {
            if (IsMirrored(_eyeSide)) at.x = -at.x;
            return EyeStands(_eyeSide) * Quaternion.AngleAxis(_eyeSide * Face.EyesTurn, Vector3.forward) * EyeShape.OnTheHead(at);
        }

        private bool IsMirrored(int side) => side > 0 != Face.EyesFlipped;

        private EyeOutline OutlineNow => EyeOutline.Of(Face.Eyes, Face.EyesSize);

        private Rect EyeBox()
        {
            Rect box = OutlineNow.Box;
            return Rect.MinMaxRect(box.xMin - BoxOff, box.yMin - BoxOff, box.xMax + BoxOff, box.yMax + BoxOff);
        }

        /// <summary>Which eye is there, the nearer where they overlap; 0 for neither.</summary>
        private int EyeAt(Vector3 way)
        {
            Vector2 left = OnAnEye(way, -1), right = OnAnEye(way, 1);
            int nearer = left.sqrMagnitude < right.sqrMagnitude ? -1 : 1;
            return OutlineNow.PastTheWhite(nearer < 0 ? left : right) <= EyeOutline.Edge + Grasp ? nearer : 0;
        }

        private bool TakeAnEye(Vector3 way)
        {
            int side = EyeAt(way);
            if (side == 0)
            {
                return false;
            }
            FaceLook face = Face;
            (float apart, float up) = Eyes.PlaceOf(way);
            _eyeSide = side;
            _eyeGrip = new Vector2(Eyes.DegreesApart(face.EyesApart) - side * apart, Eyes.DegreesUp(face.EyesUp) - up);
            return true;
        }

        private void MoveTheEyes(Vector3 way)
        {
            (float apart, float up) = Eyes.PlaceOf(way);
            (int stepsApart, int stepsUp) = Eyes.StepsTo(_eyeSide * apart + _eyeGrip.x, up + _eyeGrip.y);
            PlaceEyes(stepsApart, stepsUp);
        }

        private Vector2 FromTheEye(Vector2 screenPosition) => screenPosition - (Vector2)Camera.WorldToScreenPoint(InTheWorld(Vector2.zero));

        private void TakeTheEyesSize(Vector2 screenPosition)
        {
            _eyeSizeGrip = Mathf.Max(1.0f, FromTheEye(screenPosition).magnitude);
            _eyeSizeThen = FacePart.ScaleOf(Face.EyesSize);
        }

        private void SizeTheEyes(Vector2 screenPosition)
        {
            SizeEyes(Mathf.Clamp(FacePart.StepsTo(_eyeSizeThen * FromTheEye(screenPosition).magnitude / _eyeSizeGrip), Eyes.Smallest, Eyes.Largest));
        }

        /// <summary>Which way a screen point is from the held eye's middle, degrees round it, the way its turn is counted.</summary>
        private float RoundTheEye(Vector2 screenPosition)
        {
            Vector2 off = FromTheEye(screenPosition);
            return _eyeSide * Mathf.Atan2(off.y, -off.x) * Mathf.Rad2Deg;
        }

        private void TakeTheTurn(Vector2 screenPosition)
        {
            _turnGrip = Face.EyesTurn - RoundTheEye(screenPosition);
        }

        private void TurnTheEyes(Vector2 screenPosition)
        {
            int turn = Eyes.TurnOf(Mathf.RoundToInt(RoundTheEye(screenPosition) + _turnGrip)), level = Mathf.RoundToInt(turn / 90.0f) * 90;
            TurnEyes(Mathf.Abs(turn - level) <= Catch ? level : turn);
        }
    }
}
