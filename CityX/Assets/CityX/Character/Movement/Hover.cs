using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// HOW A BODY WITH NO LEGS GOES ABOUT (a Phantom's tail: SpeciesTraits.HasLegs; owner, 2026-12-18: "get rid of the running animation and
    /// footsteps make it float"): it hangs a hand's breadth over where its feet would stand and rises and sinks slowly; it leans on into its
    /// speed as it swoops along, the faster the further; and its arms trail behind it, and drift out of step while it hangs still. Pure:
    /// PlayerLocomotion.Hover.cs puts it on the body. Every number is mine.
    /// </summary>
    public static class Hover
    {
        /// <summary>How high it hangs over where its feet would stand, metres, how far it rises and sinks about that, and how long one rise and fall takes, seconds.</summary>
        public const float LiftMetres = 0.12f;
        public const float BobMetres = 0.045f;
        public const float BobSeconds = 3.2f;

        /// <summary>How far it leans into its speed at a sprint, degrees: on top of the lean every body has into its starts and its turns (BodyLean).</summary>
        public const float LeanDegrees = 9.0f;

        /// <summary>
        /// How far its arms trail behind it at a sprint, degrees (ahead of it, going backward); how far they drift either way while it hangs,
        /// over how long, the right a third of a drift behind the left; and how long its speed takes to come through to them, seconds.
        /// </summary>
        public const float ArmTrailDegrees = 14.0f;
        public const float ArmDriftDegrees = 4.0f;
        public const float ArmDriftSeconds = 3.7f;
        public const float EaseSeconds = 0.25f;

        /// <summary>How high the body hangs at <paramref name="time"/>, metres over where its feet would stand.</summary>
        public static float Height(float time) => LiftMetres + BobMetres * Mathf.Sin(time * (2.0f * Mathf.PI / BobSeconds));

        /// <summary>How far it leans into its travel going at <paramref name="speed"/>, degrees.</summary>
        public static float Lean(float speed, float sprintSpeed) => LeanDegrees * Mathf.Clamp01(speed / sprintSpeed);

        /// <summary>How far an arm is swung back, degrees (forward, below 0): <paramref name="forward"/> is the body's speed along its own facing, m/s.</summary>
        public static float Arm(float forward, float sprintSpeed, float time, bool right)
        {
            float drift = time * (2.0f * Mathf.PI / ArmDriftSeconds) + (right ? 2.0f * Mathf.PI / 3.0f : 0.0f);
            return ArmTrailDegrees * Mathf.Clamp(forward / sprintSpeed, -1.0f, 1.0f) + ArmDriftDegrees * Mathf.Sin(drift);
        }
    }
}
