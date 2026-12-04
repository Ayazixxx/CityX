using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CityX.World.Plan
{
    /// <summary>
    /// One monorail line: its middle as a row of points a few metres apart, how far along the line each is, and how high the top of its
    /// beams is there. It follows the streets it was laid along, rounding their corners: not down their middle but along one side,
    /// over the outer lanes, and across to the other side between two corners that turn opposite ways (owner, 2026-12-04, with
    /// photos of Chongqing's: "supports almost never go into the street").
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

        /// <summary>
        /// How far the line's middle is from the middle of the street it runs along at each point, to the left of the way the line
        /// runs (negative: to the right), and half the width of that street's carriageway there.
        /// </summary>
        public double[] Off, RoadHalf;

        /// <summary>
        /// The corners of its route: how far along the line each is, how far back from it the line's curve begins, and whether the
        /// line takes it THROUGH the block inside the corner (leaving the street) or close round the junction.
        /// </summary>
        public readonly List<(double S, double Reach, bool Through)> Corners = new List<(double, double, bool)>();

        /// <summary>The line's stations, in order along it.</summary>
        public readonly List<int> Stations = new List<int>();

        public double Length => S[S.Length - 1];

        /// <summary>The same line (its points are shared), with lists of its own: the plan's line as one world's, to which that world's arches are added.</summary>
        public MonorailLine Copy()
        {
            var copy = new MonorailLine { Id = Id, P = P, S = S, Top = Top, Off = Off, RoadHalf = RoadHalf, SingleUntil = SingleUntil, SingleFrom = SingleFrom };
            copy.Stations.AddRange(Stations);
            copy.Corners.AddRange(Corners);
            return copy;
        }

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

        /// <summary>
        /// The stretches too long for a beam to carry from one pier to the next (a wide junction, an expressway's interchange, where
        /// no column has a pavement to stand on): each hangs from a steel arch that stands between the two beams, pier to pier.
        /// </summary>
        public readonly List<(double From, double To)> Arches = new List<(double, double)>();

        /// <summary>The arch over a distance along the line, if there is one.</summary>
        public bool ArchAt(double s, out double from, out double to)
        {
            foreach ((double a, double b) in Arches)
            {
                if (s >= a && s <= b)
                {
                    from = a;
                    to = b;
                    return true;
                }
            }
            from = to = 0.0;
            return false;
        }

        /// <summary>How high over the beams' tops an arch's rib stands at its crown.</summary>
        public static double ArchRise(double span) => Math.Min(MonorailNetwork.ArchHighest, Math.Max(MonorailNetwork.ArchLowest, span / 7.0));

        /// <summary>How high over the beams' tops the underside of an arch's rib is at a distance along the line.</summary>
        public static double ArchOver(double from, double to, double s)
        {
            double u = Math.Min(1.0, Math.Max(0.0, (s - from) / (to - from)));
            return 4.0 * ArchRise(to - from) * u * (1.0 - u);
        }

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

        /// <summary>How far left of its street's middle the line is at a distance along it, and half the width of the carriageway there.</summary>
        public void StreetAt(double s, out double off, out double roadHalf)
        {
            int i = IndexAt(s);
            double f = Math.Min(1.0, Math.Max(0.0, (s - S[i]) / Math.Max(1e-9, S[i + 1] - S[i])));
            off = Off[i] + (Off[i + 1] - Off[i]) * f;
            roadHalf = RoadHalf[i] + (RoadHalf[i + 1] - RoadHalf[i]) * f;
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
        /// Its street: how far left of the street's middle the line runs through it (negative: right), and half the width of the
        /// carriageway. It stands against the buildings of the side the line is on.
        /// </summary>
        public double Off, RoadHalf;

        /// <summary>The side of the line the buildings it stands against are on: +1 the left of the way the line runs, -1 the right.</summary>
        public int Side => Off >= 0.0 ? 1 : -1;
    }

    /// <summary>
    /// A pier under the beams: never in a carriageway. One column on the pavement beside the line with a head reaching out under both
    /// beams; or, where the line is too far from either pavement (crossing the street), a frame: a column on each pavement and a beam
    /// across the street between them.
    /// </summary>
    public sealed class MonorailPier
    {
        public int Line;

        /// <summary>The line's middle over it, and the way the line runs there.</summary>
        public Vec2 P, Along;

        /// <summary>How far along its line it stands.</summary>
        public double S;

        /// <summary>Built in steel (a girder head on its column, braced) and not in concrete: every pier of some stretches between stations is.</summary>
        public bool Steel;

        /// <summary>Where its columns stand (one, or two for a frame): how far left of the line's middle each is, and the ground under each.</summary>
        public double[] Feet, FeetGround;

        /// <summary>Its head, from how far left of the line's middle to how far.</summary>
        public double HeadFrom, HeadTo;

        public bool IsFrame => Feet.Length > 1;

        /// <summary>Where a column stands in the world.</summary>
        public Vec2 Foot(int column) => P + Along.Perp * Feet[column];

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

        /// <summary>
        /// A span longer than this from pier to pier hangs from an arch between the beams; the arch's crown is this high over the
        /// beams at the least and at the most, and it has a hanger every so far.
        /// </summary>
        public const double ArchFrom = 56.0, ArchLowest = 6.0, ArchHighest = 16.0, HangerEvery = 6.0;

        public readonly List<MonorailLine> Lines = new List<MonorailLine>();
        public readonly List<MonorailStation> Stations = new List<MonorailStation>();
        public readonly List<MonorailPier> Piers = new List<MonorailPier>();

        // What of it is in each chunk of the world (PlanWorld.ChunkSize): the beam's stretches as (line, point), the piers, the stations.
        private readonly Dictionary<long, List<(int Line, int Index)>> _beams = new Dictionary<long, List<(int, int)>>();
        private readonly Dictionary<long, List<int>> _piers = new Dictionary<long, List<int>>();
        private readonly Dictionary<long, List<int>> _stations = new Dictionary<long, List<int>>();

        private static readonly List<(int Line, int Index)> NoBeams = new List<(int, int)>();
        private static readonly List<int> None = new List<int>();

        private static long Key(int cx, int cy) => ((long)cx << 32) ^ (uint)cy;

        /// <summary>The stretches of beam that begin in a chunk: each from point Index of its line to the next.</summary>
        public List<(int Line, int Index)> BeamsIn(int cx, int cy) => _beams.TryGetValue(Key(cx, cy), out List<(int, int)> found) ? found : NoBeams;

        public List<int> PiersIn(int cx, int cy) => _piers.TryGetValue(Key(cx, cy), out List<int> found) ? found : None;

        /// <summary>The stations whose middle is in a chunk.</summary>
        public List<int> StationsIn(int cx, int cy) => _stations.TryGetValue(Key(cx, cy), out List<int> found) ? found : None;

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

        // ---- the ground the line keeps clear where it leaves the streets ----

        /// <summary>
        /// Half the width of the strip the line keeps clear of buildings where it goes through a block: the two beams, a car's
        /// overhang and a little more. (Along a street the line is over the kerb and this strip is the pavement's: no lot is touched.)
        /// </summary>
        public const double StripHalf = 4.8;

        /// <summary>The strip is cut out of the lots in stretches this many of the line's points long.</summary>
        private const int StripStride = 4;

        /// <summary>The stretches of a line that are through a block: from which of its points to which.</summary>
        private List<(int Line, int From, int To)> _through;

        private List<(int Line, int From, int To)> Through()
        {
            if (_through != null)
            {
                return _through;
            }
            var through = new List<(int, int, int)>();
            foreach (MonorailLine line in Lines)
            {
                foreach ((double s, double reach, bool inside) in line.Corners)
                {
                    if (inside)
                    {
                        through.Add((line.Id, line.IndexAt(Math.Max(0.0, s - reach - 12.0)), Math.Min(line.P.Length - 1, line.IndexAt(Math.Min(line.Length, s + reach + 12.0)) + 1)));
                    }
                }
            }
            return _through = through;
        }

        /// <summary>The strip under one stretch of a line (from point <paramref name="i"/> on), as a rectangle; and the stretch's two ends.</summary>
        private Vec2[] StripUnder(MonorailLine line, int i, int to, out Vec2 a, out Vec2 b)
        {
            a = line.P[i];
            b = line.P[Math.Min(to, i + StripStride)];
            Vec2 along = (b - a).Normalized, across = along.Perp * (StripHalf + 0.3);
            return new[] { a - along * 0.5 + across, a - along * 0.5 - across, b + along * 0.5 - across, b + along * 0.5 + across };
        }

        /// <summary>Whether the line goes through a block over this ground (a convex outline).</summary>
        public bool CrossesOnItsStrip(IList<Vec2> poly)
        {
            foreach ((int l, int from, int to) in Through())
            {
                for (int i = from; i < to; i += StripStride)
                {
                    if (PlanMath.PolygonsIntersect(poly, StripUnder(Lines[l], i, to, out _, out _)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// A lot cut back from the line where the line goes through its block, as a lot is from an expressway's deck
        /// (ExpresswayNetwork.CutBack): wherever the strip reaches into the lot, the lot is cut along that stretch of the line and
        /// keeps the side its middle is on; the edges the cuts make face the strip, not a street. False when nothing is left, or what
        /// is left no longer fronts a street. An untouched lot comes back as the very lists given.
        /// </summary>
        public bool CutBack(List<Vec2> poly, List<bool> front, out List<Vec2> cutPoly, out List<bool> cutFront)
        {
            cutPoly = poly;
            cutFront = front;
            double x0 = double.MaxValue, y0 = double.MaxValue, x1 = double.MinValue, y1 = double.MinValue;
            foreach (Vec2 p in poly)
            {
                x0 = Math.Min(x0, p.X);
                y0 = Math.Min(y0, p.Y);
                x1 = Math.Max(x1, p.X);
                y1 = Math.Max(y1, p.Y);
            }
            double reach = StripHalf + StripStride * MonorailPlanner.Step + 2.0;
            foreach ((int l, int from, int to) in Through())
            {
                MonorailLine line = Lines[l];
                for (int i = from; i < to; i += StripStride)
                {
                    Vec2 at = line.P[i];
                    if (at.X < x0 - reach || at.X > x1 + reach || at.Y < y0 - reach || at.Y > y1 + reach)
                    {
                        continue;
                    }
                    Vec2[] strip = StripUnder(line, i, to, out Vec2 a, out Vec2 b);
                    if (!PlanMath.PolygonsIntersect(cutPoly, strip))
                    {
                        continue;
                    }
                    Vec2 normal = (b - a).Normalized.Perp;
                    double side = Vec2.Dot(PlanMath.Centroid(cutPoly) - (a + b) * 0.5, normal) >= 0.0 ? 1.0 : -1.0;
                    if (ReferenceEquals(cutPoly, poly))
                    {
                        cutPoly = new List<Vec2>(poly);
                        cutFront = new List<bool>(front);
                    }
                    ExpresswayNetwork.KeepBeyond(cutPoly, cutFront, a, normal * side, StripHalf + 0.3);
                    if (cutPoly.Count < 3)
                    {
                        return false;
                    }
                }
            }
            if (ReferenceEquals(cutPoly, poly))
            {
                return true;
            }
            if (Math.Abs(PlanMath.SignedArea(cutPoly)) < 1.0)
            {
                return false;
            }
            foreach (bool f in cutFront)
            {
                if (f)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Something of the monorail that stands on the ground: a column, a stair tower. A rectangle, turned the way its line runs.</summary>
        private struct Footing
        {
            public Vec2 P, Along;
            public double HalfAlong, HalfAcross;
        }

        /// <summary>The footings by chunk: each in every chunk it is within <see cref="FootingReach"/> of.</summary>
        private readonly Dictionary<long, List<Footing>> _footings = new Dictionary<long, List<Footing>>();

        /// <summary>The furthest from a point <see cref="Takes"/> can be asked about.</summary>
        public const double FootingReach = 2.5;

        /// <summary>
        /// Whether something of the monorail stands on the ground within <paramref name="radius"/> of a point (<see cref="FootingReach"/> at
        /// the most): a pier's column, a station frame's, a stair tower. What else stands along a pavement asks this and keeps off.
        /// </summary>
        public bool Takes(Vec2 p, double radius)
        {
            if (!_footings.TryGetValue(Key(PlanWorld.ChunkOf(p.X), PlanWorld.ChunkOf(p.Y)), out List<Footing> near))
            {
                return false;
            }
            foreach (Footing footing in near)
            {
                double dx = p.X - footing.P.X, dy = p.Y - footing.P.Y;
                if (Math.Abs(dx * footing.Along.X + dy * footing.Along.Y) < footing.HalfAlong + radius
                    && Math.Abs(dy * footing.Along.X - dx * footing.Along.Y) < footing.HalfAcross + radius)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Whether a beam's middle passes within <paramref name="reach"/> of a point (a few metres: it looks in the chunks round the
        /// point's), and the top of the beams there.
        /// </summary>
        public bool BeamOver(Vec2 p, double reach, out double top)
        {
            int cx = PlanWorld.ChunkOf(p.X), cy = PlanWorld.ChunkOf(p.Y);
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                for (int y = cy - 1; y <= cy + 1; y++)
                {
                    foreach ((int l, int i) in BeamsIn(x, y))
                    {
                        MonorailLine line = Lines[l];
                        if (PlanMath.DistanceToSegment(p, line.P[i], line.P[i + 1], out double t) < reach + line.Out(line.S[i]))
                        {
                            top = line.Top[i] + (line.Top[i + 1] - line.Top[i]) * t;
                            return true;
                        }
                    }
                }
            }
            top = 0.0;
            return false;
        }

        internal void Index(PlanWorld world)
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

            double column = MonorailPlanner.ColumnSize * 0.5;
            foreach (MonorailPier pier in Piers)
            {
                for (int k = 0; k < pier.Feet.Length; k++)
                {
                    AddFooting(new Footing { P = pier.Foot(k), Along = pier.Along, HalfAlong = column, HalfAcross = column });
                }
            }
            foreach (MonorailStation station in Stations)
            {
                StationShape shape = ShapeOf(world, station.Id);
                foreach (double along in shape.Columns)
                {
                    AddFooting(new Footing { P = shape.At(along, shape.ColumnOut[0]), Along = station.Along, HalfAlong = column, HalfAcross = column });
                    AddFooting(new Footing { P = shape.At(along, -shape.ColumnOut[1]), Along = station.Along, HalfAlong = column, HalfAcross = column });
                }
                for (int side = 0; side < 2; side++)
                {
                    AddFooting(new Footing
                    {
                        P = shape.At((shape.TowerFrom[side] + shape.TowerTo[side]) * 0.5, (side == 0 ? 1.0 : -1.0) * shape.StairOut[side]), Along = station.Along,
                        HalfAlong = (shape.TowerTo[side] - shape.TowerFrom[side]) * 0.5, HalfAcross = StationShape.StairWidth,
                    });
                }
            }
        }

        private void AddFooting(Footing footing)
        {
            double reach = Math.Sqrt(footing.HalfAlong * footing.HalfAlong + footing.HalfAcross * footing.HalfAcross) + FootingReach;
            for (int x = PlanWorld.ChunkOf(footing.P.X - reach); x <= PlanWorld.ChunkOf(footing.P.X + reach); x++)
            {
                for (int y = PlanWorld.ChunkOf(footing.P.Y - reach); y <= PlanWorld.ChunkOf(footing.P.Y + reach); y++)
                {
                    long key = Key(x, y);
                    if (!_footings.TryGetValue(key, out List<Footing> list)) _footings[key] = list = new List<Footing>();
                    list.Add(footing);
                }
            }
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
