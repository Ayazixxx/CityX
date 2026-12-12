using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE LAVA STAFF'S NUMBERS (owner, 2026-12-10: "make a Lava staff that works like the water staff that sprays liquid but this liquid
    /// doesnt cause knockback it does more damage and causes burn damage"; docs/STAFFS.md). The water staff's hose, pouring lava: no shove and
    /// no knockdown, each tick <see cref="DamagePerTick"/> where the water's is 3, and whoever it touches is set alight and burns on for
    /// <see cref="BurnSeconds"/> after it leaves them (the fire's own afterburn, docs/FIRE.md).
    ///
    /// LAVA IS THROWN, NOT SHOT (owner, 2026-12-12: "it looks too much like a beam. make it so when you aim it upward then it goes up
    /// initially then downward with the gravity like actual lava would behave"). It leaves the staff at <see cref="Speed"/> and falls by
    /// the whole of gravity: aimed level from the shoulder it lands some 7 m out, aimed 20 degrees up 12 m, and at 45 degrees 16 m, its
    /// furthest. Who it burns and where it lands go by that arc (LiquidArc), so it can be lobbed over a wall. Every number here is mine.
    /// </summary>
    public static class LavaJetRules
    {
        /// <summary>How fast the lava leaves the staff, metres a second (the water's 26: lava is thick), and its fall as a share of gravity (the water's 0.3: lava is heavy).</summary>
        public const float Speed = 12.0f;

        public const float GravityShare = 1.0f;

        /// <summary>How long a pour is followed through the air, seconds: long enough for one thrown straight up to come down again.</summary>
        public const float FlightSeconds = 2.8f;

        /// <summary>How much the steps its arc is followed in are bunched toward the staff (LiquidArc.TimeShare): the pour is whole only for its first metres.</summary>
        public const float Bunch = 2.0f;

        /// <summary>How wide the stream is round its arc, metres: a body with a part this near it is in it.</summary>
        public const float StreamRadius = 0.5f;

        /// <summary>Each tick, and how often, while a body stays in the stream: 27 a second, where the water's is 10 and the flame staff's 36.</summary>
        public const float DamagePerTick = 8.0f;

        public const float TickSeconds = 0.3f;

        /// <summary>How long a body the lava has touched burns on, seconds (the burning ground's own afterburn is 4).</summary>
        public const float BurnSeconds = 5.0f;

        /// <summary>Mana it drinks a second (about eleven seconds from a full bar; the water's is 6, the flame staff's 8).</summary>
        public const float ManaPerSecond = 9.0f;

        /// <summary>Gasoline this near where the lava lands catches, metres, and how often it is looked for, seconds.</summary>
        public const float IgniteRadius = 0.8f;

        public const float IgniteSeconds = 0.25f;

        /// <summary>How many damage ticks fall in a stay of <paramref name="seconds"/> in the stream (the first the moment it begins).</summary>
        public static int TicksIn(float seconds) => seconds < 0.0f ? 0 : 1 + Mathf.FloorToInt(seconds / TickSeconds);
    }
}
