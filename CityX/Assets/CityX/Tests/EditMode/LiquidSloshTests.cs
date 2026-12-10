using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A DRINK MOVING IN ITS BOTTLE (LiquidSlosh; owner, 2026-12-09: "moving liquid on the inside"): still, its surface is level; pushed,
    /// it rises on the side the bottle is leaving, swings back past level and settles; and it never leans steeper than a bottle can show.
    /// </summary>
    public sealed class LiquidSloshTests
    {
        private const float Step = 1.0f / 60.0f;

        [Test]
        public void ABottleHeldStillOrCarriedAtASteadyPaceHasALevelDrink()
        {
            var still = new LiquidSlosh();
            var carried = new LiquidSlosh();
            for (int i = 0; i < 240; i++)
            {
                still.Step(new Vector3(1.0f, 1.5f, 2.0f), Step);
                carried.Step(new Vector3(i * Step * 3.0f, 1.5f, 0.0f), Step);
            }
            Assert.AreEqual(0.0f, still.Slope.magnitude, 1e-5f);
            Assert.Less(carried.Slope.magnitude, 0.01f, "a drink carried at a steady pace leans");
        }

        [Test]
        public void APushPilesTheDrinkUpBehindAndItSwingsBackAndSettles()
        {
            var slosh = new LiquidSlosh();
            Vector3 place = Vector3.zero;
            float speed = 0.0f;
            // Half a second of a hard push along +x.
            float steepest = 0.0f;
            for (int i = 0; i < 30; i++)
            {
                speed += 6.0f * Step;
                place.x += speed * Step;
                slosh.Step(place, Step);
                steepest = Mathf.Min(steepest, slosh.Slope.x);
            }
            Assert.Less(steepest, -0.2f, "pushed along +x, the drink did not rise on the side it left (a slope down toward +x)");
            Assert.AreEqual(0.0f, slosh.Slope.y, 1e-4f, "a push along x leaned it along z");

            // Then carried on at that pace: it swings the other way, and comes to rest.
            float swungBack = 0.0f;
            for (int i = 0; i < 360; i++)
            {
                place.x += speed * Step;
                slosh.Step(place, Step);
                swungBack = Mathf.Max(swungBack, slosh.Slope.x);
            }
            Assert.Greater(swungBack, 0.03f, "the drink came back to level and stopped dead: it does not slosh");
            Assert.Less(slosh.Slope.magnitude, 0.01f, "six seconds on, the drink is still swinging");
        }

        [Test]
        public void HoweverItIsThrownAboutItNeverLeansSteeperThanABottleShows()
        {
            var slosh = new LiquidSlosh();
            var random = new System.Random(3);
            for (int i = 0; i < 600; i++)
            {
                slosh.Step(new Vector3((float)random.NextDouble(), 1.0f, (float)random.NextDouble()) * 2.0f, i % 7 == 0 ? 0.1f : Step);
                Assert.LessOrEqual(slosh.Slope.magnitude, LiquidSlosh.SteepestSlope + 1e-4f);
                Assert.IsFalse(float.IsNaN(slosh.Slope.x) || float.IsNaN(slosh.Slope.y));
            }
        }
    }
}
