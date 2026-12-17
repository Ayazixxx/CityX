using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.World;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Homes over real sockets (a server and players in this process, each with its own book): a room one player claims is theirs on the others'
    /// machines with its furniture, only they may furnish and open it, nobody is told what is kept in it, the server alone keeps the file, and a
    /// player who joins later is told.
    /// </summary>
    public sealed class NetworkedHomesPlayTests
    {
        private static ushort _nextPort = 46700;
        private const float TimeoutSeconds = 30.0f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<NetworkManager> _managers = new List<NetworkManager>();
        private string _folder;
        private CityWorld _world;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CityXTests", Path.GetRandomFileName());
            _world = new CityWorld(CitySeed.Default);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = true;
            foreach (NetworkManager m in _managers)
            {
                if (m == null) continue;
                LocalServer.Left(m.ClientManager.Connection.ClientId);
                if (m.ClientManager.Started) m.ClientManager.StopConnection();
                if (m.ServerManager.Started) m.ServerManager.StopConnection(true);
            }
            yield return null;
            foreach (NetworkedPlayerIdentity identity in UnityEngine.Object.FindObjectsByType<NetworkedPlayerIdentity>(FindObjectsSortMode.None))
            {
                if (identity != null) UnityEngine.Object.DestroyImmediate(identity.gameObject);
            }
            foreach (GameObject go in _made) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            _made.Clear();
            _managers.Clear();
            TakenFurniture.Shared.Clear();
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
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

        private (NetworkManager manager, HomesNetwork network) Machine(string name, HomeBook book)
        {
            GameObject go = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("CityX.Spike/SpikeNetworkManager"));
            go.name = name;
            _made.Add(go);
            var manager = go.GetComponent<NetworkManager>();
            _managers.Add(manager);
            var holder = new GameObject("HomesNetwork " + name);
            _made.Add(holder);
            var network = holder.AddComponent<HomesNetwork>();
            network.Manager = manager;
            network.Book = book;
            network.World = _world;
            return (manager, network);
        }

        private static IEnumerator Join(NetworkManager client, ushort port)
        {
            Transport t = client.TransportManager.Transport;
            t.SetPort(port);
            t.SetClientAddress("127.0.0.1");
            client.ClientManager.StartConnection("127.0.0.1", port);
            yield return WaitUntil(() => client.IsClientStarted && client.ClientManager.Connection.IsAuthenticated, client.name + " to join");
        }

        private IEnumerator Ask(HomesNetwork from, HomeRequest request, HomeReply[] reply)
        {
            reply[0] = null;
            from.Ask(request, answered => reply[0] = answered);
            yield return WaitUntil(() => reply[0] != null, $"an answer to {request.Ask}");
        }

        private static HomeRequest Request(HomeAsk ask, HomeRoom room) => new HomeRequest { Ask = ask, Building = room.Key.Building, Floor = room.Key.Floor };

        private static HomeRequest Place(HomeRoom room, string itemId, bool backWall)
        {
            PlacedFurniture piece = room.Settle(HomeFurniture.Find(itemId), new Vector2(room.Inside.center.x, backWall ? room.Inside.yMin : room.Inside.yMax), backWall ? 0.0f : 180.0f, true);
            HomeRequest request = Request(HomeAsk.Place, room);
            request.ItemId = itemId;
            request.X = piece.At.x;
            request.Z = piece.At.y;
            request.Yaw = piece.Yaw;
            return request;
        }

        /// <summary>
        /// A friend let in while the host is still choosing a character: the host's city, which keeps the homes and the hour, stands only later and
        /// nobody hears the friend's first question. They hear of both once they have a body, which is when the host's city is sure to be there.
        /// </summary>
        [UnityTest]
        public IEnumerator AFriendInTheCityBeforeTheHostHearsOfTheHomesAndTheHourWithTheirBody()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab");
            HomeRoom room = HomesPlayTests.EmptyRoom(_world);
            var kept = new HomeBook(() => new HomeFile(_folder));
            Assert.IsTrue(kept.Do(_world, Place(room, "furniture_bed", true), "a", "A").Ok, "setup: no home on the host");

            ushort port = _nextPort++;
            (NetworkManager server, HomesNetwork hostHomes) = Machine("Homes Server", kept);
            NetworkedTimeOfDay hostHour = Hour(server, 900.0f);
            hostHomes.enabled = hostHour.enabled = false;   // the host's city does not stand yet
            Transport st = server.TransportManager.Transport;
            st.SetPort(port);
            st.SetServerBindAddress("127.0.0.1", IPAddressType.IPv4);
            server.ServerManager.StartConnection(port);
            yield return WaitUntil(() => server.IsServerStarted, "the server to start");

            (NetworkManager friend, HomesNetwork homes) = Machine("Homes Friend", new HomeBook(null));
            NetworkedTimeOfDay hour = Hour(friend, 100.0f);
            yield return Join(friend, port);
            for (float until = Time.realtimeSinceStartup + 1.0f; Time.realtimeSinceStartup < until;) yield return null;
            Assert.IsFalse(hour.Follows || homes.NewsHeard > 0, "setup: somebody answered though no city stands");

            hostHomes.enabled = hostHour.enabled = true;
            yield return null;
            NetworkObject body = server.GetPooledInstantiated(prefab, room.ToWorld(room.Inside.center), Quaternion.identity, asServer: true);
            server.ServerManager.Spawn(body, server.ServerManager.Clients[friend.ClientManager.Connection.ClientId]);
            yield return WaitUntil(() => homes.Book.At(_world, room.Key) != null, "the friend to be told of the host's homes");
            yield return WaitUntil(() => hour.Follows, "the friend to be told the hour");
#else
            yield break;
#endif
        }

        private sealed class Sky : ISkyClock
        {
            public float TimeOfDay { get; set; }
            public float Pace => 1.0f;
            public float CycleSeconds => 2040.0f;
        }

        private NetworkedTimeOfDay Hour(NetworkManager manager, float startsAt)
        {
            var holder = new GameObject("NetworkedTimeOfDay " + manager.name);
            _made.Add(holder);
            var network = holder.AddComponent<NetworkedTimeOfDay>();
            network.Manager = manager;
            network.Target = new Sky { TimeOfDay = startsAt };
            return network;
        }

        [UnityTest]
        public IEnumerator ARoomOnePlayerClaimsIsTheirsOnEveryMachine([Values(false, true)] bool badLine)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab");
            HomeRoom room = HomesPlayTests.EmptyRoom(_world);
            Vector3 middle = room.ToWorld(room.Inside.center);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = middle + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(60.0f, 1.0f, 60.0f);
            _made.Add(floor);

            ushort port = _nextPort++;
            var kept = new HomeBook(() => new HomeFile(_folder));
            (NetworkManager server, HomesNetwork _) = Machine("Homes Server", kept);
            Transport st = server.TransportManager.Transport;
            st.SetPort(port);
            st.SetServerBindAddress("127.0.0.1", IPAddressType.IPv4);
            server.ServerManager.StartConnection(port);
            yield return WaitUntil(() => server.IsServerStarted, "the server to start");
            (NetworkManager a, HomesNetwork onA) = Machine("Homes Client A", new HomeBook(null));
            (NetworkManager b, HomesNetwork onB) = Machine("Homes Client B", new HomeBook(null));
            yield return Join(a, port);
            yield return Join(b, port);
            yield return WaitUntil(() => onA.Book.IsCopy && onB.Book.IsCopy, "both to take the server's homes");
            foreach ((NetworkManager client, string who) in new[] { (a, "a"), (b, "b") })
            {
                int id = client.ClientManager.Connection.ClientId;
                NetworkObject body = server.GetPooledInstantiated(prefab, middle + Vector3.up * 0.1f + (who == "a" ? Vector3.left : Vector3.right), Quaternion.identity, asServer: true);
                server.ServerManager.Spawn(body, server.ServerManager.Clients[id]);
                LocalServer.Plays(id, who);
            }
            if (badLine) _made.Add(BadLine.Between(server, a, b));

            var reply = new HomeReply[1];
            yield return Ask(onA, Place(room, "furniture_bed", true), reply);
            Assert.IsTrue(reply[0].Ok && reply[0].Claimed, reply[0].Text);
            yield return WaitUntil(() => onB.Book.At(_world, room.Key) != null, "player B to hear of the home");
            Assert.AreEqual("a", onB.Book.At(_world, room.Key).OwnerId);

            yield return Ask(onB, Place(room, "furniture_dresser", false), reply);
            Assert.IsFalse(reply[0].Ok, "player B furnished A's room");
            yield return Ask(onA, Place(room, "furniture_dresser", false), reply);
            Assert.IsTrue(reply[0].Ok, reply[0].Text);
            yield return WaitUntil(() => onB.Book.At(_world, room.Key).Pieces.Count == 2, "player B to see the dresser");
            int dresser = onB.Book.At(_world, room.Key).Pieces.Find(piece => piece.ItemId == "furniture_dresser").Id;

            HomeRequest put = Request(HomeAsk.Put, room);
            put.Piece = dresser;
            put.Entry = new BagEntry { ItemId = ItemRegistry.TShirt };
            yield return Ask(onA, put, reply);
            Assert.IsTrue(reply[0].Ok, reply[0].Text);
            Assert.AreEqual(1, reply[0].Stored.Count);
            HomeRequest open = Request(HomeAsk.Open, room);
            open.Piece = dresser;
            yield return Ask(onB, open, reply);
            Assert.IsFalse(reply[0].Ok, "player B looked into A's dresser");
            Assert.IsEmpty(reply[0].Stored);

            HomeRoom far = null;
            for (int id = room.Key.Building + 1; far == null; id++)
            {
                HomeRoom other = HomeRoom.Of(_world.Plan.Buildings[id], 0);
                if (other != null && Vector3.Distance(other.ToWorld(other.Inside.center), middle) > 200.0f) far = other;
            }
            yield return Ask(onB, Place(far, "furniture_bed", true), reply);
            Assert.IsFalse(reply[0].Ok, "a room claimed from across the city");

            (NetworkManager c, HomesNetwork onC) = Machine("Homes Client C", new HomeBook(null));
            yield return Join(c, port);
            yield return WaitUntil(() => onC.Book.At(_world, room.Key) != null, "the late joiner to be told of the home");
            foreach (HomesNetwork machine in new[] { onA, onB, onC })
            {
                HomeSave home = machine.Book.At(_world, room.Key);
                Assert.AreEqual(2, home.Pieces.Count);
                Assert.IsTrue(home.Pieces.TrueForAll(piece => piece.Stored.Count == 0), "a machine is told what is kept in the home");
            }
            List<HomeSave> saved = new HomeFile(_folder).Load();
            Assert.AreEqual(1, saved.Count);
            Assert.AreEqual(ItemRegistry.TShirt, saved[0].Pieces.Find(piece => piece.Id == dresser).Stored[0].ItemId);

            HomeRequest take = Request(HomeAsk.Take, room);
            take.Piece = dresser;
            take.ItemId = ItemRegistry.TShirt;
            yield return Ask(onA, take, reply);
            Assert.AreEqual(ItemRegistry.TShirt, reply[0].Given.ItemId);
            foreach (int piece in new[] { dresser, kept.At(_world, room.Key).Pieces[0].Id })
            {
                HomeRequest up = Request(HomeAsk.TakeUp, room);
                up.Piece = piece;
                yield return Ask(onA, up, reply);
                Assert.IsTrue(reply[0].Gives, reply[0].Text);
            }
            yield return WaitUntil(() => onB.Book.At(_world, room.Key) == null && onC.Book.At(_world, room.Key) == null, "the others to hear the room is nobody's again");

            // Both put a bed down there in the same moment: it is one's, and the other is told no.
            HomeReply toA = null, toB = null;
            onA.Ask(Place(room, "furniture_bed", true), answered => toA = answered);
            onB.Ask(Place(room, "furniture_bed", true), answered => toB = answered);
            yield return WaitUntil(() => toA != null && toB != null, "both to be answered");
            Assert.AreNotEqual(toA.Ok, toB.Ok, "the room went to both players, or to neither");
            string owner = toA.Ok ? "a" : "b";
            yield return WaitUntil(() => onA.Book.At(_world, room.Key)?.OwnerId == owner && onB.Book.At(_world, room.Key)?.OwnerId == owner, "both to hear whose room it is");
#else
            yield break;
#endif
        }
    }
}
