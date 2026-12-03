using CityX.Character;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// How much of a body's movement the server passes on to a player, by how far off that player is (docs/MULTIPLAYER_MOVEMENT.md, "Far bodies").
    /// </summary>
    public sealed class RelayPaceTests
    {
        /// <summary>How many of the words said <paramref name="perSecond"/> times a second for ten seconds pass, one in <paramref name="oneIn"/> of the sixty a second said at most.</summary>
        private static int PassedOf(float perSecond, int oneIn)
        {
            int passed = 0;
            double before = 100.0;
            for (int i = 1; i <= perSecond * 10.0f; i++)
            {
                double time = 100.0 + i / (double)perSecond;
                passed += RelayPace.Passes(oneIn, before, time, 60.0f) ? 1 : 0;
                before = time;
            }
            return passed;
        }

        [Test]
        public void AllIsPassedOnNearByHalfFurtherOffAndAQuarterBeyondThat()
        {
            Assert.AreEqual(1, RelayPace.OneIn(0.0f));
            Assert.AreEqual(1, RelayPace.OneIn(RelayPace.FullMetres * RelayPace.FullMetres));
            Assert.AreEqual(2, RelayPace.OneIn((RelayPace.FullMetres + 1.0f) * (RelayPace.FullMetres + 1.0f)));
            Assert.AreEqual(4, RelayPace.OneIn((RelayPace.HalfMetres + 1.0f) * (RelayPace.HalfMetres + 1.0f)));
        }

        [Test]
        public void OneWordInSoManyPasses()
        {
            Assert.AreEqual(600, PassedOf(60.0f, 1), "somebody near by was not told everything");
            Assert.That(PassedOf(60.0f, 2), Is.InRange(299, 301), "half the words");
            Assert.That(PassedOf(60.0f, 4), Is.InRange(149, 151), "a quarter of them");
        }

        [Test]
        public void AnOwnerWhoSaysLittleLosesNoneOfIt()
        {
            Assert.AreEqual(250, PassedOf(25.0f, 2), "a game at 25 frames a second says less than the half pace already");
            Assert.AreEqual(100, PassedOf(10.0f, 4));
        }

        [Test]
        public void AWordOvertakenOnTheWayIsNotPassedOnToThoseFarOff()
        {
            Assert.IsFalse(RelayPace.Passes(4, 10.02, 10.01, 60.0f), "an older word took a newer one's turn");
            Assert.IsTrue(RelayPace.Passes(1, 10.02, 10.01, 60.0f), "near by everything is wanted: it fills in the way between two others");
        }
    }
}
