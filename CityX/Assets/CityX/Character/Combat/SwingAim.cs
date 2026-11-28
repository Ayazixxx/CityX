using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A SWING AIMED BY THE MOVEMENT KEYS (owner, 2026-11-28, of the bat, "like saints row": "if you are holding any of the wasd keys and click, it
    /// will swing in that direction ... you can also do aw or wd and other combinations for a diagonal aimed attack. also make it so if you click
    /// swing but then hold a directional key after, then it will turn in that direction"). The keys (or a stick) point the way they walk the body:
    /// from the camera, W ahead, D right, S back toward it, two at once between.
    /// </summary>
    public static class SwingAim
    {
        /// <summary>Less of a stick's push than this points nowhere (a stick resting off centre).</summary>
        public const float DeadZone = 0.3f;

        /// <summary>The way <paramref name="move"/> points from a camera facing <paramref name="cameraYaw"/>, degrees; false with nothing held.</summary>
        public static bool FromKeys(Vector2 move, float cameraYaw, out float yaw)
        {
            if (move.sqrMagnitude < DeadZone * DeadZone)
            {
                yaw = cameraYaw;
                return false;
            }
            yaw = Mathf.Repeat(cameraYaw + Mathf.Atan2(move.x, move.y) * Mathf.Rad2Deg, 360.0f);
            return true;
        }

        /// <summary>
        /// <paramref name="move"/>, read from a camera facing <paramref name="fromYaw"/>, as the same way over the ground read from
        /// <paramref name="toYaw"/>: the walk keeps its direction while the body faces where the swing goes.
        /// </summary>
        public static Vector2 Reframe(Vector2 move, float fromYaw, float toYaw)
        {
            Vector3 turned = Quaternion.Euler(0.0f, fromYaw - toYaw, 0.0f) * new Vector3(move.x, 0.0f, move.y);
            return new Vector2(turned.x, turned.z);
        }
    }
}
