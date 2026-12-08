using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Height in the Wraith's and the Crimson Claw's fights (owner, 2026-12-07: "they can hit you when they are below you and you are standing
    /// way above"): the Wraith floats to a prey's level and strikes only level with it, and drifts at heights of its own; the Claw keeps to the
    /// ground and reaches only a step up or down.
    /// </summary>
    public sealed class WraithHeightTests
    {
        private const float Dt = 1.0f / 60.0f;

        private static WraithHunt.Prey PreyAt(Vector3 position)
        {
            return new WraithHunt.Prey { Exists = true, Position = position, Forward = Vector3.forward };
        }

        /// <summary>Its root over ground at <paramref name="groundY"/>, as it hovers.</summary>
        private static Vector3 Hovering(float x, float groundY, float z) => new Vector3(x, groundY + WraithDrift.HoverHeight, z);

        [Test]
        public void ItNeverLungesAtAPreyStandingAboveItButDoesLevelWithIt()
        {
            var hunt = new WraithHunt();
            // Right behind a turned back, but the prey stands on a ledge 3 m up.
            Vector3 under = Hovering(0.0f, 0.0f, -1.5f);
            for (int i = 0; i < 120; i++) hunt.Tick(Dt, under, PreyAt(new Vector3(0.0f, 3.0f, 0.0f)), false);
            Assert.AreEqual(WraithPhase.Stalking, hunt.Phase, "it lunged at someone standing over it");

            // Floated up level with them, it does.
            Vector3 level = Hovering(0.0f, 3.0f, -1.5f);
            for (int i = 0; i < 120 && hunt.Phase == WraithPhase.Stalking; i++) hunt.Tick(Dt, level, PreyAt(new Vector3(0.0f, 3.0f, 0.0f)), false);
            Assert.AreEqual(WraithPhase.Lunging, hunt.Phase, "level with a turned back it never lunged");
        }

        [Test]
        public void ItNoticesAPreyCloseAboveButNotOneFarUp()
        {
            var hunt = new WraithHunt();
            hunt.Tick(Dt, Hovering(0.0f, 0.0f, 0.0f), PreyAt(new Vector3(5.0f, WraithHunt.RiseMostMetres + 4.0f, 0.0f)), false);
            Assert.AreEqual(WraithPhase.Drifting, hunt.Phase, "it went after someone on a roof far over it");
            hunt.Tick(Dt, Hovering(0.0f, 0.0f, 0.0f), PreyAt(new Vector3(5.0f, 4.0f, 0.0f)), false);
            Assert.AreEqual(WraithPhase.Stalking, hunt.Phase, "it left alone someone standing close above it");
        }

        [Test]
        public void ItRisesAndSinksAFloatNotAJump()
        {
            float y = 0.0f;
            float most = 0.0f;
            for (int i = 0; i < 600; i++)
            {
                float next = WraithDrift.EaseHeight(y, 6.0f, Dt);
                most = Mathf.Max(most, (next - y) / Dt);
                y = next;
            }
            Assert.LessOrEqual(most, WraithDrift.ClimbSpeed + 1e-3f, "it shot up");
            Assert.AreEqual(6.0f, y, 0.05f, "it never got there");
        }

        [Test]
        public void ItDriftsAtHeightsOfItsOwnFromTheStreetUpward()
        {
            var drift = new WraithDrift(7, Vector3.zero);
            float low = float.MaxValue, high = float.MinValue;
            Vector3 at = Vector3.zero;
            for (float t = 0.0f; t < 600.0f; t += 0.05f)
            {
                at += drift.Tick(at, 0.05f) * 0.05f;
                low = Mathf.Min(low, drift.Altitude);
                high = Mathf.Max(high, drift.Altitude);
            }
            Assert.GreaterOrEqual(low, 0.0f);
            Assert.LessOrEqual(high, WraithDrift.AltitudeMost);
            Assert.Less(low, 0.5f, "it never came down by the street");
            Assert.Greater(high, 2.5f, "it never floated up");
        }

        [Test]
        public void TheClawReachesAStepUpOrDownAndNothingAboveIt()
        {
            float root = 10.0f + CrimsonClaw.HoverHeightAboveGround;   // standing on ground at 10 m
            Assert.IsTrue(CrimsonClaw.WithinHeight(root, 10.0f), "level");
            Assert.IsTrue(CrimsonClaw.WithinHeight(root, 11.0f), "a step up");
            Assert.IsTrue(CrimsonClaw.WithinHeight(root, 9.0f), "a step down");
            Assert.IsFalse(CrimsonClaw.WithinHeight(root, 13.5f), "on a ledge over it");
            Assert.IsFalse(CrimsonClaw.WithinHeight(root, 6.0f), "off a ledge under it");
        }
    }
}
