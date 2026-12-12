using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A pedestrian street drawn (World/Streets/PedestrianStreets, docs/OPEN_SPACE.md 8): its ribbon is laid by BuildRoad in setts at the pavement's
    /// height with no paint; here its furniture -- bollards and planters across both ends, dead trees, tables, benches and lights down the
    /// middle -- goes into the chunks it stands in, with the open spaces' kit (DrawPiece, shared with the open blocks).
    /// </summary>
    public static partial class CitySurfaceBuilder
    {
        /// <summary>A pedestrian street's setts: the square's warm tone, varied by the edge.</summary>
        private static Color32 PedestrianStreetLook(int edgeId)
        {
            float h = LatticeHash(edgeId, 5, 29);
            return SurfaceLook.Pack(new Color(0.82f + 0.06f * h, 0.78f + 0.05f * h, 0.72f), SurfaceLook.Setts, 0.4f);
        }

        /// <summary>The pale stone a pedestrian street's setts are banded with, and the dark joints of a square's slabs.</summary>
        private static readonly Color32 PaleBand = SurfaceLook.Pack(new Color(0.90f, 0.88f, 0.82f), SurfaceLook.Paving, 0.3f);
        private static readonly Color32 DarkJoint = SurfaceLook.Pack(new Color(0.40f, 0.39f, 0.38f), SurfaceLook.Paving, 0.5f);

        /// <summary>
        /// The part of a polygon on one side of a line square to <paramref name="axis"/>, <paramref name="at"/> along it from
        /// <paramref name="origin"/>: beyond it (<paramref name="keepBeyond"/>) or short of it.
        /// </summary>
        private static List<Vec2> BetweenLines(IList<Vec2> poly, Vec2 origin, Vec2 axis, double at, bool keepBeyond)
        {
            var kept = new List<Vec2>(poly.Count + 2);
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                Vec2 a = poly[i], b = poly[(i + 1) % n];
                double da = Vec2.Dot(a - origin, axis) - at, db = Vec2.Dot(b - origin, axis) - at;
                if (!keepBeyond)
                {
                    da = -da;
                    db = -db;
                }
                if (da >= 0.0) kept.Add(a);
                if (da >= 0.0 != db >= 0.0)
                {
                    kept.Add(a + (b - a) * (da / (da - db)));
                }
            }
            return kept;
        }

        /// <summary>
        /// The joints of a plaza block's pattern (OpenSpace.PavingOf) as strips right across the block, by its long side and across it:
        /// each convex and counter-clockwise, to be cut out of the block's paving and laid in the cut (<see cref="LayInPaving"/>). Those
        /// by the long side are returned, those across it in <paramref name="crossing"/>: where two cross, only the first is laid.
        /// </summary>
        private static List<Vec2[]> PavingJointsOf(IList<Vec2> ring, in OpenPaving paving, out List<Vec2[]> crossing)
        {
            var joints = new List<Vec2[]>();
            crossing = new List<Vec2[]>();
            List<Vec2[]> into = joints;
            double half = paving.Width * 0.5, reach = 0.0;
            foreach (Vec2 p in ring) reach = Math.Max(reach, (p - paving.Origin).Length);
            reach += 1.0;
            foreach ((Vec2 axis, double every) in new[] { (paving.Along, paving.AlongEvery), (paving.Along.Perp, paving.AcrossEvery) })
            {
                if (every <= 0.0) continue;
                double low = double.MaxValue, high = double.MinValue;
                foreach (Vec2 p in ring)
                {
                    double d = Vec2.Dot(p - paving.Origin, axis);
                    low = Math.Min(low, d);
                    high = Math.Max(high, d);
                }
                Vec2 along = axis.Perp;
                for (double at = Math.Ceiling(low / every) * every; at <= high; at += every)
                {
                    Vec2 a = paving.Origin + axis * (at - half), b = paving.Origin + axis * (at + half);
                    var strip = new[] { a - along * reach, a + along * reach, b + along * reach, b - along * reach };
                    if (PlanMath.SignedArea(strip) < 0.0) Array.Reverse(strip);
                    into.Add(strip);
                }
                into = crossing;
            }
            return joints;
        }

        /// <summary>A block's dry lawns as triangles (counter-clockwise), to be cut out of its paving and laid in the cut.</summary>
        private static List<Vec2[]> LawnPiecesOf(OpenSpaceLayout layout)
        {
            var pieces = new List<Vec2[]>();
            foreach (Vec2[] lawn in layout.Lawns)
            {
                int[] t = PlanMath.Triangulate(lawn);
                for (int k = 0; k + 2 < t.Length; k += 3)
                {
                    var triangle = new[] { lawn[t[k]], lawn[t[k + 1]], lawn[t[k + 2]] };
                    if (PlanMath.SignedArea(triangle) < 0.0) Array.Reverse(triangle);
                    if (PlanMath.SignedArea(triangle) > SliverArea) pieces.Add(triangle);
                }
            }
            return pieces;
        }

        /// <summary>
        /// Lays other ground IN a block's paving, where its shapes (<paramref name="regions"/>: convex, counter-clockwise) were cut out of
        /// it: each of the block's triangles is cut on the terrain's grid exactly as its paving is (BuildBlockPaving), and of each piece the
        /// part inside a shape is laid in <paramref name="look"/>. So the new ground's corners are the very points the paving beside it was
        /// cut at, and the two meet edge to edge at one height. Laid OVER the paving instead (a lawn two centimetres up, a band one), it
        /// sank under it wherever the ground curved: a pocket park's lawn had a pale hole in its middle.
        /// </summary>
        private static void LayInPaving(Context ctx, PlanBlock block, List<Vec2[]> regions, Color32 look, MeshBuffer buffer, float step, List<Vec2[]> cuts,
            TerraceShapes terraces = null)
        {
            var levels = new List<(List<Vec2> Part, Func<double, double, double> Height)>();
            Bounds(block.Inner, out double bx0, out double bz0, out double bx1, out double bz1);
            Rect2 r = ctx.Rect;
            if (regions.Count == 0 || !r.Overlaps(bx0, bz0, bx1, bz1)) return;
            int n = Mathf.Max(1, Mathf.RoundToInt((float)(r.X1 - r.X0) / step));
            double s = (r.X1 - r.X0) / n;
            Color32 saved = buffer.Look;
            buffer.Look = look;
            Func<double, double, double> height = terraces != null ? StreetPavingHeight(ctx) : PavingHeight(ctx, step, false);
            PavingFrame frame = Sidewalks.Behind(block);
            var bounds = new Rect2[regions.Count];
            for (int i = 0; i < regions.Count; i++)
            {
                Bounds(regions[i], out double x0, out double z0, out double x1, out double z1);
                bounds[i] = new Rect2(x0, z0, x1, z1);
            }
            int[] t = block.InnerTriangles;
            for (int k = 0; k + 2 < t.Length; k += 3)
            {
                Vec2 ta = block.Inner[t[k]], tb = block.Inner[t[k + 1]], tc = block.Inner[t[k + 2]];
                double mx = Math.Min(ta.X, Math.Min(tb.X, tc.X)), Mx = Math.Max(ta.X, Math.Max(tb.X, tc.X));
                double mz = Math.Min(ta.Y, Math.Min(tb.Y, tc.Y)), Mz = Math.Max(ta.Y, Math.Max(tb.Y, tc.Y));
                if (!r.Overlaps(mx, mz, Mx, Mz)) continue;
                var tri = new List<Vec2> { ta, tb, tc };
                if (PlanMath.SignedArea(tri) < 0.0) tri.Reverse();
                for (int iz = 0; iz < n; iz++)
                {
                    for (int ix = 0; ix < n; ix++)
                    {
                        var cell = new Rect2(ix == 0 ? r.X0 : r.X0 + ix * s, iz == 0 ? r.Z0 : r.Z0 + iz * s,
                            ix == n - 1 ? r.X1 : r.X0 + (ix + 1) * s, iz == n - 1 ? r.Z1 : r.Z0 + (iz + 1) * s);
                        if (!cell.Overlaps(mx, mz, Mx, Mz)) continue;
                        List<Vec2> piece = Clip(tri, cell);
                        if (piece.Count < 3 || PlanMath.SignedArea(piece) <= SliverArea) continue;
                        Bounds(piece, out double px0, out double pz0, out double px1, out double pz1);
                        for (int i = 0; i < regions.Count; i++)
                        {
                            if (!bounds[i].Overlaps(px0, pz0, px1, pz1)) continue;
                            // The piece inside the shape: on the left of each of its sides in turn.
                            Vec2[] region = regions[i];
                            IList<Vec2> inside = piece;
                            for (int e = 0; e < region.Length && inside.Count >= 3; e++)
                            {
                                Vec2 a = region[e], b = region[(e + 1) % region.Length];
                                inside = BetweenLines(inside, a, (b - a).Perp, 0.0, true);
                            }
                            if (inside.Count < 3 || PlanMath.SignedArea(inside) <= SliverArea) continue;
                            foreach (List<Vec2> whole in Subtract((List<Vec2>)inside, cuts))
                            {
                                foreach ((List<Vec2> part, Func<double, double, double> at) in LevelParts(terraces, whole, height, levels))
                                {
                                    Fan(ctx, buffer, part, at, frame);
                                }
                            }
                        }
                    }
                }
            }
            buffer.Look = saved;
        }

        /// <summary>
        /// A piece of a pedestrian street's ribbon (from <paramref name="ta"/> to <paramref name="tb"/> along it) laid as its setts with the
        /// bands of pale stone across them every PedestrianStreets.BandEvery and down each side: a grid of smaller pieces in place of the one,
        /// each at the height the one piece had there (between its four corners), so the ribbon's edges lie where they did against the
        /// pavements and the next piece.
        /// </summary>
        private static void LayBandedRibbon(Context ctx, EdgeGeometry g, MeshBuffer buffer, double ta, double tb, Func<double, double, double> height)
        {
            double half = g.HalfWidth, t0 = g.TrimA;
            Vec2 across = g.Dir.Perp;
            Vec2 At(double t, double w) => g.A + g.Dir * t + across * w;
            double h00 = height(At(ta, -half).X, At(ta, -half).Y), h01 = height(At(ta, half).X, At(ta, half).Y);
            double h10 = height(At(tb, -half).X, At(tb, -half).Y), h11 = height(At(tb, half).X, At(tb, half).Y);
            double Between(double x, double z)
            {
                var p = new Vec2(x, z);
                double u = Math.Min(1.0, Math.Max(0.0, (Vec2.Dot(p - g.A, g.Dir) - ta) / (tb - ta)));
                double v = Math.Min(1.0, Math.Max(0.0, (Vec2.Dot(p - g.A, across) + half) / (2.0 * half)));
                return (h00 * (1.0 - v) + h01 * v) * (1.0 - u) + (h10 * (1.0 - v) + h11 * v) * u;
            }

            // Where the piece is cut along the street: at each band's two edges that fall in it. And across: at each side band's edges.
            var along = new List<double> { ta };
            double w = PedestrianStreets.BandWidth * 0.5, every = PedestrianStreets.BandEvery;
            for (double t = t0 + every * 0.5 + Math.Floor((ta - t0) / every - 1.0) * every; t - w < tb; t += every)
            {
                foreach (double edge in new[] { t - w, t + w })
                {
                    if (edge > ta + 1e-6 && edge < tb - 1e-6) along.Add(edge);
                }
            }
            along.Add(tb);
            double inner = half - 0.2 - PedestrianStreets.EdgeBand;
            double[] sides = inner > 0.5 ? new[] { -half, -half + 0.2, -inner, inner, half - 0.2, half } : new[] { -half, half };
            Color32 setts = buffer.Look;
            for (int i = 0; i + 1 < along.Count; i++)
            {
                double middle = (along[i] + along[i + 1]) * 0.5;
                // In a band: its middle within half a band's width of a band's line.
                double off = (middle - t0) / every - 0.5;
                bool band = Math.Abs(off - Math.Round(off)) * every < w;
                for (int k = 0; k + 1 < sides.Length; k++)
                {
                    bool sideBand = sides.Length > 2 && (k == 1 || k == 3);
                    buffer.Look = band || sideBand ? PaleBand : setts;
                    var quad = new List<Vec2> { At(along[i], sides[k + 1]), At(along[i + 1], sides[k + 1]), At(along[i + 1], sides[k]), At(along[i], sides[k]) };
                    Bounds(quad, out double mx, out double mz, out double Mx, out double Mz);
                    if (!ctx.Rect.Overlaps(mx, mz, Mx, Mz)) continue;
                    Fan(ctx, buffer, Clip(quad, ctx.Rect), Between);
                }
            }
            buffer.Look = setts;
        }

        private static void BuildPedestrianStreet(Context ctx, EdgeGeometry g, MeshBuffer structures, MeshBuffer lit)
        {
            List<OpenPiece> pieces = PedestrianStreets.Furniture(ctx.Plan, g);
            if (pieces.Count == 0) return;
            bool powered = PedestrianStreets.Powered(ctx.Plan, g.Edge);
            Func<double, double, double> road = RoadHeight(ctx, g);
            foreach (OpenPiece p in pieces)
            {
                if (!ctx.Contains(p.At)) continue;
                DrawPiece(ctx, p, road(p.At.X, p.At.Y) + KerbHeight, structures, lit, powered);
            }
            structures.Look = SurfaceLook.Default;
        }

        /// <summary>One open-space piece standing at a world height, into the chunk's buffers (the open blocks and the pedestrian streets share it).</summary>
        private static void DrawPiece(Context ctx, OpenPiece p, double worldY, MeshBuffer structures, MeshBuffer lit, bool powered)
        {
            Vector3 at = ctx.Local(p.At.X, 0.0, p.At.Y);
            float y = ctx.LocalY(worldY);
            float cos = (float)p.Dir.X, sin = (float)p.Dir.Y;
            // Drawn at life size and then grown about its foot to the player's (OpenPropSizes).
            float size = (float)OpenPropSizes.Of(p.Kind);
            int drawnFrom = structures.Vertices.Count, litFrom = lit != null ? lit.Vertices.Count : 0, seatsFrom = SeatSites.Noted;
            switch (p.Kind)
            {
                case OpenProp.Bench: CityProps.AddBench(structures, at.x, at.z, y, cos, sin); break;
                case OpenProp.SeatBlock: CityProps.AddSeatBlock(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.Planter: CityProps.AddPlanter(structures, at.x, at.z, y, (float)p.HalfX, (float)p.HalfZ, 0.55f, cos, sin); break;
                case OpenProp.TreePlanter: CityProps.AddTreePlanter(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.DeadTree: CityProps.AddDeadTree(structures, at.x, at.z, y, p.Seed); break;
                case OpenProp.ShadeSail: CityProps.AddShadeSail(structures, at.x, at.z, y, cos, sin, p.Seed, p.Fallen); break;
                case OpenProp.UmbrellaTable: CityProps.AddUmbrellaTable(structures, at.x, at.z, y, cos, sin, p.Seed, p.Fallen); break;
                case OpenProp.PicnicTable: CityProps.AddPicnicTable(structures, at.x, at.z, y, cos, sin); break;
                case OpenProp.CubeSeat: CityProps.AddCubeSeat(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.BollardLight: CityProps.AddBollardLight(structures, lit, at.x, at.z, y, powered); break;
                case OpenProp.Bollard: CityProps.AddBollard(structures, at.x, at.z, y); break;
                case OpenProp.Fountain: CityProps.AddFountain(structures, at.x, at.z, y, (float)p.Extra, !p.Fallen); break;
                case OpenProp.Tower: CityProps.AddTower(structures, at.x, at.z, y, (float)p.Extra); break;
                case OpenProp.Pergola: CityProps.AddPergola(structures, at.x, at.z, y, cos, sin); break;
                case OpenProp.Chessboard: CityProps.AddChessboard(structures, at.x, at.z, y, cos, sin); break;
                case OpenProp.ChessPiece: CityProps.AddChessPiece(structures, at.x, at.z, y + 0.025f, cos, sin, p.Seed, p.Fallen); break;
                case OpenProp.Kiosk: CityProps.AddKiosk(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.BikeRack: CityProps.AddBikeRack(structures, at.x, at.z, y, cos, sin); break;
                case OpenProp.NameWall: CityProps.AddNameWall(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.Rubble: CityProps.AddRubble(structures, at.x, at.z, y, (float)p.Extra, p.Seed); break;
                case OpenProp.Hoarding: CityProps.AddHoarding(structures, at.x, at.z, y, cos, sin, (float)p.HalfX, (float)p.Extra, p.Seed); break;
                case OpenProp.Chair: CityProps.AddChair(structures, at.x, at.z, y, cos, sin, p.Seed, p.Fallen); break;
                case OpenProp.Bin: CityProps.AddBin(structures, at.x, at.z, y, cos, sin); break;
                case OpenProp.RoundBench: CityProps.AddRoundBench(structures, at.x, at.z, y, p.Seed); break;
                case OpenProp.Dumpster: CityProps.AddDumpster(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.Crates: CityProps.AddCrates(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.Pallets: CityProps.AddPallets(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.Tent: CityProps.AddTent(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.Barrel: CityProps.AddBarrel(structures, at.x, at.z, y, p.Seed); break;
                case OpenProp.TreeBed: CityProps.AddTreeBed(structures, at.x, at.z, y, cos, sin, (float)p.HalfX + 0.4f, (float)p.HalfZ, p.Seed); break;
                case OpenProp.BlockTable: CityProps.AddBlockTable(structures, at.x, at.z, y, cos, sin); break;
                case OpenProp.LoungeChair: CityProps.AddLoungeChair(structures, at.x, at.z, y, cos, sin, p.Seed); break;
                case OpenProp.ArcBench: CityProps.AddArcBench(structures, at.x, at.z, y, cos, sin); break;
            }
            if (size != 1.0f)
            {
                var foot = new Vector3(at.x, y, at.z);
                CityProps.Grow(structures, drawnFrom, foot, size);
                if (lit != null) CityProps.Grow(lit, litFrom, foot, size);
                SeatSites.Grow(seatsFrom, foot, size);
            }
        }
    }
}
