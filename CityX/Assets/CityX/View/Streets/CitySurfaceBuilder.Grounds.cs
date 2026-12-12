using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// The ground inside a block drawn by its use (World/Ground/BlockGrounds; owner, 2026-11-30: "there is still a lot of empty space in between
    /// buildings this where alleyways or pedestrians zones or parking lots should be, start incorporating fences as well"): each alley, court,
    /// yard and passage is cut out of the block's one sheet of paving and laid in a look of its own at the paving's height, with its fences,
    /// its painted bays and the things standing on it. A distant chunk lays the ground alone.
    /// </summary>
    public static partial class CitySurfaceBuilder
    {
        /// <summary>The patches of a block that reach into this chunk, their outlines added to <paramref name="cuts"/> (the block's paving is not laid under them).</summary>
        private static List<GroundPatch> GroundsHere(Context ctx, int blockIndex, List<Vec2[]> cuts)
        {
            List<GroundPatch> here = null;
            foreach (GroundPatch patch in BlockGrounds.For(ctx.Plan, blockIndex))
            {
                Bounds(patch.Poly, out double x0, out double z0, out double x1, out double z1);
                if (!ctx.Rect.Overlaps(x0, z0, x1, z1)) continue;
                (here ?? (here = new List<GroundPatch>())).Add(patch);
                cuts.Add(patch.Poly);
            }
            return here;
        }

        private static Color32 GroundLookOf(GroundPatch patch)
        {
            float h = CityProps.Unit(patch.Seed, 1, 307);
            switch (patch.Use)
            {
                case GroundUse.Court:
                    return SurfaceLook.Pack(new Color(0.80f + 0.06f * h, 0.76f + 0.05f * h, 0.70f), SurfaceLook.Setts, 0.4f);
                case GroundUse.Parking:
                    return SurfaceLook.Pack(new Color(0.68f + 0.06f * h, 0.68f + 0.06f * h, 0.69f + 0.06f * h), SurfaceLook.Asphalt, 0.4f);
                case GroundUse.Yard:
                    return SurfaceLook.Pack(new Color(0.62f + 0.08f * h, 0.61f + 0.07f * h, 0.58f + 0.06f * h), SurfaceLook.Paving, 0.75f);
                case GroundUse.Garden:
                    return SurfaceLook.Pack(new Color(0.56f + 0.08f * h, 0.52f + 0.06f * h, 0.38f), SurfaceLook.Earth, 0.6f);
                case GroundUse.Underpass:
                    // Under and beside an expressway: oil-dark concrete where cars stand, worn earth where a camp or a yard is.
                    return BlockGrounds.UnderpassKindOf(patch) == BlockGrounds.UnderpassKind.Parking
                        ? SurfaceLook.Pack(new Color(0.60f + 0.06f * h, 0.60f + 0.06f * h, 0.61f + 0.06f * h), SurfaceLook.Asphalt, 0.7f)
                        : SurfaceLook.Pack(new Color(0.58f + 0.08f * h, 0.56f + 0.07f * h, 0.52f + 0.06f * h), SurfaceLook.Paving, 0.9f);
                case GroundUse.Vacant:
                    return SurfaceLook.Pack(new Color(0.56f + 0.08f * h, 0.50f + 0.06f * h, 0.42f), SurfaceLook.Earth, 0.7f);
                default:
                    // Alleys, passages and lanes: old asphalt, darker than any street.
                    return SurfaceLook.Pack(new Color(0.54f + 0.10f * h, 0.54f + 0.10f * h, 0.55f + 0.10f * h), SurfaceLook.Asphalt, 0.6f);
            }
        }

        private static void BuildGrounds(Context ctx, PlanBlock block, List<GroundPatch> patches, MeshBuffer pavement, MeshBuffer structures, MeshBuffer white,
            MeshBuffer lit, float step, List<Vec2[]> cuts, bool far)
        {
            if (patches == null) return;
            // Laid the way the block's own paving is (Sidewalks.Behind: along its longest side), so setts and slabs run square to the block.
            PavingFrame frame = Sidewalks.Behind(block);
            Func<double, double, double> height = PavingHeight(ctx, step, far);
            Rect2 r = ctx.Rect;
            int n = Mathf.Max(1, Mathf.RoundToInt((float)(r.X1 - r.X0) / step));
            double s = (r.X1 - r.X0) / n;
            foreach (GroundPatch patch in patches)
            {
                // Its ground, cut on the terrain's grid so it follows the land as the paving round it does; round the smaller patches laid over it
                // (GroundPatch.Over), so no ground is laid twice at one height and flickers.
                pavement.Look = GroundLookOf(patch);
                List<Vec2[]> around = cuts;
                if (patch.Over.Count > 0)
                {
                    around = new List<Vec2[]>(cuts);
                    around.AddRange(patch.Over);
                }
                Bounds(patch.Poly, out double mx, out double mz, out double Mx, out double Mz);
                var poly = new List<Vec2>(patch.Poly);
                for (int iz = 0; iz < n; iz++)
                {
                    for (int ix = 0; ix < n; ix++)
                    {
                        var cell = new Rect2(ix == 0 ? r.X0 : r.X0 + ix * s, iz == 0 ? r.Z0 : r.Z0 + iz * s,
                            ix == n - 1 ? r.X1 : r.X0 + (ix + 1) * s, iz == n - 1 ? r.Z1 : r.Z0 + (iz + 1) * s);
                        if (!cell.Overlaps(mx, mz, Mx, Mz)) continue;
                        List<Vec2> piece = Clip(poly, cell);
                        if (piece.Count < 3 || PlanMath.SignedArea(piece) <= SliverArea) continue;
                        foreach (List<Vec2> part in Subtract(piece, around))
                        {
                            if (!far)
                            {
                                Fan(ctx, pavement, part, height, frame);
                                continue;
                            }
                            foreach (List<Vec2> half in AcrossTheDiagonal(part, r.X0 + ix * s, r.Z0 + iz * s))
                            {
                                Fan(ctx, pavement, half, height, frame);
                            }
                        }
                    }
                }
                if (far) continue;

                // Nothing of a yard's is laid on a deck lying low over it (CitySurfaceBuilder.RampFeet.cs): its ground is cut away there, and a bay's
                // line would be laid on the deck's asphalt, a bin or a bollard stand on the ramp's roadway.
                foreach ((Vec2 a, Vec2 b) in patch.Paint)
                {
                    if (white == null) break;
                    Vec2 across = (b - a).Normalized.Perp;
                    const int Pieces = 4;
                    for (int k = 0; k < Pieces; k++)
                    {
                        Vec2 pa = a + (b - a) * ((double)k / Pieces), pb = a + (b - a) * ((double)(k + 1) / Pieces);
                        if (ctx.OnALowDeck(pa, LineClear) || ctx.OnALowDeck(pb, LineClear)) continue;
                        StripeAlong(ctx, white, pa, pb, across, 0.06, height);
                    }
                }
                foreach (FenceRun run in patch.Fences)
                {
                    BuildFence(ctx, run, structures, height);
                }
                foreach (OpenPiece piece in patch.Pieces)
                {
                    if (!ctx.Contains(piece.At) || ctx.OnALowDeck(piece.At, StandClear)) continue;
                    DrawPiece(ctx, piece, height(piece.At.X, piece.At.Y), structures, lit, false);
                }
            }
            pavement.Look = SurfaceLook.Default;
            structures.Look = SurfaceLook.Default;
        }

        /// <summary>A run of fence, each span built by the chunk its middle is in, its posts standing on the ground under them; none on a deck lying low.</summary>
        private static void BuildFence(Context ctx, FenceRun run, MeshBuffer structures, Func<double, double, double> height)
        {
            double length = run.Length;
            if (length < 0.5) return;
            int spans = Math.Max(1, (int)Math.Ceiling(length / CityProps.FenceSpan));
            Vec2 dir = (run.B - run.A) / length;
            for (int k = 0; k < spans; k++)
            {
                double t0 = length * k / spans, t1 = length * (k + 1) / spans;
                Vec2 p = run.A + dir * t0, q = run.A + dir * t1, mid = (p + q) * 0.5;
                if (!ctx.Contains(mid) || ctx.OnALowDeck(p, LineClear) || ctx.OnALowDeck(q, LineClear) || ctx.OnALowDeck(mid, LineClear)) continue;
                CityProps.AddFenceSpan(structures, ctx.Local(p.X, height(p.X, p.Y), p.Y), ctx.Local(q.X, height(q.X, q.Y), q.Y), run.Kind, run.Seed,
                    run.InGate((t0 + t1) * 0.5), k == spans - 1);
            }
        }

        // ---------------------------------------------------------------- the drives into the car parks

        /// <summary>A car park's drive across the pavement is laid in pieces this long, out from the car park's edge, metres.</summary>
        private const double CarParkDriveStep = 1.0;

        /// <summary>
        /// The ways into the blocks' car parks onto a street that reach into this chunk (BlockGrounds.CarParks.cs): each drive's ground, out
        /// past the kerb, added to the paving's cuts, so the pavement and its kerb are cut away under it.
        /// </summary>
        private static List<CarParkEntrance> CarParkDrivesHere(Context ctx, List<int> blocks, ref List<Vec2[]> pavingCuts)
        {
            List<CarParkEntrance> here = null;
            foreach (int blockIndex in blocks)
            {
                PlanBlock block = ctx.Plan.Data.Blocks[blockIndex];
                if (!block.Paved || block.Plaza || block.Mall) continue;
                foreach (GroundPatch patch in BlockGrounds.For(ctx.Plan, blockIndex))
                {
                    foreach (CarParkEntrance way in patch.Entrances)
                    {
                        Vec2[] drive = way.Drive(BlockGrounds.DrivePastKerb);
                        if (drive == null) continue;
                        Bounds(drive, out double x0, out double z0, out double x1, out double z1);
                        if (!ctx.Rect.Overlaps(x0, z0, x1, z1)) continue;
                        if (here == null)
                        {
                            here = new List<CarParkEntrance>();
                            pavingCuts = new List<Vec2[]>(pavingCuts);
                        }
                        here.Add(way);
                        pavingCuts.Add(drive);
                    }
                }
            }
            return here;
        }

        /// <summary>
        /// Each drive: asphalt from the car park's edge, level with the paving there, sloping down across the pavement to the road at the kerb
        /// (the kerb cut away) and on a little under the road's edge; and a face down each side, from the pavement to the drive. None of it on a
        /// deck lying low: a drive can run out across a ramp's foot (BlockGrounds does not ask), and lay a slab of asphalt over its roadway.
        /// </summary>
        private static void BuildCarParkDrives(Context ctx, List<CarParkEntrance> drives, MeshBuffer pavement)
        {
            if (drives == null) return;
            foreach (CarParkEntrance way in drives)
            {
                Vec2 across = way.B - way.A;
                int road = DriveRoad(ctx.Plan, way);
                double Height(double x, double z) => DriveHeight(ctx.Plan, way, road, x, z);
                double Under(double x, double z) => DriveHeight(ctx.Plan, way, road, x, z) - DriveStripUnderRoad;
                pavement.Look = AsphaltLook(RoadClass.Street, (int)(way.A.X * 7.0 + way.A.Y * 13.0));
                // In pieces out to the kerb, where the slope ends, and one on under the road's edge; across, short enough to follow the road's
                // edge as drawn from one of its pieces to the next.
                var marks = new List<double>();
                int pieces = Math.Max(1, (int)Math.Ceiling(way.KerbOut / CarParkDriveStep));
                for (int i = 0; i <= pieces; i++) marks.Add(way.KerbOut * i / pieces);
                marks.Add(way.KerbOut + BlockGrounds.DrivePastKerb);
                int wide = Math.Max(2, (int)Math.Ceiling(across.Length / CarParkDriveStep));
                for (int i = 0; i + 1 < marks.Count; i++)
                {
                    for (int k = 0; k < wide; k++)
                    {
                        double a0 = (double)k / wide, a1 = (double)(k + 1) / wide;
                        var piece = new List<Vec2>
                        {
                            way.A + across * a0 + way.Out * marks[i], way.A + across * a1 + way.Out * marks[i],
                            way.A + across * a1 + way.Out * marks[i + 1], way.A + across * a0 + way.Out * marks[i + 1],
                        };
                        if (PlanMath.SignedArea(piece) < 0.0) piece.Reverse();
                        List<Vec2> clipped = Clip(piece, ctx.Rect);
                        if (clipped.Count < 3) continue;
                        if (ctx.UnderTheDecks.Count == 0)
                        {
                            Fan(ctx, pavement, clipped, i + 2 == marks.Count ? Under : Height);
                            continue;
                        }
                        foreach (List<Vec2> part in Subtract(clipped, ctx.UnderTheDecks))
                        {
                            Fan(ctx, pavement, part, i + 2 == marks.Count ? Under : Height);
                        }
                    }
                }

                // Down each side, from the pavement's top to the drive, facing into the drive.
                pavement.Look = DrivewaySide;
                Vec2 dir = across.Normalized;
                foreach ((Vec2 edge, double facing) in new[] { (way.A, 1.0), (way.B, -1.0) })
                {
                    var normal = new Vector3((float)(dir.X * facing), 0.0f, (float)(dir.Y * facing));
                    int steps = Math.Max(1, (int)Math.Ceiling(way.KerbOut / CarParkDriveStep));
                    for (int i = 0; i < steps; i++)
                    {
                        Vec2 from = edge + way.Out * (way.KerbOut * i / steps), to = edge + way.Out * (way.KerbOut * (i + 1) / steps);
                        if (!ctx.Contains((from + to) * 0.5)) continue;
                        foreach ((Vec2 p, Vec2 q) in OutsideCuts(from, to, ctx.UnderTheDecks))
                        {
                            double topP = ctx.Plan.GroundHeight(p.X, p.Y) + RoadLift + KerbHeight, topQ = ctx.Plan.GroundHeight(q.X, q.Y) + RoadLift + KerbHeight;
                            double lowP = Height(p.X, p.Y), lowQ = Height(q.X, q.Y);
                            if (topP - lowP < 0.005 && topQ - lowQ < 0.005) continue;
                            Vector3 a = ctx.Local(p.X, lowP, p.Y), b = ctx.Local(q.X, lowQ, q.Y), c = ctx.Local(q.X, topQ, q.Y), d = ctx.Local(p.X, topP, p.Y);
                            float length = (float)(q - p).Length;
                            pavement.AddQuad(a, b, c, d, normal, new Vector2(0, 0), new Vector2(length, 0), new Vector2(length, (float)(topQ - lowQ)), new Vector2(0, (float)(topP - lowP)));
                        }
                    }
                }
            }
        }

        /// <summary>The strip of a drive that runs on under the road's edge lies this far under the road as drawn, metres.</summary>
        private const double DriveStripUnderRoad = 0.06;

        /// <summary>
        /// A drive's surface: level with the paving at the car park's edge, down to the road at the kerb. There and past it, it is the road AS
        /// DRAWN (<see cref="DrawnRoadAt"/>), not the ground: a road's piece runs straight between its corners, a centimetre or two off the
        /// ground between them where the street bends up or down, and the strip laid on under the road's edge, a centimetre and a half under
        /// the ground there, lay in the road's own surface and flickered (GroundFlickerTests, at every drive by a crest on seed 33294469). The
        /// strip is laid <see cref="DriveStripUnderRoad"/> under this.
        /// </summary>
        private static double DriveHeight(PlanWorld plan, CarParkEntrance way, int road, double x, double z)
        {
            var p = new Vec2(x, z);
            double t = Vec2.Dot(p - way.A, way.Out), ground = plan.GroundHeight(x, z) + RoadLift;
            if (t >= way.KerbOut - 1e-6) return road < 0 ? ground : DrawnRoadAt(plan, road, p);
            return ground + KerbHeight * (1.0 - Math.Max(0.0, t) / way.KerbOut);
        }

        private static double DriveHeight(PlanWorld plan, CarParkEntrance way, double x, double z) => DriveHeight(plan, way, DriveRoad(plan, way), x, z);

        /// <summary>The road a car park's drive comes out onto: the one whose carriageway holds the point just past its kerb; -1 if none does.</summary>
        private static int DriveRoad(PlanWorld plan, CarParkEntrance way)
        {
            Vec2 p = way.Middle + way.Out * (way.KerbOut + BlockGrounds.DrivePastKerb * 0.5);
            int best = -1;
            double deepest = 0.0;
            foreach (int id in plan.EdgesIn(PlanWorld.ChunkOf(p.X), PlanWorld.ChunkOf(p.Y)))
            {
                EdgeGeometry g = plan.Geometry.Edges[id];
                if (g == null) continue;
                double t = Vec2.Dot(p - g.A, g.Dir), inside = g.HalfWidth - Math.Abs(Vec2.Dot(p - g.A, g.Dir.Perp));
                if (t < 0.0 || t > g.Length || inside <= 0.0) continue;
                // Between its plates before on one of them: the plate is drawn by whichever road's end the point is found from.
                if (t >= g.TrimA && t <= g.Length - g.TrimB) inside += g.HalfWidth;
                if (inside <= deepest) continue;
                deepest = inside;
                best = id;
            }
            return best;
        }
    }
}
