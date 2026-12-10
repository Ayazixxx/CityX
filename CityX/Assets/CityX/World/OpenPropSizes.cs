namespace CityX.World
{
    /// <summary>
    /// HOW MUCH BIGGER THAN LIFE AN OPEN-SPACE THING IS MADE (owner, 2026-12-10: "make all the furniture, chairs, tables, tents, etc. make
    /// it all proportionately sized compaired to our playermodel's size. right now a lot of these objects im encountering feel a bit
    /// small"). The player is 2.6 m tall with shoulders 0.7 m across, and what stands indoors was made 1.3 times life for that from the
    /// start (FurnitureKit); what stands out of doors was drawn at life size: a cafe chair's seat was 0.46 m up and 0.44 across, an
    /// umbrella's rim hung at 2.0 m, under the player's head, and a tent was 2.6 m long, the player's own height. Each is drawn at life
    /// size still and grown by this about its foot (CitySurfaceBuilder.DrawPiece), and the room it is given on the ground
    /// (OpenPiece.HalfX, HalfZ) grows with it, so things keep clear of each other as before.
    ///
    /// The sizes aimed at: a seat's top at 0.6 to 0.65 m (the knee of this body; the indoor chair's is 0.64), a table's at 1.0 to
    /// 1.1 m (over the hip, 0.9), an umbrella's rim over the head, a tent the body can lie and sit up in. A thing already made to the
    /// player's size (a park bench, a bin, a kiosk, the street's furniture), or drawn to the room it is given (a planter, a fountain,
    /// a hoarding), is left as it is.
    /// </summary>
    public static class OpenPropSizes
    {
        /// <summary>A tent, and a cafe's chairs, table and umbrella: the umbrella has to clear a head.</summary>
        public const double Shelter = 1.4;

        /// <summary>What is sat on, eaten at, thrown in or stacked.</summary>
        public const double Furniture = 1.3;

        /// <summary>A light that stands to the hip.</summary>
        public const double LowLight = 1.2;

        /// <summary>A roof walked under: a pergola's slats were 0.45 m over the player's head.</summary>
        public const double Canopy = 1.15;

        public static double Of(OpenProp kind)
        {
            switch (kind)
            {
                case OpenProp.Tent:
                case OpenProp.UmbrellaTable:
                case OpenProp.Chair:
                    return Shelter;
                case OpenProp.PicnicTable:
                case OpenProp.CubeSeat:
                case OpenProp.SeatBlock:
                case OpenProp.RoundBench:
                case OpenProp.BikeRack:
                case OpenProp.ChessPiece:
                case OpenProp.Dumpster:
                case OpenProp.Pallets:
                case OpenProp.Barrel:
                    return Furniture;
                case OpenProp.BollardLight:
                    return LowLight;
                case OpenProp.Pergola:
                    return Canopy;
                default:
                    return 1.0;
            }
        }
    }
}
