using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Net
{
    /// <summary>
    /// While this copy is a server: tells whoever connects which version it is, and lets go of whoever is not the same
    /// (<see cref="GameVersion"/>). A copy from before versions were said never says one: it is let go as well, after
    /// <see cref="SilentSeconds"/>, rather than left in a game it misreads. Sits beside the NetworkManager.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public sealed class VersionServer : MonoBehaviour
    {
        /// <summary>How long a player who has not said the right version may stay: time enough for theirs to read the answer and say why.</summary>
        public const float SilentSeconds = 10.0f;

        private readonly Dictionary<NetworkConnection, float> _unknown = new Dictionary<NetworkConnection, float>();
        private readonly List<NetworkConnection> _over = new List<NetworkConnection>();
        private NetworkManager _manager;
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
                _manager.ServerManager.RegisterBroadcast<VersionHello>(OnHello, requireAuthentication: false);
                _listening = true;
            }
            else if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                StopListening();
            }
        }

        private void StopListening()
        {
            _unknown.Clear();
            if (_listening)
            {
                _manager.ServerManager.UnregisterBroadcast<VersionHello>(OnHello);
                _listening = false;
            }
        }

        private void OnRemoteState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Started)
            {
                _unknown[connection] = Time.unscaledTime + SilentSeconds;
            }
            else
            {
                _unknown.Remove(connection);
            }
        }

        private void OnHello(NetworkConnection connection, VersionHello hello, Channel channel)
        {
            if (hello.Number == GameVersion.Number)
            {
                _unknown.Remove(connection);
            }
            _manager.ServerManager.Broadcast(connection, new VersionHello { Number = GameVersion.Number }, false);
        }

        private void Update()
        {
            if (_unknown.Count == 0)
            {
                return;
            }
            foreach (KeyValuePair<NetworkConnection, float> player in _unknown)
            {
                if (Time.unscaledTime >= player.Value)
                {
                    _over.Add(player.Key);
                }
            }
            foreach (NetworkConnection connection in _over)
            {
                _unknown.Remove(connection);
                if (!connection.IsLocalClient)   // (this copy's own player is this version)
                {
                    connection.Disconnect(false);
                }
            }
            _over.Clear();
        }
    }
}
