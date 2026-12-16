using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The mouth a head wears (Mouths; docs/FACE_PARTS.md), on the head's own object: it puts the head with that mouth on the renderer in
    /// place of the plain one and opens and closes it (<see cref="MouthMotion"/>). What moves it is known on every machine already, the body's
    /// blows and its player's voice, so another player's copy moves its mouth as they do and nothing more is sent than which mouth it is.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FaceMouth : MonoBehaviour
    {
        // Serialized, so a body copied as it stands (ReDraw's, a figure's) knows what it is wearing.
        [SerializeField, HideInInspector] private string _mouth = Mouths.None;
        [SerializeField, HideInInspector] private int _up, _size;
        [SerializeField, HideInInspector] private Mesh _plain;

        private MeshFilter _filter;
        private MouthShape _shape, _making;
        private MouthMotion _motion;
        private PlayerVitals _vitals;
        private PlayerAnimationDriver _driver;
        private PlayerVoiceCapture _own;
        private VoicePlayback _heard;

        /// <summary>How far open it is drawn, 0 shut to 1 open.</summary>
        public float Open => _motion != null ? _motion.Open : 0.0f;

        /// <summary>A drink is being poured into it (Drinker): it stays wide open until this is put back.</summary>
        public bool Drinks
        {
            set
            {
                if (_motion != null) _motion.Drinks = value;
            }
        }

        /// <summary>Something is being eaten (Eater): how far open the jaw is to be for it this moment; null puts the mouth back to itself.</summary>
        public float? Chews
        {
            set
            {
                if (_motion != null) _motion.Chews = value;
            }
        }

        /// <summary>Where a drink goes in on a head with no premade mouth, degrees up from its middle: where a painted one is put, and under a cyclops's iris.</summary>
        private const float PaintedMouthDegrees = -22.0f, UnderTheIrisDegrees = -Iris.HalfAngle - 13.0f;

        /// <summary>Where a drink goes in on <paramref name="body"/>'s head, in the head's own frame.</summary>
        public static Vector3 OpeningOn(GameObject body)
        {
            FaceMouth worn = On(body);
            if (worn != null && worn._shape != null)
            {
                return worn._shape.Opening;
            }
            float up = (SpeciesBody.Of(body) == Species.Cyclops ? UnderTheIrisDegrees : PaintedMouthDegrees) * Mathf.Deg2Rad;
            return new Vector3(0.0f, Mathf.Sin(up), Mathf.Cos(up)) * FusedBodyShape.HeadRadius;
        }

        /// <summary>The mouth of <paramref name="body"/>; null on one that has only ever had none.</summary>
        public static FaceMouth On(GameObject body)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            return head != null ? head.GetComponent<FaceMouth>() : null;
        }

        /// <summary>Which mouth <paramref name="body"/> has.</summary>
        public static string Of(GameObject body)
        {
            FaceMouth worn = On(body);
            return worn != null ? worn._mouth : Mouths.None;
        }

        /// <summary>The whole head under whatever mouth it has: what the creator's brush and its click target go by, for a mouth at rest is the same round head.</summary>
        public static Mesh PlainHead(Renderer head)
        {
            if (head == null)
            {
                return null;
            }
            if (head.TryGetComponent(out FaceMouth worn) && worn._plain != null)
            {
                return worn._plain;
            }
            return head.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
        }

        /// <summary>Gives <paramref name="body"/> the mouth of <paramref name="look"/>, or none where its species (put on first) cannot have it.</summary>
        /// <param name="own">On the creator's body, the shape it is being fitted in (MouthShape.Own); null for what every body with this mouth shares.</param>
        public static void Wear(GameObject body, FaceLook look, MouthShape own = null)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            if (head == null)
            {
                return;
            }
            look = look.On(SpeciesBody.Of(body));
            if (!head.TryGetComponent(out FaceMouth worn))
            {
                if (look.Mouth == Mouths.None)
                {
                    return;
                }
                worn = head.gameObject.AddComponent<FaceMouth>();
                worn._plain = head.GetComponent<MeshFilter>().sharedMesh;
            }
            worn.Become(look, head, own);
        }

        private void Become(FaceLook look, MeshRenderer head, MouthShape own)
        {
            MouthShape shape = own ?? MouthShape.Load(look.Mouth, look.MouthUp, look.MouthSize);
            (_up, _size, _making) = (look.MouthUp, look.MouthSize, own);
            _mouth = shape != null ? look.Mouth : Mouths.None;
            Material skin = head.sharedMaterial;
            head.sharedMaterials = shape != null ? new[] { skin, FaceColours.For(look, skin) } : new[] { skin };
            _shape = null;
            Ready();
            if (shape == null)
            {
                _filter.sharedMesh = _plain;
            }
        }

        /// <summary>What it needs at hand, found again on a body that is a copy of another.</summary>
        private void Ready()
        {
            if (_filter == null)
            {
                _filter = GetComponent<MeshFilter>();
            }
            if (_shape == null)
            {
                _shape = _making ?? MouthShape.Load(_mouth, _up, _size);
                _motion = _shape != null ? new MouthMotion(_shape.RestsOpen) : null;
                Draw();
            }
        }

        private void Draw()
        {
            if (_shape == null)
            {
                return;
            }
            Mesh now = _shape.At(_motion.Open);
            if (_filter.sharedMesh != now)
            {
                _filter.sharedMesh = now;
            }
        }

        private void OnEnable()
        {
            Ready();
            _vitals = GetComponentInParent<PlayerVitals>(true);
            _driver = GetComponentInParent<PlayerAnimationDriver>(true);
            _own = GetComponentInParent<PlayerVoiceCapture>(true);
            _heard = GetComponentInParent<VoicePlayback>(true);
            if (_driver != null) _driver.Fought += OnFought;
            if (_own != null) _own.FrameCaptured += OnVoice;
            if (_heard != null) _heard.FrameHeard += OnVoice;
        }

        private void OnDisable()
        {
            if (_driver != null) _driver.Fought -= OnFought;
            if (_own != null) _own.FrameCaptured -= OnVoice;
            if (_heard != null) _heard.FrameHeard -= OnVoice;
        }

        private void OnFought(bool struck) => Do(struck ? MouthMotion.Struck : MouthMotion.Strike);

        private void OnVoice(float[] samples) => _motion?.Hear(MouthMotion.LoudnessOf(samples));

        public void Do(MouthMotion.Act act) => _motion?.Do(act);

        private void LateUpdate()
        {
            if (_shape == null)
            {
                return;
            }
            _motion.Tick(Time.deltaTime, _vitals != null && _vitals.IsDead);
            Draw();
        }
    }
}
