using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace CityX.Tests
{
    /// <summary>
    /// What the melee tournament found (MeleeTournament). The .txt: how often each weapon won, how soon it killed and with how much health left, what its
    /// damage was made of, how much its wielders dashed and blocked, and who beat whom. The .csv: every duel, a line each. Both are written from all the
    /// duels so far each time, so a run cut short leaves what it had.
    /// </summary>
    public sealed class MeleeTournamentReport
    {
        /// <summary>What is counted of each of the two in a duel.</summary>
        public enum Tally
        {
            // The damage done, by the kind of blow.
            Light,
            Heavy,
            Backstab,
            Jump,        // a chain brought down out of the air
            Fists,       // the weapon had broken away to nothing

            Swings,
            Reached,     // blows that met the other's body or guard
            Dashes,
            DashesPast,
            Guards,      // times the guard went up
            Blocked,     // blows caught on it, the parried ones among them
            Parried,
            GuardBroken,
        }

        private static readonly Tally[] Tallies = (Tally[])Enum.GetValues(typeof(Tally));
        private static readonly Tally[] Damages = { Tally.Light, Tally.Heavy, Tally.Backstab, Tally.Jump, Tally.Fists };
        private static readonly Tally[] Defences = { Tally.Dashes, Tally.DashesPast, Tally.Guards, Tally.Blocked, Tally.Parried, Tally.GuardBroken };

        /// <summary>One of the two in a duel: his weapon, and what he did.</summary>
        public sealed class Side
        {
            private readonly float[] _counted = new float[Tallies.Length];

            public string Weapon;
            public float HealthLeft;

            public float this[Tally of]
            {
                get => _counted[(int)of];
                set => _counted[(int)of] = value;
            }

            public float Damage => Damages.Sum(kind => this[kind]);
        }

        public sealed class Duel
        {
            public int Round;
            public int Seed;
            public float Seconds;
            public bool OutOfTime;
            public Side North;
            public Side South;

            /// <summary>Null for a draw.</summary>
            public Side Winner;

            public Side[] Both => new[] { North, South };
        }

        /// <summary>One weapon's duels added up.</summary>
        private sealed class Standing
        {
            public string Weapon;
            public int Duels;
            public int Won;
            public int Drawn;
            public int Kills;
            public float KillSeconds;
            public float HealthLeft;
            public readonly Side Did = new Side();

            public float ShareWon => (Won + 0.5f * Drawn) / Duels;
        }

        private static readonly string[] Titles =
        {
            "won %", "won", "lost", "drawn", "kill s", "health left", "damage", "light %", "heavy %", "backstab %", "jump %", "fists %",
            "swings", "reached %", "dashes", "past", "guards", "blocked", "parried", "broken",
        };

        private const int NameWidth = 18;

        /// <summary>A pair is one-sided when one has won this share of them, of at least <see cref="OneSidedDuels"/>.</summary>
        private const float OneSidedShare = 0.8f;

        private const int OneSidedDuels = 4;

        private readonly List<Duel> _duels = new List<Duel>();

        public int Fought => _duels.Count;

        public void Add(Duel duel) => _duels.Add(duel);

        /// <summary>All the damage <paramref name="weapon"/> did.</summary>
        public float DamageOf(string weapon) => _duels.SelectMany(duel => duel.Both).Where(side => side.Weapon == weapon).Sum(side => side.Damage);

        /// <summary>
        /// Writes <paramref name="path"/>.txt and .csv: under <paramref name="heading"/> (what was fought, and how), and with what the log complained of
        /// meanwhile.
        /// </summary>
        public void Write(string path, string heading, IReadOnlyCollection<string> errors)
        {
            List<Standing> standings = Standings();
            var text = new StringBuilder();
            text.AppendLine(heading);
            WriteStandings(text, standings);
            WriteWhoBeatWhom(text, standings);
            text.AppendLine().AppendLine($"ERRORS IN THE LOG MEANWHILE: {errors.Count}");
            foreach (string error in errors)
            {
                text.AppendLine(error);
            }
            File.WriteAllText(path + ".txt", text.ToString());
            File.WriteAllText(path + ".csv", DuelByDuel());
        }

        private List<Standing> Standings()
        {
            var all = new Dictionary<string, Standing>();
            foreach (Duel duel in _duels)
            {
                foreach (Side side in duel.Both)
                {
                    if (!all.TryGetValue(side.Weapon, out Standing standing))
                    {
                        all[side.Weapon] = standing = new Standing { Weapon = side.Weapon };
                    }
                    standing.Duels++;
                    standing.Drawn += duel.Winner == null ? 1 : 0;
                    if (duel.Winner == side)
                    {
                        standing.Won++;
                        standing.HealthLeft += side.HealthLeft;
                        standing.Kills += duel.OutOfTime ? 0 : 1;
                        standing.KillSeconds += duel.OutOfTime ? 0.0f : duel.Seconds;
                    }
                    foreach (Tally of in Tallies)
                    {
                        standing.Did[of] += side[of];
                    }
                }
            }
            return all.Values.OrderByDescending(standing => standing.ShareWon).ThenBy(standing => standing.Weapon, StringComparer.Ordinal).ToList();
        }

        private static void WriteStandings(StringBuilder text, List<Standing> standings)
        {
            text.AppendLine().AppendLine("HOW OFTEN EACH WON (a draw is half a win). The seconds to a kill and the health left are those of the duels it won; from the damage on, a duel's average:");
            WriteRow(text, string.Empty, Titles);
            for (int i = 0; i < standings.Count; i++)
            {
                Standing its = standings[i];
                var cells = new List<float>
                {
                    100.0f * its.ShareWon, its.Won, its.Duels - its.Won - its.Drawn, its.Drawn,
                    its.KillSeconds / Math.Max(its.Kills, 1), its.HealthLeft / Math.Max(its.Won, 1), its.Did.Damage / its.Duels,
                };
                cells.AddRange(Damages.Select(kind => 100.0f * its.Did[kind] / Math.Max(its.Did.Damage, 1.0f)));
                cells.Add(its.Did[Tally.Swings] / its.Duels);
                cells.Add(100.0f * its.Did[Tally.Reached] / Math.Max(its.Did[Tally.Swings], 1.0f));
                cells.AddRange(Defences.Select(of => its.Did[of] / its.Duels));
                WriteRow(text, Named(standings, i), cells.Select(cell => Number(cell, "0.#")).ToList());
            }
        }

        private void WriteWhoBeatWhom(StringBuilder text, List<Standing> standings)
        {
            const int Width = 5;
            text.AppendLine().AppendLine("WHO BEAT WHOM: how many in a hundred of their duels the one on the left won against each number:");
            text.Append(' ', NameWidth);
            for (int i = 0; i < standings.Count; i++)
            {
                text.Append((i + 1).ToString().PadLeft(Width));
            }
            text.AppendLine();
            var oneSided = new List<string>();
            for (int i = 0; i < standings.Count; i++)
            {
                text.Append(Named(standings, i).PadRight(NameWidth));
                foreach (Standing other in standings)
                {
                    float share = ShareWonAgainst(standings[i].Weapon, other.Weapon, out int fought);
                    text.Append((fought > 0 ? Number(100.0f * share, "0") : "-").PadLeft(Width));
                    if (fought >= OneSidedDuels && share >= OneSidedShare)
                    {
                        oneSided.Add($"{standings[i].Weapon} beat {other.Weapon}: {Number(100.0f * share, "0")} % of {fought}");
                    }
                }
                text.AppendLine();
            }
            text.AppendLine().AppendLine($"ONE-SIDED PAIRS ({Number(100.0f * OneSidedShare, "0")} % or more): {oneSided.Count}");
            foreach (string pair in oneSided)
            {
                text.AppendLine(pair);
            }
        }

        private float ShareWonAgainst(string weapon, string other, out int fought)
        {
            float won = 0.0f;
            fought = 0;
            foreach (Duel duel in _duels)
            {
                if ((duel.North.Weapon == weapon && duel.South.Weapon == other) || (duel.North.Weapon == other && duel.South.Weapon == weapon))
                {
                    fought++;
                    won += duel.Winner == null ? 0.5f : duel.Winner.Weapon == weapon ? 1.0f : 0.0f;
                }
            }
            return won / Math.Max(fought, 1);
        }

        private string DuelByDuel()
        {
            var lines = new StringBuilder("round,seed,winner,seconds,out_of_time");
            foreach (string side in new[] { "north", "south" })
            {
                lines.Append($",{side},{side}_health_left");
                foreach (Tally of in Tallies)
                {
                    lines.Append($",{side}_{of}");
                }
            }
            lines.AppendLine();
            foreach (Duel duel in _duels)
            {
                lines.Append($"{duel.Round},{duel.Seed},{(duel.Winner != null ? duel.Winner.Weapon : "draw")},{Number(duel.Seconds, "0.00")},{(duel.OutOfTime ? 1 : 0)}");
                foreach (Side side in duel.Both)
                {
                    lines.Append($",{side.Weapon},{Number(side.HealthLeft, "0.0")}");
                    foreach (Tally of in Tallies)
                    {
                        lines.Append(',').Append(Number(side[of], "0.#"));
                    }
                }
                lines.AppendLine();
            }
            return lines.ToString();
        }

        private static string Named(List<Standing> standings, int place) => $"{place + 1,2} {standings[place].Weapon}";

        private static void WriteRow(StringBuilder text, string name, IReadOnlyList<string> cells)
        {
            text.Append(name.PadRight(NameWidth));
            for (int i = 0; i < cells.Count; i++)
            {
                text.Append("  ").Append(cells[i].PadLeft(Math.Max(Titles[i].Length, 5)));
            }
            text.AppendLine();
        }

        private static string Number(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
    }
}
