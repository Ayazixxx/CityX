using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// What a lizard person can do (docs/SPECIES.md; the owner's, 2026-12-14), on the real body: what its bare claws hit goes on bleeding, and crouched it
    /// holds its tail before it as a shield that takes so much and then gives out for a while.
    /// </summary>
    public sealed class LizardPlayTests
    {
        private const float Frame = 1.0f / 60.0f;

        private readonly List<GameObject> _made = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _made.Add(ground);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
        }

#if UNITY_EDITOR
        private PlayerVitals Body(string species, Vector3 at)
        {
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), at, Quaternion.identity);
            _made.Add(body);
            body.GetComponent<PlayerInputReader>().enabled = false;
            if (body.GetComponent<TailShield>() == null) body.AddComponent<TailShield>();
            SpeciesBody.Wear(body, species);
            return body.GetComponent<PlayerVitals>();
        }

        private static IEnumerator Hold(PlayerVitals body, bool crouched, float seconds)
        {
            var locomotion = body.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds; t += Frame)
            {
                locomotion.Tick(new LocomotionInput { Crouch = crouched }, Frame);
                yield return null;
            }
        }

        /// <summary>On a ladder or a wall nothing steps the crouch: gone to crouched, the tail stayed before the body, and stopped every blow, all the way up.</summary>
        [UnityTest]
        public IEnumerator SomethingElseHavingTheBodyTheTailGoesBack()
        {
            PlayerVitals lizard = Body(Species.Lizard, Vector3.zero);
            yield return Hold(lizard, true, 1.0f);
            var tail = lizard.GetComponent<TailShield>();
            Assert.Greater(tail.Raised, 0.9f, "setup: crouched, it is not raised");
            var locomotion = lizard.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < 1.0f; t += Frame)
            {
                locomotion.ComeOutOfTheCrouch(Frame);   // what PlayerInputReader does on a ladder
                yield return null;
            }
            Assert.IsFalse(locomotion.IsCrouching, "it is still crouched");
            Assert.Less(tail.Raised, 0.1f, "the tail is still before it");
        }

        private static HitResponse Shoot(PlayerVitals body, float amount, Vector3 toward)
        {
            return DamageContext.Strike(body, amount, body.transform.position + toward * 8.0f + Vector3.up * 1.5f, 0.0f, DamageKind.Bullet, 0.0f);
        }

        private static float Bled(PlayerVitals body, float seconds)
        {
            float before = body.Health;
            Assert.IsTrue(body.TryGetComponent(out Bleeding wound), "there is no wound");
            for (float t = 0.0f; t < seconds; t += 0.1f) wound.Tick(0.1f);
            return before - body.Health;
        }

        /// <summary>One bare-handed blow at <paramref name="target"/>, a step ahead.</summary>
        private static void Claw(PlayerVitals from, PlayerVitals target)
        {
            var melee = from.GetComponent<MeleeAttacker>();
            float before = target.Health;
            Assert.IsTrue(melee.TryAttack());
            for (float t = 0.0f; t < 1.2f && target.Health >= before; t += Frame) melee.Tick(Frame);
            Assert.Less(target.Health, before, "setup: the blow did not land");
        }

        [UnityTest]
        public IEnumerator WhatItsBareClawsHitGoesOnBleedingAndWhatAHumansFistsHitDoesNot()
        {
            PlayerVitals lizard = Body(Species.Lizard, Vector3.zero), human = Body(Species.Human, new Vector3(6.0f, 0.0f, 0.0f));
            PlayerVitals clawed = Body(Species.Human, new Vector3(0.0f, 0.0f, 1.3f)), punched = Body(Species.Human, new Vector3(6.0f, 0.0f, 1.3f));
            yield return null;
            yield return null;
            Claw(lizard, clawed);
            Claw(human, punched);
            Assert.IsTrue(Bleeding.IsOn(clawed.gameObject), "claws opened no wound");
            Assert.IsFalse(Bleeding.IsOn(punched.gameObject), "fists opened one");
            clawed.GetComponent<Bleeding>().enabled = false;   // the test's own time from here

            float all = SpeciesTraits.LizardClawBleed * Bleeding.Seconds;
            Assert.AreEqual(all, Bled(clawed, Bleeding.Seconds + 2.0f), 0.01f, "it did not lose what a wound loses, or went on after it had closed");
            Assert.IsFalse(Bleeding.IsOn(clawed.gameObject));
        }

        [UnityTest]
        public IEnumerator AnotherBlowKeepsItOpenNoRobotHasAnyAndItTakesNobodysLife()
        {
            PlayerVitals human = Body(Species.Human, Vector3.zero), robot = Body(Species.Robot, Vector3.right * 4.0f), blocking = Body(Species.Human, Vector3.right * 8.0f);
            yield return null;
            using (DamageContext.OpeningWounds(1.0f))
            {
                foreach (PlayerVitals body in new[] { human, robot }) DamageContext.Strike(body, 1.0f, body.transform.position + Vector3.forward, 0.0f, DamageKind.Physical, 0.0f);
                blocking.Roll = () => 0.0f;
                blocking.StartBlock();
                DamageContext.Strike(blocking, 1.0f, blocking.transform.position + Vector3.forward, 0.0f, DamageKind.Physical, 0.0f);
            }
            Assert.IsFalse(Bleeding.IsOn(robot.gameObject), "a robot bleeds");
            Assert.IsFalse(Bleeding.IsOn(blocking.gameObject), "a blow that was blocked opened a wound");
            Assert.AreEqual(0.0f, DamageContext.Bleed, "the next blow of anyone's would open one");

            human.GetComponent<Bleeding>().enabled = false;
            Assert.AreEqual(3.0f, Bled(human, 3.0f), 0.01f);
            Bleeding.Open(human, 1.0f);
            Assert.AreEqual(4.0f, Bled(human, 10.0f), 0.51f, "a second blow did not begin the wound's time again, or it bled twice as fast");

            human.TakeDamage(human.Health - 2.0f);
            Bleeding.Open(human, 5.0f);
            Bled(human, 10.0f);
            Assert.IsFalse(human.IsDead, "a wound finished somebody");
            Assert.AreEqual(1.0f, human.Health, 0.01f);
        }

        [UnityTest]
        public IEnumerator ACivilianBleedsTooAndIsLeftAlive()
        {
            var body = new GameObject("Passer-by");
            _made.Add(body);
            IDamageable civilian = body.AddComponent<Civilian>();
            yield return null;
            using (DamageContext.OpeningWounds(2.0f)) DamageContext.Strike(civilian, Civilian.MaxHealth - 4.0f, Vector3.forward, 0.0f, DamageKind.Physical, 0.0f);
            var wound = body.GetComponent<Bleeding>();
            Assert.IsNotNull(wound, "no wound");
            for (int i = 0; i < 60; i++) wound.Tick(0.1f);
            Assert.AreEqual(1.0f, body.GetComponent<Civilian>().Health, 0.01f);
            Assert.IsTrue(civilian.IsAlive);
        }

        [UnityTest]
        public IEnumerator CrouchedItsTailStopsWhatComesAtItsFrontAndNothingFromBehind()
        {
            PlayerVitals lizard = Body(Species.Lizard, Vector3.zero), human = Body(Species.Human, Vector3.right * 5.0f);
            yield return Hold(lizard, false, 0.3f);
            float whole = lizard.Health;
            Assert.AreEqual(HitResponse.Landed, Shoot(lizard, 5.0f, Vector3.forward), "standing, the tail is behind it");

            yield return Hold(lizard, true, 0.8f);
            yield return Hold(human, true, 0.8f);
            var tail = lizard.GetComponent<TailShield>();
            Assert.AreEqual(1.0f, tail.Raised, 1e-3f, "crouched, the tail did not come round");
            Assert.IsTrue(lizard.GuardsAgainst(lizard.transform.position + Vector3.forward * 5.0f));
            float health = lizard.Health;
            Assert.AreEqual(HitResponse.Guarded, Shoot(lizard, 10.0f, Vector3.forward));
            Assert.AreEqual(health, lizard.Health, 0.01f, "it came through the tail");
            Assert.AreEqual(1.0f - 10.0f / (TailShield.HealthShare * lizard.MaxHealth), tail.Left, 0.01f);
            Assert.AreEqual(HitResponse.Landed, Shoot(lizard, 10.0f, Vector3.back), "the tail stopped a shot in the back");
            Assert.AreEqual(HitResponse.Landed, Shoot(human, 10.0f, Vector3.forward), "a human has one too");

            var sway = SpeciesBody.On(lizard.gameObject).Parts.GetComponent<TailSway>();
            sway.Pose();
            Transform tip = sway.Root;
            while (tip.childCount > 0 && tip.GetChild(0).name.StartsWith("TailBone")) tip = tip.GetChild(0);
            Vector3 at = lizard.transform.InverseTransformPoint(tip.position);
            Assert.Greater(at.z, 0.3f, "its tip is not before the body");
            Assert.Greater(at.x, 0.1f, "it does not come across the front");

            yield return Hold(lizard, false, 0.8f);
            Assert.AreEqual(0.0f, tail.Raised, 1e-3f);
            sway.Pose();
            Assert.Less(lizard.transform.InverseTransformPoint(tip.position).z, 0.0f, "standing again, the tail did not go back");
            Assert.Less(lizard.Health, whole);
        }

        [UnityTest]
        public IEnumerator ItGivesOutGoesBackAndCannotBeRaisedAgainUntilItsTimeIsUp()
        {
            PlayerVitals lizard = Body(Species.Lizard, Vector3.zero);
            yield return Hold(lizard, true, 1.0f);
            var tail = lizard.GetComponent<TailShield>();
            float all = TailShield.HealthShare * lizard.MaxHealth, health = lizard.Health;
            Shoot(lizard, 0.7f * all, Vector3.forward);
            Assert.IsFalse(tail.IsOut);
            Assert.AreEqual(HitResponse.Guarded, Shoot(lizard, 0.7f * all, Vector3.forward), "the blow that breaks it is stopped whole");
            Assert.AreEqual(health, lizard.Health, 0.01f);
            Assert.IsTrue(tail.IsOut, "it has taken more than it can and has not given out");
            Assert.AreEqual(HitResponse.Landed, Shoot(lizard, 1.0f, Vector3.forward), "it still stops blows");

            yield return Hold(lizard, true, 0.6f);
            Assert.AreEqual(0.0f, tail.Raised, 1e-3f, "it has not gone back");
            for (float t = 0.0f; t < TailShield.GaveOutSeconds; t += 0.1f) tail.Step(0.1f);
            Assert.IsFalse(tail.IsOut);
            Assert.AreEqual(1.0f, tail.Raised, 1e-3f, "still crouched, it does not come round again when it can");
            Assert.AreEqual(1.0f, tail.Left, 1e-3f);
        }

        [UnityTest]
        public IEnumerator HurtItMendsOnceItIsLeftAloneAndIsGoneWithTheSpecies()
        {
            PlayerVitals lizard = Body(Species.Lizard, Vector3.zero);
            yield return Hold(lizard, true, 1.0f);
            var tail = lizard.GetComponent<TailShield>();
            Shoot(lizard, 0.5f * TailShield.HealthShare * lizard.MaxHealth, Vector3.forward);
            Assert.AreEqual(0.5f, tail.Left, 0.01f);
            for (float t = 0.0f; t < TailShield.MendsAfterSeconds - 0.2f; t += 0.1f) tail.Step(0.1f);
            Assert.AreEqual(0.5f, tail.Left, 0.02f, "it mended while it was being struck");
            for (float t = 0.0f; t < TailShield.MendSeconds; t += 0.1f) tail.Step(0.1f);
            Assert.AreEqual(1.0f, tail.Left, 0.01f);

            SpeciesBody.Wear(lizard.gameObject, Species.Human);
            yield return Hold(lizard, true, 0.5f);
            Assert.IsNull(lizard.Tail, "a human was left with the lizard's shield");
            Assert.AreEqual(HitResponse.Landed, Shoot(lizard, 1.0f, Vector3.forward));
        }
#endif
    }
}
