using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Swings a lizard person's tail (TailSwing) on its bones, after everything else has posed the body, and keeps it off the floor: standing,
    /// crouched, sat down or lying where it fell. Nothing of it is sent: every machine swings the tails it draws by how it sees the bodies move.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class TailSway : MonoBehaviour, ICrowdDetailed
    {
        /// <summary>Further than this in one frame and the body was put somewhere, not moved: metres, and metres a second.</summary>
        private const float TeleportMetres = 2.0f;
        private const float TeleportSpeed = 150.0f;

        private const float MovementSmoothing = 0.08f;

        /// <summary>How often the floor under it is looked for, seconds, and from how far above its root to how far below, metres.</summary>
        private const float FloorEvery = 0.2f;
        private const float FloorFromAbove = 0.3f;
        private const float FloorReach = 4.0f;

        /// <summary>How high the tail's middle is kept off the floor at its root and at its tip, metres (about how thick it is there).</summary>
        private const float ClearanceAtRoot = 0.16f;
        private const float ClearanceAtTip = 0.04f;

        // Serialized, so a body copied as it stands keeps its tail's bones.
        [SerializeField, HideInInspector] private Transform _anchor;
        [SerializeField, HideInInspector] private Transform[] _chain = new Transform[0];
        [SerializeField, HideInInspector] private Vector3 _tip;
        [SerializeField, HideInInspector] private Vector3 _right = Vector3.right;
        [SerializeField, HideInInspector] private Vector3 _up = Vector3.up;

        private readonly TailSwing _swing = new TailSwing();
        private Renderer _look;
        private Transform _body;
        private bool _unseen;
        private bool _known;
        private Vector3 _anchorWas;
        private float _headingWas;
        private Vector3 _velocity;
        private float _floor = float.NegativeInfinity;
        private float _floorLookedFor;
        private static RaycastHit[] s_under = new RaycastHit[16];

        /// <summary>The first of its bones, under the hips.</summary>
        public Transform Root => _chain.Length > 0 ? _chain[0] : null;

        /// <summary>
        /// Hangs the tail: <paramref name="anchor"/> is the bone it grows from, <paramref name="chain"/> its own bones root to tip,
        /// <paramref name="tip"/> its end in the last one's space, and <paramref name="anchorBind"/> the anchor's bind pose (the bones all lie
        /// turned as the anchor does at rest, so the body's right and up are the same ways in each).
        /// </summary>
        public void Hang(Transform anchor, Transform[] chain, Vector3 tip, Matrix4x4 anchorBind)
        {
            _anchor = anchor;
            _chain = chain;
            _tip = tip;
            _right = anchorBind.MultiplyVector(Vector3.right).normalized;
            _up = anchorBind.MultiplyVector(Vector3.up).normalized;
        }

        private void OnEnable()
        {
            _look = GetComponent<Renderer>();
            _known = false;
        }

        public void ShowAt(CrowdTier tier)
        {
            _unseen = tier == CrowdTier.Unseen;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_anchor == null || dt <= 0.0f || _unseen)
            {
                return;
            }
            if (_body == null)
            {
                Animator animator = GetComponentInParent<Animator>();
                _body = animator != null ? animator.transform : transform.parent;
            }
            Vector3 at = _anchor.position;
            float heading = _body.eulerAngles.y;
            Vector3 moved = at - _anchorWas;
            if (!_known || moved.magnitude > Mathf.Max(TeleportMetres, TeleportSpeed * dt))
            {
                _swing.Reset();
                _velocity = Vector3.zero;
                _known = true;
                _floorLookedFor = FloorEvery;
            }
            else
            {
                _velocity = Vector3.Lerp(_velocity, _body.InverseTransformDirection(moved / dt), 1.0f - Mathf.Exp(-dt / MovementSmoothing));
                _swing.Update(_velocity, Mathf.DeltaAngle(_headingWas, heading) / dt, dt);
            }
            _anchorWas = at;
            _headingWas = heading;
            if (_look != null && !_look.isVisible)
            {
                return;   // worked out, so it comes on the screen mid-swing, but not posed
            }
            LookForTheFloor(dt);
            Pose();
        }

        private void Pose()
        {
            for (int k = 0; k < _chain.Length; k++)
            {
                Transform bone = _chain[k];
                (float side, float up) = _swing.Bend(k, _chain.Length);
                bone.localRotation = Quaternion.AngleAxis(side, _up) * Quaternion.AngleAxis(up, _right);

                Vector3 from = bone.position;
                Vector3 along = bone.TransformPoint(k + 1 < _chain.Length ? _chain[k + 1].localPosition : _tip) - from;
                float clearance = Mathf.Lerp(ClearanceAtRoot, ClearanceAtTip, (k + 1) / (float)_chain.Length);
                Vector3 kept = TailSwing.KeptAbove(from, along, _floor + clearance);
                if (kept != along)
                {
                    bone.rotation = Quaternion.FromToRotation(along, kept) * bone.rotation;
                }
            }
        }

        /// <summary>The floor under the middle of the tail, a few times a second: nothing of the body's own, and nothing that moves by physics.</summary>
        private void LookForTheFloor(float dt)
        {
            _floorLookedFor += dt;
            if (_floorLookedFor < FloorEvery)
            {
                return;
            }
            _floorLookedFor = 0.0f;
            _floor = float.NegativeInfinity;
            Vector3 over = _chain[_chain.Length / 2].position;
            over.y = _anchor.position.y + FloorFromAbove;
            int count = Casts.Ray(over, Vector3.down, ref s_under, FloorReach);
            for (int i = 0; i < count; i++)
            {
                Collider under = s_under[i].collider;
                if (under.attachedRigidbody == null && !(under is CharacterController) && s_under[i].point.y > _floor)
                {
                    _floor = s_under[i].point.y;
                }
            }
        }
    }
}
