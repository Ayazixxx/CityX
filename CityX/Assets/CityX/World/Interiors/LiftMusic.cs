using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// THE MUSIC IN A LIFT (owner, 2026-12-04: "make this song constantly playing in the elevator on repeat. make the sound confined to
    /// the elevator and just outside it while the door is opened"): how loud it is to an ear, from where the ear is alone. In the
    /// cabin, all of it; before the open doorway, less the further off and the less open the doors; anywhere else, nothing. And where
    /// in the song every lift is, from the shared clock, so it never starts over and every player hears the same bar.
    /// </summary>
    public static class LiftMusic
    {
        /// <summary>How far out of the doorway it is heard with the doors open, metres, and how loud at the doorway itself (of the cabin's 1).</summary>
        public const float OutsideReach = 4.0f, AtTheDoorway = 0.7f;

        /// <summary>An ear this far under the cabin's floor or over its ceiling is on another storey.</summary>
        private const float Below = 0.5f, Above = 0.6f;

        /// <summary>
        /// How loud (0 to 1) to an ear at <paramref name="local"/>: x and z in the building's own frame, y over the cabin's floor, the
        /// cabin's doors <paramref name="open"/> so far (0 shut, 1 open).
        /// </summary>
        public static float Loudness(LiftPlan lift, Vector3 local, float open)
        {
            if (local.y < -Below || local.y > LiftPlan.CabinHeight + Above)
            {
                return 0.0f;
            }
            var at = new Vector2(local.x, local.z);
            if (lift.Inside.Contains(at))
            {
                return 1.0f;
            }
            if (open <= 0.0f)
            {
                return 0.0f;
            }
            // Out of the doorway only: the shaft's other walls have rooms behind them.
            Vector2 from = at - lift.OnDoorWall((lift.DoorFrom + lift.DoorTo) * 0.5f, 0.0f);
            float away = from.magnitude;
            if (Vector2.Dot(from, lift.DoorOut) < 0.0f || away >= OutsideReach)
            {
                return 0.0f;
            }
            float near = 1.0f - away / OutsideReach;
            return Mathf.Clamp01(open) * AtTheDoorway * near * near;
        }

        /// <summary>How far into a song of <paramref name="length"/> seconds every lift is when the shared clock says <paramref name="clock"/>.</summary>
        public static float SongTime(double clock, float length)
        {
            if (length <= 0.0f)
            {
                return 0.0f;
            }
            double into = clock - System.Math.Floor(clock / length) * length;
            return Mathf.Clamp((float)into, 0.0f, Mathf.Max(0.0f, length - 0.05f));
        }

        /// <summary>How far apart two places in a looping song of <paramref name="length"/> seconds are, the short way round the loop.</summary>
        public static float Drift(float at, float wanted, float length)
        {
            if (length <= 0.0f)
            {
                return 0.0f;
            }
            float apart = Mathf.Abs(at - wanted) % length;
            return Mathf.Min(apart, length - apart);
        }
    }
}
