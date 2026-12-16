using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The vitals half of the soulslike sword: stamina you can spend down to
    /// the last drop, recovery that pauses after spending, and a held guard
    /// that pays for what it stops -- and breaks when it cannot.
    /// </summary>
    public sealed class SoulsGuardVitalsTests
    {
        private GameObject _object;
        private PlayerVitals _vitals;
        private IDamageable _target;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Body");
            _vitals = _object.AddComponent<PlayerVitals>();
            // Everyone's 10% chance to stop a blow outright (Block Chance, 2026-10-14) would make these blocks random: never here.
            _vitals.Roll = () => 1.0f;
            _vitals.Revive();
            _target = _vitals;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_object);
        }

        [Test]
        public void CombatStaminaCanBeSpentPastZeroButNotFromZero()
        {
            Assert.IsTrue(_vitals.TrySpendCombatStamina(_vitals.MaxStamina - 5.0f, 0.5f));
            Assert.IsTrue(_vitals.TrySpendCombatStamina(40.0f, 0.5f), "refused a swing with stamina left");
            Assert.AreEqual(0.0f, _vitals.Stamina, 0.001f);
            Assert.IsFalse(_vitals.TrySpendCombatStamina(1.0f, 0.5f), "swung from empty");
        }

        [Test]
        public void EmptyingTheBarExhaustsYou()
        {
            _vitals.TrySpendCombatStamina(_vitals.MaxStamina * 2.0f, 0.5f);

            Assert.IsTrue(_vitals.IsExhausted);
        }

        [Test]
        public void SpendingPausesRecoveryForTheGivenTime()
        {
            _vitals.TrySpendCombatStamina(50.0f, 0.6f);
            float after = _vitals.Stamina;

            _vitals.TickStamina(false, 0.5f);
            Assert.AreEqual(after, _vitals.Stamina, 0.001f, "recovered during the pause");

            _vitals.TickStamina(false, 0.2f);   // pause runs out
            _vitals.TickStamina(false, 1.0f);
            Assert.Greater(_vitals.Stamina, after, "never recovered after the pause");
        }

        [Test]
        public void ADodgeIsPaidForDownToTheLastDropAndNothingHitsTheBodyThroughIt()
        {
            _vitals.TrySpendCombatStamina(_vitals.Stamina - 1.0f, 0.0f);
            Assert.IsTrue(_vitals.TryDodge(), "refused with some stamina left");
            Assert.AreEqual(0.0f, _vitals.Stamina);
            Assert.AreEqual(PlayerVitals.DodgeSeconds, _vitals.InvulnerableRemaining);
            float before = _vitals.Health;
            Assert.AreEqual(HitResponse.Ignored, ((IDamageable)_vitals).ApplyHit(10.0f, _vitals.transform.position + Vector3.forward, 0.1f));
            Assert.AreEqual(before, _vitals.Health, "a blow got through a dodge");
            Assert.IsFalse(_vitals.TryDodge(), "dodged on an empty bar");
        }

        [Test]
        public void PlainSprintingIsUnchangedByTheNewPause()
        {
            _vitals.TickStamina(true, 1.0f);
            float sprinted = _vitals.Stamina;

            Assert.Less(sprinted, _vitals.MaxStamina);
            Assert.AreEqual(0.0f, _vitals.StaminaRegenDelayRemaining, 0.0001f);
        }

        [Test]
        public void AHeldGuardPaysStaminaForWhatItStopsAndReportsGuarded()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.StartBlock();
            float before = _vitals.Stamina;

            HitResponse response = _target.ApplyHit(30.0f, Vector3.forward, 0.5f);

            Assert.AreEqual(HitResponse.Guarded, response);
            Assert.AreEqual(before - 30.0f, _vitals.Stamina, 0.01f);
            Assert.IsFalse(_vitals.IsStunned, "an affordable guarded hit staggered the defender");
        }

        [Test]
        public void AHeldGuardStillReducesDamage()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.StartBlock();
            float full = _vitals.MaxHealth;

            _target.ApplyHit(40.0f, Vector3.forward, 0.5f);

            Assert.AreEqual(full - 10.0f, _vitals.Health, 0.01f);
        }

        [Test]
        public void AHitTheGuardCannotAffordBreaksItAndStaggersYou()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.GuardBreakStunSeconds = 1.0f;
            _vitals.TrySpendCombatStamina(_vitals.MaxStamina - 10.0f, 0.0f);   // 10 left
            _vitals.StartBlock();
            int breaks = 0;
            _vitals.GuardBroken += () => breaks++;

            HitResponse response = _target.ApplyHit(40.0f, Vector3.forward, 0.5f);

            Assert.AreEqual(HitResponse.Landed, response);
            Assert.AreEqual(1, breaks);
            Assert.IsTrue(_vitals.IsStunned, "a broken guard did not stagger");
            Assert.IsFalse(_vitals.IsBlocking, "the guard was still up after breaking");
            Assert.AreEqual(0.0f, _vitals.Stamina, 0.001f);
            Assert.IsTrue(_vitals.IsExhausted);
        }

        [Test]
        public void TheClassicTimedBlockStillReportsBlockedAndCostsNoStamina()
        {
            _vitals.StartBlock();   // BlockDrainsStamina left off
            float before = _vitals.Stamina;

            HitResponse response = _target.ApplyHit(30.0f, Vector3.forward, 0.5f);

            Assert.AreEqual(HitResponse.Blocked, response);
            Assert.AreEqual(before, _vitals.Stamina, 0.001f);
        }

        // --- what a guard covers, and what a blow stopped outright costs (2026-12-16) -------------------------------------------------------

        [Test]
        public void AGuardCoversTheFrontAndNothingBehindIt()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.Roll = () => 0.0f;   // the chance to stop it outright always comes up: not even that helps a back
            _vitals.StartBlock();
            float full = _vitals.Health;

            Assert.AreEqual(HitResponse.Landed, _target.ApplyHit(20.0f, Vector3.back * 2.0f, 0.0f), "a guard stopped a blow in the back");
            Assert.AreEqual(full - 20.0f, _vitals.Health, 0.01f);
            Assert.IsTrue(_vitals.IsBlocking, "the guard itself still stands");

            Vector3 slantwise = Quaternion.Euler(0.0f, PlayerVitals.GuardCoverDegrees - 5.0f, 0.0f) * Vector3.forward * 2.0f;
            Vector3 pastIt = Quaternion.Euler(0.0f, PlayerVitals.GuardCoverDegrees + 5.0f, 0.0f) * Vector3.forward * 2.0f;
            Assert.IsTrue(_vitals.GuardsAgainst(slantwise), "a guard covers a good way round to the side");
            Assert.IsFalse(_vitals.GuardsAgainst(pastIt));
        }

        [Test]
        public void ABlowFromBeyondGoesRoundAGuardThatFacesWhoSentIt()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.Roll = () => 0.0f;
            _vitals.StartBlock();
            using (DamageContext.ComingFromBeyond(true))
            {
                Assert.AreEqual(HitResponse.Landed, _target.ApplyHit(20.0f, Vector3.forward * 5.0f, 0.0f), "a boomerang coming home met a guard facing its thrower");
                Assert.AreEqual(HitResponse.Guarded, _target.ApplyHit(20.0f, Vector3.back * 5.0f, 0.0f), "one who turned to face it could not block it");
            }
            Assert.IsFalse(DamageContext.FromBeyond, "the scope leaked");
        }

        [Test]
        public void ABlowStoppedOutrightCostsAShareOfTheStaminaSoakingItWould()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.Roll = () => 0.0f;
            _vitals.StartBlock();
            float health = _vitals.Health, stamina = _vitals.Stamina;

            Assert.AreEqual(HitResponse.Guarded, _target.ApplyHit(40.0f, Vector3.forward, 0.5f));

            Assert.AreEqual(health, _vitals.Health, 0.001f, "a stopped blow hurt");
            Assert.AreEqual(stamina - 40.0f * PlayerVitals.StopStaminaShare, _vitals.Stamina, 0.01f);
        }

        [Test]
        public void WithTheStaminaGoneNoLuckHoldsAGuardUp()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.GuardBreakStunSeconds = 1.0f;
            _vitals.TrySpendCombatStamina(_vitals.MaxStamina - 5.0f, 0.0f);   // 5 left: not the 10 stopping this blow costs
            _vitals.Roll = () => 0.0f;
            _vitals.StartBlock();
            bool broken = false;
            _vitals.GuardBroken += () => broken = true;

            Assert.AreEqual(HitResponse.Landed, _target.ApplyHit(40.0f, Vector3.forward, 0.5f));
            Assert.IsTrue(broken, "a guard with no stamina behind it held");
        }

        [Test]
        public void ABulletIsStoppedForFreeHoweverLittleStaminaIsLeft()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.TrySpendCombatStamina(_vitals.MaxStamina - 1.0f, 0.0f);
            _vitals.Roll = () => 0.0f;
            _vitals.StartBlock();
            float health = _vitals.Health, stamina = _vitals.Stamina;

            DamageContext.Strike(_vitals, 60.0f, Vector3.forward * 5.0f, 0.0f, DamageKind.Bullet, 0.0f);

            Assert.AreEqual(health, _vitals.Health, 0.001f);
            Assert.AreEqual(stamina, _vitals.Stamina, 0.001f, "a bullet cost the guard stamina (owner, 2026-10-27: it never does)");
            Assert.IsTrue(_vitals.IsBlocking);
        }

        [Test]
        public void EndBlockDropsTheGuardAtOnce()
        {
            _vitals.StartBlock();
            Assert.IsTrue(_vitals.IsBlocking);

            _vitals.EndBlock();

            Assert.IsFalse(_vitals.IsBlocking);
        }

        // --- the parry: the guard's first instant -----------------------------------------------------------------------------------------

        [Test]
        public void ABlowCaughtInTheGuardsFirstInstantIsParriedCostsNothingAndPunishesTheAttacker()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.StartBlock();
            _vitals.BeginPerfectGuard(0.2f);
            float stamina = _vitals.Stamina;
            float health = _vitals.Health;
            int parries = 0;
            _vitals.Parried += _ => parries++;

            _vitals.TickHitstun(0.1f);
            HitResponse response = _target.ApplyHit(40.0f, Vector3.forward, 0.5f);

            Assert.AreEqual(HitResponse.Blocked, response, "a parried blow answers Blocked, which staggers the attacker");
            Assert.AreEqual(stamina, _vitals.Stamina, 0.001f, "a parry costs no stamina");
            Assert.AreEqual(health, _vitals.Health, 0.001f, "a parry takes no damage");
            Assert.IsFalse(_vitals.IsStunned);
            Assert.AreEqual(1, parries);
            Assert.AreEqual(0.0f, _vitals.PerfectGuardRemaining, 0.001f, "the window closes on the blow it caught");
        }

        [Test]
        public void AfterTheFirstInstantTheGuardOnlyBlocks()
        {
            _vitals.BlockDrainsStamina = true;
            _vitals.StartBlock();
            _vitals.BeginPerfectGuard(0.2f);
            _vitals.TickHitstun(0.25f);
            float stamina = _vitals.Stamina;

            HitResponse response = _target.ApplyHit(30.0f, Vector3.forward, 0.5f);

            Assert.AreEqual(HitResponse.Guarded, response, "past its first instant the guard soaks, it does not parry");
            Assert.Less(_vitals.Stamina, stamina, "a soaked blow costs stamina");
        }

        // --- poise ----------------------------------------------------------------------------------------------------------------------

        [Test]
        public void OutsideHyperArmourEveryBlowStaggers()
        {
            _vitals.TakePoise(5.0f);
            _target.ApplyHit(10.0f, Vector3.forward, 0.4f);
            Assert.IsTrue(_vitals.IsStunned, "with no hyper-armour a blow staggers however little poise it takes");
            Assert.AreEqual(PlayerVitals.MaxPoise - 5.0f, _vitals.Poise, 0.001f, "the blow still drains the pool");
        }

        [Test]
        public void InsideHyperArmourBlowsOnlyStaggerOnceThePoiseIsSpentAndThePoolRefills()
        {
            _vitals.HyperArmour = true;
            int breaks = 0;
            _vitals.PoiseBroken += () => breaks++;

            _vitals.TakePoise(25.0f);
            _target.ApplyHit(10.0f, Vector3.forward, 0.4f);
            Assert.IsFalse(_vitals.IsStunned, "the first light should bounce off the hyper-armour");
            _vitals.TakePoise(25.0f);
            _target.ApplyHit(10.0f, Vector3.forward, 0.4f);
            Assert.IsFalse(_vitals.IsStunned, "the second light should bounce off too (50 of 60 spent)");
            Assert.AreEqual(0, breaks);

            _vitals.TakePoise(25.0f);
            _target.ApplyHit(10.0f, Vector3.forward, 0.4f);
            Assert.IsTrue(_vitals.IsStunned, "the third light empties the pool and staggers");
            Assert.AreEqual(1, breaks);
            Assert.AreEqual(PlayerVitals.MaxPoise, _vitals.Poise, 0.001f, "the pool refills once it breaks");
            Assert.AreEqual(_vitals.MaxHealth - 30.0f, _vitals.Health, 0.001f, "every blow still did its damage");
        }

        [Test]
        public void AHeavyBreaksAFullPoolOutright()
        {
            _vitals.HyperArmour = true;
            _vitals.TakePoise(60.0f);
            _target.ApplyHit(20.0f, Vector3.forward, 0.9f);
            Assert.IsTrue(_vitals.IsStunned);
        }

        [Test]
        public void ABlowWithNoPoiseDamageStaggersEvenThroughHyperArmour()
        {
            // A punch, a bullet, a claw: nothing says any poise damage, so it staggers as every blow always did.
            _vitals.HyperArmour = true;
            _target.ApplyHit(10.0f, Vector3.forward, 0.4f);
            Assert.IsTrue(_vitals.IsStunned);
        }

        [Test]
        public void PoiseRefillsAfterADelay()
        {
            _vitals.TakePoise(30.0f);
            _target.ApplyHit(10.0f, Vector3.forward, 0.4f);
            float spent = _vitals.Poise;
            _vitals.TickHitstun(PlayerVitals.PoiseRegenDelaySeconds * 0.5f);
            Assert.AreEqual(spent, _vitals.Poise, 0.001f, "refilled during the delay");
            _vitals.TickHitstun(PlayerVitals.PoiseRegenDelaySeconds * 0.5f + 1.0f);
            Assert.AreEqual(spent + PlayerVitals.PoiseRegenPerSecond, _vitals.Poise, 0.5f, "did not refill after the delay");
        }
    }
}
