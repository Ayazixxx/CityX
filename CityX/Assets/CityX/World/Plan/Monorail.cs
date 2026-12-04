using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CityX.World.Plan
{
    /// <summary>
    /// One monorail line: its middle as a row of points a few metres apart, how far along the line each is, and how high the top of its
    /// beams is there. It follows the streets it was laid along, rounding their corners.
    ///
    /// TWO BEAMS, ONE FOR EACH WAY, side by side either side of that middle (a train keeps to the right); at the line's two end stations
    /// they come together into one, where a train stands, and goes back out along the other.
    /// </summary>
    public sealed class MonorailLine
    {
        public int Id;
        public Vec2[] P;
        public double[] S;

        /// <summary>The top of the beam: what a train's wheels and a walker's feet are on.</summary>
        public double[] Top;

        /// <summary>The line's stations, in order along it.</summary>
        public readonly List<int> Stations = new List<int>();

        public double Length => S[S.Length - 1];

        /// <summary>One beam from the line's start as far as the first, and from the second to its end; two between, a taper's length in from each.</summary>
        public double SingleUntil = double.MaxValue, SingleFrom = double.MinValue;

        /// <summary>How far apart the two beams have come at a distance along the line: 0 one beam, 1 two at their full distance.</summary>
        public double Spread(double s)
        {
            double a = Ease((s - SingleUntil) / MonorailNetwork.Taper), b = Ease((SingleFrom - s) / MonorailNetwork.Taper);
            return a * b;
        }

        private static double Ease(double x)
        {
            x = Math.Min(1.0, Math.Max(0.0, x));
            return x * x * (3.0 - 2.0 * x);
        }

        /// <summary>How far each beam's middle is from the line's at a distance along it.</summary>
        public double Out(double s) => MonorailNetwork.BeamOut * Spread(s);

        /// <summary>Which side of the line's middle a train going <paramref name="direction"/> (+1 on along the line, -1 back) runs: +1 its left, -1 its right.</summary>
        public static int SideOf(int direction) => direction >= 0 ? -1 : 1;

        /// <summary>The last point at or before a distance along the line.</summary>
        public int IndexAt(double s)
        {
            int lo = 0, hi = S.Length - 1;
            if (s <= 0.0) return 0;
            if (s >= S[hi]) return hi - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (S[mid] <= s) lo = mid; else hi = mid;
            }
            return lo;
        }

        /// <summary>Where the beam is at a distance along the line: the point, the way the line runs there, and the top of the beam.</summary>
        public void At(double s, out Vec2 p, out Vec2 along, out double top)
        {
            int i = IndexAt(s);
            double f = Math.Min(1.0, Math.Max(0.0, (s - S[i]) / Math.Max(1e-9, S[i + 1] - S[i])));
            p = P[i] + (P[i + 1] - P[i]) * f;
            along = (P[i + 1] - P[i]).Normalized;
            top = Top[i] + (Top[i + 1] - Top[i]) * f;
        }

        /// <summary>Where one of the two beams is at a distance along the line (<paramref name="side"/>: +1 the left of the way the line runs, -1 the right).</summary>
        public void BeamAt(double s, int side, out Vec2 p, out Vec2 along, out double top)
        {
            int i = IndexAt(s);
            double f = Math.Min(1.0, Math.Max(0.0, (s - S[i]) / Math.Max(1e-9, S[i + 1] - S[i])));
            Vec2 a = BeamPoint(i, side), b = BeamPoint(i + 1, side);
            p = a + (b - a) * f;
            along = (b - a).Normalized;
            top = Top[i] + (Top[i + 1] - Top[i]) * f;
        }

        /// <summary>The middle of one of the two beams at point <paramref name="i"/> of the line: out square to the way the line runs through the point.</summary>
        public Vec2 BeamPoint(int i, int side)
        {
            Vec2 along = (P[Math.Min(P.Length - 1, i + 1)] - P[Math.Max(0, i - 1)]).Normalized;
            return P[i] + along.Perp * (side * Out(S[i]));
        }
    }

    /// <summary>A station: platforms either side of the beams, level, with stairs down to the pavements.</summary>
    public sealed class MonorailStation
    {
        public int Id, Line;

        /// <summary>Its middle: how far along its line, where, and which way the line runs through it.</summary>
        public double S;
        public Vec2 P, Along;

        /// <summary>The top of the beam through it (its platforms are level with a car's floor over that), and the street under its middle.</summary>
        public double Top, Ground;

        /// <summary>The district centre it serves, or -1 for a station between two.</summary>
        public int Centre = -1;

        /// <summary>The last station of its line: the track stops at a buffer past its platforms.</summary>
        public bool End;

        /// <summary>How far each beam's middle is from the line's through it: 0 at an end station, where there is one beam.</summary>
        public double BeamOut;

        /// <summary>
        /// A BLOCK BUILT OVER IT, the trains running through (owner, 2026-11-30: "it would be cool if it could go through buildings like
        /// chongqing"): this many storeys over the station's hall, and which of the blocks' looks it wears. 0 storeys: an open station
        /// under canopies.
        /// </summary>
        public int BlockStoreys, BlockLook;
    }

    /// <summary>A pier under the beam: one column on the street's centreline, a cap under the beam.</summary>
    public sealed class MonorailPier
    {
        public int Line;
        public Vec2 P, Along;

        /// <summary>The underside of the beam on it, and the street it stands on.</summary>
        public double Underside, Ground;

        /// <summary>How far each beam's middle is from the line's over it.</summary>
        public double Out;
    }

    /// <summary>
    /// THE MONORAIL OF A REGION (docs/LAYERED_CITY_PLAN.md, "the monorail"): its lines, their stations and the piers that carry them.
    /// Planned by <see cref="MonorailPlanner"/> from the plan alone, so nothing of it is stored or sent: every machine lays the same.
    /// </summary>
    public sealed class MonorailNetwork
    {
        /// <summary>The beam: a straddle beam wide enough to walk (owner, 2026-11-30: "players should be able to walk on it"), metres.</summary>
        public const double BeamWidth = 1.1, BeamDepth = 1.8;

        /// <summary>
        /// The two beams' middles are this far either side of the line's (two cars pass with a body's width between them), and they come
        /// together into one over this length.
        /// </summary>
        public const double BeamOut = 2.2, Taper = 48.0;

        /// <summary>Half the width of a car: what the beams' distance, the platforms' edges and a block's doorway for the trains are measured from.</summary>
        public const double CarHalfWidth = 1.8;

        /// <summary>A car's roof over the top of its beam (View.MonorailCarKit.RoofTop): what a doorway for the trains has to clear.</summary>
        public const double CarHeight = 5.05;

        public readonly List<MonorailLine> Lines = new List<MonorailLine>();
        public readonly List<MonorailStation> Stations = new List<MonorailStation>();
        public readonly List<MonorailPier> Piers = new List<MonorailPier>();

        /// <summary>The blocks the trains run through between stations.</summary>
        public readonly List<MonorailGate> Gates = new List<MonorailGate>();

        // What of it is in each chunk of the world (PlanWorld.ChunkSize): the beam's stretches as (line, point), the piers, the stations.
        private readonly Dictionary<long, List<(int Line, int Index)>> _beams = new Dictionary<long, List<(int, int)>>();
        private readonly Dictionary<long, List<int>> _piers = new Dictionary<long, List<int>>();
        private readonly Dictionary<long, List<int>> _stations = new Dictionary<long, List<int>>();
        private readonly Dictionary<long, List<int>> _gates = new Dictionary<long, List<int>>();

        private static readonly List<(int Line, int Index)> NoBeams = new List<(int, int)>();
        private static readonly List<int> None = new List<int>();

        private static long Key(int cx, int cy) => ((long)cx << 32) ^ (uint)cy;

        /// <summary>The stretches of beam that begin in a chunk: each from point Index of its line to the next.</summary>
        public List<(int Line, int Index)> BeamsIn(int cx, int cy) => _beams.TryGetValue(Key(cx, cy), out List<(int, int)> found) ? found : NoBeams;

        public List<int> PiersIn(int cx, int cy) => _piers.TryGetValue(Key(cx, cy), out List<int> found) ? found : None;

        /// <summary>The stations whose middle is in a chunk.</summary>
        public List<int> StationsIn(int cx, int cy) => _stations.TryGetValue(Key(cx, cy), out List<int> found) ? found : None;

        /// <summary>The gate blocks whose middle is in a chunk or one of the chunks round it: whatever of them reaches into it is among these.</summary>
        public void GatesNear(int cx, int cy, List<int> into)
        {
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                for (int y = cy - 1; y <= cy + 1; y++)
                {
                    if (_gates.TryGetValue(Key(x, y), out List<int> found))
                    {
                        into.AddRange(found);
                    }
                }
            }
        }

        private readonly Dictionary<int, StationShape> _shapes = new Dictionary<int, StationShape>();

        /// <summary>A station as it is built: its platforms, its stairs, its columns (worked out once).</summary>
        public StationShape ShapeOf(PlanWorld world, int station)
        {
            lock (_shapes)
            {
                if (!_shapes.TryGetValue(station, out StationShape shape))
                {
                    _shapes[station] = shape = StationShape.Of(world, Stations[station]);
                }
                return shape;
            }
        }

        /// <summary>The stations with their middle within <paramref name="chunks"/> chunks of a chunk: whatever of them reaches into it is among these.</summary>
        public void StationsNear(int cx, int cy, int chunks, List<int> into)
        {
            for (int x = cx - chunks; x <= cx + chunks; x++)
            {
                for (int y = cy - chunks; y <= cy + chunks; y++)
                {
                    into.AddRange(StationsIn(x, y));
                }
            }
        }

        internal void Index()
        {
            for (int l = 0; l < Lines.Count; l++)
            {
                MonorailLine line = Lines[l];
                for (int i = 0; i + 1 < line.P.Length; i++)
                {
                    Add(_beams, line.P[i], (l, i));
                }
            }
            for (int i = 0; i < Piers.Count; i++) Add(_piers, Piers[i].P, i);
            for (int i = 0; i < Stations.Count; i++) Add(_stations, Stations[i].P, i);
            for (int i = 0; i < Gates.Count; i++) Add(_gates, Gates[i].P, i);
        }

        private static void Add<T>(Dictionary<long, List<T>> index, Vec2 p, T item)
        {
            long key = Key(PlanWorld.ChunkOf(p.X), PlanWorld.ChunkOf(p.Y));
            if (!index.TryGetValue(key, out List<T> list)) index[key] = list = new List<T>();
            list.Add(item);
        }
    }

    /// <summary>A world's monorail, laid when first asked for and kept with the world.</summary>
    public static class MonorailPlan
    {
        private static readonly ConditionalWeakTable<PlanWorld, MonorailNetwork> Plans = new ConditionalWeakTable<PlanWorld, MonorailNetwork>();

        public static MonorailNetwork For(PlanWorld world) => Plans.GetValue(world, MonorailPlanner.Plan);
    }
}
