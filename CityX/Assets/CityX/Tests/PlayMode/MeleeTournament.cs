using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Tally = CityX.Tests.MeleeTournamentReport.Tally;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: EVERY MELEE WEAPON AGAINST EVERY OTHER (docs/MELEE_COMBOS.md; owner, 2026-12-02: "do a melee weapons balance test too make all the
    /// melee weapons 1v1 eachother with dash on and blocks and see which ones are the strongest and usually win"). Two of the swordsman's bodies, alike
    /// but for the weapon and the way it is fought with (DuelistStyle.ForWeapon), dashes and guards on, fight until one is dead or the time is up, by the
    /// game's own combat. What came of it is written to Logs/Benchmark/melee-tournament.txt and .csv as it goes (MeleeTournamentReport). Explicit;
    /// it takes no graphics:
    ///   ./tools/unity_tests.ps1 -Platform PlayMode -Filter CityX.Tests.MeleeTournament -TimeoutMinutes 90
    /// </summary>
    [Explicit("a measurement")]
    public sealed class MeleeTournament
    {
        /// <summary>Set to how many duels each pair fights (6). They go in twos: the second is the first with the places, and the dice that go with them, swapped.</summary>
        private const string RoundsVariable = "CITYX_TOURNAMENT_ROUNDS";

        /// <summary>Set to a comma-separated list of item ids for only those to fight (into files of their own).</summary>
        private const string WeaponsVariable = "CITYX_TOURNAMENT_WEAPONS";

        /// <summary>Set to 0 for swings without an enemy's tell, as a player's are (into files of their own).</summary>
        private const string TellsVariable = "CITYX_TOURNAMENT_TELLS";

        /// <summary>Set to how many duels are fought side by side (8).</summary>
        private const string ArenasVariable = "CITYX_TOURNAMENT_ARENAS";

        /// <summary>Out of reach of everything a duel does: nobody's blow, sound or search comes near the next one.</summary>
        private const float ArenaMetres = 80.0f;

        private const float StartApartMetres = 8.0f;

        /// <summary>The time limit: whoever has more health left then has won.</summary>
        private const float DuelSeconds = 120.0f;

        /// <summary>...unless it is by less than this: a draw.</summary>
        private const float DrawWithinHealth = 1.0f;

        private const int WriteEveryDuels = 25;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<string> _errors = new List<string>();
        private GameObject _body;
        private Inventory _items;
        private bool _tells;

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= Heard;
            LogAssert.ignoreFailingMessages = false;
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            ClearTheGround();
        }

        private void Heard(string message, string trace, LogType type)
        {
            if ((type == LogType.Exception || type == LogType.Error) && _errors.Count < 100)
            {
                _errors.Add($"{type} {message} @ {trace.Split('\n')[0].Trim()}");
            }
        }

        /// <summary>One of the two in a duel: his body, and what he has done.</summary>
        private sealed class Duelist
        {
            public GameObject Body;
            public SwordsmanBrain Brain;
            public PlayerVitals Vitals;
            public MeleeTournamentReport.Side Did;

            private float _health;
            private bool _bareHanded;

            public void Fight(Duelist other)
            {
                Brain.Target = other.Vitals;
                _health = Vitals.Health;
                Vitals.Damaged += amount =>
                {
                    other.Did[KindOfBlow(other.Brain)] += _health - Vitals.Health;   // (what the last blow took, not what it would have)
                    _health = Vitals.Health;
                };
                Vitals.GuardStruck += from => Did[Tally.Blocked]++;
                Vitals.Deflected += (from, kind) => Did[Tally.Blocked]++;
                Vitals.Parried += from => Did[Tally.Parried]++;
                Vitals.GuardBroken += () => Did[Tally.GuardBroken]++;
                Brain.Combat.AttackStarted += attack => Did[Tally.Swings]++;
                Brain.Combat.AttackHit += target => Did[Tally.Reached]++;
            }

            private static Tally KindOfBlow(SwordsmanBrain striker)
            {
                if (striker.FightsWithFists) return Tally.Fists;
                if (DamageContext.Critical) return Tally.Backstab;
                SoulsSwordCombat his = striker.Combat;
                return his.CurrentAttack == his.HeavyAttack ? Tally.Heavy : his.CurrentAttack == his.ChainAirAttack ? Tally.Jump : Tally.Light;
            }

            /// <summary>Every frame: his health as it stands between blows, and, his weapon broken away to nothing, his fists fought with as fists are.</summary>
            public void Watch()
            {
                _health = Vitals.Health;
                if (Brain.FightsWithFists && !_bareHanded)
                {
                    _bareHanded = true;
                    Brain.FightBy(null);
                }
            }

            public MeleeTournamentReport.Side Finish()
            {
                Did.HealthLeft = Vitals.Health;
                Did[Tally.Dashes] = Brain.Dashes;
                Did[Tally.DashesPast] = Brain.DashesPast;
                Did[Tally.Guards] = Brain.GuardsRaised;
                return Did;
            }
        }

        /// <summary>A duel being fought.</summary>
        private sealed class Bout
        {
            public int Round;
            public int Seed;
            public Duelist North;
            public Duelist South;
            public float Began;

            private bool OutOfTime => Time.time - Began >= DuelSeconds;

            /// <summary>One more frame of it; what came of it once it is over, null until then.</summary>
            public MeleeTournamentReport.Duel Watch()
            {
                North.Watch();
                South.Watch();
                bool killed = North.Vitals.IsDead || South.Vitals.IsDead;
                if (!killed && !OutOfTime)
                {
                    return null;
                }
                float ahead = North.Vitals.Health - South.Vitals.Health;
                bool drawn = killed ? North.Vitals.IsDead && South.Vitals.IsDead : Mathf.Abs(ahead) < DrawWithinHealth;
                return new MeleeTournamentReport.Duel
                {
                    Round = Round,
                    Seed = Seed,
                    Seconds = Time.time - Began,
                    OutOfTime = !killed,
                    North = North.Finish(),
                    South = South.Finish(),
                    Winner = drawn ? null : ahead > 0.0f ? North.Did : South.Did,
                };
            }
        }

        [UnityTest]
        [Timeout(90 * 60 * 1000)]
        public IEnumerator EveryMeleeWeaponAgainstEveryOther()
        {
#if UNITY_EDITOR
            _body = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Swordsman.prefab");
            _items = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>();
            _tells = Environment.GetEnvironmentVariable(TellsVariable) != "0";
            int rounds = NumberFrom(RoundsVariable, 6), arenas = NumberFrom(ArenasVariable, 8);
            string only = Environment.GetEnvironmentVariable(WeaponsVariable);
            string[] weapons = string.IsNullOrWhiteSpace(only) ? EveryMeleeWeapon() : only.Split(',').Select(id => id.Trim()).ToArray();
            foreach (string weapon in weapons)
            {
                Assert.IsNotNull(_items.PrefabForItem(weapon), $"there is no item {weapon}");
            }

            // Round by round, so that a run cut short has every pair as often.
            var waiting = new Queue<(int Round, int One, int Other)>();
            for (int round = 0; round < rounds; round++)
            {
                for (int one = 0; one < weapons.Length; one++)
                {
                    for (int other = one + 1; other < weapons.Length; other++)
                    {
                        waiting.Enqueue((round, one, other));
                    }
                }
            }
            int duels = waiting.Count;
            string folder = Path.Combine(Application.dataPath, "..", "Logs", "Benchmark");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "melee-tournament" + (_tells ? string.Empty : "-no-tells") + (string.IsNullOrWhiteSpace(only) ? string.Empty : "-some"));
            var report = new MeleeTournamentReport();
            float started = Time.realtimeSinceStartup;

            LogAssert.ignoreFailingMessages = true;   // (heard, and told in the report)
            Application.logMessageReceived += Heard;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(arenas * ArenaMetres * 0.5f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3((arenas + 1) * ArenaMetres, 1.0f, ArenaMetres * 2.0f);
            _made.Add(ground);
            Physics.SyncTransforms();

            var bouts = new Bout[arenas];
            while (report.Fought < duels)
            {
                yield return null;
                for (int arena = 0; arena < arenas; arena++)
                {
                    if (bouts[arena] == null)
                    {
                        if (waiting.Count > 0)
                        {
                            (int round, int one, int other) = waiting.Dequeue();
                            int seed = 1 + (round / 2 * weapons.Length * weapons.Length + one * weapons.Length + other) * 2;   // (the same for both of two rounds)
                            bouts[arena] = Begin(arena, round, weapons[one], weapons[other], seed);
                        }
                        continue;
                    }
                    MeleeTournamentReport.Duel fought = bouts[arena].Watch();
                    if (fought == null)
                    {
                        continue;
                    }
                    report.Add(fought);
                    Remove(bouts[arena].North);
                    Remove(bouts[arena].South);
                    ClearTheGround();
                    bouts[arena] = null;   // (the next begins a frame on, with these two gone)
                    if (report.Fought % WriteEveryDuels == 0 || report.Fought == duels)
                    {
                        string soFar = FormattableString.Invariant($"{report.Fought} of {duels} duels in {(Time.realtimeSinceStartup - started) / 60.0f:0.0} minutes");
                        report.Write(path, $"MELEE TOURNAMENT, {DateTime.Now:yyyy-MM-dd HH:mm}: {soFar}; {weapons.Length} weapons, {rounds} duels a pair, "
                            + $"{DuelSeconds} s at most each; an enemy's tells {(_tells ? "on" : "off")}.", _errors);
                        Debug.Log($"CityX melee tournament: {soFar}");
                        Resources.UnloadUnusedAssets();   // what the bodies gone left behind
                    }
                }
            }
            foreach (string weapon in weapons)
            {
                Assert.Greater(report.DamageOf(weapon), 0.0f, $"{weapon} hurt nobody");
            }
#else
            Assert.Ignore("the prefabs can only be loaded by path inside the editor");
            yield break;
#endif
        }

        private static int NumberFrom(string variable, int otherwise) =>
            int.TryParse(Environment.GetEnvironmentVariable(variable), out int asked) ? Mathf.Max(1, asked) : otherwise;

        /// <summary>All that is swung (MeleeRanking), of the empty bottles one kind.</summary>
        private string[] EveryMeleeWeapon() =>
            _items.ItemPrefabs.Select(entry => entry.ItemId)
                .Where(id => MeleeRanking.IsWeapon(id) && (!GlassBottleKinds.IsBottle(id) || id == GlassBottleKinds.Classic))
                .OrderBy(MeleeRanking.PlaceOf).ToArray();

        private Bout Begin(int arena, int round, string one, string other, int seed)
        {
            bool swapped = round % 2 == 1;
            Vector3 middle = new Vector3((arena + 0.5f) * ArenaMetres, 0.05f, 0.0f), half = Vector3.forward * (StartApartMetres * 0.5f);
            Duelist north = Wake(swapped ? other : one, middle + half, 180.0f, seed);
            Duelist south = Wake(swapped ? one : other, middle - half, 0.0f, seed + 1);
            north.Fight(south);
            south.Fight(north);
            return new Bout { Round = round, Seed = seed, North = north, South = south, Began = Time.time };
        }

        private Duelist Wake(string weapon, Vector3 at, float yaw, int seed)
        {
            var asleep = new GameObject("Asleep");
            asleep.SetActive(false);
            GameObject body = Object.Instantiate(_body, at, Quaternion.Euler(0.0f, yaw, 0.0f), asleep.transform);
            body.name = weapon;
            _made.Add(body);
            Object.DestroyImmediate(body.GetComponent<Dismemberer>());   // (it only takes a dead body apart)
            body.AddComponent<CarriedLoot>();   // a bottle broken to nothing is followed by his fists, as a hobo's is
            var brain = body.GetComponent<SwordsmanBrain>();
            brain.SwordPrefab = _items.PrefabForItem(weapon);
            brain.BladeItemId = weapon;
            brain.Wearing = new GameObject[0];   // no armour
            brain.CanDash = true;
            brain.XpReward = 0;
            brain.Seed = seed;
            body.transform.SetParent(null, true);
            Object.Destroy(asleep);

            EnemyPack.Leave(body.transform);   // one enemy's blow does nothing to another of the pack
            SoulsSwordCombat combat = brain.Combat;
            Assert.IsTrue(combat != null && combat.IsEquipped, $"setup: {weapon} is not in his hand");
            if (!_tells)
            {
                combat.TelegraphLightSeconds = combat.TelegraphChainedSeconds = combat.TelegraphHeavySeconds = 0.0f;
            }
            brain.FightBy(StyleFor(weapon, combat));
            var dice = new System.Random(seed);
            var vitals = body.GetComponent<PlayerVitals>();
            vitals.Roll = () => (float)dice.NextDouble();
            return new Duelist { Body = body, Brain = brain, Vitals = vitals, Did = new MeleeTournamentReport.Side { Weapon = weapon } };
        }

        /// <summary>
        /// As the weapon is fought with in the game, with one thing changed in the swordsman's way: he waits for whoever he fights to come into his reach, and
        /// two of him would circle each other till the time was up. So he steps in to cut, from as far off as his weapon reaches.
        /// </summary>
        private static DuelistStyle StyleFor(string weapon, SoulsSwordCombat combat)
        {
            DuelistStyle style = DuelistStyle.ForWeapon(weapon);
            if (style != DuelistStyle.Swordsman)
            {
                return style;
            }
            style = style.Copy();
            style.StepsInToCut = true;
            style.StrikeMetres *= combat.Reach / combat.ReachMetres;
            style.EngageMetres += style.StrikeMetres - DuelistStyle.Swordsman.StrikeMetres;
            return style;
        }

        private void Remove(Duelist duelist)
        {
            _made.Remove(duelist.Body);
            Object.Destroy(duelist.Body);
        }

        /// <summary>The weapon a beaten one let go of.</summary>
        private static void ClearTheGround()
        {
            foreach (DroppedItem lying in Object.FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
            {
                Object.Destroy(lying.gameObject);
            }
        }
    }
}
