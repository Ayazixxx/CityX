using System.Collections.Generic;

namespace CityX.Character
{
    /// <summary>
    /// WHEN A CLIP'S FEET ARE DOWN: a clip made in Blender names the moments each foot leaves the ground and comes down on it again
    /// (<see cref="LiftEvent"/>, <see cref="PlantEvent"/>, the side's letter after them: SourceArt/Bat/bat_pose.py's footfalls), so the game can
    /// keep a foot that is down where it came down (PlantedFoot). A foot is down from the clip's start until its first lift.
    /// </summary>
    public sealed class ClipFootfalls
    {
        public const string LiftEvent = "lift_";
        public const string PlantEvent = "plant_";

        private static readonly Dictionary<BakedMotion, Dictionary<string, ClipFootfalls>> Known = new Dictionary<BakedMotion, Dictionary<string, ClipFootfalls>>();

        private readonly List<KeyValuePair<float, bool>> _left = new List<KeyValuePair<float, bool>>();
        private readonly List<KeyValuePair<float, bool>> _right = new List<KeyValuePair<float, bool>>();

        /// <summary>From a clip's events, (name, seconds) in time order; any that are not a footfall are passed over.</summary>
        public ClipFootfalls(IEnumerable<KeyValuePair<string, float>> events)
        {
            foreach (KeyValuePair<string, float> e in events)
            {
                bool lift = e.Key.StartsWith(LiftEvent, System.StringComparison.Ordinal);
                if (!lift && !e.Key.StartsWith(PlantEvent, System.StringComparison.Ordinal))
                {
                    continue;
                }
                (e.Key.EndsWith("l", System.StringComparison.Ordinal) ? _left : _right).Add(new KeyValuePair<float, bool>(e.Value, !lift));
            }
        }

        /// <summary>True when the clip names any footfall at all.</summary>
        public bool Any => _left.Count + _right.Count > 0;

        /// <summary>Whether the left (or the right) foot is down on the ground <paramref name="seconds"/> into the clip.</summary>
        public bool IsDown(bool left, float seconds)
        {
            bool down = true;
            foreach (KeyValuePair<float, bool> fall in left ? _left : _right)
            {
                if (fall.Key > seconds)
                {
                    break;
                }
                down = fall.Value;
            }
            return down;
        }

        /// <summary>The footfalls of <paramref name="motion"/>'s <paramref name="segment"/>, or null when it names none (kept: asked for every swing).</summary>
        public static ClipFootfalls Of(BakedMotion motion, string segment)
        {
            if (motion == null || segment == null || !motion.HasSegment(segment))
            {
                return null;
            }
            if (!Known.TryGetValue(motion, out Dictionary<string, ClipFootfalls> segments))
            {
                segments = new Dictionary<string, ClipFootfalls>();
                Known[motion] = segments;
            }
            if (!segments.TryGetValue(segment, out ClipFootfalls falls))
            {
                // (An event on the segment's last frame is the next segment's first: not this one's.)
                float seconds = motion.SegmentSeconds(segment);
                List<KeyValuePair<string, float>> events = motion.EventsIn(segment);
                events.RemoveAll(e => e.Value >= seconds);
                falls = new ClipFootfalls(events);
                segments[segment] = falls.Any ? falls : null;
            }
            return segments[segment];
        }
    }
}
