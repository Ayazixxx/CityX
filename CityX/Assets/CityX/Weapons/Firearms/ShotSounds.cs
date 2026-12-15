using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// The sounds a shot makes away from the gun, made in code as the reload's are (FirearmEffects.Synthesise): a bullet smacking into a
    /// wall, one going past the listener's head, a laser's shot leaving and landing.
    /// </summary>
    public static class ShotSounds
    {
        /// <summary>A shot passing within this of the player's head is heard going by, metres.</summary>
        public const float NearMissMetres = 2.6f;

        /// <summary>Not one that began or ended this near: the gun beside the ear and the bullet that hit have their own sounds.</summary>
        private const float ClearOfEndsMetres = 2.0f;

        /// <summary>How far up the body its head is.</summary>
        private const float HeadShare = 0.85f;

        private static AudioClip _smack;
        private static AudioClip _pass;
        private static AudioClip _sizzle;
        private static AudioSource _passing;

        /// <summary>How many shots have been heard going past (for tests).</summary>
        public static int NearMisses { get; private set; }

        /// <summary>A bullet into something hard: a snap, with a short dull knock under it.</summary>
        public static AudioClip Smack => _smack != null ? _smack : (_smack = FirearmEffects.Synthesise("shot-smack", 0.14f, (t, noise) =>
            noise * Mathf.Exp(-t * 110.0f) * 0.9f + Mathf.Sin(2.0f * Mathf.PI * (310.0f - 600.0f * t) * t) * Mathf.Exp(-t * 48.0f) * 0.7f));

        /// <summary>A bullet going by: the crack as it passes, then its hiss falling away.</summary>
        public static AudioClip Pass => _pass != null ? _pass : (_pass = FirearmEffects.Synthesise("shot-pass", 0.26f, (t, noise) =>
            noise * Mathf.Exp(-t * 160.0f) + (noise * 0.35f + Mathf.Sin(2.0f * Mathf.PI * (2600.0f - 4200.0f * t) * t) * 0.22f) * Mathf.Exp(-t * 17.0f)));

        /// <summary>A laser's shot landing: a hiss with a falling whine in it.</summary>
        public static AudioClip Sizzle => _sizzle != null ? _sizzle : (_sizzle = FirearmEffects.Synthesise("shot-sizzle", 0.2f, (t, noise) =>
            noise * 0.45f * Mathf.Exp(-t * 26.0f) + Mathf.Sin(2.0f * Mathf.PI * (1500.0f - 3000.0f * t) * t) * Mathf.Exp(-t * 34.0f) * 0.45f));

        /// <summary>A voice out in the world, quieter with the distance, heard to <paramref name="metres"/>.</summary>
        public static AudioSource WorldVoice(Transform parent, string name, float metres)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            AudioSource voice = go.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1.0f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 2.0f;
            voice.maxDistance = metres;
            return voice;
        }

        /// <summary>
        /// Somebody else's shot went from <paramref name="from"/> to <paramref name="to"/>: if it passed close by this player's head they hear
        /// it, from where it passed, so being shot at and missed says so, and from which side.
        /// </summary>
        public static void PassedBy(Vector3 from, Vector3 to)
        {
            ThirdPersonCamera camera = ThirdPersonCamera.Local;
            if (camera == null || camera.Target == null)
            {
                return;
            }
            var body = camera.Target.GetComponent<PlayerLocomotion>();
            Vector3 head = camera.Target.position + Vector3.up * ((body != null ? body.WorldHeight : 2.6f) * HeadShare);
            if (!PassesNear(from, to, head, out Vector3 nearest))
            {
                return;
            }
            NearMisses++;
            if (_passing == null)
            {
                _passing = WorldVoice(null, "ShotPassing", 12.0f);
            }
            _passing.transform.position = nearest;
            _passing.pitch = Random.Range(0.9f, 1.15f);
            _passing.PlayOneShot(Pass, 0.8f);
        }

        /// <summary>Whether a shot goes past a head without starting or ending by it, and where it is nearest.</summary>
        public static bool PassesNear(Vector3 from, Vector3 to, Vector3 head, out Vector3 nearest)
        {
            Vector3 path = to - from;
            float length = path.magnitude;
            nearest = from;
            if (length < ClearOfEndsMetres * 2.0f)
            {
                return false;
            }
            float along = Vector3.Dot(head - from, path / length);
            nearest = from + path / length * Mathf.Clamp(along, 0.0f, length);
            return along > ClearOfEndsMetres && along < length - ClearOfEndsMetres && Vector3.Distance(nearest, head) <= NearMissMetres;
        }
    }
}
