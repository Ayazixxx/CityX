using UnityEngine;

namespace CityX.Character
{
    /// <summary>A blow caught on a lizard's tail, made in code (no sound asset): a dull slap on thick hide; and the deeper one, dropping, when it gives out.</summary>
    public static class TailSound
    {
        private const int Rate = 44100;

        private static AudioClip _struck, _gaveOut;

        public static AudioClip Struck => _struck != null ? _struck : (_struck = Thud("TailStruck", 0.16f, 150.0f, 90.0f, 34.0f, 0.5f, 3));

        public static AudioClip GaveOut => _gaveOut != null ? _gaveOut : (_gaveOut = Thud("TailGaveOut", 0.45f, 130.0f, 42.0f, 11.0f, 0.35f, 7));

        /// <summary>A tone falling from <paramref name="from"/> to <paramref name="to"/> hertz as it dies, with the slap of skin at its front.</summary>
        private static AudioClip Thud(string name, float seconds, float from, float to, float dies, float slap, int seed)
        {
            var samples = new float[(int)(Rate * seconds)];
            var random = new System.Random(seed);
            float turn = 0.0f, low = 0.0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                turn += 2.0f * Mathf.PI * Mathf.Lerp(from, to, t / seconds) / Rate;
                low += ((float)random.NextDouble() * 2.0f - 1.0f - low) * 0.3f;
                float end = Mathf.Clamp01((seconds - t) / 0.02f);
                samples[i] = Mathf.Clamp((Mathf.Sin(turn) * Mathf.Exp(-t * dies) + low * slap * 2.0f * Mathf.Exp(-t * 120.0f)) * 0.9f * end, -1.0f, 1.0f);
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
