using System;
using System.Collections.Generic;
using CityX.Core;
using CityX.World;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>A player asking something of the homes (HomeRequest as JSON), and the server's answer to that player alone (HomeReply).</summary>
    public struct HomeAskMessage : IBroadcast
    {
        public int Ticket;
        public string Request;
    }

    public struct HomeReplyMessage : IBroadcast
    {
        public int Ticket;
        public string Reply;
    }

    /// <summary>One home as it is now (HomeSave as JSON, nothing of what is kept in it), or gone (no pieces).</summary>
    public struct HomeNewsMessage : IBroadcast
    {
        public string Home;
    }

    /// <summary>Found furniture that is gone from where it stood.</summary>
    public struct FurnitureTakenMessage : IBroadcast
    {
        public int[] Building;
        public int[] Floor;
        public int[] Room;
        public int[] Piece;
    }

    public struct HomeStateRequest : IBroadcast
    {
    }

    /// <summary>
    /// Keeps every machine's homes and found furniture the same in a session (docs/HOMES.md): a player asks, the server's HomeBook decides and
    /// keeps the file, the asker is answered and everyone is told the home as it now is; a joining player is told them all. Broadcasts, as the
    /// lights and the dropped items (RoomLightsNetwork): a home across the city must be there when you get there.
    ///
    /// THE SERVER CHECKS: that the asker's body is by the room, whose character they are (its own record, not their word), how often they ask, and
    /// every rule of HomeBook again. What it hands out is told to the bag rules (LocalServer.HandTo). NOT CHECKED YET: that a thing a far player puts
    /// in was really in their bag (dropping one has the same hole; docs/HOMES.md).
    /// </summary>
    public sealed class HomesNetwork : SessionRelay, IHomeRelay
    {
        public const int MostAsksPerSecond = 12;

        /// <summary>From the asker's body to the nearest of the room's floor, metres (some corner rooms are 25 m across).</summary>
        public const float ReachMetres = 8.0f;

        /// <summary>The most characters one ask or one answer may be.</summary>
        private const int MostCharacters = 20000;

        /// <summary>The homes this machine keeps (the server) or is told (a client). Tests bind one per machine.</summary>
        public HomeBook Book = HomeBook.Shared;

        /// <summary>The world the rooms are in; null: the one being played.</summary>
        public CityWorld World;

        /// <summary>News and states heard from the server (for tests).</summary>
        public int NewsHeard { get; private set; }

        private readonly SenderRate _rate = new SenderRate(MostAsksPerSecond);
        private readonly Dictionary<int, Action<HomeReply>> _waiting = new Dictionary<int, Action<HomeReply>>();
        private int _lastTicket;
        private bool _tells;

        private CityWorld Here => World ?? CurrentWorld.Instance;

        protected override void HearAsServer(ServerManager server, bool on)
        {
            Hear<HomeAskMessage>(server, on, OnAskAtServer);
            Hear<HomeStateRequest>(server, on, OnStateRequestAtServer);
            Tell(on);
        }

        private void Tell(bool on)
        {
            if (on == _tells)
            {
                return;
            }
            _tells = on;
            if (on) Book.Changed += OnHomeChanged;
            else Book.Changed -= OnHomeChanged;
        }

        protected override void HearAsClient(ClientManager client, bool on)
        {
            Hear<HomeReplyMessage>(client, on, OnReplyAtClient);
            Hear<HomeNewsMessage>(client, on, OnNewsAtClient);
            Hear<FurnitureTakenMessage>(client, on, OnTakenAtClient);
            if (on)
            {
                Homes.Relay = this;
            }
            else
            {
                StopRelaying();
            }
            if (!Session.IsServerStarted && Book.IsCopy != on)
            {
                Book.BeCopy(on);   // a joiner: the server's homes, not this machine's own, till the session ends
            }
        }

        protected override void OnLetIn(ClientManager client)
        {
            client.Broadcast(new HomeStateRequest());
        }

        private void OnDisable()
        {
            StopRelaying();
            Tell(false);
            if (Book.IsCopy) Book.BeCopy(false);
        }

        private void StopRelaying()
        {
            if (ReferenceEquals(Homes.Relay, this))
            {
                Homes.Relay = null;
            }
            // What was asked and not answered: refused, so a thing on its way goes back in the bag.
            var waiting = new List<Action<HomeReply>>(_waiting.Values);
            _waiting.Clear();
            foreach (Action<HomeReply> answered in waiting) answered(HomeReply.No(string.Empty));
        }

        public void Ask(HomeRequest request, Action<HomeReply> answered)
        {
            if (!CanSend)
            {
                answered(HomeReply.No("The server does not answer."));
                return;
            }
            int ticket = ++_lastTicket;
            _waiting[ticket] = answered;
            Session.ClientManager.Broadcast(new HomeAskMessage { Ticket = ticket, Request = JsonUtility.ToJson(request) });
        }

        // ---- the server ----

        private void OnAskAtServer(NetworkConnection sender, HomeAskMessage message, Channel channel)
        {
            if (sender == null)
            {
                return;
            }
            HomeReply reply = _rate.Allow(sender.ClientId, Time.unscaledTime) ? Decide(sender, message.Request) : HomeReply.No("Slower.");
            Session.ServerManager.Broadcast(sender, new HomeReplyMessage { Ticket = message.Ticket, Reply = JsonUtility.ToJson(reply) });
        }

        private HomeReply Decide(NetworkConnection sender, string json)
        {
            HomeRequest request = Parse<HomeRequest>(json);
            HomeRoom room = request != null ? HomeRoom.Of(Here, request.Key) : null;
            if (room == null || !Near(sender, room))
            {
                return HomeReply.No("You are too far from that room.");
            }
            string who = sender.IsLocalClient ? Homes.Me : LocalServer.PlayedBy(sender.ClientId);
            HomeReply reply = Book.Do(Here, request, who, sender.IsLocalClient ? Homes.MyName : NameOf(sender));
            if (request.Ask == HomeAsk.Claim || request.Ask == HomeAsk.Place || request.Ask == HomeAsk.TakeFound)
            {
                TellTaken(null, room.Key);
            }
            for (int i = 0; reply.Gives && i < reply.Given.Count; i++)
            {
                LocalServer.HandTo(sender.ClientId, reply.Given.ItemId);
            }
            return reply;
        }

        private static bool Near(NetworkConnection sender, HomeRoom room)
        {
            foreach (NetworkObject owned in sender.Objects)
            {
                if (owned == null) continue;
                Vector2 at = room.ToLocal(owned.transform.position);
                var nearest = new Vector2(Mathf.Clamp(at.x, room.Inside.xMin, room.Inside.xMax), Mathf.Clamp(at.y, room.Inside.yMin, room.Inside.yMax));
                if (Vector3.Distance(owned.transform.position, room.ToWorld(nearest)) <= ReachMetres) return true;
            }
            return false;
        }

        private static string NameOf(NetworkConnection sender)
        {
            foreach (NetworkObject owned in sender.Objects)
            {
                var identity = owned != null ? owned.GetComponent<CharacterIdentity>() : null;
                if (identity != null) return identity.ShownName;
            }
            return null;
        }

        private void OnHomeChanged(RoomKey? key)
        {
            if (Session == null || !Session.IsServerStarted || key == null)
            {
                return;
            }
            HomeSave home = Book.At(Here, key.Value);
            Session.ServerManager.Broadcast(News(home ?? new HomeSave { Building = key.Value.Building, Floor = key.Value.Floor, Room = key.Value.Room }));
        }

        private static HomeNewsMessage News(HomeSave home) => new HomeNewsMessage { Home = JsonUtility.ToJson(HomeBook.ForOthers(home)) };

        /// <summary>Tells <paramref name="who"/> (null: everyone) what is gone of the found furniture, in <paramref name="room"/> or everywhere (null).</summary>
        private void TellTaken(NetworkConnection who, RoomKey? room)
        {
            List<(RoomKey Room, int Piece)> taken = TakenFurniture.Shared.All();
            if (room != null) taken.RemoveAll(piece => !piece.Room.Equals(room.Value));
            if (taken.Count == 0)
            {
                return;
            }
            var message = new FurnitureTakenMessage
            {
                Building = new int[taken.Count], Floor = new int[taken.Count], Room = new int[taken.Count], Piece = new int[taken.Count],
            };
            for (int i = 0; i < taken.Count; i++)
            {
                message.Building[i] = taken[i].Room.Building;
                message.Floor[i] = taken[i].Room.Floor;
                message.Room[i] = taken[i].Room.Room;
                message.Piece[i] = taken[i].Piece;
            }
            if (who != null) Session.ServerManager.Broadcast(who, message);
            else Session.ServerManager.Broadcast(message);
        }

        private void OnStateRequestAtServer(NetworkConnection sender, HomeStateRequest request, Channel channel)
        {
            if (sender == null || sender.IsLocalClient || !_rate.Allow(sender.ClientId, Time.unscaledTime))
            {
                return;
            }
            foreach (HomeSave home in Book.In(Here))
            {
                Session.ServerManager.Broadcast(sender, News(home));
            }
            TellTaken(sender, null);
        }

        // ---- a client ----

        private void OnReplyAtClient(HomeReplyMessage message, Channel channel)
        {
            if (_waiting.TryGetValue(message.Ticket, out Action<HomeReply> answered))
            {
                _waiting.Remove(message.Ticket);
                answered(Parse<HomeReply>(message.Reply) ?? HomeReply.No(string.Empty));
            }
        }

        private void OnNewsAtClient(HomeNewsMessage message, Channel channel)
        {
            HomeSave home = Parse<HomeSave>(message.Home);
            NewsHeard++;
            if (home != null && Book.IsCopy) Book.Hear(home);   // (a host's own book is the server's, which told this)
        }

        private void OnTakenAtClient(FurnitureTakenMessage message, Channel channel)
        {
            int count = Mathf.Min(Mathf.Min(message.Building?.Length ?? 0, message.Floor?.Length ?? 0), Mathf.Min(message.Room?.Length ?? 0, message.Piece?.Length ?? 0));
            for (int i = 0; i < count; i++)
            {
                TakenFurniture.Shared.Take(new RoomKey(message.Building[i], message.Floor[i], message.Room[i]), message.Piece[i]);
            }
        }

        private static T Parse<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json) || json.Length > MostCharacters)
            {
                return null;
            }
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
