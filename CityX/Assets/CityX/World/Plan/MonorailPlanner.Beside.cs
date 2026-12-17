using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    public static partial class MonorailPlanner
    {
        // ---- beside the streets, not down their middle ----
        //
        // Owner, 2026-12-04, with photos of Chongqing's Line 2: "I think the monorail cant just be in the center of a street below it with
        // supports going down into the street like that", "supports almost never go into the street they always have an efficient
        // placement. like along side the road, into sidewalks not fully blocking walkways".
        //
        // So the line runs along one side of each street on a strip of ground of its own, behind that side's pavement
        // (MonorailNetwork.StripHalf either side of its middle; the lots are cut back to the strip's far edge), on columns that stand
        // in the strip's middle. Through a corner it is on the corner's outside, or through the block inside it (MonorailLine.Corners);
        // between two corners that turn opposite ways it crosses the street, on frames that stand astride it. At a station the strip
        // is as wide as the platforms and the stairs beyond their ends, all of which stand on it.

        /// <summary>
        /// The line is held at the kerb this far either side of where an expressway has the ground its strip would be on, and comes
        /// back onto its strip over the second.
        /// </summary>
        public const double KerbHold = 6.0, KerbEase = 60.0;

        /// <summary>The line does not leave the kerb for a stretch of free ground shorter than this between two an expressway has; its ease on and off the strip is rounded over the second.</summary>
        private const double ShortestOnStrip = 160.0, KerbRound = 15.0;

        /// <summary>A station's strip is as wide as its platforms from this far past their ends (its stairs stand there), metres.</summary>
        public const double StationStairs = 20.0;

        /// <summary>Held at the kerb beside a station, the line comes onto the station's strip over this far.</summary>
        private const double StationOnto = 78.0;

        /// <summary>A column's middle stands this far in from the kerb, and it is this thick: a body passes behind it on a 3 m pavement.</summary>
        public const double ColumnIn = 1.2, ColumnSize = 1.2;

        /// <summary>A one-sided head reaches at most this far from its column to the further beam; past that the pier is a frame across the street.</summary>
        public const double MostReach = 8.6;

        /// <summary>A column stands this far from its place on the pavement at the most, where that place is not free.</summary>
        public const double FootSearch = 6.0;

        /// <summary>Nothing of the monorail stands nearer a junction's plate than this, along a street's pavement (StreetFurniture.CornerClear).</summary>
        public const double CornerClear = 8.0;

        /// <summary>Nothing of the monorail stands nearer the edge of an expressway's deck or ramp than this.</summary>
        public const double OffARamp = 1.5;

        /// <summary>A pier's head reaches this far past the beam it carries.</summary>
        public const double HeadPast = 0.9;

        /// <summary>One stretch in this many, from one station to the next, has its piers in steel.</summary>
        public const int SteelEvery = 3;

        /// <summary>No pier stands this near a station's platforms' ends: its own frames carry the beams there.</summary>
        public const double OffThePlatforms = 4.0;

        /// <summary>Metres of line it takes to move half a street sideways; how far either side of a corner and of a station the line holds its side.</summary>
        private const double SwitchPerSide = 50.0, SideEase = 50.0, StationSide = 70.0, StationHold = StationLength * 0.5 + StationStairs + 4.0, StationEase = 45.0;

        /// <summary>A corner sharper than this (the cosine of its turn) decides the line's side.</summary>
        private const double TurnCosine = 0.975;

        private struct SideKey
        {
            public double From, To, Side;
            public bool Station;

            /// <summary>A station that has free ground on this one side of its street only.</summary>
            public bool Fixed;
        }

        /// <summary>
        /// Moves the line, laid down the middle of its streets, to their sides (see above). <paramref name="nodeS"/> and the stations
        /// are given back as distances along the moved line.
        /// </summary>
        /// <summary>Half the carriageway under each point of the line (laid down its streets' middle), smoothed where one road gives way to another.</summary>
        private static double[] RoadHalves(CityPlanData data, List<RoadNode> route, MonorailLine line, double[] nodeS)
        {
            int n = line.P.Length;
            var raw = new double[n];
            int edge = 0;
            for (int i = 0; i < n; i++)
            {
                while (edge + 2 < route.Count && line.S[i] > nodeS[edge + 1]) edge++;
                raw[i] = CityPlan.HalfWidth(data.Config, EdgeBetween(route[edge], route[edge + 1]).Class);
            }
            var roadHalf = new double[n];
            const int Smooth = 8;
            for (int i = 0; i < n; i++)
            {
                double sum = 0.0;
                int count = 0;
                for (int k = Math.Max(0, i - Smooth); k <= Math.Min(n - 1, i + Smooth); k++)
                {
                    sum += raw[k];
                    count++;
                }
                roadHalf[i] = sum / count;
            }
            return roadHalf;
        }

        /// <summary>
        /// The roads by where they lie, in squares, but those the line itself runs along: laid once for a plan, to ask what OTHER
        /// street is near a point.
        /// </summary>
        private sealed class RoadGrid
        {
            private const double Cell = 96.0;
            private readonly Dictionary<long, List<EdgeGeometry>> _cells = new Dictionary<long, List<EdgeGeometry>>(PackedKeys.Same);
            private readonly double _pavement;

            public RoadGrid(CityPlanData data, HashSet<int> own)
            {
                _pavement = data.Config.SidewalkWidth;
                foreach (EdgeGeometry road in data.Geometry.Edges)
                {
                    if (road == null || own.Contains(road.Edge.Id))
                    {
                        continue;
                    }
                    double reach = road.HalfWidth + _pavement;
                    for (int x = Of(Math.Min(road.A.X, road.B.X) - reach); x <= Of(Math.Max(road.A.X, road.B.X) + reach); x++)
                    {
                        for (int y = Of(Math.Min(road.A.Y, road.B.Y) - reach); y <= Of(Math.Max(road.A.Y, road.B.Y) + reach); y++)
                        {
                            long key = ((long)x << 32) ^ (uint)y;
                            if (!_cells.TryGetValue(key, out List<EdgeGeometry> list)) _cells[key] = list = new List<EdgeGeometry>();
                            list.Add(road);
                        }
                    }
                }
            }

            private static int Of(double v) => (int)Math.Floor(v / Cell);

            /// <summary>
            /// Whether something <paramref name="radius"/> about a point has any of itself on a street: its carriageway or its
            /// pavements. With <paramref name="along"/>, only a street that runs much the way that does (a street beside the line: one
            /// that crosses it is passed over).
            /// </summary>
            public bool OnAStreet(Vec2 p, double radius, Vec2? along = null)
            {
                if (!_cells.TryGetValue(((long)Of(p.X) << 32) ^ (uint)Of(p.Y), out List<EdgeGeometry> near))
                {
                    return false;
                }
                foreach (EdgeGeometry road in near)
                {
                    if (along.HasValue && Math.Abs(Vec2.Dot(road.Dir, along.Value)) < BesideCosine)
                    {
                        continue;
                    }
                    if (PlanMath.DistanceToSegment(p, road.A, road.B, out _) < road.HalfWidth + _pavement + radius)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>A street within this (the cosine of 30 degrees) of the way the line runs is beside it; any other crosses it.</summary>
        private const double BesideCosine = 0.866;

        /// <summary>What stands on the line's strip keeps this far in from the strip's edges where it is asked whether a street has that ground.</summary>
        private const double InFromTheEdge = 1.5;

        /// <summary>
        /// How much of the ground a station <paramref name="s"/> along the line would stand on, on one side of its street
        /// (<paramref name="side"/>: +1 the left of the way the line runs), is taken: by an expressway (its decks over it, its ramps
        /// down onto it, the land its interchanges enclose) or by another street. In places a few metres apart along the station and
        /// its stairs.
        /// </summary>
        private static int StationGroundTaken(CityPlanData data, RoadGrid roads, MonorailLine line, double[] roadHalf, double s, double side, bool end,
            double from = -(StationLength * 0.5 + StationStairs), double to = StationLength * 0.5 + StationStairs)
        {
            double half = StationShape.StripHalf(end ? 0.0 : MonorailNetwork.BeamOut);
            int taken = 0;
            for (double along = from; along <= to + 1e-6; along += 6.0)
            {
                double at = Math.Min(line.Length, Math.Max(0.0, s + along));
                line.At(at, out Vec2 p, out Vec2 way, out _);
                Vec2 middle = p + way.Perp * (side * (roadHalf[line.IndexAt(at)] + data.Config.SidewalkWidth + half));
                if (data.Expressways.Covers(middle, half + OffARamp) || roads.OnAStreet(middle, half - InFromTheEdge))
                {
                    taken++;
                }
            }
            return taken;
        }

        /// <summary>
        /// The corners that decide which side of its streets the line is on: from where to where along the line each holds it, and
        /// on which side (+1 the left of the way the line runs). Through the block inside a corner the line is on the corner's inside;
        /// close round the junction, on its outside.
        /// </summary>
        private static List<(double From, double To, double Side)> CornerSides(List<RoadNode> route, double[] nodeS, double[] reach, bool[] through)
        {
            var corners = new List<(double, double, double)>();
            for (int i = 1; i + 1 < route.Count; i++)
            {
                Vec2 into = (route[i].P - route[i - 1].P).Normalized, out_ = (route[i + 1].P - route[i].P).Normalized;
                if (Vec2.Dot(into, out_) >= TurnCosine)
                {
                    continue;
                }
                double left = into.X * out_.Y - into.Y * out_.X;   // > 0: the line turns to its left
                double hold = reach[i] + 8.0, outside = left > 0.0 ? -1.0 : 1.0;
                corners.Add((nodeS[i] - hold, nodeS[i] + hold, through[i] ? -outside : outside));
            }
            return corners;
        }

        /// <summary>
        /// How poor a place for a station one side of its street is, <paramref name="s"/> along the line: by how much of its ground
        /// is taken (StationGroundTaken), by how high the beam is over that ground (its stairs are that long), by how far that ground
        /// is from the street's own level (a bank: whoever comes from the street climbs it too), and by a corner near it that has
        /// the line on the other side (it would have to come across in no distance).
        /// </summary>
        private static double StationSideCost(CityPlanData data, RoadGrid roads, List<(double From, double To, double Side)> corners, MonorailLine line,
            double[] roadHalf, double s, double side, bool end)
        {
            line.At(s, out Vec2 here, out Vec2 way, out double beam);
            double half = StationShape.StripHalf(end ? 0.0 : MonorailNetwork.BeamOut);
            Vec2 middle = here + way.Perp * (side * (roadHalf[line.IndexAt(s)] + data.Config.SidewalkWidth + half));
            double ground = data.Fields.Height(middle.X, middle.Y), street = data.Fields.Height(here.X, here.Y);
            double cost = 30.0 * StationGroundTaken(data, roads, line, roadHalf, s, side, end) + 1.5 * Math.Max(0.0, beam - ground - RailHeight) + Math.Abs(ground - street);
            // (Taken ground just past its stairs has the line at the kerb there: the further off, the gentler it comes onto the station's strip.)
            double past = StationLength * 0.5 + StationStairs;
            cost += 5.0 * (StationGroundTaken(data, roads, line, roadHalf, s, side, end, -past - StationOnto, -past - 6.0)
                + StationGroundTaken(data, roads, line, roadHalf, s, side, end, past + 6.0, past + StationOnto));
            foreach ((double from, double to, double held) in corners)
            {
                double apart = Math.Max(from - (s + StationHold), (s - StationHold) - to);
                if (held != side && apart < 2.0 * SwitchPerSide)
                {
                    cost += 40.0;
                }
            }
            return cost;
        }

        private static void RunBesideTheStreets(CityPlanData data, List<RoadNode> route, MonorailLine line, double[] nodeS,
            List<(double S, int Centre)> stations, double[] roadHalf, RoadGrid roads, List<(double From, double To, double Side)> corners)
        {
            int n = line.P.Length;
            PlanConfig config = data.Config;

            // Where the line's side is decided: each corner (its outside), each station (either side, the one that saves a crossing).
            var keys = new List<SideKey>();
            foreach ((double from, double to, double side) in corners)
            {
                keys.Add(new SideKey { From = from, To = to, Side = side });
            }
            for (int k = 0; k < stations.Count; k++)
            {
                // (Where one side of the street is the better ground for it, the station stands on that side.)
                double s = stations[k].S;
                bool end = k == 0 || k == stations.Count - 1;
                double left = StationSideCost(data, roads, corners, line, roadHalf, s, 1.0, end), right = StationSideCost(data, roads, corners, line, roadHalf, s, -1.0, end);
                bool oneSide = Math.Abs(left - right) > 1.0;
                keys.Add(new SideKey { From = s - StationHold, To = s + StationHold, Side = oneSide ? (left < right ? 1.0 : -1.0) : 0.0, Station = true, Fixed = oneSide });
            }
            keys.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From) : a.Station.CompareTo(b.Station));
            for (int k = 0; k < keys.Count; k++)
            {
                if (!keys[k].Station || keys[k].Fixed)
                {
                    continue;
                }
                double side = 0.0;
                for (int back = k - 1; back >= 0 && side == 0.0; back--) side = keys[back].Side;
                for (int on = k + 1; on < keys.Count && side == 0.0; on++) side = keys[on].Station ? 0.0 : keys[on].Side;
                SideKey key = keys[k];
                key.Side = side != 0.0 ? side : -1.0;
                keys[k] = key;
            }
            // Where two of them are too near each other for the line to cross between: a station takes the corner's side; of two corners
            // the second is passed down the middle of the street (its frames stand astride it).
            for (int k = 0; k + 1 < keys.Count; k++)
            {
                SideKey a = keys[k], b = keys[k + 1];
                if (Math.Abs(a.Side - b.Side) * SwitchPerSide <= b.From - a.To + 1e-6)
                {
                    continue;
                }
                if (b.Station && !b.Fixed)
                {
                    b.Side = a.Side != 0.0 ? a.Side : b.Side;
                    keys[k + 1] = b;
                }
                else if (b.Station)
                {
                    // (It has the one side to stand on: the line comes across to it as fast as it has to.)
                }
                else if (a.Station && !a.Fixed && (k == 0 || Math.Abs(keys[k - 1].Side - b.Side) * SwitchPerSide <= a.From - keys[k - 1].To + 1e-6))
                {
                    a.Side = b.Side;
                    keys[k] = a;
                }
                else
                {
                    b.Side = 0.0;
                    keys[k + 1] = b;
                }
            }

            // Which side the line is on at each of its points: its key's side within a key's stretch, the nearer key's between two;
            // then eased, so that it crosses its street over a train's length and more however close the keys are to each other
            // (three corners in a hundred metres are passed near the street's middle).
            var sideAt = new double[n];
            int at = 0;
            for (int i = 0; i < n; i++)
            {
                double s = line.S[i];
                if (keys.Count == 0)
                {
                    sideAt[i] = -1.0;
                    continue;
                }
                while (at + 1 < keys.Count && s > Math.Max(keys[at].To, (keys[at].To + keys[at + 1].From) * 0.5)) at++;
                sideAt[i] = keys[at].Side;
            }
            int window = (int)Math.Ceiling(SideEase / Step);
            for (int pass = 0; pass < 2; pass++)
            {
                var eased = new double[n];
                double sum = 0.0;
                for (int k = -window; k <= window; k++) sum += sideAt[Math.Min(n - 1, Math.Max(0, k))];
                for (int i = 0; i < n; i++)
                {
                    eased[i] = sum / (2 * window + 1);
                    sum += sideAt[Math.Min(n - 1, i + window + 1)] - sideAt[Math.Max(0, i - window)];
                }
                sideAt = eased;
            }
            // A station is wholly on one side (its platform stands against that side's fronts): the side the line is nearer there,
            // held along its platforms and eased back to the line's own over a train's length either way.
            foreach ((double s, int _) in stations)
            {
                double whole = sideAt[line.IndexAt(s)] >= 0.0 ? 1.0 : -1.0;
                for (int i = 0; i < n; i++)
                {
                    double away = Math.Abs(line.S[i] - s) - (StationLength * 0.5 + StationStairs);
                    if (away >= StationSide)
                    {
                        continue;
                    }
                    double t = Math.Min(1.0, Math.Max(0.0, away / StationSide)), keep = t * t * (3.0 - 2.0 * t);
                    sideAt[i] = whole + (sideAt[i] - whole) * keep;
                }
            }

            // Half the width of the line's own strip: wider through a station, eased in and out of it.
            double HalfAt(int i)
            {
                double s = line.S[i];
                for (int k = 0; k < stations.Count; k++)
                {
                    double away = Math.Abs(s - stations[k].S) - (StationLength * 0.5 + StationStairs);
                    if (away >= StationEase)
                    {
                        continue;
                    }
                    double wide = StationShape.StripHalf(k == 0 || k == stations.Count - 1 ? 0.0 : MonorailNetwork.BeamOut);
                    double t = Math.Min(1.0, Math.Max(0.0, away / StationEase));
                    return wide + (MonorailNetwork.StripHalf - wide) * (t * t * (3.0 - 2.0 * t));
                }
                return MonorailNetwork.StripHalf;
            }

            // Where an expressway has the ground behind the pavement (a deck over it, a ramp coming down beside the street), or another
            // street runs there, the line
            // keeps to the kerb for as long as that lasts: over the outer lanes, its columns on the pavement, as it was before it had
            // a strip of its own. 1: on its strip; 0: over the kerb; eased from the one to the other.
            var onStrip = new double[n];
            var taken = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Vec2 along = (line.P[Math.Min(n - 1, i + 1)] - line.P[Math.Max(0, i - 1)]).Normalized;
                double wide = HalfAt(i);
                Vec2 strip = line.P[i] + along.Perp * ((sideAt[i] >= 0.0 ? 1.0 : -1.0) * (roadHalf[i] + config.SidewalkWidth + wide));
                // (Or another street has it: a block too thin to hold the strip, between this street and one beside it.)
                taken[i] = data.Expressways.Covers(strip, wide + OffARamp) || roads.OnAStreet(strip, wide - InFromTheEdge, along);
            }
            // (A short stretch of free ground between two that are taken is not worth leaving the kerb for, unless a station stands on it.)
            for (int i = 1; i < n; i++)
            {
                if (!taken[i - 1] || taken[i])
                {
                    continue;
                }
                int to = i;
                while (to < n && !taken[to]) to++;
                bool station = false;
                foreach ((double s, int _) in stations)
                {
                    station |= s > line.S[i] - StationHold && s < line.S[Math.Min(n - 1, to)] + StationHold;
                }
                if (to < n && !station && line.S[to] - line.S[i] < ShortestOnStrip)
                {
                    for (int k = i; k < to; k++) taken[k] = true;
                }
                i = to;
            }
            // (How far along the line each point is from ground that is taken: held at the kerb so far, then eased onto the strip.)
            var free = new double[n];
            double last = double.MaxValue;
            for (int i = 0; i < n; i++)
            {
                last = taken[i] ? 0.0 : last == double.MaxValue ? last : last + (line.S[i] - line.S[Math.Max(0, i - 1)]);
                free[i] = last;
            }
            last = double.MaxValue;
            for (int i = n - 1; i >= 0; i--)
            {
                last = taken[i] ? 0.0 : last == double.MaxValue ? last : last + (line.S[Math.Min(n - 1, i + 1)] - line.S[i]);
                free[i] = Math.Min(free[i], last);
            }
            for (int i = 0; i < n; i++)
            {
                double t = Math.Min(1.0, Math.Max(0.0, (free[i] - KerbHold) / KerbEase));
                onStrip[i] = t * t * (3.0 - 2.0 * t);
            }
            // (Halfway between two taken stretches that ease has a corner in it: rounded.)
            int round = (int)Math.Ceiling(KerbRound / Step);
            for (int pass = 0; pass < 2; pass++)
            {
                var eased = new double[n];
                for (int i = 0; i < n; i++)
                {
                    double sum = 0.0;
                    for (int k = i - round; k <= i + round; k++) sum += onStrip[Math.Min(n - 1, Math.Max(0, k))];
                    eased[i] = sum / (2 * round + 1);
                }
                onStrip = eased;
            }
            // A station whose own ground is free stands wholly on it, however near the taken ground begins beyond its stairs.
            foreach ((double s, int _) in stations)
            {
                bool freeGround = true;
                for (int i = 0; i < n && freeGround; i++)
                {
                    freeGround &= Math.Abs(line.S[i] - s) > StationLength * 0.5 + StationStairs || !taken[i];
                }
                for (int i = 0; i < n && freeGround; i++)
                {
                    double away = Math.Abs(line.S[i] - s) - (StationLength * 0.5 + StationStairs);
                    if (away < StationOnto)
                    {
                        double t = Math.Min(1.0, Math.Max(0.0, 1.0 - away / StationOnto));
                        onStrip[i] = Math.Max(onStrip[i], t * t * (3.0 - 2.0 * t));
                    }
                }
            }

            var moved = new Vec2[n];
            var off = new double[n];
            var half = new double[n];
            var movedS = new double[n];
            for (int i = 0; i < n; i++)
            {
                Vec2 along = (line.P[Math.Min(n - 1, i + 1)] - line.P[Math.Max(0, i - 1)]).Normalized;
                // How far from the street's middle: behind the pavement, in the middle of its strip; or, held at the kerb, its
                // outer beam over the kerb.
                half[i] = HalfAt(i);
                double strip = roadHalf[i] + config.SidewalkWidth + half[i], kerb = Math.Max(0.0, roadHalf[i] - MonorailNetwork.BeamOut);
                off[i] = sideAt[i] * (kerb + (strip - kerb) * onStrip[i]);
                moved[i] = line.P[i] + along.Perp * off[i];
                movedS[i] = i == 0 ? 0.0 : movedS[i - 1] + (moved[i] - moved[i - 1]).Length;
            }

            // A distance along the old line as one along the moved line.
            double[] oldS = line.S;
            double Moved(double s)
            {
                int lo = 0, hi = n - 1;
                if (s <= 0.0) return 0.0;
                if (s >= oldS[hi]) return movedS[hi];
                while (hi - lo > 1)
                {
                    int mid = (lo + hi) >> 1;
                    if (oldS[mid] <= s) lo = mid; else hi = mid;
                }
                double f = (s - oldS[lo]) / Math.Max(1e-9, oldS[lo + 1] - oldS[lo]);
                return movedS[lo] + (movedS[lo + 1] - movedS[lo]) * f;
            }
            for (int i = 0; i < nodeS.Length; i++) nodeS[i] = Moved(nodeS[i]);
            for (int i = 0; i < stations.Count; i++) stations[i] = (Moved(stations[i].S), stations[i].Centre);

            // The moved line as points a step apart again.
            double length = movedS[n - 1];
            int count2 = Math.Max(2, (int)Math.Ceiling(length / Step) + 1);
            double each = length / (count2 - 1);
            line.P = new Vec2[count2];
            line.S = new double[count2];
            line.Top = new double[count2];
            line.Off = new double[count2];
            line.Half = new double[count2];
            line.RoadHalf = new double[count2];
            int seg = 0;
            for (int i = 0; i < count2; i++)
            {
                double s = Math.Min(length, i * each);
                while (seg + 2 < n && movedS[seg + 1] < s) seg++;
                double f = Math.Min(1.0, Math.Max(0.0, (s - movedS[seg]) / Math.Max(1e-9, movedS[seg + 1] - movedS[seg])));
                line.P[i] = moved[seg] + (moved[seg + 1] - moved[seg]) * f;
                line.S[i] = i == 0 ? 0.0 : line.S[i - 1] + (line.P[i] - line.P[i - 1]).Length;
                line.Off[i] = off[seg] + (off[seg + 1] - off[seg]) * f;
                line.Half[i] = half[seg] + (half[seg + 1] - half[seg]) * f;
                line.RoadHalf[i] = roadHalf[seg] + (roadHalf[seg + 1] - roadHalf[seg]) * f;
            }
            // (The step-apart points' own lengths differ from the fine ones by a hair: everything said in distances is scaled to them.)
            double scale = line.Length / Math.Max(1e-9, length);
            for (int i = 0; i < nodeS.Length; i++) nodeS[i] *= scale;
            for (int i = 0; i < stations.Count; i++) stations[i] = (stations[i].S * scale, stations[i].Centre);
        }

        // ---- piers ----

        /// <summary>Whether a column standing at <paramref name="p"/>, so thick about its middle, has any of itself on a carriageway: a road's or a junction's.</summary>
        public static bool OnACarriageway(PlanWorld world, Vec2 p, double radius)
        {
            foreach (int id in world.EdgesIn(PlanWorld.ChunkOf(p.X), PlanWorld.ChunkOf(p.Y)))
            {
                EdgeGeometry road = world.Geometry.Edges[id];
                if (road != null && PlanMath.DistanceToSegment(p, road.A, road.B, out _) < road.HalfWidth + radius)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Whether something so thick about its middle can stand at <paramref name="p"/>: on a street's pavement, none of it on a
        /// carriageway, and not at a corner, where the kerb comes round and the signals and the signs stand (what stands along a
        /// pavement keeps <see cref="CornerClear"/> off the junction's plate: StreetFurniture.CornerClear is the same).
        /// </summary>
        public static bool FreeGround(PlanWorld world, Vec2 p, double radius)
        {
            // (Nor under an expressway's deck, or where a ramp of it comes down to the street.)
            if (world.Data.Expressways.Covers(p, radius + OffARamp))
            {
                return false;
            }
            double pavement = world.Data.Config.SidewalkWidth;
            int cx = PlanWorld.ChunkOf(p.X), cy = PlanWorld.ChunkOf(p.Y);
            bool onAPavement = false;
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                for (int y = cy - 1; y <= cy + 1; y++)
                {
                    foreach (int id in world.EdgesIn(x, y))
                    {
                        EdgeGeometry road = world.Geometry.Edges[id];
                        if (road == null)
                        {
                            continue;
                        }
                        double from = PlanMath.DistanceToSegment(p, road.A, road.B, out double t);
                        if (from < road.HalfWidth + radius)
                        {
                            return false;
                        }
                        if (from >= road.HalfWidth + pavement + radius)
                        {
                            continue;
                        }
                        double along = t * road.Length;
                        if (along < road.TrimA + CornerClear + radius || along > road.Length - road.TrimB - CornerClear - radius)
                        {
                            return false;
                        }
                        onAPavement |= from <= road.HalfWidth + pavement - radius + 0.1;
                    }
                }
            }
            return onAPavement;
        }

        /// <summary>
        /// Whether something so thick about its middle at <paramref name="p"/> stands on a block's own ground: off every street, its
        /// carriageway and its pavements, and not under an expressway. Where the line goes through a block, its columns stand so.
        /// </summary>
        public static bool OwnGround(PlanWorld world, Vec2 p, double radius)
        {
            if (world.Data.Expressways.Covers(p, radius + OffARamp))
            {
                return false;
            }
            double pavement = world.Data.Config.SidewalkWidth;
            int cx = PlanWorld.ChunkOf(p.X), cy = PlanWorld.ChunkOf(p.Y);
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                for (int y = cy - 1; y <= cy + 1; y++)
                {
                    foreach (int id in world.EdgesIn(x, y))
                    {
                        EdgeGeometry road = world.Geometry.Edges[id];
                        if (road != null && PlanMath.DistanceToSegment(p, road.A, road.B, out _) < road.HalfWidth + pavement + radius)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// The piers: one about every <see cref="PierSpan"/>, each on a pavement (a column beside the line with a head out under the
        /// beams) or, where neither pavement is near enough, a frame astride the street. None in a junction, under a deck, in a
        /// building, or where a station's stairs come down.
        /// </summary>
        private static void Piers(PlanWorld world, CityPlanData data, MonorailNetwork network, MonorailLine line)
        {
            MonorailPier At(double s)
            {
                // (Under a station its own frames carry the beams.) Every third stretch from one station to the next is built in steel.
                int stretch = 0;
                foreach (MonorailStation station in network.Stations)
                {
                    if (Math.Abs(s - station.S) < StationLength * 0.5 + OffThePlatforms) return null;
                    stretch += station.S < s ? 1 : 0;
                }
                bool steel = (stretch + Math.Abs(world.Seed % SteelEvery)) % SteelEvery == 0;
                line.At(s, out Vec2 p, out Vec2 along, out double top);
                if (!double.IsNaN(data.Expressways.DeckOver(p, 2.5, out _)))
                {
                    return null;
                }
                line.StreetAt(s, out double off, out double roadHalf);
                double out_ = line.Out(s);

                // Where a column stands: on its pavement a little in from the kerb, or the nearest free ground to that (through a corner
                // the pavement lies further out than along the street; over a corner's pavement the column is under the beams themselves).
                double Stand(double wanted, double from, double to, out double ground)
                {
                    for (double shift = 0.0; shift <= FootSearch; shift += 0.6)
                    {
                        for (int way = 1; way >= (shift > 0.0 ? -1 : 1); way -= 2)
                        {
                            double feet = wanted + way * shift * Math.Sign(wanted);
                            Vec2 foot = p + along.Perp * feet;
                            if (feet >= from && feet <= to && world.BuildingAt(foot.X, foot.Y, ColumnSize * 0.5 + 0.2) < 0
                                && double.IsNaN(data.Expressways.DeckOver(foot, 2.0, out _)) && FreeGround(world, foot, ColumnSize * 0.5 + 0.15))
                            {
                                ground = world.GroundHeight(foot.X, foot.Y);
                                return feet;
                            }
                        }
                    }
                    ground = 0.0;
                    return double.NaN;
                }

                // Where the line has left its street (through a block, over the strip the lots keep clear of): one column under its
                // middle, a head either way under the two beams.
                if (OwnGround(world, p, ColumnSize * 0.5 + 0.15) && world.BuildingAt(p.X, p.Y, ColumnSize * 0.5 + 0.2) < 0)
                {
                    return new MonorailPier
                    {
                        Line = line.Id, S = s, Steel = steel, P = p, Along = along, Underside = top - MonorailNetwork.BeamDepth, Ground = world.GroundHeight(p.X, p.Y), Out = out_,
                        Feet = new[] { 0.0 }, FeetGround = new[] { world.GroundHeight(p.X, p.Y) }, HeadFrom = -out_ - HeadPast, HeadTo = out_ + HeadPast,
                    };
                }

                double left = roadHalf + ColumnIn - off, right = -(roadHalf + ColumnIn) - off, reach = MostReach - out_;
                double near = Math.Abs(left) <= Math.Abs(right) ? left : right;
                double[] feet = null, grounds = null;
                if (Math.Abs(near) <= reach)
                {
                    // One column, its head out under the beams.
                    double one = Stand(near, -reach, reach, out double ground);
                    if (!double.IsNaN(one))
                    {
                        feet = new[] { one };
                        grounds = new[] { ground };
                    }
                }
                if (feet == null)
                {
                    // A frame astride the street: a column on each pavement.
                    double a = Stand(right, right - FootSearch, Math.Min(right + FootSearch, -out_), out double groundA);
                    double b = Stand(left, Math.Max(left - FootSearch, out_), left + FootSearch, out double groundB);
                    if (!double.IsNaN(a) && !double.IsNaN(b))
                    {
                        feet = new[] { a, b };
                        grounds = new[] { groundA, groundB };
                    }
                }
                if (feet == null)
                {
                    return null;
                }
                return new MonorailPier
                {
                    Line = line.Id, S = s, Steel = steel, P = p, Along = along, Underside = top - MonorailNetwork.BeamDepth, Ground = world.GroundHeight(p.X, p.Y), Out = out_,
                    Feet = feet, FeetGround = grounds,
                    HeadFrom = Math.Min(feet[0], -out_ - HeadPast), HeadTo = Math.Max(feet[feet.Length - 1], out_ + HeadPast),
                };
            }

            int first = network.Piers.Count;
            double last = -PierSpan * 0.5;
            while (true)
            {
                // The next pier a span on. Where something is in the way there (a side street, a deck, a stair): one just before it, so what
                // spans it is as short as can be; else as soon after as there is a place, however long the span that makes.
                double want = last + PierSpan;
                MonorailPier placed = want <= line.Length ? At(want) : null;
                double placedAt = want;
                for (double s = want - Step; s >= last + PierSpan * 0.5 && placed == null && want <= line.Length; s -= Step)
                {
                    placed = At(s);
                    placedAt = s;
                }
                for (double s = want + Step; s <= line.Length && placed == null; s += Step)
                {
                    placed = At(s);
                    placedAt = s;
                }
                if (placed == null)
                {
                    break;
                }
                network.Piers.Add(placed);
                last = placedAt;
            }

            // The spans too long for a beam alone hang from an arch (not across a station, whose own frames carry the beams, nor where
            // the two beams are one: the arch stands between them).
            for (int i = first + 1; i < network.Piers.Count; i++)
            {
                double a = network.Piers[i - 1].S, b = network.Piers[i].S;
                bool station = false;
                foreach (MonorailStation at in network.Stations)
                {
                    station |= at.S > a && at.S < b;
                }
                if (b - a > MonorailNetwork.ArchFrom && !station && line.Out(a) > MonorailNetwork.BeamOut - 0.01 && line.Out(b) > MonorailNetwork.BeamOut - 0.01)
                {
                    line.Arches.Add((a, b));
                }
            }
        }
    }
}
