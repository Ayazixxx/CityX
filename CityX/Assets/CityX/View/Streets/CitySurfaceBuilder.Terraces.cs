using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE OPEN BLOCKS CUT LEVEL INTO THE HILLS (World.Plan.OpenTerraces; docs/OPEN_SPACE.md section 14): a levelled block's paving is laid
    /// terrace by terrace at each terrace's one height, the pavement round it staying at its street's grade; where the street, or the
    /// terrace above, stands over a terrace a retaining wall holds it, with a parapet along its top where the drop is a fall.
    /// </summary>
    public static partial class CitySurfaceBuilder
    {
        /// <summary>A wall is drawn where what stands over a terrace is this far over it, and has a parapet where it is this far (a fall), metres.</summary>
        private const double TerraceWallFrom = 0.03, TerraceParapetFrom = 0.6;

        /// <summary>A wall is drawn in pieces this long at most, metres: its top follows the street beside it.</summary>
        private const double TerraceWallPiece = 2.0;

        /// <summary>A levelled block as the paving is cut to it: its terraces, and the triangles of its ring (each counter-clockwise).</summary>
        private sealed class TerraceShapes
        {
            public BlockTerraces Of;
            public List<Vec2[]> Ring;
        }

        private sealed partial class Context
        {
            public readonly Dictionary<int, TerraceShapes> Terraces = new Dictionary<int, TerraceShapes>();
        }

        /// <summary>The shapes of a block's terraces; null for a block that is not levelled.</summary>
        private static TerraceShapes TerracesOf(Context ctx, int blockIndex)
        {
            if (ctx.Terraces.TryGetValue(blockIndex, out TerraceShapes shapes)) return shapes;
            BlockTerraces of = ctx.Plan.Fields.Terraces?.Of(blockIndex);
            if (of != null)
            {
                shapes = new TerraceShapes { Of = of, Ring = new List<Vec2[]>(of.Triangles) };
            }
            ctx.Terraces[blockIndex] = shapes;
            return shapes;
        }

        /// <summary>The height a terraced block's pavement is laid at: its streets' own grade, whatever is cut level inside it.</summary>
        private static Func<double, double, double> StreetPavingHeight(Context ctx)
        {
            return (x, z) => ctx.Plan.Fields.StreetHeight(x, z) + RoadLift + KerbHeight;
        }

        /// <summary>
        /// A convex piece of a block's paving as the parts it is laid in, each with the height it is laid at: the piece itself at
        /// <paramref name="street"/> for a block that is not levelled; for one that is, what of it lies outside the block's ring at
        /// <paramref name="street"/> (the pavement) and what lies on each terrace at that terrace's own. A piece laid whole across the
        /// ring's edge, or across the line between two terraces, sloped from one level to the other.
        /// </summary>
        private static List<(List<Vec2> Part, Func<double, double, double> Height)> LevelParts(TerraceShapes shapes, List<Vec2> piece,
            Func<double, double, double> street, List<(List<Vec2> Part, Func<double, double, double> Height)> into)
        {
            into.Clear();
            if (shapes == null)
            {
                into.Add((piece, street));
                return into;
            }
            foreach (List<Vec2> outside in Subtract(piece, shapes.Ring))
            {
                into.Add((outside, street));
            }
            BlockTerraces terraces = shapes.Of;
            var origin = new Vec2(0.0, 0.0);
            foreach (Vec2[] triangle in shapes.Ring)
            {
                IList<Vec2> inside = piece;
                for (int e = 0; e < 3 && inside.Count >= 3; e++)
                {
                    Vec2 a = triangle[e], b = triangle[(e + 1) % 3];
                    inside = BetweenLines(inside, a, (b - a).Perp, 0.0, true);
                }
                if (inside.Count < 3 || PlanMath.SignedArea(inside) <= SliverArea) continue;
                for (int k = 0; k < terraces.Count; k++)
                {
                    IList<Vec2> band = inside;
                    if (k > 0) band = BetweenLines(band, origin, terraces.Uphill, terraces.Edges[k], true);
                    if (k + 1 < terraces.Count && band.Count >= 3) band = BetweenLines(band, origin, terraces.Uphill, terraces.Edges[k + 1], false);
                    if (band.Count < 3 || PlanMath.SignedArea(band) <= SliverArea) continue;
                    double level = terraces.Heights[k] + RoadLift + KerbHeight;
                    into.Add((new List<Vec2>(band), (x, z) => level));
                }
            }
            return into;
        }

        /// <summary>
        /// The walls of a levelled block: round its ring wherever the pavement stands over the terrace inside it, and along the line
        /// between two terraces of different levels; each in pieces by the chunk its middle is in, a parapet on what stands over a fall.
        /// </summary>
        private static void BuildTerraceWalls(Context ctx, TerraceShapes shapes, MeshBuffer pavement, bool far)
        {
            BlockTerraces terraces = shapes.Of;
            if (!ctx.Rect.Overlaps(terraces.X0, terraces.Z0, terraces.X1, terraces.Z1)) return;
            double lift = RoadLift + KerbHeight;
            double Street(Vec2 p) => ctx.Plan.Fields.StreetHeight(p.X, p.Y) + lift;

            // Round the ring: the ring runs counter-clockwise, so the block is on the left of each side.
            for (int i = 0; i < terraces.Ring.Length; i++)
            {
                Vec2 a = terraces.Ring[i], b = terraces.Ring[(i + 1) % terraces.Ring.Length];
                foreach ((Vec2 p, Vec2 q) in Pieces(terraces, a, b))
                {
                    Vec2 middle = (p + q) * 0.5;
                    if (!ctx.Contains(middle.X, middle.Y)) continue;
                    Vec2 inward = (b - a).Perp / (b - a).Length;
                    double foot = terraces.Heights[terraces.TerraceAt(middle + inward * 0.01)] + lift;
                    AddTerraceWall(ctx, pavement, p, q, foot, Street(p), Street(q), inward, far);
                }
            }

            // Between two terraces: the line across the block where one ends, wherever it lies inside the ring.
            for (int k = 1; k < terraces.Count; k++)
            {
                if (terraces.Heights[k] - terraces.Heights[k - 1] < TerraceWallFrom) continue;
                Vec2 along = terraces.Uphill.Perp, on = terraces.Uphill * terraces.Edges[k];
                foreach ((double from, double to) in Inside(terraces.Ring, on, along))
                {
                    for (double s = from; s < to - 1e-6; s += TerraceWallPiece)
                    {
                        Vec2 p = on + along * s, q = on + along * Math.Min(to, s + TerraceWallPiece), middle = (p + q) * 0.5;
                        if (!ctx.Contains(middle.X, middle.Y)) continue;
                        double top = terraces.Heights[k] + lift;
                        AddTerraceWall(ctx, pavement, p, q, terraces.Heights[k - 1] + lift, top, top, -terraces.Uphill, far);
                    }
                }
            }
        }

        /// <summary>A side of the ring in pieces no longer than <see cref="TerraceWallPiece"/>, broken as well wherever it crosses from one terrace to the next.</summary>
        private static IEnumerable<(Vec2, Vec2)> Pieces(BlockTerraces terraces, Vec2 a, Vec2 b)
        {
            var breaks = new List<double> { 0.0, 1.0 };
            double sa = Vec2.Dot(terraces.Uphill, a), sb = Vec2.Dot(terraces.Uphill, b);
            for (int k = 1; k < terraces.Count; k++)
            {
                double t = Math.Abs(sb - sa) > 1e-9 ? (terraces.Edges[k] - sa) / (sb - sa) : -1.0;
                if (t > 1e-6 && t < 1.0 - 1e-6) breaks.Add(t);
            }
            breaks.Sort();
            double length = (b - a).Length;
            for (int i = 0; i + 1 < breaks.Count; i++)
            {
                double t0 = breaks[i], t1 = breaks[i + 1];
                int pieces = Math.Max(1, (int)Math.Ceiling((t1 - t0) * length / TerraceWallPiece));
                for (int j = 0; j < pieces; j++)
                {
                    yield return (a + (b - a) * (t0 + (t1 - t0) * j / pieces), a + (b - a) * (t0 + (t1 - t0) * (j + 1) / pieces));
                }
            }
        }

        /// <summary>The stretches of a line (through <paramref name="on"/> along <paramref name="along"/>, a unit) that lie inside a ring, as distances along it.</summary>
        private static List<(double From, double To)> Inside(Vec2[] ring, Vec2 on, Vec2 along)
        {
            var crossings = new List<double>();
            Vec2 across = along.Perp;
            for (int i = 0; i < ring.Length; i++)
            {
                Vec2 a = ring[i], b = ring[(i + 1) % ring.Length];
                double da = Vec2.Dot(a - on, across), db = Vec2.Dot(b - on, across);
                if (da >= 0.0 == db >= 0.0) continue;
                Vec2 hit = a + (b - a) * (da / (da - db));
                crossings.Add(Vec2.Dot(hit - on, along));
            }
            crossings.Sort();
            var inside = new List<(double, double)>();
            for (int i = 0; i + 1 < crossings.Count; i += 2)
            {
                if (crossings[i + 1] - crossings[i] > 0.05) inside.Add((crossings[i], crossings[i + 1]));
            }
            return inside;
        }

        /// <summary>
        /// One piece of retaining wall from p to q: its face (to <paramref name="faces"/>, the low side) from the terrace at
        /// <paramref name="foot"/> up to what it holds at each end, and a parapet standing on that where the drop is a fall.
        /// </summary>
        private static void AddTerraceWall(Context ctx, MeshBuffer pavement, Vec2 p, Vec2 q, double foot, double topP, double topQ, Vec2 faces, bool far)
        {
            if (Math.Max(topP, topQ) - foot < TerraceWallFrom) return;
            topP = Math.Max(topP, foot);
            topQ = Math.Max(topQ, foot);
            Color32 saved = pavement.Look;
            pavement.Look = StairLaneRetaining;
            float length = (float)(q - p).Length, hp = (float)(topP - foot), hq = (float)(topQ - foot);
            pavement.AddQuad(ctx.Local(p.X, foot, p.Y), ctx.Local(q.X, foot, q.Y), ctx.Local(q.X, topQ, q.Y), ctx.Local(p.X, topP, p.Y),
                new Vector3((float)faces.X, 0.0f, (float)faces.Y), new Vector2(0, 0), new Vector2(length, 0), new Vector2(length, hq), new Vector2(0, hp));
            if (!far && topP - foot >= TerraceParapetFrom && topQ - foot >= TerraceParapetFrom)
            {
                AddParapet(ctx, pavement, p, q, topP, topQ, -faces);
            }
            pavement.Look = saved;
        }
    }
}
