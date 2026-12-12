using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// A PLACE THAT HOLDS FURNITURE AND CAN BE SOMEBODY'S (docs/HOMES.md): a floor's corner room (RoomKey.Room 1), walled off with a doorway of
    /// its own; in a building with a floor plan a whole flat, or one of the rooms everybody shares (HomeRoom.Flats.cs). Nothing of it is
    /// stored: it is worked out from the plan, the same on every machine. Also whether a piece of furniture fits in it and where one goes when
    /// pointed at a spot. All in the building's frame.
    /// </summary>
    public sealed partial class HomeRoom
    {
        public const int RoomNumber = 1;

        /// <summary>The partition's own thickness and a hair, so a back does not stand in the paint, metres.</summary>
        private const float InnerWallInset = 0.06f, OuterWallInset = BuildingInterior.WallThickness + 0.02f;

        /// <summary>The floor kept clear inside the doorway, metres deep.</summary>
        public const float DoorwayClearMetres = 1.2f;

        /// <summary>A piece with a back goes to a wall no further than this from where it was pointed, metres.</summary>
        public const float ToWallMetres = 0.9f;

        /// <summary>Pieces may touch, and stand this far in each other before it is too far, metres.</summary>
        private const float Slack = 0.02f;

        public BuildingSite Site;
        public RoomKey Key;

        /// <summary>The floor between its walls.</summary>
        public Rect Inside;

        /// <summary>The floor inside its doorway, kept clear.</summary>
        public Rect Doorway;

        public bool DoorOnRight;
        public float FloorY, CeilingY;

        public static HomeRoom Of(CityWorld world, RoomKey key)
        {
            if (world == null || key.Building < 0 || key.Building >= world.BuildingCount)
            {
                return null;
            }
            BuildingSite site = world.Plan.Buildings[key.Building];
            return key.Room == RoomNumber ? Of(site, key.Floor) : key.Room >= InteriorPlan.FirstRoomNumber ? Of(site, key.Floor, key.Room) : null;
        }

        /// <summary>
        /// Whether a building's floors may have a corner room: a real one that can be gone into, and not laid out in flats (that one has no
        /// corner room: its flats are the homes, Of(site, floor, number)).
        /// </summary>
        public static bool HasCornerRooms(in BuildingSite site)
        {
            return site.Exists && !site.Shell && site.Sides < 3 && !site.Params.IsSpecial && InteriorPlan.For(site) == null;
        }

        public static HomeRoom Of(in BuildingSite site, int floor)
        {
            if (!HasCornerRooms(site) || floor < 0 || floor >= BuildingInterior.FloorCountFor(site.Params.Height))
            {
                return null;
            }
            float height = site.Params.Height, storey = BuildingInterior.StoreyHeight(height);
            float halfX = site.Params.Width * 0.5f, halfZ = site.Params.Depth * 0.5f;
            BuildingStairs.Layout stairs = BuildingStairs.PlanFor(site);
            BuildingInterior.Room room = BuildingStairs.RoomFor(site, floor, stairs.Floors[floor], floor > 0 ? stairs.Floors[floor - 1] : stairs.Basement);
            if (!room.Exists)
            {
                return null;
            }
            bool doorOnRight = room.DoorWallX > room.Plan.center.x;
            Rect inside = Rect.MinMaxRect(
                room.Plan.xMin + (doorOnRight ? OuterWallInset : InnerWallInset), room.Plan.yMin + OuterWallInset,
                room.Plan.xMax - (doorOnRight ? InnerWallInset : OuterWallInset), room.Plan.yMax - InnerWallInset);
            return new HomeRoom
            {
                Site = site,
                Key = new RoomKey(site.Id, floor, RoomNumber),
                Inside = inside,
                DoorOnRight = doorOnRight,
                Doorway = doorOnRight
                    ? Rect.MinMaxRect(inside.xMax - DoorwayClearMetres, room.DoorZ0, inside.xMax, room.DoorZ1)
                    : Rect.MinMaxRect(inside.xMin, room.DoorZ0, inside.xMin + DoorwayClearMetres, room.DoorZ1),
                FloorY = site.BaseHeight + floor * storey,
                CeilingY = site.BaseHeight + BuildingInterior.FloorTop(floor, BuildingInterior.FloorCountFor(height), height, storey) - BuildingInterior.SlabThickness,
            };
        }

        /// <summary>The claimable room a body with its feet at <paramref name="feet"/> stands in, or null.</summary>
        public static HomeRoom At(CityWorld world, Vector3 feet)
        {
            // Asked above the metre a roof still counts as its building's: a tower on a podium begins at the podium's roof.
            if (world == null || !world.TryBuildingAt(feet + Vector3.up * 1.5f, out BuildingSite site))
            {
                return null;
            }
            if (InteriorPlan.For(site) != null)
            {
                return InFlats(site, feet);
            }
            HomeRoom room = Of(site, Mathf.FloorToInt((feet.y + 0.5f - site.BaseHeight) / BuildingInterior.StoreyHeight(site.Params.Height)));
            return room != null && room.Inside.Contains(room.ToLocal(feet)) ? room : null;
        }

        public Vector3 ToWorld(Vector2 local)
        {
            Site.LocalToWorld(local.x, local.y, out double x, out double z);
            return new Vector3((float)x, FloorY, (float)z);
        }

        /// <summary>Where a piece's origin is in the world: on the floor, or for one hung on the wall as high as it hangs.</summary>
        public Vector3 ToWorld(in PlacedFurniture piece) => ToWorld(piece.At) + Vector3.up * piece.What.MountHeight;

        public Vector2 ToLocal(Vector3 world)
        {
            Site.WorldToLocal(world.x, world.z, out double x, out double z);
            return new Vector2((float)x, (float)z);
        }

        /// <summary>How the building is turned in the world, degrees: added to a yaw in its frame.</summary>
        public float WorldYaw => Mathf.Atan2((float)-Site.AxisZ, (float)Site.AxisX) * Mathf.Rad2Deg;

        /// <summary>Why <paramref name="piece"/> cannot stand there among <paramref name="others"/>; null: it can.</summary>
        public string WhyNot(in PlacedFurniture piece, IEnumerable<PlacedFurniture> others)
        {
            Vector2 middle = piece.Middle, reach = piece.Reach;
            if (Rooms != null)
            {
                return WhyNotInFlat(piece, others);
            }
            if (float.IsNaN(middle.x + middle.y) || middle.x - reach.x < Inside.xMin - Slack || middle.x + reach.x > Inside.xMax + Slack
                || middle.y - reach.y < Inside.yMin - Slack || middle.y + reach.y > Inside.yMax + Slack)
            {
                return "It does not fit there.";
            }
            if (piece.What.Flat)
            {
                return null;
            }
            if (middle.x + reach.x > Doorway.xMin + Slack && middle.x - reach.x < Doorway.xMax - Slack
                && middle.y + reach.y > Doorway.yMin + Slack && middle.y - reach.y < Doorway.yMax - Slack)
            {
                return "It would block the doorway.";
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

        /// <summary>
        /// Where <paramref name="what"/> goes when the player points at <paramref name="aim"/>, turned <paramref name="yaw"/>: a piece with a back
        /// near a wall goes to it with its back against it, unless the player has turned it (<paramref name="turned"/>); whatever would stick out of
        /// the room is moved in.
        /// </summary>
        public PlacedFurniture Settle(HomeFurniture what, Vector2 aim, float yaw, bool turned)
        {
            Rect floor = FloorAt(aim);   // the floor the aim is on: the room's own, or in a flat that of the room pointed into
            if (what.BackToWall && (!turned || what.Hung))   // what hangs on a wall goes to one however it is turned
            {
                float left = aim.x - floor.xMin, right = floor.xMax - aim.x, back = aim.y - floor.yMin, front = floor.yMax - aim.y;
                float nearest = Mathf.Min(Mathf.Min(left, right), Mathf.Min(back, front));
                if (nearest <= ToWallMetres || what.Hung)
                {
                    if (nearest == left) { aim.x = floor.xMin; yaw = 90.0f; }
                    else if (nearest == right) { aim.x = floor.xMax; yaw = -90.0f; }
                    else if (nearest == back) { aim.y = floor.yMin; yaw = 0.0f; }
                    else { aim.y = floor.yMax; yaw = 180.0f; }
                }
            }
            var piece = new PlacedFurniture(what, aim, yaw);
            Vector2 middle = piece.Middle, reach = piece.Reach;
            var moved = new Vector2(Within(middle.x, reach.x, floor.xMin, floor.xMax), Within(middle.y, reach.y, floor.yMin, floor.yMax));
            return new PlacedFurniture(what, aim + moved - middle, yaw);
        }

        private static float Within(float middle, float reach, float from, float to) =>
            reach * 2.0f >= to - from ? (from + to) * 0.5f : Mathf.Clamp(middle, from + reach, to - reach);
    }
}
