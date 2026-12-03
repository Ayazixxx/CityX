using System;
using CityX.Character;
using CityX.Items;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The chain's way of fighting (DuelistStyle.Chain; owner, 2026-12-02: "make chain users use jump attacks and also add that to the chain users
    /// movesets ingame"; docs/CHAIN.md): a chain's length off, no guard and no heavy, lashing whoever is inside it, and now and then jumping in at one a
    /// little outside it to bring the chain down on them out of the air.
    /// </summary>
    public sealed class ChainDuelistTests
    {
        private const float Dt = 1.0f / 60.0f;

        /// <summary>A little outside his reach, where he circles and leaps in from.</summary>
        private const float JustOutside = 4.7f;

        private const float Inside = 3.9f;

        private static DuelistMind Chain(int seed) => new DuelistMind(seed, DuelistStyle.Chain);

        /// <summary>One sure to leap whenever he may: what he does in a leap, whatever the dice.</summary>
        private static DuelistMind Leaper(int seed)
        {
            DuelistStyle style = DuelistStyle.Chain.Copy();
            style.LeapInChance = 1.0f;
            return new DuelistMind(seed, style);
        }

        private static DuelistMind.Senses At(float distance)
        {
            return new DuelistMind.Senses { HasTarget = true, Distance = distance, Stamina = 1.0f, CanDash = true, CanJump = true };
        }

        [Test]
        public void HowHeFightsComesFromTheWeaponInHisHand()
        {
            Assert.AreSame(DuelistStyle.Chain, DuelistStyle.ForWeapon(ItemRegistry.Chain));
            Assert.AreSame(DuelistStyle.Chain, DuelistStyle.For(DuelistStyleKind.Chain));
            Assert.AreSame(DuelistStyle.Knife, DuelistStyle.ForWeapon(ItemRegistry.KitchenKnife));
            Assert.AreSame(DuelistStyle.Knife, DuelistStyle.ForWeapon(ItemRegistry.ButterKnife));
            foreach (string other in new[] { ItemRegistry.CombatSword, ItemRegistry.Machete, ItemRegistry.Sledgehammer, GlassBottleKinds.Classic, null })
            {
                Assert.AreSame(DuelistStyle.Swordsman, DuelistStyle.ForWeapon(other), $"{other ?? "nothing"} is not fought with as it was");
            }
        }

        [Test]
        public void ALittleOutOfReachHeSometimesJumpsInAndNotAlways()
        {
            const int Fights = 200;
            int leaps = 0;
            for (int seed = 1; seed <= Fights; seed++)
            {
                DuelistMind.Intent intent = Chain(seed).Tick(At(JustOutside), Dt);
                if (!intent.Jump) continue;
                leaps++;
                Assert.Greater(intent.Move.y, 0.9f, $"seed {seed}: he jumps, but not toward the target");
                Assert.IsFalse(intent.Light || intent.Heavy || intent.Guard || intent.Dash, $"seed {seed}: something else pressed with the jump");
            }
            Assert.That(leaps / (float)Fights, Is.InRange(DuelistStyle.Chain.LeapInChance - 0.12f, DuelistStyle.Chain.LeapInChance + 0.12f),
                "he leaps in too rarely or too often");
        }

        [Test]
        public void GivenAWhileALittleOutOfReachNearlyEveryoneLeaps()
        {
            const int Fights = 50;
            int leapt = 0;
            for (int seed = 1; seed <= Fights; seed++)
            {
                DuelistMind mind = Chain(seed);
                for (float t = 0.0f; t < 12.0f; t += Dt)
                {
                    if (!mind.Tick(At(JustOutside), Dt).Jump) continue;
                    leapt++;
                    break;
                }
            }
            Assert.Greater(leapt, Fights * 0.85f, "most chain users never leapt in twelve seconds of standing just out of reach");
        }

        /// <summary>
        /// The blow is pressed once he is off the ground (on it, it would be an ordinary lash), once, and he goes on toward where he jumped: a leap is
        /// seen coming and cannot be taken back.
        /// </summary>
        [Test]
        public void OffTheGroundHeBringsTheChainDownOnceAndIsCommittedToIt()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                DuelistMind mind = Leaper(seed);
                DuelistMind.Senses senses = At(JustOutside);
                Assert.IsTrue(mind.Tick(senses, Dt).Jump, $"seed {seed}: no leap to look at");
                senses.CanJump = false;   // in the air
                float pressed = -1.0f;
                for (float t = Dt; t < 0.8f; t += Dt)
                {
                    DuelistMind.Intent intent = mind.Tick(senses, Dt);
                    Assert.IsFalse(intent.Heavy || intent.Guard || intent.Dash || intent.Jump, $"seed {seed}: {t:0.00} s into the leap he does something else");
                    Assert.Greater(intent.Move.y, 0.9f, $"seed {seed}: {t:0.00} s into the leap he stops going in");
                    if (!intent.Light) continue;
                    Assert.Less(pressed, 0.0f, $"seed {seed}: a second blow pressed in the same leap");
                    pressed = t;
                    senses.Committed = true;   // the combat has it
                }
                Assert.That(pressed, Is.InRange(DuelistMind.LeapRiseSeconds - Dt, DuelistMind.LeapRiseSeconds + 2.0f * Dt), $"seed {seed}: the blow's moment");

                // Down again: he backs out of it as after any attack, and does not leap straight back in.
                senses.Committed = false;
                senses.CanJump = true;
                for (float t = 0.0f; t < DuelistStyle.Chain.BackOffSeconds; t += Dt)
                {
                    Assert.IsFalse(mind.Tick(senses, Dt).Jump, $"seed {seed}: landed, he leaps again at once");
                }
            }
        }

        [Test]
        public void HeLeapsOnlyAtAnOpeningHeCanReach()
        {
            AssertNeverLeaps("at one in reach of an ordinary lash", At(Inside));
            AssertNeverLeaps("from further than the blow carries", At(DuelistStyle.Chain.LeapMetres + 0.2f));
            AssertNeverLeaps("at a raised guard", With(s => { s.TargetBlocking = true; return s; }));
            AssertNeverLeaps("into a swing", With(s => { s.TargetAttacking = true; return s; }));
            AssertNeverLeaps("at one dashing", With(s => { s.TargetDashing = true; return s; }));
            AssertNeverLeaps("out of turn", With(s => { s.Waiting = true; return s; }));
            AssertNeverLeaps("off his feet", With(s => { s.CanJump = false; return s; }));
            AssertNeverLeaps("in the middle of his own swing", With(s => { s.Committed = true; return s; }));
            AssertNeverLeaps("short of stamina", With(s => { s.Stamina = DuelistMind.AttackStamina - 0.02f; return s; }));
        }

        private static DuelistMind.Senses With(Func<DuelistMind.Senses, DuelistMind.Senses> change) => change(At(JustOutside));

        private static void AssertNeverLeaps(string when, DuelistMind.Senses senses)
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                DuelistMind mind = Leaper(seed);
                for (float t = 0.0f; t < 4.0f; t += Dt)
                {
                    Assert.IsFalse(mind.Tick(senses, Dt).Jump, $"seed {seed}: he leapt {when}");
                }
            }
        }

        /// <summary>Hit hard as he goes up, he loses the blow with the leap.</summary>
        [Test]
        public void StunnedAsHeJumpsHeDoesNotLash()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                DuelistMind mind = Leaper(seed);
                DuelistMind.Senses senses = At(JustOutside);
                Assert.IsTrue(mind.Tick(senses, Dt).Jump);
                senses.CanJump = false;
                for (float t = 0.0f; t < 0.8f; t += Dt)
                {
                    senses.Stunned = t < 0.4f;
                    DuelistMind.Intent intent = mind.Tick(senses, Dt);
                    Assert.IsFalse(intent.Light || intent.Heavy, $"seed {seed}: stunned out of his leap he swung {t:0.00} s later all the same");
                }
            }
        }

        [Test]
        public void HeNeverGuardsNorSwingsAHeavy()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                DuelistMind mind = Chain(seed);
                float swingLeft = 0.0f;
                int lashes = 0;
                for (float t = 0.0f; t < 12.0f; t += Dt)
                {
                    DuelistMind.Senses senses = At(t % 4.0f < 2.0f ? Inside : JustOutside);
                    senses.TargetBlocking = t % 3.0f < 0.5f;
                    senses.Committed = swingLeft > 0.0f;
                    swingLeft -= Dt;
                    DuelistMind.Intent intent = mind.Tick(senses, Dt);
                    Assert.IsFalse(intent.Guard, $"seed {seed}: he guards, and a chain has none");
                    Assert.IsFalse(intent.Heavy, $"seed {seed}: he swings a heavy, and a chain has none");
                    if (!intent.Light) continue;
                    lashes++;
                    swingLeft = 0.8f;
                }
                Assert.Greater(lashes, 1, $"seed {seed}: setup: he hardly swung");
            }
        }

        [Test]
        public void HeLashesWhoeverIsInsideAChainsLengthAndMakesRoomAfterIt()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                DuelistMind mind = Chain(seed);
                Assert.IsTrue(mind.Tick(At(Inside), Dt).Light, $"seed {seed}: one inside the chain's length is not lashed");
                DuelistMind.Intent after = default;
                for (float t = 0.0f; t < 0.3f && !after.Dash; t += Dt)   // the lash over, the target right up against him
                {
                    after = mind.Tick(At(2.0f), Dt);
                }
                if (after.Dash)
                {
                    Assert.Less(after.DashDirection.y, 0.1f, $"seed {seed}: crowded after his lash he dashes further in");
                }
                else
                {
                    Assert.Less(after.Move.y, -0.5f, $"seed {seed}: crowded after his lash he makes no room for the next");
                }
            }
        }

        /// <summary>A jump and a dash past belong to the styles that have them: the swordsman and the bare fists fight as they always have.</summary>
        [Test]
        public void NobodyElseLeapsOrDashesPast()
        {
            foreach (DuelistStyle style in new[] { DuelistStyle.Swordsman, DuelistStyle.Fists, DuelistStyle.Knife, DuelistStyle.Chain })
            {
                for (int seed = 1; seed <= 20; seed++)
                {
                    var mind = new DuelistMind(seed, style);
                    for (float t = 0.0f; t < 10.0f; t += Dt)
                    {
                        DuelistMind.Intent intent = mind.Tick(At(2.4f + t * 0.3f), Dt);
                        Assert.IsFalse(intent.Jump && style != DuelistStyle.Chain, $"seed {seed}: one without a chain leapt in");
                        Assert.IsFalse(intent.DashPast && style != DuelistStyle.Knife, $"seed {seed}: one without a knife dashed past");
                    }
                }
            }
        }
    }
}
