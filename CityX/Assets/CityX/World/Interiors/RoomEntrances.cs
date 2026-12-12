using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// THE WAY INTO EACH ROOM of a storey with a floor plan: the doorway somebody coming from the street door (on the ground floor), the
    /// stairwell or the lift walks through to reach it, found by going from those through every doorway and open side of the storey, the
    /// nearest rooms first. A room's light switch goes beside it (RoomShell): until 2026-12-11 it went beside whichever of the room's
    /// doorways the plan happened to list first, which for a corridor was some flat's door half way down it and for a living room as often
    /// the bathroom's as the flat's own (owner: "a bunch of buildings where i am having a hard time finding the light switches they should
    /// be on the wall by the entrance like real life light switches").
    /// </summary>
    public static class RoomEntrances
    {
        /// <summary>How far off a doorway's line the rooms either side of it are looked for, metres.</summary>
        private const float Step = 0.35f;

        private static readonly ConditionalWeakTable<FloorPlan, PlannedSpan[]> Ground = new ConditionalWeakTable<FloorPlan, PlannedSpan[]>();
        private static readonly ConditionalWeakTable<FloorPlan, PlannedSpan[]> Upper = new ConditionalWeakTable<FloorPlan, PlannedSpan[]>();

        /// <summary>For each room of the storey, the stretch of its side it is entered by; a stretch of no length for a room nothing leads to.</summary>
        public static PlannedSpan[] For(BuildingSite site, InteriorPlan interior, int floor)
        {
            FloorPlan plan = interior.Floor(floor);
            ConditionalWeakTable<FloorPlan, PlannedSpan[]> known = floor == 0 ? Ground : Upper;
            return known.TryGetValue(plan, out PlannedSpan[] found) ? found : FindOnce(known, site, interior, plan, floor == 0);
        }

        // Apart from For, which every room of the storey asks: a method that holds the maker pays for one at every call, made or not.
        private static PlannedSpan[] FindOnce(ConditionalWeakTable<FloorPlan, PlannedSpan[]> known, BuildingSite site, InteriorPlan interior,
            FloorPlan plan, bool ground)
        {
            return known.GetValue(plan, _ => Find(site, interior, plan, ground));
        }

        private static PlannedSpan[] Find(BuildingSite site, InteriorPlan interior, FloorPlan plan, bool ground)
        {
            int count = plan.Rooms.Count;
            var entrance = new PlannedSpan[count];
            var reached = new bool[count];
            var next = new Queue<int>();
            void Enter(int room, PlannedSpan by)
            {
                if (room < 0 || reached[room] || IsShaft(plan.Rooms[room].Type))
                {
                    return;
                }
                reached[room] = true;
                entrance[room] = by;
                next.Enqueue(room);
            }

            // From the street door, on the ground floor.
            if (ground)
            {
                float hz = site.Params.Depth * 0.5f - BuildingInterior.WallThickness;
                float half = BuildingInterior.EntranceWidth(site) * 0.5f;
                Enter(RoomAt(plan, new Vector2(0.0f, hz - Step)), new PlannedSpan(true, hz, -half, half));
            }

            // From the stairwell's doorway: in the middle of one side of the shaft (BuildingStairs), the same on every storey.
            StairPlan flight = null;
            foreach (StairPlan candidate in interior.Stairs.Floors)
            {
                if (candidate != null && candidate.Enclosed)
                {
                    flight = candidate;
                    break;
                }
            }
            if (flight != null)
            {
                float halfDoor = BuildingStairs.CoreDoor * 0.5f;
                foreach (PlannedRoom room in plan.Rooms)
                {
                    if (room.Type != RoomType.Stairwell)
                    {
                        continue;
                    }
                    Rect a = room.Area;
                    bool alongX = flight.DoorSide >= 2;
                    float mid = alongX ? flight.Bounds.center.x : flight.Bounds.center.y;
                    bool low = flight.DoorSide == 0 || flight.DoorSide == 2;
                    float line = alongX ? (low ? a.yMin : a.yMax) : (low ? a.xMin : a.xMax);
                    float outside = line + (low ? -Step : Step);
                    Enter(RoomAt(plan, alongX ? new Vector2(mid, outside) : new Vector2(outside, mid)),
                        new PlannedSpan(alongX, line, mid - halfDoor, mid + halfDoor));
                }
            }

            // From the lift's doors.
            if (plan.LiftDoor >= 0 && plan.LiftDoor < plan.Doors.Count)
            {
                PlannedSpan doors = plan.Doors[plan.LiftDoor];
                Either(plan, doors, out int a, out int b);
                Enter(a, doors);
                Enter(b, doors);
            }

            // And on through every doorway and open side, the nearest rooms first.
            var ways = new List<(int A, int B, PlannedSpan By)>();
            for (int i = 0; i < plan.Doors.Count; i++)
            {
                if (i != plan.LiftDoor)
                {
                    Either(plan, plan.Doors[i], out int a, out int b);
                    ways.Add((a, b, plan.Doors[i]));
                }
            }
            foreach (PlannedSpan open in plan.Open)
            {
                Either(plan, open, out int a, out int b);
                ways.Add((a, b, open));
            }
            while (next.Count > 0)
            {
                int room = next.Dequeue();
                foreach ((int a, int b, PlannedSpan by) in ways)
                {
                    if (a == room)
                    {
                        Enter(b, by);
                    }
                    else if (b == room)
                    {
                        Enter(a, by);
                    }
                }
            }
            return entrance;
        }

        private static bool IsShaft(RoomType type) => type == RoomType.Stairwell || type == RoomType.LiftShaft;

        /// <summary>The rooms either side of the middle of a stretch (-1: none there).</summary>
        private static void Either(FloorPlan plan, PlannedSpan span, out int a, out int b)
        {
            float mid = (span.From + span.To) * 0.5f;
            a = RoomAt(plan, span.AlongX ? new Vector2(mid, span.At - Step) : new Vector2(span.At - Step, mid));
            b = RoomAt(plan, span.AlongX ? new Vector2(mid, span.At + Step) : new Vector2(span.At + Step, mid));
        }

        private static int RoomAt(FloorPlan plan, Vector2 point)
        {
            for (int i = 0; i < plan.Rooms.Count; i++)
            {
                if (plan.Rooms[i].Contains(point))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
