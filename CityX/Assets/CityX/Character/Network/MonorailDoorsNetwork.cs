using CityX.World;
using CityX.World.Plan;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>A car's doors released from inside (World.Plan.MonorailDoors), on its way between machines.</summary>
    public struct MonorailDoorMessage : IBroadcast
    {
        public int Line;
        public int Train;
        public byte Car;
        public sbyte Side;

        /// <summary>When, on the session's shared clock.</summary>
        public double Clock;
    }

    /// <summary>
    /// Keeps every machine's released train doors (World.Plan.MonorailDoors) the same in a session, as the lifts are (LiftsNetwork):
    /// client -> server -> every client, each of which opens those doors from the same moment on the shared clock. Released doors shut by
    /// themselves within seconds, so a joining player is told nothing of them.
    ///
    /// THE SERVER CHECKS: the line and the train exist, the car and the side are a car's, the moment is near the clock, and at most
    /// <see cref="MaxReleasesPerSecond"/> a second per player. In singleplayer nothing is started: MonorailDoors.Relay stays null.
    /// </summary>
    public sealed class MonorailDoorsNetwork : SessionRelay, IMonorailDoorRelay
    {
        public const int MaxReleasesPerSecond = 4;

        /// <summary>How many releases this machine has heard from the server (for tests).</summary>
        public int Heard { get; private set; }

        private readonly SenderRate _rate = new SenderRate(MaxReleasesPerSecond);

        protected override void HearAsServer(ServerManager server, bool on)
        {
            Hear<MonorailDoorMessage>(server, on, OnReleaseAtServer);
        }

        protected override void HearAsClient(ClientManager client, bool on)
        {
            Hear<MonorailDoorMessage>(client, on, OnReleaseAtClient);
            if (on)
            {
                MonorailDoors.Shared.Relay = this;
            }
            else if (ReferenceEquals(MonorailDoors.Shared.Relay, this))
            {
                MonorailDoors.Shared.Relay = null;
            }
        }

        private void OnDisable()
        {
            if (ReferenceEquals(MonorailDoors.Shared.Relay, this))
            {
                MonorailDoors.Shared.Relay = null;
            }
        }

        public void Send(int line, int train, int car, int side, double clock)
        {
            if (CanSend)
            {
                Session.ClientManager.Broadcast(new MonorailDoorMessage { Line = line, Train = train, Car = (byte)car, Side = (sbyte)side, Clock = clock });
            }
        }

        private void OnReleaseAtServer(NetworkConnection sender, MonorailDoorMessage message, Channel channel)
        {
            if (sender == null || !_rate.Allow(sender.ClientId, Time.unscaledTime) || !Acceptable(message))
            {
                return;
            }
            // (A host's own release has been done here already: doing it again changes nothing, and the others still have to hear of it.)
            MonorailDoors.Shared.Do(message.Line, message.Train, message.Car, message.Side, message.Clock, SignalClock.Seconds);
            Session.ServerManager.Broadcast(message);
        }

        private void OnReleaseAtClient(MonorailDoorMessage message, Channel channel)
        {
            Heard++;
            if (Acceptable(message))
            {
                MonorailDoors.Shared.Do(message.Line, message.Train, message.Car, message.Side, message.Clock, SignalClock.Seconds);
            }
        }

        /// <summary>
        /// A release names a train that runs in the world every machine builds from the same seed, one of its cars and one of its sides,
        /// at a moment near the shared clock. Public static so it is tested without a network.
        /// </summary>
        public static bool Acceptable(MonorailDoorMessage message)
        {
            CityWorld world = CurrentWorld.Instance;
            if (world == null || !MonorailDoors.Acceptable(message.Car, message.Side) || System.Math.Abs(message.Clock - SignalClock.Seconds) > MonorailDoors.MostLate)
            {
                return false;
            }
            MonorailNetwork monorail = MonorailPlan.For(world.Plan);
            return message.Line >= 0 && message.Line < monorail.Lines.Count && message.Train >= 0
                && message.Train < MonorailTimetable.For(monorail, message.Line).Trains;
        }
    }
}
