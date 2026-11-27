using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE CREATOR'S CAMERA RAISED OVER THE BODY OR SUNK UNDER IT (owner, 2026-11-27: "instead of clicking to drag the character around and
    /// have him flipping upside down and stuff. just have his feet stuck to the ground and the ability to rotate him around horizontally.
    /// this leaves us with no way to get to difficult to reach parts ... like ability to change the camera angle"). The body only turns
    /// about its own upright; to see the top of the head or the soles the camera goes round it instead, on a circle about the point of the
    /// body's upright line that the middle of the view looks at, so what is looked at stays in the middle while it is looked at from
    /// higher or lower.
    ///
    /// The zoom (<see cref="CreatorZoom"/>) knows nothing of this: it moves the camera as if it were level, and that level place is turned
    /// about the middle point to where the camera really is. All in the camera's parent's space, the body's upright line through
    /// <c>axis</c>, the camera at +z or -z of it looking along <c>forward</c> when level.
    /// </summary>
    public static class CreatorTilt
    {
        /// <summary>How steeply the view may look down at the body, or up at it, degrees from level: short of straight down its upright line.</summary>
        public const float SteepestDegrees = 75.0f;

        /// <summary>
        /// The tilt held where the view looks no steeper than <see cref="SteepestDegrees"/>, the level view already looking
        /// <paramref name="levelLooksDownDegrees"/> down. Positive raises the camera.
        /// </summary>
        public static float Kept(float tilt, float levelLooksDownDegrees)
        {
            return Mathf.Clamp(tilt, -SteepestDegrees - levelLooksDownDegrees, SteepestDegrees - levelLooksDownDegrees);
        }

        /// <summary>How far down the level view looks, degrees.</summary>
        public static float LooksDownDegrees(Vector3 forward)
        {
            return Mathf.Atan2(-forward.y, Mathf.Abs(forward.z)) * Mathf.Rad2Deg;
        }

        /// <summary>The turn that takes the level camera to the tilted one: about the line across the view, up for a positive tilt.</summary>
        public static Quaternion Turn(float tilt, Vector3 forward)
        {
            return Quaternion.AngleAxis(forward.z < 0.0f ? -tilt : tilt, Vector3.right);
        }

        /// <summary>The point of the body's upright line the middle of the level view looks at from <paramref name="level"/>.</summary>
        public static Vector3 Centre(Vector3 level, Vector3 forward, Vector3 axis)
        {
            float along = Mathf.Abs(forward.z) > 1e-4f ? (axis.z - level.z) / forward.z : 0.0f;
            return new Vector3(axis.x, level.y + forward.y * along, axis.z);
        }

        /// <summary>Where the camera really is, standing at <paramref name="level"/> before it is tilted.</summary>
        public static Vector3 Tilted(Vector3 level, float tilt, Vector3 forward, Vector3 axis) => TiltedWith(level, level, tilt, forward, axis);

        /// <summary>A place seen by the tilted camera, as the level camera at <paramref name="level"/> would have to see it: turned back about the same middle point.</summary>
        public static Vector3 Levelled(Vector3 place, Vector3 level, float tilt, Vector3 forward, Vector3 axis)
        {
            Vector3 centre = Centre(level, forward, axis);
            return centre + Quaternion.Inverse(Turn(tilt, forward)) * (place - centre);
        }

        /// <summary><see cref="Levelled"/> undone: where a place in the level camera's terms really is.</summary>
        public static Vector3 TiltedWith(Vector3 place, Vector3 level, float tilt, Vector3 forward, Vector3 axis)
        {
            Vector3 centre = Centre(level, forward, axis);
            return centre + Turn(tilt, forward) * (place - centre);
        }

        /// <summary>A direction likewise.</summary>
        public static Vector3 LevelledDirection(Vector3 direction, float tilt, Vector3 forward)
        {
            return Quaternion.Inverse(Turn(tilt, forward)) * direction;
        }

        /// <summary>
        /// The level place of a camera that really is at <paramref name="tilted"/>: <see cref="Tilted"/> undone. The middle point depends on
        /// the level place being found, but only by its height, and everything is a straight-line function of that height: two tries find it.
        /// </summary>
        public static Vector3 Level(Vector3 tilted, float tilt, Vector3 forward, Vector3 axis)
        {
            Quaternion back = Quaternion.Inverse(Turn(tilt, forward));
            float miss0 = Miss(0.0f), miss1 = Miss(1.0f);
            float slope = miss1 - miss0;
            float height = Mathf.Abs(slope) > 1e-5f ? -miss0 / slope : tilted.y;
            return At(height);

            Vector3 At(float centreHeight)
            {
                var centre = new Vector3(axis.x, centreHeight, axis.z);
                return centre + back * (tilted - centre);
            }

            float Miss(float centreHeight) => Centre(At(centreHeight), forward, axis).y - centreHeight;
        }
    }
}
