using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// SITTING DOWN ON A SEAT (owner, 2026-12-10: "make it so you can press E to sit on chairs/couches/seats"). On the player body: a seat
    /// (SeatTarget in the street, HomeThing indoors) hands it the point of its top and the way it faces, the body goes there and sits
    /// (PlayerLocomotion.Seated.cs poses it), and E again, a step or a jump stands it up where it stood before. Told to other players, whose
    /// copies of the body sit on the same seat, and told again every few seconds for whoever comes near; a seat somebody sits on is taken.
    /// </summary>
    public sealed class PlayerSitting : MonoBehaviour, IReplicatedAbility
    {
        public const string Id = "sit";

        /// <summary>The events (<see cref="AbilityEvent.Kind"/>): Sat carries the seat, the way faced and the floor's height (A).</summary>
        public const int Sat = 0;

        public const int Stood = 1;

        /// <summary>How often a seated body says so again, seconds.</summary>
        public const float RepeatSeconds = 2.0f;

        /// <summary>A seat within this of one a body sits on is that seat, metres.</summary>
        public const float TakenWithinMetres = 0.45f;

        /// <summary>
        /// The body sits this far back from the seat's front edge, at its own size, metres: its thigh's length less the leg's thickness,
        /// so the shins hang just clear of the seat's front (owner, 2026-12-10, of a body sat in the middle of a block: "he is clipping
        /// into it quite a bit").
        /// </summary>
        public const float BackFromEdge = 0.15f;

        /// <summary>The seat's top is taken to be between these heights over the floor the body stood on, metres (a body on a step is not posed with its feet in it).</summary>
        public const float LowestSeat = 0.3f, HighestSeat = 1.1f, UsualSeat = 0.6f;

        private static readonly List<PlayerSitting> Sitters = new List<PlayerSitting>();

        string IReplicatedAbility.AbilityId => Id;

        public event System.Action<AbilityEvent> Fired;

        public bool IsSeated { get; private set; }

        /// <summary>The point of the seat's top the body rests on, and the way it faces there.</summary>
        public Vector3 Seat { get; private set; }

        public Vector3 Facing { get; private set; }

        /// <summary>The frame this body last sat down or stood up on: the press of E that did one does not do the other.</summary>
        public int ChangedFrame { get; private set; } = -1;

        private PlayerInputReader _reader;
        private PlayerLocomotion _locomotion;
        private CharacterController _controller;
        private PlayerVitals _vitals;
        private Ragdoll _ragdoll;

        /// <summary>This machine's player sat it down (a copy of another player's body is seated by their word).</summary>
        private bool _mine;
        private Vector3 _stoodAt;
        private bool _movedSince;
        private float _sinceTold;

        private void Awake()
        {
            _reader = GetComponent<PlayerInputReader>();
            _locomotion = GetComponent<PlayerLocomotion>();
            _controller = GetComponent<CharacterController>();
            _vitals = GetComponent<PlayerVitals>();
            _ragdoll = GetComponent<Ragdoll>();
        }

        private void OnDisable()
        {
            Leave();
        }

        /// <summary>Where a body of <paramref name="size"/> rests on a seat whose front edge's middle is at <paramref name="front"/>, facing <paramref name="facing"/>.</summary>
        public static Vector3 RestOn(Vector3 front, Vector3 facing, float size = 1.0f) => front - facing * (BackFromEdge * size);

        /// <summary>Whether somebody (this machine's player or a copy of another) sits at <paramref name="seat"/> (where a body rests: <see cref="RestOn"/>).</summary>
        public static bool IsTaken(Vector3 seat)
        {
            foreach (PlayerSitting sitter in Sitters)
            {
                if ((sitter.Seat - seat).sqrMagnitude < TakenWithinMetres * TakenWithinMetres)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether E on a seat would sit <paramref name="player"/> down now: it has this, is on its feet, and did not just get up with this press.</summary>
        public static bool CanSit(GameObject player)
        {
            return player != null && player.TryGetComponent(out PlayerSitting sitting) && !sitting.IsSeated && sitting.ChangedFrame != Time.frameCount;
        }

        /// <summary>
        /// Sits this machine's player on a seat: <paramref name="front"/> is the middle of its front edge, on its top, and
        /// <paramref name="facing"/> the way a sitter faces. False when it cannot (seated already, the seat taken).
        /// </summary>
        public bool Sit(Vector3 front, Vector3 facing)
        {
            facing.y = 0.0f;
            facing = facing.sqrMagnitude < 1e-4f ? transform.forward : facing.normalized;
            Vector3 seat = RestOn(front, facing, transform.lossyScale.y);
            if (IsSeated || ChangedFrame == Time.frameCount || _controller == null || IsTaken(seat))
            {
                return false;
            }
            _stoodAt = transform.position;
            float height = seat.y - _stoodAt.y;
            float floor = height >= LowestSeat && height <= HighestSeat ? _stoodAt.y : seat.y - UsualSeat;
            _mine = true;
            _movedSince = false;
            _controller.enabled = false;
            transform.SetPositionAndRotation(new Vector3(seat.x, floor, seat.z), Quaternion.LookRotation(facing, Vector3.up));
            Take(seat, facing, floor);
            if (_reader != null)
            {
                _reader.BeginSeat();
            }
            Fired?.Invoke(new AbilityEvent(Sat, seat, facing, floor));
            return true;
        }

        /// <summary>Stands this machine's player up, back where it stood before it sat.</summary>
        public void Stand()
        {
            if (!IsSeated || !_mine)
            {
                return;
            }
            Leave();
            transform.position = _stoodAt;
            _controller.enabled = true;
            if (_reader != null)
            {
                _reader.EndSeat();
            }
            Fired?.Invoke(new AbilityEvent(Stood, transform.position, transform.forward));
        }

        private void Update()
        {
            if (!IsSeated)
            {
                return;
            }
            if (!_mine)
            {
                // A copy whose owner went out of hearing while seated: it gets up when the word stops coming.
                _sinceTold += Time.deltaTime;
                if (_sinceTold > RepeatSeconds * 3.0f)
                {
                    Leave();
                }
                return;
            }
            // Knocked off it: whatever threw the body has it now, and puts it on its feet where it lands.
            if ((_vitals != null && _vitals.IsDead) || (_ragdoll != null && _ragdoll.IsLimp))
            {
                Leave();
                if (_reader != null)
                {
                    _reader.EndSeat();
                }
                Fired?.Invoke(new AbilityEvent(Stood, transform.position, transform.forward));
                return;
            }
            _sinceTold += Time.deltaTime;
            if (_sinceTold >= RepeatSeconds)
            {
                _sinceTold = 0.0f;
                Fired?.Invoke(new AbilityEvent(Sat, Seat, Facing, transform.position.y));
            }
            if (_reader != null && !_reader.TakesKeys)
            {
                return;   // a menu has the keys
            }
            GameControls controls = GameControls.Now;
            // A step stands it up, once the keys that walked it here have been let go.
            bool moving = controls.Move.sqrMagnitude > 0.25f;
            _movedSince |= !moving;
            if ((InteractKey.Tapped && ChangedFrame != Time.frameCount) || controls.Jump.Pressed || (moving && _movedSince))
            {
                Stand();
            }
        }

        /// <summary>Another player's sitting down and standing up, on this copy of their body.</summary>
        public void PlayRemote(AbilityEvent evt)
        {
            if (evt.Kind == Sat)
            {
                Vector3 facing = evt.Direction;
                facing.y = 0.0f;
                _mine = false;
                Take(evt.Origin, facing.sqrMagnitude < 1e-4f ? transform.forward : facing.normalized, evt.A);
            }
            else
            {
                Leave();
            }
        }

        private void Take(Vector3 seat, Vector3 facing, float floor)
        {
            if (!IsSeated)
            {
                Sitters.Add(this);
                ChangedFrame = Time.frameCount;
            }
            IsSeated = true;
            Seat = seat;
            Facing = facing;
            _sinceTold = 0.0f;
            if (_locomotion != null)
            {
                _locomotion.Sit(seat, floor);
            }
        }

        private void Leave()
        {
            if (!IsSeated)
            {
                return;
            }
            IsSeated = false;
            ChangedFrame = Time.frameCount;
            Sitters.Remove(this);
            if (_locomotion != null)
            {
                _locomotion.StandUp();
            }
        }
    }
}
