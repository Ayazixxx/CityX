using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A cyclops's head (docs/SPECIES.md): our own round head with an iris on its front, on the head's own object, turned about its middle to
    /// wherever the body's player looks (owner, 2026-12-15: "i want the eyeball to be able to rotate freely and turn and face or look in the
    /// direction of wherever the player is looking"), whichever way the body faces, and down as far as the veins that hold it. They lie on
    /// the ball, whose middle no pose puts quite where the model has it, and so go wherever it goes, but stay as they are while it turns. The paint on
    /// the ball turns with it; what is worn on the head hangs on the bone and does not. Dead, or with nobody looking out of it (the creator, the
    /// belt), it stays as it is, and is put to look straight out at whoever looks at it (<see cref="LookOutAt"/>).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10002)]   // after everything that poses the head it hangs on, a copy's mirrored ragdoll last
    public sealed class EyeBall : MonoBehaviour
    {
        public const string IrisName = "Iris";

        private const string NeckName = "neck", HoldName = "VeinHold";

        // Serialized, so a body copied as it stands (ReDraw's, a figure's) knows its own iris.
        [SerializeField, HideInInspector] private GameObject _iris;

        /// <summary>The neck, and the way from the middle of the ball to its underside, where the veins are, as that bone has it.</summary>
        [SerializeField, HideInInspector] private Transform _neck;

        [SerializeField, HideInInspector] private Vector3 _under;

        /// <summary>What the veins hang on: a neck that goes where the ball goes; and the middle of the ball as the neck has it in the model.</summary>
        [SerializeField, HideInInspector] private Transform _hold;

        [SerializeField, HideInInspector] private Vector3 _middle;

        private PlayerGaze _gaze;
        private PlayerVitals _vitals;
        private Quaternion _shown;

        /// <summary>The eyeball of <paramref name="body"/>; null on one whose head is not one.</summary>
        public static EyeBall On(GameObject body)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            return head != null && head.TryGetComponent(out EyeBall ball) && ball._iris != null ? ball : null;
        }

        /// <summary>Makes <paramref name="body"/>'s head an eyeball held by <paramref name="veins"/>, or the head it was again.</summary>
        public static void Wear(Transform body, bool eye, SkinnedMeshRenderer veins)
        {
            MeshRenderer head = BodySurface.Head(body);
            if (head == null)
            {
                return;
            }
            if (!head.TryGetComponent(out EyeBall ball))
            {
                if (!eye)
                {
                    return;
                }
                ball = head.gameObject.AddComponent<EyeBall>();
            }
            if (eye && ball._iris == null)
            {
                ball._iris = Iris.On(head);
            }
            else if (!eye && ball._iris != null)
            {
                SpeciesBody.Remove(ball._iris);
                ball._iris = null;
                if (ball._hold != null) SpeciesBody.Remove(ball._hold.gameObject);
                ball._hold = null;
                ball.LookAhead();
            }
            if (eye)
            {
                ball.HangOn(veins);
            }
            ball.enabled = eye;
        }

        /// <summary>Gives <paramref name="body"/>, if its head is an eyeball, an iris in the colour of <paramref name="look"/>'s.</summary>
        /// <param name="own">What to draw it in on the creator's body (EyesInMaking); null for what every iris of that colour shares.</param>
        public static void Colour(GameObject body, FaceLook look, Material own = null)
        {
            EyeBall ball = On(body);
            if (ball != null)
            {
                Material skin = ball.GetComponent<MeshRenderer>().sharedMaterial;
                ball._iris.GetComponent<MeshRenderer>().sharedMaterial = own != null ? own : Iris.For(look.On(Species.Cyclops).Iris, skin);
            }
        }

        private void HangOn(SkinnedMeshRenderer veins)
        {
            _neck = transform.parent;
            _under = Vector3.down;
            Transform[] bones = veins != null ? veins.bones : System.Array.Empty<Transform>();
            int neck = System.Array.FindIndex(bones, b => b.name == NeckName);
            if (neck < 0)
            {
                return;   // no veins
            }
            Matrix4x4 bind = veins.sharedMesh.bindposes[neck];
            _neck = bones[neck];
            _under = bind.MultiplyVector(Vector3.down).normalized;
            _middle = bind.MultiplyPoint3x4(BodyRig.ShapePositionOf(HumanBodyBones.Head) + HeadMesh.CentreOnBone);
            _hold = new GameObject(HoldName).transform;
            _hold.SetParent(transform.parent, false);   // (under the head, so that they go with it when it is cut off)
            bones[neck] = _hold;
            veins.bones = bones;
            HoldTheVeins();
        }

        private void HoldTheVeins()
        {
            if (_hold != null)
            {
                _hold.SetPositionAndRotation(transform.position - _neck.rotation * _middle, _neck.rotation);
            }
        }

        private void OnEnable()
        {
            _gaze = GetComponentInParent<PlayerGaze>(true);
            _vitals = GetComponentInParent<PlayerVitals>(true);
            if (_gaze != null) _gaze.Watch(this);
            LookAhead();
        }

        private void OnDisable()
        {
            if (_gaze != null) _gaze.Unwatch(this);
        }

        private void LookAhead()
        {
            transform.localRotation = Quaternion.identity;
            _shown = transform.rotation;
        }

        /// <summary>
        /// Looks straight out along <paramref name="ahead"/>, the way the body faces, at the height of <paramref name="viewer"/>: seen from below, an
        /// eye that looked out level had its pupil over the middle of the ball (owner, 2026-12-16: "centered looking straight forward, as it is now
        /// it feels like it is looking up a bit"). A player looking out of it has it back the same frame.
        /// </summary>
        public void LookOutAt(Vector3 viewer, Vector3 ahead)
        {
            Vector3 toward = viewer - transform.position;
            ahead = Vector3.ProjectOnPlane(ahead, Vector3.up).normalized;
            float away = Mathf.Max(1.0f, Vector3.Dot(toward, ahead));
            transform.rotation = Quaternion.LookRotation(ahead * away + Vector3.up * toward.y, Vector3.up);
        }

        private void LateUpdate()
        {
            HoldTheVeins();
            Vector3 under = _neck.TransformDirection(_under);
            if (_gaze == null || !_gaze.IsKnown || (_vitals != null && _vitals.IsDead))
            {
                _shown = EyeTurn.KeptClear(transform.rotation, under);   // a dead neck bends as it falls
                if (_shown != transform.rotation)
                {
                    transform.rotation = _shown;
                }
                return;
            }
            transform.rotation = _shown = EyeTurn.Step(_shown, _gaze.Direction, transform.parent.up, under, Time.deltaTime);
        }
    }
}
