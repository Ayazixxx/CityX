using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The clip of the body looking at both sides of its hands (LookAtHands, docs/LOOK_AT_HANDS.md), as it is read from Resources: a whole
    /// body's move that ends standing as it began, as long as the owner's recording.
    /// </summary>
    public sealed class LookAtHandsTests
    {
        [Test]
        public void TheClipIsThereAndAsLongAsTheRecordingLessItsStandingStill()
        {
            BakedMotion motion = LookAtHands.Motion;
            Assert.IsNotNull(motion, "no clip in Resources");
            Assert.IsTrue(motion.HasSegment(LookAtHands.Segment));
            // The recording runs 5.37 s; half a second of standing still is cut from its start and a settle into the idle put on its end.
            Assert.AreEqual(5.3f, LookAtHands.Seconds, 0.2f);
        }

        [Test]
        public void ItPosesTheWholeBody()
        {
            BakedMotion motion = LookAtHands.Motion;
            foreach (string bone in new[] { "hips", "spine", "neck", "head", "arm_l", "forearm_l", "hand_l", "arm_r", "forearm_r", "hand_r", "thigh_l", "shin_r" })
            {
                CollectionAssert.Contains(motion.Bones, bone);
            }
        }

        [Test]
        public void ItEndsStandingAsItBegan()
        {
            BakedMotion motion = LookAtHands.Motion;
            BakedPose first = motion.NewPose(), last = motion.NewPose();
            motion.Sample(LookAtHands.Segment, 0.0f, false, first);
            motion.Sample(LookAtHands.Segment, LookAtHands.Seconds, false, last);
            Assert.Less(Vector3.Distance(first.Hips, last.Hips), 0.002f, "the hips end somewhere else");
            for (int i = 0; i < first.Rotations.Length; i++)
            {
                Assert.Less(Quaternion.Angle(first.Rotations[i], last.Rotations[i]), 0.5f, $"{motion.Bones[i]} ends turned otherwise than it began");
            }
        }

        [Test]
        public void TheIdleHasTheBodyAtBothEndsAndTheClipHasItBetween()
        {
            Assert.AreEqual(0.0f, LookAtHands.Weight(0.0f), 1e-5f);
            Assert.AreEqual(0.0f, LookAtHands.Weight(LookAtHands.Seconds), 1e-5f);
            Assert.AreEqual(1.0f, LookAtHands.Weight(LookAtHands.EaseSeconds), 1e-5f);
            Assert.AreEqual(1.0f, LookAtHands.Weight(LookAtHands.Seconds * 0.5f), 1e-5f);
            Assert.AreEqual(1.0f, LookAtHands.Weight(LookAtHands.Seconds - LookAtHands.EaseSeconds), 1e-5f);
        }

        /// <summary>Nothing in it moves in a jump: between two frames no bone turns further than a quick hand does.</summary>
        [Test]
        public void NoBoneJumpsBetweenTwoFrames()
        {
            BakedMotion motion = LookAtHands.Motion;
            int first = motion.SegmentStart(LookAtHands.Segment), frames = motion.SegmentFrames(LookAtHands.Segment);
            float fastest = 0.0f;
            string which = "";
            for (int f = first; f < first + frames; f++)
            {
                for (int b = 0; b < motion.Bones.Count; b++)
                {
                    float turned = Quaternion.Angle(motion.RotationAt(f, b), motion.RotationAt(f + 1, b)) * motion.FramesPerSecond;
                    if (turned > fastest)
                    {
                        fastest = turned;
                        which = $"{motion.Bones[b]} at frame {f}";
                    }
                }
            }
            Assert.Less(fastest, 700.0f, $"degrees a second: {which}");
        }
    }
}
