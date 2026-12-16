using UnityEngine;

namespace CityX.Character
{
    /// <summary>An enemy with no stats to spend (the Wraith, the Crimson Claw), which scales its own health to its level (EnemyLevels.BodyHealthTimes).</summary>
    public interface ILevelledBody
    {
        void TakeLevel(int level);
    }

    /// <summary>
    /// AN ENEMY'S LEVEL (docs/ENEMY_LEVELS.md), from the place it appeared (World.AreaLevels), shown over its head when you lock on (FocusNameplates).
    /// The machine that runs it gives it (<see cref="Give"/>): its strength follows (EnemyLevels), and every other machine's copy is told the
    /// number (NetworkedEnemy.ShareLevel) and only shows it (<see cref="Show"/>): its health comes from the owner. A blow it strikes is made
    /// stronger where blows are struck (DamageContext.Strike, <see cref="DamageTimesOf"/>). An enemy without one (/spawn) has no level shown.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyLevel : MonoBehaviour
    {
        public int Level { get; private set; } = 1;

        private bool _strengthened;

        /// <summary>Gives <paramref name="body"/>, run here, its level: its strength, and the number on every machine.</summary>
        public static EnemyLevel Give(GameObject body, int level)
        {
            EnemyLevel mark = Show(body, level);
            if (mark == null)
            {
                return null;
            }
            mark.Strengthen();
            if (body.TryGetComponent(out NetworkedEnemy networked))
            {
                networked.ShareLevel(mark.Level);
            }
            return mark;
        }

        /// <summary>Sets the number <paramref name="body"/> shows (another machine's enemy here, or one being given its level).</summary>
        public static EnemyLevel Show(GameObject body, int level)
        {
            if (body == null)
            {
                return null;
            }
            if (!body.TryGetComponent(out EnemyLevel mark))
            {
                mark = body.AddComponent<EnemyLevel>();
            }
            mark.Level = EnemyLevels.Sane(level);
            if (body.TryGetComponent(out ILevelledBody levelled))
            {
                levelled.TakeLevel(mark.Level);
            }
            return mark;
        }

        /// <summary>The level of the enemy <paramref name="part"/> belongs to; 0 for none.</summary>
        public static int Of(Component part)
        {
            EnemyLevel mark = part != null ? part.GetComponentInParent<EnemyLevel>() : null;
            return mark != null ? mark.Level : 0;
        }

        /// <summary>What a blow struck by <paramref name="striker"/> is multiplied by: an enemy's level; 1 for anyone else.</summary>
        public static float DamageTimesOf(GameObject striker)
        {
            EnemyLevel mark = striker != null ? striker.GetComponentInParent<EnemyLevel>() : null;
            return mark != null ? EnemyLevels.DamageTimes(mark.Level) : 1.0f;
        }

        /// <summary>The penetration a blow struck by <paramref name="striker"/> has for its level: none for anyone but an enemy.</summary>
        public static float PenetrationOf(GameObject striker)
        {
            EnemyLevel mark = striker != null ? striker.GetComponentInParent<EnemyLevel>() : null;
            return mark != null ? EnemyLevels.Penetration(mark.Level) : 0.0f;
        }

        /// <summary>A body with stats (the hobos, the Shoota): a player's points for its level, and the kill's XP for it. Once.</summary>
        private void Strengthen()
        {
            if (_strengthened || !TryGetComponent(out PlayerVitals vitals))
            {
                return;
            }
            _strengthened = true;
            float before = vitals.MaxHealth;
            vitals.Stats[StatId.MaxHealth] += EnemyLevels.HealthPoints(Level);
            vitals.Stats[StatId.Armor] += EnemyLevels.ArmourPoints(Level);
            vitals.Heal(vitals.MaxHealth - before);
            vitals.XpRewardOnDeath = EnemyLevels.XpFor(vitals.XpRewardOnDeath, Level);
        }
    }
}
