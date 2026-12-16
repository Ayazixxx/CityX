using System;

namespace CityX.Core
{
    /// <summary>What a blow is made of, beyond its kind, for the species it does more to: said by whatever strikes (DamageContext.MadeOf).</summary>
    public enum BlowElement
    {
        None,
        Water,
        Electricity,
    }

    /// <summary>What a thing swallowed is: each species is healed by its own.</summary>
    public enum Nourishment
    {
        Food,
        Oil,
    }

    /// <summary>
    /// WHAT A SPECIES IS GOOD AND BAD AT (docs/SPECIES.md "What each can do"; the owner's, 2026-12-14 to 16). One species at a time: only the robot has
    /// anything yet. Every rule about a species is asked here, so nothing else names one.
    /// </summary>
    public static class SpeciesTraits
    {
        /// <summary>How many times over water and electricity hurt a robot. The owner's weakness, my number: they have not picked one.</summary>
        public const float RobotElementTimes = 1.25f;

        private static readonly string[] None = Array.Empty<string>();

        private static readonly string[] RobotLines =
        {
            "+ Cannot be poisoned or set on fire",
            "- Water and electricity hurt 25% more",
            "- Only oil and healing spells heal you",
        };

        /// <summary>How many times over a blow of <paramref name="element"/> hurts <paramref name="species"/>.</summary>
        public static float DamageTimes(string species, BlowElement element)
        {
            return element != BlowElement.None && species == Species.Robot ? RobotElementTimes : 1.0f;
        }

        /// <summary>Whether poison takes hold of it. A poisoned blow itself still hurts.</summary>
        public static bool CanBePoisoned(string species) => species != Species.Robot;

        /// <summary>Whether it catches fire, or burns standing in one. A fireball itself still hurts.</summary>
        public static bool CatchesFire(string species) => species != Species.Robot;

        /// <summary>Whether swallowing <paramref name="nourishment"/> heals it.</summary>
        public static bool IsHealedBy(string species, Nourishment nourishment)
        {
            return nourishment == (species == Species.Robot ? Nourishment.Oil : Nourishment.Food);
        }

        /// <summary>What the creator says of it, a line each: + what it is good at, - what it is bad at. None for a species with nothing of its own yet.</summary>
        public static string[] Lines(string species) => species == Species.Robot ? RobotLines : None;
    }
}
