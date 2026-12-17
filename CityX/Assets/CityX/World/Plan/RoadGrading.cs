using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace CityX.World.Plan
{
    /// <summary>
    /// THE ROADS ARE GRADED INTO THE HILLS (owner, 2026-11-30: "the hills are cool but they are glitchy with highway entrances/exits and streets
    /// that dont line up with other connected streets, these wouldnt be driveable"). The land (PlanFields.RawHeight) is noise that knows nothing
    /// of the roads, and a road draped over it tilted sideways with the hillside: one piece in ten by 13 % or more, a junction's plate spanning
    /// up to 18 m of height. So where there is a road the ground is cut and filled to it:
    ///
    /// - A ROAD IS LEVEL ACROSS, from lot line to lot line (its pavements with it), at its centre line's own height along the land.
    /// - A JUNCTION IS ONE PLANE: it carries its main road's grade through and is level across that road, tilted the other way only as far as
    ///   its side streets need (<see cref="MostAddedGrade"/>): a short side street on a steep hill cannot make up a flat junction's height.
    /// - A road's end lies in its junction's plane, so near a junction it can tilt sideways; the tilt runs out over <see cref="TiltRunMetres"/>.
    /// - Beside a road the ground is eased back into the land over <see cref="BlendMetres"/> past the lot line.
    ///
    /// Everything that asks the ground's height (PlanFields.Height) gets the graded ground once this is set on the fields, which CityPlan does
    /// as soon as the roads are final: the lots, the buildings and everything drawn stand on it. What was laid out before (the roads themselves,
    /// the expressways) saw the land as it was. A pure function of the plan, like all of it.
    /// </summary>
    public sealed class RoadGrading
    {
        /// <summary>
        /// Past a road's lot line the ground eases back into the land over this, metres (times the plan's scale); further where the road
        /// stands far off the land (<see cref="BlendPerMetre"/> for every metre it is cut or filled), so a road levelled across a steep
        /// hillside has a bank beside it and not a wall, up to <see cref="MostBlend"/> times as far.
        /// </summary>
        public const double BlendMetres = 10.0;

        public const double BlendPerMetre = 2.2;

        public const double MostBlend = 2.5;

        /// <summary>The most a junction's being level across its main road may add to a side street's grade, at each of the street's ends.</summary>
        public const double MostAddedGrade = 0.04;

        /// <summary>A road's sideways tilt at a junction is gone this far along it, metres (or by its middle, if it is shorter).</summary>
        public const double TiltRunMetres = 14.0;

        /// <summary>A road eases from its junction's grade into its own over this far, metres (or by its middle, if it is shorter).</summary>
        public const double CurveRunMetres = 22.0;

        /// <summary>The land under a road's centre line is read every this far, metres.</summary>
        public const double ProfileStepMetres = 2.5;

        /// <summary>The land's slope at a junction is measured over this far each way, metres.</summary>
        public const double SlopeReachMetres = 8.0;

        private const double CellMetres = 16.0;

        private sealed class Plate
        {
            public Vec2[] Poly;
            public Vec2 Centre;
            public double Height;
            public Vec2 Slope;   // metres up per metre along x and z
            [NonSerialized] public double X0, Z0, X1, Z1;   // the box round it

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public double At(Vec2 p) => Height + Vec2.Dot(Slope, p - Centre);

            public void Surround()
            {
                X0 = Z0 = double.MaxValue;
                X1 = Z1 = double.MinValue;
                foreach (Vec2 p in Poly)
                {
                    X0 = Math.Min(X0, p.X);
                    Z0 = Math.Min(Z0, p.Y);
                    X1 = Math.Max(X1, p.X);
                    Z1 = Math.Max(Z1, p.Y);
                }
            }

            /// <summary>Whether all of it is further than <paramref name="metres"/> from a point. False says nothing.</summary>
            public bool IsBeyond(double x, double z, double metres)
            {
                double dx = Math.Max(0.0, Math.Max(X0 - x, x - X1)), dz = Math.Max(0.0, Math.Max(Z0 - z, z - Z1));
                return dx * dx + dz * dz > metres * metres;
            }
        }

        private sealed class Ribbon
        {
            public Vec2 A;
            public Vec2 Dir;
            public Vec2 Perp;
            public double T0;
            public double T1;
            public double Half;
            public double Reach;      // half width and pavement: level this far out
            public double[] Road;     // the road's own height along its centre line, every Step from T0
            public double Step;
            public double TiltA;      // metres up per metre to the left, at each end
            public double TiltB;
            public double TiltRun;

            /// <summary>Whether all of it is further than <paramref name="metres"/> from a point.</summary>
            public bool IsBeyond(double x, double z, double metres)
            {
                double dx = x - A.X, dz = z - A.Y;
                double t = dx * Dir.X + dz * Dir.Y, aside = Math.Max(0.0, Math.Abs(dx * Perp.X + dz * Perp.Y) - Half), past = Math.Max(0.0, Math.Max(T0 - t, t - T1));
                return past * past + aside * aside > metres * metres;
            }

            public double At(double t, double side)
            {
                // A smooth curve through the heights (Catmull-Rom), not straight lines between them: a kink every few metres would show in
                // every pavement and stripe laid along the road, whose own pieces end elsewhere.
                double at = (t - T0) / Step;
                int last = Road.Length - 1;
                int i = Math.Min(last - 1, Math.Max(0, (int)at));
                double f = at - i;
                double p0 = i > 0 ? Road[i - 1] : 2.0 * Road[0] - Road[1], p1 = Road[i], p2 = Road[i + 1], p3 = i + 2 <= last ? Road[i + 2] : 2.0 * Road[last] - Road[last - 1];
                double road = 0.5 * (2.0 * p1 + (p2 - p0) * f + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * f * f + (3.0 * p1 - p0 - 3.0 * p2 + p3) * f * f * f);
                double tilt = TiltA * Fade((t - T0) / TiltRun) + TiltB * Fade((T1 - t) / TiltRun);
                return road + tilt * side;
            }
        }

        private readonly PlanFields _fields;
        private readonly double _pavement;
        private readonly double _blend;
        private readonly double _reach;
        private readonly Plate[] _plates;
        private readonly Ribbon[] _ribbons;
        // The roads and junctions within reach of each cell: a plate is ~index, a ribbon its index. Cell c's are _near[_from[c]] up to _near[_from[c + 1]].
        [NonSerialized] private int[] _from = new int[1], _near = new int[0];
        private int _cellX0, _cellZ0, _cellsWide, _cellsDeep;

        /// <summary>How many roads and junctions are graded.</summary>
        public int Count => _plates.Length + _ribbons.Length;

        private RoadGrading(PlanFields fields, PlanConfig cfg, List<Plate> plates, List<Ribbon> ribbons)
        {
            _fields = fields;
            _pavement = cfg.SidewalkWidth;
            _blend = BlendMetres * cfg.Scale;
            _reach = _pavement + _blend * MostBlend;
            _plates = plates.ToArray();
            _ribbons = ribbons.ToArray();
            Index();
        }

        /// <summary>The grading of <paramref name="data"/>'s roads as <paramref name="geometry"/> lays them on the land <paramref name="fields"/> gives.</summary>
        public static RoadGrading Build(CityPlanData data, PlanGeometry geometry, PlanFields fields)
        {
            var planeOf = new Plate[data.Nodes.Count];
            var plates = new List<Plate>();
            Dictionary<int, Plate> shared = SharedPlanes(data, geometry, fields);
            foreach (RoadNode node in data.Nodes)
            {
                JunctionGeometry junction = geometry.Junctions[node.Id];
                if (junction?.Plate == null) continue;
                Plate plate = shared.TryGetValue(node.Id, out Plate plane)
                    ? new Plate { Centre = plane.Centre, Height = plane.Height, Slope = plane.Slope }
                    : new Plate { Centre = node.P, Height = fields.RawHeight(node.P.X, node.P.Y), Slope = PlateSlope(node, geometry, fields) };
                plate.Poly = junction.Plate;
                planeOf[node.Id] = plate;
                plates.Add(plate);
            }

            var ribbons = new List<Ribbon>();
            var laid = new List<EdgeGeometry>();
            foreach (EdgeGeometry g in geometry.Edges)
            {
                if (g == null || g.Edge.Bridge) continue;   // a bridge's deck stands over the land it spans
                double t0 = g.TrimA, t1 = g.Length - g.TrimB;
                if (t1 - t0 < 0.05) continue;
                int steps = Math.Max(1, (int)Math.Ceiling((t1 - t0) / ProfileStepMetres));
                var ribbon = new Ribbon
                {
                    A = g.A,
                    Dir = g.Dir,
                    Perp = g.Dir.Perp,
                    T0 = t0,
                    T1 = t1,
                    Half = g.HalfWidth,
                    Reach = g.HalfWidth + data.Config.SidewalkWidth,
                    Step = (t1 - t0) / steps,
                    TiltRun = Math.Max(0.5, Math.Min(TiltRunMetres, (t1 - t0) * 0.5)),
                };
                laid.Add(g);
                ribbons.Add(ribbon);
            }
            Parallel.For(0, ribbons.Count, k =>
            {
                Ribbon ribbon = ribbons[k];
                EdgeGeometry g = laid[k];
                double t0 = ribbon.T0, t1 = ribbon.T1;
                var land = new double[(int)Math.Round((t1 - t0) / ribbon.Step) + 1];
                for (int i = 0; i < land.Length; i++)
                {
                    Vec2 p = g.A + g.Dir * (t0 + ribbon.Step * i);
                    land[i] = fields.RawHeight(p.X, p.Y);
                }
                Plate a = planeOf[g.Edge.A.Id], b = planeOf[g.Edge.B.Id];
                if (a != null) ribbon.TiltA = Vec2.Dot(a.Slope, ribbon.Perp);
                if (b != null) ribbon.TiltB = Vec2.Dot(b.Slope, ribbon.Perp);
                ribbon.Road = Profile(land, ribbon.Step,
                    a != null, a != null ? a.At(g.A + g.Dir * t0) : 0.0, a != null ? Vec2.Dot(a.Slope, g.Dir) : 0.0,
                    b != null, b != null ? b.At(g.A + g.Dir * t1) : 0.0, b != null ? Vec2.Dot(b.Slope, g.Dir) : 0.0);
            });
            return new RoadGrading(fields, data.Config, plates, ribbons);
        }

        /// <summary>
        /// A road's heights along its centre line from the land's under it (<paramref name="land"/>, every <paramref name="step"/> metres
        /// between its two ends). It keeps the land's own grade, but:
        /// - it LEAVES EACH JUNCTION AT THE JUNCTION'S OWN GRADE and comes to the land's steadily over <see cref="CurveRunMetres"/> (a
        ///   vertical curve, as at the foot and the head of a hill street). It used to leave with a kink: a level plate, then a 40 % street,
        ///   a crest no pavement's or kerb's pieces followed alike.
        /// - what that leaves it short of its far junction's height is made up evenly along its whole length.
        /// </summary>
        public static double[] Profile(double[] land, double step, bool plateA, double heightA, double gradeA, bool plateB, double heightB, double gradeB)
        {
            int last = land.Length - 1;
            double length = step * last, run = Math.Max(step, Math.Min(CurveRunMetres, length * 0.5));
            var road = new double[land.Length];
            road[0] = plateA ? heightA : land[0];
            for (int i = 0; i < last; i++)
            {
                double middle = (i + 0.5) * step, grade = (land[i + 1] - land[i]) / step;
                if (plateA && middle < run) grade = gradeA + (grade - gradeA) * (middle / run);
                if (plateB && length - middle < run) grade = gradeB + (grade - gradeB) * ((length - middle) / run);
                road[i + 1] = road[i] + grade * step;
            }
            double off = plateB ? heightB - road[last] : plateA ? 0.0 : land[last] - road[last];
            for (int i = 1; i <= last; i++)
            {
                road[i] += off * i / last;
            }
            return road;
        }

        /// <summary>
        /// JUNCTIONS SO CLOSE THEIR PLATES RUN INTO EACH OTHER SHARE ONE PLANE. Where a road between two junctions is all plate (its ribbon
        /// trimmed away to nothing), each junction on a plane of its own left a step where the two plates met: 2.5 m high on one hillside.
        /// Such junctions are grouped, and the group's plane runs through the land at its two furthest junctions, tilted across that line as
        /// the rest of them lie (level across it when there are only the two).
        /// </summary>
        private static Dictionary<int, Plate> SharedPlanes(CityPlanData data, PlanGeometry geometry, PlanFields fields)
        {
            var group = new int[data.Nodes.Count];
            for (int i = 0; i < group.Length; i++) group[i] = i;
            int Find(int i)
            {
                while (group[i] != i) i = group[i] = group[group[i]];
                return i;
            }
            bool any = false;
            foreach (EdgeGeometry g in geometry.Edges)
            {
                if (g == null || g.Edge.Bridge || g.Length - g.TrimA - g.TrimB > g.Length * 0.05 + 0.05) continue;
                if (geometry.Junctions[g.Edge.A.Id]?.Plate == null || geometry.Junctions[g.Edge.B.Id]?.Plate == null) continue;
                group[Find(g.Edge.A.Id)] = Find(g.Edge.B.Id);
                any = true;
            }
            var planes = new Dictionary<int, Plate>();
            if (!any) return planes;
            var members = new Dictionary<int, List<RoadNode>>();
            foreach (RoadNode node in data.Nodes)
            {
                int root = Find(node.Id);
                if (!members.TryGetValue(root, out List<RoadNode> list)) members[root] = list = new List<RoadNode>();
                list.Add(node);
            }
            foreach (List<RoadNode> nodes in members.Values)
            {
                if (nodes.Count < 2) continue;
                RoadNode a = nodes[0], b = nodes[1];
                double furthest = -1.0;
                for (int i = 0; i < nodes.Count; i++)
                {
                    for (int j = i + 1; j < nodes.Count; j++)
                    {
                        double d = (nodes[i].P - nodes[j].P).SqrLength;
                        if (d > furthest)
                        {
                            furthest = d;
                            a = nodes[i];
                            b = nodes[j];
                        }
                    }
                }
                double length = Math.Sqrt(Math.Max(furthest, 1e-12));
                Vec2 along = (b.P - a.P) / length, across = along.Perp;
                double low = fields.RawHeight(a.P.X, a.P.Y), grade = (fields.RawHeight(b.P.X, b.P.Y) - low) / length;
                double sum = 0.0, weight = 0.0;
                foreach (RoadNode node in nodes)
                {
                    double t = Vec2.Dot(node.P - a.P, along), s = Vec2.Dot(node.P - a.P, across);
                    sum += (fields.RawHeight(node.P.X, node.P.Y) - (low + grade * t)) * s;
                    weight += s * s;
                }
                var plane = new Plate { Centre = a.P, Height = low, Slope = along * grade + across * (weight > 1.0 ? sum / weight : 0.0) };
                foreach (RoadNode node in nodes) planes[node.Id] = plane;
            }
            return planes;
        }

        /// <summary>
        /// A junction's plane: the land's own grade along its main road (the two of its roads most nearly in line, the bigger roads first),
        /// and across it only as much of the land's slope as its side streets need to keep within <see cref="MostAddedGrade"/>. A bridge is
        /// always the main road and its junction never tilts across it: a deck is level across.
        /// </summary>
        private static Vec2 PlateSlope(RoadNode node, PlanGeometry geometry, PlanFields fields)
        {
            var roads = new List<EdgeGeometry>(node.Edges.Count);
            foreach (RoadEdge e in node.Edges)
            {
                if (e.Alive && geometry.Edges[e.Id] != null) roads.Add(geometry.Edges[e.Id]);
            }
            if (roads.Count == 0) return new Vec2(0.0, 0.0);

            double r = SlopeReachMetres;
            var land = new Vec2(
                (fields.RawHeight(node.P.X + r, node.P.Y) - fields.RawHeight(node.P.X - r, node.P.Y)) / (2.0 * r),
                (fields.RawHeight(node.P.X, node.P.Y + r) - fields.RawHeight(node.P.X, node.P.Y - r)) / (2.0 * r));

            Vec2 main = Away(roads[0], node);
            double best = double.MinValue;
            bool bridge = false;
            for (int i = 0; i < roads.Count; i++)
            {
                bridge |= roads[i].Edge.Bridge;
                for (int j = i + 1; j < roads.Count; j++)
                {
                    Vec2 di = Away(roads[i], node), dj = Away(roads[j], node);
                    double score = -Vec2.Dot(di, dj) + 0.4 * (Rank(roads[i].Edge) + Rank(roads[j].Edge));
                    if (score > best && (di - dj).SqrLength > 1e-6)
                    {
                        best = score;
                        main = (di - dj).Normalized;
                    }
                }
            }
            double alongGrade = Vec2.Dot(land, main);
            foreach (EdgeGeometry g in roads)
            {
                if (!g.Edge.Bridge) continue;
                // The deck runs straight from this junction's height to the far one's: the plane has the deck's own grade, so the two meet.
                main = Away(g, node);
                RoadNode far = g.Edge.Other(node);
                alongGrade = g.Length > 1e-6 ? (fields.RawHeight(far.P.X, far.P.Y) - fields.RawHeight(node.P.X, node.P.Y)) / g.Length : 0.0;
            }

            Vec2 across = main.Perp;
            double acrossGrade = Vec2.Dot(land, across);
            double keep = 0.0;   // how much of the land's slope across the main road the plane keeps, 0 to 1
            if (!bridge)
            {
                foreach (EdgeGeometry g in roads)
                {
                    double trim = g.Edge.A == node ? g.TrimA : g.TrimB;
                    double length = g.Length - g.TrimA - g.TrimB;
                    double rise = Math.Abs(acrossGrade * Vec2.Dot(across, Away(g, node))) * trim;   // what a flat plane takes from this road's end
                    if (rise > 1e-6)
                    {
                        keep = Math.Max(keep, 1.0 - MostAddedGrade * Math.Max(0.0, length) / rise);
                    }
                }
            }
            return main * alongGrade + across * (acrossGrade * Math.Min(1.0, keep));
        }

        private static Vec2 Away(EdgeGeometry g, RoadNode node) => g.Edge.A == node ? g.Dir : -g.Dir;

        private static double Rank(RoadEdge e) => e.Bridge ? 4.0 : e.Class == RoadClass.Boulevard ? 2.0 : e.Class == RoadClass.Arterial ? 1.0 : 0.0;

        /// <summary>
        /// Files each road and junction under every cell it may be asked from: those it comes within reach of, not all of the box round it (a long
        /// road at a slant has most of its box to itself, and every point of ground there would measure it for nothing).
        /// </summary>
        private void Index()
        {
            int all = _plates.Length + _ribbons.Length;
            if (all == 0) return;
            // The plates first: where a short road's end runs on under its junction's plate, the plate's plane is the ground.
            var boxes = new int[all * 4];
            int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue;
            for (int i = 0; i < all; i++)
            {
                double x0, z0, x1, z1;
                if (i < _plates.Length)
                {
                    Plate plate = _plates[i];
                    plate.Surround();
                    x0 = plate.X0;
                    z0 = plate.Z0;
                    x1 = plate.X1;
                    z1 = plate.Z1;
                }
                else
                {
                    Ribbon r = _ribbons[i - _plates.Length];
                    Vec2 a = r.A + r.Dir * r.T0, b = r.A + r.Dir * r.T1;
                    x0 = Math.Min(a.X, b.X) - r.Half;
                    z0 = Math.Min(a.Y, b.Y) - r.Half;
                    x1 = Math.Max(a.X, b.X) + r.Half;
                    z1 = Math.Max(a.Y, b.Y) + r.Half;
                }
                int cx0 = boxes[i * 4] = Cell(x0 - _reach), cz0 = boxes[i * 4 + 1] = Cell(z0 - _reach);
                int cx1 = boxes[i * 4 + 2] = Cell(x1 + _reach), cz1 = boxes[i * 4 + 3] = Cell(z1 + _reach);
                minX = Math.Min(minX, cx0);
                maxX = Math.Max(maxX, cx1);
                minZ = Math.Min(minZ, cz0);
                maxZ = Math.Max(maxZ, cz1);
            }
            _cellX0 = minX;
            _cellZ0 = minZ;
            _cellsWide = maxX - minX + 1;
            _cellsDeep = maxZ - minZ + 1;

            // Which cell, which of them; then laid out cell by cell in one run of numbers, each cell's in the order above.
            var cellOf = new List<int>(all * 64);
            var idOf = new List<int>(all * 64);
            _from = new int[_cellsWide * _cellsDeep + 1];
            double far = _reach + CellMetres * 0.7072 + 1e-3;   // from a cell's middle: past this, all of the cell is out of reach
            for (int i = 0; i < all; i++)
            {
                bool isPlate = i < _plates.Length;
                for (int cx = boxes[i * 4]; cx <= boxes[i * 4 + 2]; cx++)
                {
                    double x = (cx + 0.5) * CellMetres;
                    for (int cz = boxes[i * 4 + 1]; cz <= boxes[i * 4 + 3]; cz++)
                    {
                        double z = (cz + 0.5) * CellMetres;
                        if (isPlate ? _plates[i].IsBeyond(x, z, far) : _ribbons[i - _plates.Length].IsBeyond(x, z, far)) continue;
                        int cell = (cz - minZ) * _cellsWide + (cx - minX);
                        cellOf.Add(cell);
                        idOf.Add(isPlate ? ~i : i - _plates.Length);
                        _from[cell + 1]++;
                    }
                }
            }
            for (int cell = 0; cell < _from.Length - 1; cell++) _from[cell + 1] += _from[cell];
            var next = new int[_from.Length];
            Array.Copy(_from, next, next.Length);
            _near = new int[cellOf.Count];
            for (int k = 0; k < cellOf.Count; k++) _near[next[cellOf[k]]++] = idOf[k];
        }

        private static int Cell(double v) => (int)Math.Floor(v / CellMetres);

        /// <summary>
        /// The ground at (<paramref name="x"/>, <paramref name="z"/>): a road's or a junction's own surface on it, the nearest ones' between
        /// them (each weighing by how near it is) out to the lot line, and from there eased back into the land.
        /// </summary>
        public double Height(double x, double z)
        {
            int cellX = Cell(x) - _cellX0, cellZ = Cell(z) - _cellZ0;
            if (cellX < 0 || cellZ < 0 || cellX >= _cellsWide || cellZ >= _cellsDeep)
            {
                return _fields.RawHeight(x, z);
            }
            int cell = cellZ * _cellsWide + cellX, from = _from[cell], to = _from[cell + 1];
            var p = new Vec2(x, z);
            double nearest = double.MaxValue, weights = 0.0, sum = 0.0;
            double reach = _reach, beyond = reach + 1e-3;   // further off than this from a plate's box, it is further than the reach from the plate
            for (int k = from; k < to; k++)
            {
                int id = _near[k];
                double distance, height;
                if (id < 0)
                {
                    Plate plate = _plates[~id];
                    if (x < plate.X0 - beyond || x > plate.X1 + beyond || z < plate.Z0 - beyond || z > plate.Z1 + beyond) continue;
                    distance = DistanceTo(plate.Poly, x, z);
                    if (distance >= reach) continue;
                    height = plate.At(p);
                }
                else
                {
                    Ribbon r = _ribbons[id];
                    double dx = x - r.A.X, dz = z - r.A.Y;
                    double t = dx * r.Dir.X + dz * r.Dir.Y, side = dx * r.Perp.X + dz * r.Perp.Y;
                    double past = t < r.T0 ? r.T0 - t : t > r.T1 ? t - r.T1 : 0.0;
                    double out_ = Math.Abs(side) - r.Half;
                    if (out_ < 0.0) out_ = 0.0;
                    if (out_ >= beyond || past >= beyond) continue;
                    distance = past > 0.0 ? Math.Sqrt(past * past + out_ * out_) : out_;
                    if (distance >= reach) continue;
                    height = r.At(t < r.T0 ? r.T0 : t > r.T1 ? r.T1 : t, side < -r.Reach ? -r.Reach : side > r.Reach ? r.Reach : side);
                }
                if (distance <= 1e-9)
                {
                    return height;
                }
                double w = (reach - distance) / (reach * distance);
                w *= w;
                weights += w;
                sum += w * height;
                if (distance < nearest) nearest = distance;
            }
            if (weights <= 0.0)
            {
                return _fields.RawHeight(x, z);
            }
            double graded = sum / weights;
            if (nearest <= _pavement)
            {
                return graded;
            }
            double land = _fields.RawHeight(x, z);
            double over = Math.Min(_blend * MostBlend, Math.Max(_blend, Math.Abs(graded - land) * BlendPerMetre));
            return land + (graded - land) * Fade((nearest - _pavement) / over);
        }

        /// <summary>1 at 0 falling smoothly to 0 at 1.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Fade(double t)
        {
            if (t <= 0.0) return 1.0;
            if (t >= 1.0) return 0.0;
            return 1.0 - t * t * (3.0 - 2.0 * t);
        }

        /// <summary>How far a point is outside <paramref name="poly"/>: 0 inside it.</summary>
        private static double DistanceTo(Vec2[] poly, double px, double py)
        {
            // (In plain numbers, as PlanMath.DistanceToSegment is: asked for every junction near every point of ground.)
            bool inside = false;
            double best = double.MaxValue;
            int last = poly.Length - 1;
            double ax = poly[last].X, ay = poly[last].Y;
            for (int i = 0; i <= last; i++)
            {
                double bx = poly[i].X, by = poly[i].Y;
                double abX = bx - ax, abY = by - ay, apX = px - ax, apY = py - ay;
                if ((ay > py) != (by > py) && px < abX * apY / abY + ax)
                {
                    inside = !inside;
                }
                // (How far along the side the nearest point is, 0 to 1; divided out only where it is between the corners.)
                double length = abX * abX + abY * abY, ahead = apX * abX + apY * abY;
                double t = ahead <= 0.0 || length <= 1e-12 ? 0.0 : ahead >= length ? 1.0 : ahead / length;
                double dX = px - (ax + abX * t), dY = py - (ay + abY * t);
                double d = dX * dX + dY * dY;
                if (d < best) best = d;
                ax = bx;
                ay = by;
            }
            return inside ? 0.0 : Math.Sqrt(best);
        }
    }
}
