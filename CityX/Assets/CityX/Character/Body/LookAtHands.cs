using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The body looking at both sides of its hands, a full-body clip made in Blender from the owner's own recording (SourceArt/LookAtHands,
    /// docs/LOOK_AT_HANDS.md; owner, 2026-11-27: "this is meant to play after you finish drawing your character so lets just have it play
    /// when you select hair for now. its just a man looking at both sides of his hands"). It bows its head as the forearms come up, looks
    /// at the backs of its hands, turns them over and looks at the palms, lets them down and lifts its chin. It starts and ends standing
    /// as the idle stands, and is eased onto the idle and off it at its two ends (<see cref="Weight"/>). CreatorLife plays it.
    /// </summary>
    public static class LookAtHands
    {
        public const string Resource = "Creator/LookAtHandsMotion";

        public const string Segment = "look_at_hands";

        /// <summary>How long the idle takes to give way to the clip at its start, and to take the body back at its end, seconds: the clip stands still through both.</summary>
        public const float EaseSeconds = 0.3f;

        public static BakedMotion Motion => BakedMotion.Load(Resource);

        /// <summary>How long it runs, seconds.</summary>
        public static float Seconds
        {
            get
            {
                BakedMotion motion = Motion;
                return motion != null && motion.HasSegment(Segment) ? motion.SegmentSeconds(Segment) : 0.0f;
            }
        }

        /// <summary>How much of the body the clip has <paramref name="seconds"/> into it, 0 to 1.</summary>
        public static float Weight(float seconds)
        {
            return Mathf.SmoothStep(0.0f, 1.0f, seconds / EaseSeconds) * Mathf.SmoothStep(0.0f, 1.0f, (Seconds - seconds) / EaseSeconds);
        }
    }
}
