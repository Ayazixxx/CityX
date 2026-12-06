using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The vault clips' fitting (VaultClip): each clip's numbers against the file Blender exported, which clip is for which obstacle, how a
    /// clip is timed to a real obstacle, how high the body is carried, and what holds its hands or its foot on the top.
    /// </summary>
    public sealed class VaultClipTests
    {
        private const float Frame = 1.0f / 60.0f;

        private const float OpenSky = float.PositiveInfinity;

        private static IEnumerable<string> SegmentsOf(VaultClip clip)
        {
            yield return clip.Left;
            if (clip.Right != clip.Left)
            {
                yield return clip.Right;
            }
        }

        [Test]
        public void EveryClipsNumbersAreTheExportedFiles()
        {
            BakedMotion motion = VaultClip.Motion;
            Assert.IsNotNull(motion, "no vault clips in Resources: run SourceArt/Vault/vault_build.py --export");
            foreach (VaultClip clip in VaultClip.All)
            {
                foreach (string segment in SegmentsOf(clip))
                {
                    Assert.IsTrue(motion.HasSegment(segment), $"the file has no {segment}");
                    Assert.AreEqual(clip.Seconds, (motion.SegmentFrames(segment) - 1) / (float)motion.FramesPerSecond, Frame * 0.5f, $"{segment}'s length");
                    var events = new Dictionary<string, float>();
                    foreach (KeyValuePair<string, float> e in motion.EventsIn(segment))
                    {
                        events[e.Key] = e.Value;
                    }
                    Assert.AreEqual(clip.PushSeconds, events["push"], 1e-4f, $"{segment}: when the foot leaves the ground");
                    Assert.AreEqual(clip.LandSeconds, events["land"], 1e-4f, $"{segment}: when the foot comes down");
                    if (clip.On != VaultClip.Contact.None)
                    {
                        Assert.AreEqual(clip.PlantSeconds, events["plant"], 1e-4f, $"{segment}: when the hand or the foot comes down on the top");
                        Assert.AreEqual(clip.ReleaseSeconds, events["release"], 1e-4f, $"{segment}: when it leaves the top");
                    }
                    if (events.TryGetValue("let_go", out float letGo))
                    {
                        Assert.AreEqual(clip.LetGoSeconds, letGo, 1e-4f, $"{segment}: when the second hand lets go");
                    }
                    else if (clip.On == VaultClip.Contact.BothHands)
                    {
                        Assert.AreEqual(clip.ReleaseSeconds, clip.LetGoSeconds, 1e-4f, $"{segment}: both hands leave the top together");
                    }
                    Assert.That(clip.DownSeconds, Is.InRange(clip.OverSeconds - 1e-4f, clip.LandSeconds), $"{segment}: the body starts down before it is over the top, or after it has landed");
                }
            }
        }

        [Test]
        public void ATwoSidedClipsSidesAreEachOthersMirror()
        {
            BakedMotion motion = VaultClip.Motion;
            BakedPose left = motion.NewPose(), right = motion.NewPose();
            foreach (VaultClip clip in VaultClip.All)
            {
                if (clip.Left == clip.Right)
                {
                    continue;
                }
                for (float t = 0.0f; t <= clip.Seconds; t += 0.1f)
                {
                    motion.Sample(clip.Left, t, false, left);
                    motion.Sample(clip.Right, t, false, right);
                    Assert.AreEqual(-left.Hips.x, right.Hips.x, 0.01f, $"{clip.Left} at {t:0.0} s");
                    Assert.AreEqual(left.Hips.y, right.Hips.y, 0.01f, $"{clip.Left} at {t:0.0} s");
                }
            }
            motion.Sample(VaultClip.Speed.Left, VaultClip.Speed.OverSeconds, false, left);
            Assert.Greater(left.Hips.x, 0.2f, "over a fence on the left hand, the hips are not out to the right of it");
            motion.Sample(VaultClip.High.Left, VaultClip.High.OverSeconds, false, left);
            Assert.Greater(left.Hips.x, 0.2f, "over a wall with the left hand staying on it, the hips are not out to the right of it");
        }

        [Test]
        public void EveryClipIsCarriedAtASteadyPaceSoItsHipsStayNearTheBody()
        {
            BakedMotion motion = VaultClip.Motion;
            BakedPose pose = motion.NewPose();
            foreach (VaultClip clip in VaultClip.All)
            {
                // In front of a wall as high as the chest the run is taken up into the rise: the hips hang back from the body that
                // carries them until they are over it.
                float most = clip == VaultClip.High ? 0.25f : 0.08f;
                for (float t = 0.0f; t <= clip.Seconds; t += Frame)
                {
                    motion.Sample(clip.Left, t, false, pose);
                    bool atAnEnd = t < 0.05f || t > clip.LandSeconds;
                    Assert.Less(Mathf.Abs(pose.Hips.z), atAnEnd ? 0.08f : most, $"{clip.Left} at {t:0.00} s: the hips are {pose.Hips.z:0.00} m from the body that carries them");
                }
            }
        }

        [Test]
        public void EachObstacleHasItsOwnMove()
        {
            Assert.AreSame(VaultClip.Speed, VaultClip.For(1.0f, 0.2f, 0.0f, OpenSky, true), "a fence");
            Assert.AreSame(VaultClip.Speed, VaultClip.For(1.25f, 0.4f, 0.8f, OpenSky, true), "a low wall with a drop past it");
            Assert.AreSame(VaultClip.Speed, VaultClip.For(1.0f, 0.2f, 2.2f, OpenSky, true), "a fence with a long drop past it");
            Assert.AreSame(VaultClip.Hurdle, VaultClip.For(0.5f, 0.2f, 0.0f, OpenSky, true), "a kerb: nothing to put a hand on");
            Assert.AreSame(VaultClip.Hurdle, VaultClip.For(0.5f, 0.2f, 0.0f, OpenSky, false), "a kerb between two posts");
            Assert.AreSame(VaultClip.High, VaultClip.For(1.9f, 0.2f, 0.0f, OpenSky, true), "a head-high wall");
            Assert.AreSame(VaultClip.Step, VaultClip.For(1.0f, 1.4f, 0.0f, OpenSky, true), "a deep block");
            Assert.AreSame(VaultClip.Step, VaultClip.For(1.0f, 0.7f, 0.0f, OpenSky, true), "a wall too deep to swing the legs over in one");
            Assert.AreSame(VaultClip.Step, VaultClip.For(0.5f, 1.4f, 0.0f, OpenSky, true), "a low deep one");
            Assert.AreSame(VaultClip.Kong, VaultClip.For(1.0f, 0.2f, 0.0f, OpenSky, false), "a fence between two posts");
            Assert.AreSame(VaultClip.Kong, VaultClip.For(1.8f, 0.2f, 0.0f, OpenSky, false), "a high wall between two posts");
            Assert.AreSame(VaultClip.Kong, VaultClip.For(1.5f, 0.3f, -0.6f, 1.86f, false), "a window from the street, the room's floor above it");
            Assert.AreSame(VaultClip.Kong, VaultClip.For(0.9f, 0.3f, 0.6f, 1.86f, false), "the same window from the room");
            Assert.AreSame(VaultClip.Speed, VaultClip.For(1.0f, 0.3f, 0.0f, 2.3f, true), "a wide shop front with its glass gone");
            Assert.IsNull(VaultClip.For(1.0f, 0.3f, 0.0f, 1.2f, false), "a low opening: a dive, the path's");
            Assert.IsNull(VaultClip.For(1.8f, 1.4f, 0.0f, OpenSky, true), "a high top that is deep as well");
            Assert.IsNull(VaultClip.For(1.0f, 0.2f, -0.7f, OpenSky, true), "a top that hardly stands over the ground past it");
            Assert.IsNull(VaultClip.For(0.5f, 0.2f, 0.0f, 1.9f, true), "something low under a lintel lower than a running body");
        }

        [Test]
        public void TheClipIsOverTheTopWhenTheBodyIsAndLandedWhenItLands()
        {
            foreach (VaultClip clip in VaultClip.All)
            {
                VaultClip.Timing timing = clip.TimingFor(1.45f, 0.8f, 0.0f);
                Assert.IsFalse(timing.EndsInTheAir);
                Assert.AreEqual(0.0f, timing.ClipSeconds(0.0f), 1e-5f);
                Assert.AreEqual(clip.OverSeconds, timing.ClipSeconds(timing.BeforeTheTop), 1e-4f);
                Assert.AreEqual(clip.LandSeconds, timing.ClipSeconds(timing.Seconds), 1e-4f);
                Assert.AreEqual(clip.Seconds, timing.ClipSeconds(timing.Seconds + 5.0f), 1e-4f, "after the landing the clip runs out at its own speed and stops");
                Assert.AreEqual(1.45f / 2.25f, timing.Along(timing.BeforeTheTop, 1.45f, 0.8f), 1e-4f, "the body is not over the middle of the top when the clip is");
                Assert.AreEqual(1.0f, timing.Along(timing.Seconds, 1.45f, 0.8f), 1e-4f);
                float at = -1.0f, along = -1.0f;
                for (float t = 0.0f; t <= timing.Seconds; t += Frame)
                {
                    Assert.Greater(timing.ClipSeconds(t), at, $"{clip.Left} stood still or ran back at {t:0.00} s");
                    Assert.Greater(timing.Along(t, 1.45f, 0.8f), along, $"the body stood still or went back at {t:0.00} s");
                    at = timing.ClipSeconds(t);
                    along = timing.Along(t, 1.45f, 0.8f);
                }
            }
        }

        [Test]
        public void TheBodyIsCarriedAtAPaceAndAVaultBegunAgainstTheFenceIsStillSeen()
        {
            foreach (VaultClip clip in VaultClip.All)
            {
                VaultClip.Timing run = clip.TimingFor(3.0f, 2.5f, 0.0f);
                Assert.AreEqual(3.0f / clip.Pace, run.BeforeTheTop, 1e-4f);
                Assert.AreEqual(2.5f / clip.Pace, run.AfterTheTop, 1e-4f);
                VaultClip.Timing pressed = clip.TimingFor(0.4f, 0.75f, 0.0f);
                Assert.GreaterOrEqual(pressed.BeforeTheTop, clip.OverSeconds / VaultClip.FastestPlay - 1e-4f);
                Assert.GreaterOrEqual(pressed.AfterTheTop, (clip.LandSeconds - clip.OverSeconds) / VaultClip.FastestPlay - 1e-4f);
            }
        }

        [Test]
        public void ALongerDropTakesLongerToComeDown()
        {
            float level = VaultClip.Speed.TimingFor(1.0f, 0.5f, 0.0f).AfterTheTop;
            float dropped = VaultClip.Speed.TimingFor(1.0f, 0.5f, VaultClip.MostDrop).AfterTheTop;
            Assert.Greater(dropped, level * 1.5f);
        }

        [Test]
        public void PastALongDropTheVaultEndsInTheAirAndTheClipFadesIntoTheFall()
        {
            foreach (VaultClip clip in VaultClip.All)
            {
                const float drop = 2.0f, blend = PlayerVaulting.ClipBlendInSeconds;
                VaultClip.Timing timing = clip.TimingFor(1.2f, 0.8f, drop);
                Assert.IsTrue(timing.EndsInTheAir, "a two metre drop is landed by the clip");
                Assert.AreEqual(clip.AirSeconds, timing.ClipSeconds(timing.Seconds), 1e-4f, "the body is let go somewhere else in the clip");
                Assert.That(clip.AirSeconds, Is.InRange(clip.DownSeconds, clip.LandSeconds));
                Assert.AreEqual(clip.LandSeconds, timing.ClipSeconds(timing.Seconds + 5.0f), 1e-4f, "let go, the clip went on into its landing");
                Assert.GreaterOrEqual(clip.Height(clip.AirSeconds, clip.ReferenceTop + 0.2f, drop, true), 0.0f, $"{clip.Left}: the body was carried down the drop: it falls that");
                Assert.AreEqual(1.0f, clip.Weight(timing.Seconds, clip.AirSeconds, blend, true), 1e-4f, "the clip let go of the body before the vault did");
                Assert.AreEqual(0.0f, clip.Weight(timing.Seconds + 1.0f, clip.LandSeconds, blend, true), 1e-4f, "the clip was left on a falling body");
            }
        }

        [Test]
        public void TheBodyIsCarriedUpToAHigherTopAndDownToALowerLanding()
        {
            foreach (VaultClip clip in VaultClip.All)
            {
                float rise = clip.ReferenceTop + 0.3f, drop = 0.5f;
                Assert.AreEqual(0.0f, clip.Height(0.0f, rise, drop), 1e-5f);
                Assert.AreEqual(rise - clip.ReferenceTop, clip.Height(clip.OverSeconds, rise, drop), 1e-4f, $"{clip.Left}: over the top, the body is not as much higher as the top is");
                Assert.AreEqual(-drop, clip.Height(clip.LandSeconds, rise, drop), 1e-4f, $"{clip.Left}: landed, the body is not on the ground past the obstacle");
                Assert.AreEqual(0.6f, clip.Height(clip.LandSeconds, rise, -0.6f), 1e-4f, $"{clip.Left}: landed on higher ground, the body is not on it");
                Assert.AreEqual(0.0f, clip.Height(clip.PushSeconds, clip.ReferenceTop - 0.2f, 0.0f), 1e-5f,
                    $"{clip.Left}: over a lower top the body was let down while the foot it takes off from was still on the ground");
            }
        }

        [Test]
        public void TheClipComesInQuicklyAndFadesIntoTheRunAfterTheLanding()
        {
            const float blend = PlayerVaulting.ClipBlendInSeconds;
            foreach (VaultClip clip in VaultClip.All)
            {
                Assert.AreEqual(0.0f, clip.Weight(0.0f, 0.0f, blend), 1e-5f);
                Assert.AreEqual(1.0f, clip.Weight(blend, 0.1f, blend), 1e-5f);
                Assert.AreEqual(1.0f, clip.Weight(0.4f, clip.LandSeconds, blend), 1e-5f, "the clip let go of the body before it had landed");
                float half = clip.Weight(0.6f, (clip.LandSeconds + clip.Seconds) * 0.5f, blend);
                Assert.That(half, Is.InRange(0.3f, 0.7f));
                Assert.AreEqual(0.0f, clip.Weight(0.8f, clip.Seconds, blend), 1e-5f);
            }
        }

        [Test]
        public void WhatAClipPutsOnTheTopIsHeldThereFromThePlantToTheRelease()
        {
            foreach (VaultClip clip in VaultClip.All)
            {
                if (clip.On == VaultClip.Contact.None)
                {
                    Assert.AreEqual(0.0f, clip.OnTop(clip.OverSeconds), 1e-5f, $"{clip.Left} puts nothing on the top");
                    continue;
                }
                Assert.AreEqual(0.0f, clip.OnTop(0.0f), 1e-5f);
                Assert.AreEqual(1.0f, clip.OnTop(clip.PlantSeconds), 1e-5f);
                Assert.AreEqual(1.0f, clip.OnTop((clip.PlantSeconds + clip.ReleaseSeconds) * 0.5f), 1e-5f);
                Assert.AreEqual(1.0f, clip.OnTop(clip.ReleaseSeconds), 1e-5f);
                Assert.AreEqual(0.0f, clip.OnTop(clip.ReleaseSeconds + 0.1f), 1e-5f);
                Assert.AreEqual(clip.On == VaultClip.Contact.BothHands ? 1.0f : 0.0f, clip.OtherOnTop(clip.PlantSeconds), 1e-5f, $"{clip.Left}: the second hand");
            }
            VaultClip high = VaultClip.High;
            float between = (high.LetGoSeconds + 0.1f + high.ReleaseSeconds) * 0.5f;
            Assert.AreEqual(0.0f, high.OtherOnTop(between), 1e-5f, "over a high wall the second hand did not let go to let the legs by");
            Assert.AreEqual(1.0f, high.OnTop(between), 1e-5f, "over a high wall the first hand let go with the second");
        }
    }
}
