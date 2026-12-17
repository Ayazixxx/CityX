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
    /// The water staff on the real body (docs/STAFFS.md): held on a body in its line it ticks 3 damage every third of a second and nothing off
    /// the line; held on a player it throws them limp and pushes them along; the staff is thrust out while it sprays and the jet stops when it
    /// is let go, or when the mana runs out; another player's copy shows the jet on its staff, pointed where the wearer points it.
    /// </summary>
    public sealed class WaterStaffPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();

        private sealed class Dummy : MonoBehaviour, IDamageable
        {
            public float Taken;
            public int Hits;
            public CityX.Core.BlowElement MadeOf;

            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Taken += amount;
                Hits++;
                MadeOf = DamageContext.Element;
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
            foreach (WaterJet jet in Object.FindObjectsByType<WaterJet>(FindObjectsSortMode.None)) Object.Destroy(jet.gameObject);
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
            if (player.GetComponent<WaterJetCaster>() == null)
            {
                player.AddComponent<WaterJetCaster>();
            }
            return player;
#else
            return null;
#endif
        }

        private StaffItem Staff()
        {
#if UNITY_EDITOR
            GameObject model = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/WaterStaff.prefab"));
            Assert.IsNotNull(model, "no WaterStaff.prefab -- rebuild the scene");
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
        /// Holds (or not) the staff's click for <paramref name="seconds"/>, the crosshair straight ahead of the body at chest height 7 m out
        /// (the staff aims at what the crosshair is on, so it is put on the bodies as a player would).
        /// </summary>
        private static IEnumerator Hold(GameObject player, IEquippableStaff staff, bool held, float seconds, System.Action each = null, Vector3? at = null)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds; t += Step)
            {
                Vector3 eye = player.transform.position + Vector3.up * 2.4f - player.transform.forward * 4.0f;
                // Five metres out: the jet is thrown, and that near it has hardly begun to fall.
                Vector3 chestAhead = at ?? player.transform.position + Vector3.up * 1.8f + player.transform.forward * 5.0f;
                staff.Tick(held, eye, (chestAhead - eye).normalized, player, Step);
                locomotion.Tick(new LocomotionInput { YawDegrees = player.transform.eulerAngles.y }, Step);
                each?.Invoke();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator HeldOnABodyInItsLineItTicksThreeDamageAndNothingOffTheLine()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            var vitals = player.GetComponent<PlayerVitals>();
            // On the jet's line: the staff's head is held out at about chest height and the crosshair, straight ahead, is level with it.
            Dummy ahead = Target(new Vector3(0.0f, 2.2f, 5.0f));
            Dummy beside = Target(new Vector3(3.0f, 2.2f, 5.0f));
            yield return Hold(player, staff, false, 0.3f);
            float mana = vitals.Mana;
            yield return Hold(player, staff, true, 1.0f);
            Assert.AreEqual(WaterJetRules.TicksIn(1.0f - Step), ahead.Hits, 1, "the body in the jet should be hit every third of a second");
            Assert.AreEqual(ahead.Hits * WaterJetRules.DamagePerTick, ahead.Taken, 0.01f, "each tick is 3");
            Assert.AreEqual(0, beside.Hits, "the body beside the line should be untouched");
            Assert.AreEqual(CityX.Core.BlowElement.Water, ahead.MadeOf, "the jet is no water to a robot");
            Assert.Less(vitals.Mana, mana - WaterJetRules.ManaPerSecond * 0.8f, "the jet should drink mana");
        }

        /// <summary>The stream is half a metre thick either side of its middle: where it lands on a wall, that is past the wall.</summary>
        [UnityTest]
        public IEnumerator LandingOnAThinWallItDoesNotTouchWhoeverStandsRightBehindIt()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0.0f, 2.0f, 5.0f);
            wall.transform.localScale = new Vector3(8.0f, 4.0f, 0.1f);
            _made.Add(wall);
            Dummy behind = Target(new Vector3(0.0f, 2.2f, 5.4f));
            Physics.SyncTransforms();
            yield return Hold(player, staff, true, 1.0f);
            Assert.AreEqual(0, behind.Hits, "the jet reached through the wall it landed on");
            Object.Destroy(wall);
            yield return Hold(player, staff, true, 0.5f);
            Assert.Greater(behind.Hits, 0, "with the wall gone it still does not reach them");
        }

        /// <summary>
        /// A burning body loses health on the machine of whoever set it alight. There another player's water is only shown, and has to put it out
        /// all the same.
        /// </summary>
        [UnityTest]
        public IEnumerator AnotherPlayersJetPutsOutABodySetAlightHere()
        {
            GameObject copy = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.MountCosmetic(copy);
            yield return null;
            Vector3 tip = StaffItem.TipOf(copy.GetComponent<PlayerLocomotion>()).position;
            Dummy burning = Target(tip + Vector3.forward * 4.0f);
            Physics.SyncTransforms();
            FireScene.SetAlight(burning, null, 10.0f);
            Assert.IsTrue(FireScene.IsBurning(burning), "setup: it does not burn");
            copy.GetComponent<WaterJetCaster>().PlayRemote(new AbilityEvent(LiquidJetCaster.JetStarted, tip, Vector3.forward));
            Assert.IsFalse(FireScene.IsBurning(burning), "the water another player holds on it did not put it out here");
            Assert.AreEqual(0, burning.Hits, "another player's jet hurt it here");
        }

        [UnityTest]
        public IEnumerator HeldOnAPlayerItThrowsThemLimpAndPushesThemAlong()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            GameObject victim = Body(new Vector3(0.0f, 0.0f, 6.0f), 180.0f);
            var ragdoll = victim.GetComponent<Ragdoll>();
            Assert.IsNotNull(ragdoll, "setup: the body has no ragdoll");
            yield return Hold(player, staff, false, 0.5f);
            float zBefore = victim.transform.position.z;
            float healthBefore = victim.GetComponent<PlayerVitals>().Health;
            yield return Hold(player, staff, true, 0.5f);
            Assert.IsTrue(ragdoll.IsLimp, "the jet should throw a player limp");
            yield return Hold(player, staff, true, 1.5f);
            Assert.Greater(ragdoll.Torso.position.z, zBefore + 1.0f, "the jet should push the body along while it is down");
            Assert.Less(victim.GetComponent<PlayerVitals>().Health, healthBefore, "and hurt a little");
        }

        [UnityTest]
        public IEnumerator TheStaffIsThrustOutWhileSprayingAndTheJetStopsWhenLetGoOrOutOfMana()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            var caster = player.GetComponent<WaterJetCaster>();
            var locomotion = player.GetComponent<PlayerLocomotion>();
            yield return Hold(player, staff, true, 0.5f);
            Assert.IsTrue(caster.IsSpraying);
            Assert.IsTrue(locomotion.StaffCasting, "the staff should be held out while it sprays");
            Assert.Greater(locomotion.StaffRaise, 0.9f);
            WaterJet jet = Object.FindObjectsByType<WaterJet>(FindObjectsSortMode.None)[0];
            Assert.IsTrue(jet.IsRunning, "the jet should be drawn");
            yield return Hold(player, staff, false, 0.3f);
            Assert.IsFalse(caster.IsSpraying, "letting go should stop the jet");
            Assert.IsFalse(jet.IsRunning);
            Assert.Less(locomotion.StaffRaise, 0.1f, "and the staff should come back down");

            var vitals = player.GetComponent<PlayerVitals>();
            Assert.IsTrue(vitals.TrySpendMana(vitals.Mana - 1.0f));
            yield return Hold(player, staff, true, 0.1f);
            Assert.IsTrue(caster.IsSpraying, "with a little mana it sprays");
            yield return Hold(player, staff, true, 0.5f);
            Assert.IsFalse(caster.IsSpraying, "out of mana, the jet should stop");
        }

        /// <summary>
        /// The jet is thrown (owner, 2026-12-12): aimed up it comes down far off, on whoever stands there, and somebody in the air on the
        /// line of aim, whom a straight jet would have hit, is not touched.
        /// </summary>
        [UnityTest]
        public IEnumerator AimedUpItComesDownOnWhoeverStandsWhereItLandsAndNotOnTheLineOfAim()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(player, ItemInstanceData.None);
            var caster = player.GetComponent<WaterJetCaster>();
            Vector3 from = Vector3.zero, aimed = Vector3.zero;
            caster.Fired += evt =>
            {
                if (evt.Kind == LiquidJetCaster.JetAimed)
                {
                    from = evt.Origin;
                    aimed = evt.Direction;
                }
            };
            Vector3 up = player.transform.position + Vector3.up * 2.0f + (player.transform.forward + Vector3.up * 0.45f).normalized * 300.0f;
            yield return Hold(player, staff, true, 0.5f, null, up);
            WaterJet jet = Object.FindObjectsByType<WaterJet>(FindObjectsSortMode.None)[0];
            Assert.Greater(aimed.y, 0.3f, "setup: the staff is not aimed up");
            Assert.IsTrue(jet.Lands, "aimed up over open ground, the water never came down");
            Vector3 landing = jet.Landing;
            Assert.Less(landing.y, 0.1f, "it did not come down to the ground");
            float away = new Vector2(landing.x - from.x, landing.z - from.z).magnitude;
            Assert.That(away, Is.InRange(18.0f, 33.0f), "thrown up at that angle it should land far off, and not past a thrown thing's reach");
            yield return Hold(player, staff, false, 0.3f);

            Dummy under = Target(new Vector3(landing.x, 1.0f, landing.z));
            Dummy onTheLine = Target(from + aimed * (away * 0.6f));
            yield return Hold(player, staff, true, 1.0f, null, up);
            Assert.GreaterOrEqual(under.Hits, 2, "the body the water comes down on is not hit");
            Assert.AreEqual(0, onTheLine.Hits, "a body in the air on the line of aim was hit: the water still goes straight");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyShowsTheJetOnItsStaffPointedWhereTheWearerPointsIt()
        {
            GameObject owner = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(owner, ItemInstanceData.None);
            GameObject copy = Body(new Vector3(20.0f, 0.0f, 0.0f));
            StaffItem copyStaff = Staff();
            copyStaff.MountCosmetic(copy);
            var ownerCaster = owner.GetComponent<WaterJetCaster>();
            var copyCaster = copy.GetComponent<WaterJetCaster>();
            var sent = new List<AbilityEvent>();
            ownerCaster.Fired += evt =>
            {
                sent.Add(evt);
                copyCaster.PlayRemote(evt);
            };
            yield return Hold(owner, staff, true, 0.5f);
            Assert.IsTrue(sent.Exists(e => e.Kind == WaterJetCaster.JetStarted), "the copy was never told the jet started");
            Assert.Greater(sent.FindAll(e => e.Kind == WaterJetCaster.JetAimed).Count, 2, "the copy should be told where the jet points, again and again");
            WaterJet copyJet = null;
            foreach (WaterJet jet in Object.FindObjectsByType<WaterJet>(FindObjectsSortMode.None))
            {
                if (jet.transform.IsChildOf(copy.transform)) copyJet = jet;
            }
            Assert.IsNotNull(copyJet, "no jet on the copy's staff");
            Assert.IsTrue(copyJet.IsRunning, "the copy's jet should run");
            Assert.IsTrue(copy.GetComponent<PlayerLocomotion>().StaffCasting, "the copy's staff should be held out");
            yield return Hold(owner, staff, false, 0.2f);
            Assert.IsTrue(sent.Exists(e => e.Kind == WaterJetCaster.JetStopped));
            Assert.IsFalse(copyJet.IsRunning, "the copy's jet should stop with the wearer's");
        }
    }
}
