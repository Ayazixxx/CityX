using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// When each foot comes down, on paper (Character.FootLandings; owner, 2026-12-03: "make the footstep sound effects better timed with when the
    /// foot hits the ground"): one landing for each fall of each foot, as it touches the ground, left and right in turn, at any frame rate and
    /// whichever way the body goes; none for a foot that only brushes the floor in mid-swing, for standing, or for coming down from the air.
    /// </summary>
    public sealed class FootLandingsTests
    {
        /// <summary>A landing is said at most this long before or after the sole touches, seconds.</summary>
        private const float Within = 0.05f;

        /// <summary>
        /// A made-up gait. A foot touches down out in front, goes straight back under the body while it is on the ground, then swings forward in an
        /// arc, a little past where it will touch, and is already coming back as it does (as a real one is).
        /// </summary>
        private sealed class Gait
        {
            private const float SwungAfter = 0.85f;

            /// <summary>Metres a second, seconds for both feet's steps, the share of them a foot is on the ground, and how high it swings.</summary>
            public float Speed, Cycle, OnGround, Lift;

            /// <summary>The sole comes right down to the floor in the middle of its swing, and up again.</summary>
            public bool Skims;

            public Vector2 Way = Vector2.up;

            /// <summary>The foot at a moment: the left one touches the ground at 0, the right half a cycle later. <paramref name="size"/>: the whole stride smaller.</summary>
            public FootLandings.Foot At(int foot, float time, float size = 1.0f)
            {
                float phase = Mathf.Repeat(time / Cycle + 0.5f * foot, 1.0f);
                float reach = 0.5f * Speed * OnGround * Cycle;
                float along = reach - Speed * phase * Cycle;
                float sole = 0.0f;
                if (phase >= OnGround)
                {
                    float swing = (phase - OnGround) / (1.0f - OnGround);
                    float left = Speed * (1.0f - swing) * (1.0f - OnGround) * Cycle;
                    float past = reach + Speed * (1.0f - SwungAfter) * (1.0f - OnGround) * Cycle;
                    along = swing < SwungAfter ? Mathf.SmoothStep(-reach, past, swing / SwungAfter) : reach + left;
                    sole = Lift * Mathf.Abs(Mathf.Sin(Mathf.PI * swing * (Skims ? 2.0f : 1.0f)));
                }
                var across = new Vector2(Way.y, -Way.x) * (foot == 0 ? -0.17f : 0.17f);
                return new FootLandings.Foot { Place = (Way * along + across) * size, Sole = sole * size };
            }
        }

        private static Gait Walk => new Gait { Speed = 4.0f, Cycle = 0.64f, OnGround = 0.55f, Lift = 0.15f };

        private static Gait Run => new Gait { Speed = 7.5f, Cycle = 0.44f, OnGround = 0.35f, Lift = 0.35f };

        private static readonly FootLandings.Foot LeftStood = new FootLandings.Foot { Place = new Vector2(-0.17f, 0.0f) };
        private static readonly FootLandings.Foot RightStood = new FootLandings.Foot { Place = new Vector2(0.17f, 0.0f) };

        private readonly List<float> _times = new List<float>();
        private readonly List<int> _feet = new List<int>();

        [SetUp]
        public void SetUp()
        {
            _times.Clear();
            _feet.Clear();
        }

        private void Show(FootLandings landings, float time, float deltaTime, in FootLandings.Foot left, in FootLandings.Foot right, Vector2 travel)
        {
            landings.Step(deltaTime, left, right, travel);
            for (int foot = 0; foot < 2; foot++)
            {
                if (landings.Landed(foot))
                {
                    _times.Add(time);
                    _feet.Add(foot);
                }
            }
        }

        private string Heard => string.Join(", ", _times.ConvertAll(t => t.ToString("0.000"))) + " (feet " + string.Join("", _feet) + ")";

        private void AssertInTurn(string what)
        {
            for (int i = 1; i < _feet.Count; i++)
            {
                Assert.AreNotEqual(_feet[i - 1], _feet[i], $"{what}: the same foot came down twice running at {_times[i]:0.000} s: {Heard}");
            }
        }

        /// <summary>Plays a gait with an uneven frame time and checks every fall of every foot after the first cycle: one landing each, when it touches.</summary>
        private void AssertEachFallIsOneLanding(Gait gait, float framesPerSecond, string what)
        {
            const float seconds = 6.0f;
            var landings = new FootLandings();
            var random = new System.Random(1);
            float time = 0.0f;
            while (time < seconds)
            {
                float deltaTime = (1.0f + 0.3f * (2.0f * (float)random.NextDouble() - 1.0f)) / framesPerSecond;
                time += deltaTime;
                Show(landings, time, deltaTime, gait.At(0, time), gait.At(1, time), gait.Way * gait.Speed);
            }
            AssertInTurn(what);
            float half = 0.5f * gait.Cycle;   // a foot touches every half cycle, the left one on the whole ones
            int lastFall = Mathf.FloorToInt((seconds - Within) / half);
            for (int fall = 2; fall <= lastFall; fall++)
            {
                int foot = fall % 2;
                int heard = 0;
                for (int i = 0; i < _times.Count; i++)
                {
                    heard += _feet[i] == foot && Mathf.Abs(_times[i] - fall * half) < Within ? 1 : 0;
                }
                Assert.AreEqual(1, heard, $"{what}: the {(foot == 0 ? "left" : "right")} foot touched at {fall * half:0.000} s: {Heard}");
            }
            int landed = _times.FindAll(t => t > 2 * half - Within && t < lastFall * half + Within).Count;
            Assert.AreEqual(lastFall - 1, landed, $"{what}: not as many landings as falls: {Heard}");
        }

        [TestCase(30.0f)]
        [TestCase(60.0f)]
        [TestCase(144.0f)]
        [TestCase(240.0f)]
        public void WalkingAndRunningEachFallOfAFootIsOneLandingAsItTouches(float framesPerSecond)
        {
            AssertEachFallIsOneLanding(Walk, framesPerSecond, "walking");
            SetUp();
            AssertEachFallIsOneLanding(Run, framesPerSecond, "running");
        }

        [TestCase(0.0f, -1.0f)]
        [TestCase(1.0f, 0.0f)]
        [TestCase(-1.0f, 0.0f)]
        [TestCase(0.6f, 0.8f)]
        public void WalkingBackSidewaysOrAtAnAngleIsTheSame(float x, float y)
        {
            Gait gait = Walk;
            gait.Way = new Vector2(x, y);
            AssertEachFallIsOneLanding(gait, 60.0f, $"going ({x}, {y})");
        }

        [Test]
        public void AFootThatBrushesTheFloorInMidSwingHasNotLandedYet()
        {
            var skimming = new Gait { Speed = 4.0f, Cycle = 0.64f, OnGround = 0.55f, Lift = 0.08f, Skims = true };
            AssertEachFallIsOneLanding(skimming, 60.0f, "skimming the floor");
        }

        [Test]
        public void AShuffleThatHardlyLiftsItsFeetIsHeardToo()
        {
            var shuffle = new Gait { Speed = 2.5f, Cycle = 0.7f, OnGround = 0.6f, Lift = 0.03f };
            Assert.Less(shuffle.Lift, FootLandings.DownBelow, "its feet are lifted: nothing is tested");
            AssertEachFallIsOneLanding(shuffle, 60.0f, "shuffling");
        }

        [Test]
        public void StandingTheSwayAndAShiftOfTheWeightAreNoSteps()
        {
            const float deltaTime = 1.0f / 60.0f;
            var landings = new FootLandings();
            for (float time = 0.0f; time < 10.0f; time += deltaTime)
            {
                float sway = Mathf.Sin(time * 1.5f);
                FootLandings.Foot left = LeftStood, right = RightStood;
                left.Place += new Vector2(0.01f, 0.02f) * sway;
                right.Place += new Vector2(0.01f, 0.02f) * sway;
                left.Sole = 0.005f * (1.0f + sway);
                // Every second the right foot is picked up and put down again a hand's breadth on, then a hand's breadth back.
                float shift = Mathf.Clamp01(Mathf.Repeat(time, 1.0f) * 2.0f);
                right.Place.y += 0.08f * (Mathf.FloorToInt(time) % 2 == 0 ? shift : 1.0f - shift);
                right.Sole = 0.07f * Mathf.Sin(Mathf.PI * shift);
                Show(landings, time, deltaTime, left, right, Vector2.zero);
            }
            Assert.IsEmpty(_times, "a step was heard from a body that only stood: " + Heard);
        }

        [TestCase(30.0f)]
        [TestCase(60.0f)]
        [TestCase(144.0f)]
        public void SettingOffTheFirstFootDownIsTheFirstHeardAndTheLastAsTheBodyStands(float framesPerSecond)
        {
            const float setOff = 0.5f, letGo = 3.0f, braking = 20.0f;
            Gait gait = Walk;
            for (int start = 0; start < 8; start++)
            {
                SetUp();
                var landings = new FootLandings();
                float deltaTime = 1.0f / framesPerSecond;
                float speed = 0.0f;
                for (float time = deltaTime; time < 5.0f; time += deltaTime)
                {
                    speed = time > letGo ? Mathf.Max(0.0f, speed - braking * deltaTime) : time > setOff ? Mathf.Min(gait.Speed, speed + 14.0f * deltaTime) : 0.0f;
                    float size = speed / gait.Speed;   // as the blend of a walk and the idle is
                    float phase = time + start * gait.Cycle / 8.0f;
                    FootLandings.Foot left = gait.At(0, phase, size), right = gait.At(1, phase, size);
                    float laidFlat = 0.06f * Mathf.Clamp01(1.0f - speed / FootLandings.StandsBelow);   // how much higher the soles of a body that stands are read
                    left.Sole += laidFlat;
                    right.Sole += laidFlat;
                    Show(landings, time, deltaTime, left, right, Vector2.up * speed);
                }
                AssertInTurn("setting off and stopping");
                Assert.Greater(_times.Count, 6, "hardly a step was heard: " + Heard);
                Assert.That(_times[0], Is.InRange(setOff, setOff + 0.6f), "the first step: " + Heard);
                Assert.Less(_times[_times.Count - 1], letGo + gait.Speed / braking + Within, "a step was heard after the body had come to a stand: " + Heard);
            }
        }

        [Test]
        public void ComingDownFromTheAirIsNoStepAndTheNextOneIs()
        {
            const float deltaTime = 1.0f / 60.0f;
            var landings = new FootLandings();
            for (float time = 0.0f; time < 0.2f; time += deltaTime)
            {
                Show(landings, time, deltaTime, LeftStood, RightStood, Vector2.zero);
            }
            landings.Reset();
            // It lands on bent legs, both soles still a hand off the ground, and stands.
            for (float time = 0.2f; time < 1.0f; time += deltaTime)
            {
                FootLandings.Foot left = LeftStood, right = RightStood;
                left.Sole = right.Sole = Mathf.Max(0.0f, 0.1f - 2.0f * (time - 0.2f));
                left.Place.y = right.Place.y = left.Sole;
                Show(landings, time, deltaTime, left, right, Vector2.zero);
            }
            Assert.IsEmpty(_times, "the landing was heard as a step: " + Heard);

            // And it runs on out of a landing, at whatever moment of the stride that came.
            Gait gait = Run;
            for (int start = 0; start < 16; start++)
            {
                SetUp();
                landings.Reset();
                float from = start * gait.Cycle / 16.0f;
                for (float time = deltaTime; time < 0.6f; time += deltaTime)
                {
                    Show(landings, time, deltaTime, gait.At(0, from + time), gait.At(1, from + time), Vector2.up * gait.Speed);
                }
                AssertInTurn("running on out of a landing");
                Assert.That(_times[0], Is.InRange(0.08f, 0.5f * gait.Cycle + 0.15f), "the first step out of a landing: " + Heard);
            }
        }

        [Test]
        public void AJumpsLegsHangingBelowTheBodyAreNotTakenForTheFloorOfTheRunAfter()
        {
            const float deltaTime = 1.0f / 60.0f;
            var landings = new FootLandings();
            Gait gait = Run;
            float time = 0.0f;
            for (; time < 2.0f; time += deltaTime)
            {
                Show(landings, time, deltaTime, gait.At(0, time), gait.At(1, time), Vector2.up * gait.Speed);
            }
            // A jump (nothing is watched in the air), and as it lands, the blend out of it with both legs still hanging a quarter of a metre down.
            SetUp();
            landings.Reset();
            float landed = time;
            for (; time < landed + 0.15f; time += deltaTime)
            {
                FootLandings.Foot left = LeftStood, right = RightStood;
                left.Sole = right.Sole = -0.25f;
                Show(landings, time, deltaTime, left, right, Vector2.up * gait.Speed);
            }
            float ranOn = time;
            for (; time < ranOn + 1.0f; time += deltaTime)
            {
                Show(landings, time, deltaTime, gait.At(0, time), gait.At(1, time), Vector2.up * gait.Speed);
            }
            Assert.IsNotEmpty(_times, "the run out of the landing was not heard");
            Assert.Less(_times[0], ranOn + 0.5f * gait.Cycle + 0.15f, "the run out of the landing was heard late: " + Heard);
        }

        [Test]
        public void TheFeetJumpingToAnotherGaitIsNoStep()
        {
            const float deltaTime = 1.0f / 60.0f;
            Gait gait = Walk;
            for (int at = 0; at < 32; at++)
            {
                SetUp();
                var landings = new FootLandings();
                float turns = 2.0f + at * gait.Cycle / 32.0f;
                for (float time = deltaTime; time < 4.0f; time += deltaTime)
                {
                    gait.Way = time < turns ? Vector2.up : Vector2.right;   // the Animator shown another of the four ways in one frame (OrientationWarp)
                    Show(landings, time, deltaTime, gait.At(0, time), gait.At(1, time), gait.Way * gait.Speed);
                }
                AssertInTurn($"turned at {turns:0.00} s");
            }
        }

        [Test]
        public void FeetReadOffSomethingElseAreNotComparedWithTheLast()
        {
            const float deltaTime = 1.0f / 60.0f;
            var landings = new FootLandings();
            FootLandings.Foot left = LeftStood;
            left.Sole = 0.02f;   // just clear of the floor, as a jump forward has to be to look like a swing
            landings.Step(deltaTime, left, RightStood, Vector2.zero);
            landings.Step(deltaTime, left, RightStood, Vector2.zero);
            left.Place.y += 0.4f;
            landings.Step(deltaTime, left, RightStood, Vector2.zero, carriesOn: false);
            Assert.IsFalse(landings.Landed(0), "the jump was a step");
            landings.Step(deltaTime, left, RightStood, Vector2.zero);
            Assert.IsFalse(landings.Landed(0), "the jump was a step a frame later");

            left.Place.y += 0.4f;
            landings.Step(deltaTime, left, RightStood, Vector2.zero);
            landings.Step(deltaTime, left, RightStood, Vector2.zero);
            Assert.IsTrue(landings.Landed(0), "a foot really taken as far was no step: nothing is tested");
        }

        [Test]
        public void WatchingTheFeetMakesNoGarbage()
        {
            const float deltaTime = 1.0f / 60.0f;
            Gait gait = Walk;
            var landings = new FootLandings();
            int steps = 0;
            for (int i = 0; i < 100; i++) landings.Step(deltaTime, gait.At(0, i * deltaTime), gait.At(1, i * deltaTime), Vector2.up * 4.0f);   // warmed up (the JIT's own first-call work)
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 100; i < 1000; i++)
            {
                landings.Step(deltaTime, gait.At(0, i * deltaTime), gait.At(1, i * deltaTime), Vector2.up * 4.0f);
                steps += (landings.Landed(0) ? 1 : 0) + (landings.Landed(1) ? 1 : 0);
            }
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, allocated, $"watching the feet allocated {allocated} bytes over 900 frames");
            Assert.Greater(steps, 30, "hardly a step was heard: nothing is tested");
        }
    }
}
