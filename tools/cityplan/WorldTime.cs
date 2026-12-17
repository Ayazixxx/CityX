using System;
using System.Diagnostics;
using CityX.World;
using CityX.World.Plan;

/// <summary>
/// How long the game's own city (CityScale.Default) takes to plan, stage by stage as the plan itself says them (PlanClock), and the city it comes
/// to (PlanFingerprint: the same before and after any speed-up): dotnet run -c Release -- worldtime [seed] [passes]. The title screen waits for all
/// of it. CoreCLR here is several times faster than the game's Mono, and not by the same share everywhere: tools/plan_time_mono.ps1 runs this there.
/// </summary>
public static class WorldTime
{
    public static void Run(int seed, int passes = 3)
    {
        CityScale.Active = CityScale.Default;
        for (int pass = 0; pass < passes; pass++)
        {
            int collections = GC.CollectionCount(0);
            var whole = Stopwatch.StartNew();
            PlanWorld world = PlanWorld.Create(seed, PlanConfig.For(CityScale.Active));
            long ms = whole.ElapsedMilliseconds;
            Console.WriteLine($"pass {pass}: {ms} ms ({GC.CollectionCount(0) - collections} collections, {GC.GetTotalMemory(false) >> 20} MB): {PlanClock.Report()}");
            if (pass == 0)
            {
                Console.WriteLine($"  seed {seed}: {world.Buildings.Length} buildings, fingerprint {PlanFingerprint.Of(world)}");
            }
        }
    }
}
