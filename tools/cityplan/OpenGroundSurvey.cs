using System;
using System.Collections.Generic;
using CityX.World.Plan;

/// <summary>
/// openground [seed] [half]: what the land inside the blocks' lot lines is, by area: under a building, an alley, a court by its use, a lot's
/// ground round its building, or in no lot at all. The measure of "empty space in between buildings" (docs/OPEN_SPACE.md, section 11).
/// </summary>
public static class OpenGroundSurvey
{
    public static void Run(int seed, double half)
    {
        PlanWorld w = PlanWorld.For(seed);
        CityPlanData plan = w.Data;
        var lotsOf = new Dictionary<int, List<PlanLot>>();
        foreach (PlanLot lot in plan.Lots)
        {
            if (!lotsOf.TryGetValue(lot.BlockIndex, out List<PlanLot> list)) lotsOf[lot.BlockIndex] = list = new List<PlanLot>();
            list.Add(lot);
        }
        const double Step = 2.5;
        var area = new Dictionary<string, double>();
        void Add(string what) { area.TryGetValue(what, out double a); area[what] = a + Step * Step; }
        for (int b = 0; b < plan.Blocks.Count; b++)
        {
            PlanBlock block = plan.Blocks[b];
            if (block.Outer == null) continue;
            double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
            foreach (Vec2 p in block.Outer) { x0 = Math.Min(x0, p.X); z0 = Math.Min(z0, p.Y); x1 = Math.Max(x1, p.X); z1 = Math.Max(z1, p.Y); }
            if (x1 < -half || x0 > half || z1 < -half || z0 > half) continue;
            lotsOf.TryGetValue(b, out List<PlanLot> lots);
            for (double x = Math.Floor(x0 / Step) * Step + Step * 0.5; x < x1; x += Step)
            {
                for (double z = Math.Floor(z0 / Step) * Step + Step * 0.5; z < z1; z += Step)
                {
                    var p = new Vec2(x, z);
                    if (Math.Abs(x) > half || Math.Abs(z) > half || !PlanMath.PointInPolygon(p, block.Outer)) continue;
                    Add("all");
                    if (block.Plaza) { Add("plaza block"); continue; }
                    if (block.Mall) { Add("mall block"); continue; }
                    int site = w.BuildingAt(x, z);
                    if (site >= 0) { Add(w.Buildings[site].IsOpenGround ? "car park" : "building"); continue; }
                    if (InAlley(block, p)) { Add("alley"); continue; }
                    string court = CourtAt(block, p);
                    if (court != null) { Add("court: " + court); continue; }
                    string patch = PatchAt(w, b, p);
                    if (patch != null) { Add((patch.StartsWith("by an") ? "" : "lot ground: ") + patch); continue; }
                    bool inLot = false;
                    if (lots != null) foreach (PlanLot lot in lots) if (PlanMath.PointInPolygon(p, lot.Lot)) { inLot = true; break; }
                    Add(inLot ? "a lot's ground round its building" : block.Encloses ? "a block round another" : "in no lot");
                }
            }
        }
        double all = area["all"];
        Console.WriteLine($"within {half:0} m of the middle, {all / 1e6:F2} km2 inside the blocks' lot lines:");
        var keys = new List<string>(area.Keys);
        keys.Sort((a, b) => area[b].CompareTo(area[a]));
        foreach (string k in keys) if (k != "all") Console.WriteLine($"  {area[k] / all:P1}  {k}");
        int fences = 0, pieces = 0, patches = 0; double fenceMetres = 0.0;
        for (int b = 0; b < plan.Blocks.Count; b++)
        {
            foreach (CityX.World.GroundPatch patch in CityX.World.BlockGrounds.For(w, b))
            {
                patches++;
                pieces += patch.Pieces.Count;
                foreach (CityX.World.FenceRun run in patch.Fences) { fences++; fenceMetres += run.Length; }
            }
        }
        Console.WriteLine($"whole city: {patches} patches, {fences} fence runs ({fenceMetres / 1000.0:F0} km), {pieces} things standing on them");
    }

    private static string PatchAt(PlanWorld w, int block, Vec2 p)
    {
        foreach (CityX.World.GroundPatch patch in CityX.World.BlockGrounds.For(w, block))
        {
            if (patch.Lot >= 0 && CityX.World.BlockGrounds.Inside(patch.Poly, p, 0.0)) return patch.Use.ToString();
            if (patch.Use == CityX.World.GroundUse.Underpass && CityX.World.BlockGrounds.Inside(patch.Poly, p, 0.0)) return "by an expressway, " + CityX.World.BlockGrounds.UnderpassKindOf(patch);
        }
        return null;
    }

    private static bool InAlley(PlanBlock block, Vec2 p)
    {
        if (block.Alleys == null) return false;
        foreach (BlockAlley alley in block.Alleys) if (PlanMath.PointInPolygon(p, alley.Poly())) return true;
        return false;
    }

    private static string CourtAt(PlanBlock block, Vec2 p)
    {
        if (block.Courts == null) return null;
        foreach (BlockCourt court in block.Courts) if (PlanMath.PointInPolygon(p, court.Poly)) return court.Role.ToString();
        return null;
    }
}
