using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Crazy Guy's mind: the duelist fighting the knife's way (DuelistStyle.Knife; owner, 2026-11-16: "make him wield a kitchen knife and utilize its
    /// advantages"). Close and fast, hardly a guard, round to the back for the knife's backstab when he has a clear shot at it, round a slow blow
    /// instead of away from it, and some of the time a dash past the target to its back.
    /// </summary>
    public sealed class KnifeDuelistTests
    {
        private const float Dt = 1.0f / 60.0f;

        private static DuelistMind Knife(int seed) => new DuelistMind(seed, DuelistStyle.Knife);

        private static DuelistMind.Senses At(float distance, float roundDegrees)
        {
            return new DuelistMind.Senses { HasTarget = true, Distance = distance, Stamina = 1.0f, CanDash = true, RoundTargetDegrees = roundDegrees };
        }

        private const int CirclingSeeds = 20;
        private const float CirclingSeconds = 2.0f;

        /// <summary>The seconds <see cref="Circling"/> watches him for, over all its seeds.</summary>
        private const float Watched = CirclingSeeds * CirclingSeconds;

        /// <summary>Seconds he spends moving toward the target's back and toward its front, standing <paramref name="round"/> degrees round it.</summary>
        private static (float towardBack, float towardFront) Circling(float round, bool busy = false, bool canDash = true)
        {
            DuelistMind.Senses senses = At(DuelistStyle.Knife.EngageMetres, round);   // just out of his reach, so he circles rather than cuts
            senses.TargetBusy = busy;
            senses.CanDash = canDash;
            float towardBack = 0.0f, towardFront = 0.0f;
            for (int seed = 1; seed <= CirclingSeeds; seed++)
            {
                DuelistMind mind = Knife(seed);
                for (float t = 0.0f; t < CirclingSeconds; t += Dt)
                {
                    DuelistMind.Intent intent = mind.Tick(senses, Dt);
                    Assert.IsTrue(canDash || !intent.Dash, $"seed {seed}: one who cannot dash dashed");
                    if (intent.Light || intent.Heavy || intent.Dash) continue;
                    // On its right (+), his left (-x) takes him behind it; on its left, his right.
                    float back = round > 0.0f ? -intent.Move.x : intent.Move.x;
                    if (back > 0.3f) towardBack += Dt;
                    if (back < -0.3f) towardFront += Dt;
                }
            }
            return (towardBack, towardFront);
        }

        [Test]
        public void WithAClearShotAtItsBackHeWorksRoundToIt()
        {
            foreach (float round in new[] { 130.0f, -130.0f })
            {
                (float towardBack, float towardFront) = Circling(round);
                Assert.Greater(towardBack, towardFront * 10.0f, $"past the target's {(round > 0 ? "right" : "left")} side he circles toward its front as much as its back");
            }
        }

        /// <summary>Owner, 2026-11-17: "the crazy guy always seems to go for backstabs make it so he only goes for that when he has a clear shot".</summary>
        [Test]
        public void InFrontOfTheTargetHeDoesNotWorkRoundForItsBack()
        {
            foreach (float round in new[] { 20.0f, 60.0f, 90.0f, -60.0f })
            {
                (float towardBack, float towardFront) = Circling(round);
                // Ready to cut, he steps straight in (neither way round); between cuts he circles both ways.
                Assert.LessOrEqual(towardBack, towardFront + 0.25f * Watched,
                    $"{round} degrees round the target, with no clear shot, he still works round for its back");
            }
        }

        /// <summary>
        /// Owner, 2026-12-02: "make knife users go for backstabs if the opportunity is open". Level with its side he leaves the back alone, unless the
        /// target is in the middle of a swing or stunned, and cannot turn to him.
        /// </summary>
        [Test]
        public void ATargetTooBusyToTurnIsAClearShotFromItsSideOn()
        {
            foreach (float round in new[] { 100.0f, -100.0f })
            {
                (float towardBack, float towardFront) = Circling(round, busy: true);
                Assert.Greater(towardBack, towardFront * 10.0f, $"{round} degrees round a target busy swinging he lets its back go");
                (towardBack, towardFront) = Circling(round);
                Assert.LessOrEqual(towardBack, towardFront + 0.25f * Watched, $"{round} degrees round a target free to turn to him he works round for its back");
            }
        }

        /// <summary>A hobo with a knife cannot dash (owner, 2026-11-26): he takes an open back on foot, and only so.</summary>
        [Test]
        public void OneWhoCannotDashWalksRoundToAnOpenBack()
        {
            foreach (float round in new[] { 130.0f, -130.0f })
            {
                (float towardBack, float towardFront) = Circling(round, canDash: false);
                Assert.Greater(towardBack, towardFront * 10.0f, $"{round} degrees round it, without a dash he lets an open back go");
            }
            Circling(0.0f, canDash: false);   // (in front of it too, never a dash)
        }

        [Test]
        public void AStaggeredTargetWithItsBackAStepAwayIsGoneRoundFirst()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                foreach (float round in new[] { 120.0f, -120.0f })
                {
                    DuelistMind.Senses senses = At(2.0f, round);
                    senses.TargetStaggered = true;
                    DuelistMind.Intent intent = Knife(seed).Tick(senses, Dt);
                    Assert.IsFalse(intent.Light || intent.Heavy, $"seed {seed}, {round} degrees: its back a step away, he cut its side");
                    Assert.Greater(round > 0.0f ? -intent.Move.x : intent.Move.x, 0.5f, $"seed {seed}, {round} degrees: he does not step round to its back");
                }
                foreach (float round in new[] { 0.0f, 60.0f, 175.0f })
                {
                    DuelistMind.Senses senses = At(2.0f, round);
                    senses.TargetStaggered = true;
                    Assert.IsTrue(Knife(seed).Tick(senses, Dt).Light, $"seed {seed}, {round} degrees: he did not cut at once into the opening");
                }
            }
        }

        /// <summary>No nearer than this can two bodies' middles be, metres: two CharacterControllers of half a metre, and their skin.</summary>
        private const float BodiesApart = 1.06f;

        /// <summary>The body's walk, m/s (PlayerLocomotion.WalkSpeed).</summary>
        private const float WalkSpeed = 4.0f;

        private static DuelistMind Passer(int seed)
        {
            DuelistStyle style = DuelistStyle.Knife.Copy();
            style.DashPastChance = 1.0f;
            return new DuelistMind(seed, style);
        }

        /// <summary>
        /// Owner, 2026-12-02: "maybe they try to dash passed and catch the opponent of guard". In front of it, close, some of the time: past its side,
        /// clear of its body, and round by its back; and one that has not turned by then is cut from behind at once.
        /// </summary>
        [Test]
        public void SometimesHeDashesPastTheTargetAndCutsItFromBehind()
        {
            const int Fights = 200;
            int passes = 0;
            for (int seed = 1; seed <= Fights; seed++)
            {
                DuelistMind mind = Knife(seed);
                float distance = 2.6f + seed % 11 * 0.1f;
                float round = -80.0f + seed % 17 * 10.0f;
                DuelistMind.Intent intent = mind.Tick(At(distance, round), Dt);
                if (!intent.DashPast) continue;
                passes++;
                Assert.IsTrue(intent.Dash, $"seed {seed}: a dash past without a dash");

                // Where the dash takes him: the target at the middle, facing +z.
                string started = $"seed {seed}, from {distance:0.0} m, {round:0} degrees round";
                Vector3 his = Quaternion.Euler(0.0f, round, 0.0f) * Vector3.forward * distance;
                Vector3 along = Quaternion.LookRotation(-his) * new Vector3(intent.DashDirection.x, 0.0f, intent.DashDirection.y);
                Assert.Greater(Vector3.Cross(along, his).magnitude, BodiesApart, $"{started}: his dash runs into the target");
                his += along * PlayerLocomotion.DashSpeed * PlayerLocomotion.DashSeconds;
                Assert.IsTrue(Backstab.IsBehind(Vector3.zero, Vector3.forward, his), $"{started}: his dash ends beside it, not by its back");

                // The dash over, he walks as he says to until he cuts.
                bool cut = false;
                for (float t = 0.0f; t < DuelistMind.PassSeconds + 0.15f && !cut; t += Dt)
                {
                    intent = mind.Tick(At(his.magnitude, Vector3.SignedAngle(Vector3.forward, his, Vector3.up)), Dt);
                    Assert.IsFalse(intent.Heavy || intent.Dash, $"{started}: by its back he does something slower than cut");
                    cut = intent.Light;
                    if (!cut) his += Quaternion.LookRotation(-his) * new Vector3(intent.Move.x, 0.0f, intent.Move.y) * (WalkSpeed * Dt);
                }
                Assert.IsTrue(cut, $"{started}: past the target he did not cut at once");
                Assert.IsTrue(Backstab.IsBehind(Vector3.zero, Vector3.forward, his), $"{started}: he cut it from beside it");
                Assert.Less(his.magnitude, DuelistStyle.Knife.StrikeMetres + 0.3f, $"{started}: he cut out of his reach of it");
            }
            Assert.That(passes / (float)Fights, Is.InRange(DuelistStyle.Knife.DashPastChance - 0.12f, DuelistStyle.Knife.DashPastChance + 0.12f),
                "he dashes past too rarely or too often");
        }

        [Test]
        public void HavingDashedPastHeDoesNotAgainForAWhile()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                DuelistMind mind = Passer(seed);
                float last = -100.0f;
                int passes = 0;
                for (float t = 0.0f; t < 30.0f; t += Dt)
                {
                    if (!mind.Tick(At(2.8f, 0.0f), Dt).DashPast) continue;
                    Assert.Greater(t - last, DuelistStyle.Knife.DashPastEverySeconds - Dt, $"seed {seed}: past it twice in {t - last:0.0} s");
                    last = t;
                    passes++;
                }
                Assert.Greater(passes, 1, $"seed {seed}: setup: he hardly dashed past at all");
            }
        }

        [Test]
        public void HeDashesPastOnlyWhereItGetsHimTheBack()
        {
            AssertNeverPasses("a raised guard, which covers the back too", s => { s.TargetBlocking = true; return s; });
            AssertNeverPasses("one in the middle of a dash", s => { s.TargetDashing = true; return s; });
            AssertNeverPasses("out of turn", s => { s.Waiting = true; return s; });
            AssertNeverPasses("under a quick cut", s => { s.TargetAttacking = true; return s; });
            AssertNeverPasses("without the stamina for the cut after it", s => { s.Stamina = DuelistMind.AttackStamina + DuelistMind.DashStamina - 0.05f; return s; });
            AssertNeverPasses("with no dash to do it with", s => { s.CanDash = false; return s; });
            AssertNeverPasses("from too near: he would end far behind it", s => { s.Distance = DuelistMind.PassFromMetres - 0.1f; return s; });
            AssertNeverPasses("from too far: he would end beside it", s => { s.Distance = DuelistMind.PassToMetres + 0.1f; return s; });
            AssertNeverPasses("from its side: he would end past its back", s => { s.RoundTargetDegrees = DuelistMind.PassWithinDegrees + 5.0f; return s; });
        }

        private static void AssertNeverPasses(string when, System.Func<DuelistMind.Senses, DuelistMind.Senses> change)
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                DuelistMind mind = Passer(seed);
                for (float t = 0.0f; t < 4.0f; t += Dt)
                {
                    Assert.IsFalse(mind.Tick(change(At(2.8f, 20.0f)), Dt).DashPast, $"seed {seed}: he dashed past {when}");
                }
            }
        }

        [Test]
        public void InFrontOfTheTargetInReachHeCutsFaceOn()
        {
            foreach (float round in new[] { 0.0f, 45.0f, -90.0f })
            {
                for (int seed = 1; seed <= 20; seed++)
                {
                    DuelistMind mind = Knife(seed);
                    DuelistMind.Intent intent = mind.Tick(At(DuelistStyle.Knife.StrikeMetres - 0.2f, round), Dt);
                    Assert.IsTrue(intent.Light || intent.Heavy, $"seed {seed}, {round} degrees round: in reach and ready, he held his cut to go for the back");
                }
            }
        }

        [Test]
        public void BehindTheTargetInReachHeCutsAtOnce()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                DuelistMind mind = Knife(seed);
                DuelistMind.Senses senses = At(DuelistStyle.Knife.StrikeMetres - 0.2f, 175.0f);
                senses.TargetAttacking = true;   // even with the target busy swinging the other way
                Assert.IsTrue(mind.Tick(senses, Dt).Light, $"seed {seed}: behind it, in reach, he did not cut at once");
            }
        }

        [Test]
        public void TheSwordsmanDoesNotGoForTheBack()
        {
            var mind = new DuelistMind(1);
            DuelistMind.Senses senses = At(DuelistMind.StrikeMetres - 0.2f, 175.0f);
            senses.TargetAttacking = true;
            Assert.IsFalse(mind.Tick(senses, Dt).Light, "the swordsman swung into a target already swinging: that is the knife's way, not his");
        }

        [Test]
        public void HeCutsInFlurriesAndHardlyEverGuards()
        {
            int presses = 0, attacks = 0;
            float guarded = 0.0f, total = 0.0f;
            for (int seed = 1; seed <= 60; seed++)
            {
                DuelistMind mind = Knife(seed);
                bool wasAttack = false;
                float attackStarted = -10.0f;
                for (float t = 0.0f; t < 6.0f; t += Dt)
                {
                    DuelistMind.Senses senses = At(DuelistStyle.Knife.StrikeMetres - 0.2f, 0.0f);
                    // His swings hold him a second from the first press (the combat's chain), then let go.
                    senses.Committed = mind.State == DuelistState.Attack && t - attackStarted < 1.0f;
                    DuelistMind.Intent intent = mind.Tick(senses, Dt);
                    if (intent.Light) presses++;
                    if (mind.State == DuelistState.Attack && !wasAttack)
                    {
                        attacks++;
                        attackStarted = t;
                    }
                    wasAttack = mind.State == DuelistState.Attack;
                    if (intent.Guard) guarded += Dt;
                    total += Dt;
                }
            }
            Assert.Greater(presses / (float)Mathf.Max(1, attacks), 2.0f, "his attacks are single cuts, not a knife's flurries");
            Assert.Less(guarded / total, 0.1f, "he stands behind a guard a knife hardly has");
        }

        [Test]
        public void OutOfASlowBlowHeDashesRoundItNotAway()
        {
            int dashes = 0, round = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                DuelistMind mind = Knife(seed);
                DuelistMind.Senses senses = At(3.0f, 60.0f);   // in front of it, a little to its right
                senses.TargetAttacking = true;
                for (float t = 0.0f; t < 1.0f; t += Dt)
                {
                    senses.TargetWindingUp = t < 0.8f;   // a heavy
                    DuelistMind.Intent intent = mind.Tick(senses, Dt);
                    if (intent.Dash)
                    {
                        dashes++;
                        // On its right: round toward its back is his left (-x), and onward, past it (+y); the dash past it goes closer by.
                        if (intent.DashDirection.x < -0.2f && intent.DashDirection.y > 0.0f) round++;
                        break;
                    }
                }
            }
            Assert.Greater(dashes, 60, "he hardly ever dashes out of a slow blow");
            Assert.Greater(round, dashes * 0.6f, "he dashes away from a slow blow instead of round it");
        }

        /// <summary>
        /// A slow blow holds its swinger's turn (SwordsmanBrain.WindUpTurnDegreesPerSecond), so out of one from in front of it he dashes PAST it,
        /// whatever this spell of circling is: clear of its body, and ending by its back. Dashing round it instead, he came out beside the target,
        /// which then turned to him.
        /// </summary>
        [Test]
        public void OutOfASlowBlowInFrontOfItHeDashesPastItToItsBack()
        {
            int dashes = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                DuelistMind mind = Knife(seed);
                float distance = DuelistMind.SlowBlowPassFromMetres + seed % 9 * 0.2f;   // to 3.6 m
                float round = -80.0f + seed % 17 * 10.0f;
                DuelistMind.Senses senses = At(distance, round);
                senses.TargetAttacking = true;
                for (float t = 0.0f; t < 1.0f; t += Dt)
                {
                    senses.TargetWindingUp = t < 0.8f;   // a heavy
                    DuelistMind.Intent intent = mind.Tick(senses, Dt);
                    if (!intent.Dash) continue;
                    dashes++;
                    string started = $"seed {seed}, from {distance:0.0} m, {round:0} degrees round";
                    Assert.IsTrue(intent.DashPast, $"{started}: he dashed round or away from a slow blow, not past it");

                    // Where the dash takes him: the target at the middle, facing +z.
                    Vector3 his = Quaternion.Euler(0.0f, round, 0.0f) * Vector3.forward * distance;
                    Vector3 along = Quaternion.LookRotation(-his) * new Vector3(intent.DashDirection.x, 0.0f, intent.DashDirection.y);
                    Assert.Greater(Vector3.Cross(along, his).magnitude, BodiesApart, $"{started}: his dash runs into the target");
                    his += along * PlayerLocomotion.DashSpeed * PlayerLocomotion.DashSeconds;
                    Assert.IsTrue(Backstab.IsBehind(Vector3.zero, Vector3.forward, his), $"{started}: his dash ends beside it, not by its back");
                    break;
                }
            }
            Assert.Greater(dashes, 100, "he hardly ever dashes out of a slow blow");
        }
    }
}
