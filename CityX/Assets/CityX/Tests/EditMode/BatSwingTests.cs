using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE BASEBALL BAT'S SWINGS (owner, 2026-11-27, with a recording of Saints Row The Third's bat; docs/BAT_SWINGS.md): two swings back and forth,
    /// each a clip of the whole body with both arms; the batter's coil, deep in the knees, and the rise through the blow; the barrel right round the
    /// body and through the front; both hands on the handle through every blow and the left one off it after the swing, the right hand letting the bat
    /// hang low on the right; the bat out of the head, the body and the ground on every frame.
    /// </summary>
    public sealed class BatSwingTests
    {
        private sealed class Bat : ISwordBlade
        {
            public Vector3 BladeBaseWorld => Vector3.zero;

            public Vector3 BladeTipWorld => Vector3.forward;

            public bool IsBat => true;

            public float GetMeleeDamage() => SwordWeapon.BaseMeleeDamage;
        }

        private static readonly SwordStrikeKind[] Swings = { SwordStrikeKind.BatSwing, SwordStrikeKind.BatBackswing };

        /// <summary>The left fist is on the handle when its middle is this near its place on the bat's line, metres.</summary>
        private const float OnTheHandle = 0.02f;

        /// <summary>The bat on a frame of its clip: its root and its line in the body's frame, and the left fist's middle.</summary>
        private static void BatAt(BakedMotion motion, int frame, out Vector3 root, out Vector3 line, out Vector3 leftFist, out Dictionary<string, Vector3> joints)
        {
            Dictionary<string, Quaternion> world = BakedMotionPoses.WorldTurns(motion, frame);
            joints = BakedMotionPoses.Joints(motion, frame, world);
            root = joints["hand_r"] + world["hand_r"] * SwordWeapon.DefaultGripPosition;
            line = world["hand_r"] * SwordWeapon.DefaultBladeAxisInHand;
            // The left hand is the right one mirrored: the fist's middle the same way off its wrist, the other way along the hand.
            Vector3 fist = SwordWeapon.FistPoint;
            leftFist = joints["hand_l"] + world["hand_l"] * new Vector3(-fist.x, fist.y, fist.z);
        }

        private static float BatReach => BatSize.ReachAt(1.19f, WeaponGripSettings.Current.BaseballBatSize);

        [Test]
        public void TwoSwingsEachAClipOfTheWholeBodyWithBothArms()
        {
            BakedMotion motion = SwordStrikes.BatMotion;
            Assert.IsNotNull(motion, "no BatMotion: run SourceArt/Bat/bat_build.py");
            CollectionAssert.AreEquivalent(BakedMotionPoses.BodyBonesWithoutFingers(), motion.Bones, "the bat's clips are not the whole body, arms and all");
            foreach (SwordStrikeKind kind in Swings)
            {
                Assert.IsTrue(SwordStrikes.IsBat(kind) && !SwordStrikes.IsOneHanded(kind) && !SwordStrikes.IsHeavy(kind), kind + " is not a bat's light, in both hands");
                Assert.IsTrue(SwordStrikes.TryGet(SwordStrikes.NameOf(kind), out SwordStrikeKind back) && back == kind, kind + "'s name does not travel");
                Assert.Contains(kind, SwordStrikes.All);
                Assert.AreSame(motion, SwordStrikes.MotionFor(kind));
                Assert.IsTrue(SwordStrikes.HasClip(kind), kind + " has no clip");
                Assert.AreEqual(SwordStrikes.Seconds(kind), motion.SegmentSeconds(SwordStrikes.NameOf(kind)), 1.0f / 60.0f + 1e-3f, kind + "'s clip is not as long as the swing");
                // The swing has the whole body, legs and all, however fast it came in (swing mode).
                Assert.AreEqual(1.0f, SwordStrikes.ClipLegs(kind, 0.0f));
                Assert.AreEqual(1.0f, SwordStrikes.ClipLegs(kind, 7.5f));
                string where;
                int start = motion.SegmentStart(SwordStrikes.NameOf(kind));
                float worst = BakedMotionPoses.WorstStep(motion, start, start + motion.SegmentFrames(SwordStrikes.NameOf(kind)) - 1, false, out where);
                Assert.Less(worst, 100.0f, $"{kind}: a bone flips between two frames ({where})");
            }
        }

        [Test]
        public void TheyGoBackAndForthForAsLongAsTheClicksComeAndTheHeavyAndTheGuardAreTheTwoHandedOnes()
        {
            var go = new GameObject("Bat");
            try
            {
                var combat = go.AddComponent<SoulsSwordCombat>();
                combat.Equip(new Bat());
                Assert.AreEqual(2, combat.LightChainLength, "the recording's swings alternate, two of them");
                Assert.AreEqual(SwordStrikes.BatSwingName, combat.LightAttack(0).Animation, "the chain does not start right to left");
                Assert.AreEqual(SwordStrikes.BatBackswingName, combat.LightAttack(1).Animation);
                Assert.AreEqual(SwordStrikes.BatSwingName, combat.OpenerAt(7.5f).Animation, "the recording's swing on the run is the standing one");
                Assert.AreEqual(SwordStrikes.BatHeavyName, combat.HeavyAttack.Animation, "the bat's heavy is not the owner's recorded baseball strike");
                Assert.IsTrue(combat.KeysAimSwings, "the movement keys do not aim the bat's swings (owner, 2026-11-28: like Saints Row)");
                // A landed swing stuns for as long as the next takes to arrive, as the swords' lights do.
                Assert.Greater(combat.BatLight1.HitstunSeconds, combat.BatLight1.Recovery * combat.BatLight1.ChainAt + combat.BatLight2.Startup);
                Assert.Greater(combat.BatLight2.HitstunSeconds, combat.BatLight2.Recovery * combat.BatLight2.ChainAt + combat.BatLight1.Startup);
                // A blow about every 0.6 s when the clicks keep coming, as the recording's.
                float swingToBack = combat.BatLight1.Active + combat.BatLight1.Recovery * combat.BatLight1.ChainAt + combat.BatLight2.Startup;
                float backToSwing = combat.BatLight2.Active + combat.BatLight2.Recovery * combat.BatLight2.ChainAt + combat.BatLight1.Startup;
                Assert.AreEqual(0.6f, swingToBack, 0.08f);
                Assert.AreEqual(0.6f, backToSwing, 0.08f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TheBodyCoilsDeepTurnedAwayAndRisesThroughTheBlow()
        {
            foreach (SwordStrikeKind kind in Swings)
            {
                SwordStrikes.StrikeTiming timing = SwordStrikes.TimingOf(kind);
                float side = kind == SwordStrikeKind.BatSwing ? 1.0f : -1.0f;
                SwordFrame coiled = SwordStrikes.Evaluate(kind, (timing.WindUp + timing.Hold) / timing.Total);
                SwordFrame landed = SwordStrikes.Evaluate(kind, timing.Contact / timing.Total);
                SwordFrame through = SwordStrikes.Evaluate(kind, (timing.Contact + timing.Follow) / timing.Total);
                Assert.Greater(coiled.TwistDegrees * side, 70.0f, $"{kind}: the chest is not turned right away in the coil");
                Assert.Greater(coiled.HipDrop, 0.2f, $"{kind}: the knees are not bent deep in the coil");
                Assert.Less(landed.HipDrop, 0.1f, $"{kind}: the body does not rise through the blow");
                Assert.Less(through.TwistDegrees * side, -60.0f, $"{kind}: the body does not turn on through after the blow");
                Assert.Less(timing.Contact, 0.4f, $"{kind}: the blow lands late (the recording's lands a quarter of a second after it starts)");
            }
        }

        [Test]
        public void InTheClipsTheBarrelGoesRightRoundTheBodyAndThroughTheFront()
        {
            BakedMotion motion = SwordStrikes.BatMotion;
            foreach (SwordStrikeKind kind in Swings)
            {
                string name = SwordStrikes.NameOf(kind);
                SwordStrikes.StrikeTiming timing = SwordStrikes.TimingOf(kind);
                int start = motion.SegmentStart(name);
                float side = kind == SwordStrikeKind.BatSwing ? 1.0f : -1.0f;
                BatAt(motion, start + Mathf.RoundToInt((timing.WindUp + timing.Hold) * motion.FramesPerSecond), out _, out Vector3 coiled, out _, out _);
                BatAt(motion, start + Mathf.RoundToInt(timing.Contact * motion.FramesPerSecond), out Vector3 root, out Vector3 landed, out _, out _);
                Assert.Less(coiled.z, -0.3f, $"{kind}: the bat is not laid back behind the body in the coil");
                Assert.Less(coiled.x * side, 0.0f, $"{kind}: in the coil the barrel is not across behind the body");
                Assert.Greater(landed.z, 0.85f, $"{kind}: the barrel is not pointing at whoever is ahead as the blow lands");
                Assert.Greater(root.z, 0.6f, $"{kind}: the hands are not out in front as the blow lands");
                // The barrel turns right round: summed frame by frame through the strike, more than half a turn.
                float swept = 0.0f;
                Vector3 last = coiled;
                for (int f = Mathf.RoundToInt((timing.WindUp + timing.Hold) * motion.FramesPerSecond) + 1; f <= Mathf.RoundToInt(timing.Contact * motion.FramesPerSecond); f++)
                {
                    BatAt(motion, start + f, out _, out Vector3 line, out _, out _);
                    swept += Vector3.Angle(last, line);
                    last = line;
                }
                Assert.Greater(swept, 180.0f, $"{kind}: the barrel sweeps only {swept:0} degrees into the blow");
            }
        }

        [Test]
        public void BothHandsAreOnTheHandleThroughEveryBlowAndTheLeftLetsGoAfterTheSwing()
        {
            BakedMotion motion = SwordStrikes.BatMotion;
            foreach (SwordStrikeKind kind in Swings)
            {
                string name = SwordStrikes.NameOf(kind);
                SwordStrikes.StrikeTiming timing = SwordStrikes.TimingOf(kind);
                int start = motion.SegmentStart(name);
                int frames = motion.SegmentFrames(name);
                float furthestOff = 0.0f;
                for (int f = 0; f < frames; f++)
                {
                    BatAt(motion, start + f, out Vector3 root, out Vector3 line, out Vector3 leftFist, out _);
                    float off = Vector3.Distance(leftFist, root - line * SwordWeapon.DefaultSupportGripDown);
                    float seconds = f / (float)motion.FramesPerSecond;
                    bool held = kind == SwordStrikeKind.BatBackswing || seconds <= timing.Contact;
                    if (held)
                    {
                        Assert.Less(off, OnTheHandle, $"{kind} at {seconds:0.00} s: the left fist is {off * 100.0f:0} cm off its place on the handle");
                    }
                    furthestOff = Mathf.Max(furthestOff, off);
                }
                if (kind == SwordStrikeKind.BatSwing)
                {
                    Assert.Greater(furthestOff, 0.4f, "the left hand never lets go after the swing (the recording's holds the bat in one hand for a bit)");
                    // Then the bat hangs low on the right in the right hand alone, and both hands have it again by the end.
                    BatAt(motion, start + Mathf.RoundToInt((timing.Contact + timing.Follow + timing.Settle + 0.2f) * motion.FramesPerSecond), out Vector3 root, out Vector3 line, out _, out _);
                    Assert.Greater(root.x, 0.3f, "the bat is not on the right as it hangs in one hand");
                    Assert.Less(line.y, -0.2f, "the bat does not hang low in one hand");
                    BatAt(motion, start + frames - 1, out root, out line, out Vector3 leftFist, out _);
                    Assert.Less(Vector3.Distance(leftFist, root - line * SwordWeapon.DefaultSupportGripDown), 0.05f, "the left hand has not taken the bat again by the end");
                }
            }
        }

        [Test]
        public void TheBatStaysOutOfTheHeadTheBodyAndTheGround()
        {
            BakedMotion motion = SwordStrikes.BatMotion;
            float reach = BatReach;
            foreach (SwordStrikeKind kind in Swings)
            {
                string name = SwordStrikes.NameOf(kind);
                int start = motion.SegmentStart(name);
                for (int f = 0; f < motion.SegmentFrames(name); f++)
                {
                    BatAt(motion, start + f, out Vector3 root, out Vector3 line, out _, out Dictionary<string, Vector3> joints);
                    float seconds = f / (float)motion.FramesPerSecond;
                    for (float along = 0.3f; along <= reach; along += 0.1f)
                    {
                        Vector3 point = root + line * along;
                        Assert.Greater(Vector3.Distance(point, joints["head"]), FusedBodyShape.HeadRadius, $"{kind} at {seconds:0.00} s: the bat is in the head");
                        Vector3 spine = joints["neck"] - joints["hips"];
                        float t = Mathf.Clamp01(Vector3.Dot(point - joints["hips"], spine) / spine.sqrMagnitude);
                        Assert.Greater(Vector3.Distance(point, joints["hips"] + spine * t), FusedBodyShape.TorsoRadius, $"{kind} at {seconds:0.00} s: the bat is in the body");
                        Assert.Greater(point.y, 0.15f, $"{kind} at {seconds:0.00} s: the bat is in the ground");
                    }
                }
            }
        }

        [Test]
        public void EachSwingStepsAFootForwardAndEndsStandingWhereItIsCarried()
        {
            BakedMotion motion = SwordStrikes.BatMotion;
            foreach (SwordStrikeKind kind in Swings)
            {
                string name = SwordStrikes.NameOf(kind);
                int start = motion.SegmentStart(name);
                int last = start + motion.SegmentFrames(name) - 1;
                Assert.Greater(SwordStrikes.StepMetres(kind), 0.4f, $"{kind} does not step the body forward");
                // The striding foot is ahead of the other at the contact (the body is carried over it): the left for the swing, the right for the backswing.
                int contact = start + Mathf.RoundToInt(SwordStrikes.TimingOf(kind).Contact * motion.FramesPerSecond);
                Dictionary<string, Vector3> joints = BakedMotionPoses.Joints(motion, contact, BakedMotionPoses.WorldTurns(motion, contact));
                string stride = kind == SwordStrikeKind.BatSwing ? "foot_l" : "foot_r", other = kind == SwordStrikeKind.BatSwing ? "foot_r" : "foot_l";
                Assert.Greater(joints[stride].z - joints[other].z, 0.3f, $"{kind}: no foot has stridden ahead as the blow lands");
                // Both ends as the bat is carried: the same body, upright, the hands in the same places (an arm may reach its place a little differently).
                for (int b = 0; b < motion.Bones.Count; b++)
                {
                    if (!BakedMotion.IsArmBone(motion.Bones[b]))
                    {
                        Assert.Less(Quaternion.Angle(motion.RotationAt(start, b), motion.RotationAt(last, b)), 12.0f, $"{kind}: {motion.Bones[b]} does not end as it began");
                    }
                }
                Dictionary<string, Vector3> began = BakedMotionPoses.Joints(motion, start, BakedMotionPoses.WorldTurns(motion, start));
                Dictionary<string, Vector3> ended = BakedMotionPoses.Joints(motion, last, BakedMotionPoses.WorldTurns(motion, last));
                foreach (string hand in new[] { "hand_l", "hand_r" })
                {
                    Assert.Less(Vector3.Distance(began[hand], ended[hand]), 0.08f, $"{kind}: {hand} does not end where it began");
                }
            }
        }
        [Test]
        public void EveryFingerClosesUntilItMeetsTheHandleAndTheThumbGoesRoundItsNearSide()
        {
            // The bat's handle in the right hand's frame, as thick as it is under the fist (BatGrip measures the real one off the model).
            Vector3 onHandle = SwordWeapon.FistPoint, line = SwordWeapon.DefaultBladeAxisInHand;
            Vector3 OffTheHandle(Vector3 point)
            {
                Vector3 from = point - onHandle;
                return from - line * Vector3.Dot(from, line);
            }
            foreach (float handle in new[] { 0.024f, 0.033f, 0.040f })
            {
                FingerAmounts grip = HandleGrip.Around(onHandle, line, handle);
                for (int digit = 0; digit < 5; digit++)
                {
                    FusedBodyShape.Digit d = FusedBodyShape.Digits[digit];
                    Vector3 knuckle = d.Root + HandGrip.CurlFor(digit * 2, true, grip) * (d.Knuckle - d.Root);
                    Vector3 tip = HandGrip.TipInHand(digit, grip);
                    float touching = handle + d.Radius - HandleGrip.PressMetres;
                    float nearest = Mathf.Min(HandleGrip.FromTheAxis(d.Root, knuckle, onHandle, line), HandleGrip.FromTheAxis(knuckle, tip, onHandle, line));
                    Assert.Greater(nearest, touching - 0.004f, $"a {handle * 100.0f:0.0} cm handle: the {d.Name} goes into it");
                    // Its end bone lies on the handle: not standing off it, not sticking up past it.
                    Assert.Less(HandleGrip.FromTheAxis(knuckle, tip, onHandle, line), touching + 0.006f, $"a {handle * 100.0f:0.0} cm handle: the {d.Name}'s end stands off it");
                    if (digit < 4)
                    {
                        // (The little finger is short: it comes over the far side and stops level with the handle's middle.)
                        Assert.Less(OffTheHandle(tip).y, handle * 0.5f, $"a {handle * 100.0f:0.0} cm handle: the {d.Name} has not come over the handle's far side and round it");
                    }
                    else
                    {
                        Assert.Less(OffTheHandle(knuckle).x, 0.0f, "the thumb is not on the handle's near side, opposite the fingers");
                        Assert.Less(OffTheHandle(tip).y, OffTheHandle(knuckle).y, "the thumb does not bend on round under the handle");
                    }
                }
            }
            // A plain wrap's thumb is the one the owner saw: through the wood.
            FusedBodyShape.Digit thumb = FusedBodyShape.Digits[4];
            Assert.Less(OffTheHandle(HandGrip.TipInHand(4, FingerAmounts.Wrap(1.0f))).magnitude, 0.033f + thumb.Radius - 0.01f, "a plain wrap's thumb clears the handle now: is this grip still needed?");
            // A thicker handle is closed on less.
            Assert.Less(HandleGrip.Around(onHandle, line, 0.040f).IndexTipDegrees, HandleGrip.Around(onHandle, line, 0.024f).IndexTipDegrees + HandleGrip.Around(onHandle, line, 0.024f).IndexRootDegrees);
        }
    }
}
