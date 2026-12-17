using CityX.Character;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// Focus mode's Tab (FocusKey; owner, 2026-11-27: "add an additional way of exiting focus mode by just holding tab") and the names shown
    /// over heads in it (BodyNames).
    /// </summary>
    public sealed class FocusModeTests
    {
        private const float Frame = 1.0f / 60.0f;

        [Test]
        public void OutOfFocusModeAPressLocksOnAtOnce()
        {
            var key = new FocusKey();
            Assert.AreEqual(FocusKey.Act.Acquire, key.Step(true, true, false, false, Frame));
            Assert.AreEqual(FocusKey.Act.None, key.Step(false, true, false, true, Frame), "holding the press that locked on did more");
            Assert.AreEqual(FocusKey.Act.None, key.Step(false, false, true, true, Frame), "letting go of the press that locked on did more");
        }

        [Test]
        public void InFocusModeATapStepsToTheNextWhenTabComesUp()
        {
            var key = new FocusKey();
            Assert.AreEqual(FocusKey.Act.None, key.Step(true, true, false, true, Frame));
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(FocusKey.Act.None, key.Step(false, true, false, true, Frame));
            }
            Assert.AreEqual(FocusKey.Act.Cycle, key.Step(false, false, true, true, Frame));
        }

        [Test]
        public void InFocusModeAHoldLeavesOnceAndLettingGoAfterDoesNothingMore()
        {
            var key = new FocusKey();
            key.Step(true, true, false, true, Frame);
            int frames = 1;
            FocusKey.Act act = FocusKey.Act.None;
            while (act == FocusKey.Act.None && frames < 200)
            {
                act = key.Step(false, true, false, true, Frame);
                frames++;
            }
            Assert.AreEqual(FocusKey.Act.Leave, act);
            Assert.AreEqual(FocusKey.HoldToLeaveSeconds, (frames - 1) * Frame, Frame * 1.5f, "it did not leave after the hold's time");
            Assert.AreEqual(FocusKey.Act.None, key.Step(false, true, false, false, Frame));
            Assert.AreEqual(FocusKey.Act.None, key.Step(false, false, true, false, Frame), "letting go after leaving locked on again");
        }

        [Test]
        public void FocusModeEndingByItselfMidPressSpendsThePress()
        {
            var key = new FocusKey();
            key.Step(true, true, false, true, Frame);
            Assert.AreEqual(FocusKey.Act.None, key.Step(false, true, false, false, Frame));
            Assert.AreEqual(FocusKey.Act.None, key.Step(false, false, true, false, Frame));
        }

        [TestCase("NetworkedCrazyGuy(Clone)", "Crazy Guy")]
        [TestCase("Swordsman(Clone)", "Swordsman")]
        [TestCase("NetworkedWraithSummon(Clone)", "Phantom")]
        [TestCase("Wraith(Clone)", "Phantom")]
        [TestCase("Hobo_2_Machete(Clone)", "Hobo")]
        [TestCase("hobo_1_pole", "Hobo")]
        [TestCase("SquirrelBoy", "Squirrel Boy")]
        [TestCase("NetworkedCrimsonClaw(Clone)", "Crimson Claw")]
        [TestCase("civilian_3", "Civilian")]
        public void AKindsNameIsReadOffItsObjectsName(string objectName, string shown)
        {
            Assert.AreEqual(shown, BodyNames.FromObjectName(objectName));
        }
    }
}
