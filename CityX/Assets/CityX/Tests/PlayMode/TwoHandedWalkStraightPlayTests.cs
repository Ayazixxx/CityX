using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE TWO-HANDED WALK GOES STRAIGHT, IN THE PLAIN WALK'S TIME (owner, 2026-11-27: "fix the walking animation while holding two handed melee ...
    /// it doesnt feel timed properly and it looks like he is stepping angled to the left. make it so he walks straight"). On the real body, walking
    /// with the baseball bat and with nothing in hand: the hips stay over the body's middle, the feet step as far to either side of it, the legs do
    /// not slant across it, a step takes as long and the ground is covered as fast, as in the plain walk.
    /// </summary>
    public sealed class TwoHandedWalkStraightPlayTests
    {
        private const float Dt = 1.0f / 60.0f;

        private GameObject _ground;
        private GameObject _player;
        private GameObject _weapon;

        [TearDown]
        public void TearDown()
        {
            if (_player != null) Object.Destroy(_player);
            if (_weapon != null) Object.Destroy(_weapon);
            if (_ground != null) Object.Destroy(_ground);
        }

        private struct Walk
        {
            /// <summary>Where the hips and each foot are to the body's right of its middle, on average, metres.</summary>
            public float Hips, LeftFoot, RightFoot;

            /// <summary>Which way the feet travel while they swing forward, degrees to the right of straight ahead, on average.</summary>
            public float StepHeading;

            /// <summary>Seconds a whole stride takes (from the left foot passing under the body to its passing under it again).</summary>
            public float Cycle;

            /// <summary>The pace over the ground, m/s.</summary>
            public float Pace;
        }

#if UNITY_EDITOR
        private IEnumerator WalkFor(bool bat, System.Action<Walk> done)
        {
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, -150.0f), Quaternion.identity);
            _player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = _player.GetComponent<PlayerLocomotion>();
            Animator animator = _player.GetComponentInChildren<Animator>();
            if (bat)
            {
                _weapon = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/BaseballBat.prefab"), new Vector3(10.0f, 1.0f, 10.0f), Quaternion.identity);
                _weapon.GetComponent<SwordWeapon>().OnEquip(_player, CityX.Items.ItemInstanceData.None);
            }
            var input = new LocomotionInput { Move = Vector2.up, SwordEquipped = bat };
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot), right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Transform body = _player.transform;

            var walk = new Walk();
            int samples = 0, swinging = 0;
            var leftFalls = new List<float>();
            Vector3 lastLeft = Vector3.zero, lastRight = Vector3.zero;
            bool leftWasRising = false;
            float startedAt = 0.0f;
            for (float t = 0.0f; t < 6.0f; t += Dt)
            {
                locomotion.Tick(input, Dt);
                yield return null;
                Vector3 l = body.InverseTransformPoint(left.position), r = body.InverseTransformPoint(right.position);
                if (t >= 1.5f)
                {
                    if (samples == 0)
                    {
                        startedAt = body.position.z;
                    }
                    walk.Hips += body.InverseTransformPoint(hips.position).x;
                    walk.LeftFoot += l.x;
                    walk.RightFoot += r.x;
                    samples++;
                    // A foot swinging forward (going ahead in the body's frame): which way it goes.
                    foreach ((Vector3 now, Vector3 before) in new[] { (l, lastLeft), (r, lastRight) })
                    {
                        Vector3 moved = now - before;
                        if (moved.z > 0.02f)
                        {
                            walk.StepHeading += Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg;
                            swinging++;
                        }
                    }
                    // Once a stride the left foot passes back under the body.
                    bool ahead = l.z > 0.0f;
                    if (leftWasRising && !ahead)
                    {
                        leftFalls.Add(t);
                    }
                    leftWasRising = ahead;
                }
                lastLeft = l;
                lastRight = r;
            }
            if (bat)
            {
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("SwordLocomotion"), "the bat is not walked with the two-handed walk");
            }
            walk.Hips /= samples;
            walk.LeftFoot /= samples;
            walk.RightFoot /= samples;
            walk.StepHeading /= Mathf.Max(swinging, 1);
            walk.Cycle = leftFalls.Count > 1 ? (leftFalls[leftFalls.Count - 1] - leftFalls[0]) / (leftFalls.Count - 1) : 0.0f;
            walk.Pace = (body.position.z - startedAt) / 4.5f;
            done(walk);
            Object.Destroy(_player);
            if (_weapon != null) Object.Destroy(_weapon);
            Object.Destroy(_ground);
            yield return null;
        }
#endif

        [UnityTest]
        public IEnumerator WithATwoHandedWeaponTheBodyWalksStraightAndInStepWithThePlainWalk()
        {
#if UNITY_EDITOR
            Walk plain = default, twoHanded = default;
            yield return WalkFor(false, w => plain = w);
            yield return WalkFor(true, w => twoHanded = w);
            Debug.Log($"CityX walk (+ right): plain hips {plain.Hips * 100.0f:0.0} cm, feet {plain.LeftFoot * 100.0f:0.0} / {plain.RightFoot * 100.0f:0.0} cm, steps head {plain.StepHeading:0.0} deg, " +
                      $"cycle {plain.Cycle:0.00} s; two-handed hips {twoHanded.Hips * 100.0f:0.0} cm, feet {twoHanded.LeftFoot * 100.0f:0.0} / {twoHanded.RightFoot * 100.0f:0.0} cm, " +
                      $"steps head {twoHanded.StepHeading:0.0} deg, cycle {twoHanded.Cycle:0.00} s; pace {plain.Pace:0.00} and {twoHanded.Pace:0.00} m/s");
            // Carrying a weapon costs no pace (owner, 2026-11-27: "thats not a fun game mechanic, having carrying a weapon be a punishment on your speed").
            Assert.AreEqual(plain.Pace, twoHanded.Pace, plain.Pace * 0.01f, "the body walks slower (or faster) for carrying a two-handed weapon");
            Assert.AreEqual(plain.Hips, twoHanded.Hips, 0.02f, "the hips are off to one side in the two-handed walk");
            Assert.AreEqual(plain.LeftFoot, twoHanded.LeftFoot, 0.03f, "the left foot steps to one side in the two-handed walk");
            Assert.AreEqual(plain.RightFoot, twoHanded.RightFoot, 0.03f, "the right foot steps to one side in the two-handed walk");
            Assert.AreEqual(plain.StepHeading, twoHanded.StepHeading, 2.0f, "the feet step at an angle in the two-handed walk");
            Assert.AreEqual(plain.Cycle, twoHanded.Cycle, plain.Cycle * 0.05f, "the two-handed walk does not step in the plain walk's time");
#else
            yield break;
#endif
        }
    }
}
