using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    public static partial class CitySurfaceBuilder
    {
        // ---------------------------------------------------------------- the monorail (World/Plan/MonorailPlanner, docs/LAYERED_CITY_PLAN.md)

        /// <summary>A pier's column (half its side) and the cap the beam rests on (half its length along the beam, half across, its depth).</summary>
        private const float MonorailColumn = 0.6f, MonorailCapAlong = 0.8f, MonorailCapAcross = 1.1f, MonorailCapDepth = 0.9f;

        /// <summary>Under a station with a block over it the columns are this much thicker, their caps this much longer and deeper.</summary>
        private const float BlockColumnTimes = 2.0f;

        /// <summary>A station's platform is drawn in panels this long (each the chunk's it is in), a parapet's height and thickness, a post's half side.</summary>
        private const float PlatformPanel = 8.0f, StationParapet = 1.15f, StationParapetThickness = 0.12f, StationPost = 0.12f;

        /// <summary>How many chunks from its middle a station's stairs can reach (a tall one's go on down the street).</summary>
        private const int StationReachChunks = 6;

        private static Color32 MonorailConcrete => SurfaceLook.Pack(new Color32(204, 202, 196, 255), (int)WallMaterial.Concrete, 0.5f);
        private static Color32 MonorailUnder => SurfaceLook.Pack(new Color32(150, 150, 148, 255), (int)WallMaterial.Concrete, 0.6f);
        private static Color32 MonorailSteel => SurfaceLook.Pack(new Color32(70, 92, 110, 255), (int)WallMaterial.Metal, 0.5f);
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
                BuildMonorailColumn(ctx, pier.P, pier.Along, pier.Ground, pier.Underside, (float)pier.Out + MonorailCapAcross, 1.0f, structures);
            }
            var near = new List<int>();
            monorail.StationsNear(chunkX, chunkY, StationReachChunks, near);
            foreach (int id in near)
            {
                BuildStation(ctx, monorail.Lines[monorail.Stations[id].Line], monorail.ShapeOf(ctx.Plan, id), structures, far);
            }
            near.Clear();
            monorail.GatesNear(chunkX, chunkY, near);
            foreach (int id in near)
            {
                BuildGate(ctx, monorail.Gates[id], structures, far);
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
        }

        /// <summary>A column on the street's centreline with a cap under what it carries, <paramref name="capAcross"/> either side of the line.</summary>
        private static void BuildMonorailColumn(Context ctx, Vec2 p, Vec2 along, double ground, double underside, float capAcross, float times, MeshBuffer structures)
        {
            structures.SetFrame(ctx.Local(p.X, 0.0, p.Y), along.X, along.Y);
            float column = MonorailColumn * times, capAlong = MonorailCapAlong * times;
            float top = ctx.LocalY(underside), capBottom = top - MonorailCapDepth * times, foot = ctx.LocalY(ground) - 0.6f;
            structures.Look = MonorailConcrete;
            structures.AddBox(new Vector3(-column, foot, -column), new Vector3(column, capBottom, column));
            structures.AddBox(new Vector3(-capAlong, capBottom, -capAcross), new Vector3(capAlong, top + 0.02f, capAcross), includeBottom: true);
            structures.ClearFrame();
        }

        // ---------------------------------------------------------------- a station

        private static void BuildStation(Context ctx, MonorailLine line, StationShape shape, MeshBuffer structures, bool far)
        {
            Vector3 V(Vec2 p, double y) => ctx.Local(p.X, y, p.Y);
            float half = (float)StationShape.HalfLength;
            double top = shape.PlatformTop, under = top - StationShape.PlatformThickness;
            double edge = shape.Edge, outer = shape.Outer;
            double beamUnder = shape.Station.Top - MonorailNetwork.BeamDepth;
            bool block = shape.HasBlock;
            if (block)
            {
                BuildStationBlock(ctx, shape, structures, far);
            }

            // The columns: under the beam, their caps out under both platforms, a strut up to each platform's edges.
            foreach (double along in shape.Columns)
            {
                Vec2 at = shape.At(along, 0.0);
                if (!ctx.Contains(at))
                {
                    continue;
                }
                BuildMonorailColumn(ctx, at, shape.Station.Along, ctx.Plan.GroundHeight(at.X, at.Y), beamUnder, (float)(block ? shape.BlockHalf : shape.Outer),
                    block ? BlockColumnTimes : 1.0f, structures);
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

            // The platforms, panel by panel: the floor, a parapet along the outside (but where the gangway leaves), the canopy on posts.
            for (int side = 0; side < 2; side++)
            {
                double sign = side == 0 ? 1.0 : -1.0;
                double gangway = -sign * (half - StationShape.GangwayLength * 0.5);   // where along this platform its gangway is (StationShape.Of)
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
                    if (block)
                    {
                        continue;   // its walls and the floor over the hall are the block's (BuildStationBlock)
                    }
                    double roof = top + StationShape.CanopyHeight;
                    Vec2 r0 = shape.At(a0, sign * (edge - 0.6)), r1 = shape.At(a1, sign * (edge - 0.6)), s0 = shape.At(a0, sign * (outer + 0.3)), s1 = shape.At(a1, sign * (outer + 0.3));
                    CityMeshBuilder.AddSlopedSlab(structures, V(r0, roof), V(r1, roof), V(s1, roof), V(s0, roof), 0.18f, MonorailCanopy, MonorailSteel);
                    if (far)
                    {
                        continue;
                    }
                    // The parapet, in the stretches of this panel the gangway does not open.
                    double g0 = gangway - StationShape.GangwayLength * 0.5, g1 = gangway + StationShape.GangwayLength * 0.5;
                    if (a0 < g0) Parapet(shape, V, a0, System.Math.Min(a1, g0), sign * outer, -sign, top, structures);
                    if (a1 > g1) Parapet(shape, V, System.Math.Max(a0, g1), a1, sign * outer, -sign, top, structures);
                    // A post at the panel's start (and the last panel's end), carrying the canopy.
                    Post(shape, V, a0, sign * (outer - 0.2), top, roof, structures);
                    if (k == panels - 1) Post(shape, V, a1, sign * (outer - 0.2), top, roof, structures);
                }

                // The gangway out to the stair's head, a parapet either side of it.
                double stairInner = shape.StairOut - StationShape.StairWidth * 0.5, stairOuter = shape.StairOut + StationShape.StairWidth * 0.5;
                if (ctx.Contains(shape.At(gangway, sign * (outer + stairInner) * 0.5)))
                {
                    double h0 = gangway - StationShape.GangwayLength * 0.5, h1 = gangway + StationShape.GangwayLength * 0.5;
                    Vec2 a = shape.At(h0, sign * outer), b = shape.At(h1, sign * outer), c = shape.At(h1, sign * stairInner), d = shape.At(h0, sign * stairInner);
                    CityMeshBuilder.AddSlopedSlab(structures, V(a, top), V(b, top), V(c, top), V(d, top), (float)StationShape.PlatformThickness, MonorailFloor, MonorailUnder);
                    if (!far)
                    {
                        AcrossParapet(shape, V, h0, sign * outer, sign * stairInner, top, structures);
                        AcrossParapet(shape, V, h1, sign * outer, sign * stairInner, top, structures);
                    }
                }

                // The stair: each flight and landing, a parapet along both its sides, a post under each landing down to the street.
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
                    // (Not along the head's inner side: the gangway comes onto it there.)
                    Vector3 up = Vector3.up * StationParapet;
                    foreach ((Vector3 p, Vector3 q, bool skip) in new[] { (a, d, k == 0 && sign < 0.0), (b, c, k == 0 && sign > 0.0) })
                    {
                        if (skip)
                        {
                            continue;
                        }
                        Vector3 inward = ((p == a ? b : a) - p).normalized * StationParapetThickness;
                        CityMeshBuilder.AddSlopedSlab(structures, p + up, p + inward + up, q + inward + up, q + up, StationParapet + 0.3f, MonorailSteel, MonorailSteel);
                    }
                    if (part.IsLanding)
                    {
                        Vec2 middle = (part.From + part.To) * 0.5;
                        float ground = ctx.LocalY(ctx.Plan.GroundHeight(middle.X, middle.Y));
                        Vector3 at = V(middle, 0.0);
                        float under_ = ctx.LocalY(part.FromY) - 0.3f;
                        if (under_ > ground + 0.3f)
                        {
                            structures.Look = MonorailSteel;
                            structures.AddBox(new Vector3(at.x - StationPost, ground - 0.3f, at.z - StationPost), new Vector3(at.x + StationPost, under_, at.z + StationPost));
                        }
                    }
                }
            }
        }

        // ---------------------------------------------------------------- a block over a station (StationShape.HasBlock)

        /// <summary>A block's storey, from its floor: a band of wall, a band of windows, the wall over them; a pier between windows every so far.</summary>
        private const float BlockSpandrel = 1.0f, BlockWindows = 1.6f, BlockPier = 0.5f, BlockBay = 2.8f, BlockParapet = 1.1f;

        /// <summary>The hall's long walls: open over a sill between piers this far apart, a band of wall under the ceiling; the door a gangway leaves by.</summary>
        private const float HallPier = 0.6f, HallBay = 4.0f, HallLintel = 0.8f, GangwayDoorHeight = 3.5f;

        /// <summary>A block's walls, the bands between its storeys' windows, its windows and its roof.</summary>
        private readonly struct BlockPaint
        {
            public readonly Color32 Wall, Band, Glass, Roof;

            public BlockPaint(Color32 wall, Color32 band, Color32 glass)
            {
                Wall = SurfaceLook.Pack(wall, (int)WallMaterial.Plaster, 0.45f);
                Band = SurfaceLook.Pack(band, (int)WallMaterial.Concrete, 0.4f);
                Glass = SurfaceLook.Pack(glass, (int)WallMaterial.Metal, 0.1f);
                Roof = SurfaceLook.Pack(new Color32(92, 94, 98, 255), (int)WallMaterial.Concrete, 0.6f);
            }
        }

        /// <summary>The looks a block wears (StationShape.BlockLooks of them): cream and orange, mint and white, grey concrete, brown brick and cream.</summary>
        private static BlockPaint PaintOf(int look)
        {
            switch (look)
            {
                case 0: return new BlockPaint(new Color32(226, 204, 160, 255), new Color32(198, 122, 62, 255), new Color32(44, 58, 78, 255));
                case 1: return new BlockPaint(new Color32(178, 206, 192, 255), new Color32(228, 230, 226, 255), new Color32(40, 60, 70, 255));
                case 2: return new BlockPaint(new Color32(152, 154, 158, 255), new Color32(98, 102, 110, 255), new Color32(36, 48, 66, 255));
                default: return new BlockPaint(new Color32(150, 88, 70, 255), new Color32(214, 200, 172, 255), new Color32(46, 52, 64, 255));
            }
        }

        /// <summary>
        /// The block over a station, bay by bay along it (each bay the chunk's its middle is in): the hall's long walls, open over a sill so
        /// the trains are seen from the street; its ends, closed but for the trains' doorway; the floor over the hall; the storeys over
        /// that, a sealed shell of walls and windows; the roof. A distant chunk leaves out the piers between the windows.
        /// </summary>
        private static void BuildStationBlock(Context ctx, StationShape shape, MeshBuffer structures, bool far)
        {
            BlockPaint paint = PaintOf(shape.Station.BlockLook);
            double half = StationShape.HalfLength, wall = StationShape.BlockWall;
            double outer = shape.Outer, blockHalf = shape.BlockHalf, portal = shape.PortalHalf;
            double floor = shape.PlatformTop, under = floor - StationShape.PlatformThickness, ceiling = shape.HallCeiling;
            double storeys = ceiling + StationShape.BlockFloor, top = shape.BlockTop;
            int count = shape.Station.BlockStoreys;

            var draw = new BlockDraw(ctx, shape.Station.P, shape.Station.Along, structures, paint, far);

            int panels = Mathf.CeilToInt((float)(2.0 * half / PlatformPanel));
            double each = 2.0 * half / panels;
            for (int k = 0; k < panels; k++)
            {
                double a0 = -half + k * each, a1 = a0 + each;
                if (!ctx.Contains(shape.At((a0 + a1) * 0.5, 0.0)))
                {
                    continue;
                }
                bool first = k == 0, last = k == panels - 1;

                // The floor over the hall, and the roof with its parapet.
                draw.Box(a0, a1, -blockHalf, blockHalf, ceiling, storeys, MonorailUnder);
                draw.Box(a0, a1, -blockHalf, blockHalf, top - 0.3, top, paint.Roof);
                for (int side = -1; side <= 1; side += 2)
                {
                    draw.Box(a0, a1, System.Math.Min(side * blockHalf, side * (blockHalf - 0.3)), System.Math.Max(side * blockHalf, side * (blockHalf - 0.3)), top, top + BlockParapet, paint.Wall);
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    double l0 = System.Math.Min(side * outer, side * blockHalf), l1 = System.Math.Max(side * outer, side * blockHalf);
                    // The hall's long wall: a sill, piers, a band under the ceiling; open where the gangway leaves (StationShape.Of: the left
                    // platform's at the line's near end, the right one's at its far end).
                    double gangway = -side * (half - StationShape.GangwayLength * 0.5);
                    double g0 = gangway - StationShape.GangwayLength * 0.5, g1 = gangway + StationShape.GangwayLength * 0.5;
                    foreach ((double f, double t) in new[] { (a0, System.Math.Min(a1, g0)), (System.Math.Max(a0, g1), a1) })
                    {
                        draw.Box(f, t, l0, l1, under, floor + StationParapet, paint.Band);
                    }
                    draw.Box(System.Math.Max(a0, g0), System.Math.Min(a1, g1), l0, l1, floor + GangwayDoorHeight, ceiling, paint.Wall);
                    draw.Box(a0, System.Math.Min(a1, g0), l0, l1, ceiling - HallLintel, ceiling, paint.Wall);
                    draw.Box(System.Math.Max(a0, g1), a1, l0, l1, ceiling - HallLintel, ceiling, paint.Wall);
                    int hallBays = Mathf.Max(1, Mathf.RoundToInt((float)(each / HallBay)));
                    for (int p = 0; p <= hallBays; p++)
                    {
                        double at = a0 + each * p / hallBays;
                        double f = System.Math.Max(a0, at - HallPier * 0.5), t = System.Math.Min(a1, at + HallPier * 0.5);
                        if (t > g0 && f < g1)
                        {
                            continue;   // the gangway's doorway
                        }
                        draw.Box(f, t, l0, l1, floor + StationParapet, ceiling - HallLintel, paint.Wall);
                    }
                    // The storeys over it.
                    for (int s = 0; s < count; s++)
                    {
                        draw.StoreyWall(true, side * blockHalf, side, a0, a1, storeys + s * StationShape.BlockStorey);
                    }
                }

                // The ends: the hall's, closed either side of the trains' doorway and over it; the storeys' over that.
                foreach ((bool here, double at, double inward) in new[] { (first, -half, -1.0), (last, half, 1.0) })
                {
                    if (!here)
                    {
                        continue;
                    }
                    double e0 = System.Math.Min(at, at - inward * wall), e1 = System.Math.Max(at, at - inward * wall);
                    double doorTop = shape.Station.Top + MonorailCarKit.RoofTop + StationShape.PortalOver;
                    draw.Box(e0, e1, -blockHalf, -portal, under, ceiling, paint.Wall);
                    draw.Box(e0, e1, portal, blockHalf, under, ceiling, paint.Wall);
                    draw.Box(e0, e1, -portal, portal, doorTop, ceiling, paint.Band);
                    for (int s = 0; s < count; s++)
                    {
                        draw.StoreyWall(false, at, inward, -blockHalf, blockHalf, storeys + s * StationShape.BlockStorey);
                    }
                    draw.Box(e0, System.Math.Min(e1, e0 + 0.3), -blockHalf, blockHalf, top, top + BlockParapet, paint.Wall);
                }
            }
        }

        /// <summary>
        /// A gate block (World.MonorailGate), bay by bay along it (each bay the chunk's its middle is in): a deck under the beams on two
        /// thick columns, an arcade either side of the trains, ends closed but for their doorway, storeys over them, a roof.
        /// </summary>
        private static void BuildGate(Context ctx, MonorailGate gate, MeshBuffer structures, bool far)
        {
            BlockPaint paint = PaintOf(gate.Look);
            var draw = new BlockDraw(ctx, gate.P, gate.Along, structures, paint, far);
            double half = gate.HalfLength, wall = StationShape.BlockWall, blockHalf = MonorailGate.HalfWidth, portal = MonorailGate.PortalHalf;
            double under = gate.Under, deck = gate.Top - MonorailNetwork.BeamDepth, ceiling = gate.Ceiling;
            double storeys = ceiling + StationShape.BlockFloor, top = gate.BlockTop;
            double sill = gate.Top + GateSill;

            // Its two columns, a bay in from each end.
            foreach (double along in new[] { -half + GateColumnIn, half - GateColumnIn })
            {
                Vec2 at = gate.At(along, 0.0);
                if (ctx.Contains(at))
                {
                    BuildMonorailColumn(ctx, at, gate.Along, ctx.Plan.GroundHeight(at.X, at.Y), under, (float)blockHalf, BlockColumnTimes, structures);
                }
            }

            int bays = Mathf.Max(1, Mathf.CeilToInt((float)(2.0 * half / GateBay)));
            double each = 2.0 * half / bays;
            for (int k = 0; k < bays; k++)
            {
                double a0 = -half + k * each, a1 = a0 + each;
                if (!ctx.Contains(gate.At((a0 + a1) * 0.5, 0.0)))
                {
                    continue;
                }
                draw.Box(a0, a1, -blockHalf, blockHalf, under, deck, MonorailUnder);
                draw.Box(a0, a1, -blockHalf, blockHalf, ceiling, storeys, MonorailUnder);
                draw.Box(a0, a1, -blockHalf, blockHalf, top - 0.3, top, paint.Roof);
                for (int side = -1; side <= 1; side += 2)
                {
                    double l0 = System.Math.Min(side * portal, side * blockHalf), l1 = System.Math.Max(side * portal, side * blockHalf);
                    // The arcade beside the trains: a sill, a pier at each end of the bay, a band under the ceiling.
                    draw.Box(a0, a1, l0, l1, deck, sill, paint.Band);
                    draw.Box(a0, a1, l0, l1, ceiling - HallLintel, ceiling, paint.Wall);
                    draw.Box(a0, a0 + HallPier * 0.5, l0, l1, sill, ceiling - HallLintel, paint.Wall);
                    draw.Box(a1 - HallPier * 0.5, a1, l0, l1, sill, ceiling - HallLintel, paint.Wall);
                    for (int s = 0; s < gate.Storeys; s++)
                    {
                        draw.StoreyWall(true, side * blockHalf, side, a0, a1, storeys + s * StationShape.BlockStorey);
                    }
                    draw.Box(a0, a1, System.Math.Min(side * blockHalf, side * (blockHalf - 0.3)), System.Math.Max(side * blockHalf, side * (blockHalf - 0.3)), top, top + BlockParapet, paint.Wall);
                }
                foreach ((bool here, double at, double inward) in new[] { (k == 0, -half, -1.0), (k == bays - 1, half, 1.0) })
                {
                    if (!here)
                    {
                        continue;
                    }
                    double e0 = System.Math.Min(at, at - inward * wall), e1 = System.Math.Max(at, at - inward * wall);
                    draw.Box(e0, e1, -portal, portal, gate.DoorTop, ceiling, paint.Band);
                    for (int s = 0; s < gate.Storeys; s++)
                    {
                        draw.StoreyWall(false, at, inward, -blockHalf, blockHalf, storeys + s * StationShape.BlockStorey);
                    }
                    draw.Box(e0, System.Math.Min(e1, e0 + 0.3), -blockHalf, blockHalf, top, top + BlockParapet, paint.Wall);
                }
            }
        }

        /// <summary>A gate block is built in bays this long, its arcade's sill this far over the beams' top, its two columns this far in from its ends.</summary>
        private const float GateBay = 5.0f, GateSill = 1.3f, GateColumnIn = 3.0f;

        /// <summary>
        /// Draws the boxes of a block over the line in the block's own frame: so far along the line from its middle, so far to the left
        /// of it, from one height up to another.
        /// </summary>
        private readonly struct BlockDraw
        {
            private readonly Context _ctx;
            private readonly Vec2 _p, _along;
            private readonly MeshBuffer _structures;
            private readonly BlockPaint _paint;
            private readonly bool _far;

            public BlockDraw(Context ctx, Vec2 p, Vec2 along, MeshBuffer structures, BlockPaint paint, bool far)
            {
                _ctx = ctx;
                _p = p;
                _along = along;
                _structures = structures;
                _paint = paint;
                _far = far;
            }

            private Vector3 V(double along, double left, double y)
            {
                Vec2 p = _p + _along * along + _along.Perp * left;
                return _ctx.Local(p.X, y, p.Y);
            }

            public void Box(double a0, double a1, double l0, double l1, double y0, double y1, Color32 look)
            {
                if (a1 - a0 < 0.01 || System.Math.Abs(l1 - l0) < 0.01 || y1 - y0 < 0.01)
                {
                    return;
                }
                CityMeshBuilder.AddSlopedSlab(_structures, V(a0, l0, y1), V(a1, l0, y1), V(a1, l1, y1), V(a0, l1, y1), (float)(y1 - y0), look, look);
            }

            /// <summary>
            /// One storey's wall along a line of the frame (along the line when <paramref name="lengthways"/>, else across it at a fixed
            /// place along): a band of wall, a band of windows set in, the wall over them; a pier between windows unless far off.
            /// </summary>
            public void StoreyWall(bool lengthways, double fixedAt, double inward, double from, double to, double y)
            {
                double wall = StationShape.BlockWall;
                BlockDraw self = this;
                void Piece(double f, double t, double set, double y0, double y1, Color32 look)
                {
                    double near = fixedAt - inward * set, farSide = fixedAt - inward * wall;
                    if (lengthways) self.Box(f, t, System.Math.Min(near, farSide), System.Math.Max(near, farSide), y0, y1, look);
                    else self.Box(System.Math.Min(near, farSide), System.Math.Max(near, farSide), f, t, y0, y1, look);
                }
                Piece(from, to, 0.0, y, y + BlockSpandrel, _paint.Band);
                Piece(from, to, 0.14, y + BlockSpandrel, y + BlockSpandrel + BlockWindows, _paint.Glass);
                Piece(from, to, 0.0, y + BlockSpandrel + BlockWindows, y + StationShape.BlockStorey, _paint.Wall);
                if (_far)
                {
                    return;
                }
                int bays = Mathf.Max(1, Mathf.RoundToInt((float)((to - from) / BlockBay)));
                for (int k = 0; k <= bays; k++)
                {
                    double at = from + (to - from) * k / bays;
                    double f = System.Math.Max(from, at - BlockPier * 0.5), t = System.Math.Min(to, at + BlockPier * 0.5);
                    Piece(f, t, 0.0, y + BlockSpandrel, y + BlockSpandrel + BlockWindows, _paint.Wall);
                }
            }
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
