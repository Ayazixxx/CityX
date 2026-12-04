using System;
using System.Collections.Generic;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.World
{
    /// <summary>
    /// THE FURNITURE FOUND IN THE CITY'S ROOMS (docs/HOMES.md): which pieces stand where is worked out from the building's seed, so every
    /// machine finds the same and none of it is sent. In a building with a floor plan each room has what a room of its kind has
    /// (RoomFurnishing); what follows is for the corner rooms of the rest. Along the room's inner walls only: the outer two have windows and balcony doors. What suits
    /// the building: beds and wardrobes in flats and hotels, desks and filing cabinets in offices, crates and lockers in sheds.
    /// </summary>
    public static class FoundFurniture
    {
        /// <summary>How many corner rooms in a hundred have anything in them, and how many of those in flats and hotels a bed.</summary>
        public const int FurnishedPercent = 60, BedPercent = 65;

        /// <summary>A room of this many square metres has room for one more piece, between the fewest and the most that are tried for.</summary>
        private const float MetresEach = 14.0f;

        private const int FewestRoomFor = 3, MostPieces = 9, TriesEach = 6;

        private const uint Salt = 0x66757221U;   // "fur!"

        private static readonly Kind[] Dwelling =
        {
            Kind.Dresser, Kind.Wardrobe, Kind.Nightstand, Kind.Sofa, Kind.Armchair, Kind.Bookcase, Kind.Television, Kind.SmallTable, Kind.Fridge,
            Kind.Sideboard, Kind.Desk, Kind.Plant, Kind.CoatRack, Kind.ToyChest, Kind.Footlocker, Kind.Chair,
        };

        private static readonly Kind[] Office = { Kind.Desk, Kind.Desk, Kind.Chair, Kind.FilingCabinet, Kind.FilingCabinet, Kind.Bookcase, Kind.Plant, Kind.Sofa, Kind.CoatRack };

        private static readonly Kind[] Shed = { Kind.Crate, Kind.Crate, Kind.Locker, Kind.Locker, Kind.Footlocker, Kind.Desk, Kind.Chair };

        /// <summary>What stands in <paramref name="room"/> before anybody has taken any of it, in order (a piece's number is its place here).</summary>
        public static List<PlacedFurniture> In(HomeRoom room)
        {
            if (room.Rooms != null)
            {
                return room.Found ??= InFlat(room);
            }
            var found = new List<PlacedFurniture>();
            var dice = new DeterministicRandom(unchecked((ulong)(uint)room.Site.Seed * 0x9E3779B97F4A7C15UL + (ulong)(uint)room.Key.Floor * 0xC2B2AE3D27D4EB4FUL + Salt));
            if (dice.NextDouble() * 100.0 >= FurnishedPercent)
            {
                return found;
            }
            Kind[] kinds = KindsFor(BuildingTypes.For(room.Site));
            if (kinds == Dwelling && dice.NextDouble() * 100.0 < BedPercent)
            {
                Put(room, dice.NextDouble() < 0.25 ? Kind.DoubleBed : Kind.Bed, dice, found);
            }
            int roomFor = Mathf.Clamp(Mathf.RoundToInt(room.Inside.width * room.Inside.height / MetresEach), FewestRoomFor, MostPieces);
            int wanted = 1 + roomFor / 3 + dice.Below(roomFor);
            for (int i = 0; i < wanted && found.Count < roomFor; i++)
            {
                Kind kind = kinds[dice.Below(kinds.Length)];
                Put(room, kind, dice, found);
            }
            return found;
        }

        /// <summary>A flat's, room after room, each furnished as what it is (RoomFurnishing); a shared room's the same.</summary>
        private static List<PlacedFurniture> InFlat(HomeRoom home)
        {
            var found = new List<PlacedFurniture>();
            foreach (RoomShell room in home.Rooms)
            {
                found.AddRange(RoomFurnishing.In(room, home.Interior));
            }
            return found;
        }

        private static Kind[] KindsFor(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.Apartments:
                case BuildingType.OldWalkUp:
                case BuildingType.HousingBlock:
                case BuildingType.Hotel:
                    return Dwelling;
                case BuildingType.Warehouse:
                case BuildingType.Workshop:
                    return Shed;
                default:
                    return Office;
            }
        }

        private static void Put(HomeRoom room, Kind kind, DeterministicRandom dice, List<PlacedFurniture> found)
        {
            HomeFurniture what = HomeFurniture.Find(HomeFurniture.IdOf(kind));
            for (int i = 0; i < TriesEach; i++)
            {
                // Two thirds to the inner wall without the doorway, the rest to the one with it.
                bool plainWall = dice.NextDouble() < 0.67;
                float along = (float)dice.NextDouble();
                Vector2 aim = plainWall ? new Vector2(Mathf.Lerp(room.Inside.xMin, room.Inside.xMax, along), room.Inside.yMax)
                    : new Vector2(room.DoorOnRight ? room.Inside.xMax : room.Inside.xMin, Mathf.Lerp(room.Inside.yMin, room.Inside.yMax, along));
                float yaw = plainWall ? 180.0f : room.DoorOnRight ? -90.0f : 90.0f;
                PlacedFurniture piece = room.Settle(what, aim, yaw, turned: true);
                if (room.WhyNot(piece, found) == null)
                {
                    found.Add(piece);
                    return;
                }
            }
        }
    }

    /// <summary>
    /// The found pieces that are gone from where they stood: carried off, or part of somebody's home. Kept in memory as the lights and doors are
    /// (WorldMemory): a world begun again has its furniture back.
    /// </summary>
    public sealed class TakenFurniture
    {
        public static readonly TakenFurniture Shared = new TakenFurniture();

        private readonly HashSet<(RoomKey, int)> _taken = new HashSet<(RoomKey, int)>();

        /// <summary>A piece of a room went (the room), or everything is back (null).</summary>
        public event Action<RoomKey?> Changed;

        public bool Is(RoomKey room, int piece) => _taken.Contains((room, piece));

        public void Take(RoomKey room, int piece)
        {
            if (_taken.Add((room, piece))) Changed?.Invoke(room);
        }

        public void Clear()
        {
            _taken.Clear();
            Changed?.Invoke(null);
        }

        public List<(RoomKey Room, int Piece)> All() => new List<(RoomKey, int)>(_taken);
    }
}
