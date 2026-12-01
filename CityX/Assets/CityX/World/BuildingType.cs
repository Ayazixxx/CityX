using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>
    /// What a building is inside (docs/BUILDING_TYPES.md): which floors and rooms it has, and so what furniture belongs in it. Never renumber: the
    /// tables in <see cref="BuildingTypes"/> are indexed by it.
    /// </summary>
    public enum BuildingType
    {
        /// <summary>A lobby and floors of flats off a corridor.</summary>
        Apartments = 0,

        /// <summary>Small flats off a stair, a shared bathroom a floor, no lift: four storeys at most.</summary>
        OldWalkUp = 1,

        /// <summary>Long corridors of one-room flats.</summary>
        HousingBlock = 2,

        /// <summary>A lobby with a reception, corridors of guest rooms.</summary>
        Hotel = 3,

        /// <summary>A lobby with a security desk, open floors of desks, an executive floor at the top.</summary>
        OfficeTower = 4,

        /// <summary>Small offices off a corridor: the office tower's smaller, older kind.</summary>
        OfficeBlock = 5,

        /// <summary>One hall of racks, a loading dock, a small office.</summary>
        Warehouse = 6,

        /// <summary>A workshop floor, a tool store, an office.</summary>
        Workshop = 7,

        /// <summary>A multi-storey car park (SpecialTypes.ParkingGarage).</summary>
        ParkingGarage = 8,

        /// <summary>A shopping mall or its anchor store (SpecialTypes.Mall, MallAnchor).</summary>
        Mall = 9,

        /// <summary>Anything else with a look of its own (a special type the plan hands out), and an open car park.</summary>
        Special = 10,
    }

    /// <summary>
    /// The type of a building, from its district, its size and its seed alone: every machine gives the same building the same type, and the
    /// outside is then drawn to suit it (<see cref="StyleBias"/>, WindowGrid.PlanFor), so a glass tower is not a block of flats inside.
    /// </summary>
    public static class BuildingTypes
    {
        /// <summary>The types the dice choose between (the rest follow from a special type).</summary>
        public const int Ordinary = 8;

        /// <summary>A storey, metres: two rows of windows (BuildingInterior.StoreyHeightRows of CellLayout.NominalFloorMetres).</summary>
        private const double Storey = 6.4;

        /// <summary>An old walk-up has no lift, so it is this many storeys at most (docs/BUILDING_TYPES.md, Elevators).</summary>
        public const int WalkUpStoreys = 4;

        /// <summary>An office tower is at least this tall, metres; a lower office building is an office block.</summary>
        public const double OfficeTowerFrom = 60.0;

        /// <summary>A hotel is at least this tall, metres: enough floors for corridors of rooms over its lobby.</summary>
        public const double HotelFrom = 25.0;

        /// <summary>A workshop is at most this tall, metres.</summary>
        public const double WorkshopUpTo = 20.0;

        /// <summary>How much likelier a slab (a long thin block) is a housing block than its district alone makes it.</summary>
        private const double SlabHousing = 3.0;

        private const uint TypeSalt = 0x74797065U;   // "type"

        /// <summary>
        /// How likely each ordinary type is in each district (rows in ZoneKind's order; columns in BuildingType's): downtown is offices and
        /// hotels with some flats, a business district the same with more office blocks, a living district flats and housing blocks, the old
        /// quarter walk-ups and workshops. An industrial district's buildings are all sheds (PlanWorld.MassFor), so its row is only read for one
        /// that is not.
        /// </summary>
        private static readonly double[][] WeightsByZone =
        {
            /* Core        */ new[] { 22.0, 0.0, 3.0, 16.0, 45.0, 14.0, 0.0, 0.0 },
            /* Urban       */ new[] { 18.0, 0.0, 5.0, 12.0, 35.0, 30.0, 0.0, 0.0 },
            /* Residential */ new[] { 52.0, 8.0, 28.0, 3.0, 0.0, 6.0, 0.0, 3.0 },
            /* OldTown     */ new[] { 16.0, 56.0, 4.0, 2.0, 0.0, 8.0, 0.0, 14.0 },
            /* Industrial  */ new[] { 0.0, 0.0, 10.0, 0.0, 0.0, 8.0, 50.0, 32.0 },
            /* Outskirts   */ new[] { 40.0, 30.0, 5.0, 0.0, 0.0, 5.0, 5.0, 15.0 },
        };

        /// <summary>Of the sheds, the share that are warehouses; the rest are workshops.</summary>
        public const double WarehouseShare = 0.6;

        /// <summary>
        /// How a type pushes the outside's style (columns in FacadeStyle's order: Curtain, Ribbon, Punched, Scattered, HighBand, Blank), on top
        /// of the building's size and district: homes have separate windows in a wall, offices are glass.
        /// </summary>
        private static readonly double[][] StyleBiasByType =
        {
            /* Apartments   */ new[] { 0.5, 1.0, 1.4, 1.0, 1.0, 0.5 },
            /* OldWalkUp    */ new[] { 0.05, 0.3, 2.2, 1.2, 1.0, 0.6 },
            /* HousingBlock */ new[] { 0.1, 0.8, 1.7, 1.2, 1.0, 0.6 },
            /* Hotel        */ new[] { 1.1, 1.0, 1.1, 0.8, 1.0, 0.3 },
            /* OfficeTower  */ new[] { 1.8, 1.2, 0.35, 0.6, 1.0, 0.4 },
            /* OfficeBlock  */ new[] { 1.2, 1.5, 0.7, 0.9, 1.0, 0.6 },
            /* Warehouse    */ new[] { 0.2, 0.4, 0.4, 1.0, 1.5, 1.8 },
            /* Workshop     */ new[] { 0.3, 0.7, 0.9, 1.0, 1.5, 1.0 },
        };

        private static readonly double[] NoBias = { 1.0, 1.0, 1.0, 1.0, 1.0, 1.0 };

        public static BuildingType For(BuildingSite site) => For(site.Seed, site.Zone, site.Params);

        public static BuildingType For(int seed, ZoneKind zone, BuildingParams building)
        {
            if (building.IsSpecial)
            {
                switch (building.SpecialType)
                {
                    case SpecialTypes.ParkingGarage: return BuildingType.ParkingGarage;
                    case SpecialTypes.Mall:
                    case SpecialTypes.MallAnchor: return BuildingType.Mall;
                    default: return BuildingType.Special;
                }
            }
            double roll = PlanNoise.Mix(unchecked((uint)seed), TypeSalt) / 4294967296.0;
            if (building.Mass == BuildingMass.Warehouse)
            {
                return roll < WarehouseShare ? BuildingType.Warehouse : BuildingType.Workshop;
            }

            double[] byZone = WeightsByZone[System.Math.Min((int)zone, WeightsByZone.Length - 1)];
            double total = 0.0;
            for (int i = 0; i < Ordinary; i++)
            {
                total += Weight(byZone, i, building);
            }
            double target = roll * total;
            double cursor = 0.0;
            for (int i = 0; i < Ordinary; i++)
            {
                double weight = Weight(byZone, i, building);
                cursor += weight;
                if (target < cursor && weight > 0.0)
                {
                    return (BuildingType)i;
                }
            }
            return BuildingType.Apartments;   // every row leaves flats possible at any size: only reached by rounding
        }

        /// <summary>A type's weight for one building: its district's, cut to nothing where the building is the wrong size for it.</summary>
        private static double Weight(double[] byZone, int type, BuildingParams building)
        {
            double weight = byZone[type];
            double height = building.Height;
            bool tower = building.Mass == BuildingMass.Tower || building.Mass == BuildingMass.Supertall || height >= OfficeTowerFrom;
            switch ((BuildingType)type)
            {
                case BuildingType.OldWalkUp:
                    return height <= WalkUpStoreys * Storey ? weight : 0.0;
                case BuildingType.HousingBlock:
                    if (building.Mass == BuildingMass.Supertall) return 0.0;
                    return building.Mass == BuildingMass.Slab ? weight * SlabHousing : weight;
                case BuildingType.Hotel:
                    return height >= HotelFrom ? weight : 0.0;
                case BuildingType.OfficeTower:
                    // An office building is a tower or a block by its height, whichever of the two its district rolled.
                    return tower ? weight + byZone[(int)BuildingType.OfficeBlock] : 0.0;
                case BuildingType.OfficeBlock:
                    return tower ? 0.0 : weight + byZone[(int)BuildingType.OfficeTower];
                case BuildingType.Warehouse:
                    return 0.0;   // a warehouse is a shed, and a shed was answered above
                case BuildingType.Workshop:
                    return height <= WorkshopUpTo ? weight : 0.0;
                default:
                    return weight;
            }
        }

        /// <summary>People live (or stay) in it: its outside can have balconies and walkways (ApartmentFront).</summary>
        public static bool IsHome(BuildingType type)
        {
            return type == BuildingType.Apartments || type == BuildingType.OldWalkUp || type == BuildingType.HousingBlock;
        }

        /// <summary>A building of more than this many storeys has a lift (owner, 2026-11-29: "every building of more than three floors").</summary>
        public const int StoreysWithoutLift = 3;

        /// <summary>
        /// Whether a building has a lift shaft: over <see cref="StoreysWithoutLift"/> storeys, and not an old walk-up, a shed or a car park. The
        /// stairs are always there as well; the lift runs only where the building has power (docs/BUILDING_TYPES.md, Elevators).
        /// </summary>
        public static bool HasLift(BuildingType type, int storeys)
        {
            if (storeys <= StoreysWithoutLift) return false;
            return type != BuildingType.OldWalkUp && type != BuildingType.Warehouse && type != BuildingType.Workshop && type != BuildingType.ParkingGarage;
        }

        /// <summary>How a type pushes each window style's weight (indexed by FacadeStyle); all ones for a type with a look of its own.</summary>
        public static double[] StyleBias(BuildingType type)
        {
            return (int)type < StyleBiasByType.Length ? StyleBiasByType[(int)type] : NoBias;
        }
    }
}
