using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The mouth on the body being made, and putting it where it is wanted: dragged up or down the head, and made bigger or smaller by the knob on its
    /// corner (owner, 2026-12-15: "add ability so adjust move mouth up or down and adjust mouth size").
    /// </summary>
    public sealed partial class CharacterCreator
    {
        /// <summary>The shapes this body's mouths are fitted in: its own, or one would be kept for every place a mouth is dragged over.</summary>
        private readonly Dictionary<string, MouthShape> _mouths = new Dictionary<string, MouthShape>();

        /// <summary>From the angle up the head the mouth is held by to how far up it is, degrees.</summary>
        private float _mouthGrip;

        /// <summary>How far across the screen from the mouth's middle the knob was taken hold of, and how far across the head the lips went then, of its radius.</summary>
        private float _sizeGrip, _sizeThen;

        private bool HasAMouth => Face.Mouth != Mouths.None;

        /// <summary>Gives the body one of Core.Mouths, which opens and shuts once to show that it does.</summary>
        public void SetMouth(string mouth)
        {
            _face.Mouth = mouth;
            WearTheFace();
            FaceMouth worn = FaceMouth.On(gameObject);
            if (worn != null)
            {
                worn.Do(MouthMotion.Shown);
            }
        }

        /// <summary>Puts the mouth so far up and makes it such a size (<see cref="FaceLook.MouthUp"/>, <see cref="FaceLook.MouthSize"/>).</summary>
        public void PlaceMouth(int up, int size)
        {
            _face.MouthUp = up;
            _face.MouthSize = size;
            FaceMouth.Wear(gameObject, _face, OwnMouth());
        }

        private void ResetTheMouth() => PlaceMouth(0, 0);

        /// <summary>The shape the mouth this body has is drawn in; null for none.</summary>
        private MouthShape OwnMouth()
        {
            FaceLook face = Face;
            if (!_mouths.TryGetValue(face.Mouth, out MouthShape own))
            {
                own = _mouths[face.Mouth] = MouthShape.Load(face.Mouth)?.Own();
            }
            own?.Put(face.MouthUp, face.MouthSize);
            return own;
        }

        /// <summary>How far to the side and how far up the head <paramref name="way"/> goes, degrees, as a mouth is measured.</summary>
        private static Vector2 AsideAndUp(Vector3 way) => new Vector2(Mathf.Asin(Mathf.Clamp(-way.x, -1.0f, 1.0f)), Mathf.Atan2(way.y, way.z)) * Mathf.Rad2Deg;

        private static Vector3 OnTheHead(Vector2 asideAndUp) => Quaternion.AngleAxis(-asideAndUp.y, Vector3.right) * Quaternion.AngleAxis(-asideAndUp.x, Vector3.up) * Vector3.forward;

        private Rect MouthBox()
        {
            MouthShape shape = OwnMouth();
            const float Off = (BoxOff + EyeOutline.Edge) / FusedBodyShape.HeadRadius * Mathf.Rad2Deg;
            return Rect.MinMaxRect(-shape.Aside - Off, shape.Bottom - Off, shape.Aside + Off, shape.Top + Off);
        }

        private bool IsTheMouthAt(Vector3 way) => MouthBox().Contains(AsideAndUp(way));

        private bool TakeTheMouth(Vector3 way)
        {
            _mouthGrip = Face.MouthUp - AsideAndUp(way).y;
            return IsTheMouthAt(way);
        }

        private void MoveTheMouth(Vector3 way)
        {
            PlaceMouth(Mathf.Clamp(Mathf.RoundToInt(AsideAndUp(way).y + _mouthGrip), Mouths.Lowest, Mouths.Highest), Face.MouthSize);
        }

        private float AcrossFromTheMouth(Vector2 screenPosition)
        {
            MouthShape shape = OwnMouth();
            return Mathf.Max(1.0f, Mathf.Abs(screenPosition.x - Camera.WorldToScreenPoint(InTheWorld(new Vector2(0.0f, (shape.Top + shape.Bottom) * 0.5f))).x));
        }

        private void TakeTheMouthsSize(Vector2 screenPosition)
        {
            _sizeGrip = AcrossFromTheMouth(screenPosition);
            _sizeThen = Mathf.Sin(OwnMouth().Aside * Mathf.Deg2Rad);
        }

        /// <summary>The lips' end keeps under the pointer as far from the middle as it was, seen from in front.</summary>
        private void SizeTheMouth(Vector2 screenPosition)
        {
            FaceLook face = Face;
            float first = OwnMouth().Aside / FacePart.ScaleOf(face.MouthSize);
            float aside = Mathf.Asin(Mathf.Min(1.0f, _sizeThen * AcrossFromTheMouth(screenPosition) / _sizeGrip)) * Mathf.Rad2Deg;
            PlaceMouth(face.MouthUp, Mathf.Clamp(FacePart.StepsTo(aside / first), Mouths.Smallest, Mouths.LargestOf(face.Mouth)));
        }
    }
}
