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
    public static class MonorailPlanner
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

        /// <summary>Piers this far apart, and the longest span where a junction or a deck is in the way.</summary>
        public const double PierSpan = 24.0, LongestSpan = 54.0;

        /// <summary>Stations about this far apart; a station's platforms this long, and the beam level for this far through it.</summary>
        public const double StationSpacing = 850.0, StationLength = 56.0, StationLevel = 76.0;

        /// <summary>A station is moved up to this far along the line to a better place.</summary>
        public const double StationSlide = 230.0;

        /// <summary>How much dearer a metre of a lesser road is than a metre of boulevard, and what a right-angle turn costs, in metres.</summary>
        private const double ArterialCost = 1.3, StreetCost = 2.4, TurnCost = 110.0, UsedCost = 4.0;

        private const ulong BlockSalt = 0x424C4F434BUL;   // "BLOCK"

        public static MonorailNetwork Plan(PlanWorld world)
        {
            var network = new MonorailNetwork();
            CityPlanData data = world.Data;
            List<Vec2> centres = data.Centres;
            if (centres == null || centres.Count < 2 || data.Nodes == null || data.Nodes.Count < 2)
            {
                network.Index();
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
                network.Index();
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
                network.Index();
                return network;
            }

            var line = new MonorailLine { Id = 0 };
            double[] nodeS = Lay(route, line);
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
            Heights(world, data, line, new List<(double, int)>());
            var junctions = new List<(double S, double Half)>();
            for (int i = 0; i < route.Count; i++)
            {
                junctions.Add((nodeS[i], JunctionHalf(data.Config, route[i])));
            }
            for (int i = 0; i < stationS.Count; i++)
            {
                bool end = i == 0 || i == stationS.Count - 1;
                double lo = i == 0 ? endInset : stationS[i - 1].S + StationLength * 2.0, hi = i == stationS.Count - 1 ? line.Length - endInset : stationS[i + 1].S - StationLength * 2.0;
                double s = Slide(world, data, line, junctions, stationS[i].S, lo, hi);
                stationS[i] = (s, stationS[i].Centre);
            }

            Heights(world, data, line, stationS);

            // One beam through each end station, where a train turns back; two from just past its platforms.
            const double PastThePlatforms = 4.0;
            line.SingleUntil = stationS[0].S + StationLength * 0.5 + PastThePlatforms;
            line.SingleFrom = stationS[stationS.Count - 1].S - StationLength * 0.5 - PastThePlatforms;

            for (int i = 0; i < stationS.Count; i++)
            {
                line.At(stationS[i].S, out Vec2 p, out Vec2 along, out double top);
                var station = new MonorailStation
                {
                    Id = network.Stations.Count, Line = 0, S = stationS[i].S, P = p, Along = along, Top = top, Ground = world.GroundHeight(p.X, p.Y),
                    Centre = stationS[i].Centre, End = i == 0 || i == stationS.Count - 1, BeamOut = line.Out(stationS[i].S),
                };
                // A block over some of those that could carry one: which, how tall and how it looks, from the place alone.
                if (StationShape.CanCarryABlock(world, station))
                {
                    int hx = (int)Math.Floor(p.X), hy = (int)Math.Floor(p.Y);
                    ulong seed = unchecked((ulong)(uint)world.Seed);
                    if (WorldHash.Unit01(hx, hy, BlockSalt, seed) < StationShape.BlockShare)
                    {
                        int span = StationShape.MostBlockStoreys - StationShape.FewestBlockStoreys + 1;
                        station.BlockStoreys = StationShape.FewestBlockStoreys + Math.Min(span - 1, (int)(WorldHash.Unit01(hx, hy, BlockSalt + 1, seed) * span));
                        station.BlockLook = Math.Min(StationShape.BlockLooks - 1, (int)(WorldHash.Unit01(hx, hy, BlockSalt + 2, seed) * StationShape.BlockLooks));
                    }
                }
                line.Stations.Add(station.Id);
                network.Stations.Add(station);
            }
            network.Lines.Add(line);
            Piers(world, data, network, line, junctions, stationS);
            Gates(world, data, network, line, junctions, stationS);
            network.Index();
            return network;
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
            var cost = new Dictionary<long, double>();
            var cameFrom = new Dictionary<long, long>();
            var into = new Dictionary<long, (RoadNode Node, RoadEdge Edge)>();
            var open = new Heap();
            long Key(RoadNode node, RoadEdge edge) => ((long)node.Id << 32) | (uint)(edge != null ? edge.Id + 1 : 0);
            long startKey = Key(start, null);
            cost[startKey] = 0.0;
            into[startKey] = (start, arrivedBy);
            open.Push(0.0, startKey);
            var closed = new HashSet<long>();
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
        private static double[] Lay(List<RoadNode> route, MonorailLine line)
        {
            // The corners first, each a parabola from a point back along the road in to a point on along the road out; fine points.
            var fine = new List<Vec2>();
            var nodeAt = new int[route.Count];
            fine.Add(route[0].P);
            for (int i = 1; i + 1 < route.Count; i++)
            {
                Vec2 v = route[i].P, back = route[i - 1].P - v, on = route[i + 1].P - v;
                double lb = back.Length, lo = on.Length;
                double cos = Vec2.Dot(back / Math.Max(lb, 1e-9), on / Math.Max(lo, 1e-9));
                if (cos < -0.9995 || lb < 1.0 || lo < 1.0)
                {
                    nodeAt[i] = fine.Count;
                    fine.Add(v);   // straight on
                    continue;
                }
                double reach = Math.Min(CornerReach, Math.Min(lb, lo) * 0.45);
                Vec2 a = v + back / lb * reach, b = v + on / lo * reach;
                const int Pieces = 12;
                for (int k = 0; k <= Pieces; k++)
                {
                    double t = k / (double)Pieces, u = 1.0 - t;
                    if (k == Pieces / 2) nodeAt[i] = fine.Count;
                    fine.Add(a * (u * u) + v * (2.0 * u * t) + b * (t * t));
                }
            }
            nodeAt[route.Count - 1] = fine.Count;
            fine.Add(route[route.Count - 1].P);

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
        private static double Slide(PlanWorld world, CityPlanData data, MonorailLine line, List<(double S, double Half)> junctions, double wanted, double lo, double hi)
        {
            double best = wanted, bestScore = double.MaxValue;
            double half = StationLength * 0.5;
            for (double d = 0.0; d <= StationSlide; d += Step * 2.0)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    double s = wanted + sign * d;
                    if (s < lo || s > hi || d == 0.0 && sign > 0)
                    {
                        continue;
                    }
                    line.At(s, out Vec2 here, out _, out double beam);
                    double score = d * 0.02 + Bend(line, s, half + 6.0) * 4000.0 + Math.Max(0.0, beam - world.GroundHeight(here.X, here.Y) - RailHeight) * 1.5;
                    foreach ((double at, double width) in junctions)
                    {
                        double clear = Math.Abs(at - s) - (half + width + 4.0);
                        if (clear < 0.0) score += 6.0 + -clear * 0.2;
                    }
                    for (double along = -half - 20.0; along <= half + 20.0 + 1e-6; along += 8.0)
                    {
                        line.At(Math.Min(line.Length, Math.Max(0.0, s + along)), out Vec2 p, out _, out _);
                        if (data.Expressways.Covers(p, 8.0)) score += 30.0;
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
        private static void Heights(PlanWorld world, CityPlanData data, MonorailLine line, List<(double S, int Centre)> stations)
        {
            int n = line.P.Length;
            var least = new double[n];
            for (int i = 0; i < n; i++)
            {
                Vec2 p = line.P[i];
                least[i] = world.GroundHeight(p.X, p.Y) + RailHeight;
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

        // ---- gate blocks ----

        private const ulong GateSalt = 0x47415445UL;   // "GATE"

        /// <summary>
        /// The blocks the trains run through between stations: where the line is straight and level, the two beams full apart, the street
        /// near under it and wide enough, clear of the stations, the junctions, the decks and the buildings; of such places some, by the
        /// place alone, no nearer each other than a walk.
        /// </summary>
        private static void Gates(PlanWorld world, CityPlanData data, MonorailNetwork network, MonorailLine line, List<(double S, double Half)> junctions,
            List<(double S, int Centre)> stations)
        {
            const double Look = 40.0, OffStations = 40.0, OffJunctions = 6.0, Straight = 0.0004, Level = 0.4, OffTheFronts = 1.0;
            double[] halves = { 10.0, 14.0, 18.0 };
            ulong seed = unchecked((ulong)(uint)world.Seed);
            double last = double.NegativeInfinity;
            double from = line.SingleUntil + MonorailNetwork.Taper + Look, to = line.SingleFrom - MonorailNetwork.Taper - Look;
            for (double s = from; s < to; s += Look)
            {
                if (s - last < MonorailGate.Apart)
                {
                    continue;
                }
                line.At(s, out Vec2 p, out Vec2 along, out double top);
                int hx = (int)Math.Floor(p.X), hy = (int)Math.Floor(p.Y);
                if (WorldHash.Unit01(hx, hy, GateSalt, seed) >= MonorailGate.Share)
                {
                    continue;
                }
                double half = halves[Math.Min(halves.Length - 1, (int)(WorldHash.Unit01(hx, hy, GateSalt + 1, seed) * halves.Length))];
                bool clear = true;
                foreach ((double at, int _) in stations)
                {
                    clear &= Math.Abs(at - s) >= StationLength * 0.5 + half + OffStations;
                }
                foreach ((double at, double junction) in junctions)
                {
                    clear &= Math.Abs(at - s) >= junction + half + OffJunctions;
                }
                if (!clear || Bend(line, s, half + Step) > Straight)
                {
                    continue;
                }
                line.At(s - half, out Vec2 p0, out _, out double top0);
                line.At(s + half, out Vec2 p1, out _, out double top1);
                double ground = world.GroundHeight(p.X, p.Y);
                if (Math.Abs(top0 - top) > Level || Math.Abs(top1 - top) > Level || Math.Max(top0, Math.Max(top, top1)) - ground > StationShape.BlockHighest
                    || StationShape.RoadHalfAt(world, p) + data.Config.SidewalkWidth < MonorailGate.HalfWidth + OffTheFronts)
                {
                    continue;
                }
                foreach (Vec2 q in new[] { p0, p, p1 })
                {
                    clear &= double.IsNaN(data.Expressways.DeckOver(q, MonorailGate.HalfWidth + 2.0, out _));
                }
                for (double d = -half - 1.0; d <= half + 1.0 && clear; d += 3.0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec2 q = p + along * d + along.Perp * (side * (MonorailGate.HalfWidth + 0.6));
                        clear &= world.BuildingAt(q.X, q.Y, 0.4) < 0;
                    }
                }
                if (!clear)
                {
                    continue;
                }
                int span = MonorailGate.MostStoreys - MonorailGate.FewestStoreys + 1;
                network.Gates.Add(new MonorailGate
                {
                    Id = network.Gates.Count, Line = line.Id, S = s, P = p, Along = along, Top = Math.Max(top0, Math.Max(top, top1)), Ground = ground, HalfLength = half,
                    Storeys = MonorailGate.FewestStoreys + Math.Min(span - 1, (int)(WorldHash.Unit01(hx, hy, GateSalt + 2, seed) * span)),
                    Look = Math.Min(StationShape.BlockLooks - 1, (int)(WorldHash.Unit01(hx, hy, GateSalt + 3, seed) * StationShape.BlockLooks)),
                });
                last = s;
            }
        }

        // ---- piers ----

        private static void Piers(PlanWorld world, CityPlanData data, MonorailNetwork network, MonorailLine line, List<(double S, double Half)> junctions,
            List<(double S, int Centre)> stations)
        {
            // (A pier keeps this far off a junction's roads; where that leaves nowhere within the longest span, it stands at the junction's very edge.)
            double offJunction = 3.0;
            bool Clear(double s, out Vec2 p, out Vec2 along, out double top)
            {
                line.At(s, out p, out along, out top);
                foreach ((double at, int _) in stations)
                {
                    if (Math.Abs(at - s) < StationLength * 0.5 + 1.0) return false;   // a station stands on columns of its own (StationShape)
                }
                foreach ((double at, double half) in junctions)
                {
                    if (Math.Abs(at - s) < half + offJunction) return false;
                }
                return double.IsNaN(data.Expressways.DeckOver(p, 2.5, out _));
            }
            void Stand(double s, Vec2 p, Vec2 along, double top)
            {
                network.Piers.Add(new MonorailPier
                {
                    Line = line.Id, P = p, Along = along, Underside = top - MonorailNetwork.BeamDepth, Ground = world.GroundHeight(p.X, p.Y), Out = line.Out(s),
                });
            }

            double last = -PierSpan * 0.5;
            while (true)
            {
                // The next pier a span on, or as soon after as the street is clear; past the longest span, the last clear place before it.
                double wanted = last + PierSpan, placed = double.NaN;
                for (double s = wanted; s <= Math.Min(line.Length, last + LongestSpan); s += Step)
                {
                    if (Clear(s, out Vec2 p, out Vec2 along, out double top))
                    {
                        Stand(s, p, along, top);
                        placed = s;
                        break;
                    }
                }
                if (double.IsNaN(placed) && last + LongestSpan < line.Length)
                {
                    // Junction after junction: the last place within the span that is clear of their roads themselves.
                    offJunction = -1.0;
                    for (double s = last + LongestSpan; s >= last + PierSpan * 0.5; s -= Step)
                    {
                        if (Clear(s, out Vec2 p, out Vec2 along, out double top))
                        {
                            Stand(s, p, along, top);
                            placed = s;
                            break;
                        }
                    }
                    offJunction = 3.0;
                }
                if (double.IsNaN(placed))
                {
                    if (last + LongestSpan >= line.Length)
                    {
                        break;
                    }
                    // Nowhere clear within the longest span (a wide junction, a deck): the first clear place beyond it carries a longer one.
                    for (double s = last + LongestSpan + Step; s <= line.Length; s += Step)
                    {
                        if (Clear(s, out Vec2 p, out Vec2 along, out double top))
                        {
                            Stand(s, p, along, top);
                            placed = s;
                            break;
                        }
                    }
                    if (double.IsNaN(placed))
                    {
                        break;
                    }
                }
                last = placed;
            }
        }
    }
}
