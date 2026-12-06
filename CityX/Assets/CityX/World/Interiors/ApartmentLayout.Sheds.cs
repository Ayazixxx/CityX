using UnityEngine;

namespace CityX.World
{
    public static partial class ApartmentLayout
    {
        // --- a shed's rooms (metres) ---

        /// <summary>The office of a warehouse or a workshop, its locker room and its tool store, along the aisle.</summary>
        private const float ShedOfficeWidth = 4.8f;

        private const float ShedSideRoomWidth = 4.2f;

        /// <summary>A stretch shorter than this along its aisle is no hall: a store room.</summary>
        private const float MinHall = 6.0f;

        /// <summary>A small room of a shed is at least this share of its band's depth wide: a room is not a slot many times as deep as it is wide.</summary>
        private const float ShedRoomOfDepth = 1.0f / 3.0f;

        private sealed partial class Builder
        {
            /// <summary>What a shed's ground floor has once: its office, and its locker room (a warehouse) or its tool store (a workshop).</summary>
            private bool _shedOfficeLaid, _shedSideRoomLaid;

            /// <summary>
            /// A stretch of a band in a warehouse or a workshop, columns <paramref name="c0"/> to <paramref name="c1"/>: the HALL, left open
            /// to the aisle as one room the band's whole depth (racks either side of the way down the middle; benches and machines).
            /// Walled off its end, once a storey, a washroom; and on the ground floor an office, and a locker room (a warehouse) or a
            /// tool store (a workshop). The floors above are the hall and the washroom alone.
            /// </summary>
            private void LayShedRun(FloorPlan plan, int b, int c0, int c1, Storey storey)
            {
                Band band = _bands[b];
                float line = band.At(0.0f), far = band.At(band.Depth);
                bool warehouse = _in.Programme == FloorProgramme.Warehouse;
                float leastWidth = band.Depth * ShedRoomOfDepth;
                int at = c0;

                // A room from the run's near end with a door onto the aisle, where it leaves a hall beside it.
                bool Small(RoomType type, float width, float door)
                {
                    int to = ColumnsFor(at, Mathf.Max(width, leastWidth));
                    if (to < 0 || to > c1 || U(c1) - U(to) < MinHall)
                    {
                        return false;
                    }
                    AddRoom(plan, type, -1, U(at), U(to), line, far);
                    CorridorDoor(band, U(at), U(to), line, door);
                    at = to;
                    return true;
                }

                if (!_washroomLaid)
                {
                    _washroomLaid = Small(RoomType.Washroom, WashroomWidth, SmallDoor);
                }
                if (storey == Storey.Ground)
                {
                    if (!_shedOfficeLaid)
                    {
                        _shedOfficeLaid = Small(RoomType.Office, ShedOfficeWidth, RoomDoor);
                    }
                    if (!_shedSideRoomLaid)
                    {
                        _shedSideRoomLaid = Small(warehouse ? RoomType.LockerRoom : RoomType.Storage, ShedSideRoomWidth, RoomDoor);
                    }
                }

                float left = U(c1) - U(at);
                if (left < MinStoreWidth)
                {
                    return;
                }
                if (left < MinHall)
                {
                    AddRoom(plan, RoomType.Storage, -1, U(at), U(c1), line, far);
                    CorridorDoor(band, U(at), U(c1), line, RoomDoor);
                    return;
                }
                AddRoom(plan, warehouse ? RoomType.WarehouseHall : RoomType.WorkshopFloor, -1, U(at), U(c1), line, far);
                // Open to the aisle wherever the aisle runs past it.
                float a0 = Mathf.Max(U(at), _corridorFrom[band.Spine]), a1 = Mathf.Min(U(c1), _corridorTo[band.Spine]);
                if (a1 - a0 >= NarrowestOpening)
                {
                    NoWall(AlongSpine(line, a0, a1));
                }
                else
                {
                    CorridorDoor(band, U(at), U(c1), line, RoomDoor);
                }
            }
        }
    }
}
