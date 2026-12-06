using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The vault clip's fitting (VaultClip): its numbers against the file Blender exported, how it is timed to a real obstacle, how high the
    /// body is carried, and which obstacles it is for.
    /// </summary>
    public sealed class VaultClipTests
    {
        private const float Frame = 1.0f / 60.0f;

        [Test]
        public void TheClipsNumbersAreTheExportedFiles()
        {
            BakedMotion motion = VaultClip.Motion;
            Assert.IsNotNull(motion, "no vault clip in Resources: run SourceArt/Vault/vault_build.py --export");
            foreach (string segment in new[] { VaultClip.LeftHand, VaultClip.RightHand })
            {
                Assert.IsTrue(motion.HasSegment(segment), $"the clip has no {segment}");
                Assert.AreEqual(VaultClip.Seconds, (motion.SegmentFrames(segment) - 1) / (float)motion.FramesPerSecond, Frame * 0.5f, $"{segment}'s length");
                var events = new Dictionary<string, float>();
                foreach (KeyValuePair<string, float> e in motion.EventsIn(segment))
                {
                    events[e.Key] = e.Value;
                }
                Assert.AreEqual(VaultClip.PlantSeconds, events["plant"], 1e-4f, $"{segment}: when the hand comes down");
                Assert.AreEqual(VaultClip.ReleaseSeconds, events["release"], 1e-4f, $"{segment}: when the hand lets go");
                Assert.AreEqual(VaultClip.LandSeconds, events["land"], 1e-4f, $"{segment}: when the foot comes down");
            }
        }

        [Test]
        public void TheTwoClipsAreEachOthersMirror()
        {
            BakedMotion motion = VaultClip.Motion;
            BakedPose left = motion.NewPose(), right = motion.NewPose();
            motion.Sample(VaultClip.LeftHand, VaultClip.OverSeconds, false, left);
            motion.Sample(VaultClip.RightHand, VaultClip.OverSeconds, false, right);
            Assert.Greater(left.Hips.x, 0.2f, "over on the left hand, the hips are not out to the right of it");
            Assert.AreEqual(-left.Hips.x, right.Hips.x, 0.01f);
            Assert.AreEqual(left.Hips.y, right.Hips.y, 0.01f);
        }

        [Test]
        public void TheClipIsCarriedAtASteadyPaceSoItsHipsStayOverTheBody()
        {
            BakedMotion motion = VaultClip.Motion;
            BakedPose pose = motion.NewPose();
            for (float t = 0.0f; t <= VaultClip.Seconds; t += Frame)
            {
                motion.Sample(VaultClip.LeftHand, t, false, pose);
                Assert.Less(Mathf.Abs(pose.Hips.z), 0.08f, $"at {t:0.00} s the hips are {pose.Hips.z:0.00} m ahead of the body that carries them");
            }
        }

        [Test]
        public void TheClipIsOverTheTopWhenTheBodyIsAndLandedWhenItLands()
        {
            VaultClip.Timing timing = VaultClip.TimingFor(1.45f, 0.8f, 0.0f);
            Assert.AreEqual(0.0f, timing.ClipSeconds(0.0f), 1e-5f);
            Assert.AreEqual(VaultClip.OverSeconds, timing.ClipSeconds(timing.BeforeTheTop), 1e-4f);
            Assert.AreEqual(VaultClip.LandSeconds, timing.ClipSeconds(timing.Seconds), 1e-4f);
            Assert.AreEqual(VaultClip.Seconds, timing.ClipSeconds(timing.Seconds + 5.0f), 1e-4f, "after the landing the clip runs out at its own speed and stops");
            Assert.AreEqual(1.45f / 2.25f, timing.Along(timing.BeforeTheTop, 1.45f, 0.8f), 1e-4f, "the body is not over the middle of the top when the clip is");
            Assert.AreEqual(1.0f, timing.Along(timing.Seconds, 1.45f, 0.8f), 1e-4f);
            float clip = -1.0f, along = -1.0f;
            for (float t = 0.0f; t <= timing.Seconds; t += Frame)
            {
                Assert.Greater(timing.ClipSeconds(t), clip, $"the clip stood still or ran back at {t:0.00} s");
                Assert.Greater(timing.Along(t, 1.45f, 0.8f), along, $"the body stood still or went back at {t:0.00} s");
                clip = timing.ClipSeconds(t);
                along = timing.Along(t, 1.45f, 0.8f);
            }
        }

        [Test]
        public void TheBodyIsCarriedAtAPaceAndAVaultBegunAgainstTheFenceIsStillSeen()
        {
            VaultClip.Timing run = VaultClip.TimingFor(1.45f, 1.2f, 0.0f);
            Assert.AreEqual(1.45f / VaultClip.PaceMetresPerSecond, run.BeforeTheTop, 1e-4f);
            Assert.AreEqual(1.2f / VaultClip.PaceMetresPerSecond, run.AfterTheTop, 1e-4f);
            VaultClip.Timing pressed = VaultClip.TimingFor(0.4f, 0.75f, 0.0f);
            Assert.GreaterOrEqual(pressed.BeforeTheTop, VaultClip.OverSeconds / VaultClip.FastestPlay - 1e-4f);
            Assert.GreaterOrEqual(pressed.AfterTheTop, (VaultClip.LandSeconds - VaultClip.OverSeconds) / VaultClip.FastestPlay - 1e-4f);
        }

        [Test]
        public void ALongerDropTakesLongerToComeDown()
        {
            float level = VaultClip.TimingFor(1.0f, 0.5f, 0.0f).AfterTheTop;
            float dropped = VaultClip.TimingFor(1.0f, 0.5f, VaultClip.MostDrop).AfterTheTop;
            Assert.Greater(dropped, level * 1.5f);
        }

        [Test]
        public void TheBodyIsCarriedUpToAHigherTopAndDownToALowerLanding()
        {
            const float rise = 1.3f, drop = 0.5f;
            Assert.AreEqual(0.0f, VaultClip.Height(0.0f, rise, drop), 1e-5f);
            Assert.AreEqual(rise - VaultClip.ReferenceTop, VaultClip.Height(VaultClip.OverSeconds, rise, drop), 1e-4f, "over the top, the body is not as much higher as the top is");
            Assert.AreEqual(-drop, VaultClip.Height(VaultClip.LandSeconds, rise, drop), 1e-4f, "landed, the body is not on the ground past the obstacle");
            Assert.AreEqual(0.0f, VaultClip.Height(VaultClip.PushSeconds, VaultClip.LowestTop, 0.0f), 1e-5f,
                "over a low top the body was let down while the foot it takes off from was still on the ground");
        }

        [Test]
        public void TheClipIsForFencesAndLowWalls()
        {
            Assert.IsTrue(VaultClip.Fits(1.0f, 0.2f, 0.0f, 0.0f), "a fence");
            Assert.IsTrue(VaultClip.Fits(1.25f, 0.6f, 0.8f, 0.0f), "a low wall with a drop past it");
            Assert.IsFalse(VaultClip.Fits(0.5f, 0.2f, 0.0f, 0.0f), "a kerb: nothing to put a hand on");
            Assert.IsFalse(VaultClip.Fits(1.9f, 0.2f, 0.0f, 0.0f), "a head-high wall");
            Assert.IsFalse(VaultClip.Fits(1.0f, 1.4f, 0.0f, 0.0f), "a thick block");
            Assert.IsFalse(VaultClip.Fits(1.0f, 0.2f, 2.2f, 0.0f), "a long drop");
            Assert.IsFalse(VaultClip.Fits(1.0f, 0.2f, -0.6f, 0.0f), "a landing well above the start");
            Assert.IsFalse(VaultClip.Fits(1.0f, 0.2f, 0.0f, 0.4f), "a dive through a window");
        }

        [Test]
        public void TheClipComesInQuicklyAndFadesIntoTheRunAfterTheLanding()
        {
            const float blend = PlayerVaulting.ClipBlendInSeconds;
            Assert.AreEqual(0.0f, VaultClip.Weight(0.0f, 0.0f, blend), 1e-5f);
            Assert.AreEqual(1.0f, VaultClip.Weight(blend, 0.1f, blend), 1e-5f);
            Assert.AreEqual(1.0f, VaultClip.Weight(0.4f, VaultClip.LandSeconds, blend), 1e-5f, "the clip let go of the body before it had landed");
            float half = VaultClip.Weight(0.6f, (VaultClip.LandSeconds + VaultClip.Seconds) * 0.5f, blend);
            Assert.That(half, Is.InRange(0.3f, 0.7f));
            Assert.AreEqual(0.0f, VaultClip.Weight(0.8f, VaultClip.Seconds, blend), 1e-5f);
        }

        [Test]
        public void TheHandIsHeldOnTheTopFromThePlantToTheRelease()
        {
            Assert.AreEqual(0.0f, VaultClip.HandOnTop(0.0f), 1e-5f);
            Assert.AreEqual(1.0f, VaultClip.HandOnTop(VaultClip.PlantSeconds), 1e-5f);
            Assert.AreEqual(1.0f, VaultClip.HandOnTop((VaultClip.PlantSeconds + VaultClip.ReleaseSeconds) * 0.5f), 1e-5f);
            Assert.AreEqual(1.0f, VaultClip.HandOnTop(VaultClip.ReleaseSeconds), 1e-5f);
            Assert.AreEqual(0.0f, VaultClip.HandOnTop(VaultClip.ReleaseSeconds + 0.1f), 1e-5f);
        }
    }
}
