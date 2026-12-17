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
    /// <summary>One shower turned on or off, on its way between machines.</summary>
    public struct ShowerTapMessage : IBroadcast
    {
        public int Building;
        public int Floor;
        public int Room;
        public int Piece;
        public bool On;
    }

    /// <summary>A joining player asking which showers are running.</summary>
    public struct ShowerTapStateRequest : IBroadcast
    {
    }

    /// <summary>Every shower that is running, for a joining player.</summary>
    public struct ShowerTapState : IBroadcast
    {
        public int[] Building;
        public int[] Floor;
        public int[] Room;
        public int[] Piece;
    }

    /// <summary>
    /// Keeps every machine's showers (World.RunningWater) the same in a session, as the light switches are (RoomLightsNetwork): a turn of
    /// the tap goes client -> server -> every client, and a joining player asks the server for every shower that is running. Broadcasts,
    /// not RPCs on a body, for the same reason: a shower left running must be running when somebody else gets there.
    ///
    /// THE SERVER CHECKS: a sane room and piece, and at most <see cref="MaxTurnsPerSecond"/> turns a second per player. In singleplayer
    /// nothing is started and this does nothing: RunningWater.Relay stays null and a turn only changes this machine.
    /// </summary>
    public sealed class RunningWaterNetwork : SessionRelay, IRunningWaterRelay
    {
        /// <summary>The most taps one player may turn per second.</summary>
        public const int MaxTurnsPerSecond = 8;

        /// <summary>No room has more pieces of furniture than this (sanity only; a home's pieces are numbered as they are put down).</summary>
        public const int MaxPiece = 100000;

        /// <summary>How many turns and full states this machine has heard from the server (for tests).</summary>
        public int TurnsHeard { get; private set; }
        public int StatesHeard { get; private set; }

        /// <summary>How many showers were running in the last full state heard (for tests).</summary>
        public int LastStateSize { get; private set; }

        private readonly SenderRate _rate = new SenderRate(MaxTurnsPerSecond);

        protected override void HearAsServer(ServerManager server, bool on)
        {
            Hear<ShowerTapMessage>(server, on, OnTurnAtServer);
            Hear<ShowerTapStateRequest>(server, on, OnStateRequestAtServer);
        }

        protected override void HearAsClient(ClientManager client, bool on)
        {
            Hear<ShowerTapMessage>(client, on, OnTurnAtClient);
            Hear<ShowerTapState>(client, on, OnStateAtClient);
            if (on)
            {
                RunningWater.Relay = this;
            }
            else if (ReferenceEquals(RunningWater.Relay, this))
            {
                RunningWater.Relay = null;
            }
        }

        // A joining player asks which showers are running, once the server has authenticated it (a broadcast before that is dropped).
        protected override void OnLetIn(ClientManager client)
        {
            client.Broadcast(new ShowerTapStateRequest());
        }

        private void OnDisable()
        {
            if (ReferenceEquals(RunningWater.Relay, this))
            {
                RunningWater.Relay = null;
            }
        }

        public void Send(TapKey key, bool on)
        {
            if (CanSend)
            {
                Session.ClientManager.Broadcast(new ShowerTapMessage { Building = key.Room.Building, Floor = key.Room.Floor, Room = key.Room.Room, Piece = key.Piece, On = on });
            }
        }

        private static TapKey KeyOf(ShowerTapMessage message) => new TapKey(new RoomKey(message.Building, message.Floor, message.Room), message.Piece);

        private void OnTurnAtServer(NetworkConnection sender, ShowerTapMessage message, Channel channel)
        {
            if (!Acceptable(message) || sender == null || !_rate.Allow(sender.ClientId, Time.unscaledTime))
            {
                return;
            }
            RunningWater.Set(KeyOf(message), message.On);
            Session.ServerManager.Broadcast(message);
        }

        private void OnStateRequestAtServer(NetworkConnection sender, ShowerTapStateRequest request, Channel channel)
        {
            if (!Answers(sender))
            {
                return;
            }
            List<TapKey> on = RunningWater.AllOn();
            var state = new ShowerTapState { Building = new int[on.Count], Floor = new int[on.Count], Room = new int[on.Count], Piece = new int[on.Count] };
            for (int i = 0; i < on.Count; i++)
            {
                state.Building[i] = on[i].Room.Building;
                state.Floor[i] = on[i].Room.Floor;
                state.Room[i] = on[i].Room.Room;
                state.Piece[i] = on[i].Piece;
            }
            Session.ServerManager.Broadcast(sender, state);
        }

        private void OnTurnAtClient(ShowerTapMessage message, Channel channel)
        {
            TurnsHeard++;
            if (Acceptable(message))
            {
                RunningWater.Set(KeyOf(message), message.On);
            }
        }

        private void OnStateAtClient(ShowerTapState state, Channel channel)
        {
            StatesHeard++;
            int n = state.Building == null ? 0
                : Mathf.Min(Mathf.Min(state.Building.Length, state.Floor?.Length ?? 0), Mathf.Min(state.Room?.Length ?? 0, state.Piece?.Length ?? 0));
            LastStateSize = n;
            for (int i = 0; i < n; i++)
            {
                var message = new ShowerTapMessage { Building = state.Building[i], Floor = state.Floor[i], Room = state.Room[i], Piece = state.Piece[i], On = true };
                if (Acceptable(message))
                {
                    RunningWater.Set(KeyOf(message), true);
                }
            }
        }

        /// <summary>A tap message names a room that can exist (the light switches' rule) and a piece's number. Public static so it is tested without a network.</summary>
        public static bool Acceptable(ShowerTapMessage message)
        {
            return message.Piece >= 0 && message.Piece <= MaxPiece
                && RoomLightsNetwork.Acceptable(new LightSwitchMessage { Building = message.Building, Floor = message.Floor, Room = message.Room });
        }
    }
}
