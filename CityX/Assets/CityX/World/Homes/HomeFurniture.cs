using System.Collections.Generic;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.World
{
    /// <summary>
    /// A KIND OF FURNITURE A ROOM CAN HAVE (docs/HOMES.md): the tutorial house's kit (FurnitureKit), with the floor each piece takes. A piece's
    /// frame is the kit's: +z its front, one that stands against a wall has its origin at the middle of its back.
    /// </summary>
    public sealed class HomeFurniture
    {
        public string ItemId;
        public Kind Kind;
        public Color Tint;

        /// <summary>The floor it takes, in its own frame (x across, y its z).</summary>
        public Rect Foot;

        public float Height;

        /// <summary>It stands with its back to a wall when there is one by it.</summary>
        public bool BackToWall;

        /// <summary>Flat on the floor: other things stand on it, and it may lie in a doorway.</summary>
        public bool Flat;

        /// <summary>Hung on the wall, <see cref="MountHeight"/> above the floor: other things stand under it (a cupboard over a counter).</summary>
        public bool Hung;

        public float MountHeight;

        /// <summary>The thing that makes a room one's own.</summary>
        public bool IsBed => Kind == Kind.Bed || Kind == Kind.DoubleBed;

        private static readonly Color Oak = new Color(0.62f, 0.44f, 0.27f), DarkOak = new Color(0.40f, 0.27f, 0.16f), White = new Color(0.90f, 0.90f, 0.88f),
            Blue = new Color(0.25f, 0.35f, 0.55f), Red = new Color(0.55f, 0.20f, 0.18f), Green = new Color(0.30f, 0.42f, 0.30f), Steel = new Color(0.45f, 0.52f, 0.55f),
            Leaf = new Color(0.25f, 0.50f, 0.22f);

        public static readonly HomeFurniture[] All =
        {
            Against(Kind.Bed, Blue, 0.8f, 2.6f, 1.3f),
            Against(Kind.DoubleBed, Red, 1.1f, 2.7f, 1.3f),
            Against(Kind.Nightstand, Oak, 0.3f, 0.54f, 1.05f),
            Against(Kind.Dresser, Oak, 0.72f, 0.66f, 1.14f),
            Against(Kind.Wardrobe, DarkOak, 0.9f, 0.77f, 2.6f),
            Against(Kind.Desk, Oak, 0.9f, 0.84f, 1.06f),
            Against(Kind.Sideboard, DarkOak, 1.02f, 0.64f, 1.44f),
            Against(Kind.Fridge, White, 0.45f, 0.94f, 2.4f),
            Against(Kind.Counter, White, 0.8f, 1.0f, OldGuysHouse.KitchenCounterHeight),
            Against(Kind.ToyChest, Red, 0.62f, 0.65f, 0.72f),
            Free(Kind.Crate, Oak, 0.47f, 0.5f, 0.97f),
            Against(Kind.Locker, Steel, 0.4f, 0.64f, 2.4f),
            Against(Kind.FilingCabinet, Steel, 0.32f, 0.74f, 1.7f),
            Against(Kind.Footlocker, Green, 0.65f, 0.68f, 0.62f),
            Against(Kind.Bookcase, DarkOak, 0.7f, 0.45f, 2.6f),
            Against(Kind.Sofa, Green, 1.3f, 1.15f, 1.25f),
            Against(Kind.Armchair, Red, 0.6f, 1.1f, 1.3f),
            Free(Kind.CoffeeTable, Oak, 0.8f, 0.45f, 0.62f),
            Free(Kind.DiningTable, Oak, 0.6f, 1.1f, 0.98f),
            Free(Kind.Chair, Oak, 0.28f, 0.28f, 1.35f),
            Against(Kind.SmallTable, DarkOak, 0.5f, 0.5f, 0.9f),
            Against(Kind.Television, new Color(0.15f, 0.15f, 0.16f), 0.7f, 0.6f, 1.55f),
            Free(Kind.Plant, Leaf, 0.45f, 0.45f, 1.7f),
            Free(Kind.CoatRack, DarkOak, 0.3f, 0.3f, 2.3f),
            new HomeFurniture { ItemId = IdOf(Kind.Rug), Kind = Kind.Rug, Tint = Red, Foot = Rect.MinMaxRect(-1.5f, -1.1f, 1.5f, 1.1f), Height = 0.03f, Flat = true },
            Against(Kind.Toilet, White, 0.3f, 0.97f, 1.05f),
            Against(Kind.Basin, White, 0.43f, 0.55f, 2.76f),
            Against(Kind.Bathtub, White, 1.1f, 0.95f, ShowerFittings.BathRail),
            Against(Kind.Shower, White, ShowerFittings.ShowerHalfWidth, ShowerFittings.ShowerDepth, ShowerFittings.ShowerHeight),
            Against(Kind.Sink, White, 0.8f, 1.0f, OldGuysHouse.KitchenCounterHeight + 0.4f),
            Against(Kind.Stove, White, 0.5f, 1.0f, OldGuysHouse.KitchenCounterHeight),
            OnWall(Kind.UpperCabinet, White, 0.8f, 0.47f, 0.9f, 2.3f),
            Against(Kind.Shelves, Steel, 1.1f, 0.6f, 2.71f),
            Against(Kind.Radiator, White, 0.75f, 0.16f, 0.95f),
            Against(Kind.Workbench, Oak, 1.2f, 0.9f, 2.4f),
            OnWall(Kind.Mailbox, Steel, 0.25f, 0.18f, 0.4f, 1.3f),
            OnWall(Kind.MailboxBank, Steel, 0.8f, 0.22f, 1.2f, 1.0f),
            Against(Kind.PalletRack, Blue, 1.5f, 1.1f, 4.6f),
            Free(Kind.Pallet, Oak, 0.65f, 0.55f, 1.35f),
            Against(Kind.Lathe, Green, 1.2f, 0.8f, 1.65f),
            Free(Kind.OilDrum, Red, 0.4f, 0.4f, 1.2f),
        };

        private static readonly Dictionary<string, HomeFurniture> ById = Index();

        public static string IdOf(Kind kind) => "furniture_" + kind.ToString().ToLowerInvariant();

        public static HomeFurniture Find(string itemId) => itemId != null && ById.TryGetValue(itemId, out HomeFurniture piece) ? piece : null;

        private static HomeFurniture Against(Kind kind, Color tint, float halfWidth, float depth, float height) => new HomeFurniture
        {
            ItemId = IdOf(kind), Kind = kind, Tint = tint, Foot = Rect.MinMaxRect(-halfWidth, 0.0f, halfWidth, depth), Height = height, BackToWall = true,
        };

        private static HomeFurniture OnWall(Kind kind, Color tint, float halfWidth, float depth, float height, float mountHeight) => new HomeFurniture
        {
            ItemId = IdOf(kind), Kind = kind, Tint = tint, Foot = Rect.MinMaxRect(-halfWidth, 0.0f, halfWidth, depth), Height = height, BackToWall = true,
            Hung = true, MountHeight = mountHeight,
        };

        private static HomeFurniture Free(Kind kind, Color tint, float halfWidth, float halfDepth, float height) => new HomeFurniture
        {
            ItemId = IdOf(kind), Kind = kind, Tint = tint, Foot = Rect.MinMaxRect(-halfWidth, -halfDepth, halfWidth, halfDepth), Height = height,
        };

        private static Dictionary<string, HomeFurniture> Index()
        {
            var byId = new Dictionary<string, HomeFurniture>();
            foreach (HomeFurniture piece in All) byId[piece.ItemId] = piece;
            return byId;
        }
    }

    /// <summary>A piece of furniture as it stands in a room, in the building's frame.</summary>
    public readonly struct PlacedFurniture
    {
        public readonly HomeFurniture What;
        public readonly Vector2 At;
        public readonly float Yaw;

        public PlacedFurniture(HomeFurniture what, Vector2 at, float yaw)
        {
            What = what; At = at; Yaw = yaw;
        }

        private Vector2 Across => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), -Mathf.Sin(Yaw * Mathf.Deg2Rad));

        private Vector2 Ahead => new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));

        /// <summary>The middle of the floor it takes.</summary>
        public Vector2 Middle => At + Across * What.Foot.center.x + Ahead * What.Foot.center.y;

        /// <summary>How far it reaches from its middle along x and along z.</summary>
        public Vector2 Reach
        {
            get
            {
                Vector2 a = Across * (What.Foot.width * 0.5f), b = Ahead * (What.Foot.height * 0.5f);
                return new Vector2(Mathf.Abs(a.x) + Mathf.Abs(b.x), Mathf.Abs(a.y) + Mathf.Abs(b.y));
            }
        }

        /// <summary>They stand in each other, by more than <paramref name="slack"/> metres (two turned rectangles: some side of one parts them, or not).</summary>
        public static bool Overlap(in PlacedFurniture a, in PlacedFurniture b, float slack)
        {
            Vector2 apart = b.Middle - a.Middle;
            return !Parts(a.Across, a, b, apart, slack) && !Parts(a.Ahead, a, b, apart, slack) && !Parts(b.Across, a, b, apart, slack) && !Parts(b.Ahead, a, b, apart, slack);
        }

        /// <summary>
        /// Whether two pieces cannot both be where they are: neither lies flat on the floor, they stand in each other, and where one of them
        /// hangs on the wall the other is too tall to stand under it.
        /// </summary>
        public static bool InEachOther(in PlacedFurniture a, in PlacedFurniture b, float slack)
        {
            if (a.What.Flat || b.What.Flat)
            {
                return false;
            }
            if (a.What.Hung != b.What.Hung)
            {
                HomeFurniture hung = a.What.Hung ? a.What : b.What, under = a.What.Hung ? b.What : a.What;
                if (under.Height <= hung.MountHeight + 0.02f)
                {
                    return false;
                }
            }
            return Overlap(a, b, slack);
        }

        private static bool Parts(Vector2 along, in PlacedFurniture a, in PlacedFurniture b, Vector2 apart, float slack) =>
            Mathf.Abs(Vector2.Dot(apart, along)) > Extent(a, along) + Extent(b, along) - slack;

        private static float Extent(in PlacedFurniture piece, Vector2 along) =>
            Mathf.Abs(Vector2.Dot(piece.Across, along)) * piece.What.Foot.width * 0.5f + Mathf.Abs(Vector2.Dot(piece.Ahead, along)) * piece.What.Foot.height * 0.5f;
    }
}
