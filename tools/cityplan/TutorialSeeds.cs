using System;
using CityX.World;
using CityX.World.Plan;

/// <summary>
/// tutoriallot [seed]: where Old Guy's house lands (TutorialLot) beside the spawn: its frame, how far its front is from the spawn, the ground under
/// it, the step up from the pavement, and the generated buildings left nearest it.
/// tutorialseeds [first] [count]: seeds ranked by the sun and the flat ground where the player lands (the house's driveway), with a small step onto it.
/// </summary>
public static class TutorialSeeds
{
    public static void Rank(int first, int count)
    {
        var cfg = PlanConfig.For(CityScale.Active);
        var rng = new Random(first);
        var flattest = new System.Collections.Generic.List<(double spread, int seed)>();
        for (int k = 0; k < count; k++)
        {
            int seed = rng.Next(10000000, 99999999);
            flattest.Add((SunnySpawn.Spread(new PlanFields(seed, cfg), 0.0, 0.0, 300.0, 25.0), seed));
        }
        flattest.Sort((a, b) => a.spread.CompareTo(b.spread));
        var ranked = new System.Collections.Generic.List<(double score, string line)>();
        for (int k = 0; k < 40 && k < flattest.Count; k++)
        {
            int seed = flattest[k].seed;
            PlanWorld world = PlanWorld.Create(seed, cfg);
            world.TryFindSpawn(out double sx, out double sz);
            TutorialLot lot = world.TutorialHouse;
            if (!lot.Found)
            {
                Console.WriteLine($"  seed {seed}: no land for the house");
                continue;
            }
            // The player lands on the driveway (TutorialLot.LandingX/Z): the sun and the ground round that spot are what is seen first.
            lot.ToWorld(TutorialLot.LandingX, TutorialLot.LandingZ, out double lx, out double lz);
            double houseGap = GapToHouse(lot, sx, sz), buildingGap = NearestBuildingGap(world, lx, lz);
            Vec2 front = lot.FrontMiddle;
            double step = lot.FloorHeight - world.GroundHeight(front.X, front.Y) - PlanBuildings.PavingRise;
            double spread = SunnySpawn.Spread(world.Fields, lx, lz, 100.0, 10.0), lit = SunnySpawn.LitShare(world, lx, lz);
            string line = $"seed {seed}: house walls {houseGap:F1} m from the spawn junction, nearest other building {buildingGap:F1} m from the landing, step {step:F2} m, {lit:P0} in sun at the landing, spread {spread:F1} m";
            double hillShare = HillShare(seed);
            line += $", {hillShare:P1} of the city on a hill";
            Console.WriteLine("  " + line);
            // The tests run on the classic city of the same seed: the house must stand by the spawn there too, or there is no house to test and
            // no safe ground round the spawn (seed 21765083, chosen without this, had none: 159 PlayMode tests fell with one enemy at the spawn).
            PlanWorld classic = PlanWorld.Create(seed, PlanConfig.For(CityScale.Classic));
            classic.TryFindSpawn(out double cx, out double cz);
            double classicGap = classic.TutorialHouse.Found ? GapToHouse(classic.TutorialHouse, cx, cz) : double.PositiveInfinity;
            // ... and no higher over its pavement than a body steps up (seed 88224972: 0.39 m there, and the tests' player could not leave it).
            double classicStep = double.PositiveInfinity;
            if (classic.TutorialHouse.Found)
            {
                Vec2 classicFront = classic.TutorialHouse.FrontMiddle;
                classicStep = classic.TutorialHouse.FloorHeight - classic.GroundHeight(classicFront.X, classicFront.Y) - PlanBuildings.PavingRise;
            }
            line += classic.TutorialHouse.Found ? $", in the classic city its walls {classicGap:F1} m from the spawn and a step of {classicStep:F2} m" : ", NO HOUSE in the classic city";
            Console.WriteLine("  " + line.Substring(line.LastIndexOf(", in the classic") < 0 ? line.LastIndexOf(',') + 2 : line.LastIndexOf(", in the classic") + 2));
            if (step <= 0.3 && hillShare > 0.125 && classicGap < 60.0 && classicStep <= 0.3) ranked.Add((lit - spread * 0.05 - houseGap * 0.003, line));
        }
        ranked.Sort((a, b) => b.score.CompareTo(a.score));
        Console.WriteLine("best:");
        foreach (var r in ranked) Console.WriteLine("  " + r.line);
    }

    /// <summary>
    /// shortseeds [first] [count] [checked]: like tutorialseeds, but ranked by how tall the buildings round the landing are (owner, 2026-11-11: "reroll the
    /// seed put me around shorter buildings they are too large ... keep old guys house nearby"): the median and the tallest within
    /// <see cref="AroundMetres"/> of the landing, the house still beside the spawn.
    /// </summary>
    public static void RankShort(int first, int count, int checkedCount)
    {
        var cfg = PlanConfig.For(CityScale.Active);
        var rng = new Random(first);
        var flattest = new System.Collections.Generic.List<(double spread, int seed)>();
        for (int k = 0; k < count; k++)
        {
            int seed = rng.Next(10000000, 99999999);
            flattest.Add((SunnySpawn.Spread(new PlanFields(seed, cfg), 0.0, 0.0, 300.0, 25.0), seed));
        }
        flattest.Sort((a, b) => a.spread.CompareTo(b.spread));
        var ranked = new System.Collections.Generic.List<(double median, string line)>();
        for (int k = 0; k < checkedCount && k < flattest.Count; k++)
        {
            int seed = flattest[k].seed;
            string line = ShortLine(seed, cfg, out double median, out bool usable);
            Console.WriteLine("  " + line);
            if (usable) ranked.Add((median, line));
        }
        ranked.Sort((a, b) => a.median.CompareTo(b.median));
        Console.WriteLine("shortest round the landing:");
        for (int k = 0; k < ranked.Count && k < 15; k++) Console.WriteLine("  " + ranked[k].line);
    }

    public static void ReportShort(int seed)
    {
        Console.WriteLine(ShortLine(seed, PlanConfig.For(CityScale.Active), out _, out _));
    }

    /// <summary>How far round the landing the buildings are measured, metres.</summary>
    private const double AroundMetres = 150.0;

    public static string ShortLine(int seed, PlanConfig cfg, out double median, out bool usable)
    {
        median = double.MaxValue;
        usable = false;
        PlanWorld world = PlanWorld.Create(seed, cfg);
        world.TryFindSpawn(out double sx, out double sz);
        TutorialLot lot = world.TutorialHouse;
        if (!lot.Found) return $"seed {seed}: no land for the house";
        lot.ToWorld(TutorialLot.LandingX, TutorialLot.LandingZ, out double lx, out double lz);
        var heights = new System.Collections.Generic.List<double>();
        foreach (BuildingSite b in world.Buildings)
        {
            if (b.IsOpenGround) continue;
            double dx = b.CentreX - lx, dz = b.CentreZ - lz;
            if (dx * dx + dz * dz <= AroundMetres * AroundMetres) heights.Add(b.Params.Height);
        }
        if (heights.Count == 0) return $"seed {seed}: no buildings round the landing";
        heights.Sort();
        median = heights[heights.Count / 2];
        double tallest = heights[heights.Count - 1], quarter = heights[heights.Count * 3 / 4];
        Vec2 front = lot.FrontMiddle;
        double step = lot.FloorHeight - world.GroundHeight(front.X, front.Y) - PlanBuildings.PavingRise;
        double hillShare = HillShare(seed);
        usable = step <= 0.3 && hillShare > 0.125;
        return $"seed {seed}: {heights.Count} buildings within {AroundMetres:F0} m of the landing, median {median:F0} m tall, three in four under {quarter:F0} m, tallest {tallest:F0} m; house walls {GapToHouse(lot, sx, sz):F1} m from the spawn, step {step:F2} m, {hillShare:P1} on a hill{(usable ? "" : " (NOT USABLE)")}";
    }

    /// <summary>The share of the land within 2.5 km of the origin on a hill, as HillTests measures it (the game's city wants hills; a flat spawn can come with a flat city).</summary>
    private static double HillShare(int seed)
    {
        var fields = new PlanFields(seed, PlanConfig.For(CityScale.Varied));
        int land = 0, hilly = 0;
        const double step = 20.0;
        for (double x = -2500.0; x <= 2500.0; x += step)
        {
            for (double z = -2500.0; z <= 2500.0; z += step)
            {
                if (fields.IsWater(x, z)) continue;
                land++;
                if (fields.Hillock(x, z) > 2.0) hilly++;
            }
        }
        return (double)hilly / land;
    }

    private static double GapToHouse(in TutorialLot lot, double x, double z)
    {
        lot.ToLocal(x, z, out double lx, out double lz);
        double dx = Math.Max(0.0, Math.Max(TutorialLot.HouseX0 - lx, lx - TutorialLot.HouseX1));
        double dz = Math.Max(0.0, Math.Max(TutorialLot.HouseZ0 - lz, lz - TutorialLot.HouseZ1));
        return Math.Sqrt(dx * dx + dz * dz);
    }

    private static double NearestBuildingGap(PlanWorld world, double x, double z)
    {
        double best = double.MaxValue;
        foreach (BuildingSite b in world.Buildings)
        {
            if (b.IsOpenGround || Math.Abs(b.CentreX - x) > 200.0 || Math.Abs(b.CentreZ - z) > 200.0) continue;
            b.WorldToLocal(x, z, out double lx, out double lz);
            double dx = Math.Max(0.0, Math.Abs(lx) - b.Params.Width * 0.5), dz = Math.Max(0.0, Math.Abs(lz) - b.Params.Depth * 0.5);
            best = Math.Min(best, Math.Sqrt(dx * dx + dz * dz));
        }
        return best;
    }

    /// <summary>Where the sky hub floats (SkyHubPlan): its middle and how far it is from the spawn.</summary>
    private static void ReportHub(PlanWorld world, double sx, double sz)
    {
        SkyHubPlan hub = world.SkyHub;
        if (!hub.Found)
        {
            Console.WriteLine("  no sky hub: the world has no spawn");
            return;
        }
        Console.WriteLine($"  sky hub middle ({hub.CentreX:F1}, {hub.CentreZ:F1}), {(new Vec2(hub.CentreX, hub.CentreZ) - new Vec2(sx, sz)).Length:F0} m from the spawn, its top at {hub.IslandTop:F0} m");
    }

    public static void Report(int seed)
    {
        PlanWorld world = PlanWorld.Create(seed, PlanConfig.For(CityScale.Active));
        world.TryFindSpawn(out double sx, out double sz);
        TutorialLot lot = world.TutorialHouse;
        Console.WriteLine($"seed {seed}: spawn ({sx:F1}, {sz:F1}), {world.Buildings.Length} buildings");
        ReportHub(world, sx, sz);
        if (!lot.Found)
        {
            Console.WriteLine("  no land near the spawn holds the house");
            return;
        }
        Vec2 front = lot.FrontMiddle;
        double front0 = world.GroundHeight(front.X, front.Y);
        Console.WriteLine($"  origin ({lot.OriginX:F1}, {lot.OriginZ:F1}) axis ({lot.AxisX:F3}, {lot.AxisZ:F3}) block {lot.Block}");
        Console.WriteLine($"  front middle ({front.X:F1}, {front.Y:F1}), {(front - new Vec2(sx, sz)).Length:F1} m from the spawn");
        Console.WriteLine($"  floor {lot.FloorHeight:F2}, lowest ground {lot.LowestGround:F2}; pavement at the front {front0 + PlanBuildings.PavingRise:F2}: a step of {lot.FloorHeight - front0 - PlanBuildings.PavingRise:F2} m");
        double nearest = double.MaxValue;
        foreach (BuildingSite b in world.Buildings)
        {
            if (lot.Overlaps(b)) Console.WriteLine($"  OVERLAP #{b.Id}");
            double d = (new Vec2(b.CentreX, b.CentreZ) - new Vec2(sx, sz)).Length;
            nearest = Math.Min(nearest, d);
        }
        lot.ToWorld((TutorialLot.HouseX0 + TutorialLot.HouseX1) * 0.5, (TutorialLot.HouseZ0 + TutorialLot.HouseZ1) * 0.5, out double hx, out double hz);
        Console.WriteLine($"  the house's middle {(new Vec2(hx, hz) - new Vec2(sx, sz)).Length:F1} m from the spawn; the nearest generated building's middle {nearest:F1} m");
        // (The monorail keeps a strip of ground clear of buildings: is the house on it?)
        var corners = new System.Collections.Generic.List<Vec2>();
        foreach ((double cx, double cz) in new[] { (TutorialLot.LotX0, TutorialLot.LotZ0), (TutorialLot.LotX1, TutorialLot.LotZ0), (TutorialLot.LotX1, TutorialLot.LotZ1), (TutorialLot.LotX0, TutorialLot.LotZ1) })
        {
            lot.ToWorld(cx, cz, out double wx, out double wz);
            corners.Add(new Vec2(wx, wz));
        }
        MonorailNetwork monorail = MonorailPlan.For(world);
        double nearestLine = double.MaxValue;
        foreach (MonorailLine line in monorail.Lines)
        {
            for (int i = 1; i < line.P.Length; i++)
            {
                foreach (Vec2 corner in corners) nearestLine = Math.Min(nearestLine, PlanMath.DistanceToSegment(corner, line.P[i - 1], line.P[i], out _));
            }
        }
        Console.WriteLine($"  the monorail: its middle {nearestLine:F1} m from the lot's nearest corner; its strip {(monorail.CrossesOnItsStrip(corners) ? "CROSSES THE LOT" : "is clear of the lot")}");
        // (What a new player sees first: the sun and the lie of the ground where they land, on the house's driveway.)
        lot.ToWorld(TutorialLot.LandingX, TutorialLot.LandingZ, out double landX, out double landZ);
        Console.WriteLine($"  the landing: {SunnySpawn.LitShare(world, landX, landZ):P0} in the sun, the ground within 100 m of it {SunnySpawn.Spread(world.Fields, landX, landZ, 100.0, 10.0):F1} m from lowest to highest");
    }
}
