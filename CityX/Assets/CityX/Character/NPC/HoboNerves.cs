using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// HOW A HOBO TAKES TROUBLE IN THE STREET (docs/HOBO.md). GUNFIRE (owner, 2026-12-02: "make them run away from gunshot except for a rare few that will
    /// turn hostile when the another hobo is shot ... also make most hobos run away if shot with a gun") is settled by his persona, so he is the same man
    /// all his life: one in ten is bold (does not run from a shot, and turns on whoever shoots another hobo); one in five, the bold among them, fights
    /// when shot himself. ANOTHER HOBO ATTACKED beside him (owner, the same day: "the nearby hobos each have a chance of either turning hostile against you
    /// or just staring and watching the fight. most of the time they just watch") is rolled afresh each time.
    /// </summary>
    public static class HoboNerves
    {
        public const float BoldShare = 0.1f, FightsWhenShotShare = 0.2f;

        /// <summary>How often a hobo near one who is attacked joins in; the rest stand and watch.</summary>
        public const float JoinsInShare = 0.2f;

        /// <summary>How far off a gunshot sends him running, how near another hobo has to be shot for a bold one to turn, and attacked for any to notice, metres.</summary>
        public const float HearsMetres = 60.0f, SeesAnotherShotMetres = 40.0f, SeesAFightMetres = 20.0f;

        /// <summary>How long he runs after the last shot he heard, seconds.</summary>
        public const float RunSecondsMin = 9.0f, RunSecondsMax = 14.0f;

        /// <summary>He starts this long after the shot, so a crowd does not jump as one, seconds.</summary>
        public const float StartleSecondsMin = 0.1f, StartleSecondsMax = 0.55f;

        /// <summary>He goes on staring this long after the last blow, seconds, and gives a fight that comes nearer than this some room, metres.</summary>
        public const float WatchSeconds = 8.0f, WatchRoomMetres = 4.0f;

        private const int Rolls = 1000;

        /// <summary>Ways out tried, turned from straight away from the danger, degrees.</summary>
        private static readonly float[] Turns = { 0.0f, 35.0f, -35.0f, 70.0f, -70.0f, 105.0f, -105.0f };

        public static bool IsBold(int seed) => Roll(seed) < BoldShare;

        public static bool FightsWhenShot(int seed) => Roll(seed) < FightsWhenShotShare;

        private static float Roll(int seed) => NpcPersona.Pick(seed, NpcPersona.NerveSalt, Rolls) / (float)Rolls;

        /// <summary>
        /// The way to run from <paramref name="danger"/>, degrees: the most open, straight away from it best. <paramref name="open"/> says how open a way is,
        /// 0 to 1 (below 0: a drop).
        /// </summary>
        public static float WayOut(Vector3 from, Vector3 danger, System.Func<Vector3, float> open)
        {
            Vector3 away = from - danger;
            float straight = new Vector2(away.x, away.z).sqrMagnitude > 1e-3f ? Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg : 0.0f;
            float best = float.MinValue, way = straight;
            foreach (float turn in Turns)
            {
                float score = open(Quaternion.Euler(0.0f, straight + turn, 0.0f) * Vector3.forward) + 0.6f * Mathf.Cos(turn * Mathf.Deg2Rad);
                if (score > best)
                {
                    best = score;
                    way = straight + turn;
                }
            }
            return Mathf.Repeat(way, 360.0f);
        }
    }
}
