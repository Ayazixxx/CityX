using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The water staff's rules (docs/STAFFS.md): what the jet reaches, the throw it gives, and how its "3 damage consecutively" adds up.</summary>
    public sealed class WaterJetTests
    {
        /// <summary>The jet is thrown (owner, 2026-12-12): aimed up it rises, tops out where a thrown thing does, and comes down again.</summary>
        [Test]
        public void AimedUpTheJetRisesThenComesDownAgain()
        {
            var points = new Vector3[LiquidJet.Segments + 1];
            var flows = new Vector3[LiquidJet.Segments + 1];
            Vector3 from = new Vector3(0.0f, 500.0f, 0.0f);   // high over everything: nothing to land on
            Vector3 aim = Quaternion.AngleAxis(-30.0f, Vector3.right) * Vector3.forward;
            int last = LiquidArc.Trace(from, aim, WaterJetRules.Speed, WaterJetRules.GravityShare, WaterJetRules.FlightSeconds, WaterJetRules.Bunch, null,
                points, flows, out bool lands, out _, out _, out _);

            Assert.IsFalse(lands, "setup: it landed on something in the empty sky");
            float top = float.MinValue;
            for (int i = 0; i <= last; i++)
            {
                top = Mathf.Max(top, points[i].y);
            }
            float speedUp = WaterJetRules.Speed * Mathf.Sin(30.0f * Mathf.Deg2Rad);
            Assert.AreEqual(speedUp * speedUp / (2.0f * Physics.gravity.magnitude), top - from.y, 0.2f, "its top is not where a thrown thing's is");
            Assert.Greater(flows[1].y, 0.0f, "it does not start upward");
            Assert.Less(points[last].y, from.y - 5.0f, "it never came down below where it left");
            Assert.Greater(WaterJetRules.FlightSeconds, 2.0f * WaterJetRules.Speed / Physics.gravity.magnitude,
                "thrown straight up, it is not followed until it is down again");
            Assert.Greater(WaterJetRules.Speed, LavaJetRules.Speed, "water is thin: it leaves the staff faster than lava");
            Assert.Less(WaterJet.CoreSeconds * WaterJetRules.Speed, 5.0f, "the core holds together for more than its first metres: a beam again");
        }

        [Test]
        public void TheThrowGoesAlongTheJetAndLiftsALittle()
        {
            Vector3 thrown = WaterJetRules.KnockdownVelocity(new Vector3(0.0f, -0.3f, 1.0f).normalized);
            Assert.AreEqual(WaterJetRules.KnockdownSpeed, thrown.z, 1e-3f, "along the jet, flat");
            Assert.AreEqual(0.0f, thrown.x, 1e-3f);
            Assert.AreEqual(WaterJetRules.KnockdownLift, thrown.y, 1e-3f, "lifted off the ground, however the jet points down");
        }

        /// <summary>Water does not cut: its hits are struck in a bloodless scope, which closes behind them.</summary>
        [Test]
        public void AWaterHitDrawsNoBloodAndTheScopeCloses()
        {
            Assert.IsFalse(CityX.Character.DamageContext.Bloodless);
            using (CityX.Character.DamageContext.WithoutBlood())
            {
                Assert.IsTrue(CityX.Character.DamageContext.Bloodless);
            }
            Assert.IsFalse(CityX.Character.DamageContext.Bloodless, "the scope did not close");
        }

        /// <summary>Owner: "a bit of damage not much though just like 3 damage consecutively as you are spraying".</summary>
        [Test]
        public void ThreeDamageATickTenASecondWellUnderTheIceStaff()
        {
            Assert.AreEqual(3.0f, WaterJetRules.DamagePerTick);
            Assert.AreEqual(1, WaterJetRules.TicksIn(0.0f), "the first tick the moment the jet lands");
            Assert.AreEqual(4, WaterJetRules.TicksIn(1.0f));
            Assert.AreEqual(0, WaterJetRules.TicksIn(-1.0f));
            float aSecond = WaterJetRules.DamagePerTick / WaterJetRules.TickSeconds;
            float iceStaff = 8.0f / IceShardCaster.StaffShotSeconds;
            Assert.Less(aSecond, iceStaff * 0.5f, "the hose hurts much less than the ice staff");
            Assert.Greater(WaterJetRules.ManaPerSecond, 0.0f, "it costs mana, as every staff does");
        }
    }
}
