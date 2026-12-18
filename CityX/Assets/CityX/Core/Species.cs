using System;

namespace CityX.Core
{
    /// <summary>
    /// What a character is (docs/GAME_DESIGN.md, the owner's list): chosen when it is made, kept in its save and shown to everyone. The first
    /// eight can be played; the rest stand in the creator's list as coming soon (owner, 2026-12-15). What each is good and bad at: <see cref="SpeciesTraits"/>.
    /// </summary>
    public static class Species
    {
        public const string Human = "human";
        public const string Lizard = "lizard";
        public const string Plastivore = "plastivore";
        public const string Robot = "robot";
        public const string Cyclops = "cyclops";
        public const string Cactarian = "cactarian";
        public const string Phantom = "phantom";
        public const string Beast = "beast";

        /// <summary>One line of the creator's SPECIES page.</summary>
        public readonly struct Entry
        {
            public readonly string Key;
            public readonly string Label;
            public readonly bool Playable;

            public Entry(string key, string label, bool playable)
            {
                Key = key;
                Label = label;
                Playable = playable;
            }
        }

        /// <summary>Every species, in the order the creator lists them. Saves hold the key, so a key never changes.</summary>
        public static readonly Entry[] All =
        {
            new Entry(Human, "HUMAN", playable: true),
            new Entry(Lizard, "LIZARD PERSON", playable: true),
            new Entry(Plastivore, "PLASTIVORE", playable: true),
            new Entry(Robot, "ROBOT", playable: true),
            new Entry(Cyclops, "CYCLOPS", playable: true),
            new Entry(Cactarian, "CACTARIAN", playable: true),
            new Entry(Phantom, "PHANTOM", playable: true),
            new Entry(Beast, "BEAST", playable: true),
            new Entry("angel", "ANGEL", playable: false),
            new Entry("demon", "DEMON", playable: false),
        };

        /// <summary>Whether a character can be this: one of the list's keys, and not one still coming.</summary>
        public static bool IsPlayable(string key)
        {
            return Array.Exists(All, entry => entry.Playable && entry.Key == key);
        }

        /// <summary><paramref name="key"/> when it can be played, human otherwise (a save from before there were species, or a key nobody knows).</summary>
        public static string OrHuman(string key) => IsPlayable(key) ? key : Human;
    }
}
