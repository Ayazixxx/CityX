using System.Collections;
using CityX.World;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the insides of a hotel, a housing block and an old walk-up in the game's city (docs/BUILDING_TYPES.md, step 5): a
    /// hotel's guest room, its bathroom, its corridor and its reception; a housing block's one-room flat; a walk-up's flat. Written to
    /// Logs/CityShots/hotel-*.png, housing-*.png, walkup-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HousingKindsInteriorCapture
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderAHotel()
        {
            yield return OfficeInteriorCapture.Render("hotel", "HotelCam",
                (site, plan) => plan.Programme == FloorProgramme.Hotel && plan.FloorCount >= 4 && plan.FloorCount <= 25 && plan.Typical.Flats.Count >= 6,
                (OfficeInteriorCapture.Typical, RoomType.Bedroom, "1-guest-room"), (OfficeInteriorCapture.Typical, RoomType.Bathroom, "2-guest-bathroom"),
                (OfficeInteriorCapture.Typical, RoomType.Corridor, "3-corridor"), (OfficeInteriorCapture.Ground, RoomType.EntranceHall, "4-reception"));
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderAHousingBlock()
        {
            yield return OfficeInteriorCapture.Render("housing", "HousingCam",
                (site, plan) => plan.Programme == FloorProgramme.SmallFlats && plan.FloorCount >= 4 && plan.Typical.Flats.Count >= 6,
                (OfficeInteriorCapture.Typical, RoomType.LivingRoom, "1-one-room-flat"), (OfficeInteriorCapture.Typical, RoomType.Bathroom, "2-bathroom"),
                (OfficeInteriorCapture.Typical, RoomType.Corridor, "3-corridor"));
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderAnOldWalkUp()
        {
            yield return OfficeInteriorCapture.Render("walkup", "WalkUpCam",
                (site, plan) => plan.Programme == FloorProgramme.WalkUp && plan.FloorCount >= 3 && plan.Typical.Flats.Count >= 2,
                (OfficeInteriorCapture.Typical, RoomType.LivingRoom, "1-living-room"), (OfficeInteriorCapture.Typical, RoomType.Bedroom, "2-bedroom"));
        }
    }
}
