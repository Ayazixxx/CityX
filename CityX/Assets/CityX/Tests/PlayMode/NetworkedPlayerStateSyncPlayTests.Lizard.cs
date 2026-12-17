using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>A lizard's claws and tail between two players (docs/SPECIES.md): the wound is the struck player's own machine's, and both see it; the tail's shield stands on both.</summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        [UnityTest]
        public IEnumerator AWoundThroughTheRelayBleedsOnThatPlayersOwnBodyAndIsSeenOnTheCopy()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            var real = _bOnB.GetComponent<PlayerVitals>();
            float before = real.Health;
            using (DamageContext.OpeningWounds(SpeciesTraits.LizardClawBleed))
            {
                DamageContext.Strike(_bOnA.GetComponent<PlayerVitals>(), 5.0f, _aOnA.transform.position, 0.0f, DamageKind.Physical, 0.0f);
            }
            yield return WaitUntil(() => Bleeding.IsOn(_bOnB.gameObject), "the wound to open on B's real body");
            Assert.IsFalse(Bleeding.IsOn(_bOnA.gameObject), "the copy bleeds its own health away");
            yield return WaitUntil(() => _bOnA.TryGetComponent(out Bleeding shown) && shown.enabled, "A's copy of B to be seen bleeding");
            yield return WaitUntil(() => real.Health < before - 5.0f - SpeciesTraits.LizardClawBleed, "B to lose more than the blow took");
            yield return WaitUntil(() => !Bleeding.IsOn(_bOnB.gameObject) && !_bOnA.GetComponent<Bleeding>().enabled, "the wound to close on both");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ACrouchedLizardsTailComesRoundOnTheCopyTakesTheShotAndGivesOutThereToo()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            foreach (Component body in new Component[] { _aOnA, _aOnB }) SpeciesBody.Wear(body.gameObject, Species.Lizard);
            _aOnA.GetComponent<PlayerInputReader>().enabled = false;
            var owner = _aOnA.GetComponent<PlayerLocomotion>();
            TailShield tail = _aOnA.GetComponent<TailShield>(), copy = _aOnB.GetComponent<TailShield>();
            System.Func<System.Func<bool>, System.Func<bool>> crouched = done => () =>
            {
                owner.Tick(new LocomotionInput { Crouch = true }, 1.0f / 60.0f);
                return done();
            };
            yield return WaitUntil(crouched(() => tail.Raised >= 1.0f && copy.Raised >= 1.0f), "the tail to come round on both machines");

            var vitals = _aOnA.GetComponent<PlayerVitals>();
            float health = vitals.Health, all = TailShield.HealthShare * vitals.MaxHealth;
            Vector3 ahead = _aOnB.transform.position + _aOnB.transform.forward * 8.0f + Vector3.up;
            Assert.AreEqual(HitResponse.Guarded, DamageContext.Strike(_aOnB.GetComponent<PlayerVitals>(), 0.5f * all, ahead, 0.0f, DamageKind.Bullet, 0.0f),
                "the shooter is not told that the tail stopped it");
            yield return WaitUntil(crouched(() => tail.Left < 0.9f && copy.Left < 0.9f), "both to see what the shot did to it");
            DamageContext.Strike(_aOnB.GetComponent<PlayerVitals>(), all, ahead, 0.0f, DamageKind.Bullet, 0.0f);
            yield return WaitUntil(crouched(() => tail.IsOut && copy.IsOut && copy.Raised <= 0.0f), "it to give out on both");
            Assert.AreEqual(health, vitals.Health, 0.01f, "the shots came through it");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }
    }
}
