using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// A STOREY THE MONORAIL'S TUNNEL GOES THROUGH (World.MonorailTunnels; docs/LAYERED_CITY_PLAN.md, "Through the buildings we have"): the
    /// storey's plan with the tunnel's band taken out of it. Every room the band reaches is gone, and so is the rest of a flat that
    /// loses a room (half a flat is no flat); the walls between what is left stay, a doorway that led into a room that is gone is
    /// walled up, and nothing of any wall is left standing in the band itself, where the tunnel's own lining is the wall
    /// (CityMeshBuilder.AddTunnelLining). What the band leaves of a room that is gone is dead space behind walls.
    /// Pure: from the plan and the band.
    /// </summary>
    public static class FloorPlanCut
    {
        /// <summary>A room is reached by the band when they overlap by more than this, metres.</summary>
        private const float Touching = 0.05f;

        /// <summary>
        /// The plan without what the band takes. <paramref name="coreInTheWay"/>: the band reaches the stairwell or the lift shaft,
        /// which every storey has in the same place: such a building is not one a tunnel should have been cut through.
        /// </summary>
        public static FloorPlan Without(FloorPlan plan, Rect band, out bool coreInTheWay)
        {
            coreInTheWay = false;
            int rooms = plan.Rooms.Count;
            var gone = new bool[rooms];
            for (int i = 0; i < rooms; i++)
            {
                PlannedRoom room = plan.Rooms[i];
                for (int part = 0; part < room.Parts && !gone[i]; part++)
                {
                    gone[i] = Reaches(band, room.Part(part));
                }
                if (gone[i] && (room.Type == RoomType.Stairwell || room.Type == RoomType.LiftShaft))
                {
                    coreInTheWay = true;
                }
            }
            // A flat that loses a room loses them all.
            var flatGone = new bool[plan.Flats.Count];
            for (int f = 0; f < plan.Flats.Count; f++)
            {
                PlannedFlat flat = plan.Flats[f];
                for (int i = flat.FirstRoom; i < flat.FirstRoom + flat.RoomCount; i++)
                {
                    flatGone[f] |= gone[i];
                }
                for (int i = flat.FirstRoom; i < flat.FirstRoom + flat.RoomCount && flatGone[f]; i++)
                {
                    gone[i] = true;
                }
            }

            var cut = new FloorPlan();
            var flatNow = new int[plan.Flats.Count];
            var roomNow = new int[rooms];
            for (int f = 0, kept = 0; f < plan.Flats.Count; f++)
            {
                flatNow[f] = flatGone[f] ? -1 : kept++;
            }
            for (int i = 0; i < rooms; i++)
            {
                roomNow[i] = -1;
                if (gone[i])
                {
                    continue;
                }
                PlannedRoom room = plan.Rooms[i];
                roomNow[i] = cut.Rooms.Count;
                cut.Rooms.Add(new PlannedRoom(room.Area, room.Type, room.Flat >= 0 ? flatNow[room.Flat] : -1, room.More));
            }
            for (int f = 0; f < plan.Flats.Count; f++)
            {
                if (!flatGone[f])
                {
                    cut.Flats.Add(new PlannedFlat(roomNow[plan.Flats[f].FirstRoom], plan.Flats[f].RoomCount, plan.Flats[f].Bedrooms));
                }
            }

            // The walls: those with a room that is left on either side of any part of them, less what of them is in the band.
            foreach (PlannedSpan wall in plan.Walls)
            {
                if (Sides(plan, gone, wall) > 0)
                {
                    AddOutside(cut.Walls, wall, band);
                }
            }
            // A doorway, and a stretch with no wall: kept between two rooms that are left, walled up where one of them is gone.
            for (int d = 0; d < plan.Doors.Count; d++)
            {
                int sides = Sides(plan, gone, plan.Doors[d]);
                if (sides == 2)
                {
                    if (d == plan.LiftDoor)
                    {
                        cut.LiftDoor = cut.Doors.Count;
                    }
                    cut.Doors.Add(plan.Doors[d]);
                }
                else if (sides == 1)
                {
                    AddOutside(cut.Walls, plan.Doors[d], band);
                }
            }
            foreach (PlannedSpan open in plan.Open)
            {
                int sides = Sides(plan, gone, open);
                if (sides == 2)
                {
                    cut.Open.Add(open);
                }
                else if (sides == 1)
                {
                    AddOutside(cut.Walls, open, band);
                }
            }
            foreach (Vector2Int link in plan.Links)
            {
                if (roomNow[link.x] >= 0 && roomNow[link.y] >= 0)
                {
                    cut.Links.Add(new Vector2Int(roomNow[link.x], roomNow[link.y]));
                }
            }
            foreach (BalconyUnit unit in plan.Balconies)
            {
                if (unit.Flat >= 0 && unit.Flat < flatNow.Length && flatNow[unit.Flat] >= 0)
                {
                    cut.Balconies.Add(new BalconyUnit(unit.From, unit.To, unit.DoorFrom, unit.DoorTo, flatNow[unit.Flat]));
                }
            }
            return cut;
        }

        /// <summary>Whether the band takes any of a rectangle of floor.</summary>
        public static bool Reaches(Rect band, Rect area)
        {
            return Mathf.Min(band.xMax, area.xMax) - Mathf.Max(band.xMin, area.xMin) > Touching
                && Mathf.Min(band.yMax, area.yMax) - Mathf.Max(band.yMin, area.yMin) > Touching;
        }

        /// <summary>
        /// How a stretch between rooms stands to what is left: 2 where, somewhere along it, a room that is left lies on each side
        /// of it; 1 where only ever on one side; 0 where nowhere (it stood between rooms that are gone, or against the outer wall of one).
        /// </summary>
        private static int Sides(FloorPlan plan, bool[] gone, PlannedSpan span)
        {
            const float Step = 0.8f, Off = FloorPlan.WallThickness * 0.5f + 0.2f;
            bool anyLow = false, anyHigh = false, both = false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(span.Length / Step));
            for (int k = 0; k <= steps; k++)
            {
                float along = Mathf.Lerp(span.From + 0.1f, span.To - 0.1f, k / (float)steps);
                Vector2 low = span.AlongX ? new Vector2(along, span.At - Off) : new Vector2(span.At - Off, along);
                Vector2 high = span.AlongX ? new Vector2(along, span.At + Off) : new Vector2(span.At + Off, along);
                int a = plan.RoomAt(low), b = plan.RoomAt(high);
                bool keptLow = a >= 0 && !gone[a], keptHigh = b >= 0 && !gone[b];
                anyLow |= keptLow;
                anyHigh |= keptHigh;
                both |= keptLow && keptHigh;
            }
            return both ? 2 : anyLow || anyHigh ? 1 : 0;
        }

        /// <summary>Adds a stretch as wall, less the part of it that lies in the band.</summary>
        private static void AddOutside(List<PlannedSpan> walls, PlannedSpan span, Rect band)
        {
            float across0 = span.AlongX ? band.yMin : band.xMin, across1 = span.AlongX ? band.yMax : band.xMax;
            float along0 = span.AlongX ? band.xMin : band.yMin, along1 = span.AlongX ? band.xMax : band.yMax;
            if (span.At <= across0 - Touching || span.At >= across1 + Touching || span.To <= along0 || span.From >= along1)
            {
                walls.Add(span);
                return;
            }
            if (span.From < along0 - Touching)
            {
                walls.Add(new PlannedSpan(span.AlongX, span.At, span.From, along0));
            }
            if (span.To > along1 + Touching)
            {
                walls.Add(new PlannedSpan(span.AlongX, span.At, along1, span.To));
            }
        }
    }
}
