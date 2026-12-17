using System.Collections.Generic;
using CityX.World;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>One room door moved from how it was left (or put back), on its way between machines.</summary>
    public struct RoomDoorMessage : IBroadcast
    {
        public int Building;
        public int Floor;
        public int Door;
        public bool Moved;
    }

    /// <summary>A joining player asking which room doors have been moved.</summary>
    public struct RoomDoorStateRequest : IBroadcast
    {
    }

    /// <summary>Every room door that is not as it was left, for a joining player.</summary>
    public struct RoomDoorStateMessage : IBroadcast
    {
        public int[] Building;
        public int[] Floor;
        public int[] Door;
    }

    /// <summary>
    /// Keeps every machine's room doors (World.RoomDoorState) the same in a session, as the balcony doors are (BalconyDoorsNetwork): a
    /// door opened or shut goes client -> server -> every client, and a joining player asks the server for every door that has been
    /// moved. FishNet BROADCASTS, not RPCs on a player's body: a door opened while you were across the city must stand open when you
    /// get there.
    ///
    /// THE SERVER CHECKS: the storey has a door in that doorway (World.RoomDoors, from the plan every machine has), and at most
    /// <see cref="MaxUsesPerSecond"/> a second per player. In singleplayer nothing is started and this does nothing.
    /// </summary>
    public sealed class RoomDoorsNetwork : SessionRelay, IRoomDoorRelay
    {
        /// <summary>The most doors one player may open or shut per second.</summary>
        public const int MaxUsesPerSecond = 8;

        /// <summary>How many door changes and full states this machine has heard from the server (for tests).</summary>
        public int UsesHeard { get; private set; }

        public int StatesHeard { get; private set; }

        private readonly SenderRate _rate = new SenderRate(MaxUsesPerSecond);

        protected override void HearAsServer(ServerManager server, bool on)
        {
            Hear<RoomDoorMessage>(server, on, OnUseAtServer);
            Hear<RoomDoorStateRequest>(server, on, OnStateRequestAtServer);
        }

        protected override void HearAsClient(ClientManager client, bool on)
        {
            Hear<RoomDoorMessage>(client, on, OnUseAtClient);
            Hear<RoomDoorStateMessage>(client, on, OnStateAtClient);
            if (on)
            {
                RoomDoorState.Shared.Relay = this;
            }
            else if (ReferenceEquals(RoomDoorState.Shared.Relay, this))
            {
                RoomDoorState.Shared.Relay = null;
            }
        }

        protected override void OnLetIn(ClientManager client)
        {
            client.Broadcast(new RoomDoorStateRequest());
        }

        private void OnDisable()
        {
            if (ReferenceEquals(RoomDoorState.Shared.Relay, this))
            {
                RoomDoorState.Shared.Relay = null;
            }
        }

        public void Send(int building, int floor, int door, bool moved)
        {
            if (CanSend)
            {
                Session.ClientManager.Broadcast(new RoomDoorMessage { Building = building, Floor = floor, Door = door, Moved = moved });
            }
        }

        private void OnUseAtServer(NetworkConnection sender, RoomDoorMessage message, Channel channel)
        {
            if (sender == null || !_rate.Allow(sender.ClientId, Time.unscaledTime) || !Acceptable(message))
            {
                return;
            }
            RoomDoorState.Shared.Set(message.Building, message.Floor, message.Door, message.Moved);
            Session.ServerManager.Broadcast(message);
        }

        private void OnStateRequestAtServer(NetworkConnection sender, RoomDoorStateRequest request, Channel channel)
        {
            if (!Answers(sender))
            {
                return;
            }
            List<long> moved = RoomDoorState.Shared.AllMoved();
            var state = new RoomDoorStateMessage { Building = new int[moved.Count], Floor = new int[moved.Count], Door = new int[moved.Count] };
            for (int i = 0; i < moved.Count; i++)
            {
                RoomDoorState.Unkey(moved[i], out state.Building[i], out state.Floor[i], out state.Door[i]);
            }
            Session.ServerManager.Broadcast(sender, state);
        }

        private void OnUseAtClient(RoomDoorMessage message, Channel channel)
        {
            UsesHeard++;
            if (Acceptable(message))
            {
                RoomDoorState.Shared.Set(message.Building, message.Floor, message.Door, message.Moved);
            }
        }

        private void OnStateAtClient(RoomDoorStateMessage state, Channel channel)
        {
            StatesHeard++;
            int n = state.Building == null ? 0 : Mathf.Min(state.Building.Length, Mathf.Min(state.Floor?.Length ?? 0, state.Door?.Length ?? 0));
            for (int i = 0; i < n; i++)
            {
                var message = new RoomDoorMessage { Building = state.Building[i], Floor = state.Floor[i], Door = state.Door[i], Moved = true };
                if (Acceptable(message))
                {
                    RoomDoorState.Shared.Set(message.Building, message.Floor, message.Door, true);
                }
            }
        }

        /// <summary>
        /// A door message names a doorway with a door in it, in the world every machine builds from the same seed. Without a world yet (a
        /// machine still loading) only the numbers are checked. Public static so it is tested without a network.
        /// </summary>
        public static bool Acceptable(RoomDoorMessage message)
        {
            if (message.Building < 0 || message.Floor < 0 || message.Floor > 0xFFF || message.Door < 0 || message.Door > 0xFFF)
            {
                return false;
            }
            CityWorld world = CurrentWorld.Instance;
            if (world == null)
            {
                return true;
            }
            return message.Building < world.BuildingCount && RoomDoors.TryFind(world.Building(message.Building), message.Floor, message.Door, out _);
        }
    }
}
