using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE VAULT AS THE BODY'S OWN MOVE (owner, 2026-11-19: the vaults "could use a lot of improvement"; 2026-12-06: "work on improving the
    /// vaulting"). The path-only vault leant a body over the obstacle with its hands on the top and its legs hanging. This is a clip made in
    /// Blender for this body (SourceArt/Vault): a run carried over a fence on one hand, the legs thrown over to the side, down on one foot and
    /// running on.
    ///
    /// The clip is made over a REFERENCE obstacle, with the body's steady travel taken out of it. The game carries the body itself, at a
    /// steady pace from where the vault starts to where it lands, and fits the clip to the real obstacle three ways:
    ///  * in TIME: the clip is over the middle of its obstacle at <see cref="OverSeconds"/>, and is played faster or slower either side of
    ///    that so the body is over the middle of the real one then (<see cref="Timing"/>);
    ///  * in HEIGHT: the body is carried higher by however much the real top is over the reference's while it is over it, and comes down to
    ///    wherever the ground past it is (<see cref="Height"/>);
    ///  * the HAND: put on the real top while the clip has it planted (PlayerLocomotion.SetVaultHand).
    ///
    /// What it does not fit is left to the path-only vault (<see cref="Fits"/>): a dive through a window, a top under the hips or over
    /// the chest, a thick one, a long drop past it.
    /// </summary>
    public static class VaultClip
    {
        public const string Resource = "Vault/VaultMotion";

        /// <summary>The left hand on the top, the legs over to the right.</summary>
        public const string LeftHand = "speed_l";

        public const string RightHand = "speed_r";

        // The clip's own numbers (SourceArt/Vault/vault_pose.py: REF_TOP, REF_AT, TRAVEL, SECONDS, HAND_X, ON_TOP, and its events).
        // VaultClipTests holds the events and the length against the exported file.

        /// <summary>How high the top the clip goes over is, metres over the ground it starts on.</summary>
        public const float ReferenceTop = 1.0f;

        /// <summary>How far the body travels in the clip, start to end, and how far along that the middle of its obstacle is, metres.</summary>
        public const float Travel = 2.45f;

        public const float ReferenceAt = 1.0f;

        public const float Seconds = 0.66f;

        /// <summary>The hand comes down this far to the side of the body's line, and its wrist is this far over the top, metres.</summary>
        public const float HandAside = 0.42f;

        public const float WristOverTop = 0.09f;

        /// <summary>The foot that takes off is still on the ground until here; the body starts to be carried up to a higher top from here.</summary>
        public const float PushSeconds = 0.10f;

        /// <summary>The hand is on the top from <see cref="PlantSeconds"/> to <see cref="ReleaseSeconds"/>.</summary>
        public const float PlantSeconds = 8.0f / 60.0f;

        public const float ReleaseSeconds = 19.0f / 60.0f;

        /// <summary>The foot comes down: the body is where it lands, and the run has it from here.</summary>
        public const float LandSeconds = 32.0f / 60.0f;

        /// <summary>The clip is over the middle of its obstacle.</summary>
        public const float OverSeconds = Seconds * ReferenceAt / Travel;

        /// <summary>How far the hips come down in the clip from over the top to the landing, metres: what a longer drop is timed against.</summary>
        private const float ClipFallMetres = 0.48f;

        // What the clip is used for.

        /// <summary>The top is between these, metres over the ground the vault starts on: lower and the hand has nothing to come down on, higher and one arm is not what gets a body over.</summary>
        public const float LowestTop = 0.7f;

        public const float HighestTop = 1.3f;

        /// <summary>The top is at most this far through, metres: the legs go over it in one swing.</summary>
        public const float ThickestTop = 0.9f;

        /// <summary>The ground past it is at most this far below where the vault starts, or above it, metres.</summary>
        public const float MostDrop = 1.0f;

        public const float MostStepUp = 0.3f;

        // How it is paced.

        /// <summary>The pace the body is carried over at, metres a second: a sprint slowed, never stopped.</summary>
        public const float PaceMetresPerSecond = 4.4f;

        /// <summary>Either side of the top the clip is played at most this many times its own speed, so a vault begun pressed against a fence is still seen.</summary>
        public const float FastestPlay = 1.5f;

        /// <summary>Whether the clip is the vault for this obstacle. <paramref name="drop"/> is how far below the start the landing is (negative: above it).</summary>
        public static bool Fits(float rise, float thickness, float drop, float dive)
        {
            return dive <= 0.0f && rise >= LowestTop && rise <= HighestTop && thickness <= ThickestTop && drop <= MostDrop && drop >= -MostStepUp;
        }

        /// <summary>How long the body takes to the middle of the top and from there to the landing, and where the clip is at each moment of it.</summary>
        public readonly struct Timing
        {
            public readonly float BeforeTheTop;

            public readonly float AfterTheTop;

            public Timing(float beforeTheTop, float afterTheTop)
            {
                BeforeTheTop = Mathf.Max(0.01f, beforeTheTop);
                AfterTheTop = Mathf.Max(0.01f, afterTheTop);
            }

            /// <summary>Start to landing, seconds.</summary>
            public float Seconds => BeforeTheTop + AfterTheTop;

            /// <summary>
            /// Where the clip is <paramref name="elapsed"/> seconds into the vault: at <see cref="OverSeconds"/> when the body is over the middle
            /// of the top, at <see cref="LandSeconds"/> as it lands, and at its own speed from there to its end.
            /// </summary>
            public float ClipSeconds(float elapsed)
            {
                if (elapsed <= BeforeTheTop)
                {
                    return OverSeconds * Mathf.Clamp01(elapsed / BeforeTheTop);
                }
                if (elapsed <= Seconds)
                {
                    return Mathf.Lerp(OverSeconds, LandSeconds, (elapsed - BeforeTheTop) / AfterTheTop);
                }
                return Mathf.Min(VaultClip.Seconds, LandSeconds + (elapsed - Seconds));
            }

            /// <summary>How far along its way (0 the start, 1 the landing) the body is: carried at one pace before the top and one after it.</summary>
            public float Along(float elapsed, float toTheTop, float pastTheTop)
            {
                float whole = Mathf.Max(0.001f, toTheTop + pastTheTop);
                if (elapsed <= BeforeTheTop)
                {
                    return toTheTop / whole * Mathf.Clamp01(elapsed / BeforeTheTop);
                }
                return (toTheTop + pastTheTop * Mathf.Clamp01((elapsed - BeforeTheTop) / AfterTheTop)) / whole;
            }
        }

        /// <summary>
        /// The timing for a vault with <paramref name="toTheTop"/> metres to go to the middle of the top and <paramref name="pastTheTop"/> from
        /// there to the landing, which is <paramref name="drop"/> metres below the start. Each part takes what the pace makes it, but never so
        /// little that the clip would flash past, and coming down, never less than a fall from that height takes.
        /// </summary>
        public static Timing TimingFor(float toTheTop, float pastTheTop, float drop)
        {
            float before = Mathf.Max(toTheTop / PaceMetresPerSecond, OverSeconds / FastestPlay);
            float fall = Mathf.Sqrt(1.0f + Mathf.Max(0.0f, drop) / ClipFallMetres);
            float after = Mathf.Max(pastTheTop / PaceMetresPerSecond, (LandSeconds - OverSeconds) / FastestPlay * fall);
            return new Timing(before, after);
        }

        /// <summary>
        /// How far over where the vault started the body is carried, with the clip at <paramref name="clipSeconds"/>: up by however much
        /// the real top (<paramref name="rise"/> over the start) is over the reference's while the body is over it (down, for a lower one:
        /// the clip's own hop is the reference's height), and down to the landing, <paramref name="drop"/> below the start, from the top on.
        /// </summary>
        public static float Height(float clipSeconds, float rise, float drop)
        {
            float over = Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(PushSeconds, OverSeconds, clipSeconds))
                - Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(ReleaseSeconds, LandSeconds, clipSeconds));
            float down = Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(OverSeconds, LandSeconds, clipSeconds));
            return (rise - ReferenceTop) * over - drop * down;
        }

        /// <summary>How much of the body the clip has: all of it once it has come in, and less and less from the landing to its end.</summary>
        public static float Weight(float elapsed, float clipSeconds, float blendInSeconds)
        {
            float coming = blendInSeconds > 0.0f ? Mathf.Clamp01(elapsed / blendInSeconds) : 1.0f;
            float going = 1.0f - Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(LandSeconds, Seconds, clipSeconds));
            return coming * going;
        }

        /// <summary>How firmly the hand is held on the top: on it from the plant to the release, reaching for it and leaving it over <paramref name="easeSeconds"/> either side.</summary>
        public static float HandOnTop(float clipSeconds, float easeSeconds = 0.05f)
        {
            if (clipSeconds < PlantSeconds)
            {
                return Mathf.Clamp01(1.0f - (PlantSeconds - clipSeconds) / easeSeconds);
            }
            return Mathf.Clamp01(1.0f - (clipSeconds - ReleaseSeconds) / easeSeconds);
        }

        public static BakedMotion Motion => BakedMotion.Load(Resource);
    }
}
