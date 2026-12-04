using System;
using CityX.Core;
using CityX.Items;
using CityX.World;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>Carries a player's asks to the server that decides; null alone, when this machine does.</summary>
    public interface IHomeRelay
    {
        void Ask(HomeRequest request, Action<HomeReply> answered);
    }

    /// <summary>
    /// What this machine's player does with homes and furniture (docs/HOMES.md): each thing asked of whoever decides, with the bag kept right on the
    /// way. Something put down or in leaves the bag first and comes back if refused, so nothing is ever in both places.
    /// </summary>
    public static class Homes
    {
        public static IHomeRelay Relay;

        /// <summary>A short word to the player (why not).</summary>
        public static event Action<string> Said;

        /// <summary>A room has just become this player's.</summary>
        public static event Action RoomClaimed;

        private const string NoCharacterId = "nobody";

        /// <summary>The character this machine's player plays.</summary>
        public static string Me => PlaySession.Character != null ? PlaySession.Character.Id : NoCharacterId;

        public static string MyName => PlaySession.Character != null ? PlaySession.Character.Name : "You";

        /// <summary>This player's home in the world they are in, or null.</summary>
        public static HomeSave Mine => CurrentWorld.Instance != null ? HomeBook.Shared.Of(CurrentWorld.Instance, Me) : null;

        /// <summary>Whether (<paramref name="x"/>, <paramref name="z"/>) is over or under somebody's room in <paramref name="site"/>: no enemy appears there.</summary>
        public static bool InOne(in BuildingSite site, double x, double z)
        {
            CityWorld world = CurrentWorld.Instance;
            foreach (HomeSave home in HomeBook.Shared.In(world))
            {
                if (home.Building != site.Id)
                {
                    continue;
                }
                HomeRoom room = HomeRoom.Of(world, HomeBook.KeyOf(home));
                if (room != null && room.Inside.Contains(room.ToLocal(new Vector3((float)x, 0.0f, (float)z)))) return true;
            }
            return false;
        }

        public static void Say(string text)
        {
            if (!string.IsNullOrEmpty(text)) Said?.Invoke(text);
        }

        public static void Ask(HomeRequest request, Action<HomeReply> answered)
        {
            if (Relay != null)
            {
                Relay.Ask(request, answered);
            }
            else
            {
                answered(HomeBook.Shared.Do(CurrentWorld.Instance, request, Me, MyName));
            }
        }

        /// <summary>Puts the furniture in bag slot <paramref name="slot"/> down.</summary>
        public static void Place(Inventory bag, int slot, HomeRoom room, PlacedFurniture piece)
        {
            if (slot < 0 || slot >= bag.Storage.Length || bag.Storage[slot].ItemId != piece.What.ItemId)
            {
                return;
            }
            BagEntry entry = bag.TakeStack(slot);
            var request = new HomeRequest
            {
                Ask = HomeAsk.Place, Building = room.Key.Building, Floor = room.Key.Floor, Room = room.Key.Room, ItemId = entry.ItemId, X = piece.At.x, Z = piece.At.y, Yaw = piece.Yaw,
            };
            Ask(request, reply =>
            {
                if (!reply.Ok) bag.PutStackMakingRoom(entry);
                Finish(reply);
            });
        }

        /// <summary>Takes furniture up into the bag: the player's own, or found in a room nobody has.</summary>
        public static void TakeUp(Inventory bag, HomeAsk how, RoomKey room, int piece, string itemId)
        {
            var one = new BagEntry { ItemId = itemId };
            if (!bag.HasRoomForStack(one))
            {
                Say("Your bag is full.");
                return;
            }
            Ask(new HomeRequest { Ask = how, Building = room.Building, Floor = room.Floor, Room = room.Room, Piece = piece }, reply =>
            {
                if (reply.Gives && !bag.PutStackMakingRoom(reply.Given)) Say("Your bag is full.");
                Finish(reply);
            });
        }

        public static void Claim(RoomKey room, int piece) =>
            Ask(new HomeRequest { Ask = HomeAsk.Claim, Building = room.Building, Floor = room.Floor, Room = room.Room, Piece = piece }, Finish);

        /// <summary>The bag and the home changed together: the character is saved at once too, so a crash does not double or lose a thing.</summary>
        public static void SaveBag()
        {
            if (CharacterIdentity.Ours != null) CharacterIdentity.Ours.Write();
        }

        private static void Finish(HomeReply reply)
        {
            Say(reply.Text);
            if (!reply.Ok)
            {
                return;
            }
            SaveBag();
            if (reply.Claimed) RoomClaimed?.Invoke();
        }
    }

    /// <summary>
    /// LOOKING INTO ONE'S OWN FURNITURE (docs/HOMES.md): the bag on one side, what is kept on the other, and the thing picked out; moving it goes
    /// through <see cref="Homes"/>. The screen (UI's StorageWindowView) shows <see cref="Current"/> and gives it its keys.
    /// </summary>
    public sealed class HomeStorage
    {
        public static HomeStorage Current { get; private set; }

        /// <summary>From the body to the furniture, metres: further off it closes by itself.</summary>
        public const float ReachMetres = 4.5f;

        public Inventory Bag { get; private set; }
        public Transform Thing { get; private set; }
        public string Name { get; private set; }
        public int Slots { get; private set; }
        public System.Collections.Generic.List<BagEntry> Stored { get; private set; }

        /// <summary>The picked thing is in the bag, not in the furniture; and which slot of that side it is.</summary>
        public bool InBag { get; private set; }

        public int Picked { get; private set; }

        private HomeRequest _where;
        private bool _asking;
        private bool _moved;

        /// <summary>Raised when one opens (true) or closes.</summary>
        public static event Action<HomeStorage, bool> Toggled;

        public static void Open(Inventory bag, Transform thing, RoomKey room, int piece, string itemId)
        {
            var where = new HomeRequest { Building = room.Building, Floor = room.Floor, Room = room.Room, Piece = piece };
            where.Ask = HomeAsk.Open;
            Homes.Ask(where, reply =>
            {
                if (!reply.Ok || bag == null || thing == null)
                {
                    Homes.Say(reply.Text);
                    return;
                }
                Close();
                Current = new HomeStorage
                {
                    Bag = bag, Thing = thing, Name = FurnitureItems.NameOf(itemId), Slots = FurnitureItems.SlotsOf(itemId), Stored = reply.Stored, InBag = reply.Stored.Count == 0,
                    _where = where,
                };
                Toggled?.Invoke(Current, true);
            });
        }

        public static void Close()
        {
            HomeStorage was = Current;
            if (was == null)
            {
                return;
            }
            Current = null;
            if (was._moved) Homes.SaveBag();
            Toggled?.Invoke(was, false);
        }

        private int Count => InBag ? Bag.Storage.Length : Slots;

        public void Pick(bool inBag, int index)
        {
            InBag = inBag;
            Picked = Mathf.Clamp(index, 0, Count - 1);
        }

        public void Step(int by) => Picked = Conversation.Step(Picked, by, Count);

        /// <summary>Moves what is picked to the other side.</summary>
        public void Move()
        {
            if (_asking)
            {
                return;   // one at a time: the next press would be about a list that is about to change
            }
            if (InBag)
            {
                BagEntry entry = Bag.TakeStack(Picked);
                if (entry == null)
                {
                    return;
                }
                Ask(HomeAsk.Put, entry, 0, entry.ItemId, reply =>
                {
                    if (!reply.Ok) Bag.PutStackMakingRoom(entry);
                });
            }
            else if (Picked < Stored.Count)
            {
                if (!Bag.HasRoomForStack(Stored[Picked]))
                {
                    Homes.Say("Your bag is full.");
                    return;
                }
                Ask(HomeAsk.Take, null, Picked, Stored[Picked].ItemId, reply =>
                {
                    if (reply.Gives) Bag.PutStackMakingRoom(reply.Given);
                });
            }
        }

        private void Ask(HomeAsk ask, BagEntry entry, int index, string itemId, Action<HomeReply> then)
        {
            _asking = true;
            Homes.Ask(new HomeRequest
            {
                Ask = ask, Building = _where.Building, Floor = _where.Floor, Room = _where.Room, Piece = _where.Piece, Entry = entry, Index = index, ItemId = itemId,
            }, reply =>
            {
                _asking = false;
                _moved |= reply.Ok;
                then(reply);
                if (reply.Ok && Current != this) Homes.SaveBag();   // (closed before the answer came: closing saved the bag without it)
                // (A refusal before the piece was found says nothing of what is in it.)
                if (reply.Ok || reply.Stored.Count > 0) Stored = reply.Stored;
                Homes.Say(reply.Text);
            });
        }
    }
}
