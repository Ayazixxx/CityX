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
        public void ItIsHeavyItReachesLessFarAndFallsShorterThanTheWater()
        {
            Assert.Less(LavaJetRules.Range, WaterJetRules.Range);
            Assert.Less(LavaJet.Speed, WaterJet.Speed, "lava is thick: it leaves the staff slower");
            Assert.Greater(LavaJet.GravityShare, WaterJet.GravityShare, "and falls shorter");
            Assert.Greater(LavaJet.CoreRadiusStart, WaterJet.CoreRadiusStart, "and pours thicker");
            Assert.Less(LavaJet.BlobsPerSecond, WaterJet.SprayPerSecond * 0.5f, "thick, it sheds few drops");
            Vector3 from = new Vector3(0.0f, 1.8f, 0.0f);
            Assert.IsTrue(WaterJetRules.InStream(from, Vector3.forward, from + Vector3.forward * 6.0f, LavaJetRules.Range, LavaJetRules.StreamRadius, LavaJetRules.ConeDegrees));
            Assert.IsFalse(WaterJetRules.InStream(from, Vector3.forward, from + Vector3.forward * (LavaJetRules.Range + 1.0f),
                LavaJetRules.Range, LavaJetRules.StreamRadius, LavaJetRules.ConeDegrees), "past its reach");
            Assert.IsFalse(WaterJetRules.InStream(from, Vector3.forward, from + Vector3.forward * 6.0f + Vector3.right * 1.5f,
                LavaJetRules.Range, LavaJetRules.StreamRadius, LavaJetRules.ConeDegrees), "beside the line");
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
