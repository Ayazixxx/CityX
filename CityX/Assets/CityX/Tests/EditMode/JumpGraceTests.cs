using CityX.Character;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>A jump pressed a moment past an edge or before the ground (JumpGrace). With real keys: SkillLocksRealInputPlayTests.</summary>
    public sealed class JumpGraceTests
    {
        private const float Step = 1.0f / 60.0f;

        private JumpGrace _grace;

        [SetUp]
        public void SetUp()
        {
            _grace = new JumpGrace();
        }

        private void Go(bool onFeet, float seconds, bool rising = false)
        {
            for (float t = 0.0f; t < seconds - 0.001f; t += Step) _grace.Tick(onFeet, rising, false, Step);
        }

        [Test]
        public void ForAMomentPastAnEdgeAJumpIsStillOneFromTheGround()
        {
            Go(onFeet: true, 0.5f);
            Assert.IsFalse(_grace.IsJustOffAnEdge, "on the ground it needs no grace");
            Go(onFeet: false, JumpGrace.LateSeconds - 2.0f * Step);
            Assert.IsTrue(_grace.IsJustOffAnEdge);
            Go(onFeet: false, 3.0f * Step);
            Assert.IsFalse(_grace.IsJustOffAnEdge, "a body well into its fall can still jump");
        }

        [Test]
        public void ABodyThatJumpedOrWasThrownIsNotOffAnEdge()
        {
            Go(onFeet: true, 0.5f);
            _grace.Forget();                              // the press has had its jump
            Go(onFeet: true, 2.0f * Step, rising: true);  // the first steps of it still count as on the ground
            Go(onFeet: false, Step, rising: true);
            Assert.IsFalse(_grace.IsJustOffAnEdge, "a second press would be a second jump for nothing");
            Go(onFeet: false, Step);
            Assert.IsFalse(_grace.IsJustOffAnEdge, "nor at the top of it");
        }

        [Test]
        public void APressJustBeforeLandingIsKeptUntilTheFeetAreDownAndAnEarlierOneIsNot()
        {
            Go(onFeet: false, 0.5f);
            _grace.Tick(false, false, true, Step);
            Go(onFeet: false, JumpGrace.EarlySeconds - 3.0f * Step);
            Assert.IsFalse(_grace.HasAKeptPress, "it jumps in the air");
            _grace.Tick(true, false, false, Step);
            Assert.IsTrue(_grace.HasAKeptPress, "the press just before landing was lost");
            _grace.Forget();
            _grace.Tick(true, false, false, Step);
            Assert.IsFalse(_grace.HasAKeptPress, "one press, two jumps");

            _grace.Tick(false, false, true, Step);
            Go(onFeet: false, JumpGrace.EarlySeconds + Step);
            _grace.Tick(true, false, false, Step);
            Assert.IsFalse(_grace.HasAKeptPress, "a press from high up jumps on landing");
        }

        [Test]
        public void NothingIsOwedAfterSomethingElseHadTheBody()
        {
            Go(onFeet: true, 0.5f);
            _grace.Forget();
            Go(onFeet: false, Step);
            Assert.IsFalse(_grace.IsJustOffAnEdge, "let go of a wall, it jumps off nothing");
        }
    }
}
