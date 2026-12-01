using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The game's own city is one continuous megacity (owner, 2026-11-30: "i want to it to look like a giant continuous megacity", "no rivers
    /// yet", "the mostly residential areas arent going to look like a suburban neighborhood it will still be larger buildings"): no water on the
    /// surface, no open country or low outskirts between its centres, buildings up to the expressways, and living districts the size of the
    /// business ones. The classic city the other tests run on keeps its rivers and its open country.
    /// </summary>
    public sealed class MegacityPlanTests
    {
        private const int Seed = CitySeed.Default;

        private static PlanWorld GamesCity()
        {
            CityScale before = CityScale.Active;
            try
            {
                CityScale.Active = CityScale.Default;
                return PlanWorld.For(Seed);
            }
            finally
            {
                CityScale.Active = before;
            }
        }

        [Test]
        public void TheGamesCityHasNoSurfaceWaterAndNoEmptyCountry()
        {
            PlanConfig cfg = PlanConfig.For(CityScale.Default);
            var fields = new PlanFields(Seed, cfg);
            for (double x = -cfg.Half; x <= cfg.Half; x += 50.0)
            {
                for (double z = -cfg.Half; z <= cfg.Half; z += 50.0)
                {
                    Assert.IsFalse(fields.IsWater(x, z), $"water at ({x:F0},{z:F0})");
                    Assert.GreaterOrEqual(fields.Population(x, z), PlanConfig.MegacityPopulationFloor, $"open country at ({x:F0},{z:F0})");
                }
            }
        }

        /// <summary>The tests' city is the control: its rivers, bridges and the sewers' mouths under them are still there to be tested.</summary>
        [Test]
        public void TheClassicCityKeepsItsWaterAndItsOpenCountry()
        {
            PlanConfig cfg = PlanConfig.For(CityScale.Classic);
            var fields = new PlanFields(Seed, cfg);
            int wet = 0, open = 0;
            for (double x = -cfg.Half; x <= cfg.Half; x += 25.0)
            {
                for (double z = -cfg.Half; z <= cfg.Half; z += 25.0)
                {
                    if (fields.IsWater(x, z)) wet++;
                    else if (fields.Population(x, z) < PlanConfig.MegacityPopulationFloor) open++;
                }
            }
            Assert.Greater(wet, 0, "the classic city has lost its rivers");
            Assert.Greater(open, 0, "the classic city has lost its open country");
        }

        [Test]
        public void EveryDistrictIsThereAndTheLivingOnesAreAsBigAsTheRest()
        {
            PlanWorld world = GamesCity();
            var count = new Dictionary<ZoneKind, int>();
            var height = new Dictionary<ZoneKind, double>();
            int all = 0;
            foreach (BuildingSite site in world.Buildings)
            {
                if (!site.Exists || site.IsOpenGround || site.Params.IsSpecial || site.OnRoof || site.Wing) continue;
                count.TryGetValue(site.Zone, out int n);
                height.TryGetValue(site.Zone, out double h);
                count[site.Zone] = n + 1;
                height[site.Zone] = h + site.Params.Height;
                all++;
            }
            Assert.IsFalse(count.ContainsKey(ZoneKind.Outskirts), "low outskirts in the megacity");
            foreach (ZoneKind zone in new[] { ZoneKind.Core, ZoneKind.Urban, ZoneKind.Residential, ZoneKind.OldTown, ZoneKind.Industrial })
            {
                Assert.IsTrue(count.ContainsKey(zone), $"no {zone} district");
                Assert.Greater(count[zone], all * 0.02, $"hardly any {zone} district: {count[zone]} of {all} buildings");
            }
            double living = height[ZoneKind.Residential] / count[ZoneKind.Residential];
            double business = height[ZoneKind.Urban] / count[ZoneKind.Urban];
            double old = height[ZoneKind.OldTown] / count[ZoneKind.OldTown];
            Assert.Greater(living, 0.75 * business, $"living districts average {living:F0} m against the business districts' {business:F0} m");
            Assert.Less(old, 0.5 * living, $"the old quarter averages {old:F0} m: it should stand low among the towers");
        }

        /// <summary>
        /// The land an interchange keeps clear is the inside of its loops and the slivers beside its ramps, not a hull round all of it: that was up
        /// to 4.5 km2 of bare ground at one crossing, and whole street blocks beside the expressways had no building on them.
        /// </summary>
        [Test]
        public void TheCityIsBuiltUpToItsExpressways()
        {
            PlanWorld world = GamesCity();
            CityPlanData data = world.Data;
            foreach (Vec2[] infield in data.Expressways.Infields)
            {
                double area = System.Math.Abs(PlanMath.SignedArea(new List<Vec2>(infield)));
                Assert.Less(area, 250000.0, $"an interchange keeps {area / 1e6:F2} km2 clear of buildings");
            }

            var lots = new int[data.Blocks.Count];
            foreach (PlanLot lot in data.Lots)
            {
                if (lot.BlockIndex >= 0 && lot.BlockIndex < lots.Length) lots[lot.BlockIndex]++;
            }
            double land = 0.0, bare = 0.0;
            for (int i = 0; i < data.Blocks.Count; i++)
            {
                PlanBlock block = data.Blocks[i];
                if (block.Plaza) continue;
                land += block.Area;
                if (lots[i] == 0) bare += block.Area;
            }
            Assert.Less(bare, 0.03 * land, $"{bare / 1e6:F2} of {land / 1e6:F2} km2 of street blocks have no building at all");
        }
    }
}
