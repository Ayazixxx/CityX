using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// Where the sky hub floats (Plan.SkyHubPlan, docs/SKY_HUB.md): the island as high as the clouds, beside the spawn, with the spawn, Old Guy's
    /// house and everywhere the new character's fall can land out from under it; nothing of the city moved for it (owner, 2026-11-30: no
    /// staircase, "just have the floating island in the sky you teleport to at the end of tutorial"); and every machine finding the same.
    /// </summary>
    public sealed class SkyHubPlanTests
    {
        private const int Seed = CitySeed.Default;

        private CityScale _scaleBefore;

        private static PlanWorld Plan => PlanWorld.For(Seed);

        [SetUp]
        public void SetUp()
        {
            _scaleBefore = CityScale.Active;
            CityScale.Active = CityScale.Default;   // the game's own city
        }

        [TearDown]
        public void TearDown()
        {
            CityScale.Active = _scaleBefore;
        }

        [Test]
        public void TheIslandIsAsHighAsTheClouds()
        {
            Assert.AreEqual(CloudLayer.HeightMetres, SkyHubPlan.IslandHeight, 0.01);
            Assert.IsTrue(Plan.SkyHub.Found);
            Assert.IsTrue(Plan.TryFindSpawn(out double sx, out double sz));
            Assert.AreEqual(Plan.GroundHeight(sx, sz) + CloudLayer.HeightMetres, Plan.SkyHub.IslandTop, 0.01);
        }

        [Test]
        public void TheSpawnTheFallsLandingAndOldGuysHouseAreOutFromUnderTheIsland()
        {
            Assert.AreEqual(IntroCutscene.LandingReach, SkyHubPlan.LandingReach, 1e-6, "the plan's reach of the fall is not the cutscene's");
            SkyHubPlan hub = Plan.SkyHub;
            var centre = new Vec2(hub.CentreX, hub.CentreZ);
            Assert.IsTrue(Plan.TryFindSpawn(out double sx, out double sz));
            double clear = SkyHubPlan.IslandRadius + SkyHubPlan.ClearOfTheFall - 1e-3;
            double fromSpawn = (new Vec2(sx, sz) - centre).Length;
            Assert.GreaterOrEqual(fromSpawn, clear + SkyHubPlan.LandingReach, "somewhere the fall can land is under the island: it would hit it on the way down");
            Assert.IsTrue(Plan.TutorialHouse.Found, "this world has no tutorial house");
            foreach (Vec2 corner in Plan.TutorialHouse.Corners())
            {
                Assert.GreaterOrEqual((corner - centre).Length, clear, "Old Guy's lot is under the island");
            }
            Assert.Less(fromSpawn, 2.0 * SkyHubPlan.IslandRadius, "the island is far from the spawn: it should hang over the starting streets");
        }

        /// <summary>The stair and its landing used to take buildings out of the plan; the island alone takes none, and blocks no footbridge.</summary>
        [Test]
        public void NothingOfTheCityIsMovedForTheIsland()
        {
            SkyHubPlan hub = Plan.SkyHub;
            int under = 0;
            foreach (BuildingSite site in Plan.Buildings)
            {
                if (!site.Exists) continue;
                double dx = site.CentreX - hub.CentreX, dz = site.CentreZ - hub.CentreZ;
                if (dx * dx + dz * dz < SkyHubPlan.IslandRadius * SkyHubPlan.IslandRadius) under++;
            }
            Assert.Greater(under, 20, "the city under the island has been cleared");
        }

        [Test]
        public void EveryMachineFindsTheSameHub()
        {
            PlanConfig config = PlanConfig.For(CityScale.Active);
            SkyHubPlan a = PlanWorld.Create(Seed, config).SkyHub, b = PlanWorld.Create(Seed, config).SkyHub;
            Assert.AreEqual(a.CentreX, b.CentreX);
            Assert.AreEqual(a.CentreZ, b.CentreZ);
            Assert.AreEqual(a.GroundHeight, b.GroundHeight);
        }
    }
}
