using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// In a building with a floor plan (InteriorPlan) a home is a WHOLE FLAT: all of its rooms go by the number of its first (its hall), a bed
    /// anywhere in it makes all of it somebody's, and furniture stands in any of its rooms. A room everybody shares (a corridor, the entrance
    /// hall, a mail room, a store) holds what is found in it and is nobody's to claim. A stairwell and a lift's shaft hold nothing.
    /// </summary>
    public sealed partial class HomeRoom
    {
        /// <summary>The rooms it is made of, in a building with a floor plan; null for a corner room.</summary>
        public List<RoomShell> Rooms;

        /// <summary>The building's floor plan, where it has one.</summary>
        public InteriorPlan Interior;

        /// <summary>Somebody can make it theirs: a corner room, a flat. Not a corridor.</summary>
        public bool Claimable = true;

        /// <summary>What was found in it, once worked out (FoundFurniture.In).</summary>
        internal List<PlacedFurniture> Found;

        private const int KeptLimit = 1024;

        private static readonly Dictionary<(InteriorPlan, int, int), HomeRoom> Kept = new Dictionary<(InteriorPlan, int, int), HomeRoom>();

        /// <summary>Whether a room of a floor plan holds furniture at all.</summary>
        public static bool Furnished(RoomType type) => type != RoomType.Stairwell && type != RoomType.LiftShaft;

        /// <summary>The number the place a storey's room <paramref name="index"/> belongs to goes by: its flat's first room, or its own.</summary>
        public static int NumberOf(FloorPlan plan, int index)
        {
            int flat = plan.Rooms[index].Flat;
            return InteriorPlan.RoomNumber(flat >= 0 ? plan.Flats[flat].FirstRoom : index);
        }

        /// <summary>
        /// The flat, or the shared room, that goes by <paramref name="number"/> on a storey of a building with a floor plan; null for any
        /// other number (a room of a flat that is not its first, a stairwell).
        /// </summary>
        public static HomeRoom Of(in BuildingSite site, int floor, int number)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            int index = number - InteriorPlan.FirstRoomNumber;
            if (interior == null || floor < 0 || floor >= interior.FloorCount || index < 0)
            {
                return null;
            }
            FloorPlan plan = interior.Floor(floor);
            if (index >= plan.Rooms.Count || !Furnished(plan.Rooms[index].Type) || NumberOf(plan, index) != number)
            {
                return null;
            }
            var key = (interior, floor, number);
            lock (Kept)
            {
                if (Kept.TryGetValue(key, out HomeRoom known))
                {
                    return known;
                }
            }
            int flat = plan.Rooms[index].Flat;
            int count = flat >= 0 ? plan.Flats[flat].RoomCount : 1;
            var home = new HomeRoom
            {
                Site = site, Key = new RoomKey(site.Id, floor, number), Interior = interior, Rooms = new List<RoomShell>(count), Claimable = flat >= 0,
            };
            for (int i = 0; i < count; i++)
            {
                home.Rooms.Add(RoomShell.Of(site, interior, floor, index + i));
            }
            // (A room the flat was given later, behind the stairwell or the lift, is not among those: ApartmentLayout.LayRemainders.)
            for (int i = 0; flat >= 0 && i < plan.Rooms.Count; i++)
            {
                if (plan.Rooms[i].Flat == flat && (i < index || i >= index + count))
                {
                    home.Rooms.Add(RoomShell.Of(site, interior, floor, i));
                }
            }
            RoomShell first = home.Rooms[0];
            home.FloorY = first.FloorY;
            home.CeilingY = first.CeilingY;
            Rect all = first.Inside;
            foreach (RoomShell room in home.Rooms)
            {
                foreach (Rect part in room.Floors)
                {
                    all = Rect.MinMaxRect(Mathf.Min(all.xMin, part.xMin), Mathf.Min(all.yMin, part.yMin), Mathf.Max(all.xMax, part.xMax), Mathf.Max(all.yMax, part.yMax));
                }
            }
            home.Inside = all;
            home.Doorway = first.KeepClear.Count > 0 ? first.KeepClear[0] : new Rect(first.Inside.center, Vector2.zero);
            lock (Kept)
            {
                if (Kept.Count >= KeptLimit)
                {
                    Kept.Clear();
                }
                Kept[key] = home;
            }
            return home;
        }

        /// <summary>Every flat and shared room of a storey, in the order of their first rooms.</summary>
        public static void OnStorey(in BuildingSite site, int floor, List<HomeRoom> into)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            if (interior == null || floor < 0 || floor >= interior.FloorCount)
            {
                return;
            }
            FloorPlan plan = interior.Floor(floor);
            for (int index = 0; index < plan.Rooms.Count; index++)
            {
                HomeRoom home = Of(site, floor, InteriorPlan.RoomNumber(index));
                if (home != null)
                {
                    into.Add(home);
                }
            }
        }

        /// <summary>The flat or shared room a body with its feet at <paramref name="feet"/> stands in, in a building with a floor plan.</summary>
        private static HomeRoom InFlats(in BuildingSite site, Vector3 feet)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            int floor = Mathf.FloorToInt((feet.y + 0.5f - site.BaseHeight) / interior.Storey);
            if (floor < 0 || floor >= interior.FloorCount)
            {
                return null;
            }
            site.WorldToLocal(feet.x, feet.z, out double x, out double z);
            var local = new Vector2((float)x, (float)z);
            FloorPlan plan = interior.Floor(floor);
            int index = plan.RoomAt(local);
            HomeRoom home = index >= 0 ? Of(site, floor, NumberOf(plan, index)) : null;
            return home != null && home.RoomAt(local) != null ? home : null;
        }

        /// <summary>Which of its rooms has a point on its floor; null: none (a corner room, a point in a wall).</summary>
        public RoomShell RoomAt(Vector2 local)
        {
            if (Rooms != null)
            {
                foreach (RoomShell room in Rooms)
                {
                    if (room.Contains(local))
                    {
                        return room;
                    }
                }
            }
            return null;
        }

        /// <summary>Whether a point is on its floor.</summary>
        public bool Contains(Vector2 local) => Rooms != null ? RoomAt(local) != null : Inside.Contains(local);

        /// <summary>The rectangle of floor a pointed-at spot is on: the corner room's, or in a flat the part of a room it falls in (else the nearest).</summary>
        private Rect FloorAt(Vector2 aim)
        {
            if (Rooms == null)
            {
                return Inside;
            }
            Rect nearest = Rooms[0].Inside;
            float best = float.MaxValue;
            foreach (RoomShell room in Rooms)
            {
                foreach (Rect floor in room.Floors)
                {
                    float dx = Mathf.Max(0.0f, Mathf.Max(floor.xMin - aim.x, aim.x - floor.xMax)), dz = Mathf.Max(0.0f, Mathf.Max(floor.yMin - aim.y, aim.y - floor.yMax));
                    float off = dx * dx + dz * dz;
                    if (off < best)
                    {
                        best = off;
                        nearest = floor;
                    }
                }
            }
            return nearest;
        }

        /// <summary>A flat's rules: a piece stands wholly on one room's floor, off the floor kept clear inside its doorways, in nothing else.</summary>
        private string WhyNotInFlat(in PlacedFurniture piece, IEnumerable<PlacedFurniture> others)
        {
            Vector2 middle = piece.Middle, reach = piece.Reach;
            RoomShell room = null;
            if (!float.IsNaN(middle.x + middle.y))
            {
                foreach (RoomShell candidate in Rooms)
                {
                    if (candidate.Holds(middle, reach, Slack))
                    {
                        room = candidate;
                        break;
                    }
                }
            }
            if (room == null)
            {
                return "It does not fit there.";
            }
            if (piece.What.Flat)
            {
                return null;
            }
            foreach (Rect clear in room.KeepClear)
            {
                if (middle.x + reach.x > clear.xMin + Slack && middle.x - reach.x < clear.xMax - Slack
                    && middle.y + reach.y > clear.yMin + Slack && middle.y - reach.y < clear.yMax - Slack)
                {
                    return "It would block the way.";
                }
            }
            foreach (PlacedFurniture other in others)
            {
                if (PlacedFurniture.InEachOther(piece, other, Slack))
                {
                    return "Something is in the way.";
                }
            }
            return null;
        }
    }
}
