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
    /// The vault that is the body's own move (VaultClip, PlayerVaulting.Clip.cs), on the real rig: over a fence on one hand with the legs
    /// clear of it, at a pace that never stops, the clip gone once the run has the body again; and another player's copy playing the same.
    /// The fence is 1 m high and 0.2 m through, its near face at z = 1.4.
    /// </summary>
    public sealed class VaultClipPlayTests
    {
        private const float Dt = 1.0f / 60.0f;
        private const float Top = 1.0f, Near = 1.4f, Far = 1.6f;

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

        private void Stage(float fenceWidth = 10.0f)
        {
            Time.captureFramerate = 60;   // the clip's last strides run in frame time
            Box(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(100.0f, 1.0f, 100.0f));
            Box(new Vector3(0.0f, Top * 0.5f, (Near + Far) * 0.5f), new Vector3(fenceWidth, Top, Far - Near));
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
#endif

        [UnityTest]
        public IEnumerator RunningAtAFenceGoesOverItOnOneHandWithTheLegsClearOfIt()
        {
#if UNITY_EDITOR
            Stage();
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            Transform body = vaulting.transform;
            var locomotion = body.GetComponent<PlayerLocomotion>();
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the fence was not vaultable");
            Assert.IsTrue(vaulting.PlaysTheClip, "a fence a metre high is not vaulted with the body's own move");
            Transform hand = TransformSearch.FindDeep(body, vaulting.ClipHandIsLeft ? "hand_l" : "hand_r");
            var legs = new List<Transform>();
            foreach (string bone in new[] { "hips", "thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r" })
            {
                legs.Add(TransformSearch.FindDeep(body, bone));
            }

            float shown = -1.0f, lastZ = body.position.z, slowest = float.MaxValue, handOff = 0.0f, lowestOver = float.MaxValue;
            string lowest = "";
            int planted = 0;
            for (int i = 0; i < 240 && vaulting.IsVaulting; i++)
            {
                // The bones are as last frame's LateUpdate left them: the clip as it was at `shown`.
                if (shown >= VaultClip.PlantSeconds + 0.02f && shown <= VaultClip.ReleaseSeconds - 0.02f)
                {
                    handOff = Mathf.Max(handOff, Vector3.Distance(hand.position, vaulting.ClipWrist));
                    planted++;
                }
                if (shown >= 0.0f)
                {
                    foreach (Transform bone in legs)
                    {
                        if (bone.position.z > Near && bone.position.z < Far && bone.position.y < lowestOver)
                        {
                            lowestOver = bone.position.y;
                            lowest = bone.name;
                        }
                    }
                }
                vaulting.Tick(Dt);
                shown = vaulting.ClipSeconds;
                if (vaulting.IsVaulting)
                {
                    slowest = Mathf.Min(slowest, (body.position.z - lastZ) / Dt);
                }
                lastZ = body.position.z;
                yield return null;
            }
            Assert.IsFalse(vaulting.IsVaulting, "the vault never finished");
            Assert.Greater(planted, 4, "the hand was never down on the top");
            Assert.Less(handOff, 0.08f, "the planted hand came off where it was put on the top, metres");
            Assert.Greater(lowestOver, Top + 0.04f, $"the {lowest} went through the fence, not over it: its height as it crossed, metres");
            Assert.Greater(slowest, 2.0f, "the body stopped or hung on its way over: its slowest pace, metres a second");
            Assert.IsTrue(body.GetComponent<CharacterController>().enabled, "the controller was left off");
            Assert.Greater(body.position.z, Far, "not on the far side of the fence");
            Assert.AreEqual(0.0f, body.position.y, 0.15f, "not on the ground");

            // Landed, the run has the body again and the clip fades out of it.
            Assert.IsTrue(vaulting.ClipIsOn, "the clip was cut off at the landing: its last strides are what joins it to the run");
            for (int i = 0; i < 60 && vaulting.ClipIsOn; i++)
            {
                yield return null;
            }
            Assert.IsFalse(vaulting.ClipIsOn, "the clip never ran out");
            Assert.AreEqual(0.0f, locomotion.BakedPoseWeight, 1e-4f, "the clip was left on the body");
            Assert.AreEqual(0.0f, locomotion.VaultHandWeight, 1e-4f, "the hand was left held where the fence was");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator TheHandComesDownWhereThereIsATopAndTheNextVaultUsesTheOther()
        {
#if UNITY_EDITOR
            // A fence that ends just left of the body's line: the top is only there under the right hand.
            Stage(fenceWidth: 2.0f);
            PlayerVaulting vaulting = Spawn(new Vector3(-0.8f, 0.05f, 0.2f));
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the fence's end was not vaultable");
            Assert.IsTrue(vaulting.PlaysTheClip);
            Assert.IsFalse(vaulting.ClipHandIsLeft, "the left hand was sent down past the end of the fence");
            Assert.AreEqual(Top + VaultClip.WristOverTop, vaulting.ClipWrist.y, 0.02f);
            Assert.That(vaulting.ClipWrist.x, Is.InRange(-1.0f, 1.0f), "the hand is not over the fence");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator BetweenTwoPostsThereIsNoRoomToSwingTheLegsOverSoTheBodyGoesThroughStraight()
        {
#if UNITY_EDITOR
            Stage();
            Box(new Vector3(-1.0f, 1.5f, (Near + Far) * 0.5f), new Vector3(0.6f, 3.0f, 0.3f));
            Box(new Vector3(1.0f, 1.5f, (Near + Far) * 0.5f), new Vector3(0.6f, 3.0f, 0.3f));
            Physics.SyncTransforms();
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the fence between the posts was not vaultable");
            Assert.IsFalse(vaulting.PlaysTheClip, "the legs were swung out through a post");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyPlaysTheSameVaultWithItsHandOnTheSameSpot()
        {
#if UNITY_EDITOR
            Stage();
            PlayerVaulting owner = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            PlayerVaulting copy = Spawn(new Vector3(3.0f, 0.05f, 0.2f));
            copy.GetComponent<CharacterController>().enabled = false;
            var said = new List<AbilityEvent>();
            var echoed = new List<AbilityEvent>();
            owner.Fired += said.Add;
            copy.Fired += echoed.Add;
            yield return null;
            yield return null;
            Assert.IsTrue(owner.TryStart(true, true, true, 7.5f, Dt), "setup: the fence was not vaultable");
            Assert.AreEqual(1, said.Count, "the vault was not said");
            Assert.AreEqual(PlayerVaulting.Id, owner.AbilityId);
            // The copy is moved as the network moves it: to where its owner is, 3 m along the fence so both can be seen.
            Vector3 aside = Vector3.right * 3.0f;
            AbilityEvent e = said[0];
            copy.PlayRemote(new AbilityEvent(e.Kind, e.Origin + aside, e.Direction, e.A, e.B, e.N));
            Assert.IsTrue(copy.ClipIsOn, "told of the vault, the copy does not play it");
            Assert.IsFalse(copy.IsVaulting, "the copy took its body over the fence itself: where it goes comes with its transform");
            Animator a = owner.GetComponentInChildren<Animator>(), b = copy.GetComponentInChildren<Animator>();
            HumanBodyBones planted = owner.ClipHandIsLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;
            HumanBodyBones free = owner.ClipHandIsLeft ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand;
            var compared = new[] { HumanBodyBones.Head, free, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
            // The copy was told a frame after its owner began, so it shows what its owner showed a frame ago: each bone is compared, in
            // its body's own frame, with where the owner's was then.
            var ownerBefore = new Vector3[compared.Length];
            float apart = 0.0f, handOff = 0.0f;
            bool wasPlanted = false;
            float shown = -1.0f;
            for (int i = 0; i < 240 && owner.IsVaulting; i++)
            {
                for (int k = 0; k < compared.Length; k++)
                {
                    if (shown > 0.1f)
                    {
                        apart = Mathf.Max(apart, Vector3.Distance(ownerBefore[k], copy.transform.InverseTransformPoint(b.GetBoneTransform(compared[k]).position)));
                    }
                    ownerBefore[k] = owner.transform.InverseTransformPoint(a.GetBoneTransform(compared[k]).position);
                }
                if (shown >= VaultClip.PlantSeconds + 0.02f && shown <= VaultClip.ReleaseSeconds - 0.02f)
                {
                    wasPlanted = true;
                    handOff = Mathf.Max(handOff, Vector3.Distance(b.GetBoneTransform(planted).position, owner.ClipWrist + aside));
                }
                owner.Tick(Dt);
                shown = owner.ClipSeconds;
                copy.transform.SetPositionAndRotation(owner.transform.position + aside, owner.transform.rotation);
                yield return null;
            }
            Assert.IsTrue(wasPlanted);
            Assert.Less(apart, 0.06f, "the copy's body is not where its owner's is, metres");
            Assert.Less(handOff, 0.08f, "the copy's hand is not on the spot its owner's is on, metres");
            Assert.IsEmpty(echoed, "a copy shown a vault said so itself: it would go round the network for ever");
            for (int i = 0; i < 60 && copy.ClipIsOn; i++)
            {
                yield return null;
            }
            Assert.IsFalse(copy.ClipIsOn, "the copy's clip never ran out");
            Assert.AreEqual(0.0f, copy.GetComponent<PlayerLocomotion>().BakedPoseWeight, 1e-4f, "the clip was left on the copy");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AHeadHighWallIsStillClimbedOverOnBothHands()
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            Box(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(100.0f, 1.0f, 100.0f));
            Box(new Vector3(0.0f, 0.9f, 1.5f), new Vector3(10.0f, 1.8f, 0.2f));
            Physics.SyncTransforms();
            PlayerVaulting vaulting = Spawn(new Vector3(0.0f, 0.05f, 0.2f));
            yield return null;
            yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, Dt), "setup: the wall was not vaultable");
            Assert.IsFalse(vaulting.PlaysTheClip, "a wall over the chest is not gone over on one hand");
            Assert.IsFalse(vaulting.ClipIsOn);
            vaulting.Tick(Dt);
            Assert.Greater(vaulting.GetComponent<PlayerLocomotion>().LedgeHandsWeight, 0.0f, "the path-only vault's hands are not going for the top");
#else
            yield break;
#endif
        }
    }
}
