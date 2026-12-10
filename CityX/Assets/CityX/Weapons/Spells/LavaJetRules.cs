using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE LAVA STAFF'S NUMBERS (owner, 2026-12-10: "make a Lava staff that works like the water staff that sprays liquid but this liquid
    /// doesnt cause knockback it does more damage and causes burn damage"; docs/STAFFS.md). The water staff's hose, pouring lava: no shove and
    /// no knockdown, each tick <see cref="DamagePerTick"/> where the water's is 3, and whoever it touches is set alight and burns on for
    /// <see cref="BurnSeconds"/> after it leaves them (the fire's own afterburn, docs/FIRE.md). Lava is heavy: it reaches less far than water
    /// and falls shorter. Every number here is mine.
    /// </summary>
    public static class LavaJetRules
    {
        /// <summary>How far the pour reaches, metres (the water's 16: lava is heavy), and how wide the stream is round its line.</summary>
        public const float Range = 12.0f;

        public const float StreamRadius = 0.5f;

        /// <summary>A body is in the stream only this close to its line in angle, degrees: a hose, not a cone (the water's).</summary>
        public const float ConeDegrees = 4.0f;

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
