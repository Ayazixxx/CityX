using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>A door in a doorway of a floor plan: where its leaf hangs, which way it swings, and how it was left.</summary>
    public readonly struct RoomDoor
    {
        /// <summary>Which of the storey's doorways (FloorPlan.Doors) it is in.</summary>
        public readonly int Index;

        public readonly PlannedSpan Span;

        /// <summary>The room it opens into, and the one it is entered from.</summary>
        public readonly int Into, From;

        /// <summary>Hinged at the doorway's low end (Span.From); else at its high end.</summary>
        public readonly bool HingeLow;

        /// <summary>+1: it swings toward the side of the wall where the coordinate across it is greater; -1: the other.</summary>
        public readonly int Swing;

        /// <summary>A flat's front door, off the corridor or the entrance hall.</summary>
        public readonly bool Front;

        /// <summary>Shut until somebody opens it (else it stands open).</summary>
        public readonly bool ShutAtFirst;

        public RoomDoor(int index, PlannedSpan span, int into, int from, bool hingeLow, int swing, bool front, bool shutAtFirst)
        {
            Index = index; Span = span; Into = into; From = from; HingeLow = hingeLow; Swing = swing; Front = front; ShutAtFirst = shutAtFirst;
        }

        /// <summary>The leaf's width: the doorway's, less a gap at each jamb.</summary>
        public float Width => Span.Length - 2.0f * RoomDoors.Gap;

        /// <summary>Where along the wall its hinge is.</summary>
        public float Hinge => HingeLow ? Span.From + RoomDoors.Gap : Span.To - RoomDoors.Gap;

        /// <summary>
        /// The floor the leaf stands on, shut (in the wall's line) or open (square to it at its hinge, in the room it opens into), in the
        /// building's frame.
        /// </summary>
        public Rect Leaf(bool open)
        {
            float t = RoomDoors.LeafThickness;
            float a0, a1, c0, c1;   // along the wall, across it
            if (!open)
            {
                a0 = Span.From + RoomDoors.Gap;
                a1 = Span.To - RoomDoors.Gap;
                c0 = Span.At - t * 0.5f;
                c1 = Span.At + t * 0.5f;
            }
            else
            {
                a0 = Hinge - t * 0.5f;
                a1 = Hinge + t * 0.5f;
                c0 = Swing > 0 ? Span.At : Span.At - Width;
                c1 = c0 + Width;
            }
            return Span.AlongX ? Rect.MinMaxRect(a0, c0, a1, c1) : Rect.MinMaxRect(c0, a0, c1, a1);
        }

        /// <summary>Where its handle is taken hold of, in the building's frame: the middle of the leaf as it stands.</summary>
        public Vector2 Hold(bool open) => Leaf(open).center;
    }

    /// <summary>
    /// THE DOORS IN A STOREY'S DOORWAYS (docs/BUILDING_TYPES.md, step 3): a leaf in every doorway between two rooms but the stairwell's
    /// and the lift's, hinged at the jamb nearer a corner of the room it opens into, swinging into the more private of the two (a flat
    /// from the corridor, a bedroom from the living room). How each was left comes from the building's seed: front doors mostly shut,
    /// the doors inside a flat mostly open. Pure: the same on every machine.
    /// </summary>
    public static class RoomDoors
    {
        public const float LeafThickness = 0.05f, Gap = 0.02f;

        /// <summary>How high a leaf is taken hold of, and how far short of the doorway's head it stops.</summary>
        public const float HandleHeight = 1.35f, UnderLintel = 0.03f;

        /// <summary>Of a hundred: front doors left shut, bathroom doors, and the other doors inside a flat.</summary>
        public const int FrontShutPercent = 85, BathroomShutPercent = 50, InnerShutPercent = 25;

        /// <summary>And on an office floor: an office's door, the washroom's.</summary>
        public const int OfficeShutPercent = 55, WashroomShutPercent = 70;

        private const ulong Salt = 0x444F4F5253UL;   // "DOORS"

        private const int KeptLimit = 128;

        private static readonly Dictionary<(InteriorPlan, int), List<RoomDoor>> Kept = new Dictionary<(InteriorPlan, int), List<RoomDoor>>();

        private static readonly List<RoomDoor> None = new List<RoomDoor>();

        /// <summary>How private a room is: a door swings into the more private of the two it joins.</summary>
        private static int Privacy(RoomType type)
        {
            switch (type)
            {
                case RoomType.Corridor:
                case RoomType.EntranceHall: return 0;
                case RoomType.FlatHall: return 1;
                case RoomType.LivingRoom: return 2;
                case RoomType.Kitchen: return 3;
                case RoomType.Bedroom: return 4;
                default: return 5;
            }
        }

        private static bool IsShared(RoomType type) => type == RoomType.Corridor || type == RoomType.EntranceHall;

        /// <summary>The doors of a storey of a building with a floor plan; none for any other.</summary>
        public static List<RoomDoor> Of(BuildingSite site, int floor)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            if (interior == null || floor < 0 || floor >= interior.FloorCount)
            {
                return None;
            }
            var key = (interior, floor);
            lock (Kept)
            {
                if (Kept.TryGetValue(key, out List<RoomDoor> known))
                {
                    return known;
                }
            }
            FloorPlan plan = interior.Floor(floor);
            var doors = new List<RoomDoor>();
            ulong seed = unchecked((ulong)(long)site.Seed);
            for (int i = 0; i < plan.Doors.Count; i++)
            {
                PlannedSpan span = plan.Doors[i];
                FloorWalls.Sides(plan, span, out int low, out int high);
                if (low < 0 || high < 0 || low == high || i == plan.LiftDoor)
                {
                    continue;
                }
                RoomType lowType = plan.Rooms[low].Type, highType = plan.Rooms[high].Type;
                if (lowType == RoomType.Stairwell || highType == RoomType.Stairwell || lowType == RoomType.LiftShaft || highType == RoomType.LiftShaft)
                {
                    continue;
                }
                bool intoHigh = Privacy(highType) >= Privacy(lowType);
                int into = intoHigh ? high : low, from = intoHigh ? low : high;
                RoomType intoType = plan.Rooms[into].Type;
                // Hinged at the jamb nearer an end of the room it opens into, so the open leaf lies by a wall.
                Rect room = plan.Rooms[into].Area;
                float roomLow = span.AlongX ? room.xMin : room.yMin, roomHigh = span.AlongX ? room.xMax : room.yMax;
                bool hingeLow = span.From - roomLow <= roomHigh - span.To;
                bool front = IsShared(plan.Rooms[from].Type) && plan.Rooms[into].Flat >= 0;
                int shutPercent = front ? FrontShutPercent : intoType == RoomType.Bathroom ? BathroomShutPercent : intoType == RoomType.Office ? OfficeShutPercent
                    : intoType == RoomType.Washroom ? WashroomShutPercent : InnerShutPercent;
                bool shut = WorldHash.Unit01(floor, i, Salt, seed) * 100.0 < shutPercent;
                doors.Add(new RoomDoor(i, span, into, from, hingeLow, intoHigh ? 1 : -1, front, shut));
            }
            lock (Kept)
            {
                if (Kept.Count >= KeptLimit)
                {
                    Kept.Clear();
                }
                Kept[key] = doors;
            }
            return doors;
        }

        /// <summary>The door in a storey's doorway number <paramref name="index"/>; false where that doorway has none.</summary>
        public static bool TryFind(BuildingSite site, int floor, int index, out RoomDoor door)
        {
            foreach (RoomDoor candidate in Of(site, floor))
            {
                if (candidate.Index == index)
                {
                    door = candidate;
                    return true;
                }
            }
            door = default;
            return false;
        }

        /// <summary>Whether a door stands open now: as it was left, unless somebody has moved it.</summary>
        public static bool IsOpen(BuildingSite site, int floor, in RoomDoor door)
        {
            return door.ShutAtFirst == RoomDoorState.Shared.IsMoved(site.Id, floor, door.Index);
        }
    }

    /// <summary>
    /// Which room doors somebody has moved from how they were left: shared by everyone in a session (Character.RoomDoorsNetwork keeps
    /// every machine's copy the same), kept in memory like the lights and the balcony doors.
    /// </summary>
    public sealed class RoomDoorState
    {
        public static RoomDoorState Shared { get; } = new RoomDoorState();

        /// <summary>When a session is running, what a player does at a door goes through this so every machine hears of it; null alone.</summary>
        public IRoomDoorRelay Relay;

        private readonly HashSet<long> _moved = new HashSet<long>();

        /// <summary>A door was moved (its building, its storey, its doorway).</summary>
        public event Action<int, int, int> Changed;

        public static long Key(int building, int floor, int door) => ((long)building << 24) | ((long)(floor & 0xFFF) << 12) | (long)(door & 0xFFF);

        public static void Unkey(long key, out int building, out int floor, out int door)
        {
            building = (int)(key >> 24);
            floor = (int)((key >> 12) & 0xFFF);
            door = (int)(key & 0xFFF);
        }

        public bool IsMoved(int building, int floor, int door)
        {
            lock (_moved)
            {
                return _moved.Contains(Key(building, floor, door));
            }
        }

        /// <summary>What a player does at a door: here, and through the session on every machine.</summary>
        public void Use(int building, int floor, int door, bool moved)
        {
            Set(building, floor, door, moved);
            Relay?.Send(building, floor, door, moved);
        }

        /// <summary>Puts a door as it was left (<paramref name="moved"/> false) or the other way (a player here, or heard from another machine).</summary>
        public void Set(int building, int floor, int door, bool moved)
        {
            bool changed;
            lock (_moved)
            {
                long key = Key(building, floor, door);
                changed = moved ? _moved.Add(key) : _moved.Remove(key);
            }
            if (changed)
            {
                Changed?.Invoke(building, floor, door);
            }
        }

        /// <summary>Every door that is not as it was left (what a player joining a session is told), as keys.</summary>
        public List<long> AllMoved()
        {
            lock (_moved)
            {
                return new List<long>(_moved);
            }
        }

        /// <summary>Every door back as it was left (a new world).</summary>
        public void Clear()
        {
            List<long> were;
            lock (_moved)
            {
                were = new List<long>(_moved);
                _moved.Clear();
            }
            foreach (long key in were)
            {
                Unkey(key, out int building, out int floor, out int door);
                Changed?.Invoke(building, floor, door);
            }
        }
    }

    /// <summary>Carries a room door moved to the other machines in a session (Character.RoomDoorsNetwork).</summary>
    public interface IRoomDoorRelay
    {
        void Send(int building, int floor, int door, bool moved);
    }
}
