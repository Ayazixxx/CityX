using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE WATER STAFF'S NUMBERS (owner, 2026-10-28: "make an item just called "water staff" for now. Have it function like the hose at the top
    /// of firetrucks in gta 5 do. it just shoots water and pushes and ragdolls whoever is the target of it. our will also do a bit of damage not
    /// much though just like 3 damage consecutively as you are spraying"; docs/STAFFS.md). A jet of water held on a target shoves them, throws
    /// them limp, keeps pushing them along the ground while they are down, and ticks 3 damage every <see cref="TickSeconds"/> (10 a second, a
    /// third of the ice staff's). The push and the mana are mine.
    ///
    /// THE JET IS THROWN (owner, 2026-12-12, after the lava staff's: "improve upon the water staff one in the same ways"): it leaves the staff
    /// at <see cref="Speed"/> and falls by the whole of gravity, so aimed up it rises and comes down again. Aimed level from the shoulder
    /// it lands some 11 m out, 10 degrees up 17 m, and at 45 degrees 31 m, its furthest. Who it hits and where it lands go by that arc
    /// (LiquidArc). The numbers of the throw are mine.
    /// </summary>
    public static class WaterJetRules
    {
        /// <summary>How fast the water leaves the staff, metres a second (the lava's 12: water is thin), and its fall as a share of gravity.</summary>
        public const float Speed = 17.0f;

        public const float GravityShare = 1.0f;

        /// <summary>How long a jet is followed through the air, seconds: long enough for one thrown straight up to come down again.</summary>
        public const float FlightSeconds = 3.7f;

        /// <summary>How much the steps its arc is followed in are bunched toward the staff (LiquidArc.TimeShare): the jet is whole only for its first metres.</summary>
        public const float Bunch = 2.0f;

        /// <summary>How wide the stream is round its arc, metres: a body with a part this near it is in it.</summary>
        public const float StreamRadius = 0.5f;

        /// <summary>"3 damage consecutively": each tick, and how often, while a body stays in the stream.</summary>
        public const float DamagePerTick = 3.0f;

        public const float TickSeconds = 0.3f;

        /// <summary>Mana the jet drinks a second (about sixteen seconds from a full bar).</summary>
        public const float ManaPerSecond = 6.0f;

        /// <summary>How fast a body standing in the jet is thrown limp, along the jet and a little up, metres a second.</summary>
        public const float KnockdownSpeed = 8.0f;

        public const float KnockdownLift = 3.0f;

        /// <summary>How hard the jet keeps pushing a limp body along, metres a second each second.</summary>
        public const float PushAcceleration = 25.0f;

        /// <summary>A body that cannot be thrown (just back on its feet, unhurtable for a moment) is still shoved this fast.</summary>
        public const float ShoveSpeed = 6.0f;

        /// <summary>The throw a body in the jet gets: along the jet, lifted a little (so it leaves the ground and goes limp cleanly).</summary>
        public static Vector3 KnockdownVelocity(Vector3 direction)
        {
            Vector3 flat = new Vector3(direction.x, 0.0f, direction.z);
            Vector3 along = flat.sqrMagnitude > 1e-6f ? flat.normalized : direction.normalized;
            return along * KnockdownSpeed + Vector3.up * KnockdownLift;
        }

        /// <summary>How many damage ticks fall in a stay of <paramref name="seconds"/> in the stream (the first the moment it begins).</summary>
        public static int TicksIn(float seconds) => seconds < 0.0f ? 0 : 1 + Mathf.FloorToInt(seconds / TickSeconds);
    }
}
