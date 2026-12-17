using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CityX.World.Plan
{
    /// <summary>A piece of land completely surrounded by roads, as a counter-clockwise polygon along the road centrelines.</summary>
    public sealed class PlanBlock
    {
        public List<Vec2> Poly = new List<Vec2>();

        /// <summary>The class of the road along edge i (from Poly[i] to Poly[i+1]).</summary>
        public List<RoadClass> EdgeClass = new List<RoadClass>();

        public double Area;

        /// <summary>The block shrunk by each road's half width: where the kerb stands. Same vertex count as Poly (null if the inset failed).</summary>
        public List<Vec2> Inner;

        /// <summary>The block shrunk by half width plus pavement: the edge of the lots. Same vertex count as Poly.</summary>
        public List<Vec2> Outer;

        /// <summary>
        /// <see cref="Inner"/> cut into triangles (three indices each): the block is paved as ONE surface from the kerb to the walls of its buildings
        /// (CitySurfaceBuilder), and a concave block cannot be drawn as a fan. Null when there is no kerb line, or for a block that <see cref="Encloses"/>
        /// another (its middle is the island's).
        /// </summary>
        public int[] InnerTriangles;

        /// <summary>The block is paved kerb to kerb (it has an outline to pave and no island inside it).</summary>
        public bool Paved => InnerTriangles != null;

        /// <summary>
        /// Another block lies inside this one's outline: a loop of road standing alone in the middle of it, which the block's outline does not go
        /// round (a face of the road graph with a hole in it). Cutting lots from the outline would lay them over the island's own buildings, so such a
        /// block keeps its pavement and is left open ground. Seen with seed 87650022 (CityScale classic): one plot 432 m long over an island's houses.
        /// </summary>
        public bool Encloses;

        /// <summary>A pedestrian plaza: no lots, the whole block paved and furnished (Amenities.ChoosePlazas, CitySurfaceBuilder).</summary>
        public bool Plaza;

        /// <summary>A shopping mall takes the whole block as one lot (Amenities.ChooseMalls).</summary>
        public bool Mall;

        /// <summary>A mall's parking: always the open-air lot round it, now and then a garage beside it as well (MallParking).</summary>
        public MallParking MallParking;

        /// <summary>The stairway straight across this steep block (an index into CityPlanData.StairLanes), or -1 (StairLanes).</summary>
        public int StairLane = -1;

        /// <summary>The alleys left open between this block's lots, and the open ground in its middle (LotSubdivider, "the inside of a block"); null for none.</summary>
        public List<BlockAlley> Alleys;
        public List<BlockCourt> Courts;

        /// <summary>The pieces of this block no lot could be cut from, under an expressway's decks and beside them (convex, counter-clockwise); null for none. BlockGrounds gives them a use.</summary>
        public List<Vec2[]> Leftovers;

        /// <summary>The pieces of this block the monorail keeps clear where it goes through the block (convex, counter-clockwise); null for none. A strip of open ground under the line.</summary>
        public List<Vec2[]> Strips;
    }

    /// <summary>What runs along one edge of a lot.</summary>
    public enum LotEdge : byte
    {
        Party = 0,
        Street = 1,
        Alley = 2,
    }

    /// <summary>
    /// One building plot: the lot a block was cut into, and the footprint set back inside it.
    /// Walls are the edges of <see cref="Footprint"/>; edge <see cref="FrontEdge"/> faces the street.
    /// </summary>
    public sealed class PlanLot
    {
        public int Id;
        public Vec2[] Lot;
        public Vec2[] Footprint;
        public int FrontEdge;
        public double Area;
        public int BlockIndex;

        public double Population;
        public double Height;

        /// <summary>The district scale this lot was cut at (see CityScale): how much bigger than the classic city, and how much taller.</summary>
        public double Scale = 1.0;
        public double HeightScale = 1.0;
        public RoadClass FrontClass;

        /// <summary>What runs along each edge of <see cref="Lot"/> (edge i from corner i to the next): a street, an alley, or nothing (a neighbour, a court, an expressway's land). Null for a lot cut before there were alleys (a mall's, a court's car park).</summary>
        public LotEdge[] Edges;

        /// <summary>
        /// Downtown (LotSubdivider.StreetWallPopulation): the building fills its lot to the lot lines it shares with its neighbours, so the street
        /// is lined by one continuous wall of buildings with party walls between them, instead of a row of detached blocks with gaps.
        /// </summary>
        public bool StreetWall;

        /// <summary>What stands on the lot. A mall is decided here (its block is one lot); parking is decided as the buildings are resolved (Amenities.ParkingPlanner).</summary>
        public LotUse Use;

        /// <summary>
        /// The monorail runs through the buildings over this lot (MonorailLine.Inside): it was not cut back for the line's strip, its
        /// building stands to the pavement, and the line goes through that building between these heights (its tunnel's floor and
        /// ceiling), or over it if it is low (PlanBuildings.Resolve decides).
        /// </summary>
        public bool UnderTheLine;
        public double TunnelFloor, TunnelCeiling;
    }

    /// <summary>The whole generated plan for one region.</summary>
    public sealed class CityPlanData
    {
        public PlanConfig Config;
        public PlanFields Fields;
        public List<Vec2> Centres;
        public List<RoadNode> Nodes;
        public List<RoadEdge> Edges;

        /// <summary>The roads as laid on the ground: ribbons, trims and junction plates.</summary>
        public PlanGeometry Geometry;
        public List<PlanBlock> Blocks = new List<PlanBlock>();
        public List<PlanLot> Lots = new List<PlanLot>();

        /// <summary>The expressways: their routes, decks, interchanges, piers and the land kept clear under them (ExpresswayPlanner).</summary>
        public ExpresswayNetwork Expressways = new ExpresswayNetwork();

        public List<int> PlazaBlocks = new List<int>();
        public List<int> MallBlocks = new List<int>();

        /// <summary>The monorail's line and stations (MonorailPlanner.LayLine), laid before the lots are cut; MonorailPlan.For adds its piers.</summary>
        public MonorailNetwork Monorail;

        /// <summary>The public stairways through steep blocks, from one street's pavement to the other's (StairLanes).</summary>
        public List<StairLane> StairLanes = new List<StairLane>();
    }

    public static class CityPlan
    {
        /// <summary>Generates a region's plan from the world seed. A pure function of (seed, config).</summary>
        public static CityPlanData Generate(int worldSeed, PlanConfig config = null)
        {
            PlanClock.Start();
            PlanConfig cfg = config ?? new PlanConfig();
            var fields = new PlanFields(worldSeed, cfg);

            List<Vec2> centres = fields.FindCentres(cfg.Half, 100.0 * cfg.Scale, 650.0 * cfg.Scale, 0.52, 6);
            if (centres.Count == 0)
            {
                centres.Add(new Vec2(0.0, 0.0));
            }

            uint roadSeed = PlanNoise.Mix(unchecked((uint)worldSeed), 0x726F6164U);   // "road"
            var net = new RoadNetwork(fields, roadSeed);
            net.Grow(centres, cfg.Half);
            PlanClock.Mark("roads");

            var data = new CityPlanData
            {
                Config = cfg,
                Fields = fields,
                Centres = centres,
                Nodes = net.Nodes,
                Edges = net.Edges,
            };

            // The expressways go over the finished network, before the blocks are cut into lots: decks and ramps are geometry over the land, not
            // roads of the graph, and no lot is cut under them.
            data.Expressways = ExpresswayPlanner.Plan(net, fields, cfg, PlanNoise.Mix(unchecked((uint)worldSeed), 0x78776179U), centres);   // "xway"
            PlanClock.Mark("expressways");

            data.Blocks = BlockExtractor.Extract(net, cfg, out bool[] bounding);
            MarkEnclosing(data.Blocks);
            // A dead-end street, or a road with the same block on both sides, is left out of the blocks' outlines above, so the lots are cut
            // straight across it: drawn, it ran on under the buildings and ended in a wall (owner, 2026-10-16: "the road leads into a wall it
            // doesnt turn into the garage"). Such a road inside a block is retired with its junction; one outside every block (the city's
            // edge) stays, and so does one an expressway ramp or exit lands on.
            BlockExtractor.RetireRoadsInsideBlocks(net, bounding, data.Blocks, data.Expressways, cfg);
            PlanClock.Mark("blocks");

            // The roads are final: they are laid on the land, and the land is graded to them (RoadGrading). The lots and everything after stand
            // on the graded ground.
            data.Geometry = PlanGeometry.Build(data);
            fields.Grading = RoadGrading.Build(data, data.Geometry, fields);
            PlanClock.Mark("grading");
            ExpresswayFooting.Settle(data.Expressways, fields, data.Geometry);
            PlanClock.Mark("footing");

            // The monorail's line, laid on the graded ground along the finished roads, before the lots: what is built along it knows where it is.
            data.Monorail = MonorailPlanner.LayLine(data);
            PlanClock.Mark("monorail");

            uint lotSeed = PlanNoise.Mix(unchecked((uint)worldSeed), 0x6C6F7473U);    // "lots"
            LotSubdivider.Subdivide(data, lotSeed);
            PlanClock.Mark("lots");
            return data;
        }

        /// <summary>Sets <see cref="PlanBlock.Encloses"/> on every block with another block inside its outline (a vertex of the smaller one inside it).</summary>
        public static void MarkEnclosing(List<PlanBlock> blocks)
        {
            int n = blocks.Count;
            var boxes = new double[n][];
            for (int i = 0; i < n; i++)
            {
                double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
                foreach (Vec2 p in blocks[i].Poly)
                {
                    x0 = Math.Min(x0, p.X);
                    z0 = Math.Min(z0, p.Y);
                    x1 = Math.Max(x1, p.X);
                    z1 = Math.Max(z1, p.Y);
                }
                boxes[i] = new[] { x0, z0, x1, z1 };
            }
            for (int a = 0; a < n; a++)
            {
                for (int b = 0; b < n && !blocks[a].Encloses; b++)
                {
                    if (a == b || blocks[b].Area >= blocks[a].Area || blocks[b].Poly.Count == 0)
                    {
                        continue;
                    }
                    double[] A = boxes[a], B = boxes[b];
                    if (B[0] <= A[0] || B[1] <= A[1] || B[2] >= A[2] || B[3] >= A[3])
                    {
                        continue;   // not strictly inside the bigger one's box
                    }
                    // The island's middle (average of its corners) inside the outline. A neighbour sharing an edge never has its middle inside.
                    double cx = 0.0, cz = 0.0;
                    foreach (Vec2 p in blocks[b].Poly)
                    {
                        cx += p.X;
                        cz += p.Y;
                    }
                    cx /= blocks[b].Poly.Count;
                    cz /= blocks[b].Poly.Count;
                    if (Inside(blocks[a].Poly, cx, cz))
                    {
                        blocks[a].Encloses = true;
                    }
                }
            }
        }

        private static bool Inside(List<Vec2> poly, double x, double z)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                if ((poly[i].Y > z) != (poly[j].Y > z)
                    && x < (poly[j].X - poly[i].X) * (z - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        public static double HalfWidth(PlanConfig cfg, RoadClass c)
        {
            switch (c)
            {
                case RoadClass.Boulevard: return cfg.BoulevardHalfWidth;
                case RoadClass.Arterial: return cfg.ArterialHalfWidth;
                default: return cfg.StreetHalfWidth;
            }
        }
    }

    /// <summary>
    /// Finds every block: the faces of the planar graph the roads make. Dead-end streets are pruned first (a cul-de-sac
    /// does not enclose land), then faces are traced half-edge by half-edge, interior on the left.
    /// </summary>
    public static class BlockExtractor
    {
        public static List<PlanBlock> Extract(RoadNetwork net, PlanConfig cfg) => Extract(net, cfg, out _);

        /// <summary>
        /// As above; <paramref name="bounding"/> says, per edge, whether the road is one the blocks were traced from (false for a dead end pruned
        /// first, a road with the same block on both sides, and a dead road).
        /// </summary>
        public static List<PlanBlock> Extract(RoadNetwork net, PlanConfig cfg, out bool[] bounding)
        {
            int edgeCount = net.Edges.Count;
            var active = new bool[edgeCount];
            for (int i = 0; i < edgeCount; i++)
            {
                active[i] = net.Edges[i].Alive;
            }

            PruneSpurs(net, active);

            // A road with the same block on both sides (it joins two blocks, or hangs inside one) would be walked
            // twice in one face and make a corridor; take such roads out and trace again until none is left.
            for (int pass = 0; pass < 12; pass++)
            {
                List<int[]> faces = TraceFaces(net, active, out int[] halfFace);
                bool removed = false;
                for (int e = 0; e < edgeCount; e++)
                {
                    if (active[e] && halfFace[2 * e] == halfFace[2 * e + 1] && halfFace[2 * e] >= 0)
                    {
                        active[e] = false;
                        removed = true;
                    }
                }
                if (!removed)
                {
                    break;
                }
                PruneSpurs(net, active);
            }

            var blocks = new List<PlanBlock>();
            List<int[]> finalFaces = TraceFaces(net, active, out _);
            foreach (int[] face in finalFaces)
            {
                var block = new PlanBlock();
                foreach (int half in face)
                {
                    RoadEdge e = net.Edges[half >> 1];
                    RoadNode from = (half & 1) == 0 ? e.A : e.B;
                    block.Poly.Add(from.P);
                    block.EdgeClass.Add(e.Class);
                }
                double area = PlanMath.SignedArea(block.Poly);
                if (area < 400.0 * cfg.MinScale * cfg.MinScale)
                {
                    continue;   // the outer face (negative) and slivers
                }
                block.Area = area;
                blocks.Add(block);
            }
            bounding = active;
            return blocks;
        }

        /// <summary>
        /// Retires every live road the blocks were not traced from (<paramref name="bounding"/> false) that lies inside a block: a dead end or a
        /// road with the same block on both sides, which the lots are cut across. Its middle inside a block's outline decides it (such a road
        /// crosses no other road, so it lies wholly in one face); a road an expressway ramp or exit lands on is kept. Taken out of its nodes'
        /// lists as <see cref="RoadNetwork"/> retires a split road, so its junctions are shaped without it. Returns how many were retired.
        /// </summary>
        public static int RetireRoadsInsideBlocks(RoadNetwork net, bool[] bounding, List<PlanBlock> blocks, ExpresswayNetwork expressways, PlanConfig cfg)
        {
            var needed = new HashSet<int>();
            if (expressways != null)
            {
                foreach (ViaductPath p in expressways.Paths) if (p.StreetEdge >= 0) needed.Add(p.StreetEdge);
                foreach (KerbCut c in expressways.KerbCuts) if (c.StreetEdge >= 0) needed.Add(c.StreetEdge);
                foreach (ExpresswayInterchange i in expressways.Interchanges) if (i.StreetEdge >= 0) needed.Add(i.StreetEdge);
            }
            var boxes = new double[blocks.Count][];
            for (int b = 0; b < blocks.Count; b++)
            {
                double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
                foreach (Vec2 p in blocks[b].Poly)
                {
                    x0 = Math.Min(x0, p.X);
                    z0 = Math.Min(z0, p.Y);
                    x1 = Math.Max(x1, p.X);
                    z1 = Math.Max(z1, p.Y);
                }
                boxes[b] = new[] { x0, z0, x1, z1 };
            }
            int retired = 0;
            for (int e = 0; e < net.Edges.Count; e++)
            {
                RoadEdge edge = net.Edges[e];
                if (!edge.Alive || bounding[e]) continue;
                Vec2 mid = (edge.A.P + edge.B.P) * 0.5;
                bool inside = false;
                for (int b = 0; b < blocks.Count && !inside; b++)
                {
                    double[] box = boxes[b];
                    if (mid.X <= box[0] || mid.Y <= box[1] || mid.X >= box[2] || mid.Y >= box[3]) continue;
                    inside = PlanMath.PointInPolygon(mid, blocks[b].Poly);
                }
                if (!inside) continue;
                if (needed.Contains(e))
                {
                    // A ramp runs down onto it: it stays, and the lots keep clear of it and its pavement.
                    if (expressways != null)
                    {
                        expressways.HeldStreets.Add(new HeldStreet { A = edge.A.P, B = edge.B.P, Clear = CityPlan.HalfWidth(cfg, edge.Class) + cfg.SidewalkWidth });
                    }
                    continue;
                }
                edge.Alive = false;
                edge.A.Edges.Remove(edge);
                edge.B.Edges.Remove(edge);
                retired++;
            }
            return retired;
        }

        private static void PruneSpurs(RoadNetwork net, bool[] active)
        {
            var degree = new int[net.Nodes.Count];
            bool changed = true;
            while (changed)
            {
                changed = false;
                Array.Clear(degree, 0, degree.Length);
                for (int e = 0; e < net.Edges.Count; e++)
                {
                    if (!active[e]) continue;
                    degree[net.Edges[e].A.Id]++;
                    degree[net.Edges[e].B.Id]++;
                }
                for (int e = 0; e < net.Edges.Count; e++)
                {
                    if (!active[e]) continue;
                    if (degree[net.Edges[e].A.Id] <= 1 || degree[net.Edges[e].B.Id] <= 1)
                    {
                        active[e] = false;
                        changed = true;
                    }
                }
            }
        }

        /// <summary>Traces every face. Returns each as a list of half-edge ids; halfFace maps a half-edge to its face (-1 if its edge is inactive).</summary>
        private static List<int[]> TraceFaces(RoadNetwork net, bool[] active, out int[] halfFace)
        {
            int edgeCount = net.Edges.Count;
            halfFace = new int[edgeCount * 2];
            for (int i = 0; i < halfFace.Length; i++) halfFace[i] = -1;

            // Outgoing half-edges of each node, sorted counter-clockwise.
            var outgoing = new List<int>[net.Nodes.Count];
            for (int e = 0; e < edgeCount; e++)
            {
                if (!active[e]) continue;
                RoadEdge edge = net.Edges[e];
                Add(outgoing, edge.A.Id, 2 * e);
                Add(outgoing, edge.B.Id, 2 * e + 1);
            }

            var position = new int[edgeCount * 2];
            for (int n = 0; n < outgoing.Length; n++)
            {
                List<int> list = outgoing[n];
                if (list == null) continue;
                RoadNode node = net.Nodes[n];
                list.Sort((h1, h2) =>
                {
                    double a1 = Angle(net, h1);
                    double a2 = Angle(net, h2);
                    int c = a1.CompareTo(a2);
                    return c != 0 ? c : h1.CompareTo(h2);
                });
                for (int i = 0; i < list.Count; i++)
                {
                    position[list[i]] = i;
                }
            }

            var faces = new List<int[]>();
            var visited = new bool[edgeCount * 2];
            for (int e = 0; e < edgeCount; e++)
            {
                if (!active[e]) continue;
                for (int side = 0; side < 2; side++)
                {
                    int start = 2 * e + side;
                    if (visited[start]) continue;
                    var face = new List<int>();
                    int h = start;
                    int guard = 0;
                    while (!visited[h] && guard++ < 4096)
                    {
                        visited[h] = true;
                        halfFace[h] = faces.Count;
                        face.Add(h);
                        RoadEdge edge = net.Edges[h >> 1];
                        RoadNode to = (h & 1) == 0 ? edge.B : edge.A;
                        int twin = h ^ 1;
                        List<int> around = outgoing[to.Id];
                        int idx = position[twin];
                        h = around[(idx + around.Count - 1) % around.Count];
                    }
                    faces.Add(face.ToArray());
                }
            }
            return faces;
        }

        private static void Add(List<int>[] lists, int node, int half)
        {
            if (lists[node] == null) lists[node] = new List<int>(4);
            lists[node].Add(half);
        }

        private static double Angle(RoadNetwork net, int half)
        {
            RoadEdge e = net.Edges[half >> 1];
            RoadNode from = (half & 1) == 0 ? e.A : e.B;
            RoadNode to = (half & 1) == 0 ? e.B : e.A;
            return PlanMath.PseudoAngle(to.P.X - from.P.X, to.P.Y - from.P.Y);
        }
    }

    /// <summary>
    /// Cuts each block into building lots, the way Parish and Muller do: recursively split across the long side
    /// of the plot until the pieces are lot-sized, and drop any piece that does not touch a street (the courtyard).
    /// Deep blocks are first split in two parallel to their frontage so lots sit back to back.
    /// </summary>
    public static partial class LotSubdivider
    {
        private sealed class Piece
        {
            public List<Vec2> V;
            public List<bool> Front;

            /// <summary>Which edges run along an alley (LotSubdivider.Interiors.cs); null for none.</summary>
            public List<bool> Alley;
        }

        private const double ClassicMinWidth = 12.0;
        private const double ClassicMaxDepth = 52.0;

        /// <summary>How far a building stands back from the pavement, and from the lot lines it shares with its neighbours (classic metres).</summary>
        public const double FrontSetback = 2.2;
        public const double SideSetback = 1.2;

        /// <summary>
        /// Above this population a block is downtown and its lots form a street wall (PlanLot.StreetWall): no gap to the neighbours, and only this
        /// much to the pavement (room for a shallow entrance step). Every dense city on earth looks like this; detached blocks with three-metre gaps
        /// between them were what made ours read as a suburb of towers.
        /// </summary>
        public const double StreetWallPopulation = 0.55;
        public const double StreetWallFrontSetback = 1.0;

        // The scale of the block being cut (see CityScale); every length below is the classic one times this. Set by CutBlock, which runs to the end on
        // one thread; several blocks are cut at once.
        [ThreadStatic] private static double _s;
        [ThreadStatic] private static double _h;
        [ThreadStatic] private static PlanBlock _block;   // the block being cut: its alleys are added to it
        [ThreadStatic] private static List<PlanLot> _lots;   // the lots cut from it so far
        [ThreadStatic] private static PlanFields _fields;   // the ground, for where it is too steep for alleys
        /// <summary>A block is cut at most this many times (a big one with rings inside rings is some hundreds of pieces).</summary>
        private const int MostCuts = 6000;

        private static double MinWidth => ClassicMinWidth * (_s <= 0.0 ? 1.0 : _s);
        private static double MaxDepth => ClassicMaxDepth * (_s <= 0.0 ? 1.0 : _s);

        public static void Subdivide(CityPlanData data, uint seed)
        {
            PlanConfig cfg = data.Config;
            PlanFields fields = data.Fields;
            // First every block's two outlines (the kerb and the lot line), so the set pieces can be chosen from the whole city before any lot is cut.
            foreach (PlanBlock block in data.Blocks)
            {
                int n = block.Poly.Count;
                var distances = new double[n];
                for (int i = 0; i < n; i++)
                {
                    distances[i] = CityPlan.HalfWidth(cfg, block.EdgeClass[i]) + cfg.SidewalkWidth;
                }

                var inset = new List<Vec2>();
                if (!PlanMath.InsetPolygon(block.Poly, distances, inset, out _))
                {
                    // Fold-over: lots are not cut from this block at all. (An earlier version retried with every
                    // road narrowed, which made lots whose edge sat on the wrong side of the kerb.)
                    continue;
                }

                // The kerb line (half width only) so the mesh can lay the pavement as the ring between the two.
                var kerbDistances = new double[n];
                for (int i = 0; i < n; i++)
                {
                    kerbDistances[i] = CityPlan.HalfWidth(cfg, block.EdgeClass[i]);
                }
                var kerb = new List<Vec2>();
                if (PlanMath.InsetPolygon(block.Poly, kerbDistances, kerb, out _))
                {
                    block.Inner = kerb;
                    block.Outer = inset;
                    if (!block.Encloses)
                    {
                        block.InnerTriangles = PlanMath.Triangulate(kerb);
                    }
                }
            }

            Amenities.ChooseMalls(data, PlanNoise.Mix(seed, 0x6D616C6CU));    // "mall"
            Amenities.ChoosePlazas(data, PlanNoise.Mix(seed, 0x706C617AU));   // "plaz"
            // The open blocks that lie on a slope are cut level into it (OpenTerraces): everything laid out after this stands on them.
            data.Fields.Terraces = OpenTerraces.Build(data, data.Fields.StreetHeight);
            StairLanes.Choose(data, PlanNoise.Mix(seed, 0x73746169U));        // "stai"

            // Each block is cut by itself, on all the cores. A lot's number, and the height of its building, which is thrown from the number, come
            // after, in the blocks' order.
            data.Expressways.MakeReady();
            var lotsOf = new List<PlanLot>[data.Blocks.Count];
            Parallel.For(0, data.Blocks.Count, i =>
            {
                _lots = new List<PlanLot>();
                CutBlock(data, i, seed);
                lotsOf[i] = _lots;
                _lots = null;
                _block = null;
                _fields = null;
            });
            foreach (List<PlanLot> lots in lotsOf)
            {
                foreach (PlanLot lot in lots)
                {
                    lot.Id = data.Lots.Count;
                    if (lot.Use == LotUse.Building) lot.Height = HeightOf(lot, cfg, seed);
                    data.Lots.Add(lot);
                }
            }
        }

        /// <summary>Cuts one block into <see cref="_lots"/>, its alleys, courts and leftovers into the block itself.</summary>
        private static void CutBlock(CityPlanData data, int index, uint seed)
        {
            PlanConfig cfg = data.Config;
            PlanFields fields = data.Fields;
            PlanBlock block = data.Blocks[index];
            int blockIndex = index + 1;
            _s = cfg.Scale;
            _h = cfg.HeightScale;
            _fields = fields;
            if (block.Outer == null || block.Inner == null)
            {
                return;
            }
            List<Vec2> inset = block.Outer;
            if (block.Encloses || block.Plaza)
            {
                return;   // its pavement, but no lots: they would be laid over the island inside it, or over the plaza
            }

            Vec2 c = PlanMath.Centroid(inset);
            if (cfg.Varied)
            {
                // This block's own size: its district, pushed a little either way so neighbours are not all alike.
                double jitter = (PlanNoise.Mix(seed, (uint)(blockIndex * 3 + 5)) / 4294967296.0 - 0.5) * 0.4;
                double t = PlanFields.BuildingSizeCurve(PlanMath.Clamp01(fields.DistrictAt(c.X, c.Y) + jitter));
                _s = PlanFields.Lerp(cfg.MinScale, cfg.Scale, t);
                _h = PlanFields.Lerp(cfg.MinHeightScale, cfg.HeightScale, t);
            }
            double pop = fields.Population(c);
            if (block.Mall)
            {
                EmitMallLot(block, index, inset, pop);
                return;
            }
            double baseArea = (380.0 + (1.0 - pop) * 1500.0) * _s * _s;
            double blockRand = PlanNoise.Mix(seed, (uint)blockIndex) / 4294967296.0;
            double targetArea = baseArea * (0.7 + 0.7 * blockRand);
            if (pop > 0.82)
            {
                targetArea = Math.Max(targetArea, (1400.0 + 900.0 * blockRand) * _s * _s);   // downtown plots are big
            }

            var front = new List<bool>(inset.Count);
            for (int i = 0; i < inset.Count; i++) front.Add(true);
            var stack = new Stack<Piece>();
            var whole = new Piece { V = inset, Front = front };
            _block = block;
            if (block.StairLane >= 0)
            {
                PushBesideStairway(stack, whole, data.StairLanes[block.StairLane]);
            }
            else if (!TryRing(data, block, index, inset, pop, seed, stack))
            {
                stack.Push(whole);
            }

            var done = new List<Piece>();
            int guard = 0;
            while (stack.Count > 0 && guard++ < MostCuts)
            {
                Piece p = stack.Pop();
                if (!HasFront(p))
                {
                    continue;   // a courtyard
                }
                double area = PlanMath.SignedArea(p.V);
                if (area < 40.0 * _s * _s)
                {
                    continue;
                }
                if (!TrySplit(p, area, targetArea, seed, guard + blockIndex * 977, out Piece a, out Piece b))
                {
                    done.Add(p);
                    continue;
                }
                stack.Push(a);
                stack.Push(b);
            }

            foreach (Piece lot in done)
            {
                EmitLot(data, lot, index);
            }
        }

        /// <summary>How tall the building on a lot is to be, by how many people live there and the dice its number throws.</summary>
        private static double HeightOf(PlanLot lot, PlanConfig cfg, uint seed)
        {
            double r1 = PlanNoise.Mix(seed, unchecked((uint)(lot.Id * 2 + 1))) / 4294967296.0;
            double r2 = PlanNoise.Mix(seed, unchecked((uint)(lot.Id * 2 + 2))) / 4294967296.0;
            if (lot.Population > 0.78 && lot.Area > 700.0 * lot.Scale * lot.Scale && r1 < 0.6)
            {
                return (90.0 + r2 * 170.0) * lot.HeightScale;
            }
            if (lot.Population > 0.58)
            {
                return (24.0 + r1 * 56.0) * lot.HeightScale;
            }
            if (lot.Population > 0.34)
            {
                return (cfg.MidRiseLow + r1 * cfg.MidRiseSpan) * lot.HeightScale;
            }
            return (5.0 + r1 * 12.0) * lot.HeightScale;
        }

        /// <summary>
        /// A mall's block as ONE lot: the whole lot line, with a shallow setback all round, facing the block's biggest road. The mall itself is
        /// the rectangle PlanBuildings fits in it; what is left of the lot round the rectangle is its car park.
        /// </summary>
        private static void EmitMallLot(PlanBlock block, int blockIndex, List<Vec2> inset, double pop)
        {
            int n = inset.Count;
            var distances = new double[n];
            for (int i = 0; i < n; i++)
            {
                distances[i] = FrontSetback * Math.Sqrt(_s);
            }
            var footprint = new List<Vec2>();
            if (!PlanMath.InsetPolygon(inset, distances, footprint, out _))
            {
                block.Mall = false;
                return;
            }
            _lots.Add(new PlanLot
            {
                BlockIndex = blockIndex,
                Lot = inset.ToArray(),
                Footprint = footprint.ToArray(),
                FrontEdge = Amenities.MallFront(block),
                Area = PlanMath.SignedArea(footprint),
                Population = pop,
                Height = Amenities.MallLevelHeight * 2.0,
                Scale = _s,
                HeightScale = _h,
                FrontClass = block.EdgeClass[Amenities.MallFront(block)],
                StreetWall = false,
                Use = LotUse.Mall,
            });
        }

        /// <summary>
        /// A block with a stairway across it (StairLanes): its land either side, each the lot line clipped to the far side of a line
        /// <see cref="StairLanes.LotClear"/> beyond the stairway's edge, the cut facing the stairway rather than a street. StairLanes chose the
        /// crossing so that each line crosses the lot line just twice, so each side is one piece.
        /// </summary>
        private static void PushBesideStairway(Stack<Piece> stack, Piece whole, StairLane lane)
        {
            Vec2 across = lane.Dir.Perp;
            double clear = lane.Width * 0.5 + StairLanes.LotClear;
            foreach (double way in new[] { 1.0, -1.0 })
            {
                var v = new List<Vec2>(whole.V);
                var f = new List<bool>(whole.Front);
                ExpresswayNetwork.KeepBeyond(v, f, lane.A, across * way, clear);
                if (v.Count >= 3) stack.Push(new Piece { V = v, Front = f });
            }
        }

        /// <summary>Whether a piece can be reached: a street or an alley runs along it.</summary>
        private static bool HasFront(Piece p)
        {
            for (int i = 0; i < p.Front.Count; i++)
            {
                if (p.Front[i] || AlleyAt(p, i)) return true;
            }
            return false;
        }

        private static bool OnAStreet(Piece p)
        {
            for (int i = 0; i < p.Front.Count; i++)
            {
                if (p.Front[i]) return true;
            }
            return false;
        }

        private static bool TrySplit(Piece p, double area, double targetArea, uint seed, int salt, out Piece a, out Piece b)
        {
            a = null;
            b = null;
            int n = p.V.Count;

            // Frame: u along the longest street-facing edge (of a piece with no street, the longest along an alley), v across (the depth).
            int longest = -1;
            double longestLen = 0.0;
            bool street = OnAStreet(p);
            for (int i = 0; i < n; i++)
            {
                if (street ? !p.Front[i] : !AlleyAt(p, i)) continue;
                double len = (p.V[(i + 1) % n] - p.V[i]).Length;
                if (len > longestLen)
                {
                    longestLen = len;
                    longest = i;
                }
            }
            if (longest < 0) return false;

            Vec2 u = (p.V[(longest + 1) % n] - p.V[longest]).Normalized;
            Vec2 v = u.Perp;
            double minU = double.MaxValue, maxU = double.MinValue, minV = double.MaxValue, maxV = double.MinValue;
            Vec2 origin = p.V[longest];
            for (int i = 0; i < n; i++)
            {
                Vec2 d = p.V[i] - origin;
                double pu = Vec2.Dot(d, u);
                double pv = Vec2.Dot(d, v);
                if (pu < minU) minU = pu;
                if (pu > maxU) maxU = pu;
                if (pv < minV) minV = pv;
                if (pv > maxV) maxV = pv;
            }
            double extentU = maxU - minU;
            double extentV = maxV - minV;
            double rand = PlanNoise.Mix(seed, (uint)salt) / 4294967296.0;
            double frac = 0.38 + 0.24 * rand;

            bool deep = extentV > MaxDepth * 1.7;
            bool wide = extentU > MinWidth * 2.0 && (area > targetArea || extentU > 60.0 * _s);

            if (deep)
            {
                // Parallel to the frontage, through the middle: lots back to back.
                Vec2 point = origin + v * (minV + (maxV - minV) * 0.5);
                if (Cut(p, point, u, CutKind.Middle, seed, salt, out a, out b)) return true;
            }
            if (wide)
            {
                Vec2 point = origin + u * (minU + extentU * frac);
                if (Cut(p, point, v, CutKind.Between, seed, salt, out a, out b)) return true;
            }
            if (area > targetArea * 1.6 && extentV > MinWidth * 2.0)
            {
                Vec2 point = origin + v * (minV + extentV * frac);
                if (Cut(p, point, u, CutKind.Behind, seed, salt, out a, out b)) return true;
            }
            return false;
        }

        /// <summary>
        /// Cuts a piece in two along the line through <paramref name="point"/>; the cut is a party line between the two, or an alley left open
        /// between them (<see cref="AlleyWidth"/>), each then standing back from the line by half the alley.
        /// </summary>
        private static bool Cut(Piece p, Vec2 point, Vec2 dir, CutKind kind, uint seed, int salt, out Piece a, out Piece b)
        {
            a = null;
            b = null;
            int n = p.V.Count;
            var side = new double[n];
            for (int i = 0; i < n; i++)
            {
                side[i] = Vec2.Cross(dir, p.V[i] - point);
            }
            int ci = -1, cj = -1;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if ((side[i] < 0.0) != (side[j] < 0.0))
                {
                    if (ci < 0) ci = i;
                    else if (cj < 0) cj = i;
                    else return false;   // more than two crossings: a concave bite, leave this one whole
                }
            }
            if (cj < 0) return false;

            Vec2 pi = Cross(p.V[ci], p.V[(ci + 1) % n], side[ci], side[(ci + 1) % n]);
            Vec2 pj = Cross(p.V[cj], p.V[(cj + 1) % n], side[cj], side[(cj + 1) % n]);

            var va = new List<Vec2>();
            var fa = new List<bool>();
            var la = new List<bool>();
            va.Add(pi);
            fa.Add(p.Front[ci]);               // pi -> V[ci+1] keeps edge ci's frontage
            la.Add(AlleyAt(p, ci));
            int k = (ci + 1) % n;
            while (true)
            {
                va.Add(p.V[k]);
                if (k == cj)
                {
                    fa.Add(p.Front[cj]);       // V[cj] -> pj
                    la.Add(AlleyAt(p, cj));
                    break;
                }
                fa.Add(p.Front[k]);
                la.Add(AlleyAt(p, k));
                k = (k + 1) % n;
            }
            va.Add(pj);
            fa.Add(false);                      // pj -> pi is the new cut
            la.Add(false);

            var vb = new List<Vec2>();
            var fb = new List<bool>();
            var lb = new List<bool>();
            vb.Add(pj);
            fb.Add(p.Front[cj]);
            lb.Add(AlleyAt(p, cj));
            k = (cj + 1) % n;
            while (true)
            {
                vb.Add(p.V[k]);
                if (k == ci)
                {
                    fb.Add(p.Front[ci]);
                    lb.Add(AlleyAt(p, ci));
                    break;
                }
                fb.Add(p.Front[k]);
                lb.Add(AlleyAt(p, k));
                k = (k + 1) % n;
            }
            vb.Add(pi);
            fb.Add(false);
            lb.Add(false);

            if (PlanMath.SignedArea(va) < 20.0 * _s * _s || PlanMath.SignedArea(vb) < 20.0 * _s * _s)
            {
                return false;
            }
            a = new Piece { V = va, Front = fa, Alley = la };
            b = new Piece { V = vb, Front = fb, Alley = lb };

            // An alley along the cut: a lot cut off behind another is reached by one; other cuts by their dice.
            if (kind == CutKind.Behind && HasFront(a) && HasFront(b)) kind = CutKind.Between;
            // (None along a cut through a neck: a piece trimmed out of a hollow shape can be two parts joined by a thread, and the cut that
            // parts them is a metre long or nothing at all. An alley recorded there was a patch of asphalt with no length: seed 88522927,
            // block 28 of the classic city.)
            double width = (pj - pi).Length < ShortestAlley * _s ? 0.0 : AlleyWidth(p, ci, cj, kind, seed, salt);
            Piece ta = null, tb = null;
            if (width > 0.0)
            {
                Vec2 towardA = dir.Perp * (side[(ci + 1) % n] >= 0.0 ? 1.0 : -1.0);
                ta = Keep(a, point, towardA, width * 0.5, true);
                tb = Keep(b, point, -towardA, width * 0.5, true);
                if (ta == null || tb == null || PlanMath.SignedArea(ta.V) < 20.0 * _s * _s || PlanMath.SignedArea(tb.V) < 20.0 * _s * _s)
                {
                    width = 0.0;
                }
            }
            // No piece is cut off from every street and alley: it was dropped, and stood as bare ground behind the buildings (12 % of the land
            // inside the lot lines, with what the expressways take). Its lot stays whole, and its building is as deep as the lot.
            if (width > 0.0 ? !HasFront(ta) || !HasFront(tb) : !HasFront(a) || !HasFront(b))
            {
                a = null;
                b = null;
                return false;
            }
            if (width > 0.0)
            {
                a = ta;
                b = tb;
                (_block.Alleys ?? (_block.Alleys = new List<BlockAlley>())).Add(new BlockAlley
                {
                    A = pi,
                    B = pj,
                    Width = width,
                    OpenA = p.Front[ci],
                    OpenB = p.Front[cj],
                    Seed = unchecked((int)PlanNoise.Mix(seed, unchecked((uint)(salt * 31 + 29)))),
                });
            }
            return true;
        }

        private static Vec2 Cross(Vec2 p, Vec2 q, double sp, double sq)
        {
            double t = sp / (sp - sq);
            return p + (q - p) * t;
        }

        /// <summary>Under the monorail's tunnel a building has a storey at the least: so much of it, metres, from its floor to the tunnel's.</summary>
        private const double LeastStoreyUnderATunnel = 6.0;

        private static void EmitLot(CityPlanData data, Piece lot, int blockIndex)
        {
            // An expressway beside the lot cuts it back to a margin from its decks and ramps (the lot keeps its own side); the land an interchange
            // encloses takes it whole. Nothing is built under a deck.
            if (!data.Expressways.CutBack(lot.V, lot.Front, out List<Vec2> cutV, out List<bool> cutFront))
            {
                KeepLeftover(lot.V, null);
                return;
            }
            if (!ReferenceEquals(cutV, lot.V)) KeepLeftover(lot.V, cutV);
            lot = new Piece { V = cutV, Front = cutFront, Alley = ReferenceEquals(cutV, lot.V) ? lot.Alley : null };
            // The monorail likewise: the lot is cut back from the line's own strip of ground (but where the line runs through the
            // buildings: there the lot is left whole and stands to the pavement). What the strip takes through the inside
            // of a block, or of a lot it leaves nothing of, is the block's planted ground under the line; what it takes between a
            // lot and its street is the paved ground the lot's door now opens onto.
            double tunnelFloor = 0.0, tunnelCeiling = 0.0;
            bool underTheLine = data.Monorail != null && data.Monorail.GoesThrough(lot.V, out tunnelFloor, out tunnelCeiling);
            bool cannotTakeIt = false;
            if (underTheLine)
            {
                // A lot whose building could not take the line is cut back from it like any lot beside the strip, and the line is
                // in the open before it: one none of whose street edges the line runs along (its building would stand askew to the
                // line), and one on ground so high that the line would be in its ground floor or under it (a hillside).
                bool along = false;
                double highest = double.MinValue;
                for (int i = 0; i < lot.V.Count; i++)
                {
                    along |= lot.Front[i] && data.Monorail.RunsInsideAlong(lot.V[i], lot.V[(i + 1) % lot.V.Count]);
                    highest = Math.Max(highest, data.Fields.Height(lot.V[i].X, lot.V[i].Y));
                }
                cannotTakeIt = !along || highest + PlanBuildings.PavingRise + LeastStoreyUnderATunnel > tunnelFloor + MonorailNetwork.BeamsInTheFloor;
                underTheLine = !cannotTakeIt;
            }
            if (data.Monorail != null)
            {
                if (!data.Monorail.CutBack(lot.V, lot.Front, out List<Vec2> clearV, out List<bool> clearFront, out bool frontsTheStrip, cannotTakeIt))
                {
                    KeepLeftover(lot.V, null, true);
                    return;
                }
                if (!ReferenceEquals(clearV, lot.V))
                {
                    if (!frontsTheStrip) KeepLeftover(lot.V, clearV, true);
                    lot = new Piece { V = clearV, Front = clearFront };
                }
            }
            int n = lot.V.Count;
            double area = PlanMath.SignedArea(lot.V);
            if (area < 110.0 * _s * _s)
            {
                return;
            }
            PlanFields fields = data.Fields;

            // Footprint: set back from the street more than from its neighbours. Downtown there is no gap to the neighbours at all (a street wall)
            // and only a shallow one to the street.
            bool streetWall = fields.Population(PlanMath.Centroid(lot.V)) > StreetWallPopulation;
            var distances = new double[n];
            double? frontLen = null;
            int front = -1;
            for (int i = 0; i < n; i++)
            {
                distances[i] = streetWall
                    ? (lot.Front[i] ? StreetWallFrontSetback : 0.0) * Math.Sqrt(_s)
                    : (lot.Front[i] ? FrontSetback : SideSetback) * Math.Sqrt(_s);
                if (underTheLine && lot.Front[i])
                {
                    distances[i] = 0.0;   // to the pavement: the line runs a car's width behind its front wall
                }
                if (lot.Front[i])
                {
                    double len = (lot.V[(i + 1) % n] - lot.V[i]).Length;
                    if (!frontLen.HasValue || len > frontLen.Value)
                    {
                        frontLen = len;
                        front = i;
                    }
                }
            }
            if (front < 0)
            {
                // No street: its front is its longest side along an alley.
                for (int i = 0; i < n; i++)
                {
                    if (!AlleyAt(lot, i)) continue;
                    double len = (lot.V[(i + 1) % n] - lot.V[i]).Length;
                    if (!frontLen.HasValue || len > frontLen.Value)
                    {
                        frontLen = len;
                        front = i;
                    }
                }
            }
            if (underTheLine)
            {
                // The building faces the street the line runs along, so the line goes through it square: the longest of the
                // lot's street edges that the line runs along just inside.
                double longest = 0.0;
                for (int i = 0; i < n; i++)
                {
                    double len = (lot.V[(i + 1) % n] - lot.V[i]).Length;
                    if (lot.Front[i] && len > longest && data.Monorail.RunsInsideAlong(lot.V[i], lot.V[(i + 1) % n]))
                    {
                        longest = len;
                        front = i;
                    }
                }
            }
            var footprint = new List<Vec2>();
            if (!PlanMath.InsetPolygon(lot.V, distances, footprint, out _))
            {
                return;
            }
            double footArea = PlanMath.SignedArea(footprint);
            if (footArea < 70.0 * _s * _s)
            {
                return;
            }

            Vec2 c = PlanMath.Centroid(footprint);
            if (fields.IsWater(c))
            {
                return;
            }
            for (int i = 0; i < footprint.Count; i++)
            {
                if (fields.IsWater(footprint[i]))
                {
                    return;
                }
            }
            var edges = new LotEdge[n];
            for (int i = 0; i < n; i++)
            {
                edges[i] = lot.Front[i] ? LotEdge.Street : AlleyAt(lot, i) ? LotEdge.Alley : LotEdge.Party;
            }

            _lots.Add(new PlanLot
            {
                BlockIndex = blockIndex,
                Lot = lot.V.ToArray(),
                Footprint = footprint.ToArray(),
                FrontEdge = front < 0 ? 0 : front,
                Area = footArea,
                Population = fields.Population(c),
                Scale = _s,
                HeightScale = _h,
                FrontClass = RoadClass.Street,
                StreetWall = streetWall,
                Edges = edges,
                UnderTheLine = underTheLine, TunnelFloor = tunnelFloor, TunnelCeiling = tunnelCeiling,
            });
        }
    }
}
