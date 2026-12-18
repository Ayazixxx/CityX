using CityX.Character;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>How a body with no legs floats (Hover; owner, 2026-12-18: "get rid of the running animation and footsteps make it float").</summary>
    public sealed class HoverTests
    {
        private const float Sprint = 7.5f;

        [Test]
        public void ItHangsOffTheGroundAndRisesAndSinksSlowly()
        {
            float low = float.MaxValue, high = float.MinValue;
            for (float time = 0.0f; time < Hover.BobSeconds; time += 0.05f)
            {
                float height = Hover.Height(time);
                low = System.Math.Min(low, height);
                high = System.Math.Max(high, height);
            }
            Assert.Greater(low, 0.05f, "it comes down onto the ground");
            Assert.Greater(high - low, 0.05f, "it does not rise and sink");
            Assert.Less(high - low, 0.15f, "it bounces");
            Assert.GreaterOrEqual(Hover.BobSeconds, 2.0f, "it bobs too fast to float");
            Assert.AreEqual(Hover.Height(0.3f), Hover.Height(0.3f + Hover.BobSeconds), 1e-4f, "its bob is not a steady one");
        }

        [Test]
        public void ItLeansFurtherIntoItsSpeedTheFasterItGoesAndNoFurtherThanAtASprint()
        {
            Assert.AreEqual(0.0f, Hover.Lean(0.0f, Sprint), "standing still, it leans");
            Assert.Less(Hover.Lean(2.0f, Sprint), Hover.Lean(4.0f, Sprint));
            Assert.AreEqual(Hover.LeanDegrees, Hover.Lean(Sprint, Sprint), 1e-4f);
            Assert.AreEqual(Hover.LeanDegrees, Hover.Lean(3.0f * Sprint, Sprint), 1e-4f, "a dash tips it over");
        }

        [Test]
        public void ItsArmsTrailBehindItsTravelAndDriftOutOfStepWhileItHangs()
        {
            float time = 1.1f;
            float still = Hover.Arm(0.0f, Sprint, time, right: false);
            Assert.Greater(Hover.Arm(Sprint, Sprint, time, right: false), still + 0.8f * Hover.ArmTrailDegrees, "going forward, the arms do not trail back");
            Assert.Less(Hover.Arm(-Sprint, Sprint, time, right: false), still - 0.8f * Hover.ArmTrailDegrees, "going backward, the arms do not trail ahead");
            Assert.LessOrEqual(System.Math.Abs(still), Hover.ArmDriftDegrees + 1e-4f);
            Assert.Greater(System.Math.Abs(Hover.Arm(0.0f, Sprint, time, right: false) - Hover.Arm(0.0f, Sprint, time, right: true)), 1.0f, "the two arms drift together");
        }
    }
}
