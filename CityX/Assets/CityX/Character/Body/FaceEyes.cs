using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The eyes a head wears (Eyes; docs/FACE_PARTS.md), on the head's own object: two pieces lying on it, which blink together
    /// (<see cref="EyeMotion"/>). They are drawn over the paint, and the head under them stays as it is.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FaceEyes : MonoBehaviour
    {
        public const string EyesName = "FaceEyes";   // (each of the two)

        // Serialized, so a body copied as it stands (ReDraw's, a figure's) knows what it is wearing.
        [SerializeField, HideInInspector] private MeshFilter[] _drawn = new MeshFilter[0];
        [SerializeField, HideInInspector] private FaceLook _look;

        /// <summary>The two eyes' shapes, the left one first, and which step of them is drawn; none on a body that has just been copied.</summary>
        private EyeShape[] _shapes;
        private int _step = -1;

        /// <summary>The right eye lies this much further out, so that two put over each other do not flicker.</summary>
        private const float RightOneOver = 1.002f;

        private EyeMotion _motion;
        private PlayerVitals _vitals;

        /// <summary>How far shut they are drawn, 0 open to 1 shut.</summary>
        public float Shut => _motion != null ? _motion.Shut : 0.0f;

        /// <summary>The look the eyes were put on with.</summary>
        public FaceLook Look => _look;

        /// <summary>The eyes of <paramref name="body"/>; null on one that has none.</summary>
        public static FaceEyes On(GameObject body)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            return head != null && head.TryGetComponent(out FaceEyes worn) && worn._drawn.Length > 0 ? worn : null;
        }

        /// <summary>Which eyes <paramref name="body"/> has.</summary>
        public static string Of(GameObject body)
        {
            FaceEyes worn = On(body);
            return worn != null ? worn._look.Eyes : Eyes.None;
        }

        /// <summary>Gives <paramref name="body"/> the eyes of <paramref name="look"/> where it has them, or none where its species (put on first) cannot have any.</summary>
        /// <param name="own">What to draw them in on the creator's body (EyesInMaking); null for what every body with these eyes shares.</param>
        public static void Wear(GameObject body, FaceLook look, Material own = null)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            if (head == null)
            {
                return;
            }
            look = look.On(SpeciesBody.Of(body));
            bool any = look.Eyes != Eyes.None;
            if (!head.TryGetComponent(out FaceEyes worn))
            {
                if (!any)
                {
                    return;
                }
                worn = head.gameObject.AddComponent<FaceEyes>();
            }
            worn._look = look;
            if (any)
            {
                worn.PutOn(head, own);
            }
            else
            {
                worn.TakeOff();
            }
        }

        private void PutOn(MeshRenderer head, Material own)
        {
            if (_drawn.Length == 0)
            {
                _drawn = new[] { AddAnEye(head), AddAnEye(head) };
            }
            Material skin = head.sharedMaterial;
            Material material = own != null ? own : _look.HasPupilPicture ? EyePicture.For(_look, skin) : FaceColours.For(_look, skin);
            for (int i = 0; i < _drawn.Length; i++)
            {
                int side = i == 0 ? -1 : 1;
                _drawn[i].transform.localRotation = Eyes.TurnTo(_look.EyesApart, _look.EyesUp, side) * Quaternion.AngleAxis(side * _look.EyesTurn, Vector3.forward);
                _drawn[i].transform.localScale = Vector3.one * (i == 0 ? 1.0f : RightOneOver);
                _drawn[i].GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            _shapes = null;
            Draw();
        }

        private static MeshFilter AddAnEye(MeshRenderer head)
        {
            MeshRenderer eye = BodySurface.AddToHead(head, EyesName);
            eye.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // (it lies on what casts it)
            return eye.GetComponent<MeshFilter>();
        }

        private void TakeOff()
        {
            foreach (MeshFilter eye in _drawn)
            {
                SpeciesBody.Remove(eye.gameObject);
            }
            _drawn = new MeshFilter[0];
        }

        private void OnEnable()
        {
            _vitals = GetComponentInParent<PlayerVitals>(true);
            _motion ??= new EyeMotion(GetInstanceID());
        }

        /// <summary>Blinks now.</summary>
        public void Blink() => _motion?.Blink();

        private void Draw()
        {
            int step = EyeShape.StepOf(Shut);
            if (_shapes != null && step == _step)
            {
                return;
            }
            _shapes ??= new[] { EyeShape.For(_look, -1), EyeShape.For(_look, 1) };
            _step = step;
            for (int i = 0; i < _drawn.Length; i++)
            {
                _drawn[i].sharedMesh = _shapes[i].At(Shut);
            }
        }

        private void LateUpdate()
        {
            if (_drawn.Length == 0)
            {
                return;
            }
            _motion.Tick(Time.deltaTime, _vitals != null && _vitals.IsDead);
            Draw();
        }
    }
}
