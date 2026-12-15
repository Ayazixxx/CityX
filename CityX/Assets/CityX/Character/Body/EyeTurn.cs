using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// How an eyeball turns to what is looked at: the shortest way round, quick at first and easing in, as an eye does, and never so far down
    /// that its iris goes under the veins that hold it (owner, 2026-12-15: "make it so the pupil never goes under the veins it just stops there,
    /// not that you cant aim your screen straight down").
    /// </summary>
    public static class EyeTurn
    {
        /// <summary>How much of the way left it goes in a second, as a rate: three quarters of it in a tenth of a second.</summary>
        public const float Quickness = 14.0f;

        /// <summary>How near the ball's underside, where the veins are, the middle of the eye may come, degrees: half the iris and as high as the
        /// veins climb (SourceArt/CyclopsPerson/eye.py, TOP).</summary>
        public const float NearestUnder = 80.0f;

        /// <summary>How near the head's own up the look can come, as a cosine, before it says nothing of which way round the eye should be.</summary>
        private const float AlongTheHead = 0.985f;

        /// <summary>
        /// The eye a moment on from <paramref name="shown"/>, turning to look along <paramref name="look"/> with its top toward
        /// <paramref name="up"/>, the head's own up; <paramref name="under"/> is the way to the ball's underside.
        /// </summary>
        public static Quaternion Step(Quaternion shown, Vector3 look, Vector3 up, Vector3 under, float deltaTime)
        {
            if (look.sqrMagnitude < 1e-6f)
            {
                return shown;
            }
            look = Clear(look.normalized, under, shown * Vector3.forward);
            if (Mathf.Abs(Vector3.Dot(look, up.normalized)) > AlongTheHead)
            {
                up = shown * Vector3.up;
            }
            return KeptClear(Quaternion.Slerp(shown, Quaternion.LookRotation(look, up), 1.0f - Mathf.Exp(-Quickness * deltaTime)), under);
        }

        /// <summary><paramref name="eye"/>, turned up off the veins if it is over them.</summary>
        public static Quaternion KeptClear(Quaternion eye, Vector3 under)
        {
            Vector3 look = eye * Vector3.forward;
            return Vector3.Angle(look, under) >= NearestUnder ? eye : Quaternion.FromToRotation(look, Clear(look, under, eye * Vector3.up)) * eye;
        }

        /// <summary>
        /// <paramref name="look"/> itself, or the lowest the eye goes on that side of the ball. Straight at the underside is no side: the one
        /// <paramref name="otherwise"/> is on.
        /// </summary>
        private static Vector3 Clear(Vector3 look, Vector3 under, Vector3 otherwise)
        {
            under.Normalize();
            if (Vector3.Angle(look, under) >= NearestUnder)
            {
                return look;
            }
            Vector3 side = Vector3.ProjectOnPlane(look, under);
            if (side.sqrMagnitude < 0.0025f)
            {
                side = Vector3.ProjectOnPlane(otherwise, under);
            }
            float lowest = NearestUnder * Mathf.Deg2Rad;
            return under * Mathf.Cos(lowest) + side.normalized * Mathf.Sin(lowest);
        }
    }
}
