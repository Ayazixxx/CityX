using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>
    /// Lays the region's monorail over the finished streets (docs/LAYERED_CITY_PLAN.md; owner, 2026-11-30: "there should be atleast one
    /// connecting districts ... il let you figure it out", "players should be able to walk on it", "the trains should just run"):
    ///
    ///  * THE LINE runs from one district centre to the next through all of them, the shortest way round, ALONG THE STREETS: over the
    ///    middle of the widest roads that lead there, turning as seldom as it can (a monorail does not weave), its corners rounded.
    ///  * HEIGHT. The top of its beam stands <see cref="RailHeight"/> over the street: over the footbridges of the first storey and the
    ///    lamps, under the footbridges of the fourth. Where an expressway's deck crosses the street it climbs over the deck, and it never
    ///    climbs or falls steeper than <see cref="MaxGrade"/>; through a station it is level.
    ///  * STATIONS at every district centre, at both ends, and between them about every <see cref="StationSpacing"/>, each moved along
    ///    the line to the straightest stretch near by, clear of junctions and of expressways.
    ///  * PIERS on the street's centreline every <see cref="PierSpan"/>, none in a junction (the beam spans it) nor under a deck.
    ///
    /// Pure and deterministic like the rest of the plan: no trigonometry (corners are rounded with parabolas), choices by cost alone, ties
    /// by the roads' own numbers.
    /// </summary>
    public static partial class MonorailPlanner
    {
        /// <summary>The top of the beam over the street, and over an expressway's deck where it crosses one.</summary>
        public const double RailHeight = 15.0, OverDeck = 8.5;

        /// <summary>
        /// The steepest the beam climbs. Twice what a real straddle monorail takes (Chongqing's: 5 to 6 in 100): this city's streets climb
        /// three in ten in places, and a beam held to five in a hundred stood seventy metres over the valleys' streets, stations and all.
        /// </summary>
        public const double MaxGrade = 0.10;

        /// <summary>The line's points are this far apart.</summary>
        public const double Step = 3.0;

        /// <summary>A corner's curve begins at most this far back from it.</summary>
        public const double CornerReach = 30.0;

        /// <summary>
        /// A corner the line takes through the block inside it: its curve begins this far back from the junction (the middle of that
        /// curve has seven tenths of this for its radius). Only a corner this far from the corners before and after it (and from the
        /// line's ends) is taken so: between two such there is room for the line to cross its street and for a station on the straight.
        /// </summary>
        public const double ThroughReach = 135.0, ThroughApart = 400.0;

        /// <summary>Only a corner that turns more than this (the cosine of its turn: 45 degrees) is taken through its block.</summary>
        public const double ThroughCosine = 0.7071;

        /// <summary>Piers this far apart, and the longest span where a junction or a deck is in the way.</summary>
        public const double PierSpan = 24.0, LongestSpan = 54.0;

        /// <summary>Stations about this far apart; a station's platforms this long, and the beam level for this far through it.</summary>
        public const double StationSpacing = 850.0, StationLength = 56.0, StationLevel = 76.0;

        /// <summary>A station is moved up to this far along the line to a better place.</summary>
        public const double StationSlide = 230.0;

        /// <summary>A station that finds no ground of its own within that is slid up to this many times as far.</summary>
        public const double FurtherSlide = 2.5;

        /// <summary>How much dearer a metre of a lesser road is than a metre of boulevard, and what a right-angle turn costs, in metres.</summary>
        private const double ArterialCost = 1.3, StreetCost = 2.4, TurnCost = 110.0, UsedCost = 4.0;

        /// <summary>
        /// The monorail of a world: its line and stations as the plan laid them (<see cref="LayLine"/>, before the lots were cut), and
        /// the piers that carry it, which stand among the finished streets and buildings.
        /// </summary>
        public static MonorailNetwork Plan(PlanWorld world)
        {
            MonorailNetwork laid = world.Data.Monorail ?? LayLine(world.Data);
            var network = new MonorailNetwork();
            foreach (MonorailLine line in laid.Lines)
            {
                network.Lines.Add(line.Copy());
            }
            network.Stations.AddRange(laid.Stations);
            foreach (MonorailLine line in network.Lines)
            {
                Piers(world, world.Data, network, line);
            }
            network.Index(world);
            return network;
        }

        /// <summary>
        /// The line and its stations, from the roads, the expressways and the graded ground alone: laid before the lots are cut
        /// (CityPlan.Generate keeps it in the plan's data), so what is built along it can know where it is.
        /// </summary>
        public static MonorailNetwork LayLine(CityPlanData data)
        {
            var network = new MonorailNetwork();
            List<Vec2> centres = data.Centres;
            if (centres == null || centres.Count < 2 || data.Nodes == null || data.Nodes.Count < 2)
            {
                return network;
            }

            // The junctions the line passes, in order, and which of them are district centres.
            int[] order = Order(centres);
            var route = new List<RoadNode>();
            var centreAt = new List<(int Index, int Centre)>();
            var used = new HashSet<int>();
            RoadNode from = RouteFinder.Nearest(data, centres[order[0]]);
            if (from == null)
            {
                return network;
            }
            route.Add(from);
            centreAt.Add((0, order[0]));
            RoadEdge arrivedBy = null;
            for (int k = 1; k < order.Length; k++)
            {
                RoadNode to = RouteFinder.Nearest(data, centres[order[k]]);
                if (to == null || to == from)
                {
                    continue;
                }
                List<RoadNode> leg = Route(from, to, arrivedBy, used);
                if (leg == null)
                {
                    continue;
                }
                for (int i = 1; i < leg.Count; i++)
                {
                    RoadEdge edge = EdgeBetween(leg[i - 1], leg[i]);
                    used.Add(edge.Id);
                    arrivedBy = edge;
                    route.Add(leg[i]);
                }
                centreAt.Add((route.Count - 1, order[k]));
                from = to;
            }
            if (route.Count < 2)
            {
                return network;
            }

            var line = new MonorailLine { Id = 0 };
            double[] nodeS = Lay(route, line, out double[] reach, out bool[] through);
            int n = line.P.Length;

            // Stations: the centres, then as many between each two as keep them about a station's spacing apart; each slid to a good place.
            var stationS = new List<(double S, int Centre)>();
            double endInset = StationLength * 0.5 + 12.0;
            for (int c = 0; c < centreAt.Count; c++)
            {
                double s = Math.Min(line.Length - endInset, Math.Max(endInset, nodeS[centreAt[c].Index]));
                if (c > 0)
                {
                    double before = stationS[stationS.Count - 1].S, gap = s - before;
                    int between = (int)Math.Floor(gap / StationSpacing + 0.5) - 1;
                    for (int j = 1; j <= between; j++)
                    {
                        stationS.Add((before + gap * j / (between + 1), -1));
                    }
                }
                stationS.Add((s, centreAt[c].Centre));
            }
            // (How high the beam would be with no station on it: a station is put where that is nearest the street.)
            Heights(data, line, new List<(double, int)>());
            var junctions = new List<(double S, double Half)>();
            for (int i = 0; i < route.Count; i++)
            {
                junctions.Add((nodeS[i], JunctionHalf(data.Config, route[i])));
            }
            // (No station on a curve through a block: its platforms stand along a street.)
            var curves = new List<(double S, double Half)>();
            for (int i = 0; i < route.Count; i++)
            {
                if (through[i]) curves.Add((nodeS[i], reach[i] + StationLength * 0.5 + 20.0));
            }
            double[] roadHalf = RoadHalves(data, route, line, nodeS);
            List<(double From, double To, double Side)> corners = CornerSides(route, nodeS, reach, through);
            var roads = new RoadGrid(data, used);
            for (int i = 0; i < stationS.Count; i++)
            {
                bool end = i == 0 || i == stationS.Count - 1;
                double lo = i == 0 ? endInset : stationS[i - 1].S + StationLength * 2.0, hi = i == stationS.Count - 1 ? line.Length - endInset : stationS[i + 1].S - StationLength * 2.0;
                double s = Slide(data, roads, corners, line, junctions, curves, roadHalf, end, stationS[i].S, lo, hi);
                stationS[i] = (s, stationS[i].Centre);
            }
            // A station that has found no ground of its own on either side of its street (an interchange has it all, for as far as
            // the station could be slid) is not built: the walk to the next one is that much longer, and a centre it was to serve is
            // served by the next along the line. (An end station that is not built leaves the line that much shorter.)
            // Nor one that would stand too high over its ground: where the line has to clear an interchange's top deck and cannot come
            // down in the distance, a station was 48 m up, eleven flights of stairs (owner, 2026-12-04, of the stations' stairs:
            // "make sure the staircases are all traversable").
            for (int i = stationS.Count - 1; i >= 0 && stationS.Count > 2; i--)
            {
                bool atAnEnd = i == 0 || i == stationS.Count - 1;
                bool noGround = StationGroundTaken(data, roads, line, roadHalf, stationS[i].S, 1.0, atAnEnd) > 0
                    && StationGroundTaken(data, roads, line, roadHalf, stationS[i].S, -1.0, atAnEnd) > 0;
                if (noGround || StationHeight(data, line, roadHalf, stationS[i].S, atAnEnd) > MostStationHeight)
                {
                    stationS.RemoveAt(i);
                }
            }

            // Laid down the middle of its streets so far: now to their sides (MonorailPlanner.Beside.cs).
            RunBesideTheStreets(data, route, line, nodeS, stationS, roadHalf, roads, corners);
            for (int i = 1; i + 1 < route.Count; i++)
            {
                if (Vec2.Dot((route[i].P - route[i - 1].P).Normalized, (route[i + 1].P - route[i].P).Normalized) < TurnCosine)
                {
                    line.Corners.Add((nodeS[i], reach[i], through[i]));
                }
            }

            Heights(data, line, stationS);
            ThreadThroughTheBlocks(route, line, nodeS, junctions, through, stationS);

            // One beam through each end station, where a train turns back; two from just past its platforms.
            const double PastThePlatforms = 4.0;
            line.SingleUntil = stationS[0].S + StationLength * 0.5 + PastThePlatforms;
            line.SingleFrom = stationS[stationS.Count - 1].S - StationLength * 0.5 - PastThePlatforms;

            for (int i = 0; i < stationS.Count; i++)
            {
                line.At(stationS[i].S, out Vec2 p, out Vec2 along, out double top);
                line.StreetAt(stationS[i].S, out double off, out double streetHalf);
                var station = new MonorailStation
                {
                    Off = off, RoadHalf = streetHalf,
                    Id = network.Stations.Count, Line = 0, S = stationS[i].S, P = p, Along = along, Top = top, Ground = data.Fields.Height(p.X, p.Y),
                    Centre = stationS[i].Centre, End = i == 0 || i == stationS.Count - 1, BeamOut = line.Out(stationS[i].S),
                };
                line.Stations.Add(station.Id);
                network.Stations.Add(station);
            }
            TrimToItsEndStations(line, network.Stations, endInset);
            network.Lines.Add(line);
            return network;
        }

        /// <summary>
        /// Through the buildings (MonorailLine.Inside), a block's face at a time: the share of the faces the line goes through, the
        /// shortest face worth it, and how far from a station's middle a face must end.
        /// </summary>
        public const double InsideShare = 0.4, ShortestInside = 40.0, InsideOffAStation = StationLength * 0.5 + StationStairs + 30.0;

        private const uint InsideSalt = 0x696E7369U;   // "insi"

        /// <summary>
        /// WHERE THE LINE GOES THROUGH THE BUILDINGS (the owner, 2026-12-05: "i want to make it go through the buildings we have"). A
        /// block's face at a time, from one junction of the line's street to the next: the line keeps no strip there, the lots
        /// stand whole to the pavement, and the line runs through the row of their buildings where its strip would have been. Only a
        /// face the line runs straight along on its strip (not at a kerb, not through a station's wider ground, not on a curve
        /// through a corner's block), long enough, clear of every station; and of those a share, by the street's own number.
        /// </summary>
        private static void ThreadThroughTheBlocks(List<RoadNode> route, MonorailLine line, double[] nodeS, List<(double S, double Half)> junctions, bool[] through,
            List<(double S, int Centre)> stations)
        {
            var inside = new bool[line.P.Length];
            bool any = false;
            for (int k = 0; k + 1 < route.Count; k++)
            {
                if (through[k] || through[k + 1])
                {
                    continue;
                }
                double from = nodeS[k] + junctions[k].Half, to = nodeS[k + 1] - junctions[k + 1].Half;
                if (to - from < ShortestInside)
                {
                    continue;
                }
                bool clear = true;
                foreach ((double s, int _) in stations)
                {
                    clear &= s < from - InsideOffAStation || s > to + InsideOffAStation;
                }
                RoadEdge street = EdgeBetween(route[k], route[k + 1]);
                if (!clear || street == null || PlanNoise.Mix(InsideSalt, unchecked((uint)street.Id)) / 4294967296.0 >= InsideShare)
                {
                    continue;
                }
                // On its strip all the way, to one side of the street, and straight.
                int i0 = line.IndexAt(from), i1 = Math.Min(line.P.Length - 1, line.IndexAt(to) + 1);
                Vec2 way = (line.P[i1] - line.P[i0]).Normalized;
                for (int i = i0; i <= i1 && clear; i++)
                {
                    clear = Math.Abs(line.Half[i] - MonorailNetwork.StripHalf) < 0.01 && Math.Abs(line.Off[i] - line.Off[i0]) < 0.05
                        && (i == i0 || Vec2.Dot((line.P[i] - line.P[i - 1]).Normalized, way) > 0.9995);
                }
                if (!clear)
                {
                    continue;
                }
                for (int i = i0; i <= i1; i++)
                {
                    inside[i] = true;
                }
                any = true;
            }
            line.Inside = any ? inside : null;
        }

        /// <summary>
        /// The line ends a little past each of its end stations: an end station that was slid along to better ground leaves no long
        /// stub of track beyond it that no train runs on. Everything said in distances along the line is said again from its new start.
        /// </summary>
        private static void TrimToItsEndStations(MonorailLine line, List<MonorailStation> stations, double past)
        {
            if (line.Stations.Count < 2)
            {
                return;
            }
            double first = stations[line.Stations[0]].S - past, last = stations[line.Stations[line.Stations.Count - 1]].S + past;
            int i0 = Math.Max(0, line.IndexAt(Math.Max(0.0, first))), i1 = Math.Min(line.P.Length - 1, line.IndexAt(Math.Min(line.Length, last)) + 1);
            if (i0 == 0 && i1 == line.P.Length - 1)
            {
                return;
            }
            double start = line.S[i0];
            T[] Cut<T>(T[] all)
            {
                var kept = new T[i1 - i0 + 1];
                Array.Copy(all, i0, kept, 0, kept.Length);
                return kept;
            }
            line.P = Cut(line.P);
            line.S = Cut(line.S);
            line.Top = Cut(line.Top);
            line.Off = Cut(line.Off);
            line.RoadHalf = Cut(line.RoadHalf);
            line.Half = Cut(line.Half);
            if (line.Inside != null) line.Inside = Cut(line.Inside);
            for (int i = 0; i < line.S.Length; i++) line.S[i] -= start;
            line.SingleUntil -= start;
            line.SingleFrom -= start;
            foreach (int id in line.Stations) stations[id].S -= start;
            for (int i = line.Corners.Count - 1; i >= 0; i--)
            {
                (double s, double reach, bool through) = line.Corners[i];
                if (s - start < 0.0 || s - start > line.Length)
                {
                    line.Corners.RemoveAt(i);
                }
                else
                {
                    line.Corners[i] = (s - start, reach, through);
                }
            }
        }

        // ---- which centre after which ----

        /// <summary>The order to visit the centres in: the shortest way through all of them, by trying every order (there are a handful).</summary>
        private static int[] Order(List<Vec2> centres)
        {
            int n = centres.Count;
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            if (n > 8)
            {
                // Too many to try every order: each time the nearest not yet visited, from the first.
                for (int i = 1; i < n; i++)
                {
                    int best = i;
                    for (int j = i + 1; j < n; j++)
                    {
                        if ((centres[order[j]] - centres[order[i - 1]]).SqrLength < (centres[order[best]] - centres[order[i - 1]]).SqrLength) best = j;
                    }
                    (order[i], order[best]) = (order[best], order[i]);
                }
                return order;
            }
            var bestOrder = (int[])order.Clone();
            double bestLength = double.MaxValue;
            Permute(centres, order, 0, ref bestLength, bestOrder);
            return bestOrder;
        }

        private static void Permute(List<Vec2> centres, int[] order, int at, ref double best, int[] bestOrder)
        {
            if (at == order.Length)
            {
                double length = 0.0;
                for (int i = 1; i < order.Length; i++) length += (centres[order[i]] - centres[order[i - 1]]).Length;
                // (The same path backwards is as long: the one that begins at the lower-numbered centre.)
                if (length < best - 1e-6 && order[0] < order[order.Length - 1])
                {
                    best = length;
                    Array.Copy(order, bestOrder, order.Length);
                }
                return;
            }
            for (int i = at; i < order.Length; i++)
            {
                (order[at], order[i]) = (order[i], order[at]);
                Permute(centres, order, at + 1, ref best, bestOrder);
                (order[at], order[i]) = (order[i], order[at]);
            }
        }

        // ---- along which streets ----

        private static RoadEdge EdgeBetween(RoadNode a, RoadNode b)
        {
            foreach (RoadEdge edge in a.Edges)
            {
                if (edge.Alive && edge.Other(a) == b) return edge;
            }
            return null;
        }

        private static double CostOf(RoadEdge edge, HashSet<int> used)
        {
            double factor = edge.Class == RoadClass.Boulevard ? 1.0 : edge.Class == RoadClass.Arterial ? ArterialCost : StreetCost;
            return edge.Length * factor * (used.Contains(edge.Id) ? UsedCost : 1.0);
        }

        /// <summary>
        /// The junctions from one to another along the cheapest streets, counting each turn: a search over (junction, the road arrived by),
        /// so a turn is told from going straight on.
        /// </summary>
        private static List<RoadNode> Route(RoadNode start, RoadNode goal, RoadEdge arrivedBy, HashSet<int> used)
        {
            // A state is a road taken in one direction: the junction it comes into, and the road. The start's is no road at all.
            var cost = new Dictionary<long, double>(PackedKeys.Same);
            var cameFrom = new Dictionary<long, long>(PackedKeys.Same);
            var into = new Dictionary<long, (RoadNode Node, RoadEdge Edge)>(PackedKeys.Same);
            var open = new Heap();
            long Key(RoadNode node, RoadEdge edge) => ((long)node.Id << 32) | (uint)(edge != null ? edge.Id + 1 : 0);
            long startKey = Key(start, null);
            cost[startKey] = 0.0;
            into[startKey] = (start, arrivedBy);
            open.Push(0.0, startKey);
            var closed = new HashSet<long>(PackedKeys.Same);
            long reached = -1;
            while (open.Count > 0)
            {
                long key = open.Pop();
                if (!closed.Add(key))
                {
                    continue;
                }
                (RoadNode node, RoadEdge by) = into[key];
                if (node == goal)
                {
                    reached = key;
                    break;
                }
                double here = cost[key];
                Vec2 arriving = by != null ? (node.P - by.Other(node).P).Normalized : default;
                foreach (RoadEdge edge in node.Edges)
                {
                    if (!edge.Alive || edge == by)
                    {
                        continue;   // no road, or straight back the way it came
                    }
                    RoadNode next = edge.Other(node);
                    double turn = 0.0;
                    if (by != null)
                    {
                        double cos = Vec2.Dot(arriving, (next.P - node.P).Normalized);
                        if (cos < -0.5)
                        {
                            continue;   // all but back on itself
                        }
                        turn = (1.0 - cos) * TurnCost;
                    }
                    long nextKey = Key(next, edge);
                    double through = here + CostOf(edge, used) + turn;
                    if (closed.Contains(nextKey) || cost.TryGetValue(nextKey, out double known) && known <= through)
                    {
                        continue;
                    }
                    cost[nextKey] = through;
                    cameFrom[nextKey] = key;
                    into[nextKey] = (next, edge);
                    open.Push(through, nextKey);
                }
            }
            if (reached < 0)
            {
                return null;
            }
            var path = new List<RoadNode>();
            for (long key = reached; ; key = cameFrom[key])
            {
                path.Add(into[key].Node);
                if (key == startKey) break;
            }
            path.Reverse();
            return path;
        }

        /// <summary>The cheapest first; of two as cheap, the lower state: so every machine takes them in the same order.</summary>
        private sealed class Heap
        {
            private readonly List<(double Cost, long State)> _items = new List<(double, long)>();

            public int Count => _items.Count;

            private static bool Before((double Cost, long State) a, (double Cost, long State) b) => a.Cost < b.Cost || a.Cost == b.Cost && a.State < b.State;

            public void Push(double cost, long state)
            {
                _items.Add((cost, state));
                int i = _items.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) >> 1;
                    if (!Before(_items[i], _items[parent])) break;
                    (_items[i], _items[parent]) = (_items[parent], _items[i]);
                    i = parent;
                }
            }

            public long Pop()
            {
                long top = _items[0].State;
                int last = _items.Count - 1;
                _items[0] = _items[last];
                _items.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int left = 2 * i + 1, right = left + 1, least = i;
                    if (left < _items.Count && Before(_items[left], _items[least])) least = left;
                    if (right < _items.Count && Before(_items[right], _items[least])) least = right;
                    if (least == i) break;
                    (_items[i], _items[least]) = (_items[least], _items[i]);
                    i = least;
                }
                return top;
            }
        }

        // ---- the beam's line ----

        /// <summary>
        /// The line through the junctions with its corners rounded, as points <see cref="Step"/> apart. Gives back how far along the line
        /// each junction is (the nearest the line comes to it, at a rounded corner).
        /// </summary>
        private static double[] Lay(List<RoadNode> route, MonorailLine line, out double[] reach, out bool[] through)
        {
            int nodes = route.Count;
            reach = new double[nodes];
            through = new bool[nodes];
            // How far along the roads each junction is, and which of them are corners (the rest are straight on, or a slight bend).
            var along = new double[nodes];
            for (int i = 1; i < nodes; i++) along[i] = along[i - 1] + (route[i].P - route[i - 1].P).Length;
            var corner = new bool[nodes];
            for (int i = 1; i + 1 < nodes; i++)
            {
                Vec2 into = (route[i].P - route[i - 1].P).Normalized, out_ = (route[i + 1].P - route[i].P).Normalized;
                corner[i] = Vec2.Dot(into, out_) < TurnCosine;
            }
            // A corner with room either side of it (to the corners before and after) is taken on a wide curve THROUGH THE BLOCK inside
            // it: the line leaves the street well before the junction and comes back to the next street well after. The others, and
            // the slight bends, are rounded close to the junction as a road is.
            for (int i = 1; i + 1 < nodes; i++)
            {
                double lb = (route[i - 1].P - route[i].P).Length, lo = (route[i + 1].P - route[i].P).Length;
                reach[i] = Math.Min(CornerReach, Math.Min(lb, lo) * 0.45);
                if (!corner[i])
                {
                    continue;
                }
                int before = i - 1, after = i + 1;
                while (before > 0 && !corner[before]) before--;
                while (after < nodes - 1 && !corner[after]) after++;
                // (A real turn: round a slight one the wide curve would hardly leave the street.)
                Vec2 into = (route[i].P - route[i - 1].P).Normalized, out_ = (route[i + 1].P - route[i].P).Normalized;
                if (Vec2.Dot(into, out_) < ThroughCosine && Math.Min(along[i] - along[before], along[after] - along[i]) >= ThroughApart)
                {
                    reach[i] = ThroughReach;
                    through[i] = true;
                }
            }
            // (A slight bend within a wide curve's reach is taken up by the curve.)
            var within = new int[nodes];
            for (int i = 0; i < nodes; i++) within[i] = -1;
            for (int i = 1; i + 1 < nodes; i++)
            {
                if (!through[i])
                {
                    continue;
                }
                for (int k = 1; k + 1 < nodes; k++)
                {
                    if (k != i && Math.Abs(along[k] - along[i]) <= reach[i] + reach[k])
                    {
                        within[k] = i;
                        reach[k] = 0.0;
                    }
                }
            }

            Vec2 RawAt(double s)
            {
                int k = 0;
                while (k + 2 < nodes && along[k + 1] < s) k++;
                double f = Math.Min(1.0, Math.Max(0.0, (s - along[k]) / Math.Max(1e-9, along[k + 1] - along[k])));
                return route[k].P + (route[k + 1].P - route[k].P) * f;
            }

            // Each rounding is a parabola from a point back along the roads in to a point on along the roads out; fine points.
            var fine = new List<Vec2>();
            var nodeAt = new int[nodes];
            fine.Add(route[0].P);
            for (int i = 1; i + 1 < nodes; i++)
            {
                if (within[i] >= 0)
                {
                    continue;
                }
                Vec2 v = route[i].P, back = route[i - 1].P - v, on = route[i + 1].P - v;
                double lb = back.Length, lo = on.Length;
                double cos = Vec2.Dot(back / Math.Max(lb, 1e-9), on / Math.Max(lo, 1e-9));
                if (cos < -0.9995 || lb < 1.0 || lo < 1.0 || reach[i] < 0.5)
                {
                    nodeAt[i] = fine.Count;
                    fine.Add(v);   // straight on
                    continue;
                }
                Vec2 a = through[i] ? RawAt(along[i] - reach[i]) : v + back / lb * reach[i], b = through[i] ? RawAt(along[i] + reach[i]) : v + on / lo * reach[i];
                int pieces = Math.Max(12, 2 * (int)Math.Ceiling(reach[i] / 6.0));
                for (int k = 0; k <= pieces; k++)
                {
                    double t = k / (double)pieces, u = 1.0 - t;
                    if (k == pieces / 2) nodeAt[i] = fine.Count;
                    fine.Add(a * (u * u) + v * (2.0 * u * t) + b * (t * t));
                }
            }
            nodeAt[nodes - 1] = fine.Count;
            fine.Add(route[nodes - 1].P);
            // (A junction a wide curve took up is where the curve passes it nearest.)
            for (int i = 1; i + 1 < nodes; i++)
            {
                if (within[i] < 0)
                {
                    continue;
                }
                int lo = nodeAt[within[i]], hi = lo;
                while (lo > 0 && (fine[lo] - route[within[i]].P).Length < reach[within[i]] * 1.5) lo--;
                while (hi < fine.Count - 1 && (fine[hi] - route[within[i]].P).Length < reach[within[i]] * 1.5) hi++;
                double best = double.MaxValue;
                for (int k = lo; k <= hi; k++)
                {
                    double d = (fine[k] - route[i].P).Length;
                    if (d < best)
                    {
                        best = d;
                        nodeAt[i] = k;
                    }
                }
            }

            // Then points a step apart along that.
            var fineS = new double[fine.Count];
            for (int i = 1; i < fine.Count; i++) fineS[i] = fineS[i - 1] + (fine[i] - fine[i - 1]).Length;
            double length = fineS[fine.Count - 1];
            int count = Math.Max(2, (int)Math.Ceiling(length / Step) + 1);
            double each = length / (count - 1);
            line.P = new Vec2[count];
            line.S = new double[count];
            line.Top = new double[count];
            int seg = 0;
            for (int i = 0; i < count; i++)
            {
                double s = Math.Min(length, i * each);
                while (seg + 2 < fine.Count && fineS[seg + 1] < s) seg++;
                double f = (s - fineS[seg]) / Math.Max(1e-9, fineS[seg + 1] - fineS[seg]);
                line.P[i] = fine[seg] + (fine[seg + 1] - fine[seg]) * Math.Min(1.0, Math.Max(0.0, f));
                line.S[i] = i == 0 ? 0.0 : line.S[i - 1] + (line.P[i] - line.P[i - 1]).Length;
            }
            var nodeS = new double[route.Count];
            for (int i = 0; i < route.Count; i++)
            {
                nodeS[i] = Math.Min(line.Length, fineS[nodeAt[i]] * (line.Length / Math.Max(1e-9, length)));
            }
            return nodeS;
        }

        // ---- stations ----

        /// <summary>No station is built with its beam higher than this over the ground it would stand on (five flights of its stairs).</summary>
        public const double MostStationHeight = 26.0;

        /// <summary>
        /// How high the beam would be over a station's ground, <paramref name="s"/> along the line as laid down its streets' middle:
        /// level along the station at the highest it is there, over the ground of the side of the street where that is nearer.
        /// </summary>
        private static double StationHeight(CityPlanData data, MonorailLine line, double[] roadHalf, double s, bool end)
        {
            double beam = 0.0;
            for (double along = -StationLevel * 0.5; along <= StationLevel * 0.5 + 1e-6; along += Step)
            {
                line.At(Math.Min(line.Length, Math.Max(0.0, s + along)), out _, out _, out double top);
                beam = Math.Max(beam, top);
            }
            line.At(s, out Vec2 here, out Vec2 way, out _);
            double out_ = roadHalf[line.IndexAt(s)] + data.Config.SidewalkWidth + StationShape.StripHalf(end ? 0.0 : MonorailNetwork.BeamOut);
            Vec2 left = here + way.Perp * out_, right = here - way.Perp * out_;
            return beam - Math.Max(data.Fields.Height(left.X, left.Y), data.Fields.Height(right.X, right.Y));
        }

        private static double JunctionHalf(PlanConfig config, RoadNode node)
        {
            double half = 0.0;
            foreach (RoadEdge edge in node.Edges)
            {
                if (edge.Alive) half = Math.Max(half, CityPlan.HalfWidth(config, edge.Class));
            }
            return half;
        }

        /// <summary>How much the line turns over a stretch: the most its direction differs from the direction at the stretch's middle.</summary>
        private static double Bend(MonorailLine line, double s, double half)
        {
            line.At(s, out _, out Vec2 middle, out _);
            double worst = 0.0;
            for (double d = -half; d <= half + 1e-6; d += Step * 2.0)
            {
                line.At(Math.Min(line.Length, Math.Max(0.0, s + d)), out _, out Vec2 along, out _);
                worst = Math.Max(worst, 1.0 - Vec2.Dot(middle, along));
            }
            return worst;
        }

        /// <summary>
        /// A station's place near where it was wanted: the straightest stretch within reach, where the beam is nearest the street (the
        /// stairs are that long), off the junctions (the stairs come down onto the pavement) and clear of the expressways' decks; of
        /// places as good, the nearest.
        /// </summary>
        private static double Slide(CityPlanData data, RoadGrid roads, List<(double From, double To, double Side)> corners, MonorailLine line, List<(double S, double Half)> junctions, List<(double S, double Half)> curves, double[] roadHalf,
            bool end, double wanted, double lo, double hi)
        {
            double best = wanted, bestScore = double.MaxValue;
            double half = StationLength * 0.5;
            // As far as a station is slid by rule; and further, as far again and half, for as long as no place found has ground of its
            // own on either side of the street (an interchange has it all thereabouts).
            bool standsNowhere = true;
            for (double d = 0.0; d <= StationSlide || standsNowhere && d <= StationSlide * FurtherSlide; d += Step * 2.0)
            {
                if (d > StationSlide && bestScore < double.MaxValue
                    && Math.Min(StationGroundTaken(data, roads, line, roadHalf, best, 1.0, end), StationGroundTaken(data, roads, line, roadHalf, best, -1.0, end)) == 0)
                {
                    standsNowhere = false;
                    break;
                }
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    double s = wanted + sign * d;
                    if (s < lo || s > hi || d == 0.0 && sign > 0)
                    {
                        continue;
                    }
                    // (It stands on ground of its own behind one side's pavement: on whichever side is the better for it.)
                    double score = d * 0.02 + Bend(line, s, half + 6.0) * 4000.0
                        + Math.Min(StationSideCost(data, roads, corners, line, roadHalf, s, 1.0, end), StationSideCost(data, roads, corners, line, roadHalf, s, -1.0, end));
                    foreach ((double at, double width) in junctions)
                    {
                        // (Its stairs come down past its platforms' ends, onto its own strip: not into a side street's mouth.)
                        double clear = Math.Abs(at - s) - (half + StationStairs + width + 4.0);
                        if (clear < 0.0) score += 6.0 + -clear * 0.2;
                    }
                    foreach ((double at, double width) in curves)
                    {
                        if (Math.Abs(at - s) < width) score += 60.0;
                    }
                    if (score < bestScore - 1e-9)
                    {
                        bestScore = score;
                        best = s;
                    }
                }
            }
            return best;
        }

        // ---- how high ----

        /// <summary>
        /// The top of the beam along the line: as low as it may be over the street and over every deck that crosses, no steeper anywhere
        /// than <see cref="MaxGrade"/>, level through each station, its changes of grade eased.
        /// </summary>
        private static void Heights(CityPlanData data, MonorailLine line, List<(double S, int Centre)> stations)
        {
            int n = line.P.Length;
            var least = new double[n];
            for (int i = 0; i < n; i++)
            {
                Vec2 p = line.P[i];
                least[i] = data.Fields.Height(p.X, p.Y) + RailHeight;
                double deck = data.Expressways.DeckOver(p, 5.0, out _);
                if (!double.IsNaN(deck))
                {
                    least[i] = Math.Max(least[i], deck + OverDeck);
                }
            }
            double[] top = Envelope(line, least);
            for (int round = 0; round < 3; round++)
            {
                // Level through the stations, at the highest it is anywhere in each; then the slopes again.
                foreach ((double s, int _) in stations)
                {
                    int i0 = line.IndexAt(Math.Max(0.0, s - StationLevel * 0.5)), i1 = Math.Min(n - 1, line.IndexAt(Math.Min(line.Length, s + StationLevel * 0.5)) + 1);
                    double high = 0.0;
                    for (int i = i0; i <= i1; i++) high = Math.Max(high, top[i]);
                    for (int i = i0; i <= i1; i++) least[i] = Math.Max(least[i], high);
                }
                top = Envelope(line, least);
            }
            // Eased: each point the mean of those within ten metres, never under what it has to clear.
            var eased = new double[n];
            int reach = Math.Max(1, (int)Math.Round(10.0 / Step));
            for (int i = 0; i < n; i++)
            {
                double sum = 0.0;
                int count = 0;
                for (int j = Math.Max(0, i - reach); j <= Math.Min(n - 1, i + reach); j++)
                {
                    sum += top[j];
                    count++;
                }
                eased[i] = Math.Max(least[i], sum / count);
            }
            // (Where easing was held up by something to clear it can have made a step: the slopes once more.)
            eased = Envelope(line, eased);
            Array.Copy(eased, line.Top, n);
        }

        /// <summary>The lowest heights that are nowhere under <paramref name="least"/> and nowhere steeper than the steepest grade.</summary>
        private static double[] Envelope(MonorailLine line, double[] least)
        {
            int n = least.Length;
            var top = (double[])least.Clone();
            for (int i = 1; i < n; i++)
            {
                top[i] = Math.Max(top[i], top[i - 1] - MaxGrade * (line.S[i] - line.S[i - 1]));
            }
            for (int i = n - 2; i >= 0; i--)
            {
                top[i] = Math.Max(top[i], top[i + 1] - MaxGrade * (line.S[i + 1] - line.S[i]));
            }
            return top;
        }

    }
}
