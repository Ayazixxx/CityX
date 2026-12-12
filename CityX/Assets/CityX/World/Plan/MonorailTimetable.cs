using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CityX.World.Plan
{
    /// <summary>Where a train is at a moment.</summary>
    public struct TrainState
    {
        /// <summary>How far along its line the middle of the train is, and which way it is going (+1 toward the line's end, -1 back).</summary>
        public double S;
        public int Direction;

        /// <summary>Metres a second along the line (never negative).</summary>
        public double Speed;

        /// <summary>The station it stands at (its place among the line's), or -1 between two.</summary>
        public int Stop;

        /// <summary>How far open its doors are, 0 shut to 1 open: only while it stands at a station.</summary>
        public double Doors;
    }

    /// <summary>
    /// THE TRAINS OF A LINE, AS A PURE FUNCTION OF THE CLOCK (docs/LAYERED_CITY_PLAN.md; owner, 2026-11-30: "the trains should just run"):
    /// every train runs from one end of the line to the other and back, stopping at every station, and the trains are spaced evenly round
    /// that round trip. Where a train is at a moment comes from the moment alone, so every machine of a session, on one clock
    /// (SignalClock), sees every train in the same place and nothing of them is sent.
    /// </summary>
    public sealed class MonorailTimetable
    {
        /// <summary>Metres a second between stations, and metres a second a second pulling away and braking.</summary>
        public const double Cruise = 17.0, Acceleration = 1.1;

        /// <summary>Seconds stood at a station, and at the line's end before it goes back.</summary>
        public const double Dwell = 14.0, EndDwell = 24.0;

        /// <summary>The doors: seconds after stopping before they open, seconds to open or shut, and seconds shut before it leaves.</summary>
        public const double DoorWait = 0.8, DoorSeconds = 1.5, DoorsShutBefore = 1.2;

        /// <summary>About this long between one train and the next at a station.</summary>
        public const double Headway = 170.0;

        /// <summary>A train: so many cars, each this long, this far apart.</summary>
        public const int Cars = 4;
        public const double CarLength = 12.0, CarGap = 0.6;

        public readonly MonorailLine Line;

        /// <summary>The whole round trip, seconds, and how many trains run it.</summary>
        public readonly double Cycle;
        public readonly int Trains;

        // The round trip as legs: standing at a stop, or running from one to the next. Each: when it begins in the trip, how long it
        // takes, the stop it is at or leaves from, the stop it runs to (the same when standing), and which way.
        private readonly double[] _begin, _takes;
        private readonly int[] _from, _to;
        private readonly double[] _stops;

        private static readonly ConditionalWeakTable<MonorailLine, MonorailTimetable> Kept = new ConditionalWeakTable<MonorailLine, MonorailTimetable>();

        public static MonorailTimetable For(MonorailNetwork network, int line)
        {
            MonorailLine of = network.Lines[line];
            return Kept.TryGetValue(of, out MonorailTimetable known) ? known : Make(network, of);
        }

        // Apart from For: what makes a timetable names the network, and a method that holds such a maker pays for one at every call,
        // made or not. The trains ask every frame.
        private static MonorailTimetable Make(MonorailNetwork network, MonorailLine line) => Kept.GetValue(line, l => new MonorailTimetable(network, l));

        private MonorailTimetable(MonorailNetwork network, MonorailLine line)
        {
            Line = line;
            int n = line.Stations.Count;
            _stops = new double[n];
            for (int i = 0; i < n; i++) _stops[i] = network.Stations[line.Stations[i]].S;
            var begin = new List<double>();
            var takes = new List<double>();
            var from = new List<int>();
            var to = new List<int>();
            double t = 0.0;
            void Leg(int a, int b, double seconds)
            {
                begin.Add(t);
                takes.Add(seconds);
                from.Add(a);
                to.Add(b);
                t += seconds;
            }
            for (int i = 0; i + 1 < n; i++)
            {
                Leg(i, i, i == 0 ? EndDwell : Dwell);
                Leg(i, i + 1, RunSeconds(_stops[i + 1] - _stops[i]));
            }
            for (int i = n - 1; i > 0; i--)
            {
                Leg(i, i, i == n - 1 ? EndDwell : Dwell);
                Leg(i, i - 1, RunSeconds(_stops[i] - _stops[i - 1]));
            }
            Cycle = Math.Max(1.0, t);
            Trains = n < 2 ? 0 : Math.Max(1, (int)Math.Floor(Cycle / Headway + 0.5));
            _begin = begin.ToArray();
            _takes = takes.ToArray();
            _from = from.ToArray();
            _to = to.ToArray();
        }

        /// <summary>How long a run of so many metres takes from standing to standing: pulling away, running, braking.</summary>
        public static double RunSeconds(double metres)
        {
            double ramp = Cruise * Cruise / Acceleration;   // the metres pulling away and braking take together
            return metres >= ramp ? 2.0 * Cruise / Acceleration + (metres - ramp) / Cruise : 2.0 * Math.Sqrt(metres / Acceleration);
        }

        /// <summary>How far a train has got, and how fast it is going, so many seconds into a run of so many metres.</summary>
        private static void Run(double metres, double seconds, out double gone, out double speed)
        {
            double total = RunSeconds(metres);
            seconds = Math.Min(total, Math.Max(0.0, seconds));
            double peak = metres >= Cruise * Cruise / Acceleration ? Cruise : Math.Sqrt(metres * Acceleration);
            double ramp = peak / Acceleration;
            if (seconds < ramp)
            {
                gone = 0.5 * Acceleration * seconds * seconds;
                speed = Acceleration * seconds;
            }
            else if (seconds > total - ramp)
            {
                double left = total - seconds;
                gone = metres - 0.5 * Acceleration * left * left;
                speed = Acceleration * left;
            }
            else
            {
                gone = 0.5 * Acceleration * ramp * ramp + peak * (seconds - ramp);
                speed = peak;
            }
        }

        /// <summary>Where train <paramref name="train"/> of the line is when the clock says <paramref name="clock"/> seconds.</summary>
        public TrainState At(int train, double clock)
        {
            if (Trains == 0)
            {
                return new TrainState { Stop = -1, Direction = 1 };
            }
            double t = clock + train * (Cycle / Trains);
            t -= Math.Floor(t / Cycle) * Cycle;
            int lo = 0, hi = _begin.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (_begin[mid] <= t) lo = mid; else hi = mid - 1;
            }
            double into = t - _begin[lo];
            int a = _from[lo], b = _to[lo];
            if (a == b)
            {
                // Standing: which way it goes next is the run after this stand.
                int next = _to[(lo + 1) % _to.Length];
                double open = Math.Min((into - DoorWait) / DoorSeconds, (_takes[lo] - DoorsShutBefore - into) / DoorSeconds);
                return new TrainState { S = _stops[a], Direction = next >= a ? 1 : -1, Speed = 0.0, Stop = a, Doors = Math.Min(1.0, Math.Max(0.0, open)) };
            }
            double metres = Math.Abs(_stops[b] - _stops[a]);
            Run(metres, into, out double gone, out double speed);
            int direction = b > a ? 1 : -1;
            return new TrainState { S = _stops[a] + direction * gone, Direction = direction, Speed = speed, Stop = -1, Doors = 0.0 };
        }

        /// <summary>
        /// How long until a train going <paramref name="direction"/> next stands at station <paramref name="stop"/> of the line (its place
        /// among the line's), seconds; 0 while one stands there. Infinity where no train ever goes that way from there (the line's far
        /// end has none going on).
        /// </summary>
        public double NextTrain(int stop, int direction, double clock)
        {
            if (Trains == 0)
            {
                return double.PositiveInfinity;
            }
            // The stand at that station before a run that way.
            int leg = -1;
            for (int i = 0; i < _from.Length; i++)
            {
                if (_from[i] == stop && _to[i] == stop && (_to[(i + 1) % _to.Length] >= stop ? 1 : -1) == direction)
                {
                    leg = i;
                    break;
                }
            }
            if (leg < 0)
            {
                return double.PositiveInfinity;
            }
            double soonest = double.PositiveInfinity;
            for (int train = 0; train < Trains; train++)
            {
                double t = clock + train * (Cycle / Trains);
                t -= Math.Floor(t / Cycle) * Cycle;
                double wait = _begin[leg] - t;
                if (wait < 0.0)
                {
                    wait = -wait < _takes[leg] ? 0.0 : wait + Cycle;   // standing there now, or gone and round again
                }
                soonest = Math.Min(soonest, wait);
            }
            return soonest;
        }

        /// <summary>How far along the line the middle of car <paramref name="car"/> of a train is, the train's own middle being at <paramref name="s"/>.</summary>
        public static double CarAt(double s, int car) => s + (car - (Cars - 1) * 0.5) * (CarLength + CarGap);
    }
}
