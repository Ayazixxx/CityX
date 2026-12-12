using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The lava staff's rules (docs/STAFFS.md; owner, 2026-12-10: "works like the water staff that sprays liquid but this liquid doesnt cause
    /// knockback it does more damage and causes burn damage"), and the heat its look is coloured by.
    /// </summary>
    public sealed class LavaJetTests
    {
        [Test]
        public void ItHurtsMoreThanTheWaterAndBurnsOnAndCostsMore()
        {
            float lava = LavaJetRules.DamagePerTick / LavaJetRules.TickSeconds;
            float water = WaterJetRules.DamagePerTick / WaterJetRules.TickSeconds;
            Assert.Greater(lava, water * 2.0f, "the lava hurts hardly more than the water");
            Assert.Greater(LavaJetRules.BurnSeconds, 0.0f, "it does not burn on");
            Assert.Greater(LavaJetRules.ManaPerSecond, WaterJetRules.ManaPerSecond, "more damage for no more mana");
            Assert.AreEqual(1, LavaJetRules.TicksIn(0.0f), "the first tick the moment the pour lands");
            Assert.AreEqual(0, LavaJetRules.TicksIn(-1.0f));
        }

        [Test]
        public void ItIsHeavyItLeavesSlowerFallsAsAThrownThingAndPoursThicker()
        {
            Assert.Less(LavaJetRules.Speed, WaterJetRules.Speed * 0.8f, "lava is thick: it leaves the staff slower");
            Assert.AreEqual(1.0f, LavaJetRules.GravityShare, "it falls as a thing thrown does, by the whole of gravity");
            Assert.Greater(LavaJet.CoreRadiusStart, WaterJet.CoreRadiusStart, "and pours thicker");
            Assert.Less(LavaJet.GobsPerSecond, WaterJet.DropsPerSecond * 0.5f, "thick, it breaks into few gobs where water breaks into many drops");
            Assert.Greater(LavaJet.GobSizeLeast, WaterJet.DropSizeLeast, "and big ones");
            Assert.Less(LavaJet.CoreSeconds * LavaJetRules.Speed, 4.0f, "the pour holds together for more than its first metres: a beam again");
            Assert.Greater(LavaJetRules.FlightSeconds, 2.0f * LavaJetRules.Speed / Physics.gravity.magnitude,
                "thrown straight up, it is not followed until it is down again");
        }

        /// <summary>Aimed up it goes up first, then gravity has it: over its top and down below where it left (owner, 2026-12-12).</summary>
        [Test]
        public void AimedUpItRisesThenComesDownAgain()
        {
            var points = new Vector3[LiquidJet.Segments + 1];
            var flows = new Vector3[LiquidJet.Segments + 1];
            Vector3 from = new Vector3(0.0f, 500.0f, 0.0f);   // high over everything: nothing to land on
            Vector3 aim = Quaternion.AngleAxis(-45.0f, Vector3.right) * Vector3.forward;
            int last = LiquidArc.Trace(from, aim, LavaJetRules.Speed, LavaJetRules.GravityShare, LavaJetRules.FlightSeconds, LavaJetRules.Bunch, null,
                points, flows, out bool lands, out _, out _, out float flight);

            Assert.IsFalse(lands, "setup: it landed on something in the empty sky");
            Assert.AreEqual(LiquidJet.Segments, last);
            Assert.AreEqual(LavaJetRules.FlightSeconds, flight, 1e-4f);
            float top = float.MinValue;
            int topAt = 0;
            for (int i = 0; i <= last; i++)
            {
                if (points[i].y > top)
                {
                    top = points[i].y;
                    topAt = i;
                }
                if (i > 0)
                {
                    Assert.Greater(points[i].z, points[i - 1].z, "it does not keep going forward");
                }
            }
            float speedUp = LavaJetRules.Speed * Mathf.Sin(45.0f * Mathf.Deg2Rad);
            float expectedTop = speedUp * speedUp / (2.0f * Physics.gravity.magnitude);
            Assert.AreEqual(expectedTop, top - from.y, 0.15f, "its top is not where a thrown thing's is");
            Assert.That(topAt, Is.InRange(1, last - 1), "it has no top: it only rises or only falls");
            Assert.Greater(flows[1].y, 0.0f, "it does not start upward");
            Assert.Less(flows[last].y, -LavaJetRules.Speed * 0.5f, "it is not falling fast by the end");
            Assert.Less(points[last].y, from.y - 5.0f, "it never came down below where it left");
        }

        /// <summary>The steps its arc is followed in are close together near the staff, where the pour is whole, and open out after.</summary>
        [Test]
        public void ItsArcIsFollowedInShorterStepsNearTheStaff()
        {
            const int steps = LiquidJet.Segments;
            Assert.AreEqual(0.0f, LiquidArc.TimeShare(0, steps, LavaJetRules.Bunch));
            Assert.AreEqual(1.0f, LiquidArc.TimeShare(steps, steps, LavaJetRules.Bunch), 1e-6f);
            float first = LiquidArc.TimeShare(1, steps, LavaJetRules.Bunch);
            float lastStep = 1.0f - LiquidArc.TimeShare(steps - 1, steps, LavaJetRules.Bunch);
            Assert.Less(first * 10.0f, lastStep, "the first step is not much shorter than the last");
            int inThePour = 0;
            for (int i = 1; i <= steps; i++)
            {
                if (LiquidArc.TimeShare(i, steps, LavaJetRules.Bunch) * LavaJetRules.FlightSeconds <= LavaJet.CoreSeconds) inThePour++;
            }
            Assert.GreaterOrEqual(inThePour, 8, "the pour is drawn with too few rings to curve or come in gouts");
            Assert.AreEqual(0.5f, LiquidArc.TimeShare(steps / 2, steps, 1.0f), 1e-6f, "a hose's steps are not even");
        }

        /// <summary>Lava is coloured by its heat: white-yellow at its hottest, through orange and red, to a dark crust; brighter the hotter, all the way.</summary>
        [Test]
        public void ItsColourIsItsHeatFromADarkCrustToWhiteYellow()
        {
            Color cold = LavaJet.Heat(0.0f), hot = LavaJet.Heat(1.0f);
            Assert.Less(cold.maxColorComponent, 0.2f, "cold, it is not a dark crust");
            Assert.Greater(hot.r, 0.95f);
            Assert.Greater(hot.g, 0.85f, "at its hottest it is not near white-yellow");
            float last = -1.0f;
            for (float heat = 0.0f; heat <= 1.0001f; heat += 0.05f)
            {
                Color colour = LavaJet.Heat(heat);
                float bright = colour.r + colour.g + colour.b;
                Assert.Greater(bright, last, $"it is no brighter at heat {heat:0.00} than a little cooler");
                Assert.GreaterOrEqual(colour.r, colour.g, "lava is never greener than it is red");
                Assert.GreaterOrEqual(colour.g, colour.b - 0.01f);
                last = bright;
            }
        }
    }
}
