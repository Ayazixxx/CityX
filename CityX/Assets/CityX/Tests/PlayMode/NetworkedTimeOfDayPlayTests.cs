using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using FishNet.Managing;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The time of day over real sockets (a server and players in this process, each machine with its own sky): a player who joins later sees the
    /// host's hour, not the one their own sky started at; /time from any player changes every sky; a forged time is refused. Owner, 2026-11-28:
    /// "in the multiplayer game, the time of day wasnt synced up".
    /// </summary>
    public sealed class NetworkedTimeOfDayPlayTests
    {
        private static ushort _nextPort = 47300;
        private const float TimeoutSeconds = 30.0f;

        /// <summary>Two skies following the same anchor are this close (a frame, and the ticks of two machines).</summary>
        private const float SameHourSeconds = 0.5f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<NetworkManager> _managers = new List<NetworkManager>();

        /// <summary>A sky that stands still on its own: whatever moves it is the session.</summary>
        private sealed class Sky : ISkyClock
        {
            public float TimeOfDay { get; set; }
            public float Pace => 1.0f;
            public float CycleSeconds => 2040.0f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = true;
            foreach (NetworkManager m in _managers)
            {
                if (m == null) continue;
                if (m.ClientManager.Started) m.ClientManager.StopConnection();
                if (m.ServerManager.Started) m.ServerManager.StopConnection(true);
            }
            yield return null;
            foreach (GameObject go in _made) if (go != null) Object.DestroyImmediate(go);
            _made.Clear();
            _managers.Clear();
            LogAssert.ignoreFailingMessages = false;
        }

        private static IEnumerator WaitUntil(System.Func<bool> done, string what)
        {
            float start = Time.realtimeSinceStartup;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup - start, TimeoutSeconds, $"timed out waiting for {what}");
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                yield return null;
            }
        }

        private (NetworkManager manager, Sky sky, NetworkedTimeOfDay network) Machine(string name, float startsAt)
        {
            GameObject prefab = Resources.Load<GameObject>("CityX.Spike/SpikeNetworkManager");
            Assert.IsNotNull(prefab, "missing SpikeNetworkManager prefab -- run CityX/Spike/Rebuild Spike Assets");
            GameObject go = Object.Instantiate(prefab);
            go.name = name;
            _made.Add(go);
            var manager = go.GetComponent<NetworkManager>();
            _managers.Add(manager);
            var sky = new Sky { TimeOfDay = startsAt };
            var networkObject = new GameObject("NetworkedTimeOfDay " + name);
            _made.Add(networkObject);
            var network = networkObject.AddComponent<NetworkedTimeOfDay>();
            network.Manager = manager;
            network.Target = sky;
            return (manager, sky, network);
        }

        private static IEnumerator Join(NetworkManager client, ushort port)
        {
            Transport t = client.TransportManager.Transport;
            t.SetPort(port);
            t.SetClientAddress("127.0.0.1");
            client.ClientManager.StartConnection("127.0.0.1", port);
            yield return WaitUntil(() => client.IsClientStarted && client.ClientManager.Connection.IsAuthenticated, client.name + " to join");
        }

        private IEnumerator Session(ushort port, (NetworkManager manager, Sky sky, NetworkedTimeOfDay network) host)
        {
            host.manager.TransportManager.Transport.SetPort(port);
            host.manager.ServerManager.StartConnection(port);
            yield return WaitUntil(() => host.manager.IsServerStarted, "the server to start");
            yield return Join(host.manager, port);
            yield return WaitUntil(() => host.network.Follows, "the host's own sky to follow the session");
        }

        [UnityTest]
        public IEnumerator APlayerWhoJoinsLaterSeesTheHostsHour()
        {
            ushort port = _nextPort++;
            var host = Machine("Host", 500.0f);
            yield return Session(port, host);
            yield return Wait(1.5f);
            Assert.Greater(host.sky.TimeOfDay, 501.0f, "the session's day does not go on");

            var late = Machine("Late", 100.0f);   // its own sky loaded at another hour
            yield return Join(late.manager, port);
            yield return WaitUntil(() => late.network.Follows, "the latecomer to be told the hour");
            yield return null;
            Assert.AreEqual(host.sky.TimeOfDay, late.sky.TimeOfDay, SameHourSeconds, "the latecomer's sky is at another hour than the host's");
            yield return Wait(1.0f);
            Assert.AreEqual(host.sky.TimeOfDay, late.sky.TimeOfDay, SameHourSeconds, "the two skies drifted apart");
        }

        [UnityTest]
        public IEnumerator TimeSetByAnyPlayerChangesEverySky()
        {
            ushort port = _nextPort++;
            var host = Machine("Host", 500.0f);
            var friend = Machine("Friend", 900.0f);
            yield return Session(port, host);
            yield return Join(friend.manager, port);
            yield return WaitUntil(() => friend.network.Follows, "the friend to be told the hour");

            friend.network.Send(1500.0f);
            yield return WaitUntil(() => Mathf.Abs(host.sky.TimeOfDay - 1500.0f) < 2.0f && Mathf.Abs(friend.sky.TimeOfDay - 1500.0f) < 2.0f,
                "the friend's /time to reach both skies");

            host.network.Send(200.0f);
            yield return WaitUntil(() => Mathf.Abs(friend.sky.TimeOfDay - 200.0f) < 2.0f, "the host's /time to reach the friend");
            Assert.AreEqual(host.sky.TimeOfDay, friend.sky.TimeOfDay, SameHourSeconds);
        }

        [UnityTest]
        public IEnumerator AForgedTimeIsRefused()
        {
            ushort port = _nextPort++;
            var host = Machine("Host", 500.0f);
            var friend = Machine("Friend", 500.0f);
            yield return Session(port, host);
            yield return Join(friend.manager, port);
            yield return WaitUntil(() => friend.network.Follows, "the friend to be told the hour");
            float before = host.sky.TimeOfDay;
            float start = Time.realtimeSinceStartup;

            friend.manager.ClientManager.Broadcast(new TimeOfDayOrder { TimeOfDay = float.NaN });
            friend.manager.ClientManager.Broadcast(new TimeOfDayOrder { TimeOfDay = -5.0f });
            friend.manager.ClientManager.Broadcast(new TimeOfDayOrder { TimeOfDay = 1.0e9f });
            yield return Wait(0.5f);
            float went = host.sky.TimeOfDay - before;
            Assert.AreEqual(Time.realtimeSinceStartup - start, went, SameHourSeconds, "a forged time moved the sky");
        }
    }
}
