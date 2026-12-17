using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The nose a head wears (Noses; docs/FACE_PARTS.md), on the head's own object: a piece lying on it, over the paint, and on one that stands out of it a piece of skin.</summary>
    [DisallowMultipleComponent]
    public sealed class FaceNose : MonoBehaviour
    {
        public const string NoseName = "FaceNose";   // (the dark piece's)

        // Serialized, so a body copied as it stands (ReDraw's, a figure's) knows what it is wearing.
        [SerializeField, HideInInspector] private MeshFilter _drawn, _skin;
        [SerializeField, HideInInspector] private FaceLook _look;

        private int _covers;

        /// <summary>The look the nose was put on with.</summary>
        public FaceLook Look => _look;

        /// <summary>What of it stands out of the head; null on one that lies on it.</summary>
        public MeshFilter Skin => _skin;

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
            if (shape == null && !head.TryGetComponent(out FaceNose _))
            {
                return;
            }
            FaceNose worn = At(head);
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

        private static FaceNose At(MeshRenderer head) => head.TryGetComponent(out FaceNose worn) ? worn : head.gameObject.AddComponent<FaceNose>();

        /// <summary>
        /// Headwear is on that closes over the face of <paramref name="body"/>: a nose that stands out of it, now or put on meanwhile, would come through and
        /// is not drawn until <see cref="Uncover"/> on what this returns (null with no head). Counted, as the hair's is (CharacterHair.Cover).
        /// </summary>
        public static FaceNose Cover(GameObject body)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            if (head == null)
            {
                return null;
            }
            FaceNose covered = At(head);
            covered._covers++;
            covered.ApplyCovered();
            return covered;
        }

        public void Uncover()
        {
            _covers = Mathf.Max(0, _covers - 1);
            ApplyCovered();
        }

        private void ApplyCovered()
        {
            if (_drawn != null) _drawn.GetComponent<MeshRenderer>().forceRenderingOff = _covers > 0 && _skin != null;
            if (_skin != null) _skin.GetComponent<MeshRenderer>().forceRenderingOff = _covers > 0;
        }

        /// <summary>Its skin in what the head is in now, after the head has been given another material than it had when the nose was put on.</summary>
        public void MatchTheHead()
        {
            if (_skin != null) _skin.GetComponent<MeshRenderer>().sharedMaterial = GetComponent<MeshRenderer>().sharedMaterial;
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

            Mesh skin = shape.SkinOf(_look);
            if (skin == null)
            {
                Lose(ref _skin);
            }
            else
            {
                if (_skin == null) _skin = BodySurface.AddToHead(head, BodySurface.NoseName).GetComponent<MeshFilter>();
                _skin.sharedMesh = skin;
                _skin.transform.localRotation = _drawn.transform.localRotation;
                MatchTheHead();
            }
            ApplyCovered();
        }

        private void TakeOff()
        {
            Lose(ref _drawn);
            Lose(ref _skin);
        }

        private static void Lose(ref MeshFilter piece)
        {
            if (piece != null) SpeciesBody.Remove(piece.gameObject);
            piece = null;
        }
    }
}
