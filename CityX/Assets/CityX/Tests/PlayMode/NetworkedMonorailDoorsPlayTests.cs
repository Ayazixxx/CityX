using System;
using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using FishNet.Managing;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A monorail car's doors opened from inside, over real sockets (a server and two clients in this process): the release on one
    /// player's machine reaches the server and every other player (Character.MonorailDoorsNetwork), which open the same doors from the
    /// same moment. The multiplayer-first rule: anything a player does, the others see.
    /// </summary>
    public sealed class NetworkedMonorailDoorsPlayTests
    {
        private static ushort _nextPort = 48100;
        private const float TimeoutSeconds = 20.0f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<NetworkManager> _managers = new List<NetworkManager>();
        private CityWorld _worldBefore;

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
            foreach (GameObject go in _made) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            _made.Clear();
            _managers.Clear();
            MonorailDoors.Shared.Clear();
            MonorailDoors.Shared.Relay = null;
            SignalClock.Shared = null;
            CurrentWorld.Instance = _worldBefore;
            LogAssert.ignoreFailingMessages = false;
        }

        private static IEnumerator WaitUntil(Func<bool> done, string what)
        {
            float start = Time.realtimeSinceStartup;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup - start, TimeoutSeconds, $"timed out waiting for {what}");
                yield return null;
            }
        }

        private NetworkManager Manager(string name)
        {
            GameObject prefab = Resources.Load<GameObject>("CityX.Spike/SpikeNetworkManager");
            Assert.IsNotNull(prefab, "missing SpikeNetworkManager prefab -- run CityX/Spike/Rebuild Spike Assets");
            GameObject go = UnityEngine.Object.Instantiate(prefab);
            go.name = name;
            _made.Add(go);
            var manager = go.GetComponent<NetworkManager>();
            _managers.Add(manager);
            return manager;
        }

        private MonorailDoorsNetwork Doors(NetworkManager manager)
        {
            var go = new GameObject("MonorailDoorsNetwork " + manager.name);
            _made.Add(go);
            var doors = go.AddComponent<MonorailDoorsNetwork>();
            doors.Manager = manager;
            return doors;
        }

        private IEnumerator Join(NetworkManager client, ushort port)
        {
            Transport t = client.TransportManager.Transport;
            t.SetPort(port);
            t.SetClientAddress("127.0.0.1");
            client.ClientManager.StartConnection("127.0.0.1", port);
            yield return WaitUntil(() => client.IsClientStarted && client.ClientManager.Connection.IsAuthenticated, client.name + " to join");
        }

        [UnityTest]
        public IEnumerator DoorsOpenedInACarOnOneMachineOpenOnTheOthers()
        {
            LogAssert.ignoreFailingMessages = true;
            _worldBefore = CurrentWorld.Instance;
            CurrentWorld.Instance = new CityWorld(CitySeed.Default);
            SignalClock.Shared = () => 1000.0;
            MonorailDoors.Shared.Clear();
            ushort port = _nextPort++;
            NetworkManager server = Manager("Train Doors Server");
            Transport st = server.TransportManager.Transport;
            st.SetPort(port);
            st.SetServerBindAddress("127.0.0.1", IPAddressType.IPv4);
            server.ServerManager.StartConnection(port);
            yield return WaitUntil(() => server.IsServerStarted, "the server to start");
            Doors(server);

            NetworkManager a = Manager("Train Doors Client A");
            NetworkManager b = Manager("Train Doors Client B");
            MonorailDoorsNetwork onA = Doors(a);
            MonorailDoorsNetwork onB = Doors(b);
            yield return Join(a, port);
            yield return Join(b, port);

            onA.Send(0, 1, 2, -1, 999.5);   // what MonorailDoors.Release does on A's machine, through its relay
            yield return WaitUntil(() => onB.Heard > 0, "player B to hear player A open the doors");
            Assert.AreEqual(1.0, MonorailDoors.Shared.Open(0, 1, 2, -1, 999.5 + MonorailTimetable.DoorSeconds + 1.0), 1e-9,
                "the doors player A opened are not open");

            // A release that names no car is dropped by the server: nobody hears it.
            int heard = onB.Heard;
            onA.Send(0, 1, 7, -1, 1000.0);
            onA.Send(0, 1, 3, 1, 1000.0);
            yield return WaitUntil(() => onB.Heard > heard, "player B to hear the second release");
            for (int i = 0; i < 30; i++) yield return null;   // (time for anything more to come)
            Assert.AreEqual(heard + 1, onB.Heard, "a release of a car that is not was passed on");
            Assert.Greater(MonorailDoors.Shared.Open(0, 1, 3, 1, 1000.0 + MonorailTimetable.DoorSeconds), 0.99, "the good release after it was lost");
        }
    }
}
