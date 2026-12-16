using CityX.Core;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// HOW BIG A HIT (OR A HEAL) THE SERVER LETS ONE PLAYER SEND ANOTHER. A forged huge one is cut down, so a real one must never be: damage has
    /// no cap (docs/STATS.md), and neither has this. It grows with the sender: what a level-1 body could do at the most, times what every
    /// stat point their character ever had would make of it in the one stat that raises it; the server goes by the character it saved, not by
    /// what it is told. An enemy a player's machine runs hits as hard as its level says.
    /// </summary>
    public static class HitLimits
    {
        /// <summary>No hit is anywhere near this: a number past it is refused outright, whoever sends it.</summary>
        public const float Absurd = 1.0e7f;

        /// <summary><paramref name="amount"/>, cut down to what <paramref name="sender"/> could do where <paramref name="most"/> is the most a level-1 body could.</summary>
        public static float Held(float amount, float most, NetworkConnection sender)
        {
            return amount <= most ? amount : Mathf.Min(amount, most * TimesOf(sender));
        }

        /// <summary>How many times as hard as a level-1 body one with <paramref name="statPoints"/> stat points could hit, every one of them in that.</summary>
        public static float Times(int statPoints) => 1.0f + Mathf.Max(0, statPoints) * CombatTuning.StrengthDamagePerPoint;

        private static float TimesOf(NetworkConnection sender)
        {
            if (sender == null)
            {
                return 1.0f;
            }
            CharacterSave character = LocalServer.CharacterOf(sender.ClientId);
            float times = character != null ? Times(ProgressRules.StatBudget(character)) : 1.0f;
            foreach (NetworkObject owned in sender.Objects)
            {
                if (owned == null)
                {
                    continue;
                }
                if (owned.TryGetComponent(out EnemyLevel enemy))
                {
                    times = Mathf.Max(times, EnemyLevels.DamageTimes(enemy.Level));
                }
                else if (owned.IsOwner && owned.TryGetComponent(out PlayerVitals own))
                {
                    times = Mathf.Max(times, Times(own.Stats.Total + own.StatPoints));   // the player whose machine this server runs on
                }
            }
            return times;
        }
    }
}
