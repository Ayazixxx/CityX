namespace CityX.World
{
    /// <summary>
    /// What kind of building this is, in the sense that matters to a skyline.
    ///
    /// Mass follows mostly from FOOTPRINT rather than being rolled freely,
    /// because the two are not independent in real cities and pretending they
    /// are is what produces needles. A 2x2 lot gets a tower because it is the
    /// only lot that can carry one.
    /// </summary>
    public enum BuildingMass
    {
        /// <summary>The de_maple flavour -- 7-20m, deliberately uncommon.</summary>
        LowRise,

        /// <summary>The workhorse. 28-85m on a single lot.</summary>
        MidRise,

        /// <summary>Long, thin and tall. The blank concrete face of the brutalist reference.</summary>
        Slab,

        /// <summary>110-210m on a 2x2 lot.</summary>
        Tower,

        /// <summary>Rare landmark, 240-320m. Chongqing's own top out around 470m.</summary>
        Supertall,

        /// <summary>Industrial zones: a wide, low, blank shed, 9-22m, on a big lot. Appended last so no existing value shifts.</summary>
        Warehouse,
    }

    /// <summary>
    /// Everything about one lot's building that is decided purely by dice.
    ///
    /// Split out from geometry building for the same reason the Godot
    /// original splits it: a chunk needs to know what its NEIGHBOUR built
    /// without that neighbour existing or ever being generated. Chunks
    /// generate independently, so both ends of a skybridge have to agree
    /// about it from their own side with no shared state to consult.
    ///
    /// A struct, not a class: this gets computed for neighbours constantly
    /// during streaming, and a per-query heap allocation on a chunk-streaming
    /// path is exactly the kind of thing that produces the frame hitches the
    /// Godot build spent a task hunting down.
    /// </summary>
    public readonly struct BuildingParams
    {
        public readonly bool HasBuilding;
        public readonly float Width;
        public readonly float Height;
        public readonly float Depth;
        public readonly float OffsetX;
        public readonly float OffsetZ;
        public readonly string Roof;
        public readonly int FacadeIndex;
        public readonly string SpecialType;
        public readonly bool HasBasement;
        public readonly BuildingMass Mass;

        public static readonly BuildingParams Empty =
            new BuildingParams(false, 0, 0, 0, 0, 0, "", 0, "", false, BuildingMass.LowRise);

        public BuildingParams(bool hasBuilding, float width, float height, float depth,
            float offsetX, float offsetZ, string roof, int facadeIndex, string specialType,
            bool hasBasement, BuildingMass mass)
        {
            HasBuilding = hasBuilding;
            Width = width;
            Height = height;
            Depth = depth;
            OffsetX = offsetX;
            OffsetZ = offsetZ;
            Roof = roof;
            FacadeIndex = facadeIndex;
            SpecialType = specialType;
            HasBasement = hasBasement;
            Mass = mass;
        }

        public bool IsSpecial => !string.IsNullOrEmpty(SpecialType);
    }

    /// <summary>
    /// The special kinds of building the plan hands out (BuildingParams.SpecialType), built by their own builders rather than the ordinary
    /// walls-windows-rooms generator (CityMeshBuilder.Parking.cs, CityMeshBuilder.Mall.cs).
    /// </summary>
    /// <summary>
    /// A facade a building's SHAPE asks of one of its blocks (BuildingParams.FacadeIndex, from Massing), in place of the one its own roll
    /// would give it: the stone stages and the glass box of a terraced block, the dark slab, the white frame and the glass wing of a framed one.
    /// </summary>
    public static class FacadeKinds
    {
        /// <summary>The building's own, by its roll.</summary>
        public const int Own = 0;

        /// <summary>Tan stone panels with small windows punched in a grid.</summary>
        public const int StoneGrid = 1;

        /// <summary>Glass from floor to ceiling: a curtain wall.</summary>
        public const int GlassBox = 2;

        /// <summary>Dark metal cladding with windows in a grid: the slab that stands like a tower beside a framed block.</summary>
        public const int DarkSlab = 3;

        /// <summary>White walls with bands of glass: the framed block.</summary>
        public const int WhiteFrame = 4;
    }

    public static class SpecialTypes
    {
        /// <summary>A multi-storey car park: open decks, ramps, bays, abandoned cars.</summary>
        public const string ParkingGarage = "parking_garage";

        /// <summary>An open car park: no building at all, a paved lot with painted bays and a low wall.</summary>
        public const string ParkingLot = "parking_lot";

        /// <summary>A shopping mall: a concourse of stores, anchors, a food court.</summary>
        public const string Mall = "mall";

        /// <summary>A mall's anchor department store: a wing of the mall (Amenities.MallLayout), opening into its concourse.</summary>
        public const string MallAnchor = "mall_anchor";
    }

    /// <summary>
    /// A rare landmark building type. Chances are each checked against an
    /// independent roll and deliberately do NOT sum to 1 -- whatever is left
    /// over is an ordinary generic building.
    /// </summary>
    public readonly struct SpecialBuildingPreset
    {
        public readonly string Name;
        public readonly double Chance;
        public readonly float WidthMin, WidthMax;
        public readonly float DepthMin, DepthMax;
        public readonly float HeightMin, HeightMax;
        public readonly string Roof;

        public SpecialBuildingPreset(string name, double chance, float widthMin, float widthMax,
            float depthMin, float depthMax, float heightMin, float heightMax, string roof)
        {
            Name = name;
            Chance = chance;
            WidthMin = widthMin;
            WidthMax = widthMax;
            DepthMin = depthMin;
            DepthMax = depthMax;
            HeightMin = heightMin;
            HeightMax = heightMax;
            Roof = roof;
        }
    }
}
