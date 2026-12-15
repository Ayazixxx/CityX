using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>How a lizard person's tail moves (TailSwing): it trails behind a turn and a run, hangs in a wave when still, and stays off the floor.</summary>
    public sealed class TailSwingTests
    {
        private const int Bones = 8;

        private static TailSwing After(Vector3 velocity, float turning, float seconds = 2.0f)
        {
            var swing = new TailSwing();
            for (float t = 0.0f; t < seconds; t += 1.0f / 60.0f) swing.Update(velocity, turning, 1.0f / 60.0f);
            return swing;
        }

        [Test]
        public void TurningRightSwingsItOneWayAndTurningLeftTheOther()
        {
            Assert.Less(After(Vector3.zero, 200.0f).Side, -20.0f);
            Assert.Greater(After(Vector3.zero, -200.0f).Side, 20.0f);
            Assert.LessOrEqual(Mathf.Abs(After(Vector3.zero, 5000.0f).Side), TailSwing.MostSide + 1.0f, "spinning on the spot throws it round too far");
        }

        [Test]
        public void ARunLiftsItADropLiftsItMoreAndAJumpPressesItDown()
        {
            float running = After(new Vector3(0.0f, 0.0f, 8.0f), 0.0f).Lift;
            Assert.Greater(running, 10.0f);
            Assert.Greater(After(new Vector3(0.0f, -9.0f, 0.0f), 0.0f).Lift, running);
            Assert.Less(After(new Vector3(0.0f, 5.0f, 0.0f), 0.0f).Lift, -10.0f);
        }

        [Test]
        public void StandingStillItGoesOnWavingALittleAndALongFrameDoesNotThrowIt()
        {
            var swing = new TailSwing();
            float least = float.MaxValue, most = float.MinValue;
            for (int i = 0; i < 600; i++)
            {
                swing.Update(Vector3.zero, 0.0f, 1.0f / 60.0f);
                float side = swing.Bend(0, Bones).Side * Bones;
                least = Mathf.Min(least, side);
                most = Mathf.Max(most, side);
            }
            Assert.That(most - least, Is.InRange(15.0f, 2.0f * TailSwing.IdleWave + 1.0f));

            for (int i = 0; i < 20; i++) swing.Update(new Vector3(0.0f, 0.0f, 8.0f), 300.0f, 2.0f);
            Assert.Less(Mathf.Abs(swing.Side), 2.0f * TailSwing.MostSide);
        }

        [Test]
        public void ABoneThatWouldGoThroughTheFloorIsTurnedUpJustEnoughAndKeepsItsLength()
        {
            var from = new Vector3(0.0f, 0.3f, 0.0f);
            Vector3 level = new Vector3(0.0f, -0.1f, -0.2f);
            Assert.AreEqual(level, TailSwing.KeptAbove(from, level, 0.1f), "one that stays off the floor was turned");

            var down = new Vector3(0.0f, -0.4f, -0.1f);
            Vector3 kept = TailSwing.KeptAbove(from, down, 0.1f);
            Assert.AreEqual(down.magnitude, kept.magnitude, 1e-4f);
            Assert.AreEqual(0.1f, from.y + kept.y, 1e-4f);
            Assert.Less(kept.z, 0.0f, "it was turned round to the other side");
            Assert.AreEqual(down.magnitude, TailSwing.KeptAbove(from, Vector3.down * down.magnitude, 0.1f).magnitude, 1e-4f, "one pointing straight down");
        }
    }
}
