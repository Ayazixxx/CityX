using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// Thin plastic snapping, made in code (no sound asset), as SwitchClick is: a sharp crack of noise, and a second, smaller tick as the
    /// piece lets go, gone in 90 ms.
    /// </summary>
    public static class SnapSound
    {
        private static AudioClip _clip;

        public static AudioClip Clip => _clip != null ? _clip : (_clip = Build());

        private static AudioClip Build()
        {
            const int rate = 44100;
            var samples = new float[rate * 9 / 100];
            var random = new System.Random(11);
            int second = rate * 3 / 100;
            for (int i = 0; i < samples.Length; i++)
            {
                float noise = (float)random.NextDouble() * 2.0f - 1.0f;
                float crack = Mathf.Exp(-i / (float)rate * 220.0f);
                float tick = i >= second ? Mathf.Exp(-(i - second) / (float)rate * 300.0f) * 0.45f : 0.0f;
                samples[i] = noise * (crack + tick) * 0.7f + Mathf.Sin(i * 2.0f * Mathf.PI * 3100.0f / rate) * crack * 0.3f;
            }
            AudioClip clip = AudioClip.Create("PlasticSnap", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
