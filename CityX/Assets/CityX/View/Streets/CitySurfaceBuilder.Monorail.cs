using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    public static partial class CitySurfaceBuilder
    {
        // ---------------------------------------------------------------- the monorail (World/Plan/MonorailPlanner, docs/LAYERED_CITY_PLAN.md)

        /// <summary>
        /// A pier's head: half its length along the line, how deep it is (one-sided, from a column on the pavement; and a frame's beam
        /// across the street), and the haunch where it meets a column (how far along the head, how deep under it).
        /// </summary>
        private const float PierHeadAlong = 0.8f, PierHeadDepth = 1.15f, PierFrameDepth = 1.4f, PierHaunchReach = 1.6f, PierHaunchDepth = 0.6f;

        /// <summary>A steel pier's head: how deep its two girders are and how thick each, and half the width of the brace up to them.</summary>
        private const float PierSteelDepth = 0.95f, PierGirder = 0.32f;

        private const double PierBrace = 0.3;

        /// <summary>A station's platform is drawn in panels this long (each the chunk's it is in), a parapet's height and thickness, a post's half side.</summary>
        private const float PlatformPanel = (float)StationShape.PlatformPanel, StationParapet = 1.15f, StationParapetThickness = 0.12f, StationPost = 0.12f;

        /// <summary>How many chunks from its middle a station reaches (its gangway, the stair towers beyond its ends).</summary>
        private const int StationReachChunks = 3;

        /// <summary>A long span's arch: half the width of its rib (it stands in the gap between two passing cars), the rib's depth, half a hanger's thickness.</summary>
        private const double ArchRibHalf = 0.22, ArchRibDepth = 0.9;

        private const float ArchHanger = 0.09f;

        private static Color32 MonorailConcrete => SurfaceLook.Pack(new Color32(204, 202, 196, 255), (int)WallMaterial.Concrete, 0.5f);
        private static Color32 MonorailUnder => SurfaceLook.Pack(new Color32(150, 150, 148, 255), (int)WallMaterial.Concrete, 0.6f);
        private static Color32 MonorailSteel => SurfaceLook.Pack(new Color32(70, 92, 110, 255), (int)WallMaterial.Metal, 0.5f);
        /// <summary>The underside of a hall's roof: pale, to throw its lamps' light back down.</summary>
        private static Color32 MonorailSoffit => SurfaceLook.Pack(new Color32(228, 230, 232, 255), (int)WallMaterial.Plaster, 0.5f);
        private static Color32 MonorailCanopy => SurfaceLook.Pack(new Color32(196, 60, 52, 255), (int)WallMaterial.Metal, 0.4f);
        private static Color32 MonorailFloor => SurfaceLook.Pack(new Color32(176, 178, 180, 255), (int)WallMaterial.Tile, 0.3f);

        /// <summary>
        /// This chunk's part of the monorail: the stretches of beam that begin in it, the piers that stand in it, and whatever of the
        /// stations near by has its place in it (a platform's panel, a flight of a stair: each piece is the chunk's it starts in, so a
        /// station is whole whichever of its chunks are loaded). A distant chunk leaves out the rails and the posts.
        /// </summary>
        private static void BuildMonorail(Context ctx, int chunkX, int chunkY, MeshBuffer structures, bool far)
        {
            MonorailNetwork monorail = MonorailPlan.For(ctx.Plan);
            if (monorail.Lines.Count == 0)
            {
                return;
            }
            foreach ((int line, int index) in monorail.BeamsIn(chunkX, chunkY))
            {
                BuildBeam(ctx, monorail.Lines[line], index, structures);
            }
            structures.Look = MonorailConcrete;
            foreach (int i in monorail.PiersIn(chunkX, chunkY))
            {
                MonorailPier pier = monorail.Piers[i];
                BuildPier(ctx, pier.P, pier.Along, pier.Underside, pier.Feet, pier.FeetGround, pier.HeadFrom, pier.HeadTo, structures, pier.Steel);
            }
            var near = new List<int>();
            monorail.StationsNear(chunkX, chunkY, StationReachChunks, near);
            foreach (int id in near)
            {
                BuildStation(ctx, monorail.Lines[monorail.Stations[id].Line], monorail.ShapeOf(ctx.Plan, id), structures, far);
            }
            structures.Look = SurfaceLook.Default;
        }

        /// <summary>The left and right top edges of one of a line's two beams at a point of it: square to the way the line runs there.</summary>
        private static void BeamEdges(Context ctx, MonorailLine line, int i, int beam, out Vector3 left, out Vector3 right)
        {
            Vec2 along = (line.P[Mathf.Min(line.P.Length - 1, i + 1)] - line.P[Mathf.Max(0, i - 1)]).Normalized;
            Vec2 middle = line.BeamPoint(i, beam), side = along.Perp * (MonorailNetwork.BeamWidth * 0.5);
            left = ctx.Local(middle.X + side.X, line.Top[i], middle.Y + side.Y);
            right = ctx.Local(middle.X - side.X, line.Top[i], middle.Y - side.Y);
        }

        /// <summary>
        /// One stretch of the line's beams, from point <paramref name="i"/> of the line to the next: the two of them, or the one where they
        /// have come together. Their tops are walked on.
        /// </summary>
        private static void BuildBeam(Context ctx, MonorailLine line, int i, MeshBuffer structures)
        {
            const double AsOne = 0.005;
            bool one = line.Out(line.S[i]) < AsOne && line.Out(line.S[i + 1]) < AsOne;
            for (int beam = one ? 1 : -1; beam <= 1; beam += 2)
            {
                BeamEdges(ctx, line, i, beam, out Vector3 l0, out Vector3 r0);
                BeamEdges(ctx, line, i + 1, beam, out Vector3 l1, out Vector3 r1);
                CityMeshBuilder.AddSlopedSlab(structures, l0, r0, r1, l1, (float)MonorailNetwork.BeamDepth, MonorailConcrete, MonorailUnder);
            }
            foreach ((double from, double to) in line.Arches)
            {
                if (to >= line.S[i] && from < line.S[i + 1])
                {
                    BuildArch(ctx, line, i, from, to, structures);
                }
            }
            if (line.Inside != null && line.Inside[i] && i % TunnelPlinthEvery == 0)
            {
                BuildTunnelPlinth(ctx, line, i, structures);
            }
        }

        /// <summary>In a tunnel through a building the beams stand on a plinth every so many of the line's points, this long along the line and this far out past each beam.</summary>
        private const int TunnelPlinthEvery = 4;

        private const float TunnelPlinthAlong = 0.6f, TunnelPlinthPast = 0.5f;

        /// <summary>
        /// What carries the beams through a building (World.MonorailTunnels: no column of the line stands in one): where a point of
        /// the line is in a block's tunnel, a concrete plinth across under both beams, from the tunnel's floor up to their
        /// undersides. None where the beams lie in the floor itself.
        /// </summary>
        private static void BuildTunnelPlinth(Context ctx, MonorailLine line, int i, MeshBuffer structures)
        {
            Vec2 p = line.P[i];
            int id = ctx.Plan.BuildingAtHeight(p.X, line.Top[i] + 1.0, p.Y);
            if (id < 0 || !ctx.Plan.Buildings[id].Tunnel.Has)
            {
                return;
            }
            BuildingSite site = ctx.Plan.Buildings[id];
            double floor = site.BaseHeight + site.Tunnel.FirstStorey * PlanBuildings.StoreyOf(site.Params.Height), under = line.Top[i] - MonorailNetwork.BeamDepth;
            if (under - floor < 0.15)
            {
                return;
            }
            Vec2 along = (line.P[Mathf.Min(line.P.Length - 1, i + 1)] - line.P[Mathf.Max(0, i - 1)]).Normalized;
            float reach = (float)(line.Out(line.S[i]) + MonorailNetwork.BeamWidth * 0.5) + TunnelPlinthPast;
            // The frame: x along the line, z to its left.
            structures.SetFrame(ctx.Local(p.X, 0.0, p.Y), along.X, along.Y);
            structures.Look = MonorailConcrete;
            structures.AddBox(new Vector3(-TunnelPlinthAlong, (float)floor - 0.05f, -reach), new Vector3(TunnelPlinthAlong, (float)under + 0.02f, reach));
            structures.ClearFrame();
        }

        /// <summary>
        /// One stretch of a long span's arch (MonorailLine.Arches): the steel rib between the two beams, the hangers that fall in this
        /// stretch (a rod down from the rib to a crossbeam under both beams), and the block the rib springs from at a pier.
        /// </summary>
        private static void BuildArch(Context ctx, MonorailLine line, int i, double from, double to, MeshBuffer structures)
        {
            double s0 = System.Math.Max(line.S[i], from), s1 = System.Math.Min(line.S[i + 1], to);
            if (s1 - s0 > 0.01)
            {
                line.At(s0, out Vec2 p0, out Vec2 along, out double top0);
                line.At(s1, out Vec2 p1, out _, out double top1);
                Vec2 side = along.Perp * ArchRibHalf;
                double y0 = top0 + MonorailLine.ArchOver(from, to, s0) + ArchRibDepth, y1 = top1 + MonorailLine.ArchOver(from, to, s1) + ArchRibDepth;
                CityMeshBuilder.AddSlopedSlab(structures, ctx.Local(p0.X + side.X, y0, p0.Y + side.Y), ctx.Local(p0.X - side.X, y0, p0.Y - side.Y),
                    ctx.Local(p1.X - side.X, y1, p1.Y - side.Y), ctx.Local(p1.X + side.X, y1, p1.Y + side.Y), (float)ArchRibDepth, MonorailSteel, MonorailSteel);
            }

            structures.Look = MonorailSteel;
            for (int k = 1; from + k * MonorailNetwork.HangerEvery < to - 1.0; k++)
            {
                double s = from + k * MonorailNetwork.HangerEvery;
                if (s < line.S[i] || s >= line.S[i + 1])
                {
                    continue;
                }
                line.At(s, out Vec2 p, out Vec2 way, out double top);
                double over = MonorailLine.ArchOver(from, to, s), out_ = line.Out(s) + MonorailNetwork.BeamWidth * 0.5 + 0.2;
                structures.SetFrame(ctx.Local(p.X, 0.0, p.Y), way.X, way.Y);
                float under = ctx.LocalY(top - MonorailNetwork.BeamDepth);
                structures.AddBox(new Vector3(-0.25f, under - 0.45f, (float)-out_), new Vector3(0.25f, under, (float)out_), includeBottom: true);
                structures.AddBox(new Vector3(-ArchHanger, under, -ArchHanger), new Vector3(ArchHanger, ctx.LocalY(top + over) + 0.05f, ArchHanger));
                structures.ClearFrame();
            }
            foreach (double end in new[] { from, to })
            {
                if (end < line.S[i] || end >= line.S[i + 1])
                {
                    continue;
                }
                line.At(end, out Vec2 p, out Vec2 way, out double top);
                structures.SetFrame(ctx.Local(p.X, 0.0, p.Y), way.X, way.Y);
                structures.AddBox(new Vector3(-1.0f, ctx.LocalY(top - MonorailNetwork.BeamDepth), (float)-ArchRibHalf - 0.12f),
                    new Vector3(1.0f, ctx.LocalY(top) + (float)ArchRibDepth, (float)ArchRibHalf + 0.12f), includeBottom: true);
                structures.ClearFrame();
            }
            structures.Look = MonorailConcrete;
        }

        /// <summary>
        /// A pier: its columns, each standing <paramref name="feet"/> to the left of the line's middle (on a pavement, never in the
        /// carriageway), and its head from <paramref name="headFrom"/> to <paramref name="headTo"/> under what it carries: reaching out
        /// one way from one column, or across the street between two. In concrete, a haunch under the head where it meets each column;
        /// or (<paramref name="steel"/>, one column only) a pair of steel girders for a head, a steel brace up to them from the column.
        /// </summary>
        private static void BuildPier(Context ctx, Vec2 p, Vec2 along, double underside, double[] feet, double[] feetGround, double headFrom, double headTo,
            MeshBuffer structures, bool steel = false)
        {
            // The frame: x along the line, z to its left.
            structures.SetFrame(ctx.Local(p.X, 0.0, p.Y), along.X, along.Y);
            float half = (float)MonorailPlanner.ColumnSize * 0.5f;
            steel &= feet.Length == 1;
            float top = ctx.LocalY(underside), bottom = top - (feet.Length > 1 ? PierFrameDepth : steel ? PierSteelDepth : PierHeadDepth);
            structures.Look = MonorailConcrete;
            for (int k = 0; k < feet.Length; k++)
            {
                float z = (float)feet[k];
                structures.AddBox(new Vector3(-half, ctx.LocalY(feetGround[k]) - 0.6f, z - half), new Vector3(half, steel ? top : bottom, z + half));
                if (steel)
                {
                    continue;
                }
                // The haunches, on the sides of the column its head goes: toward the other column, toward the line, or (a column
                // under the line's middle) both ways.
                for (float way = -1.0f; way <= 1.0f; way += 2.0f)
                {
                    bool reaches = feet.Length > 1 ? way == (k == 0 ? 1.0f : -1.0f) : way > 0.0f ? headTo > z + half + 0.5 : headFrom < z - half - 0.5;
                    if (!reaches)
                    {
                        continue;
                    }
                    float h0 = z + way * half, h1 = h0 + way * PierHaunchReach;
                    structures.AddBox(new Vector3(-half, bottom - PierHaunchDepth, Mathf.Min(h0, h1)), new Vector3(half, bottom, Mathf.Max(h0, h1)), includeBottom: true);
                }
            }
            if (!steel)
            {
                structures.AddBox(new Vector3(-PierHeadAlong, bottom, (float)headFrom), new Vector3(PierHeadAlong, top + 0.02f, (float)headTo), includeBottom: true);
                structures.ClearFrame();
                return;
            }
            // Steel: a girder either side of the column, and between them a brace from the column up to where the further beam sits.
            structures.Look = MonorailSteel;
            foreach (float x in new[] { -half - PierGirder, half })
            {
                structures.AddBox(new Vector3(x, bottom, (float)headFrom), new Vector3(x + PierGirder, top + 0.02f, (float)headTo), includeBottom: true);
            }
            structures.ClearFrame();
            Vec2 perp = along.Perp;
            Vector3 At(double x, double y, double z) => ctx.Local(p.X + along.X * x + perp.X * z, y, p.Y + along.Y * x + perp.Y * z);
            double foot = feet[0];
            foreach (double reach in new[] { headFrom - foot, headTo - foot })
            {
                // (A brace each way the head reaches well past the column.)
                if (System.Math.Abs(reach) < half + 1.5)
                {
                    continue;
                }
                double toward = reach > 0.0 ? 1.0 : -1.0, from = foot + toward * half, to = foot + reach * 0.82;
                double low = underside - PierSteelDepth - System.Math.Min(4.5, System.Math.Abs(to - from) * 0.9), high = underside - PierSteelDepth + 0.02;
                CityMeshBuilder.AddSlopedSlab(structures, At(-PierBrace, low + 0.5, from), At(PierBrace, low + 0.5, from), At(PierBrace, high, to), At(-PierBrace, high, to), 0.5f,
                    MonorailSteel, MonorailSteel);
            }
            structures.Look = MonorailConcrete;
        }

        // ---------------------------------------------------------------- a station

        private static void BuildStation(Context ctx, MonorailLine line, StationShape shape, MeshBuffer structures, bool far)
        {
            Vector3 V(Vec2 p, double y) => ctx.Local(p.X, y, p.Y);
            float half = (float)StationShape.HalfLength;
            double top = shape.PlatformTop, under = top - StationShape.PlatformThickness;
            double edge = shape.Edge, outer = shape.Outer;
            double beamUnder = shape.Station.Top - MonorailNetwork.BeamDepth;

            // The frames, and a strut up from each to each platform's edges.
            foreach (double along in shape.Columns)
            {
                Vec2 at = shape.At(along, 0.0);
                if (!ctx.Contains(at))
                {
                    continue;
                }
                // A frame: a column under each platform, its beam across under the beams and both platforms.
                double[] feet = { -shape.ColumnOut[1], shape.ColumnOut[0] };
                Vec2 right = shape.At(along, feet[0]), left = shape.At(along, feet[1]);
                BuildPier(ctx, at, shape.Station.Along, beamUnder, feet, new[] { ctx.Plan.GroundHeight(right.X, right.Y), ctx.Plan.GroundHeight(left.X, left.Y) },
                    System.Math.Min(feet[0] - 0.6, -outer), System.Math.Max(feet[1] + 0.6, outer), structures);
                for (int side = -1; side <= 1; side += 2)
                {
                    foreach (double out_ in new[] { edge + 0.45, outer - 0.45 })
                    {
                        Vec2 a = shape.At(along - 0.2, side * (out_ - 0.2)), b = shape.At(along + 0.2, side * (out_ - 0.2));
                        Vec2 c = shape.At(along + 0.2, side * (out_ + 0.2)), d = shape.At(along - 0.2, side * (out_ + 0.2));
                        CityMeshBuilder.AddSlopedSlab(structures, V(a, under), V(b, under), V(c, under), V(d, under), (float)(under - beamUnder), MonorailConcrete, MonorailUnder);
                    }
                }
            }

            // The platforms, panel by panel: the floor, a parapet along the outside, the canopy on posts.
            for (int side = 0; side < 2; side++)
            {
                double sign = side == 0 ? 1.0 : -1.0;
                // Where the platform's outside opens onto its join to the building beside it (StationJoins), if it has one.
                StationJoin join = StationJoins.For(ctx.Plan, shape.Station.Id, side);
                void Outside(double from, double to, System.Action<double, double> build)
                {
                    if (join == null || join.PlatformTo <= from || join.PlatformFrom >= to)
                    {
                        build(from, to);
                        return;
                    }
                    if (join.PlatformFrom > from) build(from, join.PlatformFrom);
                    if (join.PlatformTo < to) build(join.PlatformTo, to);
                }
                int panels = Mathf.CeilToInt(2.0f * half / PlatformPanel);
                double each = 2.0 * half / panels;
                for (int k = 0; k < panels; k++)
                {
                    double a0 = -half + k * each, a1 = a0 + each;
                    if (!ctx.Contains(shape.At((a0 + a1) * 0.5, sign * (edge + outer) * 0.5)))
                    {
                        continue;
                    }
                    Vec2 p0 = shape.At(a0, sign * edge), p1 = shape.At(a1, sign * edge), q0 = shape.At(a0, sign * outer), q1 = shape.At(a1, sign * outer);
                    CityMeshBuilder.AddSlopedSlab(structures, V(p0, top), V(p1, top), V(q1, top), V(q0, top), (float)StationShape.PlatformThickness, MonorailFloor, MonorailUnder);
                    if (shape.Hall)
                    {
                        // A hall's side wall, a panel of it: a sill, a head up to the roof, a pier at either end of the panel; between
                        // them the long window, open to the air.
                        double wall0 = sign * outer, wall1 = sign * (outer + StationShape.HallWall), ceiling = top + StationShape.HallHeight;
                        HallBox(shape, V, a0, a1, wall0, wall1, top + StationShape.HallHead, ceiling, structures);
                        if (far)
                        {
                            continue;
                        }
                        Outside(a0, a1, (from, to) => HallBox(shape, V, from, to, wall0, wall1, top - StationShape.PlatformThickness, top + StationShape.HallSill, structures));
                        HallBox(shape, V, a0, a0 + StationShape.HallPier * 0.5, wall0, wall1, top + StationShape.HallSill, top + StationShape.HallHead, structures);
                        HallBox(shape, V, a1 - StationShape.HallPier * 0.5, a1, wall0, wall1, top + StationShape.HallSill, top + StationShape.HallHead, structures);
                        continue;
                    }
                    double roof = top + StationShape.CanopyHeight;
                    Vec2 r0 = shape.At(a0, sign * (edge - 0.6)), r1 = shape.At(a1, sign * (edge - 0.6)), s0 = shape.At(a0, sign * (outer + 0.3)), s1 = shape.At(a1, sign * (outer + 0.3));
                    CityMeshBuilder.AddSlopedSlab(structures, V(r0, roof), V(r1, roof), V(s1, roof), V(s0, roof), 0.18f, MonorailCanopy, MonorailSteel);
                    if (far)
                    {
                        continue;
                    }
                    Outside(a0, a1, (from, to) => Parapet(shape, V, from, to, sign * outer, -sign, top, structures));
                    // A post at the panel's start (and the last panel's end), carrying the canopy.
                    Post(shape, V, a0, sign * (outer - 0.2), top, roof, structures);
                    if (k == panels - 1) Post(shape, V, a1, sign * (outer - 0.2), top, roof, structures);
                }
                if (shape.Hall)
                {
                    // A hall's end walls, over each platform's end: a doorway where the platform runs on onto its stair, the wall
                    // whole beside it; at the other end a window like the sides'.
                    for (int end = -1; end <= 1 && !far; end += 2)
                    {
                        if (!ctx.Contains(shape.At(end * half, sign * (edge + outer) * 0.5)))
                        {
                            continue;
                        }
                        double e0 = end * half, e1 = end * (half + StationShape.HallWall), ceiling = top + StationShape.HallHeight, out_ = outer + StationShape.HallWall;
                        if (end == shape.StairEnd(side))
                        {
                            double lane = System.Math.Min(outer, shape.LaneEdge(side));
                            HallBox(shape, V, e0, e1, sign * edge, sign * lane, top + StationShape.HallDoor, ceiling, structures);
                            HallBox(shape, V, e0, e1, sign * lane, sign * out_, top - StationShape.PlatformThickness, ceiling, structures);
                        }
                        else if (shape.HasLift[side])
                        {
                            // The lift's end: the shaft's front shows in an opening as wide as the shaft, the wall whole either side.
                            double low = shape.ColumnOut[side] - StationShape.LiftOuterHalf, high = shape.ColumnOut[side] + StationShape.LiftOuterHalf;
                            HallBox(shape, V, e0, e1, sign * edge, sign * low, top - StationShape.PlatformThickness, ceiling, structures);
                            HallBox(shape, V, e0, e1, sign * high, sign * out_, top - StationShape.PlatformThickness, ceiling, structures);
                            HallBox(shape, V, e0, e1, sign * low, sign * high, top + StationShape.HallDoor, ceiling, structures);
                        }
                        else
                        {
                            HallBox(shape, V, e0, e1, sign * edge, sign * out_, top - StationShape.PlatformThickness, top + StationShape.HallSill, structures);
                            HallBox(shape, V, e0, e1, sign * edge, sign * out_, top + StationShape.HallHead, ceiling, structures);
                            HallBox(shape, V, e0, e1, sign * edge, sign * (edge + StationShape.HallPier), top + StationShape.HallSill, top + StationShape.HallHead, structures);
                            HallBox(shape, V, e0, e1, sign * (out_ - StationShape.HallPier), sign * out_, top + StationShape.HallSill, top + StationShape.HallHead, structures);
                        }
                    }
                }
                else if (!far)
                {
                    // The platform's ends are closed, but where it runs on onto its stair: there only beside the stair's first lane.
                    for (int end = -1; end <= 1; end += 2)
                    {
                        if (!ctx.Contains(shape.At(end * half, sign * (edge + outer) * 0.5)))
                        {
                            continue;
                        }
                        double from = end == shape.StairEnd(side) ? System.Math.Min(outer, shape.LaneEdge(side)) : edge;
                        if (end != shape.StairEnd(side) && shape.HasLift[side])
                        {
                            // The lift's end: open as wide as the shaft, whose front closes it.
                            double low = shape.ColumnOut[side] - StationShape.LiftOuterHalf, high = shape.ColumnOut[side] + StationShape.LiftOuterHalf;
                            AcrossParapet(shape, V, end * half, sign * edge, sign * low, top, structures);
                            AcrossParapet(shape, V, end * half, sign * high, sign * outer, top, structures);
                        }
                        else if (outer - from > 0.05)
                        {
                            AcrossParapet(shape, V, end * half, sign * from, sign * outer, top, structures);
                        }
                    }
                }

                // The stair: each flight and landing, railed where StationShape says.
                List<StationStair> stair = shape.Stairs[side];
                Vec2 across = shape.Station.Along.Perp * (StationShape.StairWidth * 0.5);
                for (int k = 0; k < stair.Count; k++)
                {
                    StationStair part = stair[k];
                    if (!ctx.Contains(part.From))
                    {
                        continue;
                    }
                    Vector3 a = V(part.From + across, part.FromY), b = V(part.From - across, part.FromY);
                    Vector3 c = V(part.To - across, part.ToY), d = V(part.To + across, part.ToY);
                    if (part.IsLanding || far)
                    {
                        CityMeshBuilder.AddSlopedSlab(structures, a, b, c, d, 0.3f, MonorailFloor, MonorailUnder);
                    }
                    else
                    {
                        Steps(structures, a, b, c, d, part.Risers);
                    }
                    if (far)
                    {
                        continue;
                    }
                    Vector3 up = Vector3.up * StationParapet;
                    foreach ((Vector3 p, Vector3 q, Vector3 inside, bool railed) in new[]
                    {
                        (a, d, b, part.RailLeft), (b, c, a, part.RailRight), (a, b, d, part.RailFrom), (d, c, a, part.RailTo),
                    })
                    {
                        if (!railed)
                        {
                            continue;
                        }
                        Vector3 inward = inside - p;
                        inward.y = 0.0f;
                        inward = inward.normalized * StationParapetThickness;
                        CityMeshBuilder.AddSlopedSlab(structures, p + up, p + inward + up, q + inward + up, q + up, StationParapet + 0.3f, MonorailSteel, MonorailSteel);
                    }
                }
            }

            // A hall's roof, over both platforms and the beams between, panel by panel; and over each portal a head from the cars'
            // clearance up to it.
            if (shape.Hall)
            {
                double reach = outer + StationShape.HallWall + HallEaves, ceiling = top + StationShape.HallHeight, over = ceiling + StationShape.HallRoof;
                int panels = Mathf.CeilToInt(2.0f * half / PlatformPanel);
                double each = 2.0 * half / panels;
                for (int k = 0; k < panels; k++)
                {
                    double a0 = -half + k * each - (k == 0 ? HallEaves + StationShape.HallWall : 0.0);
                    double a1 = -half + (k + 1) * each + (k == panels - 1 ? HallEaves + StationShape.HallWall : 0.0);
                    if (!ctx.Contains(shape.At(-half + (k + 0.5) * each, 0.0)))
                    {
                        continue;
                    }
                    Vec2 a = shape.At(a0, -reach), b = shape.At(a1, -reach), c = shape.At(a1, reach), d = shape.At(a0, reach);
                    CityMeshBuilder.AddSlopedSlab(structures, V(a, over), V(b, over), V(c, over), V(d, over), (float)StationShape.HallRoof, MonorailCanopy, MonorailSoffit);
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    if (ctx.Contains(shape.At(end * half, 0.0)))
                    {
                        HallBox(shape, V, end * half, end * (half + StationShape.HallWall), -edge, edge, top + StationShape.HallPortal, ceiling, structures);
                    }
                }
            }

            for (int side = 0; side < 2; side++)
            {
                BuildStationLift(ctx, shape, side, structures, far);
                BuildStationJoin(ctx, shape, side, StationJoins.For(ctx.Plan, shape.Station.Id, side), structures, far);
            }

            // The stairs' corner posts, from the ground up to the landings they carry.
            if (!far)
            {
                foreach ((Vec2 at, double height) in shape.Posts)
                {
                    if (!ctx.Contains(at))
                    {
                        continue;
                    }
                    Vector3 foot = V(at, ctx.Plan.GroundHeight(at.X, at.Y) - 0.3);
                    structures.Look = MonorailSteel;
                    structures.AddBox(new Vector3(foot.x - StationPost, foot.y, foot.z - StationPost), new Vector3(foot.x + StationPost, ctx.LocalY(height) - 0.3f, foot.z + StationPost));
                }
            }
        }

        /// <summary>
        /// A station lift's shaft: how far it goes on over the cabin standing at the platform, its roof's thickness and how far that
        /// reaches out, the band in the line's red under it (how high, how far proud of the wall), and how deep its footing goes.
        /// </summary>
        private const float LiftOverrun = 0.45f, LiftRoof = 0.2f, LiftEaves = 0.15f, LiftBand = 0.5f, LiftBandProud = 0.02f, LiftFooting = 1.2f;

        /// <summary>
        /// A platform's lift (World.LiftPlan.ForStation, StationShape.PlaceLift): its shaft from a footing under the street up past the
        /// platform, a doorway in its front on both levels with the call button beside each; the gangway from the platform's end to
        /// its front; the apron sloping from its doorway at the street down to the ground. The cabin and the doors are LiftView's.
        /// The chunk's that has the shaft's middle.
        /// </summary>
        private static void BuildStationLift(Context ctx, StationShape shape, int side, MeshBuffer structures, bool far)
        {
            if (!shape.HasLift[side])
            {
                return;
            }
            double sign = side == 0 ? 1.0 : -1.0, column = shape.ColumnOut[side], reach = StationShape.LiftOuterHalf;
            Vec2 middle = shape.At(shape.LiftAlong[side], sign * column);
            LiftPlan lift = ctx.Contains(middle) ? LiftPlan.ForStation(ctx.Plan, shape.Station.Id, side) : null;
            if (lift == null)
            {
                return;
            }
            Vector3 V(Vec2 p, double y) => ctx.Local(p.X, y, p.Y);
            float ground = lift.FloorY(0), platform = lift.FloorY(1), top = platform + LiftPlan.CabinHeight + LiftPlan.CabinSlab + LiftOverrun;
            float outer = (float)reach, outerLong = (float)StationShape.LiftOuterHalfLong;

            // The gangway: the platform's floor on from its end to the shaft's front, railed either side (outside a hall's end wall too).
            double end = shape.LiftEnd(side), h0 = end * StationShape.HalfLength, h1 = end * (StationShape.HalfLength + StationShape.LiftGangway);
            double from = System.Math.Min(h0, h1), to = System.Math.Max(h0, h1);
            Vec2 a = shape.At(from, sign * (column - reach)), b = shape.At(to, sign * (column - reach));
            Vec2 c = shape.At(to, sign * (column + reach)), d = shape.At(from, sign * (column + reach));
            CityMeshBuilder.AddSlopedSlab(structures, V(a, platform), V(b, platform), V(c, platform), V(d, platform), (float)StationShape.PlatformThickness, MonorailFloor,
                MonorailUnder);
            if (!far)
            {
                double wall = shape.Hall ? StationShape.HallWall : 0.0;
                double railFrom = end > 0.0 ? from + wall : from, railTo = end > 0.0 ? to : to - wall;
                Parapet(shape, V, railFrom, railTo, sign * (column - reach), sign, platform, structures);
                Parapet(shape, V, railFrom, railTo, sign * (column + reach), -sign, platform, structures);

                // The apron at the street: level with the lift's floor at its doorway, down to the ground at its foot's two corners.
                double foot = h1 - end * shape.LiftApronLength[side];
                Vec2 n0 = shape.At(h1, sign * (column - reach)), n1 = shape.At(h1, sign * (column + reach));
                Vec2 f0 = shape.At(foot, sign * (column - reach)), f1 = shape.At(foot, sign * (column + reach));
                CityMeshBuilder.AddSlopedSlab(structures, V(n0, ground), V(n1, ground), V(f1, shape.LiftApronFoot[side][1]), V(f0, shape.LiftApronFoot[side][0]), LiftFooting,
                    MonorailFloor, MonorailConcrete);
            }

            // In the lift's own frame: its shaft's middle, +z on away from the platform. Heights as the world has them.
            structures.SetFrame(ctx.Local(middle.X, 0.0, middle.Y), lift.AxisX, lift.AxisZ);
            structures.Look = MonorailConcrete;
            if (far)
            {
                structures.AddBox(new Vector3(-outer, ground - LiftFooting, -outerLong), new Vector3(outer, top, outerLong));
            }
            else
            {
                CityMeshBuilder.AddLiftShaft(structures, lift, 0.0f, 0.0f, ground, top, platform - ground, MonorailConcrete);
                // (The footing stops short of the cabin's floor standing at the street.)
                structures.AddBox(new Vector3(-outer, ground - LiftFooting, -outerLong), new Vector3(outer, ground - LiftPlan.CabinSlab - 0.03f, outerLong));
                for (int floor = 0; floor < lift.Floors; floor++)
                {
                    CityMeshBuilder.AddLiftButton(structures, lift.CallButton(floor), lift.DoorOut, lift.DoorSide < 2);
                }
                structures.Look = MonorailCanopy;
                structures.AddBox(new Vector3(-outer - LiftBandProud, top - LiftBand, -outerLong - LiftBandProud), new Vector3(outer + LiftBandProud, top, outerLong + LiftBandProud),
                    includeBottom: true);
            }
            structures.Look = MonorailSteel;
            structures.AddBox(new Vector3(-outer - LiftEaves, top, -outerLong - LiftEaves), new Vector3(outer + LiftEaves, top + LiftRoof, outerLong + LiftEaves), includeBottom: true);
            structures.ClearFrame();
            structures.Look = MonorailConcrete;
        }

        /// <summary>
        /// A platform's join to the building beside it (World.StationJoins): a landing before the building's doorway at its storey's
        /// floor, a flight of steps along the wall up or down to the platform's level, and a landing there that the platform's outside
        /// opens onto; railed along the side away from the wall and across its two ends. All of it between the platform's outside and
        /// the wall, which carry it. The chunk's that has its middle.
        /// </summary>
        private static void BuildStationJoin(Context ctx, StationShape shape, int side, StationJoin join, MeshBuffer structures, bool far)
        {
            double sign = side == 0 ? 1.0 : -1.0;
            if (join == null || !ctx.Contains(shape.At((join.From + join.To) * 0.5, sign * (join.Inner + join.Outer) * 0.5)))
            {
                return;
            }
            Vector3 V(Vec2 p, double y) => ctx.Local(p.X, y, p.Y);
            double wall = join.Outer + StationJoins.IntoTheWall;
            void Deck(double from, double to, double inner, double y)
            {
                Vec2 a = shape.At(from, sign * inner), b = shape.At(to, sign * inner), c = shape.At(to, sign * wall), d = shape.At(from, sign * wall);
                CityMeshBuilder.AddSlopedSlab(structures, V(a, y), V(b, y), V(c, y), V(d, y), StationJoins.DeckThickness, MonorailFloor, MonorailSteel);
            }
            if (join.Risers == 0)
            {
                // Level with the platform: one landing, open to it, railed across its ends.
                Deck(join.DoorFrom, join.DoorTo, shape.Outer, join.PlatformY);
                if (!far)
                {
                    AcrossParapet(shape, V, join.DoorFrom, sign * shape.Outer, sign * join.Outer, join.PlatformY, structures);
                    AcrossParapet(shape, V, join.DoorTo, sign * shape.Outer, sign * join.Outer, join.PlatformY, structures);
                }
                return;
            }
            Deck(join.DoorFrom, join.DoorTo, join.Inner, join.FloorY);
            Deck(join.PlatformFrom, join.PlatformTo, shape.Outer, join.PlatformY);

            // The flight, from the higher of the two landings down to the lower.
            bool doorHigher = join.FloorY > join.PlatformY;
            double high = doorHigher ? join.FlightFrom : join.FlightTo, low = doorHigher ? join.FlightTo : join.FlightFrom;
            double highY = System.Math.Max(join.FloorY, join.PlatformY), lowY = System.Math.Min(join.FloorY, join.PlatformY);
            Vector3 f0 = V(shape.At(high, sign * join.Inner), highY), f1 = V(shape.At(high, sign * wall), highY);
            Vector3 f2 = V(shape.At(low, sign * wall), lowY), f3 = V(shape.At(low, sign * join.Inner), lowY);
            if (far)
            {
                CityMeshBuilder.AddSlopedSlab(structures, f0, f1, f2, f3, 0.3f, MonorailFloor, MonorailSteel);
                return;
            }
            Steps(structures, f0, f1, f2, f3, join.Risers);

            // The rails: along the door's landing and the flight on the side away from the wall, and across the two far ends.
            bool doorFirst = join.DoorTo <= join.PlatformFrom;
            Parapet(shape, V, join.DoorFrom, join.DoorTo, sign * join.Inner, sign, join.FloorY, structures);
            AcrossParapet(shape, V, doorFirst ? join.DoorFrom : join.DoorTo, sign * join.Inner, sign * join.Outer, join.FloorY, structures);
            AcrossParapet(shape, V, doorFirst ? join.PlatformTo : join.PlatformFrom, sign * shape.Outer, sign * join.Outer, join.PlatformY, structures);
            Vector3 up = Vector3.up * StationParapet, inward = f1 - f0;
            inward.y = 0.0f;
            inward = inward.normalized * StationParapetThickness;
            CityMeshBuilder.AddSlopedSlab(structures, f0 + up, f0 + inward + up, f3 + inward + up, f3 + up, StationParapet + 0.3f, MonorailSteel, MonorailSteel);
        }

        /// <summary>A hall's roof reaches this far out past its walls.</summary>
        private const double HallEaves = 0.35;

        /// <summary>A block of a hall's wall: between two places along the station and two distances left of the line, from one height up to another.</summary>
        private static void HallBox(StationShape shape, System.Func<Vec2, double, Vector3> v, double along0, double along1, double left0, double left1, double from, double to,
            MeshBuffer structures)
        {
            Vec2 a = shape.At(along0, left0), b = shape.At(along1, left0), c = shape.At(along1, left1), d = shape.At(along0, left1);
            CityMeshBuilder.AddSlopedSlab(structures, v(a, to), v(b, to), v(c, to), v(d, to), (float)(to - from), MonorailConcrete, MonorailConcrete);
        }

        /// <summary>A parapet along a platform's edge from one place along the station to another, <paramref name="inward"/> the way its thickness goes.</summary>
        private static void Parapet(StationShape shape, System.Func<Vec2, double, Vector3> v, double from, double to, double left, double inward, double floor,
            MeshBuffer structures)
        {
            if (to - from < 0.05)
            {
                return;
            }
            double y = floor + StationParapet;
            Vec2 a = shape.At(from, left), b = shape.At(to, left), c = shape.At(to, left + inward * StationParapetThickness), d = shape.At(from, left + inward * StationParapetThickness);
            CityMeshBuilder.AddSlopedSlab(structures, v(a, y), v(b, y), v(c, y), v(d, y), StationParapet, MonorailSteel, MonorailSteel);
        }

        /// <summary>A parapet across the station (along a gangway's side), from one distance left of the line to another.</summary>
        private static void AcrossParapet(StationShape shape, System.Func<Vec2, double, Vector3> v, double along, double left0, double left1, double floor,
            MeshBuffer structures)
        {
            double y = floor + StationParapet, t = StationParapetThickness * 0.5;
            Vec2 a = shape.At(along - t, left0), b = shape.At(along + t, left0), c = shape.At(along + t, left1), d = shape.At(along - t, left1);
            CityMeshBuilder.AddSlopedSlab(structures, v(a, y), v(b, y), v(c, y), v(d, y), StationParapet, MonorailSteel, MonorailSteel);
        }

        private static void Post(StationShape shape, System.Func<Vec2, double, Vector3> v, double along, double left, double from, double to, MeshBuffer structures)
        {
            Vec2 a = shape.At(along - StationPost, left - StationPost), b = shape.At(along + StationPost, left - StationPost);
            Vec2 c = shape.At(along + StationPost, left + StationPost), d = shape.At(along - StationPost, left + StationPost);
            CityMeshBuilder.AddSlopedSlab(structures, v(a, to), v(b, to), v(c, to), v(d, to), (float)(to - from), MonorailSteel, MonorailSteel);
        }

        /// <summary>
        /// A flight of steps over the quad a (start, one edge), b (start, the other), c (end, other), d (end, one), falling from the start's
        /// height to the end's: each step a block with its top level.
        /// </summary>
        private static void Steps(MeshBuffer structures, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int risers)
        {
            float rise = (a.y - d.y) / risers;
            for (int k = 0; k < risers; k++)
            {
                float s0 = k / (float)risers, s1 = (k + 1) / (float)risers;
                float y = a.y - rise * k;   // the step stood on after k steps down is the start's level less k rises
                Vector3 p0 = Vector3.Lerp(a, d, s0), p1 = Vector3.Lerp(a, d, s1), q0 = Vector3.Lerp(b, c, s0), q1 = Vector3.Lerp(b, c, s1);
                p0.y = p1.y = q0.y = q1.y = y - rise;
                CityMeshBuilder.AddSlopedSlab(structures, p0, q0, q1, p1, rise + 0.25f, MonorailFloor, MonorailUnder);
            }
        }
    }
}
