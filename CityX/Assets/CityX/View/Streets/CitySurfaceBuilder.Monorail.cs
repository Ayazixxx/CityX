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
                BuildMonorailColumn(ctx, pier.P, pier.Along, pier.Ground, pier.Underside, (float)pier.Out + MonorailCapAcross, structures);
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
        }

        /// <summary>A column on the street's centreline with a cap under what it carries, <paramref name="capAcross"/> either side of the line.</summary>
        private static void BuildMonorailColumn(Context ctx, Vec2 p, Vec2 along, double ground, double underside, float capAcross, MeshBuffer structures)
        {
            structures.SetFrame(ctx.Local(p.X, 0.0, p.Y), along.X, along.Y);
            float top = ctx.LocalY(underside), capBottom = top - MonorailCapDepth, foot = ctx.LocalY(ground) - 0.6f;
            structures.Look = MonorailConcrete;
            structures.AddBox(new Vector3(-MonorailColumn, foot, -MonorailColumn), new Vector3(MonorailColumn, capBottom, MonorailColumn));
            structures.AddBox(new Vector3(-MonorailCapAlong, capBottom, -capAcross), new Vector3(MonorailCapAlong, top + 0.02f, capAcross), includeBottom: true);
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

            // The columns: under the beam, their caps out under both platforms, a strut up to each platform's edges.
            foreach (double along in shape.Columns)
            {
                Vec2 at = shape.At(along, 0.0);
                if (!ctx.Contains(at))
                {
                    continue;
                }
                BuildMonorailColumn(ctx, at, shape.Station.Along, ctx.Plan.GroundHeight(at.X, at.Y), beamUnder, (float)shape.Outer, structures);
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
