using System;
using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// How far in the past another player's body is shown (docs/MULTIPLAYER_MOVEMENT.md): as little as the line allows, measured from how unevenly
    /// its movement arrives, not from how long the line takes. It grows at once and shrinks slowly, and a body played back with it keeps its pace.
    /// </summary>
    public sealed class PlaybackDelayTests
    {
        private const float Frame = 1.0f / 60.0f;
        private const double EvenTrip = 0.03;

        /// <summary>
        /// A body moving for <paramref name="seconds"/>, told sixty times a second, the moment of each time <paramref name="trip"/> seconds on its way
        /// (a time below nothing: lost), its owner's clock <paramref name="clockAhead"/> of this one's. The delay after each frame here.
        /// </summary>
        private static List<float> Move(PlaybackDelay delay, float seconds, Func<double, double> trip, double clockAhead = 0.0)
        {
            List<(double arrives, double time)> arrivals = Arrivals(seconds, trip, clockAhead);
            var delays = new List<float>();
            double newest = double.NegativeInfinity;
            int next = 0;
            for (double now = 0.0; now < seconds; now += Frame)
            {
                for (; next < arrivals.Count && arrivals[next].arrives <= now; next++)
                {
                    newest = Math.Max(newest, arrivals[next].time);
                }
                if (next > 0)
                {
                    delay.Tick(newest, true, Frame);
                }
                delays.Add(delay.Seconds);
            }
            return delays;
        }

        private static List<(double arrives, double time)> Arrivals(float seconds, Func<double, double> trip, double clockAhead = 0.0)
        {
            var arrivals = new List<(double arrives, double time)>();
            for (double time = 0.0; time < seconds; time += Frame)
            {
                double takes = trip(time);
                if (takes >= 0.0)
                {
                    arrivals.Add((time + takes, time + clockAhead));
                }
            }
            arrivals.Sort((a, b) => a.arrives.CompareTo(b.arrives));
            return arrivals;
        }

        /// <summary>A line that hangs at <paramref name="from"/> for <paramref name="seconds"/> and then delivers everything at once.</summary>
        private static Func<double, double> Hanging(double from, double seconds) =>
            time => EvenTrip + (time >= from && time < from + seconds ? from + seconds - time : 0.0);

        private static float At(List<float> delays, double seconds) => delays[(int)Math.Round(seconds / Frame)];

        [Test]
        public void OnACleanLineItComesDownToTheShortest()
        {
            List<float> delays = Move(new PlaybackDelay(), 8.0f, _ => EvenTrip);
            Assert.AreEqual(BodyMotionPlayback.DelaySeconds, At(delays, 0.0), 1e-4f, "it does not start at what suits most lines");
            Assert.AreEqual(PlaybackDelay.ShortestSeconds, delays[delays.Count - 1], 1e-4f, "a clean line is not given the shortest delay");
        }

        [Test]
        public void ALineThatHangsGrowsItAtOnceAndItComesBackSlowly()
        {
            List<float> delays = Move(new PlaybackDelay(), 45.0f, Hanging(10.0, 0.15));
            Assert.AreEqual(PlaybackDelay.ShortestSeconds, At(delays, 9.9), 1e-4f, "setup: the line was not clean before");
            float after = At(delays, 10.2);
            Assert.Greater(after, 0.15f, "a fifth of a second after the line hung the delay has not grown to meet it");
            Assert.Greater(At(delays, 11.2), after - 0.02f, "it shrank at once: the next hitch finds it unready");
            Assert.AreEqual(PlaybackDelay.ShortestSeconds, delays[delays.Count - 1], 1e-4f, "half a minute of a clean line has not brought it back down");
        }

        [Test]
        public void ItNeverGrowsPastTheLongest()
        {
            float most = 0.0f;
            foreach (float delay in Move(new PlaybackDelay(), 20.0f, Hanging(10.0, 0.45)))
            {
                most = Mathf.Max(most, delay);
            }
            Assert.AreEqual(PlaybackDelay.LongestSeconds, most, 1e-4f, "a line hanging for nearly half a second is given the longest delay, and no more");
        }

        [Test]
        public void HowLongTheLineTakesAndWhatTheOwnersClockSaysDoNotMatter()
        {
            List<float> delays = Move(new PlaybackDelay(), 8.0f, _ => 0.23, -5000.0);
            Assert.AreEqual(PlaybackDelay.ShortestSeconds, delays[delays.Count - 1], 1e-4f, "a long line that is even needs no more room than a short one");
        }

        [Test]
        public void ABodyStandingStillTeachesItNothing()
        {
            var delay = new PlaybackDelay();
            double now = 0.0, newest = 0.0;
            void Go(int frames, bool moving, int toldEvery)
            {
                for (int i = 0; i < frames; i++)
                {
                    now += Frame;
                    if (i % toldEvery == 0)
                    {
                        newest = now;
                    }
                    delay.Tick(newest, moving, Frame);
                }
            }
            Go(480, true, 1);
            Assert.AreEqual(PlaybackDelay.ShortestSeconds, delay.Seconds, 1e-4f, "setup: a clean line");
            Go(240, false, 12);   // told five times a second: each word is a fifth of a second old before the next
            Go(120, true, 1);
            Assert.AreEqual(PlaybackDelay.ShortestSeconds, delay.Seconds, 1e-4f, "the seldom words of a body standing still were taken for a bad line");
        }

        [Test]
        public void AHitchOnThisMachineIsNoBadLine()
        {
            var delay = new PlaybackDelay();
            double newest = 0.0;
            for (int i = 0; i < 1200; i++)
            {
                newest += i == 600 ? 2.0 : Frame;   // this machine hung for two seconds, of which its own clock counted a frame
                delay.Tick(newest, true, Frame);
            }
            Assert.AreEqual(PlaybackDelay.ShortestSeconds, delay.Seconds, 1e-4f, "everything coming earlier than it used to was taken for a bad line");
        }

        [Test]
        public void AWalkOverABadLineKeepsItsPace()
        {
            // 150 ms and up to 80 more, one in twenty lost (docs/MULTIPLAYER_MOVEMENT.md).
            var random = new System.Random(7);
            List<(double arrives, double time)> arrivals = Arrivals(30.0f, _ =>
            {
                bool lost = random.NextDouble() < 0.05;
                double takes = 0.15 + random.NextDouble() * 0.04 + random.NextDouble() * 0.04;
                return lost ? -1.0 : takes;
            });
            var playback = new BodyMotionPlayback();
            var delay = new PlaybackDelay();
            const float Speed = 4.0f;
            int next = 0, frames = 0, stalls = 0, lurches = 0;
            float was = 0.0f, most = 0.0f;
            for (double now = 0.0; now < 30.0; now += Frame)
            {
                for (; next < arrivals.Count && arrivals[next].arrives <= now; next++)
                {
                    double time = arrivals[next].time;
                    playback.Add(new BodyMoment { Time = time, Position = new Vector3((float)(time * Speed), 0.0f, 0.0f), Rotation = Quaternion.identity, Scale = Vector3.one });
                }
                if (!playback.HasAny)
                {
                    continue;
                }
                delay.Tick(playback.NewestTime, playback.IsMoving, Frame);
                playback.Delay = delay.Seconds;
                float x = playback.Advance(Frame).Position.x;
                if (now > 2.0)
                {
                    float pace = (x - was) / (Frame * Speed);
                    Assert.GreaterOrEqual(pace, 0.0f, $"at {now:F2} s the body was moved back");
                    frames++;
                    stalls += pace < 0.5f ? 1 : 0;
                    lurches += pace > 1.5f ? 1 : 0;
                    most = Mathf.Max(most, delay.Seconds);
                }
                was = x;
            }
            Assert.Greater(frames, 1600, "setup: the walk was not played");
            Assert.AreEqual(0, lurches, "the body lurched");
            Assert.LessOrEqual(stalls, 3, $"the body stalled in {stalls} of {frames} frames");
            Assert.Less(most, 0.2f, "a line this bad was given more room than it needs");
        }
    }
}
