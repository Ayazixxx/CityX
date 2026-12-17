using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// Where a shot down the crosshair begins. The camera it is aimed from stands metres behind the body and lets people in between the two
    /// (ThirdPersonCamera), and whoever stood there, at the shooter's back, took the shot meant for what was ahead.
    /// </summary>
    public static class AimLine
    {
        /// <summary>How far behind the body's middle the line begins, metres: whoever is pressed up against its side can still be shot.</summary>
        public const float BehindTheBodyMetres = 0.5f;

        private const float SteepestLevelShare = 0.1f;

        /// <summary>
        /// Metres along the line from <paramref name="origin"/> down <paramref name="direction"/> (a unit way) before it is level with
        /// <paramref name="body"/>. None for a shot that begins at the body itself, for one all but straight up or down, or with no body.
        /// </summary>
        public static float PastTheBody(Vector3 origin, Vector3 direction, Transform body)
        {
            float levelShare = Mathf.Sqrt(direction.x * direction.x + direction.z * direction.z);
            if (body == null || levelShare < SteepestLevelShare)
            {
                return 0.0f;
            }
            Vector3 toBody = body.position - origin;
            float ahead = (toBody.x * direction.x + toBody.z * direction.z) / levelShare;
            return Mathf.Max(0.0f, (ahead - BehindTheBodyMetres) / levelShare);
        }
    }
}
