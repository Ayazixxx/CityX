using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>What a room is for (docs/BUILDING_TYPES.md): what furniture belongs in it hangs on this, not on the building.</summary>
    public enum RoomType : byte
    {
        /// <summary>A shared passage: the spine of a floor, a link between two spines, the recess in front of a stair door.</summary>
        Corridor = 0,

        /// <summary>The ground floor's way in from the street door.</summary>
        EntranceHall = 1,

        /// <summary>The enclosed stair shaft (its own walls and doorway are the stair's: BuildingStairs).</summary>
        Stairwell = 2,

        LiftShaft = 3,

        /// <summary>A shared store off a corridor: what is left where no flat fits.</summary>
        Storage = 4,

        /// <summary>The room beside the entrance hall where a building keeps its mailboxes (EntranceKind.MailRoom).</summary>
        MailRoom = 5,

        /// <summary>Inside a flat's front door.</summary>
        FlatHall = 6,

        LivingRoom = 7,
        Kitchen = 8,
        Bedroom = 9,
        Bathroom = 10,

        /// <summary>A small room off a bedroom or a living room.</summary>
        Closet = 11,

        /// <summary>An office: a room of desks with a door onto the corridor.</summary>
        Office = 12,

        /// <summary>An open floor of desks, with no wall between it and the aisle.</summary>
        OpenOffice = 13,

        MeetingRoom = 14,

        /// <summary>Where an office floor eats: a kitchen run, tables.</summary>
        BreakRoom = 15,

        /// <summary>An office floor's toilets, a shed's.</summary>
        Washroom = 16,

        /// <summary>A warehouse's hall of racks, with no wall between it and the aisle.</summary>
        WarehouseHall = 17,

        /// <summary>A workshop's floor of benches and machines, with no wall between it and the aisle.</summary>
        WorkshopFloor = 18,

        /// <summary>Where a warehouse's hands change: lockers.</summary>
        LockerRoom = 19,
    }

    /// <summary>How a building takes its post, which is how its entrance differs from the next one's (the mailboxes themselves are furniture).</summary>
    public enum EntranceKind : byte
    {
        Plain = 0,
        SingleMailbox = 1,
        MailboxesOnWall = 2,
        MailRoom = 3,
    }

    /// <summary>
    /// One room of a floor, in the building's frame (x and z from its centre; the Rect's y is z), measured to the middle of its walls. A room is
    /// one rectangle, or several that touch: an L round a corner, a room with a closet cut out of it.
    /// </summary>
    public readonly struct PlannedRoom
    {
        /// <summary>Its main rectangle.</summary>
        public readonly Rect Area;

        /// <summary>Its other rectangles (a leg of an L), or null for a plain room.</summary>
        public readonly Rect[] More;

        public readonly RoomType Type;

        /// <summary>Which flat of the floor it belongs to, or -1 for a shared room.</summary>
        public readonly int Flat;

        public PlannedRoom(Rect area, RoomType type, int flat, Rect[] more = null)
        {
            Area = area;
            Type = type;
            Flat = flat;
            More = more;
        }

        public int Parts => More == null ? 1 : More.Length + 1;

        public Rect Part(int index) => index == 0 ? Area : More[index - 1];

        /// <summary>The same room with one more rectangle.</summary>
        public PlannedRoom With(Rect part)
        {
            var more = new Rect[Parts];
            for (int i = 1; i < Parts; i++)
            {
                more[i - 1] = More[i - 1];
            }
            more[Parts - 1] = part;
            return new PlannedRoom(Area, Type, Flat, more);
        }

        public bool Contains(Vector2 p)
        {
            for (int i = 0; i < Parts; i++)
            {
                Rect a = Part(i);
                if (p.x >= a.xMin && p.x <= a.xMax && p.y >= a.yMin && p.y <= a.yMax)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// A stretch of a line between rooms, in the building's frame: the line runs along x at z = <see cref="At"/> (<see cref="AlongX"/>) or along
    /// z at x = At, from <see cref="From"/> to <see cref="To"/>. A wall is that stretch built solid; a doorway is that stretch left open under a
    /// lintel.
    /// </summary>
    public readonly struct PlannedSpan
    {
        public readonly bool AlongX;
        public readonly float At, From, To;

        public PlannedSpan(bool alongX, float at, float from, float to)
        {
            AlongX = alongX;
            At = at;
            From = from;
            To = to;
        }

        public float Length => To - From;

        /// <summary>The stretch as a rectangle <paramref name="thickness"/> thick, centred on its line.</summary>
        public Rect Box(float thickness)
        {
            float h = thickness * 0.5f;
            return AlongX ? Rect.MinMaxRect(From, At - h, To, At + h) : Rect.MinMaxRect(At - h, From, At + h, To);
        }
    }

    /// <summary>A flat: a run of the floor's rooms (<see cref="FirstRoom"/> .. +<see cref="RoomCount"/>) behind one front door.</summary>
    public readonly struct PlannedFlat
    {
        public readonly int FirstRoom, RoomCount, Bedrooms;

        public PlannedFlat(int firstRoom, int roomCount, int bedrooms)
        {
            FirstRoom = firstRoom;
            RoomCount = roomCount;
            Bedrooms = bedrooms;
        }
    }

    /// <summary>
    /// A flat's stretch of the back wall (ApartmentFront.BalconyWall), along x: its balcony is from <see cref="From"/> to <see cref="To"/>, and the
    /// door onto it goes somewhere in <see cref="DoorFrom"/> .. <see cref="DoorTo"/>, the part of that wall a room worth walking out of stands
    /// behind (never a bathroom or a closet). No such part: the two are equal, and the balcony has only windows.
    /// </summary>
    public readonly struct BalconyUnit
    {
        public readonly float From, To, DoorFrom, DoorTo;
        public readonly int Flat;

        public BalconyUnit(float from, float to, float doorFrom, float doorTo, int flat)
        {
            From = from;
            To = to;
            DoorFrom = doorFrom;
            DoorTo = doorTo;
            Flat = flat;
        }

        public bool HasDoor => DoorTo > DoorFrom;
    }

    /// <summary>One storey's rooms and the walls between them.</summary>
    public sealed class FloorPlan
    {
        /// <summary>How thick a wall between rooms is, metres.</summary>
        public const float WallThickness = 0.16f;

        public readonly List<PlannedRoom> Rooms = new List<PlannedRoom>();
        public readonly List<PlannedFlat> Flats = new List<PlannedFlat>();

        /// <summary>The solid stretches, floor to ceiling: each run on half a wall's thickness past a corner, so corners close.</summary>
        public readonly List<PlannedSpan> Walls = new List<PlannedSpan>();

        /// <summary>The doorways: open under a lintel, <see cref="DoorHeight"/> above the floor.</summary>
        public readonly List<PlannedSpan> Doors = new List<PlannedSpan>();

        /// <summary>The stretches with no wall at all between two rooms (a kitchen open to its living room, a hall onto its corridor).</summary>
        public readonly List<PlannedSpan> Open = new List<PlannedSpan>();

        /// <summary>How tall a doorway is, metres (a 2.6 m body, as a balcony's door: BalconyDoors.MaxHeight).</summary>
        public const float DoorHeight = 2.9f;

        /// <summary>Which of <see cref="Doors"/> is the lift's, or -1 on a floor with no lift.</summary>
        public int LiftDoor = -1;

        /// <summary>The back wall's balconies, flat by flat, in order along x; empty on a floor or a building with none.</summary>
        public readonly List<BalconyUnit> Balconies = new List<BalconyUnit>();

        /// <summary>
        /// Which rooms open into which (a doorway, or no wall at all between them): pairs of room indices. What a test, or anything that asks
        /// whether one room is reached from another, walks.
        /// </summary>
        public readonly List<Vector2Int> Links = new List<Vector2Int>();

        /// <summary>The index of the room at a point (on a shared wall line, the first found), or -1 in no room (a duct, outside).</summary>
        public int RoomAt(Vector2 p)
        {
            for (int i = 0; i < Rooms.Count; i++)
            {
                if (Rooms[i].Contains(p))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
