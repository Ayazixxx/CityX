using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The nose a head wears (Noses; docs/FACE_PARTS.md), on the head's own object: a piece lying on it, over the paint.</summary>
    [DisallowMultipleComponent]
    public sealed class FaceNose : MonoBehaviour
    {
        public const string NoseName = "FaceNose";   // (the piece's)

        // Serialized, so a body copied as it stands (ReDraw's, a figure's) knows what it is wearing.
        [SerializeField, HideInInspector] private MeshFilter _drawn;
        [SerializeField, HideInInspector] private FaceLook _look;

        /// <summary>The look the nose was put on with.</summary>
        public FaceLook Look => _look;

        /// <summary>The nose of <paramref name="body"/>; null on one that has none.</summary>
        public static FaceNose On(GameObject body)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            return head != null && head.TryGetComponent(out FaceNose worn) && worn._drawn != null ? worn : null;
        }

        /// <summary>Which nose <paramref name="body"/> has.</summary>
        public static string Of(GameObject body)
        {
            FaceNose worn = On(body);
            return worn != null ? worn._look.Nose : Noses.None;
        }

        /// <summary>Gives <paramref name="body"/> the nose of <paramref name="look"/> where it has it, or none where its species (put on first) cannot have any.</summary>
        public static void Wear(GameObject body, FaceLook look)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            if (head == null)
            {
                return;
            }
            look = look.On(SpeciesBody.Of(body));
            NoseShape shape = NoseShape.For(look);
            if (!head.TryGetComponent(out FaceNose worn))
            {
                if (shape == null)
                {
                    return;
                }
                worn = head.gameObject.AddComponent<FaceNose>();
            }
            worn._look = look;
            if (shape != null)
            {
                worn.PutOn(head, shape);
            }
            else
            {
                worn.TakeOff();
            }
        }

        private void PutOn(MeshRenderer head, NoseShape shape)
        {
            if (_drawn == null)
            {
                MeshRenderer nose = BodySurface.AddToHead(head, NoseName);
                nose.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // (it lies on what casts it)
                _drawn = nose.GetComponent<MeshFilter>();
            }
            _drawn.sharedMesh = shape.Mesh;
            _drawn.transform.localRotation = NoseShape.TurnTo(_look);
            _drawn.GetComponent<MeshRenderer>().sharedMaterial = FaceColours.For(_look, head.sharedMaterial);
        }

        private void TakeOff()
        {
            if (_drawn == null)
            {
                return;
            }
            SpeciesBody.Remove(_drawn.gameObject);
            _drawn = null;
        }
    }
}
