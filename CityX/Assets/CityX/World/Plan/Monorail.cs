using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CityX.World.Plan
{
    /// <summary>
    /// One monorail line: its middle as a row of points a few metres apart, how far along the line each is, and how high the top of its
    /// beams is there. It follows the streets it was laid along: not down their middle but on a strip of ground of its own behind the
    /// pavement of one side (<see cref="Half"/>), through the block inside a corner that has room for it, and across to the other
    /// side between two corners that turn opposite ways (owner, 2026-12-04, with photos of Chongqing's: "supports almost never go
    /// into the street"). Where an expressway or another street has that ground it keeps to the kerb, over the outer lanes.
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
        /// Half the width of the strip of ground the line keeps for itself at each point (MonorailNetwork.StripHalf; wider through a
        /// station, whose platforms and stairs stand on it): nothing is built on it, and its columns stand in its middle.
        /// </summary>
        public double[] Half;

        /// <summary>
        /// At each point, whether the line runs THROUGH THE BUILDINGS of its street's side there and keeps no strip of its own (the
        /// owner, 2026-12-05, of Chongqing's Liziba: "i want to make it go through the buildings we have"): the lots of that block's
        /// face are not cut back, their buildings stand to the pavement, and the line goes in through one's end wall and out through
        /// another's (MonorailPlanner.ThreadThroughTheBlocks says where). Null on a line with no such stretch.
        /// </summary>
        public bool[] Inside;

        /// <summary>Whether the line runs through the buildings at a distance along it.</summary>
        public bool IsInside(double s)
        {
            if (Inside == null)
            {
                return false;
            }
            int i = IndexAt(s);
            return Inside[i] && Inside[Math.Min(Inside.Length - 1, i + 1)];
        }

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
            var copy = new MonorailLine
            {
                Id = Id, P = P, S = S, Top = Top, Off = Off, RoadHalf = RoadHalf, Half = Half, Inside = Inside, SingleUntil = SingleUntil, SingleFrom = SingleFrom,
            };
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

        /// <summary>Half the width of the line's own strip of ground at a distance along it.</summary>
        public double HalfAt(double s)
        {
            int i = IndexAt(s);
            double f = Math.Min(1.0, Math.Max(0.0, (s - S[i]) / Math.Max(1e-9, S[i + 1] - S[i])));
            return Half[i] + (Half[i + 1] - Half[i]) * f;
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

    /// <summary>A station: platforms either side of the beams, level, on the line's own strip, each with a stair down to it past one of its ends.</summary>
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
        /// carriageway. It stands behind the pavement of the side the line is on.
        /// </summary>
        public double Off, RoadHalf;

        /// <summary>The side of the line the buildings it stands against are on: +1 the left of the way the line runs, -1 the right.</summary>
        public int Side => Off >= 0.0 ? 1 : -1;
    }

    /// <summary>
    /// A pier under the beams: never in a carriageway. On the line's own strip, one column under its middle with a head either way
    /// under the two beams. Where the line keeps to the kerb, one column on the pavement beside it with a head reaching out under both
    /// beams; or, where it is too far from either pavement (crossing the street), a frame: a column on each pavement and a beam across
    /// the street between them.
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
        public const double BeamOut = 2.2, Taper = 42.0;

        /// <summary>
        /// A span longer than this from pier to pier hangs from an arch between the beams; the arch's crown is this high over the
        /// beams at the least and at the most, and it has a hanger every so far.
        /// </summary>
        public const double ArchFrom = 56.0, ArchLowest = 6.0, ArchHighest = 16.0, HangerEvery = 6.0;

        public readonly List<MonorailLine> Lines = new List<MonorailLine>();
        public readonly List<MonorailStation> Stations = new List<MonorailStation>();
        public readonly List<MonorailPier> Piers = new List<MonorailPier>();

        // What of it is in each chunk of the world (PlanWorld.ChunkSize): the beam's stretches as (line, point), the piers, the stations.
        private readonly Dictionary<long, List<(int Line, int Index)>> _beams = new Dictionary<long, List<(int, int)>>(PackedKeys.Same);
        private readonly Dictionary<long, List<int>> _piers = new Dictionary<long, List<int>>(PackedKeys.Same);
        private readonly Dictionary<long, List<int>> _stations = new Dictionary<long, List<int>>(PackedKeys.Same);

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

        // ---- the line's own strip of ground ----

        /// <summary>
        /// Half the width of the strip of ground the line keeps for itself: the two beams, a car's overhang and a little more. The
        /// line runs behind the pavement of one side of its street, on this strip, and through a block on it (owner, 2026-12-04: the
        /// line on ground of its own, as Chongqing's Line 2; "supports almost never go into the street"). No lot reaches onto it.
        /// </summary>
        public const double StripHalf = 4.8;

        /// <summary>A lot keeps this much further off the strip.</summary>
        public const double OffTheStrip = 0.3;

        /// <summary>The strip reaches this far past the line's ends, beyond half its own width.</summary>
        public const double PastTheEnds = 2.0;

        /// <summary>The strip is cut out of the lots in stretches this many of the line's points long.</summary>
        private const int StripStride = 4;

        /// <summary>The strip's stretches by where they lie, in squares this wide: each as its line and the point it starts at.</summary>
        private const double StripCell = 96.0;

        private Dictionary<long, List<(int Line, int Index)>> _strips, _inside;
        private readonly object _stripsLock = new object();

        private Dictionary<long, List<(int Line, int Index)>> Strips()
        {
            lock (_stripsLock)
            {
                if (_strips != null)
                {
                    return _strips;
                }
                var strips = new Dictionary<long, List<(int, int)>>(PackedKeys.Same);
                var inside = new Dictionary<long, List<(int, int)>>(PackedKeys.Same);
                foreach (MonorailLine line in Lines)
                {
                    for (int i = 0; i + 1 < line.P.Length; i += StripStride)
                    {
                        // (Where it runs through the buildings it keeps no strip: those stretches are kept apart, for GoesThrough.)
                        Dictionary<long, List<(int, int)>> into = ThroughTheBuildings(line, i) ? inside : strips;
                        Vec2[] strip = StripUnder(line, i, out _, out _, out _);
                        double x0 = double.MaxValue, y0 = double.MaxValue, x1 = double.MinValue, y1 = double.MinValue;
                        foreach (Vec2 p in strip)
                        {
                            x0 = Math.Min(x0, p.X);
                            y0 = Math.Min(y0, p.Y);
                            x1 = Math.Max(x1, p.X);
                            y1 = Math.Max(y1, p.Y);
                        }
                        for (int cx = (int)Math.Floor(x0 / StripCell); cx <= (int)Math.Floor(x1 / StripCell); cx++)
                        {
                            for (int cy = (int)Math.Floor(y0 / StripCell); cy <= (int)Math.Floor(y1 / StripCell); cy++)
                            {
                                long key = Key(cx, cy);
                                if (!into.TryGetValue(key, out List<(int, int)> list)) into[key] = list = new List<(int, int)>();
                                list.Add((line.Id, i));
                            }
                        }
                    }
                }
                _inside = inside;
                return _strips = strips;
            }
        }

        /// <summary>The strip's stretches that may reach into a rectangle of ground, in the line's order, each once.</summary>
        private List<(int Line, int Index)> StripsNear(double x0, double y0, double x1, double y1, bool throughTheBuildingsToo = false)
        {
            Dictionary<long, List<(int Line, int Index)>> strips = Strips();
            var near = new List<(int Line, int Index)>();
            for (int cx = (int)Math.Floor(x0 / StripCell); cx <= (int)Math.Floor(x1 / StripCell); cx++)
            {
                for (int cy = (int)Math.Floor(y0 / StripCell); cy <= (int)Math.Floor(y1 / StripCell); cy++)
                {
                    if (strips.TryGetValue(Key(cx, cy), out List<(int, int)> list))
                    {
                        near.AddRange(list);
                    }
                    if (throughTheBuildingsToo && _inside.TryGetValue(Key(cx, cy), out list))
                    {
                        near.AddRange(list);
                    }
                }
            }
            near.Sort((a, b) => a.Line != b.Line ? a.Line.CompareTo(b.Line) : a.Index.CompareTo(b.Index));
            for (int i = near.Count - 1; i > 0; i--)
            {
                if (near[i] == near[i - 1]) near.RemoveAt(i);
            }
            return near;
        }

        /// <summary>
        /// Whether the line runs THROUGH THE BUILDINGS over this ground (a lot's outline; MonorailLine.Inside): the lot is then left
        /// whole, not cut back at all, whatever of the line's strip touches it too (a strip's cut takes a lot's whole front, and a
        /// corner's lot reaches past its block's face into the strip round the junction).
        /// </summary>
        public bool GoesThrough(IList<Vec2> poly) => GoesThrough(poly, out _, out _);

        /// <summary>
        /// Whether the line, where it runs through the buildings, runs ALONG an edge of a lot (from <paramref name="a"/> to
        /// <paramref name="b"/>) just inside it: beside the edge's middle within the strip's width and a little, and the same way.
        /// The building of such a lot faces that edge, so the line goes through it square.
        /// </summary>
        public bool RunsInsideAlong(Vec2 a, Vec2 b)
        {
            Strips();
            if (_inside.Count == 0)
            {
                return false;
            }
            Vec2 middle = (a + b) * 0.5, way = (b - a).Normalized;
            double within = StripHalf * 2.0 + 2.0;
            for (int cx = (int)Math.Floor((middle.X - within) / StripCell); cx <= (int)Math.Floor((middle.X + within) / StripCell); cx++)
            {
                for (int cy = (int)Math.Floor((middle.Y - within) / StripCell); cy <= (int)Math.Floor((middle.Y + within) / StripCell); cy++)
                {
                    if (!_inside.TryGetValue(Key(cx, cy), out List<(int Line, int Index)> list))
                    {
                        continue;
                    }
                    foreach ((int l, int i) in list)
                    {
                        MonorailLine line = Lines[l];
                        Vec2 p = line.P[i], q = line.P[Math.Min(line.P.Length - 1, i + StripStride)];
                        if (Math.Abs(Vec2.Dot((q - p).Normalized, way)) > 0.995 && PlanMath.DistanceToSegment(middle, p - (q - p), q + (q - p), out _) < within)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// A tunnel through a building is this high over the top of the beams (a car's roof is 5 m over them) and reaches this far
        /// under the beams' undersides; and a building it goes through has this much of itself over the tunnel at the least.
        /// </summary>
        public const double TunnelOver = 5.5, TunnelUnder = 0.0, OverATunnel = 6.4;

        /// <summary>
        /// A tunnel is whole storeys of its building high. Its floor is the storey's the beams' undersides are in, or the next one
        /// up where they are no further under that than this (the beams lie in that floor, like a track laid on it).
        /// </summary>
        public const double BeamsInTheFloor = 0.7;

        /// <summary>The storeys a tunnel takes of a building whose floor is at a height and whose storeys are so high: the first and the last.</summary>
        public static void TunnelStoreys(double tunnelFloor, double tunnelCeiling, double baseHeight, double storey, out int first, out int last)
        {
            first = (int)Math.Floor((tunnelFloor + BeamsInTheFloor - baseHeight) / storey + 1e-6);
            last = (int)Math.Ceiling((tunnelCeiling - baseHeight) / storey - 1e-6) - 1;
        }

        /// <summary>
        /// A block a tunnel is cut through is this wide across the tunnel at the least: a floor plan keeps its stair and its lift
        /// about the middle of the block (ApartmentLayout's spine), and in a shallower block the tunnel's band reached them
        /// (a block 25 m deep had its lift shaft in the cars' way; MonorailTunnelTests holds that none has).
        /// </summary>
        public const double LeastAcrossATunnel = 34.0;

        /// <summary>A building the line goes OVER stands this far under the beams' undersides at the most, and is no lower than the second.</summary>
        public const double UnderTheBeams = 1.6, LeastUnderTheLine = 5.0;

        /// <summary>
        /// Whether the line runs through the buildings over this ground, and between what heights its tunnel is there: the lowest of
        /// its floor and the highest of its ceiling along the stretches that reach the ground.
        /// </summary>
        public bool GoesThrough(IList<Vec2> poly, out double tunnelFloor, out double tunnelCeiling)
        {
            tunnelFloor = double.MaxValue;
            tunnelCeiling = double.MinValue;
            Strips();
            if (_inside.Count == 0)
            {
                return false;
            }
            bool through = false;
            Bounds(poly, out double x0, out double y0, out double x1, out double y1);
            for (int cx = (int)Math.Floor(x0 / StripCell); cx <= (int)Math.Floor(x1 / StripCell); cx++)
            {
                for (int cy = (int)Math.Floor(y0 / StripCell); cy <= (int)Math.Floor(y1 / StripCell); cy++)
                {
                    if (!_inside.TryGetValue(Key(cx, cy), out List<(int Line, int Index)> list))
                    {
                        continue;
                    }
                    foreach ((int l, int i) in list)
                    {
                        if (!PlanMath.PolygonsIntersect(poly, StripUnder(Lines[l], i, out _, out _, out _)))
                        {
                            continue;
                        }
                        through = true;
                        MonorailLine line = Lines[l];
                        for (int k = i; k <= Math.Min(line.P.Length - 1, i + StripStride); k++)
                        {
                            tunnelFloor = Math.Min(tunnelFloor, line.Top[k] - BeamDepth - TunnelUnder);
                            tunnelCeiling = Math.Max(tunnelCeiling, line.Top[k] + TunnelOver);
                        }
                    }
                }
            }
            return through;
        }

        /// <summary>
        /// Half the width of the line's tunnel through a building: out to the cars' sides (a car is 3.6 m wide over its beam) and a
        /// little more.
        /// </summary>
        public const double CarHalf = 1.8, TunnelSide = 0.4;

        /// <summary>
        /// THE LINE'S TUNNEL THROUGH A RECTANGLE OF GROUND (a lot's, a building's footprint), in the rectangle's own frame: its
        /// middle at (<paramref name="cx"/>, <paramref name="cz"/>), its +X the world direction (<paramref name="axisX"/>,
        /// <paramref name="axisZ"/>) and its +Z that turned a quarter counter-clockwise, as a building's. False where the line does
        /// not run through the buildings over it.
        /// </summary>
        public bool TunnelThrough(double cx, double cz, double axisX, double axisZ, double halfWidth, double halfDepth, out Tunnel tunnel)
        {
            tunnel = default;
            Strips();
            if (_inside.Count == 0)
            {
                return false;
            }
            double reach = Math.Sqrt(halfWidth * halfWidth + halfDepth * halfDepth);
            double from = double.MaxValue, to = double.MinValue, floor = double.MaxValue, ceiling = double.MinValue, alongX = 0.0, alongZ = 0.0;
            int points = 0;
            var seen = new HashSet<(int, int)>();
            for (int gx = (int)Math.Floor((cx - reach) / StripCell); gx <= (int)Math.Floor((cx + reach) / StripCell); gx++)
            {
                for (int gy = (int)Math.Floor((cz - reach) / StripCell); gy <= (int)Math.Floor((cz + reach) / StripCell); gy++)
                {
                    if (!_inside.TryGetValue(Key(gx, gy), out List<(int Line, int Index)> list))
                    {
                        continue;
                    }
                    foreach ((int l, int i) in list)
                    {
                        if (!seen.Add((l, i)))
                        {
                            continue;
                        }
                        MonorailLine line = Lines[l];
                        for (int k = i; k <= Math.Min(line.P.Length - 1, i + StripStride); k++)
                        {
                            double dx = line.P[k].X - cx, dz = line.P[k].Y - cz;
                            double lx = dx * axisX + dz * axisZ, lz = -dx * axisZ + dz * axisX;
                            double half = line.Out(line.S[k]) + CarHalf + TunnelSide;
                            if (Math.Abs(lx) > halfWidth + half || Math.Abs(lz) > halfDepth + half)
                            {
                                continue;   // not over the rectangle, nor a tunnel's half width beside it
                            }
                            Vec2 way = (line.P[Math.Min(line.P.Length - 1, k + 1)] - line.P[Math.Max(0, k - 1)]).Normalized;
                            double wx = Math.Abs(way.X * axisX + way.Y * axisZ), wz = Math.Abs(-way.X * axisZ + way.Y * axisX);
                            alongX += wx;
                            alongZ += wz;
                            points++;
                            // (Across the line: by z where it runs along the rectangle's X, by x where along its Z; settled below.)
                            double across = wx >= wz ? lz : lx;
                            from = Math.Min(from, across - half);
                            to = Math.Max(to, across + half);
                            floor = Math.Min(floor, line.Top[k] - BeamDepth - TunnelUnder);
                            ceiling = Math.Max(ceiling, line.Top[k] + TunnelOver);
                        }
                    }
                }
            }
            if (points == 0)
            {
                return false;
            }
            bool x = alongX >= alongZ;
            double straight = (x ? alongX : alongZ) / points, halfAcross = x ? halfDepth : halfWidth;
            if (to < -halfAcross || from > halfAcross)
            {
                return false;   // beside the rectangle, not through it
            }
            tunnel = new Tunnel { AlongX = x, From = from, To = to, Floor = floor, Ceiling = ceiling, Skew = straight < 0.9995 };
            return true;
        }

        /// <summary>
        /// The line's tunnel through a rectangle (<see cref="TunnelThrough"/>): which way it runs (along the rectangle's X, or its
        /// Z), from where to where across that (its two sides, cars and all), and its floor and ceiling in the world's heights.
        /// <see cref="Skew"/>: the line does not run square to the rectangle (no tunnel can be cut for it).
        /// </summary>
        public struct Tunnel
        {
            public bool AlongX, Skew;
            public double From, To, Floor, Ceiling;
        }

        /// <summary>Whether all of one stretch of a line (from point <paramref name="i"/> on) runs through the buildings (MonorailLine.Inside).</summary>
        private static bool ThroughTheBuildings(MonorailLine line, int i)
        {
            if (line.Inside == null)
            {
                return false;
            }
            for (int k = i; k <= Math.Min(line.P.Length - 1, i + StripStride); k++)
            {
                if (!line.Inside[k])
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// The strip under one stretch of a line (from point <paramref name="i"/> on), as a rectangle; the stretch's two ends; and
        /// half its width there, with what a lot keeps off it.
        /// </summary>
        private static Vec2[] StripUnder(MonorailLine line, int i, out Vec2 a, out Vec2 b, out double half)
        {
            int to = Math.Min(line.P.Length - 1, i + StripStride);
            a = line.P[i];
            b = line.P[to];
            half = 0.0;
            for (int k = i; k <= to; k++)
            {
                half = Math.Max(half, line.Half != null ? line.Half[k] : StripHalf);
            }
            half += OffTheStrip;
            Vec2 along = (b - a).Normalized, across = along.Perp * half;
            // (Past the line's two ends the strip goes on a little: nothing is built up against the end of the track.)
            double before = i == 0 ? half + PastTheEnds : 0.5, after = to == line.P.Length - 1 ? half + PastTheEnds : 0.5;
            return new[] { a - along * before + across, a - along * before - across, b + along * after - across, b + along * after + across };
        }

        private static void Bounds(IList<Vec2> poly, out double x0, out double y0, out double x1, out double y1)
        {
            x0 = y0 = double.MaxValue;
            x1 = y1 = double.MinValue;
            foreach (Vec2 p in poly)
            {
                x0 = Math.Min(x0, p.X);
                y0 = Math.Min(y0, p.Y);
                x1 = Math.Max(x1, p.X);
                y1 = Math.Max(y1, p.Y);
            }
        }

        /// <summary>Whether the line's strip reaches onto this ground (a convex outline).</summary>
        public bool CrossesOnItsStrip(IList<Vec2> poly)
        {
            Bounds(poly, out double x0, out double y0, out double x1, out double y1);
            foreach ((int l, int i) in StripsNear(x0, y0, x1, y1))
            {
                if (PlanMath.PolygonsIntersect(poly, StripUnder(Lines[l], i, out _, out _, out _)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A cut takes nothing of a lot it reaches less than this far into, metres.</summary>
        private const double LeastCut = 0.02;

        /// <summary>
        /// A lot cut back from the line's strip, as a lot is from an expressway's deck (ExpresswayNetwork.CutBack): wherever the strip
        /// reaches into the lot, the lot is cut along that stretch of the line and keeps the side its middle is on. Where a cut takes
        /// the lot's street side (the strip lies between its street's pavement and it), the edge the cut makes is its front now: its
        /// door opens onto the strip (<paramref name="frontsTheStrip"/>); a cut through the back of a lot makes an edge that fronts
        /// nothing. False when nothing is left, or what is left no longer has a front. An untouched lot comes back as the very lists
        /// given.
        /// </summary>
        /// <param name="evenThrough">Cut the lot back where the line runs through the buildings too (a lot whose building cannot take the line: CityPlan.EmitLot).</param>
        public bool CutBack(List<Vec2> poly, List<bool> front, out List<Vec2> cutPoly, out List<bool> cutFront, out bool frontsTheStrip, bool evenThrough = false)
        {
            cutPoly = poly;
            cutFront = front;
            frontsTheStrip = false;
            if (!evenThrough && GoesThrough(poly))
            {
                return true;   // the line goes through what is built here: the lot is left whole
            }
            Bounds(poly, out double x0, out double y0, out double x1, out double y1);
            foreach ((int l, int i) in StripsNear(x0, y0, x1, y1, evenThrough))
            {
                Vec2[] strip = StripUnder(Lines[l], i, out Vec2 a, out Vec2 b, out double half);
                if (!PlanMath.PolygonsIntersect(cutPoly, strip))
                {
                    continue;
                }
                Vec2 normal = (b - a).Normalized.Perp;
                normal = Vec2.Dot(PlanMath.Centroid(cutPoly) - (a + b) * 0.5, normal) >= 0.0 ? normal : normal * -1.0;
                // (What only touches the strip, as every lot already cut along this very line does, is left as it is.)
                double deepest = 0.0;
                bool takesAFront = false;
                for (int k = 0; k < cutPoly.Count; k++)
                {
                    double h = Vec2.Dot(cutPoly[k] - a, normal) - half;
                    deepest = Math.Min(deepest, h);
                    if (h < -LeastCut && (cutFront[k] || cutFront[(k + cutPoly.Count - 1) % cutPoly.Count]))
                    {
                        takesAFront = true;
                    }
                }
                if (deepest > -LeastCut)
                {
                    continue;
                }
                if (ReferenceEquals(cutPoly, poly))
                {
                    cutPoly = new List<Vec2>(poly);
                    cutFront = new List<bool>(front);
                }
                ExpresswayNetwork.KeepBeyond(cutPoly, cutFront, a, normal, half, takesAFront);
                frontsTheStrip |= takesAFront;
                if (cutPoly.Count < 3)
                {
                    return false;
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
        private readonly Dictionary<long, List<Footing>> _footings = new Dictionary<long, List<Footing>>(PackedKeys.Same);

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
                    if (shape.HasLift[side])
                    {
                        // The shaft, and the apron before its doorway at the street.
                        double apron = shape.LiftApronLength[side] * 0.5;
                        AddFooting(new Footing
                        {
                            P = shape.At(shape.LiftAlong[side] - shape.LiftEnd(side) * apron, (side == 0 ? 1.0 : -1.0) * shape.ColumnOut[side]), Along = station.Along,
                            HalfAlong = StationShape.LiftOuterHalfLong + apron, HalfAcross = StationShape.LiftOuterHalf,
                        });
                    }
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
