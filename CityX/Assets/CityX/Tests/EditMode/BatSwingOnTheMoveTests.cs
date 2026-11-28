using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE BAT SWUNG ON THE MOVE (owner, 2026-11-27: "the feet kind of glide across the floor in some of those bat swing animations especially moving to
    /// swing hits ... it registers as if their legs are making them move instead of gliding across the floor"; docs/BAT_SWINGS.md): a swing thrown at a
    /// walk or a sprint is its own attack, the standing swing's body over legs that stride, and its clip's feet stand on the very ground the game
    /// takes the body over. It steps in and plants (owner, 2026-11-28: "the clicking swing while moving feels bad and the animation looks bad", "do what
    /// you think would be best"): the same step every time, about 1.1 m out of a walk and 2.1 m out of a sprint, at a stand as the blow is over and
    /// the keys have the body again. The feet on the real body are BatSwingPlayTests'.
    /// </summary>
    public sealed class BatSwingOnTheMoveTests
    {
        private static readonly SwordStrikeKind[] OnTheMove = { SwordStrikeKind.BatSwingWalk, SwordStrikeKind.BatSwingRun, SwordStrikeKind.BatBackswingWalk };

        [Test]
        public void ASwingIsThrownAsThePaceTheBodyCameInAtHasIt()
        {
            Assert.AreEqual(SwordStrikeKind.BatSwing, SwordStrikes.BatAtPace(SwordStrikeKind.BatSwing, 0.0f));
            Assert.AreEqual(SwordStrikeKind.BatSwing, SwordStrikes.BatAtPace(SwordStrikeKind.BatSwing, SwordStrikes.CarriedFromSpeed - 0.1f), "a body barely moving swings standing");
            Assert.AreEqual(SwordStrikeKind.BatSwingWalk, SwordStrikes.BatAtPace(SwordStrikeKind.BatSwing, SwordStrikes.WalkPace));
            Assert.AreEqual(SwordStrikeKind.BatSwingRun, SwordStrikes.BatAtPace(SwordStrikeKind.BatSwing, SwordStrikes.SprintPace));
            Assert.AreEqual(SwordStrikeKind.BatBackswing, SwordStrikes.BatAtPace(SwordStrikeKind.BatBackswing, 0.0f));
            Assert.AreEqual(SwordStrikeKind.BatBackswingWalk, SwordStrikes.BatAtPace(SwordStrikeKind.BatBackswing, SwordStrikes.WalkPace));
            foreach (SwordStrikeKind kind in OnTheMove)
            {
                SwordStrikeKind standing = SwordStrikes.BatStanding(kind);
                Assert.IsTrue(SwordStrikes.IsBat(kind) && SwordStrikes.IsBatOnTheMove(kind) && !SwordStrikes.IsBatOnTheMove(standing), kind.ToString());
                Assert.IsTrue(SwordStrikes.TryGet(SwordStrikes.NameOf(kind), out SwordStrikeKind back) && back == kind, kind + "'s name does not travel to the other players");
                Assert.AreNotEqual(SwordStrikes.NameOf(standing), SwordStrikes.NameOf(kind));
                Assert.Contains(kind, SwordStrikes.All);
                // The same swing: its timing to the frame, and no step of the standing kind (it steps in: SteppedInShare).
                Assert.AreEqual(SwordStrikes.TimingOf(standing).Contact, SwordStrikes.TimingOf(kind).Contact);
                Assert.AreEqual(SwordStrikes.Seconds(standing), SwordStrikes.Seconds(kind));
                Assert.AreEqual(0.0f, SwordStrikes.StepMetres(kind));
                // The swing has the legs until the keys have the body again; from then a moving body's are its walk's or its run's.
                // (As the blow is over: bat_pose.py's keys_back.)
                float keysBack = SwordStrikes.KeysBackAt(kind);
                SwordStrikes.StrikeTiming timing = SwordStrikes.TimingOf(kind);
                Assert.AreEqual(timing.Contact + timing.Follow * SwordStrikes.LiveToFollowShare, keysBack, 0.001f, "the keys do not have the body again as the blow is over");
                Assert.That(keysBack, Is.InRange(0.40f, 0.46f));
                Assert.AreEqual(1.0f, SwordStrikes.ClipLegs(kind, SwordStrikes.SprintPace, keysBack - 0.02f));
                Assert.AreEqual(0.0f, SwordStrikes.ClipLegs(kind, SwordStrikes.SprintPace, keysBack + 0.02f));
                Assert.AreEqual(1.0f, SwordStrikes.ClipLegs(kind, 0.0f, keysBack + 0.02f), "stopped, the body stands on its clip's legs");
            }
        }

        [Test]
        public void ASwingOnTheMoveStepsInTheSameWayEveryTimeAndStandsAsTheKeysHaveTheBodyAgain()
        {
            const float step = 0.43f, dt = 0.0005f;
            float summed = 0.0f;
            for (float t = 0.0f; t < 1.2f; t += dt)
            {
                if (Mathf.Abs(t - 0.2f) < dt * 0.5f || Mathf.Abs(t - 0.35f) < dt * 0.5f || Mathf.Abs(t - step) < dt * 0.5f || Mathf.Abs(t - 1.0f) < dt * 0.5f)
                {
                    Assert.AreEqual(summed, SwordStrikes.SteppedInSecondsWorth(step, t), 0.002f, $"at {t:0.00} s");
                }
                summed += SwordStrikes.SteppedInShare(step, t + dt * 0.5f) * dt;
            }
            // The pace its clip is made for at the start, braked all the way: at a stand as the step is over, and never faster than it began.
            Assert.AreEqual(1.0f, SwordStrikes.SteppedInShare(step, 0.0f), 1e-4f);
            Assert.AreEqual(0.0f, SwordStrikes.SteppedInShare(step, step), 1e-4f);
            Assert.AreEqual(0.0f, SwordStrikes.SteppedInShare(step, 1.0f), 1e-4f);
            for (float t = 0.0f; t < step; t += 0.02f)
            {
                Assert.LessOrEqual(SwordStrikes.SteppedInShare(step, t + 0.02f), SwordStrikes.SteppedInShare(step, t), "the step-in sped up");
            }
            // About a metre out of a walk and two out of a sprint, whatever pace the body came in at, nearly all of it by the blow.
            Assert.That(SwordStrikes.Stepped(SwordStrikeKind.BatSwingWalk, 5.0f), Is.InRange(1.0f, 1.25f));
            Assert.That(SwordStrikes.Stepped(SwordStrikeKind.BatBackswingWalk, 5.0f), Is.InRange(1.0f, 1.25f));
            Assert.That(SwordStrikes.Stepped(SwordStrikeKind.BatSwingRun, 5.0f), Is.InRange(1.9f, 2.3f));
            float byTheBlow = SwordStrikes.Stepped(SwordStrikeKind.BatSwingRun, SwordStrikes.TimingOf(SwordStrikeKind.BatSwingRun).Contact);
            Assert.Greater(byTheBlow, 0.9f * SwordStrikes.Stepped(SwordStrikeKind.BatSwingRun, 5.0f), "the body is still running on as the blow lands");
        }

        [Test]
        public void OnTheMoveEachFootComesDownAheadAndStandsOnItsSpotWhileTheBodyIsTakenOverIt()
        {
            BakedMotion motion = SwordStrikes.BatMotion;
            Assert.IsNotNull(motion, "no BatMotion: run SourceArt/Bat/bat_build.py");
            foreach (SwordStrikeKind kind in OnTheMove)
            {
                string name = SwordStrikes.NameOf(kind);
                Assert.IsTrue(motion.HasSegment(name), "no clip for " + kind);
                ClipFootfalls falls = ClipFootfalls.Of(motion, name);
                Assert.IsNotNull(falls, kind + "'s clip does not say when its feet are down");
                int start = motion.SegmentStart(name);
                float keysBack = SwordStrikes.KeysBackAt(kind);
                int stances = 0;
                foreach ((string foot, bool left) in new[] { ("foot_l", true), ("foot_r", false) })
                {
                    bool was = false, said = false;
                    float spot = 0.0f, cameDownAt = 0.0f, liftedAt = 0.0f;
                    int began = 0;
                    for (int f = 0; f / (float)motion.FramesPerSecond < keysBack; f++)
                    {
                        float seconds = f / (float)motion.FramesPerSecond;
                        // (A frame's grace at each end: the foot is still rolling onto the ground, or off it.)
                        bool down = falls.IsDown(left, seconds - 1.0f / 60.0f) && falls.IsDown(left, seconds) && falls.IsDown(left, seconds + 1.0f / 60.0f);
                        Dictionary<string, Vector3> joints = BakedMotionPoses.Joints(motion, start + f, BakedMotionPoses.WorldTurns(motion, start + f));
                        float fromTheBody = joints[foot].z;
                        float onTheGround = fromTheBody + SwordStrikes.Stepped(kind, seconds);
                        if (falls.IsDown(left, seconds) && !said)
                        {
                            cameDownAt = fromTheBody;
                        }
                        said = falls.IsDown(left, seconds);
                        if (said)
                        {
                            liftedAt = fromTheBody;
                        }
                        if (down && !was)
                        {
                            spot = onTheGround;
                            began = f;
                            if (f > 0)
                            {
                                stances++;   // (a long stride's foot can still be down as the keys come back)
                            }
                        }
                        if (down)
                        {
                            Assert.AreEqual(spot, onTheGround, 0.08f, $"{kind}: {foot} is dragged over the ground at {seconds:0.00} s, down since frame {began}");
                            Assert.Less(joints[foot].y, BodyRig.FootY + 0.2f, $"{kind}: {foot} is said to be down at {seconds:0.00} s and is in the air");
                        }
                        else if (was && began > 0)
                        {
                            Assert.Greater(cameDownAt, 0.1f, $"{kind}: {foot} did not come down ahead of the body (frame {began})");
                            Assert.Less(liftedAt, -0.2f, $"{kind}: the body was not carried over {foot} before it lifted");
                        }
                        was = down;
                    }
                }
                Assert.GreaterOrEqual(stances, 2, kind + ": the legs do not stride through the swing");
            }
        }

        [Test]
        public void AFootSaidToBeDownIsDownFromTheClipsStartUntilItsFirstLift()
        {
            var falls = new ClipFootfalls(new[]
            {
                new KeyValuePair<string, float>("lift_l", 0.1f), new KeyValuePair<string, float>("plant_l", 0.3f),
                new KeyValuePair<string, float>("lift_r", 0.0f), new KeyValuePair<string, float>("plant_r", 0.2f), new KeyValuePair<string, float>("shell", 0.25f),
            });
            Assert.IsTrue(falls.Any);
            Assert.IsTrue(falls.IsDown(true, 0.05f));
            Assert.IsFalse(falls.IsDown(true, 0.2f));
            Assert.IsTrue(falls.IsDown(true, 0.3f));
            Assert.IsFalse(falls.IsDown(false, 0.0f), "a foot that starts in the air");
            Assert.IsTrue(falls.IsDown(false, 0.25f));
            Assert.IsFalse(new ClipFootfalls(new[] { new KeyValuePair<string, float>("shell", 0.25f) }).Any);
            // The standing swings name theirs too: the striding foot lifts and comes down.
            ClipFootfalls swing = ClipFootfalls.Of(SwordStrikes.BatMotion, SwordStrikes.BatSwingName);
            Assert.IsNotNull(swing);
            Assert.IsTrue(swing.IsDown(true, 0.0f) && !swing.IsDown(true, 0.12f) && swing.IsDown(true, 0.3f), "the swing's left foot does not stride");
        }

        [Test]
        public void AFootThatIsDownStaysOnItsSpotAndEasesBackToTheClipWhenLifted()
        {
            var foot = new PlantedFoot();
            Vector3 cameDown = new Vector3(0.2f, 0.135f, 0.4f);
            Assert.AreEqual(cameDown, foot.Place(true, cameDown, 0.016f));
            // The body goes on and the clip's place for the foot with it: the foot stays, its height the clip's.
            Vector3 clip = cameDown + new Vector3(0.0f, 0.05f, 0.25f);
            Vector3 kept = foot.Place(true, clip, 0.016f);
            Assert.AreEqual(cameDown.x, kept.x, 1e-5f);
            Assert.AreEqual(cameDown.z, kept.z, 1e-5f);
            Assert.AreEqual(clip.y, kept.y, 1e-5f);
            Assert.IsTrue(foot.Down);
            // Too far for a leg: drawn along, no further off than it may be.
            Vector3 far = cameDown + new Vector3(0.0f, 0.0f, 1.0f);
            Assert.AreEqual(PlantedFoot.FurthestOff, Vector3.Distance(foot.Place(true, far, 0.016f), far), 1e-4f);
            // Lifted: back onto the clip's own path, with no jump.
            Vector3 lifted = foot.Place(false, far, 0.016f);
            Assert.AreEqual(PlantedFoot.FurthestOff, Vector3.Distance(lifted, far), 1e-4f, "the foot jumped as it lifted");
            for (float t = 0.0f; t < PlantedFoot.LetGoSeconds + 0.02f; t += 0.016f)
            {
                lifted = foot.Place(false, far, 0.016f);
            }
            Assert.AreEqual(far, lifted);
            Assert.IsTrue(foot.Free);
        }
    }
}
