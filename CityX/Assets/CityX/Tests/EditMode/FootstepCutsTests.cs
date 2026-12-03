using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The footstep recordings cut into steps (Character.FootstepCuts; owner, 2026-12-03: footsteps timed with the feet): each hit of a recording is
    /// found, and no scuff between two of them; each step begins on its hit, with no silence before it, and is over before the next recorded one.
    /// </summary>
    public sealed class FootstepCutsTests
    {
        private const int Rate = 44100;
        private const int Channels = 2;

        /// <summary>A step's hit comes at most this long after the step begins, seconds: less than a frame.</summary>
        private const float HitWithin = 0.015f;

        /// <summary>Two channels of faint noise with bursts in it that start hard and die away, as a footstep does.</summary>
        private static float[] Recording(float seconds, params (float At, float Loudness)[] hits)
        {
            var random = new System.Random(5);
            var samples = new float[(int)(seconds * Rate) * Channels];
            for (int s = 0; s < samples.Length; s++)
            {
                float time = s / Channels / (float)Rate;
                float loudness = 0.003f;
                foreach ((float at, float loud) in hits)
                {
                    loudness += time >= at ? loud * Mathf.Exp((at - time) / 0.03f) : 0.0f;
                }
                samples[s] = loudness * (float)(random.NextDouble() * 2.0 - 1.0);
            }
            return samples;
        }

        private static float LoudestAt(float[] step, int channels, int rate)
        {
            int loudest = 0;
            for (int s = 1; s < step.Length; s++)
            {
                if (Mathf.Abs(step[s]) > Mathf.Abs(step[loudest]))
                {
                    loudest = s;
                }
            }
            return loudest / channels / (float)rate;
        }

        [Test]
        public void EveryHitIsFoundWhereItBeginsAndAScuffIsNotOne()
        {
            float[] samples = Recording(4.5f, (0.4f, 0.8f), (1.1f, 0.3f), (1.65f, 0.25f), (1.8f, 1.0f), (2.5f, 0.6f), (3.2f, 0.9f));
            List<int> hits = FootstepCuts.Hits(samples, Channels, Rate, 0.4f);
            float[] wanted = { 0.4f, 1.1f, 1.8f, 2.5f, 3.2f };   // (1.65 s is a scuff just before a step)
            Assert.AreEqual(wanted.Length, hits.Count, "the hits found: " + string.Join(", ", hits.ConvertAll(h => (h / (float)Rate).ToString("0.000"))));
            for (int i = 0; i < wanted.Length; i++)
            {
                float begins = hits[i] / (float)Rate;
                Assert.That(begins, Is.InRange(wanted[i] - 0.008f, wanted[i]), $"hit {i + 1}");
            }
        }

        [Test]
        public void AStepBeginsOnItsHitFadesOutAndStopsBeforeTheNext()
        {
            float[] samples = Recording(2.0f, (0.4f, 0.8f), (0.7f, 1.0f));
            List<int> hits = FootstepCuts.Hits(samples, Channels, Rate, 0.2f);
            Assert.AreEqual(2, hits.Count);
            float[] first = FootstepCuts.Cut(samples, Channels, Rate, hits[0], hits[1]);
            float[] last = FootstepCuts.Cut(samples, Channels, Rate, hits[1], samples.Length / Channels);
            Assert.AreEqual((hits[1] - hits[0]) * Channels, first.Length, "the first step runs into the second, or stops short of it");
            Assert.AreEqual(FootstepCuts.LongestSeconds, last.Length / Channels / (float)Rate, 0.001f, "the last step trails on");
            foreach (float[] step in new[] { first, last })
            {
                Assert.Less(LoudestAt(step, Channels, Rate), HitWithin, "the hit is late in its step");
                Assert.AreEqual(0.0f, step[0], 1e-6f, "the step begins with a click");
                Assert.AreEqual(0.0f, step[step.Length - 1], 1e-6f, "the step ends with a click");
            }
        }

        [Test]
        public void ThereAreNoStepsInSilence()
        {
            Assert.IsEmpty(FootstepCuts.Hits(new float[Rate * Channels], Channels, Rate, 0.2f));
            Assert.IsEmpty(FootstepCuts.Of(null, 0.2f));
        }

        /// <summary>
        /// The game's own two recordings. Played whole they began with 0.40 s (the walk) and 0.30 s (the run) of nothing and were at
        /// 88 and 213 steps a minute, whatever the feet did.
        /// </summary>
        [TestCase("walk_sound", PlayerAudio.WalkStepsApart, 10)]
        [TestCase("run_sound", PlayerAudio.RunStepsApart, 20)]
        public void TheGamesRecordingsAreCutIntoTheirSteps(string name, float leastApart, int atLeast)
        {
            var recording = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/CityX/Character/Audio/{name}.mp3");
            Assert.IsNotNull(recording, $"no {name}");
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, recording.loadType, $"{name} cannot be read any more: its steps are silent");
            AudioClip[] steps = FootstepCuts.Of(recording, leastApart);
            Assert.That(steps.Length, Is.InRange(atLeast, atLeast + 5), $"{name}'s steps");
            foreach (AudioClip step in steps)
            {
                var samples = new float[step.samples * step.channels];
                Assert.IsTrue(step.GetData(samples, 0), $"{step.name} could not be read");
                Assert.That(step.length, Is.InRange(leastApart, FootstepCuts.LongestSeconds + 0.001f), $"{step.name}'s length");
                Assert.Less(LoudestAt(samples, step.channels, step.frequency), HitWithin, $"{step.name} has a silence before its hit");
            }
            Assert.AreSame(steps, FootstepCuts.Of(recording, leastApart), "cut up again for every asking");
        }
    }
}
