using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CityX.Tests
{
    /// <summary>
    /// The vaults that are the body's own moves (VaultClip, PlayerVaulting.Clip.cs), on the real rig, each over the obstacle it is for:
    /// a fence on one hand, a kerb in the run's stride, between two posts and through a window on both hands with the legs tucked, a
    /// chest-high wall on both hands, a deep block by a foot on its top, and a fence with a long drop past it ending in the air. Each at
    /// a pace that never stops, with what it puts on the top held there and the body clear of the obstacle, the clip gone once the run
    /// has the body again; and another player's copy playing the same. The obstacle's near face is at z = 1.4.
    /// </summary>
    public sealed class VaultClipPlayTests
    {
        private const float Dt = 1.0f / 60.0f;
        private const float Near = 1.4f;

        private static readonly string[] Body =
        {
            "hips", "spine", "neck", "head", "thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r", "forearm_l", "forearm_r",
        };

        private static readonly string[] Legs = { "hips", "thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r" };

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
        }

        private void Box(Vector3 centre, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = centre;
            go.transform.localScale = size;
            _made.Add(go);
        }

        /// <summary>The ground, and on it an obstacle <paramref name="top"/> high from z = 1.4 to <paramref name="far"/>.</summary>
        private void Stage(float top = 1.0f, float far = 1.6f, float width = 10.0f, float groundEndsAt = 50.0f)
        {
            Time.captureFramerate = 60;   // a clip's last strides run in frame time
            Box(new Vector3(0.0f, -0.5f, (groundEndsAt - 50.0f) * 0.5f), new Vector3(100.0f, 1.0f, groundEndsAt + 50.0f));
            Box(new Vector3(0.0f, top * 0.5f, (Near + far) * 0.5f), new Vector3(width, top, far - Near));
            Physics.SyncTransforms();
        }

#if UNITY_EDITOR
        private PlayerVaulting Spawn(Vector3 feet)
        {
            GameObject body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), feet, Quaternion.identity);
            _made.Add(body);
            PlayerVaulting vaulting = body.GetComponent<PlayerVaulting>();
            return vaulting != null ? vaulting : body.AddComponent<PlayerVaulting>();
        }

        /// <summary>What was seen of a vault as it ran.</summary>
        private sealed class Seen
        {
            public int Planted, OtherPlanted;
            public float ContactOff, OtherOff;
            public float LowestOver = float.MaxValue, HighestOver = float.MinValue, WidestOver;
            public string Lowest = "", Highest = "", Widest = "";
            public float Slowest = float.MaxValue;
        }

        private static Transform ContactBone(PlayerVaulting vaulting, bool other)
        {
            bool left = vaulting.ClipSideIsLeft != other;
            string bone = vaulting.Clip.On == VaultClip.Contact.Foot ? "foot" : "hand";
            return TransformSearch.FindDeep(vaulting.transform, bone + (left ? "_l" : "_r"));
        }

        /// <summary>
        /// Ticks a begun vault to its end, looking each frame at the bones as the last frame's LateUpdate left them: how far what the
        /// clip has on the top is from where it was put, and how low, how high and how wide the body is while over the obstacle
        /// (between z = 1.4 and <paramref name="far"/>).
        /// </summary>
        private static IEnumerator Run(PlayerVaulting vaulting, float far, Seen seen, string[] over = null)
        {
            Transform body = vaulting.transform;
            VaultClip clip = vaulting.Clip;
            Transform contact = clip.On == VaultClip.Contact.None ? null : ContactBone(vaulting, false);
            Transform other = clip.On == VaultClip.Contact.BothHands ? ContactBone(vaulting, true) : null;
            var bones = new List<Transform>();
            foreach (string bone in over ?? Legs)
            {
                bones.Add(TransformSearch.FindDeep(body, bone));
            }
            float shown = -1.0f, lastZ = body.position.z;
            for (int i = 0; i < 300 && vaulting.IsVaulting; i++)
            {
                if (contact != null && shown >= clip.PlantSeconds + 0.02f && shown <= clip.ReleaseSeconds - 0.02f)
                {
                    seen.ContactOff = Mathf.Max(seen.ContactOff, Vector3.Distance(contact.position, vaulting.ClipContact));
                    seen.Planted++;
                }
                if (other != null && shown >= clip.PlantSeconds + 0.02f && shown <= clip.LetGoSeconds - 0.02f)
                {
                    seen.OtherOff = Mathf.Max(seen.OtherOff, Vector3.Distance(other.position, vaulting.ClipOtherContact));
                    seen.OtherPlanted++;
                }
                if (shown >= 0.0f)
                {
                    foreach (Transform bone in bones)
                    {
                        Vector3 at = bone.position;
                        if (at.z <= Near || at.z >= far)
                        {
                            continue;
                        }
                        if (at.y < seen.LowestOver) { seen.LowestOver = at.y; seen.Lowest = bone.name; }
                        if (at.y > seen.HighestOver) { seen.HighestOver = at.y; seen.Highest = bone.name; }
                        if (Mathf.Abs(at.x) > seen.WidestOver) { seen.WidestOver = Mathf.Abs(at.x); seen.Widest = bone.name; }
                    }
                }
                vaulting.Tick(Dt);
                shown = vaulting.ClipSeconds;
                if (vaulting.IsVaulting)
                {
                    seen.Slowest = Mathf.Min(seen.Slowest, (body.position.z - lastZ) / Dt);
                }
                lastZ = body.position.z;
                yield return null;
            }
            Assert.IsFalse(vaulting.IsVaulting, "the vault never finished");
        }

        /// <summary>Landed, the run has the body again and the clip fades out of it, leaving nothing held.</summary>
        private static IEnumerator TheClipRunsOut(PlayerVaulting vaulting)
        {
            var locomotion = vaulting.GetComponent<PlayerLocomotion>();
            Assert.IsTrue(vaulting.GetComponent<CharacterController>().enabled, "the controller was left off");
            Assert.IsTrue(vaulting.ClipIsOn, "the clip was cut off as the vault ended: its last strides are what joins it to the run");
            for (int i = 0; i < 60 && vaulting.ClipIsOn; i++)
            {
                yield return null;
            }
            Assert.IsFalse(vaulting.ClipIsOn, "the clip never ran out");
            Assert.AreEqual(0.0f, locomotion.BakedPoseWeight, 1e-4f, "the clip was left on the body");
            Assert.AreEqual(0.0f, locomotion.VaultHandWeight(true) + locomotion.VaultHandWeight(false) + locomotion.VaultFootWeight, 1e-4f,
                "a hand or a foot was left held where the obstacle was");
        }
#endif

        [UnityTest]
        public IEnumerator RunningAtAFenceGoesOverItOnOneHandWithTheLegsClearOfIt()
        {
#if UNITY_EDITOR
            const float top = 1.0f, far = 1.6f;
            Stage(top, far);
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            Transform body = vaulting.transform;
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the fence was not vaultable");
            Assert.IsTrue(vaulting.PlaysTheClip, "a fence a metre high is not vaulted with the body's own move");
            Assert.AreSame(VaultClip.Speed, vaulting.Clip, "a fence a metre high is not gone over on one hand");
            var seen = new Seen();
            yield return Run(vaulting, far, seen);
            Assert.Greater(seen.Planted, 4, "the hand was never down on the top");
            Assert.Less(seen.ContactOff, 0.08f, "the planted hand came off where it was put on the top, metres");
            Assert.Greater(seen.LowestOver, top + 0.04f, $"the {seen.Lowest} went through the fence, not over it: its height as it crossed, metres");
            Assert.Greater(seen.Slowest, 2.0f, "the body stopped or hung on its way over: its slowest pace, metres a second");
            Assert.Greater(body.position.z, far, "not on the far side of the fence");
            Assert.AreEqual(0.0f, body.position.y, 0.15f, "not on the ground");
            yield return TheClipRunsOut(vaulting);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator TheHandComesDownWhereThereIsATop()
        {
#if UNITY_EDITOR
            // A fence that ends just left of the body's line: the top is only there under the right hand.
            Stage(width: 2.0f);
            PlayerVaulting vaulting = Spawn(new Vector3(-0.8f, 0.05f, 0.2f));
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the fence's end was not vaultable");
            Assert.AreSame(VaultClip.Speed, vaulting.Clip);
            Assert.IsFalse(vaulting.ClipSideIsLeft, "the left hand was sent down past the end of the fence");
            Assert.AreEqual(1.0f + VaultClip.Speed.OverTop, vaulting.ClipContact.y, 0.02f);
            Assert.That(vaulting.ClipContact.x, Is.InRange(-1.0f, 1.0f), "the hand is not over the fence");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator SomethingLowIsClearedInTheRunsStrideWithNoHandOnIt()
        {
#if UNITY_EDITOR
            const float top = 0.55f, far = 1.6f;
            Stage(top, far);
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            Transform body = vaulting.transform;
            var locomotion = body.GetComponent<PlayerLocomotion>();
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the kerb was not vaultable");
            Assert.AreSame(VaultClip.Hurdle, vaulting.Clip, "a knee-high kerb is not hurdled");
            var seen = new Seen();
            float held = 0.0f;
            IEnumerator run = Run(vaulting, far, seen);
            while (run.MoveNext())
            {
                held = Mathf.Max(held, locomotion.VaultHandWeight(true) + locomotion.VaultHandWeight(false) + locomotion.VaultFootWeight);
                yield return run.Current;
            }
            Assert.AreEqual(0.0f, held, 1e-4f, "a hand or a foot was put down on a kerb");
            Assert.Greater(seen.LowestOver, top + 0.04f, $"the {seen.Lowest} went through the kerb, not over it: its height as it crossed, metres");
            Assert.Greater(seen.Slowest, 2.5f, "the body stopped or hung on its way over: its slowest pace, metres a second");
            Assert.Greater(body.position.z, far, "not on the far side of the kerb");
            Assert.AreEqual(0.0f, body.position.y, 0.15f, "not on the ground");
            yield return TheClipRunsOut(vaulting);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator BetweenTwoPostsTheBodyGoesStraightOverOnBothHandsWithItsLegsTucked()
        {
#if UNITY_EDITOR
            const float top = 1.0f, far = 1.6f;
            Stage(top, far);
            Box(new Vector3(-1.0f, 1.5f, (Near + far) * 0.5f), new Vector3(0.6f, 3.0f, 0.3f));
            Box(new Vector3(1.0f, 1.5f, (Near + far) * 0.5f), new Vector3(0.6f, 3.0f, 0.3f));
            Physics.SyncTransforms();
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            Transform body = vaulting.transform;
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the fence between the posts was not vaultable");
            Assert.AreSame(VaultClip.Kong, vaulting.Clip, "between two posts the legs were swung out to the side, or the body was not given its own move");
            var seen = new Seen();
            yield return Run(vaulting, far, seen, Body);
            Assert.Greater(seen.Planted, 4, "the hands were never down on the top");
            Assert.Greater(seen.OtherPlanted, 4, "only one hand was down on the top");
            Assert.Less(Mathf.Max(seen.ContactOff, seen.OtherOff), 0.08f, "a planted hand came off where it was put on the top, metres");
            Assert.Greater(seen.LowestOver, top + 0.04f, $"the {seen.Lowest} went through the fence, not over it: its height as it crossed, metres");
            Assert.Less(seen.WidestOver, 0.7f, $"the {seen.Widest} went through a post: how far out from the body's line it crossed, metres");
            Assert.Greater(seen.Slowest, 2.0f, "the body stopped or hung on its way over: its slowest pace, metres a second");
            Assert.Greater(body.position.z, far, "not on the far side of the fence");
            yield return TheClipRunsOut(vaulting);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ThroughAWindowTheBodyGoesOnBothHandsUnderTheLintelAndBetweenTheJambs()
        {
#if UNITY_EDITOR
            // A wall 0.3 m through with a window in it: the sill a metre up, 1.2 m wide, the lintel 1.9 m over the sill; the glass gone.
            const float sill = 1.0f, far = 1.7f, lintel = 2.9f, halfWidth = 0.6f;
            Time.captureFramerate = 60;
            float middle = (Near + far) * 0.5f, through = far - Near;
            Box(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(100.0f, 1.0f, 100.0f));
            Box(new Vector3(0.0f, sill * 0.5f, middle), new Vector3(12.0f, sill, through));
            Box(new Vector3(-halfWidth - 3.0f, 3.0f, middle), new Vector3(6.0f, 6.0f, through));
            Box(new Vector3(halfWidth + 3.0f, 3.0f, middle), new Vector3(6.0f, 6.0f, through));
            Box(new Vector3(0.0f, lintel + 1.5f, middle), new Vector3(12.0f, 3.0f, through));
            Physics.SyncTransforms();
            PlayerVaulting vaulting = Spawn(new Vector3(0.1f, 0.05f, 0.2f));
            Transform body = vaulting.transform;
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the window was not vaultable");
            Assert.AreSame(VaultClip.Kong, vaulting.Clip, "an open window is not gone through on both hands");
            var seen = new Seen();
            yield return Run(vaulting, far, seen, Body);
            Assert.Greater(seen.LowestOver, sill + 0.04f, $"the {seen.Lowest} went through the sill: its height as it crossed, metres");
            Assert.Less(seen.HighestOver, lintel - 0.3f, $"the {seen.Highest} went through the lintel: its height as it crossed, metres (the head is 0.35 m round its bone)");
            Assert.Less(seen.WidestOver, halfWidth - 0.05f, $"the {seen.Widest} went through a jamb: how far from the middle of the window it crossed, metres");
            Assert.Greater(body.position.z, far, "not in the room");
            yield return TheClipRunsOut(vaulting);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AWallAsHighAsTheChestIsGoneOverOnBothHands()
        {
#if UNITY_EDITOR
            const float top = 1.8f, far = 1.6f;
            Stage(top, far);
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            Transform body = vaulting.transform;
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the wall was not vaultable");
            Assert.AreSame(VaultClip.High, vaulting.Clip, "a wall over the chest is not gone over on both hands");
            var seen = new Seen();
            yield return Run(vaulting, far, seen);
            Assert.Greater(seen.Planted, 6, "the hand that stays was never down on the top");
            Assert.Greater(seen.OtherPlanted, 1, "the second hand was never down on the top");
            Assert.Less(Mathf.Max(seen.ContactOff, seen.OtherOff), 0.08f, "a planted hand came off where it was put on the top, metres");
            Assert.Greater(seen.LowestOver, top + 0.04f, $"the {seen.Lowest} went through the wall, not over it: its height as it crossed, metres");
            Assert.Greater(seen.Slowest, 1.5f, "the body stopped or hung on its way over: its slowest pace, metres a second");
            Assert.Greater(body.position.z, far, "not on the far side of the wall");
            Assert.AreEqual(0.0f, body.position.y, 0.15f, "not on the ground");
            yield return TheClipRunsOut(vaulting);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator SomethingTooDeepToClearIsCrossedByAFootOnItsTop()
        {
#if UNITY_EDITOR
            const float top = 1.0f, far = 2.7f;
            Stage(top, far);
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            Transform body = vaulting.transform;
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the block was not vaultable");
            Assert.AreSame(VaultClip.Step, vaulting.Clip, "a block 1.3 m deep is not stepped onto");
            Assert.AreEqual(top + VaultClip.Step.OverTop, vaulting.ClipContact.y, 0.02f, "the foot is not put down on the top");
            Assert.That(vaulting.ClipContact.z, Is.InRange(Near + 0.3f, far - 0.3f), "the foot is not put down in the middle of the top");
            var seen = new Seen();
            yield return Run(vaulting, far, seen);
            Assert.Greater(seen.Planted, 3, "the foot was never down on the top");
            Assert.Less(seen.ContactOff, 0.08f, "the planted foot slid from where it was put on the top, metres");
            Assert.Greater(seen.LowestOver, top + 0.04f, $"the {seen.Lowest} went through the block, not over it: its height as it crossed, metres");
            Assert.Greater(seen.Slowest, 2.0f, "the body stopped or hung on its way over: its slowest pace, metres a second");
            Assert.Greater(body.position.z, far, "not on the far side of the block");
            Assert.AreEqual(0.0f, body.position.y, 0.15f, "not on the ground");
            yield return TheClipRunsOut(vaulting);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator PastALongDropTheVaultEndsInTheAirBeyondTheFenceAndTheBodyFallsTheRest()
        {
#if UNITY_EDITOR
            // A fence along the edge of a terrace, the ground past it a metre and a half down.
            const float top = 1.0f, far = 1.6f, below = -1.5f;
            Stage(top, far, groundEndsAt: far);
            Box(new Vector3(0.0f, below - 0.5f, 25.0f), new Vector3(100.0f, 1.0f, 50.0f));
            Physics.SyncTransforms();
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            Transform body = vaulting.transform;
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the fence over the drop was not vaultable");
            Assert.AreSame(VaultClip.Speed, vaulting.Clip);
            Assert.IsTrue(vaulting.ClipEndsInTheAir, "a drop of a metre and a half is to be landed by the clip");
            var seen = new Seen();
            yield return Run(vaulting, far, seen);
            Assert.Greater(seen.LowestOver, top + 0.04f, $"the {seen.Lowest} went through the fence, not over it: its height as it crossed, metres");
            Assert.Greater(body.position.z, far + 0.3f, "let go over the fence, not past it");
            Assert.Greater(body.position.y, below + 1.0f, "the vault carried the body down the drop: it is to fall that");
            Assert.Less(vaulting.ClipSeconds, VaultClip.Speed.LandSeconds, "the clip was played to its landing in the air");
            yield return TheClipRunsOut(vaulting);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyPlaysTheSameVaultWithItsHandsOnTheSameSpots()
        {
#if UNITY_EDITOR
            // Over a fence (one hand) and over a chest-high wall (both, one let go before the other).
            foreach (float top in new[] { 1.0f, 1.8f })
            {
                const float far = 1.6f;
                Stage(top, far);
                PlayerVaulting owner = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
                PlayerVaulting copy = Spawn(new Vector3(3.0f, 0.05f, 0.2f));
                copy.GetComponent<CharacterController>().enabled = false;
                var said = new List<AbilityEvent>();
                var echoed = new List<AbilityEvent>();
                owner.Fired += said.Add;
                copy.Fired += echoed.Add;
                yield return null;
                yield return null;
                Assert.IsTrue(owner.TryStart(true, true, true, 7.5f, Dt), "setup: not vaultable");
                Assert.AreEqual(1, said.Count, "the vault was not said");
                Assert.AreEqual(PlayerVaulting.Id, owner.AbilityId);
                Assert.IsTrue(NetworkedAbilitySync.IsPlausible(said[0].Origin, said[0].Direction, said[0].A, said[0].B, said[0].N, owner.transform.position),
                    "what the vault says of itself would be thrown away off the wire");
                // The copy is moved as the network moves it: to where its owner is, 3 m along the obstacle so both can be seen.
                Vector3 aside = Vector3.right * 3.0f;
                AbilityEvent e = said[0];
                copy.PlayRemote(new AbilityEvent(e.Kind, e.Origin + aside, e.Direction, e.A, e.B, e.N));
                Assert.IsTrue(copy.ClipIsOn, "told of the vault, the copy does not play it");
                Assert.AreSame(owner.Clip, copy.Clip, "the copy plays another vault");
                Assert.IsFalse(copy.IsVaulting, "the copy took its body over the obstacle itself: where it goes comes with its transform");
                VaultClip clip = owner.Clip;
                Animator a = owner.GetComponentInChildren<Animator>(), b = copy.GetComponentInChildren<Animator>();
                HumanBodyBones stays = owner.ClipSideIsLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;
                HumanBodyBones second = owner.ClipSideIsLeft ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand;
                var compared = new[] { HumanBodyBones.Head, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.Hips };
                // The copy was told a frame after its owner began, so it shows what its owner showed a frame ago: each bone is compared, in
                // its body's own frame, with where the owner's was then.
                var ownerBefore = new Vector3[compared.Length];
                float apart = 0.0f, handOff = 0.0f, secondOff = 0.0f;
                bool wasPlanted = false;
                float shown = -1.0f;
                for (int i = 0; i < 300 && owner.IsVaulting; i++)
                {
                    for (int k = 0; k < compared.Length; k++)
                    {
                        if (shown > 0.1f)
                        {
                            apart = Mathf.Max(apart, Vector3.Distance(ownerBefore[k], copy.transform.InverseTransformPoint(b.GetBoneTransform(compared[k]).position)));
                        }
                        ownerBefore[k] = owner.transform.InverseTransformPoint(a.GetBoneTransform(compared[k]).position);
                    }
                    if (shown >= clip.PlantSeconds + 0.02f && shown <= clip.ReleaseSeconds - 0.02f)
                    {
                        wasPlanted = true;
                        handOff = Mathf.Max(handOff, Vector3.Distance(b.GetBoneTransform(stays).position, owner.ClipContact + aside));
                    }
                    if (clip.On == VaultClip.Contact.BothHands && shown >= clip.PlantSeconds + 0.02f && shown <= clip.LetGoSeconds - 0.02f)
                    {
                        secondOff = Mathf.Max(secondOff, Vector3.Distance(b.GetBoneTransform(second).position, owner.ClipOtherContact + aside));
                    }
                    owner.Tick(Dt);
                    shown = owner.ClipSeconds;
                    copy.transform.SetPositionAndRotation(owner.transform.position + aside, owner.transform.rotation);
                    yield return null;
                }
                Assert.IsTrue(wasPlanted);
                Assert.Less(apart, 0.06f, $"over a {top} m top the copy's body is not where its owner's is, metres");
                Assert.Less(handOff, 0.08f, "the copy's hand is not on the spot its owner's is on, metres");
                Assert.Less(secondOff, 0.08f, "the copy's second hand is not on the spot its owner's is on, metres");
                Assert.IsEmpty(echoed, "a copy shown a vault said so itself: it would go round the network for ever");
                for (int i = 0; i < 60 && copy.ClipIsOn; i++)
                {
                    yield return null;
                }
                Assert.IsFalse(copy.ClipIsOn, "the copy's clip never ran out");
                Assert.AreEqual(0.0f, copy.GetComponent<PlayerLocomotion>().BakedPoseWeight, 1e-4f, "the clip was left on the copy");
                TearDown();
                yield return null;
            }
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ALowOpeningIsStillDivedThroughOnThePath()
        {
#if UNITY_EDITOR
            // The same wall with a letterbox of a window: 1.2 m of opening over the sill, too low for any of the body's own moves.
            const float sill = 1.0f, far = 1.7f, lintel = 2.2f;
            Time.captureFramerate = 60;
            float middle = (Near + far) * 0.5f, through = far - Near;
            Box(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(100.0f, 1.0f, 100.0f));
            Box(new Vector3(0.0f, sill * 0.5f, middle), new Vector3(12.0f, sill, through));
            Box(new Vector3(0.0f, lintel + 1.5f, middle), new Vector3(12.0f, 3.0f, through));
            Physics.SyncTransforms();
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the low window was not vaultable");
            Assert.IsFalse(vaulting.PlaysTheClip, "a body's own move was played through an opening too low for it");
            Assert.IsFalse(vaulting.ClipIsOn);
            Assert.Greater(vaulting.Dive, 0.5f, "a low opening is not dived through");
            vaulting.Tick(Dt);
            Assert.Greater(vaulting.GetComponent<PlayerLocomotion>().LedgeHandsWeight, 0.0f, "the path-only vault's hands are not going for the top");
#else
            yield break;
#endif
        }
    }
}
