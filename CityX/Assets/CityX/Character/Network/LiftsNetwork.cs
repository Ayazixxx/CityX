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
    /// <summary>What somebody did at a lift (World.LiftAsk), on its way between machines.</summary>
    public struct LiftMessage : IBroadcast
    {
        /// <summary>The lift's LiftPlan.Id: a building's number, or a monorail station lift's own.</summary>
        public int Building;
        public int Floor;
        public byte Ask;

        /// <summary>From the server: where its own lift goes now that this has been done, and after that (Lifts.ErrandOf).</summary>
        public int Target, Waiting;
    }

    /// <summary>A joining player asking where the lifts are.</summary>
    public struct LiftStateRequest : IBroadcast
    {
    }

    /// <summary>Every lift that is not where it began and every landing whose doors were forced, for a joining player.</summary>
    public struct LiftStateMessage : IBroadcast
    {
        public int[] Building;
        public int[] Floor;
        public int[] PriedBuilding;
        public int[] PriedFloor;
    }

    /// <summary>
    /// Keeps every machine's lifts (World.Lifts) the same in a session, as the balcony doors are (BalconyDoorsNetwork): a button pressed
    /// goes client -> server -> every client, each of which runs the lift's own rules on it, and a joining player asks the server where
    /// the cabins stand and which doors were forced. FishNet BROADCASTS, not RPCs on a player's body: a lift called while you were across
    /// the city must be where it went when you get there.
    ///
    /// THE SERVER CHECKS: the building has a lift, the storey is one of its, and at most <see cref="MaxUsesPerSecond"/> a second per
    /// player. In singleplayer nothing is started and this does nothing: Lifts.Relay stays null.
    /// </summary>
    public sealed class LiftsNetwork : SessionRelay, ILiftRelay
    {
        /// <summary>The most button presses one player may send per second.</summary>
        public const int MaxUsesPerSecond = 6;

        /// <summary>How many presses and full states this machine has heard from the server (for tests).</summary>
        public int UsesHeard { get; private set; }

        public int StatesHeard { get; private set; }

        private readonly SenderRate _rate = new SenderRate(MaxUsesPerSecond);

        protected override void HearAsServer(ServerManager server, bool on)
        {
            Hear<LiftMessage>(server, on, OnUseAtServer);
            Hear<LiftStateRequest>(server, on, OnStateRequestAtServer);
        }

        protected override void HearAsClient(ClientManager client, bool on)
        {
            Hear<LiftMessage>(client, on, OnUseAtClient);
            Hear<LiftStateMessage>(client, on, OnStateAtClient);
            if (on)
            {
                Lifts.Shared.Relay = this;
            }
            else if (ReferenceEquals(Lifts.Shared.Relay, this))
            {
                Lifts.Shared.Relay = null;
            }
        }

        protected override void OnLetIn(ClientManager client)
        {
            client.Broadcast(new LiftStateRequest());
        }

        private void OnDisable()
        {
            if (ReferenceEquals(Lifts.Shared.Relay, this))
            {
                Lifts.Shared.Relay = null;
            }
        }

        public void Send(int building, int floor, LiftAsk ask)
        {
            if (CanSend)
            {
                Session.ClientManager.Broadcast(new LiftMessage { Building = building, Floor = floor, Ask = (byte)ask });
            }
        }

        private void OnUseAtServer(NetworkConnection sender, LiftMessage message, Channel channel)
        {
            if (sender == null || !_rate.Allow(sender.ClientId, Time.unscaledTime) || !Acceptable(message, out LiftPlan lift))
            {
                return;
            }
            // (A host's own press has been done here already: doing it again changes nothing, and the others still have to hear of it.)
            Lifts.Shared.Do(lift, message.Floor, (LiftAsk)message.Ask, Time.time);
            (message.Target, message.Waiting) = Lifts.Shared.ErrandOf(lift);
            Session.ServerManager.Broadcast(message);
        }

        private void OnStateRequestAtServer(NetworkConnection sender, LiftStateRequest request, Channel channel)
        {
            if (sender == null)
            {
                return;
            }
            List<(int Building, int Floor)> moved = Lifts.Shared.AllMoved(), pried = Lifts.Shared.AllPried();
            var state = new LiftStateMessage
            {
                Building = new int[moved.Count], Floor = new int[moved.Count], PriedBuilding = new int[pried.Count], PriedFloor = new int[pried.Count],
            };
            for (int i = 0; i < moved.Count; i++)
            {
                state.Building[i] = moved[i].Building;
                state.Floor[i] = moved[i].Floor;
            }
            for (int i = 0; i < pried.Count; i++)
            {
                state.PriedBuilding[i] = pried[i].Building;
                state.PriedFloor[i] = pried[i].Floor;
            }
            Session.ServerManager.Broadcast(sender, state);
        }

        private void OnUseAtClient(LiftMessage message, Channel channel)
        {
            UsesHeard++;
            if (Acceptable(message, out LiftPlan lift) && (Session == null || !Session.IsServerStarted))   // a host's lifts are the server's own
            {
                Lifts.Shared.Hear(lift, message.Floor, (LiftAsk)message.Ask, message.Target, message.Waiting, Time.time);
            }
        }

        private void OnStateAtClient(LiftStateMessage state, Channel channel)
        {
            StatesHeard++;
            if (Session != null && Session.IsServerStarted)
            {
                return;   // a host's lifts are the server's own
            }
            int moved = Mathf.Min(state.Building?.Length ?? 0, state.Floor?.Length ?? 0);
            for (int i = 0; i < moved; i++)
            {
                if (Acceptable(new LiftMessage { Building = state.Building[i], Floor = state.Floor[i] }, out LiftPlan lift))
                {
                    Lifts.Shared.Place(lift, state.Floor[i]);
                }
            }
            int pried = Mathf.Min(state.PriedBuilding?.Length ?? 0, state.PriedFloor?.Length ?? 0);
            for (int i = 0; i < pried; i++)
            {
                if (Acceptable(new LiftMessage { Building = state.PriedBuilding[i], Floor = state.PriedFloor[i] }, out LiftPlan lift))
                {
                    Lifts.Shared.PlacePried(lift, state.PriedFloor[i]);
                }
            }
        }

        /// <summary>
        /// A lift message names a lift that exists and one of its storeys, in the world every machine builds from the same seed, and
        /// something that can be asked of it. Public static so it is tested without a network.
        /// </summary>
        public static bool Acceptable(LiftMessage message, out LiftPlan lift)
        {
            lift = null;
            CityWorld world = CurrentWorld.Instance;
            if (world == null || message.Floor < 0 || message.Ask > (byte)LiftAsk.Pry)
            {
                return false;
            }
            lift = LiftPlan.ById(world, message.Building);
            return lift != null && message.Floor < lift.Floors;
        }
    }
}
