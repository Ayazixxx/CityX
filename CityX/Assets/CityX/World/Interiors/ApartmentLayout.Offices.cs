using UnityEngine;

namespace CityX.World
{
    /// <summary>What a building's floors are laid out as.</summary>
    public enum FloorProgramme
    {
        /// <summary>Flats off a corridor (a block of flats).</summary>
        Flats = 0,

        /// <summary>Offices off a corridor, each a room with a door (an office block; the top floor of an office tower).</summary>
        Offices = 1,

        /// <summary>Open floors of desks either side of an aisle, with a few rooms walled off them (an office tower).</summary>
        OpenOffices = 2,

        /// <summary>One-room flats off long corridors (a housing block).</summary>
        SmallFlats = 3,

        /// <summary>Small flats of a bedroom at most, and no lift (an old walk-up).</summary>
        WalkUp = 4,

        /// <summary>Guest rooms off a corridor, each a bedroom with its own bathroom; a reception in the entrance hall (a hotel).</summary>
        Hotel = 5,

        /// <summary>A hall of racks either side of an aisle; an office, a locker room and a washroom walled off it (a warehouse).</summary>
        Warehouse = 6,

        /// <summary>A floor of benches and machines either side of an aisle; an office, a tool store and a washroom walled off it (a workshop).</summary>
        Workshop = 7,
    }

    /// <summary>What follows from a building's programme.</summary>
    public static class FloorProgrammes
    {
        /// <summary>Its floors are homes off a corridor (flats of some kind, or a hotel's rooms), not places of work.</summary>
        public static bool IsHomes(FloorProgramme programme) => programme == FloorProgramme.Flats || programme == FloorProgramme.SmallFlats
            || programme == FloorProgramme.WalkUp || programme == FloorProgramme.Hotel;

        /// <summary>Its floors are a shed's: one hall, with a few rooms walled off it (a warehouse, a workshop).</summary>
        public static bool IsSheds(FloorProgramme programme) => programme == FloorProgramme.Warehouse || programme == FloorProgramme.Workshop;

        /// <summary>
        /// Whether a room is what a place of work's floor is for: a hall in a shed, an office or an open floor of desks in an office
        /// building. A floor with none is no floor of it.
        /// </summary>
        public static bool IsWorkRoom(FloorProgramme programme, RoomType type)
        {
            return IsSheds(programme)
                ? type == RoomType.WarehouseHall || type == RoomType.WorkshopFloor
                : type == RoomType.Office || type == RoomType.OpenOffice;
        }

        /// <summary>Its post comes to mailboxes at the entrance (a hotel's and an office's goes to the reception).</summary>
        public static bool HasMailboxes(FloorProgramme programme) => IsHomes(programme) && programme != FloorProgramme.Hotel;

        /// <summary>How wide along the corridor a home of it is at least, and how wide one is wanted, from and to, metres.</summary>
        public static void HomeWidths(FloorProgramme programme, out float least, out float narrow, out float wide)
        {
            switch (programme)
            {
                case FloorProgramme.SmallFlats: least = 5.4f; narrow = 6.0f; wide = 8.2f; break;
                case FloorProgramme.WalkUp: least = ApartmentLayout.MinFlat; narrow = 7.0f; wide = 10.5f; break;
                case FloorProgramme.Hotel: least = 4.4f; narrow = 4.8f; wide = 6.4f; break;
                default: least = ApartmentLayout.MinFlat; narrow = 9.0f; wide = 15.5f; break;
            }
        }

        /// <summary>The most bedrooms a home of it has beside its living room.</summary>
        public static int MostBedrooms(FloorProgramme programme) => programme == FloorProgramme.SmallFlats ? 0 : programme == FloorProgramme.WalkUp ? 1 : 2;
    }

    public static partial class ApartmentLayout
    {
        // --- an office floor's rooms (metres) ---

        /// <summary>The narrowest office along its corridor, and what one aims for.</summary>
        private const float MinOffice = 3.0f;

        private const float OfficeWidth = 4.6f;

        /// <summary>A director's office on a tower's top floor.</summary>
        private const float BigOfficeWidth = 7.5f;

        private const float WashroomWidth = 3.4f;
        private const float BreakRoomWidth = 5.0f;
        private const float SmallBreakRoom = 3.6f;

        /// <summary>A stretch shorter than this is offices with doors even in a tower: an open floor of two desks is no open floor.</summary>
        private const float OpenFloorFrom = 9.0f;
        private const float MeetingRoomWidth = 5.6f;

        /// <summary>An open floor this long has a meeting room walled off its end; this long, a manager's office off the other.</summary>
        private const float OpenWithMeetingFrom = 13.0f;

        private const float OpenWithOfficeFrom = 22.0f;

        private sealed partial class Builder
        {
            /// <summary>What an office storey has once: its washroom, and its break room.</summary>
            private bool _washroomLaid, _breakRoomLaid;

            /// <summary>
            /// A stretch of a band on an office floor, columns <paramref name="c0"/> to <paramref name="c1"/>: every room the band's whole
            /// depth, from the corridor to the windows, its walls on the long wall's column lines. Once a storey, a washroom and a break
            /// room. Then, in an office block (and on the top floor of a tower, where the directors sit), offices side by side, each with
            /// its door, and a meeting room among them; in a tower, the floor left open to the aisle as one room of desks, with a meeting
            /// room walled off one end of it and a manager's office off the other where it is long enough.
            /// </summary>
            private void LayOfficeRun(FloorPlan plan, int b, int c0, int c1, Storey storey)
            {
                Band band = _bands[b];
                float line = band.At(0.0f), far = band.At(band.Depth);
                int die = b * 64 + c0;
                bool open = _in.Programme == FloorProgramme.OpenOffices && storey != Storey.Top;
                bool directors = _in.Programme == FloorProgramme.OpenOffices && storey == Storey.Top;

                // A room of columns from..to with a door onto the corridor.
                void Room(RoomType type, int from, int to, float door)
                {
                    AddRoom(plan, type, -1, U(from), U(to), line, far);
                    CorridorDoor(band, U(from), U(to), line, door);
                }
                // The columns a room so many metres wide takes from a column on; -1 where the run has not that many left.
                int Take(int from, float metres)
                {
                    int to = ColumnsFor(from, metres);
                    return to < 0 || to > c1 ? -1 : to;
                }

                int at = c0;
                if (!_washroomLaid)
                {
                    int to = Take(at, WashroomWidth);
                    if (to > 0 && U(c1) - U(to) >= MinOffice)
                    {
                        Room(RoomType.Washroom, at, to, SmallDoor);
                        _washroomLaid = true;
                        at = to;
                    }
                }
                if (!_breakRoomLaid)
                {
                    int to = Take(at, BreakRoomWidth);
                    if (to < 0 || U(c1) - U(to) < MinOffice)
                    {
                        to = Take(at, SmallBreakRoom);   // a short stretch: a smaller one
                    }
                    if (to > 0 && U(c1) - U(to) >= MinOffice)
                    {
                        Room(RoomType.BreakRoom, at, to, RoomDoor);
                        _breakRoomLaid = true;
                        at = to;
                    }
                }

                float left = U(c1) - U(at);
                if (left < MinStoreWidth)
                {
                    return;
                }
                if (left < MinOffice)
                {
                    Room(RoomType.Storage, at, c1, RoomDoor);
                    return;
                }

                if (open && left >= OpenFloorFrom)
                {
                    int from = at, to = c1;
                    if (left >= OpenWithMeetingFrom)
                    {
                        // A meeting room off the far end of the floor, a manager's office off the near one.
                        int meeting = -1;
                        for (int c = to - 1; c > from && meeting < 0; c--)
                        {
                            if (U(to) - U(c) >= MeetingRoomWidth - 0.001f)
                            {
                                meeting = c;
                            }
                        }
                        if (meeting > from && U(meeting) - U(from) >= MinOffice * 2.0f)
                        {
                            Room(RoomType.MeetingRoom, meeting, to, RoomDoor);
                            to = meeting;
                        }
                    }
                    if (U(to) - U(from) >= OpenWithOfficeFrom && Roll(31, die) < 0.7f)
                    {
                        int office = Take(from, OfficeWidth);
                        if (office > 0 && office < to)
                        {
                            Room(RoomType.Office, from, office, RoomDoor);
                            from = office;
                        }
                    }
                    AddRoom(plan, RoomType.OpenOffice, -1, U(from), U(to), line, far);
                    // Open to the aisle wherever the aisle runs past it.
                    float a0 = Mathf.Max(U(from), _corridorFrom[band.Spine]), a1 = Mathf.Min(U(to), _corridorTo[band.Spine]);
                    if (a1 - a0 >= NarrowestOpening)
                    {
                        NoWall(AlongSpine(line, a0, a1));
                    }
                    else
                    {
                        CorridorDoor(band, U(from), U(to), line, RoomDoor);
                    }
                    return;
                }

                // Offices side by side: wider in a deep band (a room is not a slot five times as deep as it is wide), wider for directors.
                float wanted = Mathf.Max(directors ? BigOfficeWidth : Mathf.Lerp(MinOffice + 0.4f, OfficeWidth + 1.6f, Roll(32, die)), band.Depth / 2.6f);
                int count = Mathf.Clamp(Mathf.RoundToInt(left / wanted), 1, c1 - at);
                int[] cuts = null;
                for (; count >= 1; count--)
                {
                    cuts = Cuts(at, c1 - at, count, Mathf.FloorToInt(Roll(33, die) * count));
                    bool wideEnough = true;
                    for (int i = 0; i < count && wideEnough; i++)
                    {
                        wideEnough = U(cuts[i + 1]) - U(cuts[i]) >= MinOffice;
                    }
                    if (wideEnough)
                    {
                        break;
                    }
                }
                // One of them a meeting room where there are a few: the widest, or by the throw.
                int meetingAt = count >= 3 ? Mathf.FloorToInt(Roll(34, die) * count) : -1;
                for (int i = 0; i < count; i++)
                {
                    bool meeting = i == meetingAt && U(cuts[i + 1]) - U(cuts[i]) >= MinOffice + 0.8f;
                    Room(meeting ? RoomType.MeetingRoom : RoomType.Office, cuts[i], cuts[i + 1], RoomDoor);
                }
            }

            /// <summary>The narrowest stretch an open floor is left open to its aisle over; less, and it has a door.</summary>
            private const float NarrowestOpening = 2.4f;

            /// <summary>
            /// A room's door onto the corridor, in its stretch of the corridor's wall: in the middle of it, or as near the middle as the
            /// corridor reaches (a lift across the corridor's end faces the last room's wall).
            /// </summary>
            private void CorridorDoor(in Band band, float a, float b, float line, float width)
            {
                float lo = Mathf.Max(Mathf.Min(a, b), _corridorFrom[band.Spine]) + 0.2f;
                float hi = Mathf.Min(Mathf.Max(a, b), _corridorTo[band.Spine]) - 0.2f;
                float half = Mathf.Min(width, hi - lo) * 0.5f;
                float mid = Mathf.Clamp((a + b) * 0.5f, lo + half, hi - half);
                Door(AlongSpine(line, mid - half, mid + half));
            }
        }
    }
}
