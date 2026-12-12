using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The Venom Staff's numbers (docs/STAFFS.md; owner, 2026-12-12: "a poison version of the water and lava staff that functions the same
    /// but it shoots a purple poison liquid"): between the two in how it flies and how it hurts, it poisons, and it is purple.
    /// </summary>
    public sealed class VenomJetTests
    {
        [Test]
        public void ItFliesAndHurtsBetweenTheWaterAndTheLavaAndItPoisons()
        {
            Assert.Greater(VenomJetRules.Speed, LavaJetRules.Speed, "it leaves the staff no faster than lava");
            Assert.Less(VenomJetRules.Speed, WaterJetRules.Speed, "it leaves the staff as fast as water");
            Assert.AreEqual(1.0f, VenomJetRules.GravityShare, "it falls as a thing thrown does, as the other two");
            Assert.Greater(VenomJetRules.FlightSeconds, 2.0f * VenomJetRules.Speed / Physics.gravity.magnitude,
                "thrown straight up, it is not followed until it is down again");
            float venom = VenomJetRules.DamagePerTick / VenomJetRules.TickSeconds;
            Assert.Greater(venom, WaterJetRules.DamagePerTick / WaterJetRules.TickSeconds, "its ticks hurt no more than water's");
            Assert.Less(venom, LavaJetRules.DamagePerTick / LavaJetRules.TickSeconds, "its ticks hurt as much as lava's: the poison is its sting");
            Assert.Greater(venom, 2.0f * WaterJetRules.DamagePerTick / WaterJetRules.TickSeconds - 0.01f, "held on a body it does not hurt a fair amount");
            Assert.AreEqual(PoisonEffect.DefaultSeconds, VenomJetRules.PoisonSeconds, "its poison does not last as long as the poison gas spell's");
            Assert.AreEqual(PoisonEffect.DefaultDamagePerSecond, VenomJetRules.PoisonPerSecond, "nor is it as strong");
            Assert.Greater(VenomJetRules.ManaPerSecond, WaterJetRules.ManaPerSecond);
            Assert.Less(VenomJetRules.ManaPerSecond, LavaJetRules.ManaPerSecond);
            Assert.AreEqual(1, VenomJetRules.TicksIn(0.0f), "the first tick the moment the jet lands");
            Assert.AreEqual(0, VenomJetRules.TicksIn(-1.0f));
        }

        /// <summary>Owner, 2026-12-12: "more thick like a purple version of the magma": as thick as the lava's pour, and purple all the way down its heat.</summary>
        [Test]
        public void ItIsAsThickAsTheLavaAndPurpleFromItsCrustToItsBrightest()
        {
            Assert.AreEqual(LavaJet.GobsPerSecond, VenomJet.GobsPerSecond, "it breaks into more or fewer gobs than the lava");
            Assert.AreEqual(LavaJet.GobSizeLeast, VenomJet.GobSizeLeast);
            Assert.AreEqual(LavaJet.GobSizeMost, VenomJet.GobSizeMost);
            Assert.AreEqual(LavaJet.CoreRadiusStart, VenomJet.CoreRadiusStart, "its pour is thinner or thicker than the lava's");
            Assert.Less(VenomJet.Heat(0.0f).maxColorComponent, 0.2f, "cold, it is not a dark crust");
            // Owner, 2026-12-12: "the venom reads as magic aura instead of purple goo, it shouldnt have any glow to it like the magma does".
            Assert.AreEqual(1.0f, VenomJet.Glow, "it is drawn brighter than its colours: the bloom makes an aura of it");
            Assert.Less(VenomJet.Heat(1.0f).maxColorComponent, 0.85f, "its brightest is bright enough to bloom: goo, not light");
            Assert.Greater(LavaJet.Heat(1.0f).maxColorComponent, 0.95f, "setup: the lava's brightest is what glows");
            float last = -1.0f;
            for (float heat = 0.0f; heat <= 1.0001f; heat += 0.05f)
            {
                Color colour = VenomJet.Heat(heat);
                float bright = colour.r + colour.g + colour.b;
                Assert.Greater(bright, last, $"it is no brighter at heat {heat:0.00} than a little cooler");
                Assert.Greater(colour.b, colour.r, $"at heat {heat:0.00} it is redder than it is blue: not purple");
                Assert.Greater(colour.r, colour.g, $"at heat {heat:0.00} it is greener than it is red: not purple");
                last = bright;
            }
        }

        [Test]
        public void ItIsAnItemCalledVenomStaff()
        {
            Assert.IsTrue(CityX.Items.ItemRegistry.TryGet(CityX.Items.ItemRegistry.VenomStaff, out CityX.Items.ItemDefinition definition));
            Assert.AreEqual("Venom Staff", definition.DisplayName);
            Assert.AreEqual(CityX.Items.EquipSlots.Primary, definition.EquipSlot);
        }
    }
}
