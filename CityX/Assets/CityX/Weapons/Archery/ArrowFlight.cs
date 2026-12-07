using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// AN ARROW'S FLIGHT (docs/ARCHERY.md): a real thing from the string on, at the speed its draw gave it, falling all the way
    /// (<see cref="ArcheryRules.Gravity"/>). It is loosed from the bow, which is beside the archer's head, at what the crosshair is on, which
    /// the camera sees from behind the shoulder: so it is loosed AT THAT POINT, tilted up by what it will fall on the way there, and the
    /// crosshair is where it lands. Past the draw's flat range it is loosed as for the point that far down the crosshair's line, and so falls
    /// short of anything further: a long shot is aimed above its mark.
    /// </summary>
    public static class ArrowFlight
    {
        /// <summary>A mark nearer than this is shot at straight: there is no arc worth the name over an arm's length, metres.</summary>
        public const float StraightWithin = 0.5f;

        /// <summary>
        /// The velocity to loose at from <paramref name="from"/>, at <paramref name="speed"/>, for the arrow to come down through
        /// <paramref name="mark"/>: the low arc of the two. A mark the speed cannot reach is shot at as high as carries furthest.
        /// </summary>
        public static Vector3 Through(Vector3 from, Vector3 mark, float speed)
        {
            Vector3 to = mark - from;
            Vector3 across = new Vector3(to.x, 0.0f, to.z);
            float distance = across.magnitude;
            if (distance < StraightWithin || speed <= 0.0f)
            {
                return (to.sqrMagnitude > 1e-8f ? to.normalized : Vector3.forward) * Mathf.Max(0.0f, speed);
            }
            float g = ArcheryRules.Gravity;
            float v2 = speed * speed;
            float under = v2 * v2 - g * (g * distance * distance + 2.0f * to.y * v2);
            float tangent = under >= 0.0f ? (v2 - Mathf.Sqrt(under)) / (g * distance) : 1.0f;
            float angle = Mathf.Atan(tangent);
            return (across / distance * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * speed;
        }

        /// <summary>Where an arrow loosed from <paramref name="from"/> at <paramref name="velocity"/> is after <paramref name="seconds"/>.</summary>
        public static Vector3 At(Vector3 from, Vector3 velocity, float seconds) =>
            from + velocity * seconds + Vector3.down * (0.5f * ArcheryRules.Gravity * seconds * seconds);

        /// <summary>
        /// The mark an arrow is loosed at: what the crosshair's line is on (<paramref name="seenAt"/> metres down it from the eye, or nothing),
        /// as long as that is ahead of the bow and within the draw's <paramref name="flatRange"/> of it; otherwise the point of the line that
        /// far ahead of the bow.
        /// </summary>
        public static Vector3 Mark(Vector3 eye, Vector3 look, Vector3 nock, float flatRange, float? seenAt)
        {
            float bowAlong = Vector3.Dot(nock - eye, look);
            float furthest = bowAlong + flatRange;
            float along = seenAt.HasValue ? Mathf.Min(seenAt.Value, furthest) : furthest;
            return eye + look * along;
        }
    }
}
