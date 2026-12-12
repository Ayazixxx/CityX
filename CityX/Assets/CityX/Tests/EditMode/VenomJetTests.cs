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
            Assert.Greater(VenomJetRules.PoisonPerSecond * VenomJetRules.PoisonSeconds, 20.0f, "the poison it leaves is hardly worth the name");
            Assert.Greater(VenomJetRules.ManaPerSecond, WaterJetRules.ManaPerSecond);
            Assert.Less(VenomJetRules.ManaPerSecond, LavaJetRules.ManaPerSecond);
            Assert.AreEqual(1, VenomJetRules.TicksIn(0.0f), "the first tick the moment the jet lands");
            Assert.AreEqual(0, VenomJetRules.TicksIn(-1.0f));
            Assert.Less(VenomJet.DropsPerSecond, WaterJet.DropsPerSecond, "thicker than water, it breaks into fewer drops");
            Assert.Greater(VenomJet.DropSizeLeast, WaterJet.DropSizeLeast, "and bigger ones");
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
