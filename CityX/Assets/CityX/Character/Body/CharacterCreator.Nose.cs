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

        /// <summary>The nose as a ray meets it, where it stands out of the head, and the mesh that was made from.</summary>
        private Surface _raisedNose;

        private Mesh _raisedNoseMesh;

        /// <summary>Whether what was last looked for was found on it.</summary>
        private bool _onTheNose;

        /// <summary>
        /// The ray against the body with its nose on. The nose wears the paint of the head straight under it (RaisedNose.Skin), so the brush knows nothing of it:
        /// what is met on the nose is found again from there down onto the head.
        /// </summary>
        private bool FindPastTheNose(Ray ray, out Vector3 localPoint, out int triangle)
        {
            bool met = Find(ray, out localPoint, out triangle, out float metres);
            _onTheNose = MeetsTheNose(ray, out SurfaceHit hit) && hit.Metres < metres;
            if (!_onTheNose)
            {
                return met;
            }
            _raisedNose.OnTheScreen(hit, out Vector3 at, out Vector3 normal);
            Transform head = HeadRenderer.transform;
            Vector3 way = head.InverseTransformPoint(at).normalized, above = head.TransformPoint(way * (FusedBodyShape.HeadRadius + AboveTheHead));
            met = Find(new Ray(above, head.position - above), out localPoint, out triangle, out _);
            (_hitNow, _normalNow) = (at, normal);   // (the brush ring lies on the nose)
            return met;
        }

        private const float AboveTheHead = 0.01f;

        private bool MeetsTheNose(Ray ray, out SurfaceHit hit)
        {
            hit = default;
            if (HeadRenderer == null || !HeadRenderer.TryGetComponent(out FaceNose worn) || worn.Skin == null)
            {
                return false;
            }
            if (_raisedNose == null || _raisedNoseMesh != worn.Skin.sharedMesh)
            {
                _raisedNoseMesh = worn.Skin.sharedMesh;
                _raisedNose = new Surface(worn.Skin.transform, null, _raisedNoseMesh, Matrix4x4.identity, 0);
            }
            return _raisedNose.Cast(ray, out hit);
        }

        private bool IsTheNoseAt(Vector3 way) => NoseBox().Contains(EyeShape.PlaceOn(Quaternion.Inverse(NoseShape.TurnTo(Face)) * way));
    }
}
