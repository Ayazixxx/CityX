using System;
using FishNet.Managing;
using FishNet.Transporting;

namespace CityX.Net
{
    /// <summary>
    /// A player joining: says this copy's version to the server it has just reached and hears the server's (<see cref="GameVersion"/>), before
    /// anything else is asked of it. No answer in <see cref="AnswerSeconds"/> is a server from before versions were said.
    /// </summary>
    public sealed class VersionCheck : IDisposable
    {
        public enum Verdict
        {
            Waiting,
            Same,
            HostIsOlder,
            HostIsNewer
        }

        public const float AnswerSeconds = 5.0f;

        private readonly NetworkManager _manager;
        private readonly float _until;
        private int _theirs;

        public VersionCheck(NetworkManager manager, float now)
        {
            _manager = manager;
            _until = now + AnswerSeconds;
            _manager.ClientManager.RegisterBroadcast<VersionHello>(OnHello);
            _manager.ClientManager.Broadcast(new VersionHello { Number = GameVersion.Number });
        }

        public Verdict At(float now) => _theirs > 0 ? Of(_theirs) : now < _until ? Verdict.Waiting : Verdict.HostIsOlder;

        public static Verdict Of(int theirs) =>
            theirs == GameVersion.Number ? Verdict.Same : theirs < GameVersion.Number ? Verdict.HostIsOlder : Verdict.HostIsNewer;

        /// <summary>What the player is told when they cannot join; null when they can.</summary>
        public static string Words(Verdict verdict)
        {
            switch (verdict)
            {
                case Verdict.HostIsOlder:
                    return "The host has an older version of the game. They need the same one as you.";
                case Verdict.HostIsNewer:
                    return "The host has a newer version of the game. You need the same one to join.";
                default:
                    return null;
            }
        }

        public void Dispose()
        {
            if (_manager != null)
            {
                _manager.ClientManager.UnregisterBroadcast<VersionHello>(OnHello);
            }
        }

        private void OnHello(VersionHello hello, Channel channel)
        {
            _theirs = Math.Max(1, hello.Number);
        }
    }
}
