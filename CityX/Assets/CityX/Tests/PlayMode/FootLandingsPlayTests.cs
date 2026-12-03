using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A FOOTSTEP IS HEARD AS ITS FOOT COMES DOWN (owner, 2026-12-03: "try to make the footstep sound effects better timed with when the foot hits
    /// the ground, do this with both running and walking"; docs/FOOT_IK.md), on the real Player.prefab on flat ground:
    ///
    ///  * walking and sprinting, every fall of a foot, read off the body as it is drawn, has one footstep, at most 50 ms from it, and nothing else has;
    ///  * standing, in the air and on landing there is none, and a stop ends them as the body comes to a stand;
    ///  * whichever way it goes, each foot comes down once a cycle of the legs, left and right in turn;
    ///  * a copy of another player's body, moved by the network, says its steps too, near and further off; off the screen it says none.
    /// </summary>
    public sealed class FootLandingsPlayTests
    {
        private const float Dt = 1.0f / 60.0f;

        /// <summary>A footstep is at most this many frames from its foot's fall: 50 ms.</summary>
        private const int Within = 3;

        /// <summary>A drawn sole this low is on the ground (the running body's lean tips a planted one up by as much as 4 cm), and one this high is off it, metres.</summary>
        private const float OnTheGround = 0.06f;

        private const float OffTheGround = 0.1f;

        /// <summary>A foot that bears the body is passed over by it at least this far, metres. The walk's feet brush the ground in mid-swing too, and go on with the body.</summary>
        private const float PassedOver = 0.2f;

        private GameObject _ground;
        private GameObject _player;
        private PlayerLocomotion _locomotion;
        private PlayerAudio _audio;
        private Animator _animator;
        private Transform[] _feet;

        /// <summary>The frames since <see cref="Build"/>, and in each: the feet said to have landed, the footsteps heard, whether the body was on the ground and how fast.</summary>
        private int _frame;
        private readonly List<(int Frame, int Foot)> _landed = new List<(int Frame, int Foot)>();
        private readonly List<int> _heard = new List<int>();
        private readonly List<bool> _grounded = new List<bool>();
        private readonly List<float> _speed = new List<float>();

        /// <summary>Each foot as it was drawn: the height of its sole over the ground, and how far its ankle was ahead of the body.</summary>
        private readonly List<float>[] _sole = { new List<float>(), new List<float>() };
        private readonly List<float>[] _ahead = { new List<float>(), new List<float>() };

        [TearDown]
        public void TearDown()
        {
            if (_player != null) Object.Destroy(_player);
            if (_ground != null) Object.Destroy(_ground);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        private void Build()
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            Physics.SyncTransforms();
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            _player = Object.Instantiate(prefab, new Vector3(0.0f, 0.05f, -50.0f), Quaternion.identity);
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerVitals>().InfiniteStamina = true;
            _locomotion = _player.GetComponent<PlayerLocomotion>();
            _audio = _player.GetComponent<PlayerAudio>();
            _animator = _player.GetComponentInChildren<Animator>();
            _feet = new[] { _animator.GetBoneTransform(HumanBodyBones.LeftFoot), _animator.GetBoneTransform(HumanBodyBones.RightFoot) };
            _frame = 0;
            _landed.Clear();
            _heard.Clear();
            _grounded.Clear();
            _speed.Clear();
            foreach (List<float> of in new[] { _sole[0], _sole[1], _ahead[0], _ahead[1] })
            {
                of.Clear();
            }
            _locomotion.FootLanded += foot => _landed.Add((_frame, foot));
#else
            Assert.Ignore("Player.prefab can only be loaded by path inside the editor.");
#endif
        }

        /// <summary>Frames of the player's own body, driven as PlayerInputReader drives it.</summary>
        private IEnumerator Go(LocomotionInput input, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                int heard = _audio.StepsSounded;
                _locomotion.Tick(input, Dt);
                _audio.UpdateFootsteps(_locomotion.CurrentSpeed > 0.01f, _locomotion.IsGrounded, _locomotion.IsSprinting);
                yield return null;
                for (; heard < _audio.StepsSounded; heard++)
                {
                    _heard.Add(_frame);
                }
                EndFrame();
            }
        }

        /// <summary>Frames of another player's body walking: what the network gives it is where it is and its Animator's values. It is never Ticked.</summary>
        private IEnumerator Carried(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                _player.transform.position += Vector3.forward * (_locomotion.WalkSpeed * Dt);
                _animator.SetBool("Grounded", true);
                _animator.SetFloat("Speed", _locomotion.WalkSpeed);
                _animator.SetFloat("MoveZ", _locomotion.WalkSpeed);
                yield return null;
                EndFrame();
            }
        }

        /// <summary>After the yield the body is still as the frame drew it: the Animator has not moved it on yet.</summary>
        private void EndFrame()
        {
            for (int i = 0; i < 2; i++)
            {
                FlatFeetPlayTests.HeelAndToe(_feet[i], out float heel, out float toe);
                _sole[i].Add(Mathf.Min(heel, toe));
                _ahead[i].Add(_feet[i].position.z - _player.transform.position.z);
            }
            _grounded.Add(_locomotion.IsGrounded);
            _speed.Add(_locomotion.CurrentSpeed);
            _frame++;
        }

        /// <summary>The frames in which a foot really came down, off the drawn body alone: its sole reaches the ground, and the body (going +z) then passes on over it.</summary>
        private List<(int Frame, int Foot)> Falls(int from, int to)
        {
            var falls = new List<(int Frame, int Foot)>();
            for (int foot = 0; foot < 2; foot++)
            {
                bool off = false;
                int touched = -1;
                for (int f = 0; f < _frame; f++)
                {
                    if (off && _sole[foot][f] < OnTheGround)
                    {
                        off = false;
                        touched = f;
                    }
                    else if (!off && _sole[foot][f] > OffTheGround)
                    {
                        off = true;
                        if (touched >= from && touched < to && _ahead[foot][touched] - _ahead[foot][f - 1] > PassedOver)
                        {
                            falls.Add((touched, foot));
                        }
                    }
                }
            }
            falls.Sort((a, b) => a.Frame.CompareTo(b.Frame));
            return falls;
        }

        private static string Named(List<(int Frame, int Foot)> steps) => string.Join(" ", steps.ConvertAll(s => (s.Foot == 0 ? "L" : "R") + s.Frame));

        private static void AssertInTurn(List<(int Frame, int Foot)> steps, string what)
        {
            for (int i = 1; i < steps.Count; i++)
            {
                Assert.AreNotEqual(steps[i - 1].Foot, steps[i].Foot, $"{what}: not left and right in turn at frame {steps[i].Frame}: {Named(steps)}");
            }
        }

        /// <summary>Over a stretch of a steady gait: as many footsteps as falls, each with its fall.</summary>
        private void AssertEachFallIsHeard(string gait, int from, int to)
        {
            List<(int Frame, int Foot)> falls = Falls(from, to);
            string what = $"{gait}, the feet came down at {Named(falls)}, were said to at {Named(_landed.FindAll(l => l.Frame >= from && l.Frame < to))} " +
                $"and were heard at {string.Join(" ", _heard.FindAll(f => f >= from && f < to))}";
            Assert.Greater(falls.Count, 6, "hardly a foot came down: " + what);
            AssertInTurn(falls, gait);
            int worst = 0;
            foreach ((int frame, int foot) in falls)
            {
                List<(int Frame, int Foot)> said = _landed.FindAll(l => l.Foot == foot && Mathf.Abs(l.Frame - frame) <= Within);
                Assert.AreEqual(1, said.Count, $"the fall at frame {frame}: {what}");
                Assert.AreEqual(1, _heard.FindAll(f => f == said[0].Frame).Count, $"the footstep of frame {frame}: {what}");
                worst = Mathf.Max(worst, Mathf.Abs(said[0].Frame - frame));
            }
            int heard = _heard.FindAll(f => f >= falls[0].Frame - Within && f <= falls[falls.Count - 1].Frame + Within).Count;
            Assert.AreEqual(falls.Count, heard, "not as many footsteps as falls: " + what);
            Debug.Log($"CityX footsteps: {gait}, {falls.Count} falls, each heard within {worst} frames of it");
        }

        [UnityTest]
        public IEnumerator WalkingThenSprintingEachFootIsHeardAsItComesDown()
        {
            Build();
            yield return Go(default, 30);
            int walks = _frame + 60;   // into its stride, the lean settled
            yield return Go(new LocomotionInput { Move = Vector2.up }, 260);
            int sprints = _frame + 60;
            yield return Go(new LocomotionInput { Move = Vector2.up, Sprint = true }, 260);
            AssertEachFallIsHeard("walking", walks, walks + 170);
            AssertEachFallIsHeard("sprinting", sprints, sprints + 170);
        }

        [UnityTest]
        public IEnumerator StandingInTheAirAndOnLandingThereAreNoFootsteps()
        {
            Build();
            yield return Go(default, 60);
            int stood = _frame;   // down from where it was put, in its idle
            yield return Go(default, 180);
            Assert.IsFalse(_landed.Exists(l => l.Frame >= stood), "a foot was said to come down under a body that only stands: " + Named(_landed));
            Assert.IsEmpty(_heard, "a body that only stands was heard");

            var sprint = new LocomotionInput { Move = Vector2.up, Sprint = true };
            yield return Go(sprint, 60);
            int jumps = _frame;
            yield return Go(new LocomotionInput { Move = Vector2.up, Sprint = true, Jump = true }, 1);
            yield return Go(sprint, 180);
            int leaves = _grounded.FindIndex(jumps, on => !on);
            Assert.GreaterOrEqual(leaves, 0, "it did not jump: nothing is tested");
            int lands = _grounded.FindIndex(leaves, on => on);
            Assert.Greater(lands, leaves + 10, "it was hardly in the air: nothing is tested");
            string what = $"off the ground at frame {leaves}, back on it at {lands}, heard at {string.Join(" ", _heard)}";
            Assert.IsFalse(_heard.Exists(f => f > leaves && f <= lands + 1), "a footstep in the air or from the landing itself: " + what);
            Assert.IsTrue(_heard.Exists(f => f > lands && f < lands + 45), "it ran on out of the landing unheard: " + what);
        }

        [UnityTest]
        public IEnumerator ComingToAStandTheLastFootstepIsAsTheBodyStops()
        {
            const int soonest = 5, latest = 9;   // frames: feet set down together are one footstep, and 0.15 s after the body none is left
            Build();
            int worst = int.MinValue;
            foreach (bool sprint in new[] { false, true })
            {
                for (int frames = 60; frames < 84; frames += 4)   // let go at another moment of the stride each time
                {
                    yield return Go(new LocomotionInput { Move = Vector2.up, Sprint = sprint }, frames);
                    int letGo = _frame;
                    yield return Go(default, 60);
                    int stands = _speed.FindIndex(letGo, speed => speed <= 0.01f);
                    string what = $"{(sprint ? "sprinting" : "walking")}, let go at frame {letGo}, stood at {stands}, heard at {string.Join(" ", _heard.FindAll(f => f > letGo - 40))}";
                    Assert.GreaterOrEqual(stands, 0, "it did not stop: " + what);
                    int last = _heard[_heard.Count - 1];
                    Assert.Greater(last, letGo - 30, "the last footstep was long before the stop: " + what);
                    Assert.LessOrEqual(last, stands + latest, "a footstep after the body had come to a stand: " + what);
                    worst = Mathf.Max(worst, last - stands);
                }
            }
            for (int i = 1; i < _heard.Count; i++)
            {
                Assert.GreaterOrEqual(_heard[i] - _heard[i - 1], soonest, $"two footsteps as one, at frame {_heard[i]}: {string.Join(" ", _heard)}");
            }
            Debug.Log($"CityX footsteps: stopping, the last is heard {worst} frames from the standstill at the latest");
        }

        [UnityTest]
        public IEnumerator WhicheverWayItGoesEachFootComesDownOnceACycle()
        {
            foreach ((string gait, Vector2 stick, bool sprint, bool crouch) in new[]
                { ("walking", Vector2.up, false, false), ("sprinting", Vector2.up, true, false), ("backing up", Vector2.down, false, false),
                  ("strafing left", Vector2.left, false, false), ("strafing right", Vector2.right, false, false), ("crouching", Vector2.up, false, true) })
            {
                Build();
                var input = new LocomotionInput { Move = stick, Sprint = sprint, Crouch = crouch };
                yield return Go(input, 90);
                int from = _frame;
                int layer = crouch ? _animator.GetLayerIndex(PlayerLocomotion.CrouchLayerName) : 0;
                float began = _animator.GetCurrentAnimatorStateInfo(layer).normalizedTime;
                yield return Go(input, 300);
                AssertOnceACycle(gait, from, _animator.GetCurrentAnimatorStateInfo(layer).normalizedTime - began);
                Assert.AreEqual(_landed.FindAll(l => l.Frame >= from).Count, _heard.FindAll(f => f >= from).Count, $"{gait}: not every foot that came down was heard");
                Object.Destroy(_player);
                Object.Destroy(_ground);
                yield return null;
            }
        }

        private void AssertOnceACycle(string what, int from, float cycles)
        {
            List<(int Frame, int Foot)> landed = _landed.FindAll(l => l.Frame >= from);
            string said = $"{what}: {cycles:0.0} cycles of the legs, and the feet came down at {Named(landed)}";
            Assert.Greater(cycles, 3.0f, "the legs hardly moved: " + said);
            AssertInTurn(landed, what);
            for (int foot = 0; foot < 2; foot++)
            {
                Assert.AreEqual(cycles, landed.FindAll(l => l.Foot == foot).Count, 1.0f, $"the {(foot == 0 ? "left" : "right")} foot, {said}");
            }
        }

        [UnityTest]
        public IEnumerator ACopySaysItsStepsNearAndFurtherOffAndNoneOffTheScreen()
        {
            Build();
            foreach (CrowdTier tier in new[] { CrowdTier.Full, CrowdTier.Light })
            {
                _locomotion.ShowAt(tier);
                yield return Carried(90);
                int from = _frame;
                float began = _animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                yield return Carried(180);
                AssertOnceACycle("a copy shown at " + tier, from, _animator.GetCurrentAnimatorStateInfo(0).normalizedTime - began);
            }
            _locomotion.ShowAt(CrowdTier.Unseen);
            int unseen = _frame;
            yield return Carried(90);
            Assert.IsFalse(_landed.Exists(l => l.Frame >= unseen), "a body off the screen, whose feet are not posed, was said to step");
            Assert.AreEqual(0, _audio.StepsSounded, "only the body that is played here is heard");
        }
    }
}
