using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE VENOM STAFF'S NUMBERS (owner, 2026-12-12: "make a poison version of the water and lava staff that functions the same but it shoots
    /// a purple poison liquid. make it called \"Venom Staff\""; docs/STAFFS.md). The same thrown jet (LiquidArc), in venom: each tick hurts a
    /// little more than water's and far less than lava's, nobody is shoved, and whoever it touches is poisoned (PoisonEffect, the poison
    /// breath's own) and goes on losing health for <see cref="PoisonSeconds"/> after it leaves them. It flies between the two: faster
    /// than lava, slower than water. Every number here is mine.
    /// </summary>
    public static class VenomJetRules
    {
        /// <summary>How fast the venom leaves the staff, metres a second (the lava's 12, the water's 17), and its fall as a share of gravity.</summary>
        public const float Speed = 14.5f;

        public const float GravityShare = 1.0f;

        /// <summary>How long a jet is followed through the air, seconds: long enough for one thrown straight up to come down again.</summary>
        public const float FlightSeconds = 3.2f;

        /// <summary>How much the steps its arc is followed in are bunched toward the staff (LiquidArc.TimeShare).</summary>
        public const float Bunch = 2.0f;

        /// <summary>How wide the stream is round its arc, metres: a body with a part this near it is in it.</summary>
        public const float StreamRadius = 0.5f;

        /// <summary>Each tick, and how often, while a body stays in the stream: 13 a second, where the water's is 10 and the lava's 27.</summary>
        public const float DamagePerTick = 4.0f;

        public const float TickSeconds = 0.3f;

        /// <summary>The poison it leaves in a body: health lost a second, and for how long after the venom last touched them, seconds.</summary>
        public const float PoisonPerSecond = 4.0f;

        public const float PoisonSeconds = 8.0f;

        /// <summary>Mana it drinks a second (the water's is 6, the lava's 9).</summary>
        public const float ManaPerSecond = 7.5f;

        /// <summary>How many damage ticks fall in a stay of <paramref name="seconds"/> in the stream (the first the moment it begins).</summary>
        public static int TicksIn(float seconds) => seconds < 0.0f ? 0 : 1 + Mathf.FloorToInt(seconds / TickSeconds);
    }
}
