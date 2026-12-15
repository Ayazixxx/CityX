using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Putting the eyes where they are wanted: an eye is taken hold of on the head and moved about it, the other going with it as its mirror image
    /// (owner, 2026-12-15: "make it so you can adjust the location of the eyeballs and it is synced up with both left and right eyeballs").
    /// </summary>
    public sealed partial class CharacterCreator
    {
        /// <summary>On while the creator's EYES page is up (EyePlacing): a press on an eye then takes hold of it instead of turning the body.</summary>
        public bool EyesCanBeMoved;

        /// <summary>The eye held, 1 the body's right and -1 its left, 0 none; and from the place on the head it is held by to the eye's middle, degrees.</summary>
        private int _eyeHeld;
        private Vector2 _eyeGrip;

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
            FaceEyes.Wear(gameObject, _face);
        }

        private bool TakeAnEye(Vector2 screenPosition)
        {
            FaceLook face = Face;
            if (!EyesCanBeMoved || face.Eyes == Eyes.None || !OnTheHead(screenPosition, out Vector3 way))
            {
                return false;
            }
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 eye = Eyes.TurnTo(face.EyesApart, face.EyesUp, side) * Vector3.forward;
                if (Vector3.Angle(way, eye) * Mathf.Deg2Rad * FusedBodyShape.HeadRadius <= EyeShape.Radius + EyeShape.Edge)
                {
                    (float apart, float up) = Eyes.PlaceOf(way);
                    _eyeHeld = side;
                    _eyeGrip = new Vector2(Eyes.DegreesApart(face.EyesApart) - side * apart, Eyes.DegreesUp(face.EyesUp) - up);
                    return true;
                }
            }
            return false;
        }

        private void MoveTheEyes(Vector2 screenPosition)
        {
            OnTheHead(screenPosition, out Vector3 way);
            (float apart, float up) = Eyes.PlaceOf(way);
            (int stepsApart, int stepsUp) = Eyes.StepsTo(_eyeHeld * apart + _eyeGrip.x, up + _eyeGrip.y);
            PlaceEyes(stepsApart, stepsUp);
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
