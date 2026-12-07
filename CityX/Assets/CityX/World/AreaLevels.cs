using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>
    /// HOW STRONG THE ENEMIES OF A PLACE ARE (owner, 2026-12-07: "the level comes from where it is"; docs/ENEMY_LEVELS.md). The further from where
    /// every new character starts (Old Guy's house, the plan's spawn), the higher: level 1 round the start, then one more every
    /// <see cref="MetresPerLevel"/>, up to <see cref="SurfaceTop"/> (the zones below and above take over from there, docs/GAME_DESIGN.md).
    /// An enemy rolls its own level in its place's band (<see cref="Roll"/>), as a World of Warcraft zone holds a range. Pure: the same
    /// answer on every machine.
    /// </summary>
    public static class AreaLevels
    {
        /// <summary>Round the start, this far, everything is level 1, metres.</summary>
        public const double StartMetres = 300.0;

        /// <summary>One level more every this many metres past it.</summary>
        public const double MetresPerLevel = 150.0;

        /// <summary>The highest a place on the surface comes to (about 4.7 km out).</summary>
        public const int SurfaceTop = 30;

        /// <summary>An enemy is its place's level or up to this many above it.</summary>
        public const int Spread = 2;

        /// <summary>The level of a place this far from the start.</summary>
        public static int ForDistance(double metres)
        {
            double past = metres - StartMetres;
            int level = past <= 0.0 ? 1 : 1 + (int)System.Math.Floor(past / MetresPerLevel);
            return System.Math.Min(level, SurfaceTop);
        }

        /// <summary>The level of the place at (x, z) in <paramref name="plan"/>'s city; 1 for a city with no start.</summary>
        public static int At(PlanWorld plan, double x, double z)
        {
            if (plan == null || !plan.TryFindSpawn(out double startX, out double startZ))
            {
                return 1;
            }
            double dx = x - startX;
            double dz = z - startZ;
            return ForDistance(System.Math.Sqrt(dx * dx + dz * dz));
        }

        /// <summary>An enemy's own level in a place of <paramref name="placeLevel"/>, for a roll in [0, 1).</summary>
        public static int Roll(int placeLevel, double roll)
        {
            int above = (int)System.Math.Floor(System.Math.Max(0.0, System.Math.Min(0.999999, roll)) * (Spread + 1));
            return System.Math.Max(1, placeLevel) + above;
        }
    }
}
