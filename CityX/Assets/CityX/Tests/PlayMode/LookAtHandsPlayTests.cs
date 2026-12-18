using System.Collections;
using CityX.Character;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The creator's body looks at both sides of its hands when the HAIR tab is pressed (LookAtHands, CreatorLife.LookAtItsHands,
    /// docs/LOOK_AT_HANDS.md; owner, 2026-11-27: "this is meant to play after you finish drawing your character so lets just have it play
    /// when you select hair for now", then "when you press the hair tab not the hairstyles"): the backs first with the head bowed, then the palms, the head turning from one hand to the other, and back to standing as it stood. In the real
    /// title scene, the tab pressed by its own button.
    /// </summary>
    public sealed class LookAtHandsPlayTests
    {
        private CharacterCreator _creator;
        private CreatorLife _life;
        private Animator _animator;
        private Scene _title;

        [UnitySetUp]
        public IEnumerator OpenTheCreator()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            _creator = Object.FindFirstObjectByType<CharacterCreator>();
            _life = _creator.GetComponent<CreatorLife>();
            Assert.IsNotNull(_life, "the creator's body has no life of its own");
            _animator = _life.Animator;
        }

        [UnityTearDown]
        public IEnumerator CloseTheCreator()
        {
            if (_title.IsValid() && _title.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_title);
            }
        }

        /// <summary>Presses the creator's HAIR tab by its own button.</summary>
        private void PressTheHairTab()
        {
            foreach (ButtonAction action in Object.FindObjectsByType<ButtonAction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (action.Action == ButtonAction.Kind.CreatorTab && action.Value == CreatorTabs.Hair && action.Tabs != null && action.Tabs.Creator == _creator)
                {
                    action.Invoke();
                    return;
                }
            }
            Assert.Fail("no HAIR tab to press");
        }

        /// <summary>Picks a hairstyle the head does not wear by its own tile on the HAIR tab.</summary>
        private void PickAHairstyle()
        {
            foreach (ButtonAction action in Object.FindObjectsByType<ButtonAction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (action.Action == ButtonAction.Kind.CreatorHair && action.Creator == _creator && CharacterHair.ValidStyles[action.Value] != _creator.HairStyle)
                {
                    action.Invoke();
                    return;
                }
            }
            Assert.Fail("no hairstyle tile to pick");
        }

        private Transform Bone(HumanBodyBones bone) => _animator.GetBoneTransform(bone);

        /// <summary>A place in the body's own frame.</summary>
        private Vector3 InTheBody(Vector3 world) => _animator.transform.InverseTransformPoint(world);

        /// <summary>Which way a hand's palm faces, in the body's own frame (BodyRig: a hand bone's own down, on either hand).</summary>
        private Vector3 Palm(HumanBodyBones hand) => _animator.transform.InverseTransformDirection(Bone(hand).rotation * Vector3.down);

        /// <summary>How far the face is bowed below level, degrees.</summary>
        private float Bowed() => -Mathf.Asin(_animator.transform.InverseTransformDirection(Bone(HumanBodyBones.Head).forward).y) * Mathf.Rad2Deg;

        /// <summary>How far the face is turned to the body's right, degrees (to its left, below 0).</summary>
        private float TurnedRight() => Mathf.Asin(_animator.transform.InverseTransformDirection(Bone(HumanBodyBones.Head).forward).x) * Mathf.Rad2Deg;

        private IEnumerator Until(float lookSeconds)
        {
            for (float waited = 0.0f; _life.LookingAtItsHands && _life.LookSeconds < lookSeconds && waited < 20.0f; waited += Time.deltaTime)
            {
                yield return null;
            }
            Assert.IsTrue(_life.LookingAtItsHands, $"the look ended before {lookSeconds} s");
        }

        [UnityTest]
        public IEnumerator TheHairTabPressedItLooksAtTheBacksOfItsHandsThenThePalmsAndStandsAsItStood()
        {
            _life.ComeAlive(atOnce: true);
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            Vector3 leftStood = InTheBody(Bone(HumanBodyBones.LeftHand).position), rightStood = InTheBody(Bone(HumanBodyBones.RightHand).position);
            Vector3 leftFoot = InTheBody(Bone(HumanBodyBones.LeftFoot).position), rightFoot = InTheBody(Bone(HumanBodyBones.RightFoot).position);
            float bowedStanding = Bowed();
            Assert.Less(leftStood.y, 1.2f, "the idle does not stand with its arms down");

            PickAHairstyle();
            yield return null;
            Assert.IsFalse(_life.LookingAtItsHands, "picking a hairstyle started the look (owner: \"when you press the hair tab not the hairstyles\")");
            PressTheHairTab();
            Assert.IsTrue(_life.LookingAtItsHands, "pressing the HAIR tab did not start the look");
            float began = Time.time;

            // Frames 41 to 45: as the hands come up it looks to its right hand first (the owner: "follow his nose ... when he looks down he turns his head and looks at
            // each hand and i want that to be visible").
            float turnedStanding = TurnedRight();
            yield return Until(0.9f);
            Assert.Greater(TurnedRight(), 6.0f, "it does not look to its right hand as the hands come up");

            // The recording's frames 53 to 61: the forearms level in front of the belly, the backs of the hands up, the head bowed over them.
            yield return Until(1.4f);
            foreach (HumanBodyBones hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            {
                Vector3 at = InTheBody(Bone(hand).position);
                Assert.Greater(Vector3.Dot(Palm(hand), Vector3.down), 0.85f, $"{hand}: its back is not up as it is looked at");
                Assert.That(at.y, Is.InRange(1.25f, 1.5f), $"{hand} is not at the belly's height");
                Assert.Greater(at.z, 0.28f, $"{hand} is not out in front of the body");
                Assert.Less(Mathf.Abs(at.x), 0.35f, $"{hand} is not inside the shoulders");
            }
            Assert.Greater(Bowed(), bowedStanding + 12.0f, "the head is not bowed over the hands");
            Assert.Less(TurnedRight(), -3.0f, "over the backs it does not look across to its left hand");

            // Frames 81 to 101: turned over, the palms up and tipped toward the face.
            yield return Until(2.6f);
            foreach (HumanBodyBones hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            {
                Assert.Greater(Vector3.Dot(Palm(hand), Vector3.up), 0.8f, $"{hand}: its palm is not up as it is looked at");
                Assert.Less(Vector3.Dot(Palm(hand), Vector3.forward), 0.0f, $"{hand}: its palm is tipped away from the face");
            }
            Assert.Greater(Bowed(), bowedStanding + 14.0f, "the head is not bowed over the palms");
            Assert.Less(Bowed(), 30.0f, "the head is bowed so far it looks to come off the body (owner: \"make it a more casual looking down position\")");
            Assert.Greater(TurnedRight(), 9.0f, "over the palms it does not look to its right hand, further than before");

            // The feet never leave their spots under it.
            while (_life.LookingAtItsHands && Time.time - began < 20.0f)
            {
                Assert.Less(Vector3.Distance(leftFoot, InTheBody(Bone(HumanBodyBones.LeftFoot).position)), 0.02f, $"the left foot moved, {_life.LookSeconds:0.00} s in");
                Assert.Less(Vector3.Distance(rightFoot, InTheBody(Bone(HumanBodyBones.RightFoot).position)), 0.02f, $"the right foot moved, {_life.LookSeconds:0.00} s in");
                if (_life.LookSeconds > 4.2f && _life.LookSeconds < 4.7f)
                {
                    Assert.Less(Bowed(), bowedStanding - 4.0f, "the chin does not lift at the end");
                }
                yield return null;
            }
            Assert.AreEqual(LookAtHands.Seconds, Time.time - began, 0.25f, "the look did not take as long as its clip");
            yield return null;
            Assert.IsTrue(_life.Alive, "it does not stand and idle after the look");
            // (The idle has swayed on meanwhile: its hands wander a few centimetres.)
            Assert.Less(Vector3.Distance(leftStood, InTheBody(Bone(HumanBodyBones.LeftHand).position)), 0.09f, "the left hand does not hang where it hung");
            Assert.Less(Vector3.Distance(rightStood, InTheBody(Bone(HumanBodyBones.RightHand).position)), 0.09f, "the right hand does not hang where it hung");
            // (The idle's own head goes on nodding a few degrees.)
            Assert.AreEqual(bowedStanding, Bowed(), 6.0f, "the head is not level again");
            Assert.AreEqual(turnedStanding, TurnedRight(), 3.0f, "the head does not face front again");
        }

        /// <summary>The clip's two ends are the idle: its first and last poses are close enough to it that easing between the two moves nothing far.</summary>
        [UnityTest]
        public IEnumerator TheClipBeginsAndEndsCloseToTheIdle()
        {
            _life.ComeAlive(atOnce: true);
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            BakedMotion motion = LookAtHands.Motion;
            BakedPose pose = motion.NewPose();
            motion.Sample(LookAtHands.Segment, 0.0f, false, pose);
            var report = new System.Text.StringBuilder();
            float furthest = 0.0f;
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm })
            {
                Vector3 idle = InTheBody(Bone(bone).position);
                new BakedBones(_animator.transform, pose).Put(pose);
                Vector3 clip = InTheBody(Bone(bone).position);
                report.Append($"{bone}: idle {idle:0.000}, clip {clip:0.000}; ");
                furthest = Mathf.Max(furthest, Vector3.Distance(idle, clip));
                yield return null;   // the Animator puts the idle back
            }
            Debug.Log("LookAtHands against the idle: " + report);
            Assert.Less(furthest, 0.08f, report.ToString());
        }

        [UnityTest]
        public IEnumerator HoldingStillItLetsItsArmsDownForTheLookAndLiftsThemAgainAfterIt()
        {
            yield return null;
            Assert.IsTrue(_life.Still, "the creator does not open holding still");
            float armsOut = InTheBody(Bone(HumanBodyBones.LeftHand).position).y;
            _life.LookAtItsHands();
            Assert.IsTrue(_life.Alive, "it did not let its arms down for the look");
            yield return Until(1.4f);
            Assert.Less(InTheBody(Bone(HumanBodyBones.LeftHand).position).y, armsOut - 0.3f, "its arms are still out");
            for (float waited = 0.0f; (_life.LookingAtItsHands || !_life.Still) && waited < 20.0f; waited += Time.deltaTime)
            {
                yield return null;
            }
            Assert.IsTrue(_life.Still, "after the look it did not hold still again");
            Assert.IsTrue(_creator.HoldingStill);
            Assert.AreEqual(armsOut, InTheBody(Bone(HumanBodyBones.LeftHand).position).y, 0.01f, "its arms are not back out");
        }

        [UnityTest]
        public IEnumerator HeldStillInTheTPosePressingTheHairTabLeavesItSo()
        {
            yield return null;
            Assert.IsTrue(_life.Still, "the creator does not open holding still");
            PressTheHairTab();
            yield return null;
            Assert.IsFalse(_life.LookingAtItsHands, "pressed in the T-pose, the HAIR tab started the look (owner: \"if you press hair when in t pose then it doesnt do the looking at hands animation\")");
            Assert.IsTrue(_life.Still, "pressing the HAIR tab let its arms down");
        }

        [UnityTest]
        public IEnumerator AskedAgainWhileItLooksItGoesOnWithTheLookItHasBegunAndLiftingTheArmsEndsIt()
        {
            _life.ComeAlive(atOnce: true);
            yield return null;
            _life.LookAtItsHands();
            yield return Until(1.0f);
            float into = _life.LookSeconds;
            PressTheHairTab();
            yield return null;
            Assert.GreaterOrEqual(_life.LookSeconds, into, "pressing the HAIR tab again began the look again");
            _life.HoldStill();
            Assert.IsFalse(_life.LookingAtItsHands, "told to hold still, it went on looking at its hands");
            for (float waited = 0.0f; !_life.Still && waited < 5.0f; waited += Time.deltaTime)
            {
                yield return null;
            }
            Assert.IsTrue(_life.Still);
        }
    }
}
