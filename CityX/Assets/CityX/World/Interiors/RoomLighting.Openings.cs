using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// Where a room's light goes on past its own floor: into every room there is no wall to stop it at. An office's aisle and the desks
    /// beside it, a warehouse's halls and the way between them, a kitchen and its living room are rooms of their own on the plan, each with
    /// its switch, but one space to light (owner, 2026-12-14, of lamps kept to their own room: "there are parts of buildings where the
    /// light just cuts off when it shouldnt").
    /// </summary>
    public static partial class RoomLighting
    {
        /// <summary>A room further than this from the lit one gets none of its light, metres: no lamp reaches further (Plan's LightRange).</summary>
        private const float OpenReach = 16.0f;

        /// <summary>Finds the legs of room <paramref name="index"/>, the rooms it is open to and where, into <paramref name="plan"/>.</summary>
        private static void FindWhereItIsOpen(RoomLightPlan plan, BuildingSite site, FloorPlan floor, int index)
        {
            // Through the openings, and through the openings of what is behind them: a hall's lamps shine over the aisle into the hall across it.
            var rooms = new List<int> { index };
            for (int i = 0; i < rooms.Count; i++)
            {
                foreach (PlannedSpan open in floor.Open)
                {
                    FloorWalls.Sides(floor, open, out int one, out int other);
                    int behind = one == rooms[i] ? other : other == rooms[i] ? one : -1;
                    if (behind < 0 || behind == rooms[i] || !IsLitByItsStorey(floor.Rooms[behind].Type))
                    {
                        continue;
                    }
                    if (i == 0)
                    {
                        plan.Openings.Add(open.Box(0.0f));
                    }
                    if (!rooms.Contains(behind))
                    {
                        rooms.Add(behind);
                    }
                }
            }
            PlannedRoom own = floor.Rooms[index];
            if (own.Parts == 1 && rooms.Count == 1)
            {
                return;
            }

            // Measured to the middle of the walls, so that two floors with no wall between them meet and leave no dark seam.
            for (int part = 0; part < own.Parts; part++)
            {
                plan.Legs.Add(ToTheGlass(site, own.Part(part)));
            }
            for (int i = 1; i < rooms.Count; i++)
            {
                PlannedRoom room = floor.Rooms[rooms[i]];
                for (int part = 0; part < room.Parts; part++)
                {
                    if (IsWithinReach(own, room.Part(part)))
                    {
                        plan.OpenTo.Add(ToTheGlass(site, room.Part(part)));
                    }
                }
            }
        }

        private static bool IsWithinReach(PlannedRoom room, Rect floor)
        {
            for (int part = 0; part < room.Parts; part++)
            {
                Rect a = room.Part(part);
                float x = Mathf.Max(0.0f, Mathf.Max(floor.xMin - a.xMax, a.xMin - floor.xMax));
                float z = Mathf.Max(0.0f, Mathf.Max(floor.yMin - a.yMax, a.yMin - floor.yMax));
                if (x * x + z * z < OpenReach * OpenReach)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A floor out to the glass of the windows, where a side of it is one of the building's outer walls.</summary>
        private static Rect ToTheGlass(BuildingSite site, Rect floor)
        {
            float hx = site.Params.Width * 0.5f - BuildingInterior.WallThickness - 0.01f;
            float hz = site.Params.Depth * 0.5f - BuildingInterior.WallThickness - 0.01f;
            float toGlass = BuildingInterior.WallThickness - BuildingInterior.GlassSetBack;
            return Rect.MinMaxRect(floor.xMin - (floor.xMin <= -hx ? toGlass : 0.0f), floor.yMin - (floor.yMin <= -hz ? toGlass : 0.0f),
                floor.xMax + (floor.xMax >= hx ? toGlass : 0.0f), floor.yMax + (floor.yMax >= hz ? toGlass : 0.0f));
        }
    }
}
