namespace CityX.Character
{
    /// <summary>
    /// WHAT AN ENEMY'S LEVEL MAKES OF IT (docs/ENEMY_LEVELS.md): as strong as a player of that level who spread their points, so a level means
    /// the same on both sides. A player gets <see cref="PlayerVitals.StatPointsPerLevel"/> points a level; an enemy's go
    /// <see cref="HealthPointsPerLevel"/> to Max Health, <see cref="ArmourPointsPerLevel"/> to Armor, and the rest to its blows
    /// (<see cref="DamageTimes"/>, 2% a point as the player's damage stats). Level 1 is the enemy as it always was. A kill pays its XP times
    /// the level, as the XP a level takes grows with the level (docs/GAME_DESIGN.md: cost and reward grow at the same rate). An enemy far
    /// above you shows a skull (owner, 2026-12-06, as World of Warcraft does).
    /// </summary>
    public static class EnemyLevels
    {
        public const int HealthPointsPerLevel = 2;
        public const int ArmourPointsPerLevel = 1;
        public const int DamagePointsPerLevel = PlayerVitals.StatPointsPerLevel - HealthPointsPerLevel - ArmourPointsPerLevel;

        /// <summary>A blow's damage grows this much a point, as a player's Melee and Firearm Damage do.</summary>
        public const float DamagePerPoint = 0.02f;

        /// <summary>
        /// The penetration its blows gain a level, beside its points: since armour has no cap (2026-12-16) a player who went on putting points in
        /// it could not be hurt by enemies of their own level. This much keeps one about as dangerous as it was.
        /// </summary>
        public const float PenetrationPerLevel = 1.5f;

        /// <summary>
        /// For an enemy with no stats to spend (the Wraith, the Crimson Claw): its health grows this share a level, what the health points
        /// give a 100-health body and a little for the armour it cannot have.
        /// </summary>
        public const float BodyHealthPerLevel = 0.25f;

        /// <summary>An enemy this many levels or more above you shows a skull instead of its level.</summary>
        public const int SkullLevelsAbove = 10;

        /// <summary>The most an enemy can be (what the network accepts).</summary>
        public const int Highest = 999;

        /// <summary>The highest the world itself gives one (AreaLevels), and the most XP the dearest of them pays at level 1 (the giant).</summary>
        public const int HighestInTheWorld = CityX.World.AreaLevels.SurfaceTop + CityX.World.AreaLevels.Spread;

        public const int DearestXp = 400;

        /// <summary>The most one kill can pay, which the checks on what a kill is said to have paid must let by.</summary>
        public const int MostXpAKill = DearestXp * HighestInTheWorld;

        public static int LevelsAbove(int level) => System.Math.Max(0, level - 1);

        public static int HealthPoints(int level) => LevelsAbove(level) * HealthPointsPerLevel;

        public static int ArmourPoints(int level) => LevelsAbove(level) * ArmourPointsPerLevel;

        /// <summary>What an enemy of <paramref name="level"/>'s blows are multiplied by.</summary>
        public static float DamageTimes(int level) => 1.0f + LevelsAbove(level) * DamagePointsPerLevel * DamagePerPoint;

        /// <summary>The penetration of an enemy of <paramref name="level"/>'s blows (ArmourRules).</summary>
        public static float Penetration(int level) => LevelsAbove(level) * PenetrationPerLevel;

        /// <summary>What the health of an enemy with no stats is multiplied by at <paramref name="level"/>.</summary>
        public static float BodyHealthTimes(int level) => 1.0f + LevelsAbove(level) * BodyHealthPerLevel;

        public static int XpFor(int baseXp, int level) => baseXp * System.Math.Max(1, level);

        /// <summary>Whether an enemy of <paramref name="level"/> shows a skull to a player of <paramref name="playerLevel"/>.</summary>
        public static bool ShowsSkull(int level, int playerLevel) => level - playerLevel >= SkullLevelsAbove;

        public static int Sane(int level) => System.Math.Max(1, System.Math.Min(Highest, level));
    }
}
