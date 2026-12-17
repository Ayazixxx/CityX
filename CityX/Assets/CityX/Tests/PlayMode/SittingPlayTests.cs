using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Sitting down (owner, 2026-12-10: "make it so you can press E to sit on chairs/couches/seats"), with the real body and real keys:
    /// E on a seat looked at sits the body on it, hips on the seat and knees forward; E again or a step stands it up where it stood; a
    /// seat somebody sits on is taken; another player's copy of the body sits on the same seat, by the owner's word; and a sofa seats two.
    /// </summary>
    public sealed class SittingPlayTests : InputTestFixture
    {
        /// <summary>The seat's front edge, and where a body rests on it: the seat faces the player (-z).</summary>
        private static readonly Vector3 Front = new Vector3(0.0f, 0.6f, 1.5f);
        private static readonly Vector3 SeatAt = PlayerSitting.RestOn(Front, Vector3.back);

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private GameObject _player;
        private PlayerSitting _sitting;
        private SeatTarget _seat;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(60.0f, 1.0f, 60.0f);
            _made.Add(ground);
            var seat = new GameObject("Seat");
            seat.transform.SetPositionAndRotation(Front, Quaternion.LookRotation(Vector3.back));
            _seat = seat.AddComponent<SeatTarget>();
            _made.Add(seat);
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.DestroyImmediate(made);
            }
            _made.Clear();
            yield break;
        }

        private GameObject Body(Vector3 at, bool mine)
        {
            GameObject body = null;
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            body = Object.Instantiate(prefab, at, Quaternion.identity);
            if (!mine) body.GetComponent<PlayerInputReader>().enabled = false;   // a copy of another player's body takes no keys
            if (body.GetComponent<PlayerSitting>() == null) body.AddComponent<PlayerSitting>();   // the bare body: PlayerAbilityWiring gives the real ones theirs
            _made.Add(body);
#endif
            return body;
        }

        private IEnumerator LoadPlayer()
        {
            _player = Body(new Vector3(0.0f, 0.05f, 0.0f), true);
            _sitting = _player.GetComponent<PlayerSitting>();
            yield return Frames(30);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return Frames(3);
        }

        private static Transform Bone(GameObject body, HumanBodyBones bone) => body.GetComponentInChildren<Animator>().GetBoneTransform(bone);

        [UnityTest]
        public IEnumerator EOnASeatSitsOnItAndEAgainStandsWhereOneStood()
        {
            yield return LoadPlayer();
            Vector3 stood = _player.transform.position;
            var controller = _player.GetComponent<CharacterController>();

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_sitting.IsSeated, "E on a seat looked at did not sit the body down");
            Assert.IsFalse(controller.enabled, "the seated body still walks");
            Assert.IsTrue(_player.GetComponent<PlayerLocomotion>().IsSitting, "the seated body is not posed");
            Assert.Less(Vector3.Angle(_player.transform.forward, Vector3.back), 1.0f, "the body does not face the way the seat does");
            yield return Frames(3);
            Vector3 hips = Bone(_player, HumanBodyBones.Hips).position;
            Assert.Less(Vector3.Distance(hips, SeatAt + Vector3.up * (BodyRig.LegRadius + 0.01f)), 0.03f, $"the hips are not on the seat: {hips}");
            foreach (HumanBodyBones knee in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
            {
                Vector3 out_ = Bone(_player, knee).position - hips;
                Assert.Greater(Vector3.Dot(out_, Vector3.back), 0.25f, $"{knee}: the knee is not out in front of the hips");
                Assert.Greater(Vector3.Dot(Bone(_player, knee).position - Front, Vector3.back), BodyRig.LegRadius, $"{knee}: the shin hangs in the seat's front");
                Assert.Greater(Bone(_player, knee).position.y, 0.25f, $"{knee}: the knee is at the floor");
            }
            foreach (HumanBodyBones foot in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                Assert.Greater(Bone(_player, foot).position.y, 0.05f, $"{foot}: the foot is in the floor");
                Assert.Less(Bone(_player, foot).position.y, 0.4f, $"{foot}: the foot is nowhere near the floor");
            }
            foreach (HumanBodyBones hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            {
                Assert.Greater(Bone(_player, hand).position.y, SeatAt.y + 0.1f, $"{hand}: the hand hangs through the seat");
            }

            yield return Tap(_keyboard.eKey);
            Assert.IsFalse(_sitting.IsSeated, "E did not stand the body up");
            Assert.IsTrue(controller.enabled, "the body that stood up cannot walk");
            Assert.Less(Vector3.Distance(_player.transform.position, stood), 0.1f, "the body did not stand up where it stood before");
            Assert.IsFalse(_player.GetComponent<PlayerLocomotion>().IsSitting);
        }

        [UnityTest]
        public IEnumerator AStepStandsTheBodyUp()
        {
            yield return LoadPlayer();
            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_sitting.IsSeated);
            Press(_keyboard.sKey);
            yield return Frames(3);
            Release(_keyboard.sKey);
            yield return null;
            Assert.IsFalse(_sitting.IsSeated, "walking off did not stand the body up");
            Assert.IsTrue(_player.GetComponent<CharacterController>().enabled);
        }

        [UnityTest]
        public IEnumerator ASeatSomebodySitsOnIsTaken()
        {
            yield return LoadPlayer();
            GameObject other = Body(new Vector3(0.0f, 0.05f, 1.5f), false);
            yield return Frames(5);
            var theirs = other.GetComponent<PlayerSitting>();
            theirs.PlayRemote(new AbilityEvent(PlayerSitting.Sat, SeatAt, Vector3.back, 0.0f));
            Assert.IsTrue(PlayerSitting.IsTaken(SeatAt));
            Assert.IsFalse(PlayerSitting.IsTaken(SeatAt + Vector3.right), "the place beside a sitter is taken too");

            yield return Tap(_keyboard.eKey);
            Assert.IsFalse(_sitting.IsSeated, "the body sat on somebody's lap");

            theirs.PlayRemote(new AbilityEvent(PlayerSitting.Stood, SeatAt, Vector3.back));
            Assert.IsFalse(PlayerSitting.IsTaken(SeatAt));
            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_sitting.IsSeated, "the seat was free again and E did not sit on it");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopySitsOnTheSameSeatAndGetsUpWithThem()
        {
            yield return LoadPlayer();
            GameObject copy = Body(new Vector3(8.0f, 0.05f, 0.0f), false);
            yield return Frames(5);
            var copySitting = copy.GetComponent<PlayerSitting>();
            var told = new List<AbilityEvent>();
            _sitting.Fired += evt =>
            {
                told.Add(evt);
                // The body's place goes with its motion: here, by hand.
                copy.transform.SetPositionAndRotation(_player.transform.position, _player.transform.rotation);
                copySitting.PlayRemote(evt);
            };

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(1, told.Count, "sitting down was not told to the other players once");
            Assert.AreEqual(PlayerSitting.Sat, told[0].Kind);
            Assert.IsTrue(copySitting.IsSeated, "the copy did not sit");
            yield return Frames(3);
            Vector3 hips = Bone(copy, HumanBodyBones.Hips).position;
            Assert.Less(Vector3.Distance(hips, SeatAt + Vector3.up * (BodyRig.LegRadius + 0.01f)), 0.03f, $"the copy's hips are not on the seat: {hips}");
            Assert.IsTrue(copy.GetComponent<PlayerLocomotion>().IsSitting);

            // Said again for whoever comes near.
            for (float waited = 0.0f; waited < PlayerSitting.RepeatSeconds + 0.5f && told.Count < 2; waited += Time.deltaTime) yield return null;
            Assert.GreaterOrEqual(told.Count, 2, "a seated body does not say so again");
            Assert.AreEqual(PlayerSitting.Sat, told[told.Count - 1].Kind);

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(PlayerSitting.Stood, told[told.Count - 1].Kind, "standing up was not told");
            Assert.IsFalse(copySitting.IsSeated, "the copy stayed seated");
        }

        [UnityTest]
        public IEnumerator ASofaSeatsTwoSideBySide()
        {
            yield return LoadPlayer();
            _seat.gameObject.SetActive(false);
            var sofa = new GameObject("Sofa");
            sofa.transform.SetPositionAndRotation(new Vector3(0.0f, 0.0f, 2.4f), Quaternion.LookRotation(Vector3.back));
            var thing = sofa.AddComponent<HomeThing>();
            thing.ItemId = HomeFurniture.IdOf(OldGuysHouse.FurnitureKind.Sofa);
            _made.Add(sofa);
            StringAssert.Contains("Sit", thing.Keys, "a sofa does not say it can be sat on");
            GameObject friend = Body(new Vector3(1.0f, 0.05f, 0.0f), true);
            yield return Frames(5);

            thing.Use(_player);
            thing.Use(friend);
            var theirs = friend.GetComponent<PlayerSitting>();
            Assert.IsTrue(_sitting.IsSeated && theirs.IsSeated, "a sofa did not seat two");
            Assert.Greater(Vector3.Distance(_sitting.Seat, theirs.Seat), 0.8f, "the two sit in each other");
            Assert.AreEqual(0.70f, _sitting.Seat.y, 0.01f, "not on the cushion");
            Assert.AreEqual(2.4f - (1.12f - PlayerSitting.BackFromEdge), _sitting.Seat.z, 0.01f, "not sat back from the cushion's front edge by a thigh's length");
            GameObject third = Body(new Vector3(-1.0f, 0.05f, 0.0f), true);
            yield return null;
            thing.Use(third);
            Assert.IsFalse(third.GetComponent<PlayerSitting>().IsSeated, "a third sat on a sofa of two");
            if (third.GetComponent<Inventory>() == null) third.AddComponent<Inventory>();

            // Nor is it taken up from under them, by who may take it, till both have stood up.
            var asked = new Asked();
            IHomeRelay before = Homes.Relay;
            Homes.Relay = asked;
            try
            {
                thing.Hold(third);
                _sitting.Stand();
                thing.Hold(third);
                Assert.AreEqual(0, asked.Count, "furniture somebody sits on was taken up");
                theirs.Stand();
                thing.Hold(third);
                Assert.AreEqual(1, asked.Count, "an empty sofa cannot be taken up");
            }
            finally
            {
                Homes.Relay = before;
            }
        }

        /// <summary>Counts what is asked of the homes, and answers nothing.</summary>
        private sealed class Asked : IHomeRelay
        {
            public int Count;

            public void Ask(HomeRequest request, System.Action<HomeReply> answered) => Count++;
        }
    }
}
