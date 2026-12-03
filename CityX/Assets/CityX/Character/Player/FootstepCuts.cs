using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE STEPS OF A RECORDED WALK, CUT APART (docs/FOOT_IK.md, "a footstep is heard as its foot comes down"): a footstep recording is seconds of
    /// somebody's walk at a pace of its own, which nothing can keep in step with the body's feet. Each hit in it becomes a short clip that begins
    /// on the hit, as loud as it was recorded, to be played as a foot comes down.
    ///
    /// The hits are found by their loudness, not listed: where an mp3's first sample lands differs between decoders by more than a step's attack.
    /// The recording has to be imported Decompress On Load, the only kind whose samples can be read.
    /// </summary>
    public static class FootstepCuts
    {
        /// <summary>A hit quieter than this share of the loudest is the recording fading out.</summary>
        public const float QuietestShare = 0.18f;

        /// <summary>A step is cut off at the next recorded one, or after this long, its last <see cref="FadeSeconds"/> faded out.</summary>
        public const float LongestSeconds = 0.45f;

        public const float FadeSeconds = 0.1f;

        /// <summary>Loudness is measured over blocks this long; a step begins one block before its hit, faded in over it.</summary>
        private const float BlockSeconds = 0.002f;

        /// <summary>A hit begins where it first passes this share of its own loudness, at most so many blocks before the loudest.</summary>
        private const float AttackShare = 0.1f;

        private const int MostAttackBlocks = 6;

        /// <summary>A recording with nothing in it louder than this has no steps.</summary>
        private const float Silence = 1e-4f;

        private static readonly Dictionary<AudioClip, AudioClip[]> Known = new Dictionary<AudioClip, AudioClip[]>();

        private static readonly AudioClip[] None = new AudioClip[0];

        /// <summary>
        /// The steps of a recording in the order they were walked, none less than <paramref name="leastApart"/> seconds after another (a
        /// scuff between two steps is not one). Cut once and kept: the first asking reads the whole recording, a few hundredths of a second.
        /// </summary>
        public static AudioClip[] Of(AudioClip recording, float leastApart)
        {
            if (recording == null)
            {
                return None;
            }
            if (!Known.TryGetValue(recording, out AudioClip[] steps) || (steps.Length > 0 && steps[0] == null))
            {
                steps = CutUp(recording, leastApart);
                Known[recording] = steps;
            }
            return steps;
        }

        private static AudioClip[] CutUp(AudioClip recording, float leastApart)
        {
            var samples = new float[recording.samples * recording.channels];
            if (!recording.LoadAudioData() || !recording.GetData(samples, 0))
            {
                Debug.LogWarning($"CityX footsteps: {recording.name} cannot be read (is it still imported as Decompress On Load?): its steps are silent");
                return None;
            }
            int channels = recording.channels;
            int rate = recording.frequency;
            List<int> hits = Hits(samples, channels, rate, leastApart);
            var steps = new AudioClip[hits.Count];
            for (int i = 0; i < steps.Length; i++)
            {
                int next = i + 1 < hits.Count ? hits[i + 1] : recording.samples;
                float[] step = Cut(samples, channels, rate, hits[i], next);
                steps[i] = AudioClip.Create($"{recording.name} step {i + 1}", step.Length / channels, channels, rate, false);
                steps[i].SetData(step, 0);
            }
            recording.UnloadAudioData();   // never played whole
            return steps;
        }

        /// <summary>
        /// Where each step begins in a recording's samples (its channels side by side), counted in frames, in order: a hair before its hit.
        /// The loudest moment first, then the loudest that is not within <paramref name="leastApart"/> seconds of one already found, and so on.
        /// </summary>
        public static List<int> Hits(float[] samples, int channels, int rate, float leastApart)
        {
            int block = Mathf.Max(1, (int)(rate * BlockSeconds));
            var loud = new float[samples.Length / channels / block];
            float loudest = 0.0f;
            for (int b = 0; b < loud.Length; b++)
            {
                float sum = 0.0f;
                int end = (b + 1) * block * channels;
                for (int s = b * block * channels; s < end; s++)
                {
                    sum += samples[s] * samples[s];
                }
                loud[b] = Mathf.Sqrt(sum / (block * channels));
                loudest = Mathf.Max(loudest, loud[b]);
            }
            var hits = new List<int>();
            if (loudest < Silence)
            {
                return hits;
            }
            var taken = new bool[loud.Length];
            int apart = Mathf.RoundToInt(leastApart / BlockSeconds);
            while (true)
            {
                int hit = -1;
                for (int b = 0; b < loud.Length; b++)
                {
                    if (!taken[b] && (hit < 0 || loud[b] > loud[hit]))
                    {
                        hit = b;
                    }
                }
                if (hit < 0 || loud[hit] < QuietestShare * loudest)
                {
                    break;
                }
                for (int b = Mathf.Max(0, hit - apart); b <= Mathf.Min(loud.Length - 1, hit + apart); b++)
                {
                    taken[b] = true;
                }
                int start = hit;
                while (start > 0 && hit - start < MostAttackBlocks && loud[start - 1] > AttackShare * loud[hit])
                {
                    start--;
                }
                hits.Add(Mathf.Max(0, start - 1) * block);
            }
            hits.Sort();
            return hits;
        }

        /// <summary>One step's samples: from its <paramref name="start"/> up to the <paramref name="next"/> one's (both in frames), faded at both ends.</summary>
        public static float[] Cut(float[] samples, int channels, int rate, int start, int next)
        {
            int frames = Mathf.Min(next - start, (int)(rate * LongestSeconds));
            int fadeIn = Mathf.Max(1, (int)(rate * BlockSeconds));
            int fadeOut = Mathf.Max(1, Mathf.Min((int)(rate * FadeSeconds), frames / 2));
            var step = new float[frames * channels];
            for (int f = 0; f < frames; f++)
            {
                float gain = Mathf.Min(1.0f, Mathf.Min((float)f / fadeIn, (float)(frames - 1 - f) / fadeOut));
                for (int c = 0; c < channels; c++)
                {
                    step[f * channels + c] = samples[(start + f) * channels + c] * gain;
                }
            }
            return step;
        }
    }
}
