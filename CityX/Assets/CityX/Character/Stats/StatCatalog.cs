using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The kinds of stat the Stats page sorts them into: by what somebody plays with (the owner's first headings had every attack under one).</summary>
    public enum StatGroup
    {
        Vitals,
        Melee,
        Guns,
        Magic,
        Movement,
        Defense,
    }

    /// <summary>Every stat a point can go into (owner, 2026-10-14). The order is the Stats page's.</summary>
    public enum StatId
    {
        MaxHealth,
        HealthRegen,
        MaxStamina,
        StaminaRegen,
        MaxMana,
        ManaRegen,
        MeleeDamage,
        MeleeSpeed,
        ArmorPenetration,
        FirearmDamage,
        FireRate,
        ReloadSpeed,
        Accuracy,
        SpellPower,
        CastSpeed,
        CooldownReduction,
        MovementSpeed,
        FlightSpeed,
        VehicleHandling,
        Armor,
        MagicResistance,
        Stability,
        BlockChance,
    }

    /// <summary>How a stat's effect reads on the page.</summary>
    public enum StatUnit
    {
        /// <summary>A plain amount: "+20 health".</summary>
        Amount,
        /// <summary>An amount a second: "+0.5 health a second".</summary>
        PerSecond,
        /// <summary>A share: "+6%".</summary>
        Percent,
        /// <summary>Armour and magic resistance: a rating whose share of damage stopped is shown beside it.</summary>
        Rating,
        /// <summary>Armour penetration: a rating set against theirs (ArmourRules).</summary>
        Against,
        /// <summary>Block chance: a rating shown as the whole chance it comes to, everyone's own included.</summary>
        Chance,
        /// <summary>Cooldowns: how many times sooner they are over, shown as the share of the wait taken off.</summary>
        Sooner,
    }

    /// <summary>One stat: what it is called, what it does (the owner's own words), and what a point is worth.</summary>
    public sealed class StatDefinition
    {
        public readonly StatId Id;

        /// <summary>The name a save stores it under: never changes, so stats can be added or reordered.</summary>
        public readonly string Key;

        public readonly string Name;
        public readonly StatGroup Group;

        /// <summary>It goes with every attack, melee, guns and magic alike, whichever of them it stands under.</summary>
        public readonly bool EveryAttack;

        public bool IsOf(StatGroup group) => group == Group || (EveryAttack && (group == StatGroup.Melee || group == StatGroup.Guns || group == StatGroup.Magic));

        public readonly string Description;

        /// <summary>What one point adds: an amount, a fraction (0.02 = 2%), or rating points.</summary>
        public readonly float PerPoint;

        /// <summary>As far as every point adds <see cref="PerPoint"/> whole; endless for most stats.</summary>
        public readonly float Cap;

        /// <summary>Past <see cref="Cap"/>: what the stat creeps towards and never reaches, each point worth a little less than the last. The cap itself: nothing.</summary>
        public readonly float Most;

        /// <summary>Past <see cref="Cap"/>: the stat the points count towards instead (a swing as fast as it goes hits harder). Null: none.</summary>
        public readonly StatId? Then;

        public readonly StatUnit Unit;

        /// <summary>What the effect is of: "health", "melee speed"... for the page's "+6% melee speed".</summary>
        public readonly string Noun;

        /// <summary>False for a stat whose part of the game does not exist yet (wings, the new cars): points can go in, nothing changes yet.</summary>
        public readonly bool InGame;

        public StatDefinition(StatId id, string key, string name, StatGroup group, string description, float perPoint, float cap,
            StatUnit unit, string noun, bool inGame = true, float most = 0.0f, StatId? then = null, bool everyAttack = false)
        {
            Id = id;
            Key = key;
            Name = name;
            Group = group;
            Description = description;
            PerPoint = perPoint;
            Cap = cap;
            Most = Mathf.Max(cap, most);
            Then = then;
            Unit = unit;
            Noun = noun;
            InGame = inGame;
            EveryAttack = everyAttack;
        }

        /// <summary>The points that reach <see cref="Cap"/>.</summary>
        private int Filled => Cap >= float.MaxValue ? int.MaxValue : Mathf.CeilToInt(Cap / PerPoint - 1e-3f);

        /// <summary>The points past which another does nothing at all: only a stat that comes to a whole 100% has any such end.</summary>
        public int EndsAt => Then.HasValue || Most > Cap ? int.MaxValue : Filled;

        /// <summary>How many of <paramref name="points"/> this stat has no use for and hands on to <see cref="Then"/>.</summary>
        public int Past(int points) => Then.HasValue ? Mathf.Max(0, points - Filled) : 0;

        /// <summary>What <paramref name="points"/> add: a straight line to <see cref="Cap"/>, then ever more slowly towards <see cref="Most"/>.</summary>
        public float Effect(int points)
        {
            float line = Mathf.Max(0, points) * PerPoint;
            if (line <= Cap)
            {
                return line;
            }
            float past = line - Cap;
            float room = Most - Cap;
            return room > 0.0f ? Cap + room * past / (past + room) : Cap;
        }

        /// <summary>The effect as the page shows it: "+20 health", "+0.5 health a second", "+6% melee speed", "25 armour (20% less damage)".</summary>
        public string Describe(int points)
        {
            float effect = Effect(points);
            switch (Unit)
            {
                case StatUnit.PerSecond:
                    return $"+{effect:0.##} {Noun} a second";
                case StatUnit.Percent:
                    return $"+{effect * 100.0f:0.#}% {Noun}{HandedOn(points)}";
                case StatUnit.Rating:
                    return $"{effect:0.#} {Noun} ({ArmourRules.Stopped(effect) * 100.0f:0.#}% less damage)";
                case StatUnit.Against:
                    return $"{effect:0.#} {Noun}";
                case StatUnit.Chance:
                    return $"{ArmourRules.BlockChance(effect) * 100.0f:0.#}% {Noun}";
                case StatUnit.Sooner:
                    return $"{effect / (1.0f + effect) * 100.0f:0.#}% {Noun}{HandedOn(points)}";
                default:
                    return $"+{effect:0.##} {Noun}";
            }
        }

        private string HandedOn(int points)
        {
            int past = Past(points);
            return past > 0 ? ", " + StatCatalog.Get(Then.Value).Describe(past) : string.Empty;
        }
    }

    /// <summary>
    /// THE STATS (owner, 2026-10-14: "I want to add all of these stats to the stats page ... and make them actually effect the character as the
    /// stat describes ... if the stat describes something that isnt in the game just add it"; Dodge Efficiency taken back out; Flight Speed and
    /// Vehicle Handling added to the list, their mechanics later). What a point is worth is mine, first values to tune.
    ///
    /// ENDLESS (owner, 2026-12-15: "uncap anything that isnt unbeatable this game is an infinite grind and i want the grind to be worth it, it
    /// should feel op but someone who also put the same amount of hours in should be a reasonable opponent"). A point always does something:
    /// what cannot go up for ever (how fast an arm swings) hands its further points on to the damage it goes with, or creeps on towards a most.
    /// THE RULE THAT KEEPS IT FAIR: an endless stat that attacks has an endless one that answers it (ArmourRules), and no two endless attack
    /// stats are ever multiplied: they are added (speed's points become damage points). Multiplied, two equals at level 1,000 would kill each
    /// other in a blow. docs/STATS.md.
    /// </summary>
    public static class StatCatalog
    {
        private static readonly StatDefinition[] List =
        {
            // --- Vitals ---
            new StatDefinition(StatId.MaxHealth, "max-health", "Max Health", StatGroup.Vitals,
                "Total amount of health you can have.", 10.0f, float.MaxValue, StatUnit.Amount, "health"),
            new StatDefinition(StatId.HealthRegen, "health-regen", "Health Regen", StatGroup.Vitals,
                "How quickly your health recovers over time.", 0.25f, float.MaxValue, StatUnit.PerSecond, "health"),
            new StatDefinition(StatId.MaxStamina, "max-stamina", "Max Stamina", StatGroup.Vitals,
                "Total stamina for dodging, sprinting, attacking, and parkour.", 10.0f, float.MaxValue, StatUnit.Amount, "stamina"),
            new StatDefinition(StatId.StaminaRegen, "stamina-regen", "Stamina Regen", StatGroup.Vitals,
                "How quickly your stamina recovers.", 0.04f, float.MaxValue, StatUnit.Percent, "stamina regen"),
            new StatDefinition(StatId.MaxMana, "max-mana", "Max Mana", StatGroup.Vitals,
                "Total mana for casting spells.", 10.0f, float.MaxValue, StatUnit.Amount, "mana"),
            new StatDefinition(StatId.ManaRegen, "mana-regen", "Mana Regen", StatGroup.Vitals,
                "How quickly your mana recovers.", 0.05f, float.MaxValue, StatUnit.Percent, "mana regen"),

            // --- Melee (and what goes with every attack) ---
            new StatDefinition(StatId.MeleeDamage, "melee-damage", "Melee Damage", StatGroup.Melee,
                "Increases damage dealt with swords and melee weapons.", 0.02f, float.MaxValue, StatUnit.Percent, "melee damage"),
            new StatDefinition(StatId.MeleeSpeed, "melee-speed", "Melee Speed", StatGroup.Melee,
                "Makes your melee attacks faster; past +60% each point adds melee damage.", 0.015f, 0.6f, StatUnit.Percent, "melee speed",
                then: StatId.MeleeDamage),
            new StatDefinition(StatId.ArmorPenetration, "armor-penetration", "Armor Penetration", StatGroup.Melee,
                "Melee, guns and magic: reduces the effectiveness of enemy armor, magic resistance and block chance.", 5.0f, float.MaxValue,
                StatUnit.Against, "penetration", everyAttack: true),

            // --- Guns ---
            new StatDefinition(StatId.FirearmDamage, "firearm-damage", "Firearm Damage", StatGroup.Guns,
                "Increases damage dealt with guns.", 0.02f, float.MaxValue, StatUnit.Percent, "firearm damage"),
            new StatDefinition(StatId.FireRate, "fire-rate", "Fire Rate", StatGroup.Guns,
                "Increases how fast guns fire; past +60% each point adds firearm damage.", 0.015f, 0.6f, StatUnit.Percent, "fire rate",
                then: StatId.FirearmDamage),
            new StatDefinition(StatId.ReloadSpeed, "reload-speed", "Reload Speed", StatGroup.Guns,
                "How quickly you reload guns.", 0.02f, 0.75f, StatUnit.Percent, "reload speed", most: 2.0f),
            new StatDefinition(StatId.Accuracy, "accuracy", "Accuracy", StatGroup.Guns,
                "Less bullet spread and less recoil, and the gun settles faster after a shot.", 0.02f, 1.0f, StatUnit.Percent, "less spread and recoil"),

            // --- Magic ---
            new StatDefinition(StatId.SpellPower, "spell-power", "Spell Power", StatGroup.Magic,
                "Increases damage (and healing) of spells.", 0.02f, float.MaxValue, StatUnit.Percent, "spell power"),
            new StatDefinition(StatId.CastSpeed, "cast-speed", "Cast Speed", StatGroup.Magic,
                "Makes spells cast faster; past +60% each point adds spell power.", 0.015f, 0.6f, StatUnit.Percent, "cast speed",
                then: StatId.SpellPower),
            new StatDefinition(StatId.CooldownReduction, "cooldown-reduction", "Cooldown Reduction", StatGroup.Magic,
                "Reduces the cooldown of your abilities and spells; past 75% each point adds spell power.", 0.02f, 3.0f, StatUnit.Sooner,
                "shorter cooldowns", then: StatId.SpellPower),

            // --- Movement ---
            new StatDefinition(StatId.MovementSpeed, "movement-speed", "Movement Speed", StatGroup.Movement,
                "Increases your base running and walking speed.", 0.01f, 0.4f, StatUnit.Percent, "movement speed", most: 1.0f),
            new StatDefinition(StatId.FlightSpeed, "flight-speed", "Flight Speed", StatGroup.Movement,
                "How fast you fly with wings, a jetpack and the like.", 0.01f, 0.5f, StatUnit.Percent, "flight speed", most: 1.0f),
            new StatDefinition(StatId.VehicleHandling, "vehicle-handling", "Vehicle Handling", StatGroup.Movement,
                "Improves steering, acceleration, and overall control of ground and flying vehicles.",
                0.02f, 1.0f, StatUnit.Percent, "handling", inGame: false),

            // --- Defense ---
            new StatDefinition(StatId.Armor, "armor", "Armor", StatGroup.Defense,
                "Physical resistance: reduces damage taken from melee attacks and bullets.", 5.0f, float.MaxValue, StatUnit.Rating, "armour"),
            new StatDefinition(StatId.MagicResistance, "magic-resistance", "Magic Resistance", StatGroup.Defense,
                "Reduces damage taken from spells.", 5.0f, float.MaxValue, StatUnit.Rating, "resistance"),
            new StatDefinition(StatId.Stability, "stability", "Stability", StatGroup.Defense,
                "Makes you harder to stagger or interrupt while attacking, blocking, or casting.", 0.03f, 0.75f, StatUnit.Percent, "stability", most: 0.99f),
            new StatDefinition(StatId.BlockChance, "block-chance", "Block Chance", StatGroup.Defense,
                "Chance to fully block or deflect attacks (including bullets) from in front while holding block.", 5.0f, float.MaxValue,
                StatUnit.Chance, "block chance"),
        };

        public static IReadOnlyList<StatDefinition> All => List;

        public static int Count => List.Length;

        public static StatDefinition Get(StatId id) => List[(int)id];

        private static readonly StatDefinition[][] HandedOnTo = WhoHandsOnTo();

        private static StatDefinition[][] WhoHandsOnTo()
        {
            var to = new StatDefinition[List.Length][];
            for (int i = 0; i < to.Length; i++)
            {
                to[i] = System.Array.FindAll(List, stat => stat.Then.HasValue && (int)stat.Then.Value == i);
            }
            return to;
        }

        /// <summary>The stats whose points past their own cap count towards <paramref name="id"/> (<see cref="StatDefinition.Then"/>).</summary>
        public static StatDefinition[] HandingOnTo(StatId id) => HandedOnTo[(int)id];

        /// <summary>Recoil Control, one stat with Accuracy since 2026-12-17 (the owner: "im not against combining" them): its points in an older save are Accuracy's.</summary>
        private const string OldRecoilKey = "recoil-control";

        public static StatDefinition FindByKey(string key)
        {
            if (key == OldRecoilKey)
            {
                return Get(StatId.Accuracy);
            }
            foreach (StatDefinition stat in List)
            {
                if (stat.Key == key)
                {
                    return stat;
                }
            }
            return null;
        }
    }
}
