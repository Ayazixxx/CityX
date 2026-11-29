using CityX.World;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The session's time of day, from the server: what it was at a moment of the session's clock, and how fast it goes.</summary>
    public struct TimeOfDayMessage : IBroadcast
    {
        public float TimeOfDay;
        public double At;
        public float Pace;
    }

    /// <summary>A new time of day, asked of the server (/time).</summary>
    public struct TimeOfDayOrder : IBroadcast
    {
        public float TimeOfDay;
    }

    public struct TimeOfDayRequest : IBroadcast
    {
    }

    /// <summary>
    /// THE TIME OF DAY IS THE SAME FOR EVERYONE (owner, 2026-11-28: "in the multiplayer game, the time of day wasnt synced up"; docs/MULTIPLAYER_STATE.md).
    /// The server keeps the session's sky as a <see cref="SkyAnchor"/>, a time of day at a moment of the session's own clock (FishNet's tick, which every
    /// machine has alike); a joining player asks for it, and every client's sky follows it from then on, so nothing is sent while the day simply goes by.
    /// /time goes to the server, which pins a new anchor and tells everyone, the giver too. Before this, each machine's sky started at mid-morning when
    /// it loaded, so a late joiner was behind, and /time changed only the machine it was typed on. Out of a session the sky runs on its own.
    /// </summary>
    public sealed class NetworkedTimeOfDay : SessionRelay, ISkyClockRelay
    {
        /// <summary>The most orders from one player that are heeded, per second.</summary>
        public const int MaxOrdersPerSecond = 4;

        /// <summary>This machine's sky. Null: the game's (<see cref="CurrentTimeOfDay.Clock"/>); a test gives each of its machines its own.</summary>
        public ISkyClock Target;

        private readonly SenderRate _rate = new SenderRate(MaxOrdersPerSecond);
        private SkyAnchor _kept;
        private SkyAnchor _following;
        private bool _follows;

        private ISkyClock Clock => Target ?? CurrentTimeOfDay.Clock;

        /// <summary>The session's seconds, the same on every machine.</summary>
        private double SessionSeconds => Session.TimeManager.TicksToTime(Session.TimeManager.Tick);

        /// <summary>This machine's sky follows the session's (a client that has been told it).</summary>
        public bool Follows => _follows;

        protected override void Update()
        {
            base.Update();
            ISkyClock clock = Clock;
            if (_follows && clock != null && HearsAsClient)
            {
                clock.TimeOfDay = _following.TimeOfDayAt(SessionSeconds, clock.CycleSeconds);
            }
        }

        protected override void HearAsServer(ServerManager server, bool on)
        {
            Hear<TimeOfDayOrder>(server, on, OnOrderAtServer);
            Hear<TimeOfDayRequest>(server, on, OnRequestAtServer);
            if (on)
            {
                ISkyClock clock = Clock;
                _kept = new SkyAnchor { TimeOfDay = clock != null ? clock.TimeOfDay : 0.0f, At = SessionSeconds, Pace = clock != null ? clock.Pace : 1.0f };
            }
        }

        protected override void HearAsClient(ClientManager client, bool on)
        {
            Hear<TimeOfDayMessage>(client, on, OnTimeAtClient);
            _follows = false;
            if (on)
            {
                if (Target == null)
                {
                    CurrentTimeOfDay.Relay = this;
                }
            }
            else
            {
                LetGoOfRelay();
            }
        }

        protected override void OnLetIn(ClientManager client)
        {
            client.Broadcast(new TimeOfDayRequest());
        }

        private void OnDisable()
        {
            LetGoOfRelay();
        }

        private void LetGoOfRelay()
        {
            if (ReferenceEquals(CurrentTimeOfDay.Relay, this))
            {
                CurrentTimeOfDay.Relay = null;
            }
        }

        public void Send(float timeOfDay)
        {
            if (CanSend)
            {
                Session.ClientManager.Broadcast(new TimeOfDayOrder { TimeOfDay = timeOfDay });
            }
        }

        private void OnOrderAtServer(NetworkConnection sender, TimeOfDayOrder order, Channel channel)
        {
            ISkyClock clock = Clock;
            float cycle = clock != null ? clock.CycleSeconds : 0.0f;
            if (!_rate.Allow(sender.ClientId, Time.unscaledTime) || float.IsNaN(order.TimeOfDay) || order.TimeOfDay < 0.0f
                || (cycle > 0.0f ? order.TimeOfDay > cycle : float.IsInfinity(order.TimeOfDay)))
            {
                return;
            }
            _kept = new SkyAnchor { TimeOfDay = order.TimeOfDay, At = SessionSeconds, Pace = _kept.Pace };
            Session.ServerManager.Broadcast(Message(_kept));
        }

        private void OnRequestAtServer(NetworkConnection sender, TimeOfDayRequest request, Channel channel)
        {
            Session.ServerManager.Broadcast(sender, Message(_kept));
        }

        private void OnTimeAtClient(TimeOfDayMessage message, Channel channel)
        {
            if (float.IsNaN(message.TimeOfDay) || float.IsNaN(message.Pace) || double.IsNaN(message.At))
            {
                return;
            }
            _following = new SkyAnchor { TimeOfDay = message.TimeOfDay, At = message.At, Pace = message.Pace };
            _follows = true;
            ISkyClock clock = Clock;
            if (clock != null)
            {
                clock.TimeOfDay = _following.TimeOfDayAt(SessionSeconds, clock.CycleSeconds);
            }
        }

        private static TimeOfDayMessage Message(SkyAnchor anchor) =>
            new TimeOfDayMessage { TimeOfDay = anchor.TimeOfDay, At = anchor.At, Pace = anchor.Pace };
    }
}
