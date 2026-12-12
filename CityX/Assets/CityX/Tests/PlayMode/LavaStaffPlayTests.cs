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
    /// The lava staff on the real body (docs/STAFFS.md; owner, 2026-12-10: "works like the water staff that sprays liquid but this liquid
    /// doesnt cause knockback it does more damage and causes burn damage"): held on a body in its line it ticks its damage and nothing off the
    /// line; held on a player it hurts them and sets them alight and they burn on after, but they are neither thrown nor pushed; it leaves
    /// pools cooling where it lands on the ground; another player's copy shows the pour on its staff and the bodies in it alight.
    /// </summary>
    public sealed class LavaStaffPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();

        private sealed class Dummy : MonoBehaviour, IDamageable
        {
            /// <summary>The lava's own ticks (the burning it leaves ticks on beside them, far weaker: those are <see cref="Burned"/>).</summary>
            public float Taken;
            public int Hits;
            public float Burned;

            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                if (amount >= LavaJetRules.DamagePerTick * 0.5f)
                {
                    Taken += amount;
                    Hits++;
                }
                else
                {
                    Burned += amount;
                }
                return HitResponse.Landed;
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            foreach (LiquidJet jet in Object.FindObjectsByType<LiquidJet>(FindObjectsSortMode.None)) Object.Destroy(jet.gameObject);
            FireScene.Clear();
        }

        private GameObject Body(Vector3 at, float yawDegrees = 0.0f)
        {
#if UNITY_EDITOR
            if (_made.Count == 0)
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
                ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
                _made.Add(ground);
            }
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                at, Quaternion.Euler(0.0f, yawDegrees, 0.0f));
            _made.Add(player);
            player.GetComponent<PlayerInputReader>().enabled = false;
            if (player.GetComponent<LavaJetCaster>() == null)
            {
                player.AddComponent<LavaJetCaster>();
            }
            return player;
#else
            return null;
#endif
        }

        private StaffItem Staff()
        {
#if UNITY_EDITOR
            GameObject model = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/LavaStaff.prefab"));
            Assert.IsNotNull(model, "no LavaStaff.prefab -- rebuild the scene");
            _made.Add(model);
            return model.GetComponent<StaffItem>();
#else
            return null;
#endif
        }

        private Dummy Target(Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = at;
            go.transform.localScale = new Vector3(0.6f, 1.0f, 0.6f);
            _made.Add(go);
            return go.AddComponent<Dummy>();
        }

        /// <summary>
        /// Holds (or not) the staff's click for <paramref name="seconds"/>, the crosshair on <paramref name="at"/>, or straight ahead of the
        /// body at chest height 4 m out (lava is thrown: that near, its pour has hardly begun to fall).
        /// </summary>
        private static IEnumerator Hold(GameObject player, IEquippableStaff staff, bool held, float seconds, Vector3? at = null)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds; t += Step)
            {
                Vector3 eye = player.transform.position + Vector3.up * 2.4f - player.transform.forward * 4.0f;
                Vector3 aim = at ?? player.transform.position + Vector3.up * 1.8f + player.transform.forward * 4.0f;
                staff.Tick(held, eye, (aim - eye).normalized, player, Step);
                locomotion.Tick(new LocomotionInput { YawDegrees = player.transform.eulerAngles.y }, Step);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator HeldOnABodyInItsLineItTicksItsDamageAndNothingOffTheLine()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            var vitals = player.GetComponent<PlayerVitals>();
            Dummy ahead = Target(new Vector3(0.0f, 2.2f, 4.0f));
            Dummy beside = Target(new Vector3(3.0f, 2.2f, 4.0f));
            yield return Hold(player, staff, false, 0.3f);
            float mana = vitals.Mana;
            yield return Hold(player, staff, true, 1.0f);
            Assert.AreEqual(LavaJetRules.TicksIn(1.0f - Step), ahead.Hits, 1, "the body in the pour should be hit every third of a second");
            Assert.AreEqual(ahead.Hits * LavaJetRules.DamagePerTick, ahead.Taken, 0.01f, "each tick is the lava's");
            Assert.AreEqual(0, beside.Hits, "the body beside the line should be untouched");
            Assert.Less(vitals.Mana, mana - LavaJetRules.ManaPerSecond * 0.8f, "the pour should drink mana");
            Assert.IsTrue(FireScene.IsBurning(ahead), "the body in the pour is not alight");
            Assert.Greater(ahead.Burned, 0.0f, "alight, it is not burning");
            Assert.IsFalse(FireScene.IsBurning(beside));
        }

        [UnityTest]
        public IEnumerator HeldOnAPlayerItBurnsThemAndTheyBurnOnButTheyAreNeitherThrownNorPushed()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            GameObject victim = Body(new Vector3(0.0f, 0.0f, 6.0f), 180.0f);
            var ragdoll = victim.GetComponent<Ragdoll>();
            var victimVitals = victim.GetComponent<PlayerVitals>();
            Assert.IsNotNull(ragdoll, "setup: the body has no ragdoll");
            yield return Hold(player, staff, false, 0.5f);
            Vector3 stood = victim.transform.position;
            float healthBefore = victimVitals.Health;
            yield return Hold(player, staff, true, 1.5f);
            Assert.IsFalse(ragdoll.IsLimp, "lava throws nobody limp");
            Vector3 moved = victim.transform.position - stood;
            Assert.Less(new Vector2(moved.x, moved.z).magnitude, 0.2f, "lava pushes nobody");
            float poured = healthBefore - victimVitals.Health;
            Assert.Greater(poured, LavaJetRules.DamagePerTick * 3.0f, "a second and a half of lava hurt less than three ticks of it");
            Assert.IsTrue(FireScene.IsBurning(victimVitals), "the lava did not set them alight");

            // Let go: they burn on, and it goes on hurting them.
            float after = victimVitals.Health;
            yield return Hold(player, staff, false, 2.0f);
            Assert.IsTrue(FireScene.IsBurning(victimVitals), "they did not burn on after the lava left them");
            Assert.Less(victimVitals.Health, after - 1.0f, "burning on did not hurt");
            yield return Hold(player, staff, false, LavaJetRules.BurnSeconds);
            Assert.IsFalse(FireScene.IsBurning(victimVitals), "they never went out");
        }

        /// <summary>
        /// Lava is thrown (owner, 2026-12-12: "when you aim it upward then it goes up initially then downward with the gravity like actual
        /// lava would behave"): aimed up it comes down far off, on whoever stands there, and somebody in the air on the line of aim, whom a
        /// beam would have hit, is not touched.
        /// </summary>
        [UnityTest]
        public IEnumerator AimedUpItComesDownOnWhoeverStandsWhereItLandsAndNotOnTheLineOfAim()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            var caster = player.GetComponent<LavaJetCaster>();
            Vector3 from = Vector3.zero, aimed = Vector3.zero;
            caster.Fired += evt =>
            {
                if (evt.Kind == LiquidJetCaster.JetAimed)
                {
                    from = evt.Origin;
                    aimed = evt.Direction;
                }
            };
            Vector3 up = player.transform.position + Vector3.up * 2.0f + (player.transform.forward + Vector3.up * 0.6f).normalized * 300.0f;
            yield return Hold(player, staff, true, 0.5f, up);
            LavaJet jet = Object.FindObjectsByType<LavaJet>(FindObjectsSortMode.None)[0];
            Assert.Greater(aimed.y, 0.4f, "setup: the staff is not aimed up");
            Assert.IsTrue(jet.Lands, "aimed up over open ground, the lava never came down");
            Vector3 landing = jet.Landing;
            Assert.Less(landing.y, 0.1f, "it did not come down to the ground");
            float away = new Vector2(landing.x - from.x, landing.z - from.z).magnitude;
            Assert.That(away, Is.InRange(10.0f, 18.0f), "thrown up at that angle it should land a good way off, and not past a thrown thing's reach");
            yield return Hold(player, staff, false, 0.3f);

            Dummy under = Target(new Vector3(landing.x, 1.0f, landing.z));
            Dummy onTheLine = Target(from + aimed * (away * 0.6f));
            yield return Hold(player, staff, true, 1.0f, up);
            Assert.GreaterOrEqual(under.Hits, 2, "the body the lava comes down on is not hit");
            Assert.IsTrue(FireScene.IsBurning(under), "nor alight");
            Assert.AreEqual(0, onTheLine.Hits, "a body in the air on the line of aim was hit: the lava still goes as a beam");
            Assert.IsFalse(FireScene.IsBurning(onTheLine));
        }

        [UnityTest]
        public IEnumerator PouredOnTheGroundItLeavesPoolsThatCoolAndGo()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            Vector3 ground = new Vector3(0.0f, 0.0f, 5.0f);
            yield return Hold(player, staff, true, 1.0f, ground);
            var caster = player.GetComponent<LavaJetCaster>();
            Assert.IsTrue(caster.IsSpraying);
            LavaJet jet = Object.FindObjectsByType<LavaJet>(FindObjectsSortMode.None)[0];
            Assert.IsTrue(jet.IsRunning, "the pour should be drawn");
            Assert.IsTrue(jet.Lands, "aimed at the ground, the pour never landed");
            Assert.Less(jet.Landing.y, 0.1f);
            int lying = jet.PoolsLying;
            Assert.Greater(lying, 4, "it left no pools where it landed");
            yield return Hold(player, staff, false, 0.3f);
            Assert.IsFalse(caster.IsSpraying, "letting go should stop the pour");
            Assert.IsFalse(jet.IsRunning);
            yield return new WaitForSeconds(LavaJet.PoolLifeMost + 0.5f);
            Assert.AreEqual(0, jet.PoolsLying, "the pools never cooled away");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyShowsThePourOnItsStaffAndTheBodiesInItAlight()
        {
            GameObject owner = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(owner, ItemInstanceData.None);
            GameObject copy = Body(new Vector3(20.0f, 0.0f, 0.0f));
            StaffItem copyStaff = Staff();
            copyStaff.MountCosmetic(copy);
            Dummy inTheCopys = Target(new Vector3(20.0f, 2.2f, 4.0f));
            var ownerCaster = owner.GetComponent<LavaJetCaster>();
            var copyCaster = copy.GetComponent<LavaJetCaster>();
            var sent = new List<AbilityEvent>();
            ownerCaster.Fired += evt =>
            {
                sent.Add(evt);
                copyCaster.PlayRemote(evt);
            };
            yield return Hold(owner, staff, true, 0.5f);
            Assert.IsTrue(sent.Exists(e => e.Kind == LiquidJetCaster.JetStarted), "the copy was never told the pour started");
            Assert.Greater(sent.FindAll(e => e.Kind == LiquidJetCaster.JetAimed).Count, 2, "the copy should be told where the pour points, again and again");
            LavaJet copyJet = null;
            foreach (LavaJet jet in Object.FindObjectsByType<LavaJet>(FindObjectsSortMode.None))
            {
                if (jet.transform.IsChildOf(copy.transform)) copyJet = jet;
            }
            Assert.IsNotNull(copyJet, "no pour on the copy's staff");
            Assert.IsTrue(copyJet.IsRunning, "the copy's pour should run");
            Assert.IsTrue(copy.GetComponent<PlayerLocomotion>().StaffCasting, "the copy's staff should be held out");
            Assert.IsTrue(FireScene.IsBurning(inTheCopys), "the body in the copy's pour is not shown alight");
            Assert.AreEqual(0.0f, inTheCopys.Taken + inTheCopys.Burned, "a copy's pour hurt someone: only the pourer's own machine does");
            yield return Hold(owner, staff, false, 0.2f);
            Assert.IsTrue(sent.Exists(e => e.Kind == LiquidJetCaster.JetStopped));
            Assert.IsFalse(copyJet.IsRunning, "the copy's pour should stop with the wearer's");
        }
    }
}
