using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Requested: "make it so shards and fireball and all the spells are visible to all players on multiplayer." Over REAL sockets, to a
    /// DIFFERENT player: a dedicated server and two clients, each with its own spawned body (the NetworkedPlayer.prefab every joining player
    /// is given, which now carries the spells). Player A uses each ability on their own body; player B's copy of A's body must show it, and
    /// A's own copy must not have it shown back at them.
    ///
    /// All the machines of this test share one Unity scene, so A's real projectiles and B's cosmetic copies are told apart by the projectiles'
    /// Cosmetic flag, not by where they are.
    /// </summary>
    public sealed class NetworkedAbilitySyncPlayTests
    {
        private const string NetworkedPlayerPrefabPath = "Assets/CityX/Character/NetworkedPlayer.prefab";
        private static ushort _nextPort = 44600;
        private const float TimeoutSeconds = 30.0f;

        private GameObject _ground;
        private GameObject _serverGo;
        private NetworkManager _server;
        private readonly List<GameObject> _clientGos = new List<GameObject>();
        private readonly List<NetworkManager> _clients = new List<NetworkManager>();

        private GameObject _ownerBody;    // player A's own body, as A's client holds it
        private GameObject _remoteBody;   // player B's client's copy of that same body

        /// <summary>A bare sword for the owner's spin to be allowed to start (the spin needs a sword in hand).</summary>
        private sealed class FakeSword : IEquippableWeapon
        {
            public float GetMeleeDamage() => 10.0f;
            public float MeleeCooldownSeconds => 0.6f;
            public void RegisterLandedMeleeHit() { }
            public bool CanThrow() => false;
            public float ThrowSpeed => 0.0f;
            public void Throw(GameObject player, Vector3 origin, Vector3 direction) { }
            public string MovesetId => ComboChain.Sword;
            public ComboStage? HeavyStage => null;
        }

        [SetUp]
        public void SetUp()
        {
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.name = "Ground";
            _ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = true;
            foreach (NetworkManager client in _clients)
            {
                if (client != null && client.ClientManager.Started) client.ClientManager.StopConnection();
            }
            if (_server != null && _server.ServerManager.Started) _server.ServerManager.StopConnection(true);
            yield return null;

            foreach (NetworkedPlayerIdentity identity in Object.FindObjectsByType<NetworkedPlayerIdentity>(FindObjectsSortMode.None))
            {
                if (identity != null) Object.DestroyImmediate(identity.gameObject);
            }
            foreach (FireballProjectile f in Object.FindObjectsByType<FireballProjectile>(FindObjectsSortMode.None)) Object.DestroyImmediate(f.gameObject);
            foreach (IceShardProjectile s in Object.FindObjectsByType<IceShardProjectile>(FindObjectsSortMode.None)) Object.DestroyImmediate(s.gameObject);
            foreach (SwordWaveProjectile w in Object.FindObjectsByType<SwordWaveProjectile>(FindObjectsSortMode.None)) Object.DestroyImmediate(w.gameObject);
            foreach (PoisonGasCloud c in Object.FindObjectsByType<PoisonGasCloud>(FindObjectsSortMode.None)) Object.DestroyImmediate(c.gameObject);
            foreach (GlacierSpikesField g in Object.FindObjectsByType<GlacierSpikesField>(FindObjectsSortMode.None)) Object.DestroyImmediate(g.gameObject);
            foreach (GameObject go in _clientGos)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _clientGos.Clear();
            _clients.Clear();
            if (_serverGo != null) Object.DestroyImmediate(_serverGo);
            if (_ground != null) Object.Destroy(_ground);
            LogAssert.ignoreFailingMessages = false;
        }

#if UNITY_EDITOR
        /// <summary>Brings up a dedicated server and two clients, each with a spawned body 2 m apart, and finds A's body on A's client and on B's.</summary>
        private IEnumerator BringUpTwoPlayers()
        {
            LogAssert.ignoreFailingMessages = true;

            GameObject managerPrefab = Resources.Load<GameObject>("CityX.Spike/SpikeNetworkManager");
            Assert.IsNotNull(managerPrefab, "missing SpikeNetworkManager prefab -- run CityX/Spike/Rebuild Spike Assets");
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NetworkedPlayerPrefabPath);
            Assert.IsNotNull(playerPrefab, "no NetworkedPlayer.prefab -- run CityX/Rebuild Massing Scene first");

            ushort port = _nextPort++;
            _serverGo = Object.Instantiate(managerPrefab);
            _serverGo.name = "Ability Server";
            _server = _serverGo.GetComponent<NetworkManager>();
            Transport serverTransport = _server.TransportManager.Transport;
            serverTransport.SetPort(port);
            serverTransport.SetServerBindAddress("127.0.0.1", IPAddressType.IPv4);
            _server.ServerManager.StartConnection(port);
            yield return WaitUntil(() => _server.IsServerStarted, "the server to start");

            for (int i = 0; i < 2; i++)
            {
                GameObject go = Object.Instantiate(managerPrefab);
                go.name = $"Ability Client {i}";
                NetworkManager client = go.GetComponent<NetworkManager>();
                _clientGos.Add(go);
                _clients.Add(client);
                Transport t = client.TransportManager.Transport;
                t.SetPort(port);
                t.SetClientAddress("127.0.0.1");
                client.ClientManager.StartConnection("127.0.0.1", port);
                yield return null;
            }
            yield return WaitUntil(() => _server.ServerManager.Clients.Count >= 2, "both clients to connect");

            var ids = new List<int>(_server.ServerManager.Clients.Keys);
            ids.Sort();
            for (int i = 0; i < 2; i++)
            {
                NetworkConnection connection = _server.ServerManager.Clients[ids[i]];
                NetworkObject body = _server.GetPooledInstantiated(playerPrefab, new Vector3(i * 4.0f, 0.5f, 0.0f), Quaternion.identity, asServer: true);
                _server.ServerManager.Spawn(body, connection);
            }
            yield return WaitUntil(
                () => _clients[0].ClientManager.Objects.Spawned.Count >= 2 && _clients[1].ClientManager.Objects.Spawned.Count >= 2,
                "both players to appear on both clients");

            NetworkObject ownerCopy = null;
            foreach (NetworkObject nob in _clients[0].ClientManager.Objects.Spawned.Values)
            {
                if (nob.IsOwner) ownerCopy = nob;
            }
            Assert.IsNotNull(ownerCopy, "client A never got ownership of its own body");
            NetworkObject remoteCopy = null;
            foreach (NetworkObject nob in _clients[1].ClientManager.Objects.Spawned.Values)
            {
                if (nob.ObjectId == ownerCopy.ObjectId) remoteCopy = nob;
            }
            Assert.IsNotNull(remoteCopy, "client B never received a copy of player A's body");
            Assert.IsFalse(remoteCopy.IsOwner, "client B should be merely watching player A's body");
            _ownerBody = ownerCopy.gameObject;
            _remoteBody = remoteCopy.gameObject;

            // EVERY MACHINE OF THIS TEST SHARES ONE SCENE, so the server's copy of each body and each client's copy of the other's stand inside
            // the real bodies. A cast on one machine hit another machine's copy of its own caster (a fireball leaving A's chest met the server's
            // copy of A), whose relay then hurt A for real, and A's next cast (the poison breath) was stunned out of happening: a flaky timeout.
            // In a game each machine has its own scene; here the copies, which only have to show things, are made untouchable.
            foreach (NetworkObject nob in Object.FindObjectsByType<NetworkObject>(FindObjectsSortMode.None))
            {
                if (nob == null || nob.GetComponent<NetworkedPlayerIdentity>() == null || nob.IsOwner)
                {
                    continue;
                }
                foreach (Collider c in nob.GetComponentsInChildren<Collider>(true))
                {
                    c.enabled = false;
                }
            }

            // A's own input reader would tick the abilities each frame; with no keyboard here the test ticks them itself.
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }
        }

        private static int CountCosmetic<T>(System.Func<T, bool> cosmetic) where T : Object
        {
            int n = 0;
            foreach (T t in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                if (cosmetic(t)) n++;
            }
            return n;
        }
#endif

        [UnityTest]
        public IEnumerator TheJoiningPlayersBodyHasTheSpellsAndTheSyncToo()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();
            foreach (GameObject body in new[] { _ownerBody, _remoteBody })
            {
                Assert.IsNotNull(body.GetComponent<NetworkedAbilitySync>(), "no ability sync on the body");
                Assert.IsNotNull(body.GetComponent<FireballCaster>(), "a joining player cannot cast the fireball");
                Assert.IsNotNull(body.GetComponent<IceShardCaster>(), "a joining player cannot cast ice shards");
                Assert.IsNotNull(body.GetComponent<SwordWaveCaster>(), "a joining player cannot throw the sword wave");
                Assert.IsNotNull(body.GetComponent<PoisonBreathCaster>(), "a joining player cannot blow poison gas");
                Assert.IsNotNull(body.GetComponent<PoisonBreathCaster>().CloudPrefab, "the poison gas has no prefab");
                Assert.IsNotNull(body.GetComponent<BloodrageAbility>(), "a joining player cannot use Bloodrage");
                Assert.IsNotNull(body.GetComponent<FireballCaster>().FireballPrefab, "the fireball has no prefab");
                Assert.IsNotNull(body.GetComponent<IceShardCaster>().ShardPrefab, "ice shards have no prefab");
                Assert.IsNotNull(body.GetComponent<SwordWaveCaster>().WavePrefab, "the sword wave has no prefab");
                Assert.IsNotNull(body.GetComponent<SelfSmiteAbility>(), "a joining player cannot cast Self Smite");
                Assert.IsNotNull(body.GetComponent<SelfSmiteAbility>().StrikeSound, "Self Smite has no thunder");
                Assert.IsNotNull(body.GetComponent<BodySizeAbility>(), "a joining player cannot Grow or Shrink");
            }
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AFireballAnIceVolleyAndASwordWaveOnOnePlayersBodyAreShownOnAnothersCopy()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();
            Vector3 chest = _ownerBody.transform.position + Vector3.up * 1.7f;

            // --- the fireball
            var fireball = _ownerBody.GetComponent<FireballCaster>();
            Assert.IsTrue(fireball.TryCast(chest, Vector3.forward, _ownerBody.GetComponentsInChildren<Collider>()));
            yield return WaitUntil(() => CountCosmetic<FireballProjectile>(f => f != null && f.Cosmetic) >= 1, "B to be shown A's fireball");
            Assert.AreEqual(1, CountCosmetic<FireballProjectile>(f => f.Cosmetic), "one cast, one copy");
            var remoteRaised = _remoteBody.GetComponent<RemoteAbilityPose>();
            Assert.IsNotNull(remoteRaised, "B's copy of A never raised its hand");
            Assert.IsNull(_ownerBody.GetComponent<RemoteAbilityPose>(), "A's own body was shown its own cast back");

            // --- the ice shards: four, one after another
            var ice = _ownerBody.GetComponent<IceShardCaster>();
            Assert.IsTrue(ice.TryCast(chest, Vector3.forward + Vector3.up * 0.2f, _ownerBody.GetComponentsInChildren<Collider>()));
            for (int i = 0; i < 60; i++)
            {
                ice.Tick(0.05f);
                yield return null;
            }
            yield return WaitUntil(() => CountCosmetic<IceShardProjectile>(s => s != null && s.Cosmetic) >= 4, "B to be shown all four of A's shards");
            Assert.AreEqual(4, CountCosmetic<IceShardProjectile>(s => s.Cosmetic), "a volley is four shards");
            Assert.AreEqual(4, CountCosmetic<IceShardProjectile>(s => !s.Cosmetic), "and A has its own four real ones");

            // --- the sword wave
            var wave = _ownerBody.GetComponent<SwordWaveCaster>();
            Assert.IsTrue(wave.TryCast(1.7f, Vector3.forward, _ownerBody.GetComponentsInChildren<Collider>()));
            for (int i = 0; i < 20; i++)
            {
                wave.Tick(0.05f);
                yield return null;
            }
            yield return WaitUntil(() => CountCosmetic<SwordWaveProjectile>(w => w != null && w.Cosmetic) >= 1, "B to be shown A's sword wave");

            // --- the poison breath: a cosmetic cloud on B's copy, which must poison nothing
            var gas = _ownerBody.GetComponent<PoisonBreathCaster>();
            Assert.IsTrue(gas.TryCast(chest, Vector3.forward, _ownerBody.GetComponentsInChildren<Collider>()));
            for (int i = 0; i < 30; i++)   // the scream winds up before the breath leaves the mouth: tick the owner's caster through it
            {
                gas.Tick(0.05f);
                yield return null;
            }
            yield return WaitUntil(() => CountCosmetic<PoisonGasCloud>(c => c != null && c.Cosmetic) >= 1, "B to be shown A's poison gas");
            Assert.AreEqual(1, CountCosmetic<PoisonGasCloud>(c => !c.Cosmetic), "and A has its own real cloud");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator BloodrageAndTheSwordSpinOnOnePlayersBodyAreShownOnAnothersCopy()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();

            // --- Bloodrage: the aura and the animations on B's copy of A, for as long as A's lasts
            var ownerRage = _ownerBody.GetComponent<BloodrageAbility>();
            var remoteRage = _remoteBody.GetComponent<BloodrageAbility>();
            Assert.IsTrue(ownerRage.TryActivate());
            yield return WaitUntil(() => remoteRage.IsActive, "B to be shown A's Bloodrage");
            Assert.IsNotNull(_remoteBody.transform.Find("BloodrageAura(Clone)"), "no red aura on B's copy of A");

            // --- the sword spin
            var ownerMelee = _ownerBody.GetComponent<MeleeAttacker>();
            var remoteMelee = _remoteBody.GetComponent<MeleeAttacker>();
            ownerMelee.EquippedWeapon = new FakeSword();
            // (A's locomotion is not ticking here, so it never reports grounded; the spin's own ground probe finds the floor 0.5 m below.)
            Assert.IsTrue(ownerMelee.TrySpinAttack(), "A's spin was refused");
            yield return WaitUntil(() => remoteMelee.IsShowingRemoteSpin, "B to be shown A's sword spin");
            Assert.IsFalse(_ownerBody.GetComponent<MeleeAttacker>().IsShowingRemoteSpin, "A's own body was shown its own spin back");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        /// <summary>
        /// Self Smite (2026-10-15): player A casts it; player B's copy of A plays the same animation under the same bolt, and is not held or
        /// hurt by it -- and A's own body is not shown its own cast a second time.
        /// </summary>
        [UnityTest]
        public IEnumerator SelfSmiteOnOnePlayersBodyIsShownOnAnothersCopy()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();
            var ownerSmite = _ownerBody.GetComponent<SelfSmiteAbility>();
            var remoteSmite = _remoteBody.GetComponent<SelfSmiteAbility>();
            Assert.IsTrue(ownerSmite.TryCast(), "A's Self Smite was refused");
            yield return WaitUntil(() => remoteSmite.IsActive, "B to be shown A's Self Smite");
            Assert.IsFalse(remoteSmite.HoldsTheBody, "B's copy of A is moved by the network, not held by the spell");
            Assert.IsNotNull(remoteSmite.Bolt, "no bolt over B's copy of A");
            Animator remoteAnimator = _remoteBody.GetComponentInChildren<Animator>();
            // Looked for every frame while the copy's move lasts: frames here are real time, slow with three machines in one process, and a
            // fixed count of them can outlast the whole 1.3 s clip.
            bool seen = false;
            for (int i = 0; i < 60 && remoteSmite.IsActive && !seen; i++)
            {
                yield return null;
                seen = remoteAnimator.GetCurrentAnimatorStateInfo(0).IsName(SelfSmiteMove.StateName)
                       || remoteAnimator.GetNextAnimatorStateInfo(0).IsName(SelfSmiteMove.StateName);
            }
            AnimatorStateInfo now = remoteAnimator.GetCurrentAnimatorStateInfo(0);
            Assert.IsTrue(seen,
                $"B's copy of A is not playing the animation ({remoteSmite.Seconds:0.00} s into the move: state {now.shortNameHash} at {now.normalizedTime:0.00}, Locomotion is " +
                $"{Animator.StringToHash("Locomotion")}, SelfSmite {Animator.StringToHash(SelfSmiteMove.StateName)}; animator enabled " +
                $"{remoteAnimator.isActiveAndEnabled}, speed {remoteAnimator.speed}, {_remoteBody.GetComponentsInChildren<Animator>(true).Length} animator(s), " +
                $"has the state {remoteAnimator.HasState(0, Animator.StringToHash(SelfSmiteMove.StateName))}, limp {_remoteBody.GetComponent<Ragdoll>()?.IsLimp}; " +
                $"copy health {_remoteBody.GetComponent<PlayerVitals>().Health:0} dead {_remoteBody.GetComponent<PlayerVitals>().IsDead}, owner health " +
                $"{_ownerBody.GetComponent<PlayerVitals>().Health:0} limp {_ownerBody.GetComponent<Ragdoll>()?.IsLimp}, copy at {_remoteBody.transform.position} " +
                $"scale {_remoteBody.transform.localScale.y:0.00}, owner at {_ownerBody.transform.position}; bodies in the scene " +
                $"{Object.FindObjectsByType<NetworkedPlayerIdentity>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length})");
            Assert.AreEqual(2, Object.FindObjectsByType<SelfSmiteBolt>(FindObjectsSortMode.None).Length,
                "one bolt for A's own cast and one on B's copy: no more (A was shown its own cast back), no fewer");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator GrowOnOnePlayersBodyIsShownOnAnothersCopyAndSoIsTheWayBack()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();
            var ownerSize = _ownerBody.GetComponent<BodySizeAbility>();
            var remoteSize = _remoteBody.GetComponent<BodySizeAbility>();
            Assert.IsNotNull(ownerSize, "the joining player's body cannot Grow");
            Assert.IsTrue(ownerSize.TryGrow(), "A's Grow was refused");
            yield return WaitUntil(() => remoteSize.SwirlsShown >= 1, "B to be shown A's cast");
            yield return WaitUntil(() => _remoteBody.transform.localScale.y > 9.5f, "B's copy of A to grow ten times (the size comes with the transform)");
            Assert.AreEqual(1, ownerSize.SwirlsShown, "A was shown its own cast back");
            Assert.AreEqual(BodySize.Spell.None, remoteSize.Size.Active, "B's copy of A cast nothing itself: its size is the network's");

            // A late joiner, or anyone, sees the giant come back down as it does.
            yield return WaitUntil(() => ownerSize.CanCast, "A's cooldown");
            Assert.IsTrue(ownerSize.TryGrow(), "Grow again should end it");
            yield return WaitUntil(() => _remoteBody.transform.localScale.y < 1.05f, "B's copy of A to come back to its own size");
            Assert.AreEqual(2, remoteSize.SwirlsShown, "B was not shown the way back");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        /// <summary>
        /// Glacier Spikes (2026-11-12, docs/GLACIER_SPIKES.md): player A casts it; B's copy of A grows the same field (the same line, length and
        /// seed, so the same crystals) and A is not shown its own cast back.
        /// </summary>
        [UnityTest]
        public IEnumerator GlacierSpikesOnOnePlayersBodyGrowTheSameFieldOnAnothersCopy()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();
            var ownerSpikes = _ownerBody.GetComponent<GlacierSpikesAbility>();
            var remoteSpikes = _remoteBody.GetComponent<GlacierSpikesAbility>();
            Assert.IsNotNull(ownerSpikes, "the joining player's body cannot cast Glacier Spikes");
            Assert.IsTrue(ownerSpikes.TryArm(), "A could not arm Glacier Spikes");
            ownerSpikes.Aim(_ownerBody.transform.forward);
            Assert.IsTrue(ownerSpikes.TryCast(), "A's Glacier Spikes was refused");
            GlacierSpikesField ownerField = ownerSpikes.LastField;
            yield return WaitUntil(() => remoteSpikes.LastField != null, "B to be shown A's Glacier Spikes");
            GlacierSpikesField remoteField = remoteSpikes.LastField;
            Assert.AreEqual(ownerField.Cast.Seed, remoteField.Cast.Seed, "B's copy grew another field");
            Assert.AreEqual(ownerField.Cast.Length, remoteField.Cast.Length, 0.01f);
            Assert.Less(Vector3.Distance(ownerField.Cast.Start, remoteField.Cast.Start), 0.01f);
            for (int i = 0; i < ownerField.Count; i++)
            {
                Assert.Less(Vector3.Distance(ownerField.PoseOf(i, 1.5f).Position, remoteField.PoseOf(i, 1.5f).Position), 0.01f, $"crystal {i} stands elsewhere on B's copy");
            }
            Assert.AreEqual(2, Object.FindObjectsByType<GlacierSpikesField>(FindObjectsSortMode.None).Length,
                "one field for A's own cast and one on B's copy: no more (A was shown its own cast back), no fewer");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        /// <summary>
        /// A ladder (2026-11-09, docs/SEWERS.md): player A gets on one; player B is told which, and B's copy of A takes hold of it with its
        /// own hands and feet, and lets go when A does.
        /// </summary>
        [UnityTest]
        public IEnumerator ALadderOnePlayerIsOnIsHeldByAnothersCopyOfThem()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();
            var owner = _ownerBody.GetComponent<PlayerLadder>();
            Assert.IsNotNull(owner, "the joining player has no ladder climbing: rebuild the scene (PlayerAbilityWiring)");
            var remote = _remoteBody.GetComponent<PlayerLocomotion>();
            Vector3 ahead = _ownerBody.transform.forward;
            ahead.y = 0.0f;
            ahead.Normalize();
            var ladder = new CityX.World.Ladder { Foot = _ownerBody.transform.position + ahead * 0.5f, Normal = -ahead, Height = 6.0f, TopOpen = false };
            owner.GetOn(ladder, false);
            yield return WaitUntil(() => remote.LadderWeight > 0.9f, "B's copy of A to take hold of the ladder");
            owner.LetGo(Vector3.zero);
            yield return WaitUntil(() => remote.LadderWeight < 0.05f, "B's copy of A to let go of it");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        /// <summary>
        /// The vault (2026-12-06, docs/CLIMBING.md): player A goes over a fence with the body's own move; player B is told, and B's copy of
        /// A plays the same clip, the same hand held on the top.
        /// </summary>
        [UnityTest]
        public IEnumerator AVaultOnePlayerMakesIsPlayedByAnothersCopyOfThem()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();
            var owner = _ownerBody.GetComponent<PlayerVaulting>();
            Assert.IsNotNull(owner, "the joining player cannot vault: rebuild the scene");
            var remote = _remoteBody.GetComponent<PlayerVaulting>();
            Vector3 feet = _ownerBody.transform.position;
            Vector3 ahead = _ownerBody.transform.forward;
            ahead.y = 0.0f;
            ahead.Normalize();
            // A fence a metre high, 1.2 m ahead and 0.2 m through, told to the vault as the probe would have found it.
            var fence = new VaultProbe.Vault
            {
                NearEdge = feet + ahead * 1.2f + Vector3.up * 1.0f,
                FarEdge = feet + ahead * 1.4f + Vector3.up * 1.0f,
                Land = feet + ahead * 2.1f,
                Height = feet.y + 1.0f,
                Normal = -ahead,
            };
            owner.Begin(fence);
            Assert.IsTrue(owner.PlaysTheClip, "setup: the fence is not vaulted with the body's own move");
            yield return WaitUntil(() => remote.ClipIsOn, "B's copy of A to play the vault");
            Assert.AreSame(owner.Clip, remote.Clip, "B's copy of A plays another vault");
            Assert.AreEqual(owner.ClipSideIsLeft, remote.ClipSideIsLeft, "B's copy of A goes over on the other hand");
            Assert.Less(Vector3.Distance(owner.ClipContact, remote.ClipContact), 0.01f, "B's copy of A puts its hand down somewhere else");
            Assert.IsFalse(remote.IsVaulting, "B's copy of A took the body over itself: where it goes comes with its transform");
            for (int i = 0; i < 300 && owner.IsVaulting; i++)
            {
                owner.Tick(1.0f / 60.0f);
                yield return null;
            }
            yield return WaitUntil(() => !remote.ClipIsOn, "B's copy of A to finish the vault");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        /// <summary>
        /// Gasoline a street from who spilled it is on the other player's ground too, as a fire lit there by a fireball is. (The machines share
        /// one scene and its ground here: what B is shown is poured on top of A's.)
        /// </summary>
        [UnityTest]
        public IEnumerator FireDownTheStreetFromAPlayerIsShownToTheOther()
        {
#if UNITY_EDITOR
            yield return BringUpTwoPlayers();
            Vector3 downTheStreet = new Vector3(0.0f, 0.0f, NetworkedAbilitySync.MaxOriginDistanceMetres + 30.0f);
            try
            {
                Assert.IsTrue(FireScene.Pour(downTheStreet, 0.2f), "setup: no ground there");
                yield return WaitUntil(() => FireScene.Instance.Field.LitresUnder(downTheStreet) > 0.3f, "B to be shown the gasoline");
            }
            finally
            {
                FireScene.Clear();
                Object.DestroyImmediate(FireScene.Instance.gameObject);
            }
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        // --- helpers ---

        private static IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Assert.Fail($"timed out after {TimeoutSeconds:0.#}s waiting for {what}");
                }
                yield return null;
            }
        }
    }
}
