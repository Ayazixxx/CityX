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
    /// The Venom Staff (docs/STAFFS.md; owner, 2026-12-12: "a poison version of the water and lava staff that functions the same but it
    /// shoots a purple poison liquid"): held on a player it hurts them and poisons them, and the poison goes on after the jet leaves them,
    /// but they are neither thrown nor pushed; another player's copy shows the jet on its staff.
    /// </summary>
    public sealed class VenomStaffPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            foreach (LiquidJet jet in Object.FindObjectsByType<LiquidJet>(FindObjectsSortMode.None)) Object.Destroy(jet.gameObject);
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
            if (player.GetComponent<VenomJetCaster>() == null)
            {
                player.AddComponent<VenomJetCaster>();   // (Player.prefab is the bare body: the scene's player and NetworkedPlayer.prefab are wired)
            }
            return player;
#else
            return null;
#endif
        }

        private StaffItem Staff()
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/VenomStaff.prefab");
            Assert.IsNotNull(prefab, "no VenomStaff.prefab -- rebuild the scene");
            GameObject model = Object.Instantiate(prefab);
            _made.Add(model);
            return model.GetComponent<StaffItem>();
#else
            return null;
#endif
        }

        /// <summary>Holds (or not) the staff's click for <paramref name="seconds"/>, the crosshair straight ahead of the body at chest height 5 m out.</summary>
        private static IEnumerator Hold(GameObject player, IEquippableStaff staff, bool held, float seconds)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds; t += Step)
            {
                Vector3 eye = player.transform.position + Vector3.up * 2.4f - player.transform.forward * 4.0f;
                Vector3 aim = player.transform.position + Vector3.up * 1.8f + player.transform.forward * 5.0f;
                staff.Tick(held, eye, (aim - eye).normalized, player, Step);
                locomotion.Tick(new LocomotionInput { YawDegrees = player.transform.eulerAngles.y }, Step);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator HeldOnAPlayerItHurtsAndPoisonsThemAndThePoisonGoesOnButTheyAreNeitherThrownNorPushed()
        {
            GameObject player = Body(Vector3.zero);
            StaffItem staff = Staff();
            Assert.IsInstanceOf<VenomStaff>(staff);
            staff.OnEquip(player, ItemInstanceData.None);
            GameObject victim = Body(new Vector3(0.0f, 0.0f, 5.0f), 180.0f);
            var ragdoll = victim.GetComponent<Ragdoll>();
            var victimVitals = victim.GetComponent<PlayerVitals>();
            var vitals = player.GetComponent<PlayerVitals>();
            yield return Hold(player, staff, false, 0.5f);
            Vector3 stood = victim.transform.position;
            float healthBefore = victimVitals.Health;
            float mana = vitals.Mana;
            yield return Hold(player, staff, true, 1.5f);
            Assert.IsTrue(player.GetComponent<VenomJetCaster>().IsSpraying, "held, the staff does not spray");
            VenomJet jet = Object.FindObjectsByType<VenomJet>(FindObjectsSortMode.None)[0];
            Assert.IsTrue(jet.IsRunning, "the jet should be drawn");
            Assert.IsFalse(ragdoll.IsLimp, "venom throws nobody limp");
            Vector3 moved = victim.transform.position - stood;
            Assert.Less(new Vector2(moved.x, moved.z).magnitude, 0.2f, "venom pushes nobody");
            Assert.Greater(healthBefore - victimVitals.Health, VenomJetRules.DamagePerTick * 3.0f, "a second and a half of venom hurt less than three ticks of it");
            Assert.Less(vitals.Mana, mana - VenomJetRules.ManaPerSecond, "the jet should drink mana");
            var poison = victim.GetComponent<PoisonEffect>();
            Assert.IsTrue(poison != null && poison.IsActive, "the venom did not poison them");

            // Let go: the poison goes on hurting them, and then runs out.
            float after = victimVitals.Health;
            yield return Hold(player, staff, false, 2.0f);
            Assert.IsFalse(jet.IsRunning, "letting go should stop the jet");
            Assert.Less(victimVitals.Health, after - VenomJetRules.PoisonPerSecond, "the poison did not go on hurting after the jet left them");
            yield return Hold(player, staff, false, VenomJetRules.PoisonSeconds);
            poison = victim.GetComponent<PoisonEffect>();
            Assert.IsTrue(poison == null || !poison.IsActive, "the poison never ran out");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyShowsTheJetOnItsStaffAndStopsWithTheWearers()
        {
            GameObject owner = Body(Vector3.zero);
            StaffItem staff = Staff();
            staff.OnEquip(owner, ItemInstanceData.None);
            GameObject copy = Body(new Vector3(20.0f, 0.0f, 0.0f));
            StaffItem copyStaff = Staff();
            copyStaff.MountCosmetic(copy);
            var ownerCaster = owner.GetComponent<VenomJetCaster>();
            var copyCaster = copy.GetComponent<VenomJetCaster>();
            var sent = new List<AbilityEvent>();
            ownerCaster.Fired += evt =>
            {
                sent.Add(evt);
                copyCaster.PlayRemote(evt);
            };
            yield return Hold(owner, staff, true, 0.5f);
            Assert.IsTrue(sent.Exists(e => e.Kind == LiquidJetCaster.JetStarted), "the copy was never told the jet started");
            Assert.Greater(sent.FindAll(e => e.Kind == LiquidJetCaster.JetAimed).Count, 2, "the copy should be told where the jet points, again and again");
            VenomJet copyJet = null;
            foreach (VenomJet jet in Object.FindObjectsByType<VenomJet>(FindObjectsSortMode.None))
            {
                if (jet.transform.IsChildOf(copy.transform)) copyJet = jet;
            }
            Assert.IsNotNull(copyJet, "no jet on the copy's staff");
            Assert.IsTrue(copyJet.IsRunning, "the copy's jet should run");
            Assert.IsTrue(copy.GetComponent<PlayerLocomotion>().StaffCasting, "the copy's staff should be held out");
            yield return Hold(owner, staff, false, 0.2f);
            Assert.IsTrue(sent.Exists(e => e.Kind == LiquidJetCaster.JetStopped));
            Assert.IsFalse(copyJet.IsRunning, "the copy's jet should stop with the wearer's");
        }
    }
}
