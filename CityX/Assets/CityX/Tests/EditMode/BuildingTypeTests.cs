using CityX.World;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// What a building is inside (BuildingTypes, docs/BUILDING_TYPES.md): chosen from its district, its size and its seed alone, the right size
    /// for what it is, and the outside drawn to suit it.
    /// </summary>
    public sealed class BuildingTypeTests
    {
        private const int Rolls = 4000;

        private static BuildingParams Building(float height, BuildingMass mass, string special = "")
        {
            return new BuildingParams(true, 30.0f, height, 24.0f, 0.0f, 0.0f, "", 0, special, false, mass);
        }

        private static int[] Count(ZoneKind zone, BuildingParams building)
        {
            var counts = new int[System.Enum.GetValues(typeof(BuildingType)).Length];
            for (int seed = 1; seed <= Rolls; seed++)
            {
                counts[(int)BuildingTypes.For(seed * 7919, zone, building)]++;
            }
            return counts;
        }

        [Test]
        public void TheSameBuildingIsAlwaysTheSameType()
        {
            BuildingParams building = Building(70.0f, BuildingMass.MidRise);
            for (int seed = 0; seed < 50; seed++)
            {
                Assert.AreEqual(BuildingTypes.For(seed, ZoneKind.Urban, building), BuildingTypes.For(seed, ZoneKind.Urban, building));
            }
        }

        [Test]
        public void ALivingDistrictIsMostlyHomesAndABusinessDistrictMostlyWork()
        {
            int[] living = Count(ZoneKind.Residential, Building(70.0f, BuildingMass.MidRise));
            int homes = living[(int)BuildingType.Apartments] + living[(int)BuildingType.HousingBlock] + living[(int)BuildingType.OldWalkUp];
            Assert.Greater(homes, Rolls * 0.75, "a living district that is not mostly homes");
            Assert.Greater(living[(int)BuildingType.HousingBlock], 0, "no housing block in a living district");

            int[] business = Count(ZoneKind.Urban, Building(70.0f, BuildingMass.MidRise));
            int work = business[(int)BuildingType.OfficeTower] + business[(int)BuildingType.OfficeBlock] + business[(int)BuildingType.Hotel];
            Assert.Greater(work, Rolls * 0.6, "a business district that is not mostly offices and hotels");
            Assert.Greater(business[(int)BuildingType.Apartments], 0, "nobody lives in a business district");

            int[] old = Count(ZoneKind.OldTown, Building(18.0f, BuildingMass.LowRise));
            Assert.Greater(old[(int)BuildingType.OldWalkUp], Rolls * 0.4, "an old quarter without its walk-ups");
        }

        [Test]
        public void ABuildingIsTheRightSizeForItsType()
        {
            // A walk-up has no lift: never over four storeys. A storey here is the interior's own.
            float storey = BuildingInterior.StoreyHeightRows * CellLayout.NominalFloorMetres;
            Assert.AreEqual(0, Count(ZoneKind.OldTown, Building(BuildingTypes.WalkUpStoreys * storey + 1.0f, BuildingMass.MidRise))[(int)BuildingType.OldWalkUp]);
            Assert.Greater(Count(ZoneKind.OldTown, Building(BuildingTypes.WalkUpStoreys * storey - 1.0f, BuildingMass.LowRise))[(int)BuildingType.OldWalkUp], 0);

            // An office building is a tower or a block by its height, never the wrong one.
            int[] tall = Count(ZoneKind.Core, Building(140.0f, BuildingMass.Tower));
            Assert.AreEqual(0, tall[(int)BuildingType.OfficeBlock], "an office block 140 m tall");
            Assert.Greater(tall[(int)BuildingType.OfficeTower], 0);
            int[] low = Count(ZoneKind.Core, Building(30.0f, BuildingMass.MidRise));
            Assert.AreEqual(0, low[(int)BuildingType.OfficeTower], "an office tower 30 m tall");
            Assert.Greater(low[(int)BuildingType.OfficeBlock], 0);

            Assert.AreEqual(0, Count(ZoneKind.Core, Building(18.0f, BuildingMass.LowRise))[(int)BuildingType.Hotel], "a hotel too low for corridors of rooms");
            Assert.AreEqual(0, Count(ZoneKind.OldTown, Building(40.0f, BuildingMass.MidRise))[(int)BuildingType.Workshop], "a workshop 40 m tall");
        }

        [Test]
        public void AShedIsAWarehouseOrAWorkshopWhereverItStands()
        {
            foreach (ZoneKind zone in new[] { ZoneKind.Industrial, ZoneKind.Residential, ZoneKind.Core })
            {
                int[] sheds = Count(zone, Building(14.0f, BuildingMass.Warehouse));
                Assert.AreEqual(Rolls, sheds[(int)BuildingType.Warehouse] + sheds[(int)BuildingType.Workshop], $"a shed in {zone} that is neither");
                Assert.Greater(sheds[(int)BuildingType.Warehouse], sheds[(int)BuildingType.Workshop]);
                Assert.Greater(sheds[(int)BuildingType.Workshop], 0);
            }
        }

        [Test]
        public void ASpecialBuildingKeepsItsOwnType()
        {
            Assert.AreEqual(BuildingType.ParkingGarage, BuildingTypes.For(3, ZoneKind.Urban, Building(20.0f, BuildingMass.MidRise, SpecialTypes.ParkingGarage)));
            Assert.AreEqual(BuildingType.Mall, BuildingTypes.For(3, ZoneKind.Urban, Building(20.0f, BuildingMass.LowRise, SpecialTypes.Mall)));
            Assert.AreEqual(BuildingType.Mall, BuildingTypes.For(3, ZoneKind.Urban, Building(20.0f, BuildingMass.LowRise, SpecialTypes.MallAnchor)));
            Assert.AreEqual(BuildingType.Special, BuildingTypes.For(3, ZoneKind.Urban, Building(20.0f, BuildingMass.LowRise, SpecialTypes.ParkingLot)));
        }

        [Test]
        public void ABuildingOverThreeStoreysHasALiftUnlessItIsAWalkUpOrAShed()
        {
            Assert.IsFalse(BuildingTypes.HasLift(BuildingType.Apartments, 3));
            Assert.IsTrue(BuildingTypes.HasLift(BuildingType.Apartments, 4));
            Assert.IsTrue(BuildingTypes.HasLift(BuildingType.OfficeTower, 40));
            Assert.IsTrue(BuildingTypes.HasLift(BuildingType.Hotel, 6));
            Assert.IsFalse(BuildingTypes.HasLift(BuildingType.OldWalkUp, 4));
            Assert.IsFalse(BuildingTypes.HasLift(BuildingType.Warehouse, 5));
        }

        /// <summary>The outside follows the inside: of two mid-rise blocks in the same district, the flats are mostly separate windows in a wall and the offices mostly glass.</summary>
        [Test]
        public void HomesHaveWindowsInAWallAndOfficesAreGlass()
        {
            int homePunched = 0, homeGlass = 0, officePunched = 0, officeGlass = 0;
            for (int i = 0; i < Rolls; i++)
            {
                double roll = (i + 0.5) / Rolls;
                FacadeStyle home = WindowGrid.PickStyle(roll, ZoneKind.Urban, BuildingMass.MidRise, BuildingType.Apartments);
                FacadeStyle office = WindowGrid.PickStyle(roll, ZoneKind.Urban, BuildingMass.MidRise, BuildingType.OfficeTower);
                if (home == FacadeStyle.Punched) homePunched++;
                if (home == FacadeStyle.Curtain) homeGlass++;
                if (office == FacadeStyle.Punched) officePunched++;
                if (office == FacadeStyle.Curtain) officeGlass++;
            }
            Assert.Greater(homePunched, 2 * homeGlass, "flats as glassy as offices");
            Assert.Greater(officeGlass, 2 * officePunched, "offices as walled as flats");
        }

        /// <summary>Balconies and walkways are a home's (ApartmentFront): no office, hotel or workshop has them, and homes still do.</summary>
        [Test]
        public void OnlyHomesHaveBalconiesAndWalkways()
        {
            int homesWithFaces = 0, others = 0;
            for (int seed = 1; seed <= 3000; seed++)
            {
                var parameters = new BuildingParams(true, 36.0f, 44.8f, 20.0f, 0.0f, 0.0f, "", 0, "", false, BuildingMass.MidRise);
                var site = new BuildingSite(seed, parameters, ZoneKind.Residential, 0.0f, 0.0f, 0.0f, 0.0, 0.0, 1.0, 0.0, 0, 0, seed * 31);
                WindowPlan plan = WindowGrid.PlanFor(site.Seed, site.Zone, site.Params);
                ApartmentFront front = ApartmentFront.For(site, plan);
                bool faces = front.Balconies || front.Walkway;
                if (!faces) continue;
                if (BuildingTypes.IsHome(BuildingTypes.For(site))) homesWithFaces++;
                else others++;
            }
            Assert.AreEqual(0, others, "a building nobody lives in has balconies or a walkway");
            Assert.Greater(homesWithFaces, 300, "hardly any home has balconies or a walkway");
        }
    }
}
