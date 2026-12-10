using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>The lava staff's sound, made in code: the low roar of a thick pour, bubbling, with the crackle of it spitting; a seamless two seconds that loop while it pours.</summary>
    public static class LavaSounds
    {
        private const int SampleRate = 44100;
        private const float Seconds = 2.0f;
        private static AudioClip _pour;

        public static AudioClip Pour => _pour != null ? _pour : (_pour = MakePour());

        /// <summary>
        /// Noise through a heavy low filter (the roar), swelling and sinking on slow waves that close on the loop (the bubbling), and short
        /// bright ticks scattered through it (the spitting); the last tenth cross-faded into the first.
        /// </summary>
        private static AudioClip MakePour()
        {
            int samples = Mathf.RoundToInt(SampleRate * Seconds);
            var data = new float[samples];
            var noise = new System.Random(77);
            float low = 0.0f, lower = 0.0f, lowered = 0.0f, spit = 0.0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float raw = (float)noise.NextDouble() * 2.0f - 1.0f;
                // Whole numbers of waves in the clip, so the bubbling has no seam either.
                float bubble = 1.0f + 0.3f * Mathf.Sin(2.0f * Mathf.PI * 5.0f * t) + 0.2f * Mathf.Sin(2.0f * Mathf.PI * 13.0f * t + 1.0f);
                low += (raw - low) * 0.02f;
                lower += (low - lower) * 0.05f;
                lowered += (raw - lowered) * 0.5f;
                if (noise.NextDouble() < 18.0 / SampleRate)
                {
                    spit = 1.0f;
                }
                spit *= 0.995f;
                float crackle = (raw - lowered) * spit * 0.35f;
                data[i] = Mathf.Clamp(lower * 9.0f * bubble + low * 1.2f + crackle, -1.0f, 1.0f);
            }
            int fade = samples / 10;
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[samples - fade + i] = Mathf.Lerp(data[samples - fade + i], data[i], t);
            }
            AudioClip clip = AudioClip.Create("LavaPour", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
