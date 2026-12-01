using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// The ground inside a block drawn by its use (World/BlockGrounds; owner, 2026-11-30: "there is still a lot of empty space in between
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
            Func<double, double, double> height = (x, z) => ctx.Plan.GroundHeight(x, z) + RoadLift + KerbHeight;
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
                            Fan(ctx, pavement, part, height, frame);
                        }
                    }
                }
                if (far) continue;

                foreach ((Vec2 a, Vec2 b) in patch.Paint)
                {
                    if (white == null) break;
                    Vec2 across = (b - a).Normalized.Perp;
                    const int Pieces = 4;
                    for (int k = 0; k < Pieces; k++)
                    {
                        StripeAlong(ctx, white, a + (b - a) * ((double)k / Pieces), a + (b - a) * ((double)(k + 1) / Pieces), across, 0.06, height);
                    }
                }
                foreach (FenceRun run in patch.Fences)
                {
                    BuildFence(ctx, run, structures, height);
                }
                foreach (OpenPiece piece in patch.Pieces)
                {
                    if (!ctx.Contains(piece.At)) continue;
                    DrawPiece(ctx, piece, height(piece.At.X, piece.At.Y), structures, lit, false);
                }
            }
            pavement.Look = SurfaceLook.Default;
            structures.Look = SurfaceLook.Default;
        }

        /// <summary>A run of fence, each span built by the chunk its middle is in, its posts standing on the ground under them.</summary>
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
                if (!ctx.Contains(mid)) continue;
                CityProps.AddFenceSpan(structures, ctx.Local(p.X, height(p.X, p.Y), p.Y), ctx.Local(q.X, height(q.X, q.Y), q.Y), run.Kind, run.Seed,
                    run.InGate((t0 + t1) * 0.5), k == spans - 1);
            }
        }
    }
}
