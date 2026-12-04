using System;
using System.Collections.Generic;
using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>
    /// A car park's way in: an opening in one of its edges, <see cref="BlockGrounds.DriveWidth"/> wide, from <see cref="A"/> to <see cref="B"/>
    /// (counter-clockwise round the car park), <see cref="Out"/> the way out of it. Onto a street the drive runs on across the pavement,
    /// <see cref="KerbOut"/> metres to the kerb, sloping down to the road with the kerb cut away; onto an alley or a passage, which lie at the
    /// car park's own level, it is only the opening (<see cref="KerbOut"/> 0).
    /// </summary>
    public readonly struct CarParkEntrance
    {
        public readonly Vec2 A, B, Out;
        public readonly double KerbOut;

        public CarParkEntrance(Vec2 a, Vec2 b, Vec2 outward, double kerbOut)
        {
            A = a;
            B = b;
            Out = outward;
            KerbOut = kerbOut;
        }

        public Vec2 Middle => (A + B) * 0.5;

        public bool OntoStreet => KerbOut > 0.0;

        /// <summary>The drive across the pavement, out past the kerb by <paramref name="pastKerb"/> (counter-clockwise); null onto an alley.</summary>
        public Vec2[] Drive(double pastKerb)
        {
            if (!OntoStreet) return null;
            Vec2 reach = Out * (KerbOut + pastKerb);
            var poly = new[] { A, A + reach, B + reach, B };
            if (PlanMath.SignedArea(poly) < 0.0) Array.Reverse(poly);
            return poly;
        }
    }

    /// <summary>
    /// CAR PARKS THAT CAN BE DRIVEN INTO AND BAYS THAT DO NOT OVERLAP (owner, 2026-12-01: "make it so parking spots cant overlap with eachother.
    /// and make it so they have to have a entrance that connects to a street maybe sometimes an entrance and a exit"). A car park was painted a
    /// row along its longest edge and rows across from it, and another along the edge facing it, which ran into the last of them; and nothing
    /// led into it: a fence round it with a gate a person walks through, a kerb along the street.
    ///
    /// Now a yard is a car park only with a way in: an opening onto a street, with a drive across the pavement and the kerb cut away, or onto
    /// an alley or a passage, which lie at its level; about half have a second, a way out. Without one it is a yard, or a storage yard by the
    /// expressway. The bays are laid as one grid of rows along its longest edge, aisles between, each bay a cell of its own (they cannot
    /// overlap), none in the drive straight in from each opening, and its fence is left open across each opening.
    /// </summary>
    public static partial class BlockGrounds
    {
        /// <summary>An opening's width, metres: two cars pass.</summary>
        public const double DriveWidth = 6.0;

        /// <summary>The pavement from a car park's street edge to the kerb is no wider than this for a drive across it, metres.</summary>
        public const double MostKerbOut = 10.0;

        /// <summary>No drive meets the kerb this near a corner of the block (a junction, the kerb's curve round it), metres.</summary>
        public const double DriveFromCorner = 12.0;

        /// <summary>The cut under a drive reaches this far past the kerb, so the kerb across it goes too, metres.</summary>
        public const double DrivePastKerb = 0.3;

        /// <summary>The share of car parks with a way out as well as a way in.</summary>
        public const double ExitChance = 0.5;

        [ThreadStatic] private static List<GroundPatch> _patches;
        [ThreadStatic] private static int _blockIndex;

        /// <summary>
        /// Lays a car park out: its ways in, its bays, its fence opened across them. False (and nothing done) for one with no way in to
        /// make: the caller makes it something else.
        /// </summary>
        private static bool LayOutCarPark(PlanWorld plan, PlanBlock block, GroundPatch patch, uint h)
        {
            List<CarParkEntrance> ways = WaysIn(plan, block, patch, h);
            if (ways.Count == 0) return false;
            patch.Entrances.AddRange(ways);
            Bays(plan, patch);   // (its fence is opened across its ways in once it is put up: BlockGrounds.Build)
            return true;
        }

        /// <summary>The openings a car park can have, the first its way in and (by its dice) a second its way out.</summary>
        private static List<CarParkEntrance> WaysIn(PlanWorld plan, PlanBlock block, GroundPatch patch, uint h)
        {
            var found = new List<CarParkEntrance>();
            Vec2[] poly = patch.Poly;
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vec2 a = poly[i], b = poly[(i + 1) % n];
                double length = (b - a).Length;
                if (length < DriveWidth + 2.0) continue;
                Vec2 dir = (b - a) / length, outward = new Vec2(dir.Y, -dir.X);
                // Places along the edge a few metres apart, from a point of its own by the dice.
                int spots = Math.Max(1, (int)((length - DriveWidth - 2.0) / 4.0) + 1);
                int first = (int)(Roll(h, (uint)(800 + i)) * spots);
                for (int k = 0; k < spots; k++)
                {
                    int s = (first + k) % spots;
                    double t = spots == 1 ? length * 0.5 : 1.0 + DriveWidth * 0.5 + s * (length - DriveWidth - 2.0) / (spots - 1);
                    Vec2 c = a + dir * t;
                    if (TryWayIn(plan, block, patch, c, dir, outward, out CarParkEntrance way))
                    {
                        found.Add(way);
                        break;   // one to an edge
                    }
                }
            }
            if (found.Count == 0) return found;
            // The way in by the dice, onto a street before an alley; a way out as well, half the time, on another edge.
            found.Sort((p, q) => p.OntoStreet == q.OntoStreet ? 0 : p.OntoStreet ? -1 : 1);
            int streets = found.FindAll(w => w.OntoStreet).Count;
            int pick = (int)(Roll(h, 820U) * (streets > 0 ? streets : found.Count));
            var ways = new List<CarParkEntrance> { found[pick] };
            if (found.Count > 1 && Roll(h, 821U) < ExitChance)
            {
                ways.Add(found[(pick + 1 + (int)(Roll(h, 822U) * (found.Count - 1))) % found.Count]);
            }
            return ways;
        }

        /// <summary>An opening centred on <paramref name="c"/>, if a car can reach it: from a street's carriageway across the pavement, or along an alley.</summary>
        private static bool TryWayIn(PlanWorld plan, PlanBlock block, GroundPatch patch, Vec2 c, Vec2 dir, Vec2 outward, out CarParkEntrance way)
        {
            way = default;
            Vec2 a = c - dir * (DriveWidth * 0.5), b = c + dir * (DriveWidth * 0.5);
            if (plan.OnTutorialLot(c.X, c.Y, 2.0)) return false;
            foreach (Vec2 p in new[] { a, c, b })
            {
                if (KeptClear(p + outward * 0.5, 0.3)) return false;
            }

            // Onto an alley, a passage or the lane round a court, at the car park's own level.
            Vec2 beyond = c + outward * 1.0;
            foreach (GroundPatch other in _patches)
            {
                if (ReferenceEquals(other, patch) || !PlanMath.PointInPolygon(beyond, other.Poly)) continue;
                bool open = other.Use == GroundUse.Passage || other.Use == GroundUse.Lane || other.Use == GroundUse.Alley;
                if (!open) return false;   // into another yard: no way in
                way = new CarParkEntrance(a, b, outward, 0.0);
                return true;
            }

            // Onto a street: the edge on the block's lot line, the kerb straight out across the pavement, along a carriageway, clear of the
            // corners and of whatever stands on the pavement in the plan (a building, a door's or a stair's ground).
            if (block.Outer == null || block.Inner == null || RingDistance(block.Outer, c) > 0.8) return false;
            if (!ToKerb(block, c, outward, out double kerb, out int edge) || kerb < 0.3 || kerb > MostKerbOut) return false;
            foreach (Vec2 side in new[] { a, b })
            {
                if (!ToKerb(block, side, outward, out double k, out int e) || e != edge || Math.Abs(k - kerb) > 1.0) return false;
            }
            Vec2 meets = c + outward * kerb;
            foreach (Vec2 corner in block.Inner)
            {
                if ((corner - meets).Length < DriveFromCorner) return false;
            }
            RoadEdge road = plan.EdgeBetween(block.Poly[edge], block.Poly[(edge + 1) % block.Poly.Count]);
            if (road == null || PedestrianStreets.Is(plan, road) || StepStreets.Is(plan, road)) return false;
            for (double s = 0.5; s < kerb; s += 1.0)
            {
                foreach (Vec2 p in new[] { a, c, b })
                {
                    Vec2 q = p + outward * s;
                    if (KeptClear(q, 0.3) || plan.BuildingAt(q.X, q.Y, 0.3) >= 0) return false;
                }
            }
            way = new CarParkEntrance(a, b, outward, kerb);
            return true;
        }

        /// <summary>How far from a point along a direction the block's kerb (its Inner ring) is, and which of its edges that is.</summary>
        private static bool ToKerb(PlanBlock block, Vec2 from, Vec2 dir, out double distance, out int edge)
        {
            distance = double.MaxValue;
            edge = -1;
            List<Vec2> ring = block.Inner;
            for (int i = 0; i < ring.Count; i++)
            {
                Vec2 p = ring[i], q = ring[(i + 1) % ring.Count], s = q - p;
                double denom = Vec2.Cross(dir, s);
                if (Math.Abs(denom) < 1e-9) continue;
                Vec2 w = p - from;
                double t = Vec2.Cross(w, s) / denom, u = Vec2.Cross(w, dir) / denom;
                if (t < 0.0 || u < 0.0 || u > 1.0 || t >= distance) continue;
                distance = t;
                edge = i;
            }
            return edge >= 0;
        }

        /// <summary>
        /// The bays: one grid of rows along the car park's longest edge, a single row against it, then double rows back to back with an aisle
        /// before each, every bay a cell of its own (so none overlaps another), wholly on the car park, off every building, out of the drive
        /// straight in from each opening.
        /// </summary>
        private static void Bays(PlanWorld plan, GroundPatch patch)
        {
            Vec2[] poly = patch.Poly;
            int n = poly.Length, longest = Longest(poly);
            Vec2 origin = poly[longest], u = (poly[(longest + 1) % n] - origin).Normalized, v = u.Perp;
            double u0 = double.MaxValue, u1 = double.MinValue, v1 = double.MinValue;
            foreach (Vec2 p in poly)
            {
                u0 = Math.Min(u0, Vec2.Dot(p - origin, u));
                u1 = Math.Max(u1, Vec2.Dot(p - origin, u));
                v1 = Math.Max(v1, Vec2.Dot(p - origin, v));
            }
            Vec2 At(double a, double b) => origin + u * a + v * b;
            int slots = (int)((u1 - u0 - 0.8) / BayWidth);
            double v0 = 0.4;
            bool firstBand = true;
            while (v0 + BayLength <= v1)
            {
                bool twin = !firstBand && v0 + BayLength * 2.0 <= v1;
                for (int row = 0; row < (twin ? 2 : 1); row++)
                {
                    double near = v0 + row * BayLength, far = near + BayLength;
                    var placed = new bool[slots];
                    for (int k = 0; k < slots; k++)
                    {
                        double a = u0 + 0.4 + k * BayWidth;
                        Vec2[] bay = { At(a, near), At(a + BayWidth, near), At(a + BayWidth, far), At(a, far) };
                        placed[k] = BayFits(plan, patch, bay);
                        if (placed[k]) patch.Bays.Add(bay);
                    }
                    // A line at each side of a run of bays: between two bays, one line.
                    for (int k = 0; k <= slots; k++)
                    {
                        bool left = k > 0 && placed[k - 1], right = k < slots && placed[k];
                        if (!left && !right) continue;
                        double a = u0 + 0.4 + k * BayWidth;
                        patch.Paint.Add((At(a, near), At(a, far)));
                    }
                }
                v0 += (twin ? BayLength * 2.0 : BayLength) + BayAisle;
                firstBand = false;
            }
        }

        private static bool BayFits(PlanWorld plan, GroundPatch patch, Vec2[] bay)
        {
            Vec2 middle = (bay[0] + bay[2]) * 0.5;
            foreach (Vec2 corner in bay)
            {
                if (!Inside(patch.Poly, corner, 0.2) || plan.BuildingAt(corner.X, corner.Y, 0.3) >= 0) return false;
            }
            if (plan.BuildingAt(middle.X, middle.Y, 0.3) >= 0 || KeptClear(middle, 1.0)) return false;
            foreach (Vec2[] over in patch.Over)
            {
                if (PlanMath.PointInPolygon(middle, over)) return false;
                foreach (Vec2 corner in bay) if (PlanMath.PointInPolygon(corner, over)) return false;
            }
            foreach (CarParkEntrance way in patch.Entrances)
            {
                if (InDrive(way, bay)) return false;
            }
            return true;
        }

        /// <summary>Whether any of a shape lies in the drive straight in from an opening, its width and a margin, the whole depth of the car park.</summary>
        private static bool InDrive(in CarParkEntrance way, Vec2[] shape)
        {
            Vec2 across = way.Out.Perp;
            double half = DriveWidth * 0.5 + 0.3;
            double lo = double.MaxValue, hi = double.MinValue, deepest = double.MinValue;
            foreach (Vec2 p in shape)
            {
                double x = Vec2.Dot(p - way.Middle, across);
                lo = Math.Min(lo, x);
                hi = Math.Max(hi, x);
                deepest = Math.Max(deepest, Vec2.Dot(way.Middle - p, way.Out));
            }
            return deepest > -0.5 && lo < half && hi > -half;
        }

        /// <summary>Whether a point is within <paramref name="reach"/> of the drive in from any of a car park's openings (the first ten metres) or of its drive across the pavement.</summary>
        private static bool InADrive(GroundPatch patch, Vec2 p, double reach)
        {
            foreach (CarParkEntrance way in patch.Entrances)
            {
                Vec2 across = way.Out.Perp;
                double x = Vec2.Dot(p - way.Middle, across), d = Vec2.Dot(way.Middle - p, way.Out);
                if (Math.Abs(x) < DriveWidth * 0.5 + reach && d > -way.KerbOut - reach && d < 10.0) return true;
            }
            return false;
        }

        /// <summary>Takes each opening out of the fence along it.</summary>
        private static void OpenFences(GroundPatch patch)
        {
            foreach (CarParkEntrance way in patch.Entrances)
            {
                Vec2 dir = (way.B - way.A).Normalized;
                for (int r = patch.Fences.Count - 1; r >= 0; r--)
                {
                    FenceRun run = patch.Fences[r];
                    double length = run.Length;
                    if (length < 1e-6) continue;
                    Vec2 along = (run.B - run.A) / length;
                    double t0, t1;
                    if (Math.Abs(Vec2.Dot(along, dir)) >= 0.95 && Math.Abs(Vec2.Cross(along, way.Middle - run.A)) <= 1.0)
                    {
                        double ta = Vec2.Dot(way.A - run.A, along), tb = Vec2.Dot(way.B - run.A, along);
                        t0 = Math.Min(ta, tb) - 0.2;
                        t1 = Math.Max(ta, tb) + 0.2;
                    }
                    else
                    {
                        // A fence that does not run along the opening can still stand across it: the next edge's, where the car park
                        // comes to a sharp corner beside the opening. Whatever of it is in the drive's mouth goes too.
                        t0 = double.MaxValue;
                        t1 = double.MinValue;
                        for (double s = 0.0; s <= length; s += 0.1)
                        {
                            Vec2 p = run.A + along * s - way.Middle;
                            if (Math.Abs(Vec2.Dot(p, dir)) < DriveWidth * 0.5 && Math.Abs(Vec2.Dot(p, way.Out)) < 0.6)
                            {
                                t0 = Math.Min(t0, s - 0.2);
                                t1 = Math.Max(t1, s + 0.2);
                            }
                        }
                    }
                    if (t1 <= 0.0 || t0 >= length) continue;
                    patch.Fences.RemoveAt(r);
                    if (t0 > 1.2)
                    {
                        double gate = run.GateAt >= 0.0 && run.GateAt + FenceRun.GateWidth * 0.5 < t0 ? run.GateAt : -1.0;
                        patch.Fences.Add(new FenceRun(run.A, run.A + along * t0, run.Kind, gate, run.Seed));
                    }
                    if (length - t1 > 1.2)
                    {
                        double gate = run.GateAt >= 0.0 && run.GateAt - FenceRun.GateWidth * 0.5 > t1 ? run.GateAt - t1 : -1.0;
                        patch.Fences.Add(new FenceRun(run.A + along * t1, run.B, run.Kind, gate, run.Seed + 1));
                    }
                }
            }
        }
    }
}
