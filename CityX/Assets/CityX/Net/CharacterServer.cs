using CityX.Core;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Server;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Net
{
    /// <summary>
    /// Answers players' questions about their characters while this copy is a server (hosting, or a dedicated server), from the characters
    /// it keeps (<see cref="LocalServer"/>, under <see cref="CharacterService"/>'s rules). Sits beside the NetworkManager.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public sealed class CharacterServer : MonoBehaviour
    {
        private NetworkManager _manager;
        /// <summary>
        /// How many requests one client has answered: a burst (a join, a look through the belt, saves on leaving), then a few a second. Each reads
        /// the player's file here, on the game's own thread, so one client asking without end would hold everybody up. One past it is told no.
        /// </summary>
        public const int RequestsAtOnce = 30;
        public const float RequestsPerSecond = 5.0f;

        /// <summary>The longest character taken, letters of its JSON: one painted all over is about a million.</summary>
        public const int LongestPayload = 4 * 1024 * 1024;

        private readonly RequestBudget _requests = new RequestBudget(RequestsAtOnce, RequestsPerSecond);
        private bool _listening;

        private void Awake()
        {
            _manager = GetComponent<NetworkManager>();
            _manager.ServerManager.OnServerConnectionState += OnServerState;
            _manager.ServerManager.OnRemoteConnectionState += OnRemoteState;
        }

        private void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.ServerManager.OnServerConnectionState -= OnServerState;
                _manager.ServerManager.OnRemoteConnectionState -= OnRemoteState;
                StopListening();
            }
        }

        private void OnServerState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started && !_listening)
            {
                _manager.ServerManager.RegisterBroadcast<CharacterRequest>(OnRequest, requireAuthentication: false);
                _listening = true;
            }
            else if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                StopListening();
            }
        }

        /// <summary>A player gone: nothing this server hands out goes into their character any more.</summary>
        private void OnRemoteState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
            {
                LocalServer.Left(connection.ClientId);
            }
        }

        private void StopListening()
        {
            if (_listening)
            {
                _manager.ServerManager.UnregisterBroadcast<CharacterRequest>(OnRequest);
                _requests.Clear();
                _listening = false;
            }
        }

        private void OnRequest(NetworkConnection connection, CharacterRequest request, Channel channel)
        {
            ServerManager server = _manager.ServerManager;
            CharacterService characters = LocalServer.Characters;
            var reply = new CharacterReply { Ticket = request.Ticket, Kind = request.Kind };
            if (!_requests.Allow(connection.ClientId, Time.unscaledTime) || (request.Payload != null && request.Payload.Length > LongestPayload))
            {
                server.Broadcast(connection, reply, false);   // answered all the same: who asked is waiting
                return;
            }
            switch (request.Kind)
            {
                case CharacterRequest.List:
                    foreach (CharacterSave character in characters.List(request.PlayerKey))
                    {
                        server.Broadcast(connection, new CharacterReply { Ticket = request.Ticket, Kind = CharacterReply.Item, Ok = true, Payload = JsonUtility.ToJson(character) }, false);
                    }
                    reply.Kind = CharacterReply.Done;
                    reply.Ok = true;
                    break;
                case CharacterRequest.Create:
                    CharacterSave made = characters.Create(request.PlayerKey, Parse(request.Payload));
                    reply.Ok = made != null;
                    reply.Payload = made != null ? JsonUtility.ToJson(made) : null;
                    break;
                case CharacterRequest.Delete:
                    reply.Ok = characters.Delete(request.PlayerKey, request.Payload);
                    break;
                case CharacterRequest.Play:
                    CharacterSave served = characters.Play(request.PlayerKey, request.Payload);
                    if (served != null)
                    {
                        LocalServer.Plays(connection.ClientId, served.Id);   // what this server hands this connection is this character's (step 3b)
                    }
                    reply.Ok = served != null;
                    reply.Payload = served != null ? JsonUtility.ToJson(served) : null;
                    reply.IsAdmin = LocalServer.IsAdmin(request.PlayerKey);
                    break;
                case CharacterRequest.Save:
                    // From another machine: its bag holds only what it had and what this server handed it (step 3b).
                    // Answered, so somebody leaving knows it has arrived (LastSave).
                    reply.Ok = characters.Save(request.PlayerKey, Parse(request.Payload), request.AdminEdited, fromAfar: !connection.IsLocalClient);
                    break;
                default:
                    return;
            }
            server.Broadcast(connection, reply, false);
        }

        /// <summary>A character sent as JSON, or null for anything that is not one.</summary>
        public static CharacterSave Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }
            try
            {
                return JsonUtility.FromJson<CharacterSave>(json);
            }
            catch (System.ArgumentException)
            {
                return null;
            }
        }
    }
}
