using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// The sword wave's sounds, made in code (no audio files to ship), as IceShardSounds are: the wave leaving the blade (the ring of the
    /// blade's edge, a rush of air tearing open and a low swell under it) and its burst where the world stops it (a deep thump and a crackle
    /// dying away). Built once, on first use.
    /// </summary>
    public static class SwordWaveSounds
    {
        private const int SampleRate = 44100;
        private static AudioClip _cast;
        private static AudioClip _burst;

        public static AudioClip Cast => _cast != null ? _cast : (_cast = MakeCast());

        public static AudioClip Burst => _burst != null ? _burst : (_burst = MakeBurst());

        /// <summary>Half a second: a bright tone sweeping down as it rings out, noise opening up and closing over it, a low swell beneath.</summary>
        private static AudioClip MakeCast()
        {
            int samples = (int)(0.55f * SampleRate);
            var data = new float[samples];
            var noise = new System.Random(23);
            float ringPhase = 0.0f, lowPhase = 0.0f, rush = 0.0f, last = 0.0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float raw = (float)noise.NextDouble() * 2.0f - 1.0f;

                // The blade's edge: a tone falling from high as it fades.
                ringPhase += 2.0f * Mathf.PI * Mathf.Lerp(3400.0f, 1500.0f, Mathf.Clamp01(t / 0.3f)) / SampleRate;
                float ring = Mathf.Sin(ringPhase) * Mathf.Exp(-t * 11.0f) * Mathf.Clamp01(t / 0.004f);

                // The air tearing open: noise whose filter opens fast and closes slowly.
                float open = Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 6.0f);
                rush += (raw - rush) * Mathf.Lerp(0.05f, 0.5f, open);
                float tear = (rush + (raw - last) * 0.25f) * open;
                last = raw;

                // The weight of it.
                lowPhase += 2.0f * Mathf.PI * Mathf.Lerp(120.0f, 55.0f, Mathf.Clamp01(t / 0.4f)) / SampleRate;
                float swell = Mathf.Sin(lowPhase) * Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-t * 7.0f);

                data[i] = Mathf.Clamp(ring * 0.3f + tear * 0.9f + swell * 0.6f, -1.0f, 1.0f);
            }
            return MakeClip("SwordWaveCast", data);
        }

        /// <summary>Most of a second: a low tone dropping away under a burst of noise, and crackles scattered through its tail.</summary>
        private static AudioClip MakeBurst()
        {
            int samples = (int)(0.8f * SampleRate);
            var data = new float[samples];
            var noise = new System.Random(31);
            float lowPhase = 0.0f, body = 0.0f, lowered = 0.0f, spit = 0.0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float raw = (float)noise.NextDouble() * 2.0f - 1.0f;
                lowPhase += 2.0f * Mathf.PI * Mathf.Lerp(95.0f, 38.0f, Mathf.Clamp01(t / 0.35f)) / SampleRate;
                float thump = Mathf.Sin(lowPhase) * Mathf.Exp(-t * 6.0f);
                body += (raw - body) * 0.18f;
                float blast = body * Mathf.Exp(-t * 9.0f);
                lowered += (raw - lowered) * 0.5f;
                if (noise.NextDouble() < 40.0 / SampleRate)
                {
                    spit = 1.0f;
                }
                spit *= 0.99f;
                float crackle = (raw - lowered) * spit * Mathf.Exp(-t * 4.0f) * 0.3f;
                data[i] = Mathf.Clamp((thump * 0.9f + blast * 1.1f + crackle) * Mathf.Clamp01(t / 0.002f), -1.0f, 1.0f);
            }
            return MakeClip("SwordWaveBurst", data);
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
