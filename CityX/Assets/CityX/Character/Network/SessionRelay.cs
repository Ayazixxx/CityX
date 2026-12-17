using FishNet;
using CityX.Net;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A piece of the world kept the same on every machine by FishNet broadcasts (the light switches, the balcony doors, the broken glass,
    /// the graffiti, the dropped items, the weather, the enemies). It finds the session; as this machine starts or stops being the session's
    /// server, and a client of it, the relay hooks or unhooks what it hears (<see cref="HearAsServer"/>, <see cref="HearAsClient"/>); and
    /// once the server has let this client in, the relay can ask for what it missed (<see cref="OnLetIn"/>: a broadcast sent before that
    /// is dropped). With no session running (singleplayer) it does nothing.
    ///
    /// A JOINER ASKS TWICE. The host's server is up from the title screen but its relays stand in the city, and a friend whose city loads first
    /// is let in while nobody there hears the question. The server gives a joiner a body only once its own city stands (NetworkedPlayerSpawner),
    /// so the relay asks again as that body comes: an answer heard twice must change nothing.
    /// </summary>
    public abstract class SessionRelay : MonoBehaviour
    {
        [Tooltip("The session to work in; empty: the running one (FishNet's InstanceFinder). Tests bind one per machine.")]
        public NetworkManager Manager;

        /// <summary>
        /// How often the server tells one client the whole state of this piece of the world (<see cref="RequestBudget"/>): a joiner asks twice, and
        /// a few bytes sent without end would have it send all of it without end.
        /// </summary>
        public const int QuestionsAtOnce = 6;
        public const float QuestionsPerSecond = 0.5f;

        private readonly RequestBudget _questions = new RequestBudget(QuestionsAtOnce, QuestionsPerSecond);
        private bool _hearsAsServer;
        private bool _letIn, _askedWithBody;

        /// <summary>The session, once one has been found.</summary>
        protected NetworkManager Session { get; private set; }

        /// <summary>This machine is hooked up as a client of the session.</summary>
        protected bool HearsAsClient { get; private set; }

        /// <summary>This machine is a started client of the session: what it broadcasts reaches the server.</summary>
        protected bool CanSend => Session != null && Session.IsClientStarted;

        protected virtual void Update()
        {
            if (Session == null)
            {
                Session = Manager != null ? Manager : RunningSession.Manager;
                if (Session == null)
                {
                    return;
                }
            }

            bool server = Session.IsServerStarted;
            if (server != _hearsAsServer)
            {
                _questions.Clear();
                HearAsServer(Session.ServerManager, server);
                _hearsAsServer = server;
            }

            bool client = Session.IsClientStarted;
            if (client != HearsAsClient)
            {
                HearAsClient(Session.ClientManager, client);
                HearsAsClient = client;
                _letIn = false;
                _askedWithBody = false;
            }

            if (!HearsAsClient || _askedWithBody || Session.ClientManager.Connection == null || !Session.ClientManager.Connection.IsAuthenticated)
            {
                return;
            }
            bool body = Session.ClientManager.Connection.FirstObject != null;
            if (!_letIn || body)
            {
                _letIn = true;
                _askedWithBody = body || server;   // (a host is told by itself, and that is heard)
                OnLetIn(Session.ClientManager);
            }
        }

        /// <summary>This machine has started (<paramref name="on"/>) or stopped being the session's server: hook or unhook what it hears from clients.</summary>
        protected abstract void HearAsServer(ServerManager server, bool on);

        /// <summary>This machine has started (<paramref name="on"/>) or stopped being a client of the session: hook or unhook what it hears from the server.</summary>
        protected abstract void HearAsClient(ClientManager client, bool on);

        /// <summary>
        /// The server has let this client in: the moment a joining player asks for the state it missed. Called again as this client's own body
        /// comes into the session, when the server's city is sure to stand.
        /// </summary>
        protected virtual void OnLetIn(ClientManager client)
        {
        }

        /// <summary>At the server: whether <paramref name="sender"/>'s question for the whole state is answered (<see cref="QuestionsAtOnce"/>).</summary>
        protected bool Answers(NetworkConnection sender) => sender != null && _questions.Allow(sender.ClientId, Time.unscaledTime);

        /// <summary>Hooks (<paramref name="on"/>) or unhooks what the server does with a <typeparamref name="T"/> from a client.</summary>
        protected static void Hear<T>(ServerManager server, bool on, System.Action<NetworkConnection, T, Channel> handler) where T : struct, IBroadcast
        {
            if (on)
            {
                server.RegisterBroadcast(handler);
            }
            else
            {
                server.UnregisterBroadcast(handler);
            }
        }

        /// <summary>Hooks (<paramref name="on"/>) or unhooks what this client does with a <typeparamref name="T"/> from the server.</summary>
        protected static void Hear<T>(ClientManager client, bool on, System.Action<T, Channel> handler) where T : struct, IBroadcast
        {
            if (on)
            {
                client.RegisterBroadcast(handler);
            }
            else
            {
                client.UnregisterBroadcast(handler);
            }
        }
    }
}
