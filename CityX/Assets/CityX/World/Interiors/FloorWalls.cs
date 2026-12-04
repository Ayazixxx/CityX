using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// The walls of a floor, from its rooms: a room is made of rectangles, so a wall stands along every side of every one of them, except along
    /// the building's own outer walls, between two rectangles of one room, where a doorway or an open side was asked for, and round a
    /// stairwell (which brings its own). Also which rooms those openings join, and whether the whole floor is walked to from its corridor.
    /// </summary>
    public static class FloorWalls
    {
        /// <summary>Shorter than this a stretch of wall is not built (two lines meeting a hair apart).</summary>
        private const float Sliver = 0.05f;

        /// <summary>The narrowest doorway a body goes through.</summary>
        public const float NarrowestDoor = 1.0f;

        /// <summary>
        /// Fills <paramref name="plan"/>'s walls, doorways and links. <paramref name="doors"/>: the stretches asked to be doorways;
        /// <paramref name="open"/>: those with no wall at all; <paramref name="selfWalled"/>: those something else builds.
        /// <paramref name="hx"/>, <paramref name="hz"/>: the floor's half extents inside the outer walls.
        /// </summary>
        public static void Build(FloorPlan plan, List<PlannedSpan> doors, List<PlannedSpan> open, List<PlannedSpan> selfWalled, float hx, float hz)
        {
            // Every side of every rectangle, line by line; and no wall where two rectangles of one room meet.
            var lines = new Dictionary<long, List<Vector2>>();
            var within = new List<PlannedSpan>();
            foreach (PlannedRoom room in plan.Rooms)
            {
                for (int i = 0; i < room.Parts; i++)
                {
                    Rect a = room.Part(i);
                    AddSide(lines, true, a.yMin, a.xMin, a.xMax, hz);
                    AddSide(lines, true, a.yMax, a.xMin, a.xMax, hz);
                    AddSide(lines, false, a.xMin, a.yMin, a.yMax, hx);
                    AddSide(lines, false, a.xMax, a.yMin, a.yMax, hx);
                    for (int j = i + 1; j < room.Parts; j++)
                    {
                        Shared(a, room.Part(j), within);
                    }
                }
            }
            foreach (KeyValuePair<long, List<Vector2>> line in lines)
            {
                bool alongX = (line.Key & 1L) != 0L;
                float at = (line.Key >> 1) / 1000.0f;
                List<Vector2> stretches = Merge(line.Value);
                var whole = new List<Vector2>(stretches);
                Cut(stretches, doors, alongX, at);
                Cut(stretches, open, alongX, at);
                Cut(stretches, within, alongX, at);
                Cut(stretches, selfWalled, alongX, at);
                foreach (Vector2 stretch in stretches)
                {
                    if (stretch.y - stretch.x < Sliver)
                    {
                        continue;
                    }
                    // Where it ends because its line does (a corner, a wall across its end, an outer wall), it runs on half a wall's
                    // thickness to close the corner; where it was cut (a doorway's jamb), it ends there.
                    float from = stretch.x, to = stretch.y;
                    foreach (Vector2 uncut in whole)
                    {
                        if (uncut.x == from)
                        {
                            from -= FloorPlan.WallThickness * 0.5f;
                        }
                        if (uncut.y == to)
                        {
                            to += FloorPlan.WallThickness * 0.5f;
                        }
                    }
                    plan.Walls.Add(new PlannedSpan(alongX, at, from, to));
                }
            }
            plan.Doors.AddRange(doors);
            plan.Open.AddRange(open);

            for (int i = 0; i < doors.Count; i++)
            {
                Link(plan, doors[i]);
                Sides(plan, doors[i], out int one, out int other);
                if (one >= 0 && plan.Rooms[one].Type == RoomType.LiftShaft || other >= 0 && plan.Rooms[other].Type == RoomType.LiftShaft)
                {
                    plan.LiftDoor = i;
                }
            }
            foreach (PlannedSpan gap in open)
            {
                Link(plan, gap);
            }
        }

        /// <summary>The stretch of line two rectangles share, if they touch along one.</summary>
        private static void Shared(Rect a, Rect b, List<PlannedSpan> into)
        {
            const float Touch = 0.002f;
            float x0 = Mathf.Max(a.xMin, b.xMin), x1 = Mathf.Min(a.xMax, b.xMax);
            float z0 = Mathf.Max(a.yMin, b.yMin), z1 = Mathf.Min(a.yMax, b.yMax);
            if (x1 - x0 > Touch && Mathf.Abs(z1 - z0) <= Touch)
            {
                into.Add(new PlannedSpan(true, Mathf.Abs(a.yMax - b.yMin) <= Touch ? a.yMax : a.yMin, x0, x1));
            }
            else if (z1 - z0 > Touch && Mathf.Abs(x1 - x0) <= Touch)
            {
                into.Add(new PlannedSpan(false, Mathf.Abs(a.xMax - b.xMin) <= Touch ? a.xMax : a.xMin, z0, z1));
            }
        }

        private static long Key(bool alongX, float at) => ((long)Mathf.RoundToInt(at * 1000.0f) << 1) | (alongX ? 1L : 0L);

        private static void AddSide(Dictionary<long, List<Vector2>> lines, bool alongX, float at, float from, float to, float outer)
        {
            if (Mathf.Abs(at) >= outer - 0.002f)
            {
                return;   // along an outer wall
            }
            long key = Key(alongX, at);
            if (!lines.TryGetValue(key, out List<Vector2> stretches))
            {
                lines[key] = stretches = new List<Vector2>();
            }
            stretches.Add(new Vector2(from, to));
        }

        /// <summary>The stretches as one list with none overlapping or touching.</summary>
        private static List<Vector2> Merge(List<Vector2> stretches)
        {
            stretches.Sort((p, q) => p.x.CompareTo(q.x));
            var merged = new List<Vector2>(stretches.Count);
            foreach (Vector2 s in stretches)
            {
                int last = merged.Count - 1;
                if (last >= 0 && s.x <= merged[last].y + 0.001f)
                {
                    merged[last] = new Vector2(merged[last].x, Mathf.Max(merged[last].y, s.y));
                }
                else
                {
                    merged.Add(s);
                }
            }
            return merged;
        }

        /// <summary>Takes out of <paramref name="stretches"/> whatever of <paramref name="gaps"/> lies on the same line.</summary>
        private static void Cut(List<Vector2> stretches, List<PlannedSpan> gaps, bool alongX, float at)
        {
            long key = Key(alongX, at);
            foreach (PlannedSpan gap in gaps)
            {
                if (Key(gap.AlongX, gap.At) != key)
                {
                    continue;
                }
                for (int i = stretches.Count - 1; i >= 0; i--)
                {
                    Vector2 s = stretches[i];
                    if (gap.To <= s.x || gap.From >= s.y)
                    {
                        continue;
                    }
                    stretches.RemoveAt(i);
                    if (gap.To < s.y)
                    {
                        stretches.Insert(i, new Vector2(gap.To, s.y));
                    }
                    if (gap.From > s.x)
                    {
                        stretches.Insert(i, new Vector2(s.x, gap.From));
                    }
                }
            }
        }

        /// <summary>The rooms either side of an opening's middle, or -1 for no room there.</summary>
        public static void Sides(FloorPlan plan, PlannedSpan opening, out int one, out int other)
        {
            float mid = (opening.From + opening.To) * 0.5f;
            const float Step = 0.25f;
            one = plan.RoomAt(opening.AlongX ? new Vector2(mid, opening.At - Step) : new Vector2(opening.At - Step, mid));
            other = plan.RoomAt(opening.AlongX ? new Vector2(mid, opening.At + Step) : new Vector2(opening.At + Step, mid));
        }

        private static void Link(FloorPlan plan, PlannedSpan opening)
        {
            Sides(plan, opening, out int a, out int b);
            if (a >= 0 && b >= 0 && a != b)
            {
                plan.Links.Add(new Vector2Int(a, b));
            }
        }

        /// <summary>
        /// Whether every room a body walks in (all but the lift shaft) is reached from the floor's first corridor through its doorways and
        /// open sides, and every doorway is wide enough to walk through and joins two rooms.
        /// </summary>
        public static bool Reaches(FloorPlan plan)
        {
            foreach (PlannedSpan door in plan.Doors)
            {
                Sides(plan, door, out int a, out int b);
                if (door.Length < NarrowestDoor || a < 0 || b < 0 || a == b)
                {
                    return false;
                }
            }
            int start = -1;
            for (int i = 0; i < plan.Rooms.Count && start < 0; i++)
            {
                if (plan.Rooms[i].Type == RoomType.Corridor)
                {
                    start = i;
                }
            }
            if (start < 0)
            {
                return false;
            }
            var reached = new bool[plan.Rooms.Count];
            var queue = new Queue<int>();
            reached[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                foreach (Vector2Int link in plan.Links)
                {
                    int next = link.x == room ? link.y : link.y == room ? link.x : -1;
                    if (next >= 0 && !reached[next] && plan.Rooms[next].Type != RoomType.LiftShaft)
                    {
                        reached[next] = true;
                        queue.Enqueue(next);
                    }
                }
            }
            for (int i = 0; i < plan.Rooms.Count; i++)
            {
                if (!reached[i] && plan.Rooms[i].Type != RoomType.LiftShaft)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// The balconies along the back wall (z = -<paramref name="hz"/>): one for each flat with a room against that wall, as wide as those
        /// rooms together, its door in the stretch of the best of them to walk out of (the living room, else a bedroom, else the kitchen).
        /// </summary>
        public static void Balconies(FloorPlan plan, float hz)
        {
            for (int flat = 0; flat < plan.Flats.Count; flat++)
            {
                float from = float.MaxValue, to = float.MinValue, doorFrom = 0.0f, doorTo = 0.0f;
                int best = 0;
                foreach (PlannedRoom room in plan.Rooms)
                {
                    if (room.Flat != flat)
                    {
                        continue;
                    }
                    int worth = room.Type == RoomType.LivingRoom ? 3 : room.Type == RoomType.Bedroom ? 2 : room.Type == RoomType.Kitchen ? 1 : 0;
                    for (int i = 0; i < room.Parts; i++)
                    {
                        Rect part = room.Part(i);
                        if (part.yMin > -hz + 0.002f)
                        {
                            continue;
                        }
                        from = Mathf.Min(from, part.xMin);
                        to = Mathf.Max(to, part.xMax);
                        if (worth > best || worth == best && worth > 0 && part.width > doorTo - doorFrom)
                        {
                            best = worth;
                            doorFrom = part.xMin;
                            doorTo = part.xMax;
                        }
                    }
                }
                if (to > from)
                {
                    plan.Balconies.Add(new BalconyUnit(from, to, doorFrom, doorTo, flat));
                }
            }
            plan.Balconies.Sort((p, q) => p.From.CompareTo(q.From));
        }
    }
}
