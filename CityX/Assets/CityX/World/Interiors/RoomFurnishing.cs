using System.Collections.Generic;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.World
{
    /// <summary>How a flat was left (owner, 2026-11-30: "generally not ransacked but somewhat of a mix").</summary>
    public enum FlatState
    {
        /// <summary>As somebody lived in it: everything its rooms have.</summary>
        LivedIn = 0,

        /// <summary>Half moved out: its kitchen and bathroom, and some of the rest.</summary>
        HalfEmpty = 1,

        /// <summary>Cleared: what is plumbed in, and nothing else.</summary>
        Bare = 2,
    }

    /// <summary>
    /// WHAT STANDS IN A ROOM OF A FLOOR PLAN, BY WHAT THE ROOM IS (docs/BUILDING_TYPES.md; owner, 2026-12-03: "rooms furnished with proper
    /// furniture for their room types"): a bed, a wardrobe and a nightstand in a bedroom; a sofa facing a television over a coffee table in a
    /// living room; a run of fridge, sink, stove and counters with cupboards over them in a kitchen; a toilet, a basin and a bath in a bathroom;
    /// coats in the hall, shelves in a closet or a store, mailboxes where the building takes its post. Worked out from the building's seed, the
    /// storey and the room, so every machine finds the same and none of it is sent.
    ///
    /// Everything stands against a solid stretch of wall (RoomShell.Walls) or in the open floor, clear of the floor kept free inside every
    /// doorway; tall things keep off the outer walls, where the windows are; and whatever would cut one way in off from another is left out.
    /// </summary>
    public static class RoomFurnishing
    {
        /// <summary>Of a hundred flats, how many were left lived in and how many half empty; the rest are bare.</summary>
        public const int LivedInPercent = 70, HalfEmptyPercent = 20;

        /// <summary>In a half-empty flat, the share of what is not plumbed in that is still there.</summary>
        private const double KeptWhenHalfEmpty = 0.45;

        /// <summary>The gap left between two things side by side along a wall, and what a thing in the open floor keeps from the others.</summary>
        private const float Gap = 0.04f, Elbow = 0.5f;

        /// <summary>A body's half width (its capsule's, PlayerLocomotion) with a little to spare: what a thing is kept off the walls it does not stand against by.</summary>
        private const float BodyRadius = 0.32f;

        /// <summary>
        /// Walking through a room: half the width of the way left between the things in it (a way to walk, not to squeeze through),
        /// how near a wall a body's middle comes, and the share of the room's open floor that has to be walked to from its door
        /// (owner, 2026-12-04: "you have to like step over furniture to get around").
        /// </summary>
        private const float WalkRadius = 0.45f, OffTheWall = 0.3f, FloorReached = 0.9f;

        private const float GridCell = 0.1f;

        private const uint Salt = 0x726F6F6DU;   // "room"

        private const uint FlatSalt = 0x666C6174U;   // "flat"

        /// <summary>How flat <paramref name="flat"/> of a storey was left.</summary>
        public static FlatState StateOf(BuildingSite site, int floor, int flat)
        {
            var dice = new DeterministicRandom(Seed(site, floor, flat, FlatSalt));
            double roll = dice.NextDouble() * 100.0;
            return roll < LivedInPercent ? FlatState.LivedIn : roll < LivedInPercent + HalfEmptyPercent ? FlatState.HalfEmpty : FlatState.Bare;
        }

        private static ulong Seed(BuildingSite site, int floor, int index, uint salt)
        {
            return unchecked((ulong)(uint)site.Seed * 0x9E3779B97F4A7C15UL + (ulong)(uint)floor * 0xC2B2AE3D27D4EB4FUL + (ulong)(uint)index * 0x165667B19E3779F9UL + salt);
        }

        /// <summary>What stands in the room before anybody has taken any of it, in order (a piece's number is its place here).</summary>
        public static List<PlacedFurniture> In(RoomShell shell, InteriorPlan interior)
        {
            var fitter = new Fitter(shell, new DeterministicRandom(Seed(shell.Site, shell.Floor, shell.Index, Salt)));
            FlatState state = shell.Flat >= 0 ? StateOf(shell.Site, shell.Floor, shell.Flat) : FlatState.LivedIn;
            fitter.Kept = state == FlatState.LivedIn ? 1.0 : state == FlatState.HalfEmpty ? KeptWhenHalfEmpty : 0.0;
            switch (shell.Type)
            {
                case RoomType.Bedroom: Bedroom(fitter); break;
                case RoomType.LivingRoom: LivingRoom(fitter, interior.Floor(shell.Floor)); break;
                case RoomType.Kitchen: Kitchen(fitter); break;
                case RoomType.Bathroom: Bathroom(fitter); break;
                case RoomType.FlatHall: Hall(fitter); break;
                case RoomType.Closet: Closet(fitter); break;
                case RoomType.Storage: Store(fitter); break;
                case RoomType.MailRoom: MailRoom(fitter); break;
                case RoomType.EntranceHall:
                    if (FloorProgrammes.HasMailboxes(interior.Programme)) Entrance(fitter, interior.Entrance);
                    else if (FloorProgrammes.IsSheds(interior.Programme)) Dock(fitter);
                    else Reception(fitter);
                    break;
                case RoomType.WarehouseHall: WarehouseHall(fitter); break;
                case RoomType.WorkshopFloor: WorkshopFloor(fitter); break;
                case RoomType.LockerRoom: LockerRoom(fitter); break;
                case RoomType.Office: Office(fitter); break;
                case RoomType.OpenOffice: OpenOffice(fitter); break;
                case RoomType.MeetingRoom: MeetingRoom(fitter); break;
                case RoomType.BreakRoom: BreakRoom(fitter); break;
                case RoomType.Washroom: Washroom(fitter); break;
                case RoomType.Corridor: Corridor(fitter); break;
            }
            fitter.KeepTheWaysOpen();
            return fitter.Placed;
        }

        // ---- the rooms ----

        /// <summary>What a big room has more of along its walls.</summary>
        private static readonly Kind[] LivingRoomExtras = { Kind.Bookcase, Kind.Sideboard, Kind.Armchair, Kind.Plant, Kind.Desk, Kind.Dresser, Kind.Armchair },
            BedroomExtras = { Kind.Bookcase, Kind.Footlocker, Kind.Armchair, Kind.Plant, Kind.Dresser };

        /// <summary>A room has one more thing along its walls for every so many square metres past its first.</summary>
        private const float MetresAnExtra = 14.0f;

        private static void Bedroom(Fitter f)
        {
            bool big = Mathf.Min(f.Shell.Inside.width, f.Shell.Inside.height) >= 3.7f && f.Shell.Inside.width * f.Shell.Inside.height >= 15.0f;
            Kind bed = big && f.Roll() < 0.6 ? Kind.DoubleBed : Kind.Bed;
            if (f.Wants(0.97) && f.Bed(bed, out int side, out float along))
            {
                float reach = f.HalfWidth(bed) + f.HalfWidth(Kind.Nightstand) + Gap;
                bool one = f.Beside(Kind.Nightstand, side, along + reach);
                if ((!one || bed == Kind.DoubleBed) && f.Roll() < 0.8)
                {
                    f.Beside(Kind.Nightstand, side, along - reach);
                }
            }
            if (f.Wants(0.85)) f.Wall(Kind.Wardrobe, tall: true);
            if (f.Wants(0.55)) f.Wall(Kind.Dresser);
            if (f.Wants(0.35) && f.Wall(Kind.Desk, out int deskSide, out float deskAlong)) f.InFront(Kind.Chair, deskSide, deskAlong, f.Depth(Kind.Desk), 0.1f, facing: false);
            if (f.Wants(0.25)) f.Wall(Kind.Bookcase, tall: true);
            if (f.Wants(0.2)) f.Wall(Kind.ToyChest);
            if (f.Wants(0.2)) f.Wall(Kind.Footlocker);
            if (f.Wants(0.3)) f.Wall(Kind.Plant, corner: true);
            if (f.Wants(0.4)) f.Floor(Kind.Rug);
            f.More(BedroomExtras, 2);
        }

        private static void LivingRoom(Fitter f, FloorPlan floor)
        {
            // A flat with no bedroom sleeps in its living room.
            bool studio = f.Shell.Flat >= 0 && floor.Flats[f.Shell.Flat].Bedrooms == 0;
            if (studio && f.Wants(0.95) && f.Bed(Kind.Bed, out int bedSide, out float bedAlong))
            {
                f.Beside(Kind.Nightstand, bedSide, bedAlong + f.HalfWidth(Kind.Bed) + f.HalfWidth(Kind.Nightstand) + Gap);
            }
            // A flat with no kitchen of its own cooks along a wall of its living room: plumbed in, so there however the flat was left.
            if (f.Shell.Flat >= 0 && !HasRoom(floor, f.Shell.Flat, RoomType.Kitchen))
            {
                f.Run(new[] { Kind.Fridge, Kind.Sink, Kind.Stove, Kind.Counter }, least: 2, over: Kind.UpperCabinet);
                if (!f.Has(Kind.Sink)) f.Wall(Kind.Sink);
                if (!f.Has(Kind.Stove)) f.Wall(Kind.Stove);
            }
            if (f.Wants(0.95) && f.Wall(Kind.Sofa, out int side, out float along))
            {
                float sofa = f.Depth(Kind.Sofa);
                if (f.Wants(0.8) && f.InFront(Kind.CoffeeTable, side, along, sofa, 0.55f, facing: true) && f.Wants(0.6))
                {
                    f.InFront(Kind.Rug, side, along, sofa, 0.3f, facing: true);
                }
                if (f.Wants(0.85) && !f.Across(Kind.Television, side, along)) f.Wall(Kind.Television);
                if (f.Wants(0.6)) f.Beside(Kind.Armchair, side, along + (f.Roll() < 0.5 ? 1.0f : -1.0f) * (f.HalfWidth(Kind.Sofa) + f.HalfWidth(Kind.Armchair) + 0.3f));
            }
            if (studio && f.Wants(0.8)) f.Wall(Kind.Wardrobe, tall: true);
            if (f.Wants(0.6)) f.Wall(Kind.Bookcase, tall: true);
            if (f.Wants(0.5)) f.Wall(Kind.Sideboard);
            if (f.Shell.Inside.width * f.Shell.Inside.height >= 22.0f && f.Wants(0.75)) f.Table(Kind.DiningTable, 2 + 2 * (f.Roll() < 0.6 ? 1 : 0));
            if (f.Wants(0.3)) f.Wall(Kind.Desk);
            if (f.Wants(0.6)) f.Wall(Kind.Plant, corner: true);
            if (f.Wants(0.3)) f.Wall(Kind.Radiator);
            f.More(LivingRoomExtras, 4);
        }

        private static bool HasRoom(FloorPlan floor, int flat, RoomType type)
        {
            PlannedFlat rooms = floor.Flats[flat];
            for (int i = rooms.FirstRoom; i < rooms.FirstRoom + rooms.RoomCount; i++)
            {
                if (floor.Rooms[i].Type == type)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The kitchen is plumbed in: its run is there however the flat was left.</summary>
        private static void Kitchen(Fitter f)
        {
            Kind[] run = { Kind.Fridge, Kind.Sink, Kind.Stove, Kind.Counter, Kind.Counter, Kind.Counter };
            f.Run(run, least: 2, over: Kind.UpperCabinet);
            // What the run's wall had no room for goes against another: the sink and the stove always, the fridge nearly, a counter if one fits.
            if (!f.Has(Kind.Sink)) f.Wall(Kind.Sink);
            if (!f.Has(Kind.Stove)) f.Wall(Kind.Stove);
            if (!f.Has(Kind.Fridge) && f.Wants(0.9)) f.Wall(Kind.Fridge, tall: true);
            if (!f.Has(Kind.Counter) && f.Wants(0.7)) f.Wall(Kind.Counter);
            float area = f.Shell.Inside.width * f.Shell.Inside.height;
            if (area >= 13.0f && f.Wants(0.6)) f.Table(Kind.DiningTable, 2);
            else if (area >= 8.0f && f.Wants(0.5) && f.Wall(Kind.SmallTable, out int side, out float along)) f.InFront(Kind.Chair, side, along, f.Depth(Kind.SmallTable), 0.1f, facing: false);
        }

        /// <summary>
        /// So is the bathroom: a bath with its shower and curtain or a walk-in shower (one of the two, the other where the first has no
        /// room; against an inner wall: they stand taller than a window's sill) where one leaves room for the toilet, the toilet
        /// whatever else, and a basin.
        /// </summary>
        private static void Bathroom(Fitter f)
        {
            int before = f.Mark();
            Kind first = f.Roll() < 0.5 ? Kind.Bathtub : Kind.Shower, other = first == Kind.Bathtub ? Kind.Shower : Kind.Bathtub;
            bool tub = f.Wall(first, tall: true, corner: true) || f.Wall(first, tall: true) || f.Wall(other, tall: true, corner: true) || f.Wall(other, tall: true);
            bool toilet = f.Wall(Kind.Toilet, out int side, out float along);
            if (tub && !toilet)
            {
                // The bath took the toilet's place: out with it.
                f.BackTo(before);
                toilet = f.Wall(Kind.Toilet, out side, out along, corner: true);
            }
            float reach = f.HalfWidth(Kind.Toilet) + f.HalfWidth(Kind.Basin) + 0.25f;
            if (!toilet || !f.Beside(Kind.Basin, side, along + reach) && !f.Beside(Kind.Basin, side, along - reach))
            {
                f.Wall(Kind.Basin);
            }
        }

        private static void Hall(Fitter f)
        {
            if (f.Wants(0.7)) f.Wall(Kind.CoatRack);
            if (f.Wants(0.4)) f.Wall(f.Roll() < 0.5 ? Kind.SmallTable : Kind.Sideboard);
        }

        private static void Closet(Fitter f)
        {
            if (f.Wants(0.8)) f.Wall(f.Roll() < 0.5 ? Kind.Wardrobe : Kind.Shelves, tall: true);
            if (f.Wants(0.5)) f.Wall(Kind.Footlocker);
            if (f.Wants(0.3)) f.Wall(Kind.Crate);
        }

        private static void Store(Fitter f)
        {
            int shelves = 1 + f.Below(3);
            for (int i = 0; i < shelves; i++)
            {
                f.Wall(Kind.Shelves, tall: true);
            }
            int crates = f.Below(4);
            for (int i = 0; i < crates; i++)
            {
                f.Wall(Kind.Crate, corner: i == 0);
            }
            if (f.Roll() < 0.5) f.Wall(Kind.Locker, tall: true);
            if (f.Roll() < 0.3) f.Wall(Kind.Workbench);
        }

        private static void MailRoom(Fitter f)
        {
            int banks = 2 + f.Below(3);
            for (int i = 0; i < banks; i++)
            {
                f.Wall(Kind.MailboxBank);
            }
            if (f.Roll() < 0.5) f.Wall(Kind.SmallTable);
        }

        private static void Entrance(Fitter f, EntranceKind kind)
        {
            if (kind == EntranceKind.MailboxesOnWall)
            {
                f.Wall(Kind.MailboxBank);
                if (f.Roll() < 0.5) f.Wall(Kind.MailboxBank);
            }
            else if (kind == EntranceKind.SingleMailbox)
            {
                f.Wall(Kind.Mailbox);
            }
            if (f.Roll() < 0.4) f.Wall(Kind.Plant, corner: true);
            if (f.Shell.Inside.width * f.Shell.Inside.height >= 30.0f && f.Roll() < 0.35) f.Wall(Kind.Sofa);
            if (f.Roll() < 0.3) f.Wall(Kind.Radiator);
        }

        /// <summary>A corridor is mostly bare: a radiator, a plant somebody put out, something left behind.</summary>
        private static void Corridor(Fitter f)
        {
            if (f.Roll() < 0.35) f.Wall(Kind.Radiator);
            if (f.Roll() < 0.25) f.Wall(Kind.Plant, corner: true);
            if (f.Roll() < 0.1) f.Wall(Kind.Crate, corner: true);
        }

        // ---- an office floor's rooms ----

        /// <summary>What an office has more of along its walls, and an open floor.</summary>
        private static readonly Kind[] OfficeExtras = { Kind.FilingCabinet, Kind.Bookcase, Kind.Plant, Kind.FilingCabinet, Kind.Sideboard },
            OpenOfficeExtras = { Kind.FilingCabinet, Kind.FilingCabinet, Kind.Bookcase, Kind.Plant, Kind.Locker, Kind.Sideboard };

        /// <summary>The most desks one open floor is given (each is a thing with drawers that open: a floor of hundreds would be thousands of parts).</summary>
        private const int MostOpenDesks = 24;

        /// <summary>An office: a desk with its chair, more of them in a big one, filing cabinets, somewhere to hang a coat.</summary>
        private static void Office(Fitter f)
        {
            float area = f.Shell.Inside.width * f.Shell.Inside.height;
            int desks = area >= 40.0f ? 3 : area >= 24.0f ? 2 : 1;
            // A big office has its desk out in the room, chairs before it for whoever is sent for; and somewhere to sit and talk.
            if (area >= 30.0f && f.DeskInTheRoom())
            {
                desks = area >= 60.0f ? 1 : 0;
                if (f.Roll() < 0.6) f.Floor(Kind.Rug);
            }
            if (area >= 22.0f && f.Roll() < 0.7 && f.Wall(Kind.Sofa, out int sofaSide, out float sofaAlong))
            {
                f.InFront(Kind.CoffeeTable, sofaSide, sofaAlong, f.Depth(Kind.Sofa), 0.55f, facing: true);
            }
            if (area >= 48.0f) f.Table(Kind.DiningTable, 4);
            for (int i = 0; i < desks; i++)
            {
                if (f.Wall(Kind.Desk, out int side, out float along))
                {
                    f.InFront(Kind.Chair, side, along, f.Depth(Kind.Desk), 0.1f, facing: false);
                }
            }
            f.Wall(Kind.FilingCabinet);
            if (f.Roll() < 0.6) f.Wall(Kind.Bookcase, tall: true);
            if (f.Roll() < 0.5) f.Wall(Kind.CoatRack, corner: true);
            if (f.Roll() < 0.5) f.Wall(Kind.Plant, corner: true);
            f.More(OfficeExtras, 3);
        }

        /// <summary>An open floor: rows of desks down the room, cabinets and plants round its walls.</summary>
        private static void OpenOffice(Fitter f)
        {
            f.DeskRows(MostOpenDesks);
            f.More(OpenOfficeExtras, 6);
            if (f.Roll() < 0.7) f.Wall(Kind.Plant, corner: true);
        }

        /// <summary>A meeting room: a table with chairs round it (two tables in a long room), a screen on the wall.</summary>
        private static void MeetingRoom(Fitter f)
        {
            f.Table(Kind.DiningTable, 4);
            if (f.Shell.Inside.width * f.Shell.Inside.height >= 34.0f) f.Table(Kind.DiningTable, 4);
            f.Wall(Kind.Television);
            if (f.Roll() < 0.6) f.Wall(Kind.Sideboard);
            if (f.Roll() < 0.6) f.Wall(Kind.Plant, corner: true);
        }

        /// <summary>A break room: a kitchen's run along one wall, tables to eat at, a sofa.</summary>
        private static void BreakRoom(Fitter f)
        {
            f.Run(new[] { Kind.Fridge, Kind.Sink, Kind.Counter, Kind.Counter }, least: 2, over: Kind.UpperCabinet);
            if (!f.Has(Kind.Sink)) f.Wall(Kind.Sink);
            if (!f.Has(Kind.Fridge)) f.Wall(Kind.Fridge, tall: true);
            f.Table(Kind.DiningTable, 4);
            if (f.Roll() < 0.6 && f.Wall(Kind.SmallTable, out int side, out float along)) f.InFront(Kind.Chair, side, along, f.Depth(Kind.SmallTable), 0.1f, facing: false);
            if (f.Roll() < 0.5) f.Wall(Kind.Sofa);
            if (f.Roll() < 0.5) f.Wall(Kind.Plant, corner: true);
        }

        /// <summary>A washroom: toilets along its walls, basins.</summary>
        private static void Washroom(Fitter f)
        {
            int toilets = 2 + f.Below(2);
            for (int i = 0; i < toilets; i++)
            {
                f.Wall(Kind.Toilet, corner: i == 0);
            }
            f.Wall(Kind.Basin);
            f.Wall(Kind.Basin);
        }

        /// <summary>An office building's entrance: the reception's desk, somewhere to wait.</summary>
        private static void Reception(Fitter f)
        {
            if (f.Wall(Kind.Desk, out int side, out float along))
            {
                f.InFront(Kind.Chair, side, along, f.Depth(Kind.Desk), 0.1f, facing: false);
            }
            f.Wall(Kind.Sofa);
            if (f.Roll() < 0.5) f.Wall(Kind.Sofa);
            f.Wall(Kind.Plant, corner: true);
            if (f.Roll() < 0.6) f.Wall(Kind.Plant, corner: true);
            if (f.Roll() < 0.5) f.Wall(Kind.CoatRack);
        }

        // ---- a shed's rooms ----

        /// <summary>The most racks one warehouse hall is given, and the most machines one workshop floor (each is a thing that can be carried off).</summary>
        private const int MostRacks = 16, MostMachines = 8;

        /// <summary>What a warehouse's hall has set down along its walls, and a workshop's floor.</summary>
        private static readonly Kind[] WarehouseExtras = { Kind.Pallet, Kind.Crate, Kind.Pallet, Kind.OilDrum, Kind.Crate, Kind.Pallet },
            WorkshopExtras = { Kind.OilDrum, Kind.Crate, Kind.Locker, Kind.Shelves, Kind.OilDrum, Kind.Pallet };

        /// <summary>A warehouse's hall: rows of racks down it with a way between them, pallets and crates set down along its walls.</summary>
        private static void WarehouseHall(Fitter f)
        {
            f.Rows(Kind.PalletRack, MostRacks, beside: 0.12f, aisle: 2.6f, offWalls: 1.2f);
            f.More(WarehouseExtras, 8);
        }

        /// <summary>A workshop's floor: benches along its walls, machines out on the floor, shelves of parts, drums.</summary>
        private static void WorkshopFloor(Fitter f)
        {
            // (The machines first: what is found to stand in a way is taken out last put in first, and they are what the floor is for.)
            f.Rows(Kind.Lathe, MostMachines, beside: 1.8f, aisle: 2.6f, offWalls: 2.4f);
            int benches = 2 + f.Below(3);
            for (int i = 0; i < benches; i++)
            {
                f.Wall(Kind.Workbench);
            }
            f.Wall(Kind.Shelves, tall: true);
            f.More(WorkshopExtras, 6);
        }

        /// <summary>A locker room: banks of lockers along its walls, somewhere to put a bag down.</summary>
        private static void LockerRoom(Fitter f)
        {
            int lockers = 5 + f.Below(6);
            lockers -= LockerBank(f, lockers);
            if (lockers > 1)
            {
                LockerBank(f, lockers);
            }
            if (f.Roll() < 0.7) f.Wall(Kind.Footlocker);
            if (f.Roll() < 0.4) f.Wall(Kind.CoatRack, corner: true);
        }

        /// <summary>
        /// Lockers side by side along one wall from a corner of it, up to <paramref name="count"/>: a bank of them, with no slots of
        /// floor between two that nobody could walk into. How many went in.
        /// </summary>
        private static int LockerBank(Fitter f, int count)
        {
            float step = 2.0f * f.HalfWidth(Kind.Locker) + Gap;
            // (A bank in the corner by the door stands in the way in; what stands in a way takes everything put in after it out
            // with it, so a bank is tried, and tried in another corner if the room is not walked freely with it.)
            for (int tries = 0; tries < BankTries && count >= 1; tries++)
            {
                int mark = f.Mark();
                if (!f.Wall(Kind.Locker, out int side, out float along, tall: true, corner: true))
                {
                    return 0;
                }
                int put = 1;
                // Away from the corner the first one stands in, whichever way that is.
                for (int way = -1; way <= 1; way += 2)
                {
                    for (int i = 1; put < count && f.Beside(Kind.Locker, side, along + way * i * step); i++)
                    {
                        put++;
                    }
                }
                if (f.WalksFreely())
                {
                    return put;
                }
                f.BackTo(mark);
            }
            return 0;
        }

        private const int BankTries = 6;

        /// <summary>A shed's way in from the street is its dock: what came in and has not been put away, a desk to sign for it at.</summary>
        private static void Dock(Fitter f)
        {
            if (f.Wall(Kind.Desk, out int side, out float along))
            {
                f.InFront(Kind.Chair, side, along, f.Depth(Kind.Desk), 0.1f, facing: false);
            }
            int pallets = 1 + f.Below(3);
            for (int i = 0; i < pallets; i++)
            {
                f.Wall(Kind.Pallet, corner: i == 0);
            }
            if (f.Roll() < 0.6) f.Wall(Kind.Crate);
            if (f.Roll() < 0.4) f.Wall(Kind.OilDrum, corner: true);
        }

        // ---- fitting things in ----

        /// <summary>One room being furnished: what is in it so far, and what is left of its walls.</summary>
        private sealed class Fitter
        {
            public readonly RoomShell Shell;
            public readonly List<PlacedFurniture> Placed = new List<PlacedFurniture>();

            /// <summary>The chance that a thing which is not plumbed in is still there (the flat's state).</summary>
            public double Kept = 1.0;

            private readonly DeterministicRandom _dice;
            private readonly List<Vector2>[] _free = new List<Vector2>[4];

            public Fitter(RoomShell shell, DeterministicRandom dice)
            {
                Shell = shell;
                _dice = dice;
                for (int side = 0; side < 4; side++)
                {
                    _free[side] = new List<Vector2>(shell.Walls[side]);
                }
            }

            public double Roll() => _dice.NextDouble();

            /// <summary>Whether one of a kind is in the room already.</summary>
            public bool Has(Kind kind) => Placed.Exists(piece => piece.What.Kind == kind);

            /// <summary>How much is in the room now, to go back to (<see cref="BackTo"/>).</summary>
            public int Mark() => Placed.Count;

            /// <summary>Takes out what was put in since a <see cref="Mark"/>, and gives its wall back.</summary>
            public void BackTo(int mark)
            {
                Placed.RemoveRange(mark, Placed.Count - mark);
                for (int side = 0; side < 4; side++)
                {
                    _free[side] = new List<Vector2>(Shell.Walls[side]);
                }
                foreach (PlacedFurniture piece in Placed)
                {
                    if (!piece.What.BackToWall || piece.What.Flat)
                    {
                        continue;
                    }
                    // (A piece against a wall has its origin on it: the side it is on is the one its origin lies along.)
                    for (int side = 0; side < 4; side++)
                    {
                        float off = (RoomShell.AlongX(side) ? piece.At.y : piece.At.x) - Shell.LineOf(side);
                        if (Mathf.Abs(off) < 0.01f && Mathf.Abs(piece.Yaw - RoomShell.YawFrom(side)) < 1.0f)
                        {
                            float along = RoomShell.AlongX(side) ? piece.At.x : piece.At.y, half = piece.What.Foot.width * 0.5f + Gap;
                            RoomShell.Cut(_free[side], along - half, along + half);
                        }
                    }
                }
            }

            public int Below(int count) => _dice.Below(count);

            /// <summary>Whether a thing a room has this often is in this one, as its flat was left.</summary>
            public bool Wants(double chance) => _dice.NextDouble() < chance * Kept;

            private static HomeFurniture What(Kind kind) => HomeFurniture.Find(HomeFurniture.IdOf(kind));

            public float HalfWidth(Kind kind) => What(kind).Foot.width * 0.5f;

            public float Depth(Kind kind) => What(kind).Foot.height;

            // -- against a wall --

            public bool Wall(Kind kind, bool tall = false, bool corner = false) => Wall(kind, out _, out _, tall, corner);

            /// <summary>
            /// Against a solid stretch of wall with room for it: an inner wall for a tall thing (the outer ones have the windows), any for a
            /// low one, inner walls first; at an end of the stretch for a thing that belongs in a corner, else anywhere along it.
            /// </summary>
            public bool Wall(Kind kind, out int side, out float along, bool tall = false, bool corner = false)
            {
                HomeFurniture what = What(kind);
                float half = what.Foot.width * 0.5f;
                int first = _dice.Below(4);
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        side = (first + i) % 4;
                        if (Shell.Outer[side] != (pass == 1) || tall && Shell.Outer[side] || Shell.DepthFrom(side) < what.Foot.height + 0.3f)
                        {
                            continue;
                        }
                        List<Vector2> free = _free[side];
                        int start = free.Count > 0 ? _dice.Below(free.Count) : 0;
                        for (int k = 0; k < free.Count; k++)
                        {
                            Vector2 stretch = free[(start + k) % free.Count];
                            if (stretch.y - stretch.x < 2.0f * half + 2.0f * Gap)
                            {
                                continue;
                            }
                            float low = stretch.x + half + Gap, high = stretch.y - half - Gap;
                            for (int attempt = 0; attempt < 4; attempt++)
                            {
                                double roll = _dice.NextDouble();
                                along = corner || attempt == 1 ? low : attempt == 2 ? high : Mathf.Lerp(low, high, (float)roll);
                                if (corner && roll < 0.5)
                                {
                                    along = high;
                                }
                                if (Put(what, side, along))
                                {
                                    return true;
                                }
                            }
                        }
                    }
                }
                side = -1;
                along = 0.0f;
                return false;
            }

            /// <summary>A big room's extras: up to <paramref name="most"/> more things of <paramref name="kinds"/> along its walls, by its size.</summary>
            public void More(Kind[] kinds, int most)
            {
                int extras = Mathf.Clamp(Mathf.FloorToInt(Shell.Inside.width * Shell.Inside.height / MetresAnExtra) - 1, 0, most);
                for (int i = 0; i < extras; i++)
                {
                    Kind kind = kinds[_dice.Below(kinds.Length)];
                    if (Wants(0.75))
                    {
                        Wall(kind, tall: kind == Kind.Bookcase, corner: kind == Kind.Plant);
                    }
                }
            }

            /// <summary>Against <paramref name="side"/> at <paramref name="along"/> exactly, if that stretch of it is free wall.</summary>
            public bool Beside(Kind kind, int side, float along)
            {
                HomeFurniture what = What(kind);
                float half = what.Foot.width * 0.5f;
                foreach (Vector2 stretch in _free[side])
                {
                    if (along - half >= stretch.x && along + half <= stretch.y)
                    {
                        return Put(what, side, along);
                    }
                }
                return false;
            }

            /// <summary>On the wall facing <paramref name="side"/>, as near opposite <paramref name="along"/> as its free stretches allow.</summary>
            public bool Across(Kind kind, int side, float along)
            {
                HomeFurniture what = What(kind);
                float half = what.Foot.width * 0.5f;
                int facing = RoomShell.Opposite(side);
                float best = float.MaxValue, at = 0.0f;
                foreach (Vector2 stretch in _free[facing])
                {
                    if (stretch.y - stretch.x < 2.0f * half + 2.0f * Gap)
                    {
                        continue;
                    }
                    float near = Mathf.Clamp(along, stretch.x + half + Gap, stretch.y - half - Gap);
                    if (Mathf.Abs(near - along) < best)
                    {
                        best = Mathf.Abs(near - along);
                        at = near;
                    }
                }
                return best < 2.5f && Put(what, facing, at);
            }

            /// <summary>
            /// A bed: its head to a wall the room is deep enough from, an inner one with no doorway in it first; in the corner where the
            /// room is narrow, in the middle of the wall where it is not.
            /// </summary>
            public bool Bed(Kind kind, out int side, out float along)
            {
                HomeFurniture what = What(kind);
                float half = what.Foot.width * 0.5f;
                int first = _dice.Below(4);
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        side = (first + i) % 4;
                        bool whole = _free[side].Count == 1 && Shell.Walls[side].Count == 1
                            && Shell.Walls[side][0].y - Shell.Walls[side][0].x > Shell.RangeOf(side).y - Shell.RangeOf(side).x - 0.2f;
                        bool wanted = pass == 0 ? !Shell.Outer[side] && whole : pass == 1 ? Shell.Outer[side] : true;
                        // Room to walk past its foot; in the last pass, in a room only just as deep as the bed is long, none.
                        if (!wanted || Shell.DepthFrom(side) < what.Foot.height + (pass < 2 ? 0.7f : 0.05f))
                        {
                            continue;
                        }
                        foreach (Vector2 stretch in _free[side])
                        {
                            if (stretch.y - stretch.x < 2.0f * half + 2.0f * Gap)
                            {
                                continue;
                            }
                            float low = stretch.x + half + Gap, high = stretch.y - half - Gap;
                            bool narrow = stretch.y - stretch.x < 2.0f * half + 2.2f;
                            along = narrow ? (_dice.NextDouble() < 0.5 ? low : high) : (low + high) * 0.5f;
                            if (Put(what, side, along) || Put(what, side, along = narrow ? low + high - along : low))
                            {
                                return true;
                            }
                        }
                    }
                }
                side = -1;
                along = 0.0f;
                return false;
            }

            /// <summary>
            /// A run of things side by side along one wall, as many of <paramref name="kinds"/> in order as fit (at least
            /// <paramref name="least"/>), with <paramref name="over"/> hung on the wall over each one as wide as it. How many of them went in.
            /// </summary>
            public int Run(Kind[] kinds, int least, Kind over)
            {
                int bestSide = -1, bestCount = 0;
                Vector2 best = default;
                for (int pass = 0; pass < 2 && bestCount < kinds.Length; pass++)
                {
                    for (int side = 0; side < 4; side++)
                    {
                        if (Shell.Outer[side] != (pass == 1) || Shell.DepthFrom(side) < Depth(kinds[0]) + 0.6f)
                        {
                            continue;
                        }
                        foreach (Vector2 stretch in _free[side])
                        {
                            float room = stretch.y - stretch.x - Gap;
                            int count = 0;
                            while (count < kinds.Length && room >= What(kinds[count]).Foot.width + Gap)
                            {
                                room -= What(kinds[count]).Foot.width + Gap;
                                count++;
                            }
                            if (count > bestCount)
                            {
                                bestCount = count;
                                bestSide = side;
                                best = stretch;
                            }
                        }
                    }
                }
                if (bestCount < least)
                {
                    return 0;
                }
                bool fromLow = _dice.NextDouble() < 0.5;
                float at = fromLow ? best.x + Gap : best.y - Gap;
                HomeFurniture hung = What(over);
                int put = 0;
                for (int i = 0; i < bestCount; i++)
                {
                    HomeFurniture what = What(kinds[i]);
                    float along = fromLow ? at + what.Foot.width * 0.5f : at - what.Foot.width * 0.5f;
                    if (Put(what, bestSide, along))
                    {
                        put++;
                        // Cupboards on the wall over what is as wide as they are, where there is no window behind them.
                        if (!Shell.Outer[bestSide] && Mathf.Abs(what.Foot.width - hung.Foot.width) < 0.05f && what.Height < hung.MountHeight)
                        {
                            Placed.Add(new PlacedFurniture(hung, Shell.PointOn(bestSide, along), RoomShell.YawFrom(bestSide)));
                        }
                    }
                    at += (fromLow ? 1.0f : -1.0f) * (what.Foot.width + Gap);
                }
                return put;
            }

            // -- in the open floor --

            /// <summary>
            /// In front of what stands against <paramref name="side"/> at <paramref name="along"/> and is <paramref name="depth"/> deep,
            /// <paramref name="gap"/> metres off it: turned the same way (<paramref name="facing"/>: a table before a sofa), or turned
            /// to face it (a chair at a desk).
            /// </summary>
            public bool InFront(Kind kind, int side, float along, float depth, float gap, bool facing)
            {
                HomeFurniture what = What(kind);
                float into = depth + gap + what.Foot.height * 0.5f;
                float yaw = RoomShell.YawFrom(side) + (facing ? 0.0f : 180.0f);
                return Put(new PlacedFurniture(what, Shell.PointOn(side, along, into), yaw));
            }

            /// <summary>In the open floor, as near the middle of the room as it fits.</summary>
            public bool Floor(Kind kind)
            {
                HomeFurniture what = What(kind);
                Vector2 middle = Shell.Inside.center;
                float yaw = Shell.Inside.width >= Shell.Inside.height ? 0.0f : 90.0f;
                for (int ring = 0; ring < 3; ring++)
                {
                    for (int i = 0; i < (ring == 0 ? 1 : 8); i++)
                    {
                        float angle = i * Mathf.PI * 0.25f;
                        var at = middle + new Vector2(Mathf.Cos(angle) * Shell.Inside.width, Mathf.Sin(angle) * Shell.Inside.height) * (0.14f * ring);
                        if (Put(new PlacedFurniture(what, at, yaw), what.Flat ? 0.0f : Elbow))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }

            /// <summary>A table in the open floor with <paramref name="chairs"/> chairs at it: one at each end, then one at each side.</summary>
            public bool Table(Kind kind, int chairs)
            {
                if (!Floor(kind))
                {
                    return false;
                }
                PlacedFurniture table = Placed[Placed.Count - 1];
                HomeFurniture what = table.What, chair = What(Kind.Chair);
                float yaw = table.Yaw * Mathf.Deg2Rad;
                Vector2 across = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw)), ahead = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
                float beyond = chair.Foot.height * 0.5f + 0.12f;
                for (int i = 0; i < chairs; i++)
                {
                    Vector2 out_ = i == 0 ? across : i == 1 ? -across : i == 2 ? ahead : -ahead;
                    float reach = (i < 2 ? what.Foot.width : what.Foot.height) * 0.5f + beyond;
                    // A chair faces the table: its front is the way back to it.
                    Put(new PlacedFurniture(chair, table.At + out_ * reach, Mathf.Atan2(-out_.x, -out_.y) * Mathf.Rad2Deg), 0.0f);
                }
                return true;
            }

            /// <summary>
            /// Rows of desks down the room, each with its chair, an aisle between one row's chairs and the next row's desks: as many as
            /// stand clear, up to <paramref name="most"/>. How many went in.
            /// </summary>
            public int DeskRows(int most)
            {
                HomeFurniture desk = What(Kind.Desk), chair = What(Kind.Chair);
                Rect inside = Shell.Inside;
                bool alongX = inside.width >= inside.height;   // the rows run along the room's longer side
                float length = alongX ? inside.width : inside.height, across = alongX ? inside.height : inside.width;
                float low = alongX ? inside.xMin : inside.yMin, back = alongX ? inside.yMin : inside.xMin;
                const float Beside = 0.45f, Aisle = 1.4f, OffWalls = 0.9f, ChairGap = 0.12f;
                float seat = desk.Foot.width + Beside;
                float row = desk.Foot.height + ChairGap + chair.Foot.height + Aisle;
                int seats = Mathf.FloorToInt((length - 2.0f * OffWalls + Beside) / seat), rows = Mathf.FloorToInt((across - 2.0f * OffWalls + Aisle) / row);
                if (seats < 1 || rows < 1)
                {
                    return 0;
                }
                // No more to a row than gives every row its share: a block of desks in the middle of the room, not one row its whole length.
                seats = Mathf.Min(seats, Mathf.Max(2, Mathf.CeilToInt(most / (float)rows)));
                float firstSeat = low + (length - (seats * seat - Beside)) * 0.5f + desk.Foot.width * 0.5f;
                float firstRow = back + (across - (rows * row - Aisle)) * 0.5f;
                float yaw = alongX ? 0.0f : 90.0f;
                int put = 0;
                for (int r = 0; r < rows && put < most; r++)
                {
                    for (int i = 0; i < seats && put < most; i++)
                    {
                        float a = firstSeat + i * seat, b = firstRow + r * row;
                        var deskAt = alongX ? new Vector2(a, b) : new Vector2(b, a);
                        if (!Put(new PlacedFurniture(desk, deskAt, yaw)))
                        {
                            continue;
                        }
                        put++;
                        float behind = desk.Foot.height + ChairGap + chair.Foot.height * 0.5f;
                        Put(new PlacedFurniture(chair, alongX ? new Vector2(a, b + behind) : new Vector2(b + behind, a), yaw + 180.0f));
                    }
                }
                return put;
            }

            /// <summary>
            /// Rows of one kind of thing down the room (a kind that stands with its back to something): each row end to end along the
            /// room's longer side with <paramref name="beside"/> between two of them, a way <paramref name="aisle"/> wide between one
            /// row and the next, all of it <paramref name="offWalls"/> clear of the walls. As many as stand clear, up to
            /// <paramref name="most"/>; how many went in.
            /// </summary>
            public int Rows(Kind kind, int most, float beside, float aisle, float offWalls)
            {
                HomeFurniture what = What(kind);
                Rect inside = Shell.Inside;
                bool alongX = inside.width >= inside.height;
                float length = alongX ? inside.width : inside.height, across = alongX ? inside.height : inside.width;
                float low = alongX ? inside.xMin : inside.yMin, back = alongX ? inside.yMin : inside.xMin;
                float step = what.Foot.width + beside, row = what.Foot.height + aisle;
                int inARow = Mathf.FloorToInt((length - 2.0f * offWalls + beside) / step), rows = Mathf.FloorToInt((across - 2.0f * offWalls + aisle) / row);
                if (inARow < 1 || rows < 1)
                {
                    return 0;
                }
                // No more to a row than gives every row its share.
                inARow = Mathf.Min(inARow, Mathf.Max(1, Mathf.CeilToInt(most / (float)rows)));
                float first = low + (length - (inARow * step - beside)) * 0.5f + what.Foot.width * 0.5f;
                float firstRow = back + (across - (rows * row - aisle)) * 0.5f;
                float yaw = alongX ? 0.0f : 90.0f;
                int put = 0;
                for (int r = 0; r < rows && put < most; r++)
                {
                    for (int i = 0; i < inARow && put < most; i++)
                    {
                        float a = first + i * step, b = firstRow + r * row;
                        if (Put(new PlacedFurniture(what, alongX ? new Vector2(a, b) : new Vector2(b, a), yaw)))
                        {
                            put++;
                        }
                    }
                }
                return put;
            }

            /// <summary>
            /// A desk out in the middle of the room, whoever sits at it looking down the room's length; its chair behind it and two
            /// more before it, facing it.
            /// </summary>
            public bool DeskInTheRoom()
            {
                HomeFurniture desk = What(Kind.Desk), chair = What(Kind.Chair);
                Rect inside = Shell.Inside;
                bool alongX = inside.width >= inside.height;
                float yaw = alongX ? 90.0f : 0.0f;
                Vector2 ahead = alongX ? new Vector2(1.0f, 0.0f) : new Vector2(0.0f, 1.0f), across = alongX ? new Vector2(0.0f, -1.0f) : new Vector2(1.0f, 0.0f);
                Vector2 at = inside.center - ahead * (desk.Foot.height * 0.5f);
                if (!Put(new PlacedFurniture(desk, at, yaw), Elbow))
                {
                    return false;
                }
                Put(new PlacedFurniture(chair, at + ahead * (desk.Foot.height + 0.12f + chair.Foot.height * 0.5f), yaw + 180.0f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Put(new PlacedFurniture(chair, at - ahead * (0.45f + chair.Foot.height * 0.5f) + across * (side * 0.6f), yaw));
                }
                return true;
            }

            // -- whether a thing can stand where it is put --

            private bool Put(HomeFurniture what, int side, float along)
            {
                if (!Put(new PlacedFurniture(what, Shell.PointOn(side, along, -what.Foot.yMin), RoomShell.YawFrom(side))))
                {
                    return false;
                }
                float half = what.Foot.width * 0.5f + Gap;
                RoomShell.Cut(_free[side], along - half, along + half);
                return true;
            }

            /// <summary>Adds the piece if it is inside the room, in nothing else (and <paramref name="elbow"/> off it), and off the floor kept clear.</summary>
            private bool Put(PlacedFurniture piece, float elbow = 0.0f)
            {
                Vector2 middle = piece.Middle, reach = piece.Reach;
                Rect inside = Shell.Inside;
                const float Slack = 0.01f;
                if (middle.x - reach.x < inside.xMin - Slack || middle.x + reach.x > inside.xMax + Slack
                    || middle.y - reach.y < inside.yMin - Slack || middle.y + reach.y > inside.yMax + Slack)
                {
                    return false;
                }
                if (!piece.What.Flat && !piece.What.Hung)
                {
                    foreach (Rect clear in Shell.KeepClear)
                    {
                        if (middle.x + reach.x > clear.xMin + Slack && middle.x - reach.x < clear.xMax - Slack
                            && middle.y + reach.y > clear.yMin + Slack && middle.y - reach.y < clear.yMax - Slack)
                        {
                            return false;
                        }
                    }
                }
                foreach (PlacedFurniture other in Placed)
                {
                    if (PlacedFurniture.InEachOther(piece, other, -elbow))
                    {
                        return false;
                    }
                }
                Placed.Add(piece);
                return true;
            }

            /// <summary>Whether the room is walked freely with what is in it now (as <see cref="KeepTheWaysOpen"/> asks).</summary>
            public bool WalksFreely() => WaysOpen(WalkRadius, OffTheWall, FloorReached);

            /// <summary>
            /// Takes out, last first, whatever stands in the way of walking the room: a body walks from every doorway to every other, to
            /// the middle of the floor and to nearly all of the floor nothing stands on, by a way wide enough to walk and clear of the walls.
            /// </summary>
            public void KeepTheWaysOpen()
            {
                // First what a room can do without, until the room is walked freely; then, of what it cannot do without (its plumbing, its
                // bed), only what a body cannot get past at all: a small bathroom keeps its toilet, tight as it is.
                while (!WaysOpen(WalkRadius, OffTheWall, FloorReached))
                {
                    int last = Placed.Count - 1;
                    while (last >= 0 && (Placed[last].What.Flat || Placed[last].What.Hung || IsFixture(Placed[last].What.Kind)))
                    {
                        last--;
                    }
                    if (last < 0)
                    {
                        break;
                    }
                    Placed.RemoveAt(last);
                }
                while (Placed.Count > 0 && !WaysOpen(BodyRadius, 0.0f, 0.0f))
                {
                    // What the room can best do without goes first: a bath before the basin, the toilet last.
                    int out_ = -1;
                    for (int i = Placed.Count - 1; i >= 0; i--)
                    {
                        if (Placed[i].What.Flat || Placed[i].What.Hung)
                        {
                            continue;
                        }
                        if (out_ < 0 || Worth(Placed[i].What.Kind) < Worth(Placed[out_].What.Kind))
                        {
                            out_ = i;
                        }
                    }
                    Placed.RemoveAt(out_ < 0 ? Placed.Count - 1 : out_);
                }
            }

            /// <summary>How much a room needs a thing when it cannot keep everything: nothing but what it cannot do without counts, and of that the toilet, the sink and the bed most.</summary>
            private static int Worth(Kind kind)
            {
                switch (kind)
                {
                    case Kind.Toilet: case Kind.Sink: case Kind.Bed: case Kind.DoubleBed: return 4;
                    case Kind.Stove: case Kind.Basin: return 3;
                    case Kind.Fridge: return 2;
                    case Kind.Bathtub: case Kind.Shower: return 1;
                    default: return 0;
                }
            }

            /// <summary>What a room is not a bathroom, a kitchen or a bedroom without.</summary>
            private static bool IsFixture(Kind kind)
            {
                return kind == Kind.Toilet || kind == Kind.Bathtub || kind == Kind.Shower || kind == Kind.Basin || kind == Kind.Sink || kind == Kind.Stove || kind == Kind.Fridge
                    || kind == Kind.Bed || kind == Kind.DoubleBed;
            }

            /// <summary>
            /// Whether a body gets from every doorway to every other, to the middle of the floor and to <paramref name="share"/> of the
            /// floor nothing stands on, keeping <paramref name="around"/> off the things in the room and <paramref name="offWalls"/> off its walls.
            /// </summary>
            private bool WaysOpen(float around, float offWalls, float share)
            {
                Rect inside = Shell.Inside;
                int nx = Mathf.Max(1, Mathf.CeilToInt(inside.width / GridCell)), nz = Mathf.Max(1, Mathf.CeilToInt(inside.height / GridCell));
                var blocked = new bool[nx * nz];
                foreach (PlacedFurniture piece in Placed)
                {
                    if (piece.What.Flat || piece.What.Hung)
                    {
                        continue;
                    }
                    Vector2 middle = piece.Middle, reach = piece.Reach + new Vector2(around, around);
                    int x0 = Mathf.Max(0, Mathf.FloorToInt((middle.x - reach.x - inside.xMin) / GridCell)), x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((middle.x + reach.x - inside.xMin) / GridCell));
                    int z0 = Mathf.Max(0, Mathf.FloorToInt((middle.y - reach.y - inside.yMin) / GridCell)), z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((middle.y + reach.y - inside.yMin) / GridCell));
                    for (int z = z0; z <= z1; z++)
                    {
                        for (int x = x0; x <= x1; x++)
                        {
                            blocked[z * nx + x] = true;
                        }
                    }
                }
                // Along the walls a body's middle does not come: but where a doorway, an open side or a leg of the room is kept clear.
                int open = 0;
                for (int z = 0; z < nz; z++)
                {
                    for (int x = 0; x < nx; x++)
                    {
                        if (blocked[z * nx + x])
                        {
                            continue;
                        }
                        var p = new Vector2(inside.xMin + (x + 0.5f) * GridCell, inside.yMin + (z + 0.5f) * GridCell);
                        bool byAWall = p.x - inside.xMin < offWalls || inside.xMax - p.x < offWalls || p.y - inside.yMin < offWalls || inside.yMax - p.y < offWalls;
                        if (byAWall)
                        {
                            bool kept = false;
                            foreach (Rect clear in Shell.KeepClear)
                            {
                                kept |= clear.Contains(p);
                            }
                            if (!kept)
                            {
                                blocked[z * nx + x] = true;
                                continue;
                            }
                        }
                        open++;
                    }
                }
                int Cell(Vector2 p) => Mathf.Clamp(Mathf.FloorToInt((p.y - inside.yMin) / GridCell), 0, nz - 1) * nx + Mathf.Clamp(Mathf.FloorToInt((p.x - inside.xMin) / GridCell), 0, nx - 1);
                if (Shell.KeepClear.Count == 0)
                {
                    return true;
                }
                int start = Cell(Shell.KeepClear[0].center);
                if (blocked[start])
                {
                    return false;
                }
                var reached = new bool[nx * nz];
                var queue = new Queue<int>();
                reached[start] = true;
                queue.Enqueue(start);
                int walked = 1;
                while (queue.Count > 0)
                {
                    int cell = queue.Dequeue(), x = cell % nx, z = cell / nx;
                    for (int d = 0; d < 4; d++)
                    {
                        int tx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), tz = z + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (tx < 0 || tz < 0 || tx >= nx || tz >= nz || blocked[tz * nx + tx] || reached[tz * nx + tx])
                        {
                            continue;
                        }
                        reached[tz * nx + tx] = true;
                        queue.Enqueue(tz * nx + tx);
                        walked++;
                    }
                }
                foreach (Rect clear in Shell.KeepClear)
                {
                    if (!reached[Cell(clear.center)])
                    {
                        return false;
                    }
                }
                if (walked < open * share)
                {
                    return false;   // a corner shut in behind the furniture
                }
                return reached[Cell(inside.center)] || blocked[Cell(inside.center)];
            }
        }
    }
}
