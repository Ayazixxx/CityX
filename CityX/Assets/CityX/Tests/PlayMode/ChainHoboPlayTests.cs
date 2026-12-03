using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A hobo with a chain on the real bodies (docs/CHAIN.md; owner, 2026-12-02: "make chain users use jump attacks and also add that to the chain users
    /// movesets ingame"): he fights the chain's way because a chain is what he holds; from a little outside its reach he jumps in and brings it down out
    /// of the air, held for its tell first; it lands on a player who stands there, and misses one who dashes aside once the tell shows.
    /// </summary>
    public sealed class ChainHoboPlayTests
    {
        private const float Dt = 1.0f / 60.0f;

        /// <summary>From outside his lash's reach, inside his leap's.</summary>
        private const float LeapsFrom = 5.2f;

        /// <summary>A person's answer to a tell, seconds.</summary>
        private const float Reaction = 0.25f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private PlayerVitals _player;
        private SwordsmanBrain _hobo;

        private SoulsAttack _blow;
        private bool _offTheGround;
        private float _clock, _told, _highest;
        private int _hits;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
        }

        private IEnumerator SetUp(float turnedAway = 0.0f)
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            _made.Add(ground);
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);   // facing him
            _made.Add(player);
            player.GetComponent<PlayerInputReader>().enabled = false;
            _player = player.GetComponent<PlayerVitals>();
            _player.InfiniteHealth = true;
            Inventory bag = player.GetComponent<Inventory>() ?? player.AddComponent<Inventory>();
            bag.ItemPrefabs = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>().ItemPrefabs;

            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Hobos/Hobo_1_Chain.prefab");
            Assert.IsNotNull(prefab, "Hobo_1_Chain.prefab is missing -- rebuild the scene");
            var at = new Vector3(0.0f, 0.05f, LeapsFrom);
            Quaternion facing = Quaternion.Euler(0.0f, 180.0f + turnedAway, 0.0f);
            GameObject hobo = Object.Instantiate(prefab, at, facing);
            _made.Add(hobo);
            _hobo = hobo.GetComponent<SwordsmanBrain>();
            _hobo.Seed = 20261202;
            _hobo.CalmArmedShare = 1.0f;
            var legs = hobo.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 60 && (_hobo.Combat == null || !_hobo.Combat.IsEquipped || !legs.IsGrounded); i++)
            {
                yield return null;
            }
            Assert.IsTrue(_hobo.Combat != null && _hobo.Combat.IsEquipped && _hobo.Combat.IsOneHanded, "setup: the chain is not in his hand");
            Assert.IsTrue(legs.IsGrounded, "setup: he is not on the ground");
            hobo.transform.SetPositionAndRotation(at, facing);   // (calm, he may have wandered a step)
            Physics.SyncTransforms();
#else
            Assert.Ignore("the prefabs can only be loaded by path inside the editor");
            yield break;
#endif
        }

        /// <summary>Sure to leap whenever he may, he is set on the player; his first blow is watched until it is over.</summary>
        private IEnumerator WatchHisFirstBlow(bool dashesAside)
        {
            DuelistStyle leaper = DuelistStyle.Chain.Copy();
            leaper.LeapInChance = 1.0f;
            _hobo.FightBy(leaper);
            _hobo.Target = _player;

            SoulsSwordCombat his = _hobo.Combat;
            var legs = _hobo.GetComponent<PlayerLocomotion>();
            var playerLegs = _player.GetComponent<PlayerLocomotion>();
            _blow = null;
            _told = -1.0f;
            _highest = 0.0f;
            _hits = 0;
            his.AttackStarted += attack =>
            {
                if (_blow != null) return;
                _blow = attack;
                _offTheGround = !legs.IsGrounded;
            };
            his.Telegraphed += (attack, seconds) =>
            {
                if (_told < 0.0f) _told = _clock;
            };
            _player.Hit += from => _hits++;
            bool dashed = !dashesAside;
            for (_clock = 0.0f; _clock < 5.0f && (_blow == null || his.IsCommitted); _clock += Dt)
            {
                if (!dashed && _told >= 0.0f && _clock - _told >= Reaction)
                {
                    dashed = true;
                    playerLegs.StartDash(Vector3.right);
                }
                playerLegs.Tick(default, Dt);
                _player.TickHitstun(Dt);
                yield return null;
                _highest = Mathf.Max(_highest, _hobo.transform.position.y);
            }
            Assert.IsNotNull(_blow, "from a little outside his reach he never attacked");
            Assert.AreSame(his.ChainAirAttack, _blow, $"his blow was {_blow.Animation}, not the one out of the air");
            Assert.IsTrue(_offTheGround, "it was thrown on the ground");
            Assert.GreaterOrEqual(_told, 0.0f, "the blow out of the air had no tell");
            Debug.Log($"CityX chain hobo: blow told {_told:0.00} s in, over {_clock:0.00} s in, {_highest:0.00} m up; hits {_hits}");
        }

        /// <summary>Faced, or come upon from behind (he turns round before he leaps).</summary>
        [UnityTest]
        public IEnumerator FromALittleOutsideItsReachHeJumpsInAndBringsTheChainDown([Values(0.0f, 180.0f)] float turnedAway)
        {
            yield return SetUp(turnedAway);
            Assert.AreSame(DuelistStyle.Chain, _hobo.FightsBy, "with a chain in his hand he does not fight the chain's way");
            int glints = AttackGlint.Shown;
            yield return WatchHisFirstBlow(dashesAside: false);
            Assert.Greater(_highest, 0.5f, "he hardly left the ground");
            Assert.Greater(AttackGlint.Shown, glints, "the chain did not glint");
            Assert.AreEqual(1, _hits, "the blow did not land once on a player standing still");
        }

        [UnityTest]
        public IEnumerator APlayerWhoDashesAsideOnceItShowsIsNotHit()
        {
            yield return SetUp();
            yield return WatchHisFirstBlow(dashesAside: true);
            Assert.AreEqual(0, _hits, "the blow followed a player who dashed aside");
        }

        /// <summary>The style is the weapon's, not the man's: traded a knife for the chain, he fights the knife's way from then on (and dashes no more than any hobo).</summary>
        [UnityTest]
        public IEnumerator HeFightsAsTheWeaponInHisHandIsFoughtWith()
        {
            yield return SetUp();
            Assert.AreSame(DuelistStyle.Chain, _hobo.FightsBy);
            var carried = _hobo.GetComponent<CarriedLoot>();
            Assert.IsTrue(carried.SpendOne(ItemRegistry.Chain), "setup: the chain is not among his things");
            carried.Insert(0, ItemRegistry.KitchenKnife);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
            Assert.AreEqual(ItemRegistry.KitchenKnife, _hobo.BladeItemId, "setup: the knife is not in his hand");
            Assert.AreSame(DuelistStyle.Knife, _hobo.FightsBy, "with a knife in his hand he still fights as with the chain");
            Assert.IsFalse(_hobo.CanDash, "a hobo can dash");
        }
    }
}
