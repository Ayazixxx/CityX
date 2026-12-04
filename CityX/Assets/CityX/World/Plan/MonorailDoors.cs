using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>Carries a car's doors released from inside to the other machines in a session (Character.MonorailDoorsNetwork).</summary>
    public interface IMonorailDoorRelay
    {
        void Send(int line, int train, int car, int side, double clock);
    }

    /// <summary>
    /// A CAR'S DOORS OPENED FROM INSIDE (owner, 2026-12-04: "make it so i can press E to open the doors on the monorail cars from the
    /// inside while its moving"): which side of which car of which train was released, and when on the shared clock (SignalClock). The
    /// doors on that side slide open, stand open a few seconds and shut again by themselves, wherever the train is; every machine of a
    /// session works out the same from the same release, so only the release is sent. Kept in memory, and forgotten once shut.
    /// </summary>
    public sealed class MonorailDoors
    {
        /// <summary>How long released doors stand fully open before they shut by themselves, seconds.</summary>
        public const double StayOpen = 6.0;

        /// <summary>A release heard this far from the clock (a late message, a clock that jumped) is not believed, seconds.</summary>
        public const double MostLate = 5.0;

        public static readonly MonorailDoors Shared = new MonorailDoors();

        /// <summary>Sends this machine's own releases on (null alone).</summary>
        public IMonorailDoorRelay Relay;

        private readonly Dictionary<(int Line, int Train, int Car, int Side), double> _released = new Dictionary<(int, int, int, int), double>();
        private readonly List<(int, int, int, int)> _old = new List<(int, int, int, int)>();

        /// <summary>How many releases are kept (for tests).</summary>
        public int Count => _released.Count;

        public void Clear() => _released.Clear();

        /// <summary>Whether a release names a car side that can be: a car of a train, side -1 (the car's left) or +1 (its right).</summary>
        public static bool Acceptable(int car, int side) => car >= 0 && car < MonorailTimetable.Cars && (side == -1 || side == 1);

        /// <summary>
        /// This machine's player releases a car's doors on one side: they open (again, if they were shutting; kept open, if open), and
        /// the others in the session are told. False where there is nothing to release.
        /// </summary>
        public bool Release(int line, int train, int car, int side, double clock)
        {
            if (!Do(line, train, car, side, clock, clock))
            {
                return false;
            }
            Relay?.Send(line, train, car, side, clock);
            return true;
        }

        /// <summary>A release, this machine's or heard from another: at <paramref name="at"/> on the shared clock, which says <paramref name="now"/>.</summary>
        public bool Do(int line, int train, int car, int side, double at, double now)
        {
            if (!Acceptable(car, side) || line < 0 || train < 0 || Math.Abs(now - at) > MostLate)
            {
                return false;
            }
            var key = (line, train, car, side);
            double open = Open(line, train, car, side, at);
            // Already open or opening: it stays open from now (its fully-open stretch begins again); else it opens from now.
            _released[key] = open > 0.0 ? at - MonorailTimetable.DoorSeconds * Math.Min(1.0, open) : at;
            return true;
        }

        /// <summary>How far open (0 shut, 1 open) a car's doors on one side are from being released, at <paramref name="clock"/>.</summary>
        public double Open(int line, int train, int car, int side, double clock)
        {
            if (!_released.TryGetValue((line, train, car, side), out double at))
            {
                return 0.0;
            }
            return Openness(clock - at);
        }

        /// <summary>How far open released doors are so many seconds after the release: sliding open, open, sliding shut, shut.</summary>
        public static double Openness(double since)
        {
            double slide = MonorailTimetable.DoorSeconds;
            if (since <= 0.0 || since >= slide + StayOpen + slide)
            {
                return 0.0;
            }
            if (since < slide)
            {
                return since / slide;
            }
            if (since <= slide + StayOpen)
            {
                return 1.0;
            }
            return 1.0 - (since - slide - StayOpen) / slide;
        }

        /// <summary>Forgets every release whose doors have shut again by <paramref name="clock"/>.</summary>
        public void ForgetShut(double clock)
        {
            _old.Clear();
            foreach (KeyValuePair<(int, int, int, int), double> pair in _released)
            {
                if (clock - pair.Value > 2.0 * MonorailTimetable.DoorSeconds + StayOpen + 1.0)
                {
                    _old.Add(pair.Key);
                }
            }
            foreach ((int, int, int, int) key in _old)
            {
                _released.Remove(key);
            }
        }
    }
}
