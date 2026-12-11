using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// ONE ROOM OF A FLOOR PLAN AS WHAT GOES IN IT NEEDS IT (its furniture, its light switch): the floor between its walls, which stretches of
    /// each of its four sides are solid wall (and whether that side is an outer wall, with the windows), and the floor that is kept clear
    /// inside every way in or out. Its main rectangle only: a leg of an L is a way through, or a nook.
    ///
    /// Sides are numbered <see cref="Back"/>, <see cref="Front"/>, <see cref="Left"/>, <see cref="Right"/>; a place on one is so many metres
    /// along it, x for the back and the front, z for the left and the right.
    /// </summary>
    public sealed class RoomShell
    {
        /// <summary>The side at the least z (toward the building's back), the most z, the least x and the most x.</summary>
        public const int Back = 0, Front = 1, Left = 2, Right = 3;

        /// <summary>How far in from a doorway the floor is kept clear, from an open side, and from a door in an outer wall, metres.</summary>
        public const float DoorClear = 1.15f, OpenClear = 0.9f, OuterDoorClear = 1.3f;

        /// <summary>What the floor kept clear inside a doorway has to spare past the door's open leaf.</summary>
        public const float LeafClear = 0.05f;

        /// <summary>The floor in front of a stairwell's doorway kept clear in the corridor it opens onto (BuildingStairs.DoorLobby).</summary>
        public const float StairClear = BuildingStairs.DoorLobby;

        /// <summary>How far past each jamb a doorway's clear floor reaches.</summary>
        private const float BesideDoor = 0.12f;

        public BuildingSite Site;
        public int Floor, Index;
        public RoomType Type;
        public int Flat;

        /// <summary>The floor between its walls, in the building's frame.</summary>
        public Rect Inside;

        /// <summary>All of its floor: <see cref="Inside"/>, then each leg of it between its own walls (reaching into what it opens off).</summary>
        public readonly List<Rect> Floors = new List<Rect>();

        /// <summary>The solid stretches of each side (from, to), in order along it.</summary>
        public readonly List<Vector2>[] Walls = { new List<Vector2>(), new List<Vector2>(), new List<Vector2>(), new List<Vector2>() };

        /// <summary>The side is one of the building's outer walls.</summary>
        public readonly bool[] Outer = new bool[4];

        /// <summary>The floor kept clear: inside its doorways, its open sides, where a leg of it begins.</summary>
        public readonly List<Rect> KeepClear = new List<Rect>();

        /// <summary>
        /// The doorway the room is entered by (RoomEntrances: the one on the way from the street door, the stairs or the lift; its first
        /// where nothing leads to it), for the switch beside it: the side it is in and where along it. Side -1: it has none.
        /// </summary>
        public int DoorSide = -1;
        public float DoorFrom, DoorTo;

        /// <summary>The middle of the way in, where the plan found one (it may be in a leg of the room, on none of its four sides).</summary>
        private Vector2? _wayIn;

        /// <summary>
        /// Its light switch: whether it has a wall to carry one, where the plate is on that wall's face and the way it faces (into the
        /// room), in the building's frame.
        /// </summary>
        public bool HasSwitch;
        public Vector2 SwitchAt, SwitchInto;

        public float FloorY, CeilingY;

        public static bool AlongX(int side) => side < 2;

        /// <summary>Where a side's line is: its z (back, front) or its x (left, right).</summary>
        public float LineOf(int side) => side == Back ? Inside.yMin : side == Front ? Inside.yMax : side == Left ? Inside.xMin : Inside.xMax;

        /// <summary>From where to where a side runs along itself.</summary>
        public Vector2 RangeOf(int side) => AlongX(side) ? new Vector2(Inside.xMin, Inside.xMax) : new Vector2(Inside.yMin, Inside.yMax);

        /// <summary>How far the room reaches away from a side.</summary>
        public float DepthFrom(int side) => AlongX(side) ? Inside.height : Inside.width;

        /// <summary>The point on a side <paramref name="along"/> it, <paramref name="into"/> metres into the room.</summary>
        public Vector2 PointOn(int side, float along, float into = 0.0f)
        {
            switch (side)
            {
                case Back: return new Vector2(along, Inside.yMin + into);
                case Front: return new Vector2(along, Inside.yMax - into);
                case Left: return new Vector2(Inside.xMin + into, along);
                default: return new Vector2(Inside.xMax - into, along);
            }
        }

        /// <summary>The way something with its back to a side faces, as a yaw in the building's frame (PlacedFurniture's).</summary>
        public static float YawFrom(int side) => side == Back ? 0.0f : side == Front ? 180.0f : side == Left ? 90.0f : -90.0f;

        /// <summary>Into the room from a side.</summary>
        public static Vector2 Inward(int side) =>
            side == Back ? new Vector2(0.0f, 1.0f) : side == Front ? new Vector2(0.0f, -1.0f) : side == Left ? new Vector2(1.0f, 0.0f) : new Vector2(-1.0f, 0.0f);

        public static int Opposite(int side) => side ^ 1;

        /// <summary>The floor from a stretch of a side <paramref name="depth"/> metres into the room.</summary>
        public Rect Into(int side, float from, float to, float depth)
        {
            switch (side)
            {
                case Back: return Rect.MinMaxRect(from, Inside.yMin, to, Inside.yMin + depth);
                case Front: return Rect.MinMaxRect(from, Inside.yMax - depth, to, Inside.yMax);
                case Left: return Rect.MinMaxRect(Inside.xMin, from, Inside.xMin + depth, to);
                default: return Rect.MinMaxRect(Inside.xMax - depth, from, Inside.xMax, to);
            }
        }

        /// <summary>Room <paramref name="index"/> of storey <paramref name="floor"/> of a building with a floor plan.</summary>
        public static RoomShell Of(BuildingSite site, InteriorPlan interior, int floor, int index)
        {
            FloorPlan plan = interior.Floor(floor);
            PlannedRoom room = plan.Rooms[index];
            Rect area = room.Area;
            float hx = site.Params.Width * 0.5f - BuildingInterior.WallThickness, hz = site.Params.Depth * 0.5f - BuildingInterior.WallThickness;
            var shell = new RoomShell
            {
                Site = site, Floor = floor, Index = index, Type = room.Type, Flat = room.Flat,
                FloorY = site.BaseHeight + floor * interior.Storey,
                CeilingY = site.BaseHeight + BuildingInterior.FloorTop(floor, interior.FloorCount, site.Params.Height, interior.Storey) - BuildingInterior.SlabThickness,
            };
            float[] lines = { area.yMin, area.yMax, area.xMin, area.xMax };
            var inset = new float[4];
            for (int side = 0; side < 4; side++)
            {
                shell.Outer[side] = Mathf.Abs(lines[side]) >= (AlongX(side) ? hz : hx) - 0.01f;
                inset[side] = shell.Outer[side] ? Hair : FloorPlan.WallThickness * 0.5f + Hair;
            }
            shell.Inside = Rect.MinMaxRect(area.xMin + inset[Left], area.yMin + inset[Back], area.xMax - inset[Right], area.yMax - inset[Front]);
            shell.Floors.Add(shell.Inside);
            for (int part = 1; part < room.Parts; part++)
            {
                shell.Floors.Add(LegFloor(room, part, hx, hz));
            }

            for (int side = 0; side < 4; side++)
            {
                bool alongX = AlongX(side);
                Vector2 range = shell.RangeOf(side);
                List<Vector2> walls = shell.Walls[side];
                if (shell.Outer[side])
                {
                    walls.Add(range);
                }
                else
                {
                    foreach (PlannedSpan wall in plan.Walls)
                    {
                        if (wall.AlongX == alongX && Mathf.Abs(wall.At - lines[side]) < 0.005f)
                        {
                            float from = Mathf.Max(wall.From, range.x), to = Mathf.Min(wall.To, range.y);
                            if (to - from > 0.05f)
                            {
                                walls.Add(new Vector2(from, to));
                            }
                        }
                    }
                    walls.Sort((p, q) => p.x.CompareTo(q.x));
                }

                // The ways in and out along this side: doorways, sides with no wall.
                foreach (PlannedSpan door in plan.Doors)
                {
                    if (shell.Meets(side, lines[side], door, out float from, out float to))
                    {
                        // The lift's doors want more room in front of them than a room's.
                        bool lift = plan.LiftDoor >= 0 && plan.Doors[plan.LiftDoor].At == door.At && plan.Doors[plan.LiftDoor].From == door.From;
                        // (As deep as the door's own leaf is wide: it swings in over this floor.)
                        shell.KeepClear.Add(shell.Into(side, from - BesideDoor, to + BesideDoor, lift ? StairClear : Mathf.Max(DoorClear, door.Length + LeafClear)));
                        if (shell.DoorSide < 0 && !lift)
                        {
                            shell.DoorSide = side;
                            shell.DoorFrom = from;
                            shell.DoorTo = to;
                        }
                    }
                }
                foreach (PlannedSpan open in plan.Open)
                {
                    if (shell.Meets(side, lines[side], open, out float from, out float to))
                    {
                        shell.KeepClear.Add(shell.Into(side, from, to, OpenClear));
                    }
                }
            }

            // Where a leg of the room begins, and where a stairwell stands against it (its doorway is the stair's own, in the middle of
            // that side of the shaft).
            for (int part = 1; part < room.Parts; part++)
            {
                shell.ClearBeside(area, room.Part(part), OpenClear);
            }
            foreach (PlannedRoom other in plan.Rooms)
            {
                if (other.Type == RoomType.Stairwell)
                {
                    shell.ClearBeside(area, other.Area, StairClear);
                }
            }

            // The doors in the outer walls: a flat's onto its balcony, and on the ground floor the street door.
            if (shell.Outer[Back] && lines[Back] < 0.0f)
            {
                var doors = new List<BalconyDoor>();
                BalconyDoors.For(site, WindowPlan.For(site), doors);
                foreach (BalconyDoor door in doors)
                {
                    if (door.Row == floor * BuildingInterior.StoreyHeightRows && door.U1 > shell.Inside.xMin && door.U0 < shell.Inside.xMax)
                    {
                        shell.CutOuterDoor(Back, door.U0, door.U1);
                    }
                }
            }
            if (floor == 0 && shell.Outer[Front] && lines[Front] > 0.0f)
            {
                float half = BuildingInterior.EntranceWidth(site) * 0.5f;
                if (half > shell.Inside.xMin && -half < shell.Inside.xMax)
                {
                    shell.CutOuterDoor(Front, -half, half);
                }
            }
            // The way in, where the plan's walk from the street door and the stairs found one: the switch goes beside that, not beside
            // whichever doorway came first.
            PlannedSpan way = RoomEntrances.For(site, interior, floor)[index];
            if (way.Length > 0.0f)
            {
                float middle = (way.From + way.To) * 0.5f;
                shell._wayIn = way.AlongX ? new Vector2(middle, way.At) : new Vector2(way.At, middle);
                shell.DoorSide = -1;
                for (int side = 0; side < 4; side++)
                {
                    if (shell.Meets(side, lines[side], way, out float from, out float to))
                    {
                        shell.DoorSide = side;
                        shell.DoorFrom = from;
                        shell.DoorTo = to;
                        break;
                    }
                }
            }
            shell.PlaceSwitch(plan, room, area, way, hx, hz);
            return shell;
        }

        /// <summary>
        /// A leg's floor between its walls: in from each side by the wall there, except where another part of the same room lies along
        /// that side, where it reaches as far into that part as the part's own floor begins (so the two floors meet).
        /// </summary>
        private static Rect LegFloor(PlannedRoom room, int part, float hx, float hz)
        {
            Rect leg = room.Part(part);
            float inner = FloorPlan.WallThickness * 0.5f + Hair;
            float Side(float line, bool alongX, float from, float to, float outward)
            {
                for (int other = 0; other < room.Parts; other++)
                {
                    Rect o = room.Part(other);
                    float oFrom = alongX ? o.xMin : o.yMin, oTo = alongX ? o.xMax : o.yMax;
                    float oNear = outward < 0.0f ? (alongX ? o.yMax : o.xMax) : (alongX ? o.yMin : o.xMin);
                    if (other != part && Mathf.Abs(oNear - line) < 0.01f && Mathf.Min(to, oTo) - Mathf.Max(from, oFrom) > 0.3f)
                    {
                        return line + outward * inner;
                    }
                }
                bool outer = Mathf.Abs(line) >= (alongX ? hz : hx) - 0.01f;
                return line - outward * (outer ? Hair : inner);
            }
            return Rect.MinMaxRect(
                Side(leg.xMin, false, leg.yMin, leg.yMax, -1.0f), Side(leg.yMin, true, leg.xMin, leg.xMax, -1.0f),
                Side(leg.xMax, false, leg.yMin, leg.yMax, 1.0f), Side(leg.yMax, true, leg.xMin, leg.xMax, 1.0f));
        }

        /// <summary>Whether a point is on the room's floor.</summary>
        public bool Contains(Vector2 point)
        {
            foreach (Rect floor in Floors)
            {
                if (floor.Contains(point))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether a rectangle (its middle and how far it reaches each way) lies wholly on the room's floor, give or take <paramref name="slack"/>.</summary>
        public bool Holds(Vector2 middle, Vector2 reach, float slack)
        {
            float covered = 0.0f;
            foreach (Rect floor in Floors)
            {
                float w = Mathf.Min(middle.x + reach.x, floor.xMax + slack) - Mathf.Max(middle.x - reach.x, floor.xMin - slack);
                float d = Mathf.Min(middle.y + reach.y, floor.yMax + slack) - Mathf.Max(middle.y - reach.y, floor.yMin - slack);
                if (w > 0.0f && d > 0.0f)
                {
                    covered += w * d;
                }
            }
            return covered >= 4.0f * reach.x * reach.y * 0.999f;
        }

        /// <summary>How far past a doorway's jamb the switch is, how much wall it wants either side of it, and the floor kept clear under it.</summary>
        private const float SwitchBesideDoor = 0.45f, SwitchWall = 0.2f, SwitchClearAlong = 0.3f, SwitchClearDepth = 0.45f;

        /// <summary>
        /// The switch goes beside the doorway the room is entered by, past either jamb: on the room's own side, on the wall of a stair or
        /// lift shaft that side stands against, or on the leg of the room the doorway opens into. Where there is no wall for it there (an
        /// open side, a doorway between two others) it goes on the inner wall nearest that way in. Nothing stands in front of it.
        /// </summary>
        private void PlaceSwitch(FloorPlan plan, PlannedRoom room, Rect area, PlannedSpan way, float hx, float hz)
        {
            if (DoorSide >= 0)
            {
                float past = DoorTo + SwitchBesideDoor, before = DoorFrom - SwitchBesideDoor;
                if (IsWall(DoorSide, past) || IsShaftWall(plan, area, DoorSide, past))
                {
                    SetSwitch(PointOn(DoorSide, past), Inward(DoorSide));
                }
                else if (IsWall(DoorSide, before) || IsShaftWall(plan, area, DoorSide, before))
                {
                    SetSwitch(PointOn(DoorSide, before), Inward(DoorSide));
                }
            }
            else if (way.Length > 0.0f)
            {
                PlaceSwitchOnALeg(plan, room, way, hx, hz);
            }
            if (!HasSwitch)
            {
                Vector2 near = _wayIn ?? (KeepClear.Count > 0 ? KeepClear[0].center : Inside.center);
                float best = float.MaxValue;
                for (int side = 0; side < 4; side++)
                {
                    foreach (Vector2 stretch in Walls[side])
                    {
                        if (stretch.y - stretch.x < 2.0f * SwitchWall + 0.1f)
                        {
                            continue;
                        }
                        float along = Mathf.Clamp(AlongX(side) ? near.x : near.y, stretch.x + SwitchWall, stretch.y - SwitchWall);
                        // An outer wall is mostly window: only where the room has no other.
                        float far = (PointOn(side, along) - near).sqrMagnitude + (Outer[side] ? 1.0e6f : 0.0f);
                        if (far < best)
                        {
                            best = far;
                            SetSwitch(PointOn(side, along), Inward(side));
                        }
                    }
                }
            }
            if (HasSwitch)
            {
                Vector2 across = new Vector2(SwitchInto.y, SwitchInto.x) * SwitchClearAlong, deep = SwitchInto * SwitchClearDepth;
                Vector2 a = SwitchAt - across, b = SwitchAt + across + deep;
                Rect clear = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                // (Only on the room's main floor, which is what gets furnished: a switch in a leg has the leg's own clear floor.)
                if (clear.Overlaps(Inside))
                {
                    KeepClear.Add(clear);
                }
            }
        }

        private void SetSwitch(Vector2 at, Vector2 into)
        {
            HasSwitch = true;
            SwitchAt = at;
            SwitchInto = into;
        }

        /// <summary>
        /// Whether a side of the room stands against the wall of a stair or lift shaft at a place along it, clear of the lift's doors: the
        /// shaft's walls are its own (BuildingStairs, Lifts), not the plan's, and as good a wall for a switch as any.
        /// </summary>
        private bool IsShaftWall(FloorPlan plan, Rect area, int side, float along)
        {
            float line = side == Back ? area.yMin : side == Front ? area.yMax : side == Left ? area.xMin : area.xMax;
            bool alongX = AlongX(side);
            Vector2 range = RangeOf(side);
            if (along < range.x + SwitchWall || along > range.y - SwitchWall)
            {
                return false;   // past the room's own corner: the shaft there stands against the next room
            }
            if (plan.LiftDoor >= 0 && plan.LiftDoor < plan.Doors.Count)
            {
                PlannedSpan lift = plan.Doors[plan.LiftDoor];
                if (lift.AlongX == alongX && Mathf.Abs(lift.At - line) < 0.005f && along > lift.From - SwitchBesideDoor && along < lift.To + SwitchBesideDoor)
                {
                    return false;
                }
            }
            foreach (PlannedRoom other in plan.Rooms)
            {
                if (other.Type != RoomType.Stairwell && other.Type != RoomType.LiftShaft)
                {
                    continue;
                }
                Rect o = other.Area;
                float facing = side == Back ? o.yMax : side == Front ? o.yMin : side == Left ? o.xMax : o.xMin;
                float from = alongX ? o.xMin : o.yMin, to = alongX ? o.xMax : o.yMax;
                if (Mathf.Abs(facing - line) < 0.01f && along >= from + SwitchWall && along <= to - SwitchWall)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The switch beside a way in that opens into a leg of the room (an L's arm, the passage past a closet), on the leg's own wall.</summary>
        private void PlaceSwitchOnALeg(FloorPlan plan, PlannedRoom room, PlannedSpan way, float hx, float hz)
        {
            // An outer wall is mostly window.
            if (Mathf.Abs(way.At) >= (way.AlongX ? hz : hx) - 0.01f)
            {
                return;
            }
            for (int part = 1; part < room.Parts && !HasSwitch; part++)
            {
                Rect leg = room.Part(part), floor = Floors[part];
                float low = way.AlongX ? leg.yMin : leg.xMin, high = way.AlongX ? leg.yMax : leg.xMax;
                float from = way.AlongX ? leg.xMin : leg.yMin, to = way.AlongX ? leg.xMax : leg.yMax;
                bool onLow = Mathf.Abs(way.At - low) < 0.01f;
                if ((!onLow && Mathf.Abs(way.At - high) >= 0.01f) || way.To < from + 0.3f || way.From > to - 0.3f)
                {
                    continue;
                }
                float floorFrom = way.AlongX ? floor.xMin : floor.yMin, floorTo = way.AlongX ? floor.xMax : floor.yMax;
                float face = way.AlongX ? (onLow ? floor.yMin : floor.yMax) : (onLow ? floor.xMin : floor.xMax);
                for (int end = 0; end < 2 && !HasSwitch; end++)
                {
                    float along = end == 0 ? way.To + SwitchBesideDoor : way.From - SwitchBesideDoor;
                    if (along - SwitchWall < floorFrom || along + SwitchWall > floorTo)
                    {
                        continue;
                    }
                    foreach (PlannedSpan wall in plan.Walls)
                    {
                        if (wall.AlongX == way.AlongX && Mathf.Abs(wall.At - way.At) < 0.005f && along - SwitchWall >= wall.From && along + SwitchWall <= wall.To)
                        {
                            SetSwitch(way.AlongX ? new Vector2(along, face) : new Vector2(face, along),
                                way.AlongX ? new Vector2(0.0f, onLow ? 1.0f : -1.0f) : new Vector2(onLow ? 1.0f : -1.0f, 0.0f));
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>Whether a side is solid wall at a place along it, with room for a switch plate.</summary>
        private bool IsWall(int side, float along)
        {
            foreach (Vector2 stretch in Walls[side])
            {
                if (along >= stretch.x + SwitchWall && along <= stretch.y - SwitchWall)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A hair off a wall's face, so nothing stands in its paint.</summary>
        private const float Hair = 0.02f;

        /// <summary>Whether a stretch of a floor plan's line lies along this side, and from where to where along it.</summary>
        private bool Meets(int side, float line, PlannedSpan span, out float from, out float to)
        {
            Vector2 range = RangeOf(side);
            from = Mathf.Max(span.From, range.x);
            to = Mathf.Min(span.To, range.y);
            return span.AlongX == AlongX(side) && Mathf.Abs(span.At - line) < 0.005f && to - from > 0.3f;
        }

        /// <summary>Keeps the floor clear along whatever stretch of the room's sides another rectangle shares with it.</summary>
        private void ClearBeside(Rect area, Rect other, float depth)
        {
            const float Touch = 0.01f;
            float x0 = Mathf.Max(area.xMin, other.xMin), x1 = Mathf.Min(area.xMax, other.xMax);
            float z0 = Mathf.Max(area.yMin, other.yMin), z1 = Mathf.Min(area.yMax, other.yMax);
            if (x1 - x0 > 0.3f && Mathf.Abs(other.yMax - area.yMin) < Touch) KeepClear.Add(Into(Back, x0, x1, depth));
            else if (x1 - x0 > 0.3f && Mathf.Abs(other.yMin - area.yMax) < Touch) KeepClear.Add(Into(Front, x0, x1, depth));
            else if (z1 - z0 > 0.3f && Mathf.Abs(other.xMax - area.xMin) < Touch) KeepClear.Add(Into(Left, z0, z1, depth));
            else if (z1 - z0 > 0.3f && Mathf.Abs(other.xMin - area.xMax) < Touch) KeepClear.Add(Into(Right, z0, z1, depth));
        }

        /// <summary>A door in an outer wall: no wall there to stand anything against, and the floor inside it kept clear.</summary>
        private void CutOuterDoor(int side, float from, float to)
        {
            Cut(Walls[side], from - 0.2f, to + 0.2f);
            KeepClear.Add(Into(side, from - BesideDoor, to + BesideDoor, OuterDoorClear));
        }

        /// <summary>Takes <paramref name="from"/> .. <paramref name="to"/> out of a side's stretches.</summary>
        public static void Cut(List<Vector2> stretches, float from, float to)
        {
            for (int i = stretches.Count - 1; i >= 0; i--)
            {
                Vector2 s = stretches[i];
                if (to <= s.x || from >= s.y)
                {
                    continue;
                }
                stretches.RemoveAt(i);
                if (to < s.y)
                {
                    stretches.Insert(i, new Vector2(to, s.y));
                }
                if (from > s.x)
                {
                    stretches.Insert(i, new Vector2(s.x, from));
                }
            }
        }
    }
}
