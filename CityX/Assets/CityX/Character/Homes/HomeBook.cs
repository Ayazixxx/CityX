using System;
using System.Collections.Generic;
using CityX.Core;
using CityX.Items;
using CityX.World;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>What a player asks of the homes.</summary>
    public enum HomeAsk
    {
        /// <summary>Put a piece of furniture from the bag down in a room: a bed in a room nobody has makes it theirs.</summary>
        Place,

        /// <summary>Take up a piece of their own.</summary>
        TakeUp,

        /// <summary>Carry off a found piece from a room nobody has.</summary>
        TakeFound,

        /// <summary>Make the room a found bed stands in theirs, with what is in it.</summary>
        Claim,

        /// <summary>Look into a piece of their own, put something in it, take something out.</summary>
        Open,
        Put,
        Take,
    }

    [Serializable]
    public sealed class HomeRequest
    {
        public HomeAsk Ask;
        public int Building, Floor;

        /// <summary>Which of the floor's places: its corner room, or in a building laid out in flats the flat's or shared room's number.</summary>
        public int Room = HomeRoom.RoomNumber;

        /// <summary>The piece meant: a home's by its id, a found one by its place in FoundFurniture.In.</summary>
        public int Piece;

        public string ItemId = string.Empty;
        public float X, Z, Yaw;

        /// <summary>What is put in.</summary>
        public BagEntry Entry = new BagEntry();

        /// <summary>Which of the things kept there is taken.</summary>
        public int Index;

        public RoomKey Key => new RoomKey(Building, Floor, Room);
    }

    [Serializable]
    public sealed class HomeReply
    {
        public bool Ok;

        /// <summary>What to tell the player: why not, or what became of it.</summary>
        public string Text = string.Empty;

        /// <summary>The room became theirs by this.</summary>
        public bool Claimed;

        /// <summary>What they get for their bag; no item id for nothing.</summary>
        public BagEntry Given = new BagEntry();

        /// <summary>What is kept in the piece, for the three that look into one.</summary>
        public List<BagEntry> Stored = new List<BagEntry>();

        public bool Gives => Given != null && !string.IsNullOrEmpty(Given.ItemId);

        public static HomeReply No(string why) => new HomeReply { Text = why };
    }

    /// <summary>
    /// THE HOMES (docs/HOMES.md): who has which room and what stands in it, and the rules. Where this machine decides (alone, or the session's
    /// server) it is read from and written to <see cref="HomeFile"/>, and <see cref="Do"/> is the only way anything changes; a client's is a copy it
    /// is told (<see cref="Hear"/>), without what is kept in the furniture.
    ///
    /// The rules of this first version (mine, till the owner says otherwise): one room a character; a bed in it makes it theirs and the last bed
    /// leaves last; furniture with things in it is not taken up; only the owner puts things down, takes them up or looks into them, and anybody may
    /// walk in.
    /// </summary>
    public sealed class HomeBook
    {
        /// <summary>The most pieces one home has.</summary>
        public const int MostPieces = 40;

        public static readonly HomeBook Shared = new HomeBook(() => new HomeFile(LocalServer.Database.Root));

        private readonly Func<HomeFile> _file;
        private readonly TakenFurniture _taken;
        private readonly List<HomeSave> _homes = new List<HomeSave>();

        /// <summary>The homes of other world seeds in the file, and of this seed's city as it was laid out before, kept as they are.</summary>
        private readonly List<HomeSave> _elsewhere = new List<HomeSave>();

        private bool _loaded;
        private int _seed;

        /// <summary>A home came, went or changed (its key), or they all did (null).</summary>
        public event Action<RoomKey?> Changed;

        /// <param name="file">Where the homes are kept; null for a copy that is told them.</param>
        public HomeBook(Func<HomeFile> file, TakenFurniture taken = null)
        {
            _file = file;
            _taken = taken ?? TakenFurniture.Shared;
        }

        /// <summary>This machine is told the homes by a server: nothing is read from its own file.</summary>
        public bool IsCopy { get; private set; }

        public static RoomKey KeyOf(HomeSave home) => new RoomKey(home.Building, home.Floor, home.Room);

        /// <summary>The homes of <paramref name="world"/>.</summary>
        public IReadOnlyList<HomeSave> In(CityWorld world)
        {
            if (!IsCopy && world != null && (!_loaded || _seed != world.Seed))
            {
                _loaded = true;
                _seed = world.Seed;
                _homes.Clear();
                _elsewhere.Clear();
                foreach (HomeSave home in _file != null ? _file().Load() : new List<HomeSave>())
                {
                    // (Of this seed's city as this version lays it out: CitySeed.SavedKey.)
                    (home.Seed == CitySeed.SavedKey(world.Seed) ? _homes : _elsewhere).Add(home);
                }
            }
            return _homes;
        }

        public HomeSave At(CityWorld world, RoomKey key)
        {
            foreach (HomeSave home in In(world))
            {
                if (KeyOf(home).Equals(key)) return home;
            }
            return null;
        }

        public HomeSave Of(CityWorld world, string characterId)
        {
            foreach (HomeSave home in In(world))
            {
                if (!string.IsNullOrEmpty(characterId) && home.OwnerId == characterId) return home;
            }
            return null;
        }

        // ---- a copy ----

        /// <summary>From now on this machine is told the homes (<paramref name="on"/>), or keeps its own again; either way what it knew is dropped.</summary>
        public void BeCopy(bool on)
        {
            IsCopy = on;
            _loaded = false;
            _homes.Clear();
            _elsewhere.Clear();
            Changed?.Invoke(null);
        }

        /// <summary>The server's word on one home: as it is now, or gone (no pieces).</summary>
        public void Hear(HomeSave home)
        {
            RoomKey key = KeyOf(home);
            _homes.RemoveAll(known => KeyOf(known).Equals(key));
            if (home.Pieces.Count > 0) _homes.Add(home);
            Changed?.Invoke(key);
        }

        /// <summary>A home as the others are told it: without what is kept in it.</summary>
        public static HomeSave ForOthers(HomeSave home)
        {
            HomeSave told = JsonUtility.FromJson<HomeSave>(JsonUtility.ToJson(home));
            foreach (HomePiece piece in told.Pieces) piece.Stored.Clear();
            return told;
        }

        // ---- the rules ----

        /// <summary>The furniture standing in a room: its home's, or what is still there of the found.</summary>
        public List<PlacedFurniture> Standing(CityWorld world, HomeRoom room)
        {
            var standing = new List<PlacedFurniture>();
            HomeSave home = At(world, room.Key);
            if (home == null)
            {
                List<PlacedFurniture> found = FoundFurniture.In(room);
                for (int i = 0; i < found.Count; i++)
                {
                    if (!_taken.Is(room.Key, i)) standing.Add(found[i]);
                }
                return standing;
            }
            foreach (HomePiece piece in home.Pieces)
            {
                HomeFurniture what = HomeFurniture.Find(piece.ItemId);
                if (what != null) standing.Add(new PlacedFurniture(what, new Vector2(piece.X, piece.Z), piece.Yaw));
            }
            return standing;
        }

        /// <summary>
        /// Why <paramref name="who"/> cannot put <paramref name="piece"/> down in <paramref name="room"/>; null: they can. What the preview asks before
        /// anything is sent, and what is asked again when it is.
        /// </summary>
        public string WhyNotPlace(CityWorld world, HomeRoom room, in PlacedFurniture piece, string who)
        {
            HomeSave home = At(world, room.Key);
            if (home != null && home.OwnerId != who)
            {
                return $"This room is {home.OwnerName}'s.";
            }
            if (!room.Claimable)
            {
                return "Nobody can live here.";
            }
            if (home == null && !piece.What.IsBed)
            {
                return "Place a bed first to claim this room.";
            }
            if (home == null && Of(world, who) != null)
            {
                return "You already have a room.";
            }
            if (home != null && home.Pieces.Count >= MostPieces)
            {
                return "This room is full.";
            }
            return room.WhyNot(piece, Standing(world, room));
        }

        /// <summary>Does what <paramref name="who"/> asks, or says why not. Only where this machine decides.</summary>
        public HomeReply Do(CityWorld world, HomeRequest ask, string who, string name)
        {
            HomeRoom room = ask != null ? HomeRoom.Of(world, ask.Key) : null;
            if (room == null || IsCopy || string.IsNullOrEmpty(who))
            {
                return HomeReply.No("There is no such room.");
            }
            switch (ask.Ask)
            {
                case HomeAsk.Place: return Place(world, room, ask, who, name);
                case HomeAsk.Claim: return Claim(world, room, ask, who, name);
                case HomeAsk.TakeFound: return TakeFound(world, room, ask);
            }
            HomeSave home = At(world, room.Key);
            HomePiece piece = home?.Pieces.Find(p => p.Id == ask.Piece);
            if (piece == null)
            {
                return HomeReply.No("It is gone.");
            }
            if (home.OwnerId != who)
            {
                return HomeReply.No($"It is {home.OwnerName}'s.");
            }
            return ask.Ask == HomeAsk.TakeUp ? TakeUp(home, piece) : Keep(home, piece, ask);
        }

        private HomeReply Place(CityWorld world, HomeRoom room, HomeRequest ask, string who, string name)
        {
            HomeFurniture what = HomeFurniture.Find(ask.ItemId);
            if (what == null)
            {
                return HomeReply.No("That is not furniture.");
            }
            string why = WhyNotPlace(world, room, new PlacedFurniture(what, new Vector2(ask.X, ask.Z), ask.Yaw), who);
            if (why != null)
            {
                return HomeReply.No(why);
            }
            HomeSave home = At(world, room.Key);
            bool claimed = home == null;
            if (claimed) home = Begin(room, who, name);
            Add(home, ask.ItemId, ask.X, ask.Z, ask.Yaw);
            Note(home);
            return new HomeReply { Ok = true, Claimed = claimed };
        }

        private HomeReply Claim(CityWorld world, HomeRoom room, HomeRequest ask, string who, string name)
        {
            List<PlacedFurniture> found = FoundFurniture.In(room);
            if (At(world, room.Key) != null || !room.Claimable || ask.Piece < 0 || ask.Piece >= found.Count || _taken.Is(room.Key, ask.Piece) || !found[ask.Piece].What.IsBed)
            {
                return HomeReply.No("It is gone.");
            }
            if (Of(world, who) != null)
            {
                return HomeReply.No("You already have a room.");
            }
            Note(Begin(room, who, name));
            return new HomeReply { Ok = true, Claimed = true };
        }

        /// <summary>A room becomes a home, with what is still in it of the found.</summary>
        private HomeSave Begin(HomeRoom room, string who, string name)
        {
            var home = new HomeSave
            {
                Seed = CitySeed.SavedKey(_seed), Building = room.Key.Building, Floor = room.Key.Floor, Room = room.Key.Room, OwnerId = who, OwnerName = string.IsNullOrEmpty(name) ? "somebody" : name,
            };
            List<PlacedFurniture> found = FoundFurniture.In(room);
            for (int i = 0; i < found.Count; i++)
            {
                if (!_taken.Is(room.Key, i)) Add(home, found[i].What.ItemId, found[i].At.x, found[i].At.y, found[i].Yaw);
                _taken.Take(room.Key, i);
            }
            _homes.Add(home);
            return home;
        }

        private static void Add(HomeSave home, string itemId, float x, float z, float yaw) =>
            home.Pieces.Add(new HomePiece { Id = home.NextPiece++, ItemId = itemId, X = x, Z = z, Yaw = yaw });

        private HomeReply TakeFound(CityWorld world, HomeRoom room, HomeRequest ask)
        {
            List<PlacedFurniture> found = FoundFurniture.In(room);
            if (At(world, room.Key) != null || ask.Piece < 0 || ask.Piece >= found.Count || _taken.Is(room.Key, ask.Piece))
            {
                return HomeReply.No("It is gone.");
            }
            _taken.Take(room.Key, ask.Piece);
            return new HomeReply { Ok = true, Given = new BagEntry { ItemId = found[ask.Piece].What.ItemId } };
        }

        private HomeReply TakeUp(HomeSave home, HomePiece piece)
        {
            if (piece.Stored.Count > 0)
            {
                return HomeReply.No("Empty it first.");
            }
            if (IsBed(piece) && home.Pieces.Count > 1 && !home.Pieces.Exists(other => other != piece && IsBed(other)))
            {
                return HomeReply.No("Take up everything else first: without a bed the room is not yours.");
            }
            home.Pieces.Remove(piece);
            if (home.Pieces.Count == 0) _homes.Remove(home);
            Note(home);
            return new HomeReply { Ok = true, Given = new BagEntry { ItemId = piece.ItemId }, Text = home.Pieces.Count == 0 ? "The room is no longer yours." : string.Empty };
        }

        private static bool IsBed(HomePiece piece) => HomeFurniture.Find(piece.ItemId)?.IsBed ?? false;

        private HomeReply Keep(HomeSave home, HomePiece piece, HomeRequest ask)
        {
            int slots = FurnitureItems.SlotsOf(piece.ItemId);
            if (slots == 0)
            {
                return HomeReply.No("Nothing can be kept in it.");
            }
            var reply = new HomeReply { Ok = true };
            if (ask.Ask == HomeAsk.Put)
            {
                string why = StoredThings.Put(piece.Stored, slots, ask.Entry);
                if (why != null)
                {
                    reply.Ok = false;
                    reply.Text = why;
                }
                else
                {
                    Save();
                }
            }
            else if (ask.Ask == HomeAsk.Take)
            {
                // By what it is as well as where it is: the list may have moved on since it was shown.
                if (ask.Index < 0 || ask.Index >= piece.Stored.Count || piece.Stored[ask.Index].ItemId != ask.ItemId)
                {
                    reply.Ok = false;
                    reply.Text = "It is gone.";
                }
                else
                {
                    reply.Given = piece.Stored[ask.Index];
                    piece.Stored.RemoveAt(ask.Index);
                    Save();
                }
            }
            reply.Stored = new List<BagEntry>(piece.Stored);
            return reply;
        }

        private void Note(HomeSave home)
        {
            Save();
            Changed?.Invoke(KeyOf(home));
        }

        private void Save()
        {
            if (_file == null)
            {
                return;
            }
            var all = new List<HomeSave>(_elsewhere);
            all.AddRange(_homes);
            _file().Save(all);
        }
    }

    /// <summary>The things kept in a piece of furniture: plain ones stack, the rest lie one to a slot.</summary>
    public static class StoredThings
    {
        /// <summary>Puts <paramref name="entry"/> in; why not, or null.</summary>
        public static string Put(List<BagEntry> stored, int slots, BagEntry entry)
        {
            if (entry == null || !ItemRegistry.TryGet(entry.ItemId, out ItemDefinition definition) || entry.Count < 1 || entry.Count > Mathf.Max(1, definition.StackSize)
                || !IsSane(entry))
            {
                return "That cannot be kept.";
            }
            if (Plain(entry))
            {
                foreach (BagEntry there in stored)
                {
                    if (there.ItemId == entry.ItemId && Plain(there) && there.Count + entry.Count <= definition.StackSize)
                    {
                        there.Count += entry.Count;
                        return null;
                    }
                }
            }
            if (stored.Count >= slots)
            {
                return "It is full.";
            }
            BagEntry kept = JsonUtility.FromJson<BagEntry>(JsonUtility.ToJson(entry));
            kept.Slot = string.Empty;
            kept.Index = 0;
            stored.Add(kept);
            return null;
        }

        private static bool Plain(BagEntry entry) => Inventory.DataOf(entry).IsEmpty;

        private static bool IsSane(BagEntry entry) =>
            !(entry.HasAmmo && (entry.Magazine < 0 || entry.Reserve < 0 || entry.Magazine > DroppedItemsNetwork.MaxRounds || entry.Reserve > DroppedItemsNetwork.MaxRounds))
            && !(entry.HasDurability && entry.Durability < 0)
            && !(entry.HasContents && !(entry.Contents >= 0.0f && entry.Contents <= DroppedItemsNetwork.MaxContents))
            && (string.IsNullOrEmpty(entry.DesignId) || DesignStore.IsValidId(entry.DesignId));
    }
}
