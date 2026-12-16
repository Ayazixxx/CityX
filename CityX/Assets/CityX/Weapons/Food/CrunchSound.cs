using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// Plastic between the teeth, made in code (no sound asset), as SnapSound is: a bite, the crack of it giving way and a crackle after; and a chew, a few
    /// small dull cracks close together.
    /// </summary>
    public static class CrunchSound
    {
        private const int Rate = 44100;

        private static AudioClip _bite, _chew;

        public static AudioClip Bite => _bite != null ? _bite : (_bite = Crackle("PlasticBite", 0.24f, 14, 190.0f, 0.9f, 5));

        public static AudioClip Chew => _chew != null ? _chew : (_chew = Crackle("PlasticChew", 0.16f, 7, 260.0f, 0.45f, 9));

        /// <summary><paramref name="cracks"/> little cracks of noise, the first the loudest, the rest anywhere in <paramref name="seconds"/> and fainter the later.</summary>
        private static AudioClip Crackle(string name, float seconds, int cracks, float dies, float loud, int seed)
        {
            var samples = new float[(int)(Rate * seconds)];
            var random = new System.Random(seed);
            for (int c = 0; c < cracks; c++)
            {
                float at = c == 0 ? 0.0f : (float)random.NextDouble() * 0.75f;
                float strength = loud * (c == 0 ? 1.0f : 0.55f * (1.0f - at));
                float pitch = 900.0f + 2600.0f * (float)random.NextDouble();
                float low = 0.0f;
                for (int i = (int)(at * samples.Length); i < samples.Length; i++)
                {
                    float t = i / (float)Rate - at * seconds;
                    float noise = (float)random.NextDouble() * 2.0f - 1.0f;
                    low += (noise - low) * 0.35f;   // heard from inside a mouth: the hiss taken off it
                    samples[i] += (low + Mathf.Sin(t * 2.0f * Mathf.PI * pitch) * 0.25f) * Mathf.Exp(-t * dies) * strength;
                }
            }
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = Mathf.Clamp(samples[i], -1.0f, 1.0f);
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
