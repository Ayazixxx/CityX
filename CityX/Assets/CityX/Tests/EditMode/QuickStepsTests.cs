using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>A body going faster than its walk and run are made for steps as many times quicker, so its feet keep to the ground (QuickSteps).</summary>
    public sealed class QuickStepsTests
    {
        private const float Walk = 4.0f, Run = 7.5f;

        private static float Rate(float right, float ahead) => QuickSteps.RateFor(new Vector2(right, ahead), Walk, Run);

        [Test]
        public void AtThePacesTheClipsAreMadeForTheyPlayAsMade()
        {
            foreach ((float right, float ahead) in new[] { (0.0f, 0.0f), (0.0f, Walk), (0.0f, 5.5f), (0.0f, Run), (Walk, 0.0f), (-Walk, 0.0f), (0.0f, -Walk), (2.8f, 2.8f) })
            {
                Assert.AreEqual(1.0f, Rate(right, ahead), 1e-4f, $"{right}, {ahead}");
            }
        }

        [Test]
        public void PastThemTheyPlayAsManyTimesQuicker()
        {
            Assert.AreEqual(1.4f, Rate(0.0f, Run * 1.4f), 1e-4f);
            Assert.AreEqual(1.9f, Rate(0.0f, Run * 1.9f), 1e-4f);
            Assert.AreEqual(1.5f, Rate(Walk * 1.5f, 0.0f), 1e-4f, "to the side there is no run, only the walk");
            Assert.AreEqual(1.5f, Rate(0.0f, -Walk * 1.5f), 1e-4f, "nor backward");
        }

        [Test]
        public void ADashIsNotStepped()
        {
            Assert.AreEqual(1.0f, Rate(0.0f, PlayerLocomotion.DashSpeed));
            Assert.AreEqual(1.0f, Rate(PlayerLocomotion.DashSpeed, 0.0f));
            float quickest = Run * (1.0f + StatCatalog.Get(StatId.MovementSpeed).Most) * BloodrageAbility.SpeedMultiplier;
            Assert.Less(quickest, QuickSteps.FastestRun, "the fastest run there can be is taken for a dash");
        }
    }
}
