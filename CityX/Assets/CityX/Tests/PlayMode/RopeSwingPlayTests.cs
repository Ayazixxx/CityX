using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The grappling hook (docs/GRAPPLE_RAGDOLL.md; owner, 2026-12-11: "i just want something that functions as a grappling hook", "it
    /// should let you swing and get mobility like that but it should also let you shorten the rope so you go to the spot on the wall where
    /// you are hooked"). Hooked from the street the rope lifts the body off its feet into a swing that clears the ground; in the air it
    /// hangs limp and swings with nothing torn off (speed and the joints' stretch bounded); reeled in, its hand comes to the hook's spot;
    /// fired again it is on the new spot without letting go; let go, it flips onto its feet in the air and the walker has it, to hook
    /// again at once; let go short under a ledge, it hops over it; on its feet it walks and jumps with the rope; dying drops it; and the
    /// classic swing is still there behind the switch.
    /// </summary>
    public sealed class RopeSwingPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();
        private bool _modeBefore;

        /// <summary>A hook with no model: it catches at <see cref="Spot"/> (ten metres along the aim when none is set), or at nothing.</summary>
        private sealed class NoRope : IGrappleLauncher
        {
            public Vector3? Spot;
            public Vector3 Facing;
            public bool Nothing;

            public bool FindAnchor(Vector3 origin, Vector3 direction, float maxRange, out Vector3 anchor, out Vector3 normal)
            {
                normal = Facing;
                anchor = Spot ?? origin + direction * 10.0f;
                return !Nothing;
            }

            public void ShowRope(Vector3 anchor) { }
            public void UpdateRope(Vector3 anchor) { }
            public void HideRope() { }
        }

        [SetUp]
        public void SetUp()
        {
            _modeBefore = GrappleSwing.RagdollMode;
            GrappleSwing.RagdollMode = true;
        }

        [TearDown]
        public void TearDown()
        {
            GrappleSwing.RagdollMode = _modeBefore;
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
        }

        private GameObject Body(Vector3 at)
        {
#if UNITY_EDITOR
            if (_made.Count == 0)
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
                ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
                Physics.SyncTransforms();
                _made.Add(ground);
            }
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                at, Quaternion.identity);
            _made.Add(player);
            player.GetComponent<PlayerInputReader>().enabled = false;
            return player;
#else
            return null;
#endif
        }

        private static GrappleSwing Swing(GameObject player)
        {
            var swing = player.GetComponent<GrappleSwing>();
            if (swing == null)
            {
                swing = player.AddComponent<GrappleSwing>();
            }
            swing.Bind();
            swing.EquippedHook = new NoRope();
            return swing;
        }

        /// <summary>Every joint of the ragdoll with the distance between its body and the body it hangs from, as built.</summary>
        private static List<(CharacterJoint joint, float rest)> JointsOf(Ragdoll ragdoll)
        {
            var joints = new List<(CharacterJoint, float)>();
            foreach (CharacterJoint joint in ragdoll.GetComponentsInChildren<CharacterJoint>())
            {
                if (joint.connectedBody != null)
                {
                    joints.Add((joint, Vector3.Distance(joint.transform.position, joint.connectedBody.position)));
                }
            }
            return joints;
        }

        private static float WorstStretch(List<(CharacterJoint joint, float rest)> joints)
        {
            float worst = 0.0f;
            foreach ((CharacterJoint joint, float rest) in joints)
            {
                if (joint == null || joint.connectedBody == null) continue;
                worst = Mathf.Max(worst, Vector3.Distance(joint.transform.position, joint.connectedBody.position) - rest);
            }
            return worst;
        }

        private static float FastestBody(Ragdoll ragdoll)
        {
            float fastest = 0.0f;
            foreach (Rigidbody body in ragdoll.Bodies)
            {
                if (body != null) fastest = Mathf.Max(fastest, body.linearVelocity.magnitude);
            }
            return fastest;
        }

        /// <summary>A body in the air, a few frames into a fall, as one that has jumped off a roof is.</summary>
        private IEnumerator AirborneBody(float height, System.Action<GameObject> got)
        {
            GameObject player = Body(new Vector3(0.0f, height, 0.0f));
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 3; i++)
            {
                locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                yield return null;
            }
            got(player);
        }

        [UnityTest]
        public IEnumerator TheBodyHangsLimpFromItsHandAndSwingsWithoutTearing()
        {
            GameObject player = null;
            yield return AirborneBody(8.0f, p => player = p);
            var ragdoll = player.GetComponent<Ragdoll>();
            Assert.IsNotNull(ragdoll, "setup: the body has no ragdoll");
            GrappleSwing swing = Swing(player);
            Animator animator = player.GetComponentInChildren<Animator>();
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            List<(CharacterJoint, float)> joints = JointsOf(ragdoll);
            Assert.Greater(joints.Count, 8, "setup: the ragdoll has too few joints to watch");

            // The hook lands 6 m up and 6 m ahead: a rope of about 8.5 m, the body hanging well above the ground and swinging forward.
            Vector3 anchor = player.transform.position + new Vector3(0.0f, 6.0f, 6.0f);
            swing.Attach(anchor, Vector3.forward * 6.0f);
            Assert.IsTrue(swing.IsActive && swing.IsRoped, "the swing did not take the rope");
            Assert.IsTrue(ragdoll.IsLimp, "the body did not go limp on the rope");
            Assert.IsNotNull(swing.Rope, "no rope joint");
            Assert.AreSame(ragdoll.Torso, swing.Rope.GetComponent<Rigidbody>(), "the rope's load is not on the torso");
            Transform shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Assert.Less(Vector3.Distance(swing.Rope.transform.TransformPoint(swing.Rope.anchor), shoulder.position), 0.1f, "the rope does not pull at the right shoulder");
            Assert.IsFalse(animator.enabled, "the Animator fights the ragdoll");

            // (How far up the rope from the shoulder the hand is, toward the hook: an arm's length when it holds the rope.)
            float fastest = 0.0f, stretched = 0.0f, farthest = 0.0f, lowest = float.MaxValue, handUp = 0.0f;
            for (float t = 0.0f; t < 3.0f; t += Step)
            {
                swing.Tick(new Vector2(0.0f, 1.0f), 0.0f, false, false, false, false, Step);
                ragdoll.Tick(Step);
                yield return null;
                fastest = Mathf.Max(fastest, FastestBody(ragdoll));
                stretched = Mathf.Max(stretched, WorstStretch(joints));
                Vector3 pulledAt = swing.Rope.transform.TransformPoint(swing.Rope.anchor);
                farthest = Mathf.Max(farthest, Vector3.Distance(pulledAt, anchor) - swing.RopeLength);
                lowest = Mathf.Min(lowest, ragdoll.Torso.position.y);
                if (t > 1.5f) handUp += Vector3.Dot(hand.position - pulledAt, (anchor - pulledAt).normalized) * Step;
            }
            handUp /= 1.5f;
            float weight = 0.0f;
            foreach (Rigidbody body in ragdoll.Bodies)
            {
                if (body != null) weight += body.mass;
            }
            Debug.Log($"CityX rope swing: a body of {weight:F0} kg 3 s on the rope, fastest body {fastest:F1} m/s, worst joint stretch {stretched * 100.0f:F0} cm, " +
                $"the rope's pull {farthest * 100.0f:F0} cm past its length at most, torso down to {lowest:F2} m, the hand {handUp:F2} m up the rope from the shoulder on average");
            Assert.Less(fastest, GrappleSwing.RopedMaxSpeed + 5.0f, "a body of the ragdoll flew off");
            Assert.Less(stretched, 0.25f, "a joint of the ragdoll stretched apart");
            Assert.Less(farthest, 0.6f, "the rope stretched past its length (half a metre at the bottom of a fast swing is its give)");
            Assert.Greater(handUp, 0.35f, "the arm does not hold the rope line (the hand is not up the rope from the shoulder)");
            Assert.IsTrue(ragdoll.IsLimp && swing.IsRoped, "the swing ended by itself");
            Assert.Greater(lowest, 1.0f, "the hanging body touched the ground");
            Assert.Greater(ragdoll.Torso.linearVelocity.magnitude + swing.Velocity.magnitude, 0.5f, "the body is not swinging at all");

            // Reeling in shortens the rope and the hand follows it up; paying out lengthens it.
            float before = swing.RopeLength;
            for (float t = 0.0f; t < 1.0f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, true, false, Step);
                ragdoll.Tick(Step);
                yield return null;
            }
            Assert.Less(swing.RopeLength, before - 3.0f, "reeling did not shorten the rope");
            Assert.AreEqual(swing.RopeLength, swing.Rope.linearLimit.limit, 1e-3f, "the rope joint did not follow the rope's length");
            Assert.Less(Vector3.Distance(hand.position, anchor), before + 0.5f, "the hand did not come up with the reeled rope");
            float reeled = swing.RopeLength;
            for (float t = 0.0f; t < 0.5f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, true, Step);
                ragdoll.Tick(Step);
                yield return null;
            }
            Assert.Greater(swing.RopeLength, reeled + 3.0f, "paying out did not lengthen the rope");
            Assert.AreEqual(swing.RopeLength, swing.Rope.linearLimit.limit, 1e-3f, "the rope joint did not follow the rope paid out");
        }

        /// <summary>
        /// What was wrong (owner: "i always just fall on the ground immediately"): hooked from the street nothing lifted the body, and
        /// the hand-off to the limp swing as it left the ground let go of the rope instead (the ragdoll drops an active swing).
        /// </summary>
        [UnityTest]
        public IEnumerator HookedFromTheStreetTheRopeLiftsTheBodyOffItsFeetIntoASwingThatClearsTheGround()
        {
            GameObject player = Body(new Vector3(0.0f, 0.05f, 0.0f));
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 20; i++)
            {
                locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                yield return null;
            }
            Assert.IsTrue(locomotion.IsGrounded, "setup: the body is not on the ground");
            var ragdoll = player.GetComponent<Ragdoll>();
            GrappleSwing swing = Swing(player);
            List<(CharacterJoint, float)> joints = JointsOf(ragdoll);

            // The hook in a wall 18 m up and 14 m ahead: a rope of 23 m, whose swing would be 5 m under the street.
            var anchor = new Vector3(0.0f, 18.0f, 14.0f);
            swing.Attach(anchor, null, Vector3.back);
            Assert.IsTrue(swing.IsActive);
            Assert.IsFalse(swing.IsRoped, "hooked on its feet, the body hung at once");
            Assert.IsTrue(swing.IsTakingUp, "the rope is longer than its swing can be and is not taking up its slack");

            float limpAt = -1.0f, lowest = float.MaxValue, lowestPart = float.MaxValue, stretched = 0.0f, fastest = 0.0f;
            for (float t = 0.0f; t < 6.0f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
                ragdoll.Tick(Step);
                yield return null;
                if (!swing.IsRoped)
                {
                    continue;
                }
                if (limpAt < 0.0f) limpAt = t;
                if (t > limpAt + 0.5f) lowest = Mathf.Min(lowest, ragdoll.Torso.position.y);
                stretched = Mathf.Max(stretched, WorstStretch(joints));
                fastest = Mathf.Max(fastest, FastestBody(ragdoll));
                if (t > limpAt + 1.0f)
                {
                    foreach (Rigidbody body in ragdoll.Bodies)
                    {
                        if (body != null) lowestPart = Mathf.Min(lowestPart, body.position.y);
                    }
                }
            }
            Debug.Log($"CityX grapple from the street: limp after {limpAt:F2} s, the torso down to {lowest:F2} m and any part to {lowestPart:F2} m, " +
                $"the rope {swing.RopeLength:F1} m (its swing {swing.SwingLength:F1}), fastest body {fastest:F1} m/s, worst joint stretch {stretched * 100.0f:F0} cm");
            Assert.IsTrue(limpAt >= 0.0f && limpAt < 1.5f, "the rope did not lift the body off the street");
            Assert.IsTrue(swing.IsActive && swing.IsRoped && ragdoll.IsLimp, "the swing ended by itself");
            Assert.IsFalse(swing.IsTakingUp, "the rope is still taking up slack after six seconds");
            Assert.AreEqual(swing.SwingLength, swing.RopeLength, 0.6f, "the rope did not stop at the length its swing clears the ground with");
            Assert.Greater(lowest, 1.2f, "the hanging body swung into the street");
            Assert.Greater(lowestPart, 0.2f, "the hanging body's legs dragged on the street");
            Assert.Less(stretched, 0.25f, "a joint of the ragdoll stretched apart as it was lifted");
            Assert.Less(fastest, GrappleSwing.RopedMaxSpeed + 5.0f, "a body of the ragdoll flew off");
        }

        [UnityTest]
        public IEnumerator ReeledAllTheWayInTheHandIsOnTheHooksSpot()
        {
            GameObject player = null;
            yield return AirborneBody(8.0f, p => player = p);
            var ragdoll = player.GetComponent<Ragdoll>();
            GrappleSwing swing = Swing(player);
            Transform hand = player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            List<(CharacterJoint, float)> joints = JointsOf(ragdoll);
            Vector3 anchor = player.transform.position + new Vector3(0.0f, 10.0f, 8.0f);
            swing.Attach(anchor, Vector3.forward * 4.0f, Vector3.back);
            Assert.IsTrue(swing.IsRoped, "setup: the airborne body did not take the rope");

            float stretched = 0.0f, fastest = 0.0f;
            for (float t = 0.0f; t < 4.0f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, true, false, Step);
                ragdoll.Tick(Step);
                yield return null;
                stretched = Mathf.Max(stretched, WorstStretch(joints));
                fastest = Mathf.Max(fastest, FastestBody(ragdoll));
            }
            Debug.Log($"CityX grapple reeled in: the rope {swing.RopeLength:F2} m, the hand {Vector3.Distance(hand.position, anchor):F2} m from the hook, " +
                $"fastest body {fastest:F1} m/s, worst joint stretch {stretched * 100.0f:F0} cm");
            Assert.IsTrue(swing.IsRoped, "reeled in, the rope let go");
            Assert.Less(swing.RopeLength, 1.6f, "the rope did not come all the way in");
            Assert.Less(Vector3.Distance(hand.position, anchor), 0.8f, "reeled all the way in, the hand is not at the hook's spot");
            Assert.Less(stretched, 0.25f, "a joint of the ragdoll stretched apart as it was reeled in");
            Assert.Less(fastest, GrappleSwing.RopedMaxSpeed + 5.0f, "a body of the ragdoll flew off as it was reeled in");
        }

        /// <summary>Owner: "it doesnt let me deploy a second hook after the first one".</summary>
        [UnityTest]
        public IEnumerator FiredAgainOnTheRopeItIsOnTheNewSpotWithoutLettingGoAndAtNothingItLetsGo()
        {
            GameObject player = null;
            yield return AirborneBody(8.0f, p => player = p);
            var ragdoll = player.GetComponent<Ragdoll>();
            GrappleSwing swing = Swing(player);
            var hook = (NoRope)swing.EquippedHook;
            List<(CharacterJoint, float)> joints = JointsOf(ragdoll);
            Vector3 first = player.transform.position + new Vector3(0.0f, 6.0f, 6.0f);
            swing.Attach(first, Vector3.forward * 6.0f, Vector3.back);
            for (float t = 0.0f; t < 1.0f; t += Step)
            {
                swing.Tick(new Vector2(0.0f, 1.0f), 0.0f, false, false, false, false, Step);
                ragdoll.Tick(Step);
                yield return null;
            }
            Assert.IsTrue(swing.IsRoped, "setup: the body is not on the rope");

            Vector3 second = first + new Vector3(0.0f, 2.0f, 12.0f);
            hook.Spot = second;
            hook.Facing = Vector3.back;
            var aim = new Ray(ragdoll.Torso.position - Vector3.forward * 5.0f, Vector3.forward);
            swing.Tick(Vector2.zero, 0.0f, false, true, false, false, Step, aim);
            Assert.IsTrue(swing.IsActive && swing.IsRoped && ragdoll.IsLimp, "firing again let go of the rope");
            Assert.AreEqual(second, swing.Anchor, "the swing is not on the new spot");
            Assert.AreEqual(second, swing.Rope.connectedAnchor, "the rope joint is still tied to the old spot");
            Assert.AreEqual(swing.RopeLength, swing.Rope.linearLimit.limit, 1e-3f);
            float stretched = 0.0f;
            for (float t = 0.0f; t < 2.0f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
                ragdoll.Tick(Step);
                yield return null;
                stretched = Mathf.Max(stretched, WorstStretch(joints));
            }
            Assert.IsTrue(swing.IsRoped, "the new rope let go by itself");
            Assert.Less(stretched, 0.25f, "a joint of the ragdoll stretched apart on the new rope");
            Assert.Greater(ragdoll.Torso.position.z, first.z - 6.0f, "the body did not swing on toward the new spot");

            hook.Nothing = true;
            swing.Tick(Vector2.zero, 0.0f, false, true, false, false, Step, aim);
            Assert.IsFalse(swing.IsRoped || swing.IsActive, "fired at nothing in reach, the rope stayed");
            Assert.IsNull(swing.Rope);
        }

        [UnityTest]
        public IEnumerator LetGoInTheAirTheBodyFlipsOntoItsFeetAndHooksAgainWithoutWaiting()
        {
            GameObject player = null;
            yield return AirborneBody(12.0f, p => player = p);
            var ragdoll = player.GetComponent<Ragdoll>();
            var locomotion = player.GetComponent<PlayerLocomotion>();
            GrappleSwing swing = Swing(player);
            var hook = (NoRope)swing.EquippedHook;
            swing.Attach(player.transform.position + new Vector3(0.0f, 5.0f, 5.0f), Vector3.forward * 6.0f);
            Assert.IsTrue(swing.IsRoped, "setup: the airborne body did not take the rope");
            for (float t = 0.0f; t < 1.0f; t += Step)
            {
                swing.Tick(new Vector2(0.0f, 1.0f), 0.0f, false, false, false, false, Step);
                ragdoll.Tick(Step);
                yield return null;
            }
            Vector3 torsoVelocity = ragdoll.Torso.linearVelocity;
            swing.Tick(Vector2.zero, 0.0f, true, false, false, false, Step);   // Space
            Assert.IsFalse(swing.IsRoped);
            Assert.IsFalse(swing.IsActive);
            Assert.IsNull(swing.Rope, "the rope joint stayed");
            Assert.Greater(swing.LastReleaseVelocity.y, torsoVelocity.y + GrappleSwing.ReleaseBoost - 0.5f, "a boosted release added no height");
            Assert.IsTrue(ragdoll.IsRecovering, "let go in the air, the body is not flipping back onto its feet");
            Assert.IsFalse(swing.IsFlyingLimp, "the body is left to fall limp though it could flip up");

            // The flip round, the walker has it: upright in the air, flying on.
            float waited = 0.0f;
            while (ragdoll.IsLimp && waited < 1.5f)
            {
                ragdoll.Tick(Step);
                waited += Step;
                yield return null;
            }
            Assert.IsFalse(ragdoll.IsLimp, "the flip never handed the body back to the walker");
            Assert.Less(waited, 0.8f, "the flip took too long to chain a hook after");
            Assert.IsTrue(player.GetComponentInChildren<Animator>().enabled, "the Animator is still off after the flip");
            Assert.IsTrue(locomotion.enabled && player.GetComponent<CharacterController>().enabled, "the walker is still off after the flip");
            Assert.Greater(locomotion.Velocity.magnitude, 2.0f, "the body lost the speed it let go with");
            Assert.Greater(player.transform.position.y, 3.0f, "setup: the body is on the ground already");

            // The next hook, from the air on its feet: limp on the rope again at once.
            hook.Spot = player.transform.position + new Vector3(0.0f, 7.0f, 7.0f);
            hook.Facing = Vector3.back;
            Assert.IsTrue(swing.TryFire(player.transform.position, Vector3.forward), "the second hook did not fire");
            Assert.IsTrue(swing.IsActive && swing.IsRoped && ragdoll.IsLimp, "the second hook did not take the body");

            // And fired in the middle of the flip, without waiting for it.
            swing.Tick(Vector2.zero, 0.0f, true, false, false, false, Step);
            Assert.IsTrue(ragdoll.IsRecovering, "setup: the second release did not flip");
            ragdoll.Tick(Step);
            yield return null;
            hook.Spot = ragdoll.Torso.position + new Vector3(0.0f, 7.0f, 7.0f);
            Assert.IsTrue(swing.TryFire(ragdoll.Torso.position, Vector3.forward), "a hook cannot be fired during the flip");
            Assert.IsTrue(swing.IsRoped && ragdoll.IsLimp && !ragdoll.IsRecovering, "fired during the flip, the body is not on the rope");
            List<(CharacterJoint, float)> joints = JointsOf(ragdoll);
            float stretched = 0.0f;
            for (float t = 0.0f; t < 1.5f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
                ragdoll.Tick(Step);
                yield return null;
                stretched = Mathf.Max(stretched, WorstStretch(joints));
            }
            Assert.IsTrue(swing.IsRoped, "the rope caught during the flip let go by itself");
            Assert.Less(stretched, 0.3f, "a joint stretched apart on the rope caught during the flip");
        }

        /// <summary>A ledge is climbed with the hook: reeled in under its edge, the hop carries the body over it and in onto the roof.</summary>
        [UnityTest]
        public IEnumerator LetGoShortUnderALedgeTheHopCarriesTheBodyOverItOntoTheRoof()
        {
            GameObject player = null;
            yield return AirborneBody(6.0f, p => player = p);
            // A block ten metres high whose face is ten metres ahead; the hook just under the top of that face.
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.position = new Vector3(0.0f, 5.0f, 15.0f);
            block.transform.localScale = new Vector3(12.0f, 10.0f, 10.0f);
            _made.Add(block);
            Physics.SyncTransforms();
            var ragdoll = player.GetComponent<Ragdoll>();
            var locomotion = player.GetComponent<PlayerLocomotion>();
            GrappleSwing swing = Swing(player);
            var anchor = new Vector3(0.0f, 9.6f, 10.0f);
            swing.Attach(anchor, Vector3.forward * 3.0f, Vector3.back);
            Assert.IsTrue(swing.IsRoped, "setup: the airborne body did not take the rope");
            for (float t = 0.0f; t < 4.0f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, true, false, Step);
                ragdoll.Tick(Step);
                yield return null;
            }
            Assert.Less(swing.RopeLength, 1.6f, "setup: the rope did not come all the way in against the wall");

            swing.Tick(Vector2.zero, 0.0f, true, false, false, false, Step);   // Space
            Assert.IsFalse(swing.IsRoped);
            float waited = 0.0f, highest = 0.0f;
            while (waited < 4.0f && (ragdoll.IsLimp || !locomotion.IsGrounded))
            {
                if (ragdoll.IsLimp) ragdoll.Tick(Step);
                else locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                waited += Step;
                highest = Mathf.Max(highest, player.transform.position.y);
                yield return null;
            }
            Debug.Log($"CityX grapple hop over a ledge: let go at {swing.LastReleaseVelocity}, feet up to {highest:F2} m (the roof at 10), " +
                $"down at {player.transform.position} after {waited:F2} s");
            Assert.IsFalse(ragdoll.IsLimp, "the body never came back onto its feet");
            Assert.AreEqual(10.0f, player.transform.position.y, 0.3f, "the hop did not land the body on the roof");
            Assert.Greater(player.transform.position.z, 10.2f, "the body is not in over the edge");
        }

        [UnityTest]
        public IEnumerator OnItsFeetWithTheRopeTheBodyWalksAndJumpsAndKeepsTheRope()
        {
            // (Off to one side: what a body killed in another of these tests dropped lies about the middle, and is stepped over.)
            GameObject player = Body(new Vector3(60.0f, 0.05f, 0.0f));
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 20; i++)
            {
                locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                yield return null;
            }
            var ragdoll = player.GetComponent<Ragdoll>();
            var controller = player.GetComponent<CharacterController>();
            GrappleSwing swing = Swing(player);
            var hook = (NoRope)swing.EquippedHook;
            // A hook three metres up a wall twenty metres off: too low to swing from, so the rope takes nothing up and only holds.
            swing.Attach(new Vector3(60.0f, 3.0f, 20.0f), null, Vector3.back);
            Assert.IsFalse(swing.IsTakingUp, "a hook too low to swing from pulled the body in by itself");

            // A second walking toward it: on its feet at a walk, the rope still there (standing on the ground does not cut it).
            Vector3 from = player.transform.position;
            float fastest = 0.0f;
            for (float t = 0.0f; t < 1.0f; t += Step)
            {
                swing.Tick(new Vector2(0.0f, 1.0f), 0.0f, false, false, false, false, Step);
                yield return null;
                fastest = Mathf.Max(fastest, new Vector2(swing.Velocity.x, swing.Velocity.z).magnitude);
            }
            Assert.IsTrue(swing.IsActive, "standing on the ground cut the rope");
            Assert.IsFalse(ragdoll.IsLimp);
            Assert.Less(fastest, locomotion.WalkSpeed + 0.2f, "with the rope on, the body slides faster and faster as on ice");
            Assert.AreEqual(locomotion.WalkSpeed, (player.transform.position - from).z, 0.6f, "the body did not walk at its pace with the rope on");

            // Space on the ground is a jump, and the rope stays; landing from it, the rope stays.
            swing.Tick(Vector2.zero, 0.0f, true, false, false, false, Step);
            Assert.IsTrue(swing.IsActive, "a jump from the ground let go of the rope");
            float highest = 0.0f;
            for (float t = 0.0f; t < 1.5f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
                yield return null;
                highest = Mathf.Max(highest, player.transform.position.y);
            }
            Assert.Greater(highest, 0.5f, "Space on the ground did not jump");
            Assert.IsTrue(controller.isGrounded, "setup: the body did not land again");
            Assert.IsTrue(swing.IsActive, "landing from a jump cut the rope");
            Assert.IsFalse(ragdoll.IsLimp, "a jump on the spot hung the body limp");

            // Reeled, the rope pulls the body along to its hook; fired at nothing, it lets go.
            float before = Vector3.Distance(player.transform.position, swing.Anchor);
            for (float t = 0.0f; t < 1.0f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, true, false, Step);
                ragdoll.Tick(Step);
                yield return null;
            }
            Assert.Less(Vector3.Distance(player.transform.position, swing.Anchor), before - 8.0f, "reeling did not pull the body toward the hook");
            hook.Nothing = true;
            swing.Tick(Vector2.zero, 0.0f, false, true, false, false, Step, new Ray(player.transform.position, Vector3.up));
            Assert.IsFalse(swing.IsActive, "fired at nothing, the rope stayed");
        }

        /// <summary>The rope stays with a body that stands now, so holding one must not keep a body from being knocked down.</summary>
        [UnityTest]
        public IEnumerator KnockedDownOnItsFeetWithTheRopeTheBodyLetsGoAndGoesDown()
        {
            GameObject player = Body(new Vector3(-60.0f, 0.05f, 0.0f));
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 20; i++)
            {
                locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                yield return null;
            }
            var ragdoll = player.GetComponent<Ragdoll>();
            GrappleSwing swing = Swing(player);
            ragdoll.Bind();   // (the swing was added after the ragdoll woke: it is told of it, as on a body made with both)
            swing.Attach(new Vector3(-60.0f, 3.0f, 20.0f), null, Vector3.back);
            for (float t = 0.0f; t < 0.5f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
                yield return null;
            }
            Assert.IsTrue(swing.IsActive && !swing.IsRoped && !ragdoll.IsLimp, "setup: the body is not standing with the rope out");

            ragdoll.Activate(new Vector3(2.0f, 3.0f, 0.0f));
            Assert.IsFalse(swing.IsActive, "knocked down, the body kept the rope");
            Assert.IsTrue(ragdoll.IsLimp, "a body holding a rope cannot be knocked down");
            Assert.IsFalse(swing.IsRoped, "a knockdown hung the body from the rope");
        }

        [UnityTest]
        public IEnumerator StandingWithTheRopeOutAndNotPulledTheBodyLetsGoOfItAfterAWhile()
        {
            GameObject player = Body(new Vector3(-90.0f, 0.05f, 0.0f));
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 20; i++)
            {
                locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                yield return null;
            }
            GrappleSwing swing = Swing(player);
            swing.Attach(new Vector3(-90.0f, 3.0f, 20.0f), null, Vector3.back);
            float held = 0.0f;
            for (; held < GrappleSwing.OnFootSeconds + 1.0f && swing.IsActive; held += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
                yield return null;
            }
            Assert.IsFalse(swing.IsActive, "a body standing about keeps the rope for ever");
            Assert.AreEqual(GrappleSwing.OnFootSeconds, held, 0.2f, "the rope did not stay the while it gives to walk to an edge");
        }

        [UnityTest]
        public IEnumerator DyingOnTheRopeDropsIt()
        {
            GameObject player = null;
            yield return AirborneBody(6.0f, p => player = p);
            var ragdoll = player.GetComponent<Ragdoll>();
            var vitals = player.GetComponent<PlayerVitals>();
            GrappleSwing swing = Swing(player);
            swing.Attach(player.transform.position + new Vector3(0.0f, 5.0f, 5.0f), Vector3.forward * 4.0f);
            Assert.IsTrue(swing.IsRoped, "setup: the airborne body did not take the rope");
            for (float t = 0.0f; t < 0.5f; t += Step)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
                ragdoll.Tick(Step);
                yield return null;
            }
            DamageContext.Strike(vitals, vitals.Health + 100.0f, player.transform.position + Vector3.forward * 3.0f, 0.0f, DamageKind.Bullet, 1.0f);
            swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
            Assert.IsTrue(vitals.IsDead, "setup: the blow did not kill");
            Assert.IsFalse(swing.IsRoped, "a dead body is still on the rope");
            Assert.IsNull(swing.Rope);
        }

        [UnityTest]
        public IEnumerator TheClassicSwingIsStillThereBehindTheSwitchAndOnTheGround()
        {
            // The switch off: an airborne body swings upright, never limp.
            GrappleSwing.RagdollMode = false;
            GameObject player = null;
            yield return AirborneBody(6.0f, p => player = p);
            var ragdoll = player.GetComponent<Ragdoll>();
            GrappleSwing swing = Swing(player);
            swing.Attach(player.transform.position + new Vector3(0.0f, 5.0f, 5.0f), Vector3.forward * 6.0f);
            Assert.IsTrue(swing.IsActive);
            Assert.IsFalse(swing.IsRoped, "the classic swing took the rope");
            Assert.IsFalse(ragdoll.IsLimp, "the classic swing went limp");
            Assert.IsTrue(player.GetComponentInChildren<Animator>().enabled);
            swing.Release(false);
            Object.Destroy(player);
            yield return null;

            // The switch on but hooked from the street: the body runs with the rope on its feet until it swings off the ground.
            GrappleSwing.RagdollMode = true;
            GameObject walker = Body(new Vector3(30.0f, 0.05f, 0.0f));
            var walkerLocomotion = walker.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 20; i++)
            {
                walkerLocomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                yield return null;
            }
            Assert.IsTrue(walkerLocomotion.IsGrounded, "setup: the walker is not on the ground");
            GrappleSwing walkerSwing = Swing(walker);
            walkerSwing.Attach(walker.transform.position + new Vector3(0.0f, 12.0f, 6.0f), Vector3.forward * 2.0f);
            Assert.IsTrue(walkerSwing.IsActive);
            Assert.IsFalse(walkerSwing.IsRoped, "hooked from the ground, the body hung at once");
            Assert.IsFalse(walker.GetComponent<Ragdoll>().IsLimp, "hooked from the ground, the body went limp on the street");
            walkerSwing.Release(false);
        }
    }
}
