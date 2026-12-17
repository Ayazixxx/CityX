using System.Collections;
using System.Collections.Generic;
using CityX.Core;
using CityX.Net;
using CityX.UI;
using FishNet.Managing;
using FishNet.Managing.Server;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>Joining a game with another version of it, over a real connection (docs/MULTIPLAYER_STATE.md, "The same version").</summary>
    public sealed class VersionCheckPlayTests
    {
        private static ushort _nextPort = 46900;

        private readonly List<NetworkManager> _managers = new List<NetworkManager>();
        private VersionCheck _check;
        private GameObject _panel;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = true;
            _check?.Dispose();
            _check = null;
            if (_panel != null) Object.DestroyImmediate(_panel);
            (CharacterSources.Current as System.IDisposable)?.Dispose();
            CharacterSources.Current = null;
            foreach (NetworkManager manager in _managers)
            {
                if (manager == null) continue;
                if (manager.ClientManager.Started) manager.ClientManager.StopConnection();
                if (manager.ServerManager.Started) manager.ServerManager.StopConnection(true);
            }
            yield return null;
            foreach (NetworkManager manager in _managers) if (manager != null) Object.DestroyImmediate(manager.gameObject);
            _managers.Clear();
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        public IEnumerator TheSameVersionIsLetInAndStays()
        {
            yield return Join(answers: true);
            _check = new VersionCheck(Client, Time.unscaledTime);
            yield return Until(() => _check.At(Time.unscaledTime) != VersionCheck.Verdict.Waiting, 4.0f);
            Assert.AreEqual(VersionCheck.Verdict.Same, _check.At(Time.unscaledTime));
            yield return new WaitForSecondsRealtime(VersionServer.SilentSeconds + 1.0f);
            Assert.IsTrue(Client.IsClientStarted, "a player with the same version was let go");
        }

        [UnityTest]
        public IEnumerator AHostFromBeforeVersionsIsOlder()
        {
            yield return Join(answers: false);
            _check = new VersionCheck(Client, Time.unscaledTime);
            Assert.AreEqual(VersionCheck.Verdict.Waiting, _check.At(Time.unscaledTime));
            yield return new WaitForSecondsRealtime(VersionCheck.AnswerSeconds + 0.2f);
            Assert.AreEqual(VersionCheck.Verdict.HostIsOlder, _check.At(Time.unscaledTime));
        }

        [UnityTest]
        public IEnumerator APlayerWithAnotherVersionHearsTheHostsAndIsLetGo()
        {
            yield return Join(answers: true);
            int heard = 0;
            Client.ClientManager.RegisterBroadcast<VersionHello>((hello, channel) => heard = hello.Number);
            Client.ClientManager.Broadcast(new VersionHello { Number = GameVersion.Number + 1 });
            yield return Until(() => heard > 0, 4.0f);
            Assert.AreEqual(GameVersion.Number, heard, "the host did not say its version to a player with another");
            yield return Until(() => !Client.IsClientStarted, VersionServer.SilentSeconds + 5.0f);
            Assert.IsFalse(Client.IsClientStarted, "a player with another version was left in a game they misread");
        }

        /// <summary>The title screen's own JOIN: let in by a host with the same version, told why by one without.</summary>
        [UnityTest]
        public IEnumerator JoiningFromTheTitleScreenLetsTheSameVersionInAndSaysWhyNotOtherwise([Values(true, false)] bool same)
        {
            yield return Join(answers: same);
            Client.ClientManager.StopConnection();
            yield return Until(() => !Client.IsClientStarted, 10.0f);

            var bootstrap = Client.gameObject.AddComponent<NetworkBootstrap>();
            bootstrap.AutoStartOnPlay = false;
            _panel = new GameObject("Multiplayer panel");
            var view = _panel.AddComponent<TitleMultiplayerView>();
            view.Bootstrap = bootstrap;
            view.StatusLabel = new GameObject("Status").AddComponent<Text>();
            view.JoinAddressField = new GameObject("Address").AddComponent<InputField>();
            view.JoinPortField = new GameObject("Port").AddComponent<InputField>();
            foreach (Component part in new Component[] { view.StatusLabel, view.JoinAddressField, view.JoinPortField })
            {
                part.transform.SetParent(_panel.transform);
            }
            view.JoinAddressField.text = "127.0.0.1";
            view.JoinPortField.text = (_nextPort - 1).ToString();
            yield return null;
            view.Join();
            yield return Until(() => CharacterSources.Current is RemoteCharacterSource || view.StatusLabel.text.Contains("version"), VersionCheck.AnswerSeconds + 10.0f);
            Assert.AreEqual(same, CharacterSources.Current is RemoteCharacterSource, $"the panel says: {view.StatusLabel.text}");
            if (!same)
            {
                Assert.AreEqual(VersionCheck.Words(VersionCheck.Verdict.HostIsOlder), view.StatusLabel.text);
                yield return Until(() => !Client.IsClientStarted, 5.0f);
                Assert.IsFalse(Client.IsClientStarted, "turned away, but still connected");
            }
        }

        private NetworkManager Client => _managers[1];

        private IEnumerator Join(bool answers)
        {
            LogAssert.ignoreFailingMessages = true;
            ushort port = _nextPort++;
            NetworkManager server = Machine("Version Server");
            if (answers)
            {
                server.gameObject.AddComponent<VersionServer>();
            }
            Transport transport = server.TransportManager.Transport;
            transport.SetPort(port);
            transport.SetServerBindAddress("127.0.0.1", IPAddressType.IPv4);
            server.ServerManager.StartConnection(port);
            yield return Until(() => server.IsServerStarted, 20.0f);
            NetworkManager client = Machine("Version Joiner");
            client.TransportManager.Transport.SetPort(port);
            client.ClientManager.StartConnection("127.0.0.1", port);
            yield return Until(() => client.IsClientStarted, 20.0f);
            Assert.IsTrue(client.IsClientStarted, "setup: the player did not connect");
        }

        private NetworkManager Machine(string name)
        {
            GameObject go = Object.Instantiate(Resources.Load<GameObject>("CityX.Spike/SpikeNetworkManager"));
            go.name = name;
            _managers.Add(go.GetComponent<NetworkManager>());
            return _managers[_managers.Count - 1];
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            for (float until = Time.realtimeSinceStartup + seconds; !done() && Time.realtimeSinceStartup < until;)
            {
                yield return null;
            }
        }
    }
}
