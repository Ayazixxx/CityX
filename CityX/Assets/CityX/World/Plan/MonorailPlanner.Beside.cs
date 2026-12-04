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
        // So the line runs along one side of each street, its outer beam over the kerb, on columns that stand on that side's pavement and
        // reach out under it. Through a corner it is on the corner's outside (on the inside its curve would cut through the building on
        // the corner); between two corners that turn opposite ways it crosses the street, on frames that stand astride it. At a
        // station it comes in from the kerb far enough for the platform on that side to stand against the buildings' fronts.

        /// <summary>A station's platform stands this far off the fronts of the buildings beside it.</summary>
        public const double FrontGap = 0.3;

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
        private const double SwitchPerSide = 50.0, SideEase = 50.0, StationSide = 70.0, StationHold = StationLength * 0.5 + 10.0, StationEase = 45.0;

        /// <summary>A corner sharper than this (the cosine of its turn) decides the line's side.</summary>
        private const double TurnCosine = 0.975;

        private struct SideKey
        {
            public double From, To, Side;
            public bool Station;
        }

        /// <summary>
        /// Moves the line, laid down the middle of its streets, to their sides (see above). <paramref name="nodeS"/> and the stations
        /// are given back as distances along the moved line.
        /// </summary>
        private static void RunBesideTheStreets(CityPlanData data, List<RoadNode> route, MonorailLine line, double[] nodeS,
            List<(double S, int Centre)> stations, double[] reach, bool[] through)
        {
            int n = line.P.Length;
            PlanConfig config = data.Config;

            // Half the carriageway under each point, smoothed where one road gives way to another.
            var raw = new double[n];
            int edge = 0;
            for (int i = 0; i < n; i++)
            {
                while (edge + 2 < route.Count && line.S[i] > nodeS[edge + 1]) edge++;
                raw[i] = CityPlan.HalfWidth(config, EdgeBetween(route[edge], route[edge + 1]).Class);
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

            // Where the line's side is decided: each corner (its outside), each station (either side, the one that saves a crossing).
            var keys = new List<SideKey>();
            for (int i = 1; i + 1 < route.Count; i++)
            {
                Vec2 into = (route[i].P - route[i - 1].P).Normalized, out_ = (route[i + 1].P - route[i].P).Normalized;
                if (Vec2.Dot(into, out_) >= TurnCosine)
                {
                    continue;
                }
                double left = into.X * out_.Y - into.Y * out_.X;   // > 0: the line turns to its left
                // (Through the block inside the corner, the line is on the corner's inside; close round the junction, on its outside.)
                double hold = reach[i] + 8.0, outside = left > 0.0 ? -1.0 : 1.0;
                keys.Add(new SideKey { From = nodeS[i] - hold, To = nodeS[i] + hold, Side = through[i] ? -outside : outside });
            }
            foreach ((double s, int _) in stations)
            {
                keys.Add(new SideKey { From = s - StationHold, To = s + StationHold, Side = 0.0, Station = true });
            }
            keys.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From) : a.Station.CompareTo(b.Station));
            for (int k = 0; k < keys.Count; k++)
            {
                if (!keys[k].Station)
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
                if (b.Station)
                {
                    b.Side = a.Side != 0.0 ? a.Side : b.Side;
                    keys[k + 1] = b;
                }
                else if (a.Station && (k == 0 || Math.Abs(keys[k - 1].Side - b.Side) * SwitchPerSide <= a.From - keys[k - 1].To + 1e-6))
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
                    double away = Math.Abs(line.S[i] - s) - (StationLength * 0.5 + 6.0);
                    if (away >= StationSide)
                    {
                        continue;
                    }
                    double t = Math.Min(1.0, Math.Max(0.0, away / StationSide)), keep = t * t * (3.0 - 2.0 * t);
                    sideAt[i] = whole + (sideAt[i] - whole) * keep;
                }
            }

            // How far from the street's middle: the outer beam over the kerb; at a station, the platform against the fronts.
            double OutAt(int i)
            {
                double s = line.S[i];
                double beside = Math.Max(0.0, roadHalf[i] - MonorailNetwork.BeamOut);
                for (int k = 0; k < stations.Count; k++)
                {
                    double away = Math.Abs(s - stations[k].S) - (StationLength * 0.5 + 6.0);
                    if (away >= StationEase)
                    {
                        continue;
                    }
                    double beams = k == 0 || k == stations.Count - 1 ? 0.0 : MonorailNetwork.BeamOut;
                    double against = Math.Max(0.0, roadHalf[i] + config.SidewalkWidth - FrontGap - (beams + StationShape.PlatformEdge + StationShape.PlatformWidth));
                    double t = Math.Min(1.0, Math.Max(0.0, away / StationEase));
                    return against + (beside - against) * (t * t * (3.0 - 2.0 * t));
                }
                return beside;
            }

            var moved = new Vec2[n];
            var off = new double[n];
            var movedS = new double[n];
            for (int i = 0; i < n; i++)
            {
                Vec2 along = (line.P[Math.Min(n - 1, i + 1)] - line.P[Math.Max(0, i - 1)]).Normalized;
                off[i] = sideAt[i] * OutAt(i);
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
