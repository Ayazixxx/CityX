using System.Collections;
using CityX.World;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Rooms with no wall between them, one lit and the other dark, at night (owner, 2026-12-14: "there are parts of buildings where the
    /// light just cuts off when it shouldnt"): an office tower's and a warehouse's aisle lit alone, and the open floor beside it lit alone.
    /// Written to Logs/CityShots/openlight-*.png. Explicit; needs -Graphics; one at a time (each loads the city).
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class OpenFloorLightCapture
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator AnOfficesAisleLit() => Office("aisle", type => type == RoomType.Corridor);

        [UnityTest, Timeout(900000)]
        public IEnumerator AnOfficesOpenFloorLit() => Office("floor", type => type == RoomType.OpenOffice);

        [UnityTest, Timeout(900000)]
        public IEnumerator AWarehousesAisleLit() => Warehouse("aisle", type => type == RoomType.Corridor);

        [UnityTest, Timeout(900000)]
        public IEnumerator AWarehousesHallLit() => Warehouse("hall", type => type == RoomType.WarehouseHall);

        private static IEnumerator Office(string name, System.Predicate<RoomType> lit) => OfficeInteriorCapture.RenderLit(
            $"openlight-office-{name}", "OpenLightCam",
            (site, interior) => interior.Programme == FloorProgramme.OpenOffices && interior.FloorCount >= 5 && interior.FloorCount <= 30
                && interior.Typical.Rooms.Exists(room => room.Type == RoomType.OpenOffice && room.Area.width * room.Area.height > 120.0f),
            OfficeInteriorCapture.Night, lit,
            (OfficeInteriorCapture.Typical, RoomType.OpenOffice, "from-the-floor"), (OfficeInteriorCapture.Typical, RoomType.Corridor, "from-the-aisle"));

        private static IEnumerator Warehouse(string name, System.Predicate<RoomType> lit) => OfficeInteriorCapture.RenderLit(
            $"openlight-warehouse-{name}", "OpenLightCam",
            (site, interior) => interior.Programme == FloorProgramme.Warehouse
                && interior.Typical.Rooms.Exists(room => room.Type == RoomType.WarehouseHall),
            OfficeInteriorCapture.Night, lit,
            (OfficeInteriorCapture.Typical, RoomType.WarehouseHall, "from-the-hall"), (OfficeInteriorCapture.Typical, RoomType.Corridor, "from-the-aisle"));
    }
}
