using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A RIDER OF THE MONORAIL AS OTHER PLAYERS SEE THEM (docs/LAYERED_CITY_PLAN.md, "The monorail's trains"; docs/MULTIPLAYER_STATE.md).
    /// A body's place reaches the other machines a moment late and is shown a little in the past (NetworkedBodyMotion), and every
    /// machine stands the trains where its own clock has them NOW: a rider's copy, shown where its owner was a fifth of a second ago,
    /// stood three metres behind its place in a car doing 17 m/s, through the car's end or in the next car.
    ///
    /// So the owner's body says which car it rides (line, train, car) and how far the session's clock is ahead of its own; a copy told
    /// so is put, each frame, where it was IN ITS CAR at the moment it is shown at, in that car as it stands now (View's
    /// MonorailTrains does the putting: the trains are its). Said when it changes and again every <see cref="SayAgainSeconds"/>, so a
    /// player who comes near later is told too.
    /// </summary>
    public sealed class MonorailRiderSync : MonoBehaviour, IReplicatedAbility
    {
        public const string Id = "monorail_rider";

        /// <summary>A rider says which car it rides again this often, seconds.</summary>
        public const float SayAgainSeconds = 2.0f;

        /// <summary>A copy not told again within this long rides no more: its owner has gone, or left the train without the word arriving.</summary>
        public const float ForgetSeconds = 3.0f * SayAgainSeconds;

        /// <summary>No world has more lines, no line more trains, no train more cars than these: what a car's number on the wire is made of.</summary>
        public const int MostLines = 16, MostTrains = 256, MostCars = 8;

        /// <summary>The clock's lead travels as two numbers, so many seconds and the rest: one float holds a day to a hundredth of a second only.</summary>
        private const double ClockPart = 1000.0;

        string IReplicatedAbility.AbilityId => Id;

        public event System.Action<AbilityEvent> Fired;

        /// <summary>Every body on this machine that has been told it rides (other players' copies).</summary>
        public static IReadOnlyList<MonorailRiderSync> Copies => CopyList;

        private static readonly List<MonorailRiderSync> CopyList = new List<MonorailRiderSync>();

        /// <summary>
        /// Where the network has this copy this frame and the moment, on its owner's clock, that is (NetworkedBodyMotion.TryShown); a
        /// test gives its own.
        /// </summary>
        public System.Func<BodyMoment> Shown;

        private NetworkedBodyMotion _motion;
        private int _said;
        private float _sayAgainAt;
        private int _line = -1, _train = -1, _car = -1;
        private double _clockAhead;
        private float _toldAt;

        /// <summary>Where a placed copy was put last, in its car's frame, and in which car: what the car moves it by is not its own motion.</summary>
        public Transform PlacedCar { get; private set; }

        public Vector3 PlacedLocal { get; private set; }

        public Vector3 PlacedAt { get; private set; }

        private void Awake()
        {
            _motion = GetComponent<NetworkedBodyMotion>();
        }

        private void OnDisable()
        {
            Forget();
        }

        // ---- the owner's side ----

        /// <summary>The owner's body rides this car now (said each frame it does, by whatever carries it).</summary>
        public void Ride(int line, int train, int car, double clock)
        {
            int number = Pack(line, train, car);
            if (number == 0 || (number == _said && Time.unscaledTime < _sayAgainAt))
            {
                return;
            }
            _said = number;
            _sayAgainAt = Time.unscaledTime + SayAgainSeconds;
            SplitClock(clock - Time.timeAsDouble, out float whole, out float rest);
            Fired?.Invoke(new AbilityEvent(0, transform.position, Vector3.zero, whole, rest, number));
        }

        /// <summary>The owner's body rides nothing now.</summary>
        public void Leave()
        {
            if (_said == 0)
            {
                return;
            }
            _said = 0;
            Fired?.Invoke(new AbilityEvent(0, transform.position, Vector3.zero));
        }

        // ---- a copy's side ----

        /// <summary>Another player's body rides a car, or has left it. Anything off the wire that names no car is leaving.</summary>
        public void PlayRemote(AbilityEvent evt)
        {
            if (!TryUnpack(evt.N, out int line, out int train, out int car) || float.IsNaN(evt.A) || float.IsNaN(evt.B))
            {
                Forget();
                return;
            }
            _line = line;
            _train = train;
            _car = car;
            _clockAhead = JoinClock(evt.A, evt.B);
            _toldAt = Time.unscaledTime;
            if (!CopyList.Contains(this))
            {
                CopyList.Add(this);
            }
        }

        /// <summary>
        /// The car this copy rides, where the network has the copy this frame and the moment, on the session's clock, that is; false for
        /// a body that rides nothing, has not been told for too long, or has not been put anywhere by the network this frame.
        /// </summary>
        public bool TryCar(out int line, out int train, out int car, out double shownAtClock, out Vector3 shownAt, out Quaternion shownTurned)
        {
            line = _line;
            train = _train;
            car = _car;
            shownAtClock = 0.0;
            shownAt = default;
            shownTurned = Quaternion.identity;
            if (_car < 0)
            {
                return false;
            }
            if (Time.unscaledTime - _toldAt > ForgetSeconds)
            {
                Forget();
                return false;
            }
            BodyMoment shown;
            if (Shown != null)
            {
                shown = Shown();
            }
            else if (_motion == null || !_motion.TryShown(out shown))
            {
                return false;
            }
            shownAtClock = shown.Time + _clockAhead;
            shownAt = shown.Position;
            shownTurned = shown.Rotation;
            return true;
        }

        /// <summary>A copy has been put in its car (by MonorailTrains).</summary>
        public void Placed(Transform car, Vector3 local, Vector3 at)
        {
            PlacedCar = car;
            PlacedLocal = local;
            PlacedAt = at;
        }

        /// <summary>A copy could not be put in its car this frame (the train is not near): the next placing starts afresh.</summary>
        public void Unplaced()
        {
            PlacedCar = null;
        }

        private void Forget()
        {
            _line = _train = _car = -1;
            PlacedCar = null;
            CopyList.Remove(this);
        }

        // ---- the numbers on the wire ----

        /// <summary>A car as one number, 0 for none: what the event's count carries (at most NetworkedAbilitySync.MaxCount).</summary>
        public static int Pack(int line, int train, int car)
        {
            if (line < 0 || line >= MostLines || train < 0 || train >= MostTrains || car < 0 || car >= MostCars)
            {
                return 0;
            }
            return 1 + car + MostCars * (train + MostTrains * line);
        }

        public static bool TryUnpack(int number, out int line, out int train, out int car)
        {
            line = train = car = -1;
            if (number <= 0 || number > MostCars * MostTrains * MostLines)
            {
                return false;
            }
            number--;
            car = number % MostCars;
            train = number / MostCars % MostTrains;
            line = number / (MostCars * MostTrains);
            return true;
        }

        /// <summary>A lead of the session's clock as the two numbers an event carries (each within NetworkedAbilitySync.MaxSpeedOrDuration).</summary>
        public static void SplitClock(double ahead, out float whole, out float rest)
        {
            double parts = System.Math.Floor(ahead / ClockPart);
            parts = System.Math.Max(-ClockPart, System.Math.Min(ClockPart, parts));
            whole = (float)parts;
            rest = (float)System.Math.Max(0.0, System.Math.Min(ClockPart, ahead - parts * ClockPart));
        }

        public static double JoinClock(float whole, float rest) => System.Math.Round(whole) * ClockPart + rest;
    }
}
