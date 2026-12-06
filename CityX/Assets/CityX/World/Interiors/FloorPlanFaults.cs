using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// What must hold of every floor plan, looked at from outside the code that made it: the tests hold every building of a city to it, and
    /// tools/floorplan draws the plans and lists what it finds.
    /// </summary>
    public static class FloorPlanFaults
    {
        public static List<string> Of(BuildingSite site, InteriorPlan plan)
        {
            var problems = new List<string>();
            string[] names = { "ground", "typical", "top" };
            FloorPlan[] floors = { plan.Ground, plan.Typical, plan.Top };
            for (int i = 0; i < 3; i++)
            {
                foreach (string problem in OfFloor(site, plan, floors[i], i == 0))
                {
                    problems.Add($"{names[i]}: {problem}");
                }
            }
            // Nothing stands in the stairwell's doorway: across its width, a step outside it, is corridor.
        StairPlan lowest = plan.FloorCount > 0 ? plan.Stairs.Floors[0] : null;
        if (lowest != null)
        {
            Rect b = lowest.Bounds;
            Vector2 middle = lowest.DoorSide == 0 ? new Vector2(b.xMin, b.center.y) : lowest.DoorSide == 1 ? new Vector2(b.xMax, b.center.y)
                : lowest.DoorSide == 2 ? new Vector2(b.center.x, b.yMin) : new Vector2(b.center.x, b.yMax);
            Vector2 outward = lowest.DoorSide == 0 ? new Vector2(-1.0f, 0.0f) : lowest.DoorSide == 1 ? new Vector2(1.0f, 0.0f)
                : lowest.DoorSide == 2 ? new Vector2(0.0f, -1.0f) : new Vector2(0.0f, 1.0f);
            var across = new Vector2(outward.y, outward.x);
            for (int i = 0; i < 3; i++)
            {
                for (int side = -1; side <= 1; side++)
                {
                    Vector2 at = middle + outward * (BuildingStairs.CoreWall + 0.5f) + across * (side * (BuildingStairs.CoreDoor * 0.5f - 0.1f));
                    int room = floors[i].RoomAt(at);
                    if (room < 0 || floors[i].Rooms[room].Type != RoomType.Corridor)
                    {
                        problems.Add($"{names[i]}: the stairwell's doorway opens onto {(room < 0 ? "nothing" : floors[i].Rooms[room].Type.ToString())}");
                    }
                }
            }
        }
        // The stairs climb every storey (the top one's flight goes to the roof, unless the roof is covered).
            for (int f = 0; f < plan.FloorCount; f++)
            {
                bool top = f == plan.FloorCount - 1;
                bool wanted = plan.Typical.Rooms.Exists(r => r.Type == RoomType.Stairwell) && !(top && plan.Stairs.NoRoofStair);
                if (wanted && plan.Stairs.Floors[f] == null) problems.Add($"no flight on storey {f}");
            }
            return problems;
        }

        private static Rect PartAt(PlannedRoom room, Vector2 p)
        {
            for (int i = 0; i < room.Parts; i++)
            {
                Rect a = room.Part(i);
                if (p.x >= a.xMin && p.x <= a.xMax && p.y >= a.yMin && p.y <= a.yMax) return a;
            }
            return room.Area;
        }

        private static IEnumerable<string> OfFloor(BuildingSite site, InteriorPlan plan, FloorPlan floor, bool ground)
        {
            float wall = BuildingInterior.WallThickness;
            float halfX = site.Params.Width * 0.5f, halfZ = site.Params.Depth * 0.5f;
            float hx = halfX - wall, hz = halfZ - wall;
            const float E = 0.003f;

            var parts = new List<(Rect area, int room)>();
            for (int i = 0; i < floor.Rooms.Count; i++)
            {
                for (int p = 0; p < floor.Rooms[i].Parts; p++) parts.Add((floor.Rooms[i].Part(p), i));
            }
            for (int i = 0; i < parts.Count; i++)
            {
                Rect a = parts[i].area;
                RoomType type = floor.Rooms[parts[i].room].Type;
                if (a.xMin < -hx - E || a.xMax > hx + E || a.yMin < -hz - E || a.yMax > hz + E) yield return $"{type} reaches outside the floor";
                float least = type == RoomType.Closet || type == RoomType.Corridor || floor.Rooms[parts[i].room].Parts > 1 ? ApartmentLayout.LeastNook : ApartmentLayout.LeastRoom;
                if (a.width < least || a.height < least) yield return $"{type} only {a.width:0.00} x {a.height:0.00} m";
                for (int j = i + 1; j < parts.Count; j++)
                {
                    Rect b = parts[j].area;
                    float ox = Math.Min(a.xMax, b.xMax) - Math.Max(a.xMin, b.xMin), oz = Math.Min(a.yMax, b.yMax) - Math.Max(a.yMin, b.yMin);
                    if (ox > 0.01f && oz > 0.01f) yield return $"{type} and {floor.Rooms[parts[j].room].Type} overlap by {ox:0.00} x {oz:0.00} m";
                }
            }
            if (!FloorWalls.Reaches(floor)) yield return "a room is not reached from the corridor";
            if (FloorProgrammes.IsHomes(plan.Programme))
            {
                if (floor.Flats.Count == 0 && !ground) yield return "no flat";
            }
            else
            {
                if (floor.Flats.Count > 0) yield return "a flat on an office floor";
                if (!ground && !floor.Rooms.Exists(room => FloorProgrammes.IsWorkRoom(plan.Programme, room.Type))) yield return "no office, or no hall";
            }

            // A doorway is wide enough for a body and joins two rooms.
            foreach (PlannedSpan door in floor.Doors)
            {
                if (door.Length < 1.0f) yield return $"a doorway {door.Length:0.00} m wide";
                float mid = (door.From + door.To) * 0.5f;
                int a = floor.RoomAt(door.AlongX ? new Vector2(mid, door.At - 0.25f) : new Vector2(door.At - 0.25f, mid));
                int b = floor.RoomAt(door.AlongX ? new Vector2(mid, door.At + 0.25f) : new Vector2(door.At + 0.25f, mid));
                if (a < 0 || b < 0 || a == b) yield return "a doorway that does not join two rooms";
                else
                {
                    // Its whole width lies on the wall the two share.
                    Rect ra = PartAt(floor.Rooms[a], door.AlongX ? new Vector2(mid, door.At - 0.25f) : new Vector2(door.At - 0.25f, mid));
                    Rect rb = PartAt(floor.Rooms[b], door.AlongX ? new Vector2(mid, door.At + 0.25f) : new Vector2(door.At + 0.25f, mid));
                    float lo = door.AlongX ? Math.Max(ra.xMin, rb.xMin) : Math.Max(ra.yMin, rb.yMin);
                    float hi = door.AlongX ? Math.Min(ra.xMax, rb.xMax) : Math.Min(ra.yMax, rb.yMax);
                    if (door.From < lo + 0.1f - E || door.To > hi - 0.1f + E)
                        yield return $"a doorway between {floor.Rooms[a].Type} and {floor.Rooms[b].Type} runs past the wall they share ({door.From:0.00}..{door.To:0.00} of {lo:0.00}..{hi:0.00})";
                }
            }

            // No wall ends in a window: where one meets an outer wall it stands on a column line of that wall.
            WindowPlan windows = WindowPlan.For(site);
            float sizeX = site.Params.Width / InteriorPlan.WallLines(windows, site.Params.Width), sizeZ = site.Params.Depth / InteriorPlan.WallLines(windows, site.Params.Depth);
            foreach (PlannedSpan span in floor.Walls)
            {
                float reach = span.AlongX ? hx : hz;
                if (span.From > -reach + E && span.To < reach - E) continue;
                // A wall along x ends on a side wall (whose columns run along z), and is at a z.
                float size = span.AlongX ? sizeZ : sizeX, outer = span.AlongX ? halfZ : halfX;
                float columns = (span.At + outer) / size;
                if (Math.Abs(columns - Math.Round(columns)) * size > 0.03f)
                {
                    float end = span.From <= -reach + E ? span.From + 0.3f : span.To - 0.3f;
                    int a = floor.RoomAt(span.AlongX ? new Vector2(end, span.At - 0.25f) : new Vector2(span.At - 0.25f, end));
                    int b = floor.RoomAt(span.AlongX ? new Vector2(end, span.At + 0.25f) : new Vector2(span.At + 0.25f, end));
                    string Name(int r) => r < 0 ? "nothing" : floor.Rooms[r].Type.ToString();
                    yield return $"a wall between {Name(a)} and {Name(b)} ends in a window";
                }
            }

            if (ground)
            {
                int inside = floor.RoomAt(new Vector2(0.0f, hz - 0.5f));
                if (inside < 0 || floor.Rooms[inside].Type != RoomType.EntranceHall && floor.Rooms[inside].Type != RoomType.Corridor)
                    yield return $"the street door opens into {(inside < 0 ? "nothing" : floor.Rooms[inside].Type.ToString())}";
            }
            float last = float.MinValue;
            foreach (BalconyUnit unit in floor.Balconies)
            {
                if (unit.From < last - E) yield return "two balconies overlap";
                last = unit.To;
                if (unit.HasDoor && unit.DoorTo - unit.DoorFrom < 2.0f) yield return $"a balcony door's stretch is {unit.DoorTo - unit.DoorFrom:0.00} m";
            }
        }
    }
}
