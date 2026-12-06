using System.Collections;
using CityX.World;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the insides of a warehouse and a workshop in the game's city (docs/BUILDING_TYPES.md, step 6): a warehouse's hall of
    /// racks, its locker room and the dock inside its street door; a workshop's floor of machines and benches, its tool store and its
    /// office. Written to Logs/CityShots/warehouse-*.png and workshop-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class ShedInteriorCapture
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderAWarehouse()
        {
            yield return OfficeInteriorCapture.Render("warehouse", "WarehouseCam",
                (site, plan) => plan.Programme == FloorProgramme.Warehouse && plan.Ground.Rooms.Exists(room => room.Type == RoomType.LockerRoom)
                    && site.Params.Width * site.Params.Depth >= 500.0f && site.Params.Width * site.Params.Depth <= 1500.0f,
                (OfficeInteriorCapture.Ground, RoomType.WarehouseHall, "1-hall"), (OfficeInteriorCapture.Ground, RoomType.LockerRoom, "2-locker-room"),
                (OfficeInteriorCapture.Ground, RoomType.EntranceHall, "3-dock"), (OfficeInteriorCapture.Ground, RoomType.Corridor, "4-aisle"));
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderAWorkshop()
        {
            yield return OfficeInteriorCapture.Render("workshop", "WorkshopCam",
                (site, plan) => plan.Programme == FloorProgramme.Workshop && plan.Ground.Rooms.Exists(room => room.Type == RoomType.Office)
                    && site.Params.Width * site.Params.Depth >= 400.0f && site.Params.Width * site.Params.Depth <= 1200.0f,
                (OfficeInteriorCapture.Ground, RoomType.WorkshopFloor, "1-floor"), (OfficeInteriorCapture.Ground, RoomType.Storage, "2-tool-store"),
                (OfficeInteriorCapture.Ground, RoomType.Office, "3-office"));
        }
    }
}
