using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>
    /// AN OPEN BLOCK'S GROUND AS BUILT, LEVELLED: one or more level terraces stepping up the block's own fall line, inside the edge of its
    /// lots (PlanBlock.Outer; the pavement round it stays at its street's grade). Each terrace lies at the LOWEST height its street has
    /// along the terrace's own stretch of that edge, so it meets the pavement there with no step and stands under it everywhere else:
    /// a retaining wall holds the street, or the terrace above, over it.
    /// </summary>
    public sealed class BlockTerraces
    {
        public readonly int Block;

        /// <summary>The edge of the block's lots, counter-clockwise.</summary>
        public readonly Vec2[] Ring;

        /// <summary>The way the block climbs, level, a unit; the terraces are the bands across it.</summary>
        public readonly Vec2 Uphill;

        /// <summary>Where each terrace begins along <see cref="Uphill"/> (Vec2.Dot(Uphill, p)), the lowest first, and one more: where the last ends.</summary>
        public readonly double[] Edges;

        /// <summary>Each terrace's height (the ground as built), the lowest first; never falling uphill.</summary>
        public readonly double[] Heights;

        public readonly double X0, Z0, X1, Z1;

        /// <summary>
        /// The ring cut into triangles, each counter-clockwise: what is inside the block is what is inside one of these, for whoever
        /// asks (<see cref="Holds"/>) and for whoever lays its paving (the lots' edge is an inset, and an inset can fold over itself
        /// at a sharp corner: two ways of asking what is inside it would not agree there).
        /// </summary>
        public readonly Vec2[][] Triangles;

        public int Count => Heights.Length;

        internal BlockTerraces(int block, Vec2[] ring, Vec2 uphill, double[] edges, double[] heights)
        {
            Block = block;
            Ring = ring;
            Uphill = uphill;
            Edges = edges;
            Heights = heights;
            X0 = Z0 = double.MaxValue;
            X1 = Z1 = double.MinValue;
            foreach (Vec2 p in ring)
            {
                X0 = Math.Min(X0, p.X);
                X1 = Math.Max(X1, p.X);
                Z0 = Math.Min(Z0, p.Y);
                Z1 = Math.Max(Z1, p.Y);
            }
            int[] t = PlanMath.Triangulate(ring);
            Triangles = new Vec2[t.Length / 3][];
            for (int k = 0; k + 2 < t.Length; k += 3)
            {
                var triangle = new[] { ring[t[k]], ring[t[k + 1]], ring[t[k + 2]] };
                if (PlanMath.SignedArea(triangle) < 0.0) Array.Reverse(triangle);
                Triangles[k / 3] = triangle;
            }
        }

        /// <summary>Which terrace a point of the block is on (by its place along the fall line alone: ask <see cref="Holds"/> whether it is in the block).</summary>
        public int TerraceAt(Vec2 p)
        {
            double s = Vec2.Dot(Uphill, p);
            int k = 0;
            while (k + 1 < Heights.Length && s >= Edges[k + 1]) k++;
            return k;
        }

        public double HeightAt(Vec2 p) => Heights[TerraceAt(p)];

        public bool Holds(Vec2 p)
        {
            if (p.X < X0 || p.X > X1 || p.Y < Z0 || p.Y > Z1) return false;
            foreach (Vec2[] t in Triangles)
            {
                if (Vec2.Cross(t[1] - t[0], p - t[0]) >= 0.0 && Vec2.Cross(t[2] - t[1], p - t[1]) >= 0.0 && Vec2.Cross(t[0] - t[2], p - t[2]) >= 0.0) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// THE OPEN BLOCKS CUT LEVEL INTO THE LAND (owner, 2026-12-10, of a square on a hillside with its benches sunk in the paving and floating
    /// over it: "plazas like this really shouldnt be on slanted parts of the terrain"; "dont be afraid to dig into or flatten parts of the
    /// terrain to make the manmade stuff fit in and be functional thats how humans would shape the terrain in a real city"; "this is
    /// supposed to have a layered chongqing look so streets with plazas below them stuff like that isnt an issue"). A second layer on the
    /// roads' grading (RoadGrading): PlanFields.Height is a terrace's level inside a levelled block and the graded ground everywhere else.
    /// Set by the plan as soon as the open blocks are chosen.
    /// </summary>
    public sealed class OpenTerraces
    {
        /// <summary>An open block rising less than this round its edge is left lying as the land does, metres.</summary>
        public const double LeastRise = 0.4;

        /// <summary>A terrace stands at most about this far over the one below (a storey), and is at least this deep along the fall line, metres.</summary>
        public const double MostStep = 3.2, LeastDepth = 9.0;

        /// <summary>Two terraces whose levels differ by less than this are one, metres (a step a body takes without stairs is no wall).</summary>
        public const double SameLevel = 0.35;

        /// <summary>The streets' heights are read every this far round a block's edge, metres.</summary>
        private const double EdgeStep = 1.0;

        private const double CellMetres = 32.0;

        private readonly Dictionary<long, int[]> _cells = new Dictionary<long, int[]>(PackedKeys.Same);
        private readonly BlockTerraces[] _blocks;
        private readonly Dictionary<int, BlockTerraces> _byBlock = new Dictionary<int, BlockTerraces>();

        public IReadOnlyList<BlockTerraces> Blocks => _blocks;

        private OpenTerraces(List<BlockTerraces> blocks)
        {
            _blocks = blocks.ToArray();
            var cells = new Dictionary<long, List<int>>(PackedKeys.Same);
            for (int i = 0; i < _blocks.Length; i++)
            {
                BlockTerraces b = _blocks[i];
                _byBlock[b.Block] = b;
                for (int cz = Cell(b.Z0); cz <= Cell(b.Z1); cz++)
                {
                    for (int cx = Cell(b.X0); cx <= Cell(b.X1); cx++)
                    {
                        long key = Key(cx, cz);
                        if (!cells.TryGetValue(key, out List<int> list)) cells[key] = list = new List<int>();
                        list.Add(i);
                    }
                }
            }
            foreach (KeyValuePair<long, List<int>> pair in cells) _cells[pair.Key] = pair.Value.ToArray();
        }

        private static int Cell(double v) => (int)Math.Floor(v / CellMetres);

        private static long Key(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

        /// <summary>The terraces of a block; null for one that is not levelled.</summary>
        public BlockTerraces Of(int block) => _byBlock.TryGetValue(block, out BlockTerraces terraces) ? terraces : null;

        /// <summary>The levelled block a point is in; null outside them all.</summary>
        public BlockTerraces At(double x, double z)
        {
            if (!_cells.TryGetValue(Key(Cell(x), Cell(z)), out int[] near)) return null;
            var p = new Vec2(x, z);
            foreach (int i in near)
            {
                if (_blocks[i].Holds(p)) return _blocks[i];
            }
            return null;
        }

        public bool TryHeight(double x, double z, out double height)
        {
            BlockTerraces block = At(x, z);
            height = block != null ? block.HeightAt(new Vec2(x, z)) : 0.0;
            return block != null;
        }

        /// <summary>Levels every open block of <paramref name="data"/> that rises enough to want it, on the streets as <paramref name="street"/> grades them.</summary>
        public static OpenTerraces Build(CityPlanData data, Func<double, double, double> street)
        {
            var blocks = new List<BlockTerraces>();
            foreach (int index in data.PlazaBlocks)
            {
                BlockTerraces terraces = Level(index, data.Blocks[index], street);
                if (terraces != null) blocks.Add(terraces);
            }
            return new OpenTerraces(blocks);
        }

        /// <summary>One block's terraces; null when it rises too little to level, or has no edge to its lots.</summary>
        public static BlockTerraces Level(int index, PlanBlock block, Func<double, double, double> street)
        {
            if (block.Outer == null || block.Outer.Count < 3) return null;
            var ring = new List<Vec2>(block.Outer);
            if (PlanMath.SignedArea(ring) < 0.0) ring.Reverse();

            // The streets' heights round the edge, and the plane nearest to them: its slope is the way the block climbs.
            var points = new List<Vec2>();
            var heights = new List<double>();
            for (int i = 0; i < ring.Count; i++)
            {
                Vec2 a = ring[i], b = ring[(i + 1) % ring.Count];
                int steps = Math.Max(1, (int)Math.Ceiling((b - a).Length / EdgeStep));
                for (int k = 0; k < steps; k++)
                {
                    Vec2 p = a + (b - a) * ((double)k / steps);
                    points.Add(p);
                    heights.Add(street(p.X, p.Y));
                }
            }
            double low = double.MaxValue, high = double.MinValue;
            foreach (double h in heights)
            {
                low = Math.Min(low, h);
                high = Math.Max(high, h);
            }
            if (high - low < LeastRise) return null;
            Vec2 uphill = Slope(points, heights);
            if (uphill.Length < 1e-9) return null;
            uphill = uphill / uphill.Length;

            double s0 = double.MaxValue, s1 = double.MinValue;
            foreach (Vec2 p in points)
            {
                double s = Vec2.Dot(uphill, p);
                s0 = Math.Min(s0, s);
                s1 = Math.Max(s1, s);
            }
            int count = Math.Max(1, Math.Min((int)Math.Ceiling((high - low) / MostStep), (int)Math.Floor((s1 - s0) / LeastDepth)));
            // An odd number of them: the block's middle, where a square's fountain or tower stands, is then the middle of a terrace and
            // not the wall between two.
            if (count % 2 == 0) count = (count + 1) * LeastDepth <= s1 - s0 ? count + 1 : count - 1;
            var edges = new double[count + 1];
            for (int k = 0; k <= count; k++) edges[k] = s0 + (s1 - s0) * k / count;
            edges[0] = double.NegativeInfinity;
            edges[count] = double.PositiveInfinity;

            // Each terrace at the lowest its street stands along the terrace's own stretch of the edge. None may stand under the one
            // below it, nor a hair over it: where one would, the lower of the two comes down to it, or the upper down to the lower (down,
            // never up: a terrace raised would stand over its own street).
            var levels = new double[count];
            for (int k = 0; k < count; k++) levels[k] = double.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                double s = Vec2.Dot(uphill, points[i]);
                int k = 0;
                while (k + 1 < count && s >= edges[k + 1]) k++;
                levels[k] = Math.Min(levels[k], heights[i]);
            }
            for (int k = 0; k < count; k++)
            {
                if (levels[k] == double.MaxValue) levels[k] = k > 0 ? levels[k - 1] : low;
            }
            for (int k = count - 2; k >= 0; k--)
            {
                levels[k] = Math.Min(levels[k], levels[k + 1]);
            }
            for (int k = 1; k < count; k++)
            {
                if (levels[k] < levels[k - 1] + SameLevel) levels[k] = levels[k - 1];
            }
            return new BlockTerraces(index, ring.ToArray(), uphill, edges, levels);
        }

        /// <summary>The slope of the plane nearest a set of heights (least squares): metres up per metre along x and z.</summary>
        private static Vec2 Slope(List<Vec2> points, List<double> heights)
        {
            int n = points.Count;
            double mx = 0.0, mz = 0.0, mh = 0.0;
            for (int i = 0; i < n; i++)
            {
                mx += points[i].X;
                mz += points[i].Y;
                mh += heights[i];
            }
            mx /= n;
            mz /= n;
            mh /= n;
            double xx = 0.0, xz = 0.0, zz = 0.0, xh = 0.0, zh = 0.0;
            for (int i = 0; i < n; i++)
            {
                double x = points[i].X - mx, z = points[i].Y - mz, h = heights[i] - mh;
                xx += x * x;
                xz += x * z;
                zz += z * z;
                xh += x * h;
                zh += z * h;
            }
            double det = xx * zz - xz * xz;
            return Math.Abs(det) < 1e-9 ? new Vec2(0.0, 0.0) : new Vec2((xh * zz - zh * xz) / det, (zh * xx - xh * xz) / det);
        }
    }
}
