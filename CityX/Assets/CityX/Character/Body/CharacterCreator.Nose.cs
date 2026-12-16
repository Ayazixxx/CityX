using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The nose on the body being made, and putting it where it is wanted, as the mouth is: dragged up or down the head, and sized by the knob on its corner.</summary>
    public sealed partial class CharacterCreator
    {
        private bool HasANose => Face.Nose != Noses.None;

        /// <summary>Gives the body one of Core.Noses.</summary>
        public void SetNose(string nose)
        {
            _face.Nose = nose;
            WearTheFace();
        }

        /// <summary>Puts the nose so far up and makes it such a size (<see cref="FaceLook.NoseUp"/>, <see cref="FaceLook.NoseSize"/>).</summary>
        public void PlaceNose(int up, int size)
        {
            _face.NoseUp = up;
            _face.NoseSize = size;
            FaceNose.Wear(gameObject, _face);
        }

        private Rect NoseBox()
        {
            Rect box = NoseShape.For(Face).Box;
            return Rect.MinMaxRect(box.xMin - BoxOff, box.yMin - BoxOff, box.xMax + BoxOff, box.yMax + BoxOff);
        }

        private bool IsTheNoseAt(Vector3 way) => NoseBox().Contains(EyeShape.PlaceOn(Quaternion.Inverse(NoseShape.TurnTo(Face)) * way));
    }
}
