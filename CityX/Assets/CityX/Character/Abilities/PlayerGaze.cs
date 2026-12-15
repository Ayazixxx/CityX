using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHERE A PLAYER LOOKS, for an eye that shows it (EyeBall; docs/SPECIES.md): from the eye to what the crosshair is on. Read from the camera
    /// on the machine that plays the body, and told to every other player's copy of it ten times a second while it moves (docs/MULTIPLAYER_STATE.md).
    /// A body with nothing that looks costs nothing and sends nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerGaze : MonoBehaviour, IReplicatedAbility
    {
        public const string Id = "gaze";

        /// <summary>The one event: looked along the event's direction.</summary>
        public const int Looked = 0;

        /// <summary>How often it is sent, seconds; how far it must have turned since the last, degrees; and how long until it is sent again all the
        /// same, for a player who has only just come near.</summary>
        public const float EverySeconds = 0.1f;

        public const float TurnedDegrees = 2.0f;
        public const float AgainSeconds = 2.0f;

        /// <summary>What is nearer than this is looked at as if it were this far, metres: the crosshair's line runs beside the head, not out of it,
        /// and a wall at arm's length would have the eye look sideways at it.</summary>
        public const float NearestMetres = 4.0f;

        /// <summary>How steeply up or down the camera looks, as a sine, when the eye starts to look the same way instead of at the same point, and when
        /// it does so wholly: beside the body, the point under a steep look is off to one side of it.</summary>
        private const float Steep = 0.5f, Steepest = 0.9f;

        string IReplicatedAbility.AbilityId => Id;

        public event System.Action<AbilityEvent> Fired;

        private readonly List<EyeBall> _watching = new List<EyeBall>();
        private PlayerInputReader _reader;
        private Vector3 _sent;
        private float _sinceSent;

        /// <summary>Which way the player looks, in the world; nothing until it is known (<see cref="IsKnown"/>).</summary>
        public Vector3 Direction { get; private set; }

        public bool IsKnown => Direction != Vector3.zero;

        private void Awake()
        {
            _reader = GetComponent<PlayerInputReader>();
        }

        public void Watch(EyeBall eye)
        {
            if (!_watching.Contains(eye)) _watching.Add(eye);
        }

        public void Unwatch(EyeBall eye) => _watching.Remove(eye);

        private void Update()
        {
            if (_watching.Count == 0 || _reader == null || !_reader.isActiveAndEnabled || _reader.OrbitCamera == null)
            {
                return;   // nothing to show it, or another player's body: PlayRemote says where they look
            }
            Transform camera = _reader.OrbitCamera.transform;
            Vector3 eye = _watching[0].transform.position;
            Look(Toward(eye, camera.position, camera.forward, PlayerInputReader.CrosshairPoint(eye, camera.position, camera.forward, transform)), Time.deltaTime);
        }

        /// <summary>From <paramref name="eye"/> to <paramref name="point"/>, which the camera at <paramref name="camera"/> sees along <paramref name="look"/>.</summary>
        public static Vector3 Toward(Vector3 eye, Vector3 camera, Vector3 look, Vector3 point)
        {
            float nearest = Vector3.Dot(eye - camera, look) + NearestMetres;
            Vector3 toward = (camera + look * Mathf.Max(nearest, Vector3.Dot(point - camera, look)) - eye).normalized;
            return Vector3.Slerp(toward, look, Mathf.InverseLerp(Steep, Steepest, Mathf.Abs(look.y))).normalized;
        }

        /// <summary>The player's own side: looking along <paramref name="direction"/> now, told when it is due; public so a test can step it.</summary>
        public void Look(Vector3 direction, float deltaTime)
        {
            Direction = direction;
            _sinceSent += deltaTime;
            bool turned = _sent == Vector3.zero || Vector3.Angle(direction, _sent) > TurnedDegrees;   // (nothing sent yet: the first look is)
            if (_sinceSent >= AgainSeconds || (_sinceSent >= EverySeconds && turned))
            {
                _sinceSent = 0.0f;
                _sent = direction;
                Fired?.Invoke(new AbilityEvent(Looked, transform.position, direction));
            }
        }

        public void PlayRemote(AbilityEvent evt)
        {
            if (evt.Kind == Looked && evt.Direction.sqrMagnitude > 1e-6f)
            {
                Direction = evt.Direction.normalized;
            }
        }
    }
}
