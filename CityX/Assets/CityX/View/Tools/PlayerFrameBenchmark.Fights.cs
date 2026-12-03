#if CITYX_BENCH
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using CityX.Character;
using Unity.Profiling;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Random = UnityEngine.Random;

namespace CityX.View
{
    // -bench-fights "0,10,20,30,40,50,60": hobos fighting each other in the street, each number of them in turn (owner, 2026-12-03: "do tests with 10
    // people fighting then 20 people fighting then 30 people fighting, and so on and so on and test the lag ... have the people fighting have full
    // outfits you can use the hobos"). Every look with every weapon, fully dressed, in pairs set on each other (a pair each, so nobody waits for a
    // turn), their blows landing though they are one pack (EnemyPack.FightsItself), health put back every frame and stamina without end: the
    // number stays and they never rest. One fixed camera holds the biggest fight, by day, from the same seeds every run; the player stands under
    // it, out of the picture.
    //
    // Each number is timed for -bench-fight-seconds (12) twice, from the same start: every enemy in full, then those far off worked out less
    // (NpcDetail); -bench-npcdetail 0 or 1 does the one or the other alone. -bench-fight-calm: the same hobos with nobody to fight, as they stand
    // about the streets. Written to fights-result.txt beside bench-result.txt, with the screen of the biggest fight (fights-*.bmp). A development
    // build (PerfBuild.BuildBenchmarkPlayerProfiled) also records two seconds of each fight (fights-*.raw, for ProfileReport).
    public sealed partial class PlayerFrameBenchmark
    {
        private const int FightSeed = 20261203;

        private const float FightSettleSeconds = 4.0f, FightProfileSeconds = 2.0f;

        /// <summary>How far from their pair's middle the two start, metres.</summary>
        private const float FightersApart = 1.3f;

        /// <summary>The engine's own counts, averaged over the frames timed; a build may not keep them all.</summary>
        private static readonly (ProfilerCategory of, string name)[] Counters =
        {
            (ProfilerCategory.Render, "Draw Calls Count"), (ProfilerCategory.Render, "SetPass Calls Count"), (ProfilerCategory.Render, "Shadow Casters Count"),
            (ProfilerCategory.Render, "Visible Skinned Meshes Count"), (ProfilerCategory.Render, "Triangles Count"),
            (ProfilerCategory.Memory, "System Used Memory"),
        };

        private sealed class FightStage
        {
            public int Fighters;
            public bool Thinned;
            public Phase Phase;
            public float Mean, Median, SlowestHundredth, Worst;
            public double GarbageMb;
            public int Swings, Blows, Guards, Dashes, Standing, Full, Light, Unseen;

            /// <summary>What a frame with a pair of them made and dressed in it took for that, ms: all of them, and the worst.</summary>
            public double SpawnMs, SpawnWorstMs;

            public readonly double[] Counted = new double[Counters.Length];

            public string Who => $"{Fighters,8}  {(Thinned ? "less" : "in full"),-8}";
            public double Main => Phase.CpuMain / Math.Max(1, Phase.TimingSamples);
            public double Render => Phase.CpuRender / Math.Max(1, Phase.TimingSamples);
            public double Gpu => Phase.Gpu / Math.Max(1, Phase.TimingSamples);

            public string Count(int counter, double per = 1.0) => Counted[counter] < 0.0 ? "-" : (Counted[counter] / per).ToString("0");
        }

        private readonly List<PlayerVitals> _fighters = new List<PlayerVitals>();
        private readonly ProfilerRecorder[] _counters = new ProfilerRecorder[Counters.Length];

        /// <summary>The stage being timed, or null.</summary>
        private FightStage _timed;

        private void Update()
        {
            foreach (PlayerVitals fighter in _fighters)
            {
                if (fighter != null && fighter.Health < fighter.MaxHealth) fighter.Heal(fighter.MaxHealth);
            }
            if (_timed != null)
            {
                for (int i = 0; i < _counters.Length; i++)
                {
                    if (_counters[i].Valid) _timed.Counted[i] += _counters[i].LastValue;
                }
            }
        }

        private static List<int> FightSizes()
        {
            var sizes = new List<int>();
            foreach (string part in (Arg("-bench-fights") ?? "").Split(','))
            {
                if (int.TryParse(part, out int size) && size >= 0) sizes.Add(size);
            }
            return sizes.Count > 0 ? sizes : new List<int> { 0, 10, 20, 30, 40, 50, 60 };
        }

        private IEnumerator MeasureFights(StringBuilder sb, PlayerLocomotion locomotion)
        {
            List<int> sizes = FightSizes();
            int most = Mathf.Max(sizes.ToArray());
            float seconds = ArgSeconds("-bench-fight-seconds", 12.0f);
            var spawner = FindFirstObjectByType<MobSpawner>();
            Camera camera = Camera.main;
            if (spawner == null || spawner.HoboPrefabs.Length == 0 || camera == null)
            {
                sb.AppendLine("no hobos in this scene (MobSpawner.HoboPrefabs) or no camera: no fights");
                yield break;
            }
            spawner.SetSpawning(false);
            EnemyPack.FightsItself = true;
            DuelistMind.EveryoneStepsIn = true;
            if (Arg("-bench-vsync") == null) QualitySettings.vSyncCount = 0;
            if (Arg("-bench-fps") == null) Application.targetFrameRate = -1;
            var sky = FindFirstObjectByType<DayNightCycle>();
            if (sky != null)
            {
                sky.Running = false;
                sky.TimeOfDay = SkyCycle.DaySeconds * 0.35f;
            }
            locomotion.GetComponent<PlayerVitals>().InfiniteHealth = true;

            FightGround ground = GoWhereTheFightIs(locomotion, (most + 1) / 2, camera);
            if (ground == null)
            {
                sb.AppendLine("no open ground near the spawn: no fights");
                yield break;
            }
            sb.AppendLine($"Fights at {ground.Stand.x:0},{ground.Stand.z:0} looking along {Quaternion.LookRotation(ground.Ahead).eulerAngles.y:0} degrees: room for " +
                          $"{ground.Pairs.Count} pairs in view, the furthest {Vector3.Distance(ground.Eye, ground.Pairs[ground.Pairs.Count - 1]):0} m off. vSync " +
                          $"{QualitySettings.vSyncCount}, cap {Application.targetFrameRate}, battery {SystemInfo.batteryStatus} (a laptop on its battery holds its frames back)");
            yield return Stand(locomotion, 5.0f);

            string only = Arg("-bench-npcdetail");
            var details = new StringBuilder();
            var stages = new List<FightStage>();
            foreach (int size in sizes)
            {
                for (int thinned = only == "1" ? 1 : 0; thinned <= (only == "0" ? 0 : 1); thinned++)
                {
                    var stage = new FightStage { Fighters = size, Thinned = thinned == 1 };
                    yield return FightOf(stage, seconds, ground, spawner.HoboPrefabs, locomotion, details, size == most);
                    stages.Add(stage);
                }
            }
            NpcDetail.On = true;
            EnemyPack.FightsItself = false;
            DuelistMind.EveryoneStepsIn = false;
            WriteTheTables(sb, stages, seconds);
            sb.Append(details);
            File.WriteAllText(Path.Combine(Application.dataPath, "..", "fights-result.txt"), sb.ToString());
        }

        /// <summary>The player (lifted out of the way while the ground is looked over) under the fixed camera.</summary>
        private static FightGround GoWhereTheFightIs(PlayerLocomotion locomotion, int pairs, Camera camera)
        {
            Transform body = locomotion.transform;
            Vector3 from = body.position;
            var controller = locomotion.GetComponent<CharacterController>();
            controller.enabled = false;
            body.position = from + Vector3.up * 300.0f;
            Physics.SyncTransforms();
            FightGround ground = FindFightGround(from, pairs, camera);
            body.position = ground != null ? ground.Stand + Vector3.up * 0.05f : from;
            Physics.SyncTransforms();
            controller.enabled = true;
            if (ground != null)
            {
                var follow = FindFirstObjectByType<ThirdPersonCamera>();
                if (follow != null) follow.enabled = false;
                camera.transform.SetPositionAndRotation(ground.Eye, ground.Look);
            }
            return ground;
        }

        private IEnumerator FightOf(FightStage stage, float seconds, FightGround ground, GameObject[] hobos, PlayerLocomotion locomotion, StringBuilder details,
            bool pictured)
        {
            NpcDetail.On = stage.Thinned;
            Random.InitState(FightSeed + stage.Fighters);
            for (int i = 0; i < stage.Fighters; i += 2)
            {
                long from = Stopwatch.GetTimestamp();
                SetAPairOn(hobos, ground, i, stage.Fighters);
                double took = Ms(Stopwatch.GetTimestamp() - from);
                stage.SpawnMs += took;
                stage.SpawnWorstMs = Math.Max(stage.SpawnWorstMs, took);
                yield return null;
            }
            yield return Stand(locomotion, FightSettleSeconds);

            int swings = 0, blows = 0, guards = Sum(f => f.GuardsRaised), dashes = Sum(f => f.Dashes);
            foreach (PlayerVitals fighter in _fighters)
            {
                fighter.Damaged += _ => blows++;
                var combat = fighter.GetComponent<SoulsSwordCombat>();   // (there since the weapon came out)
                if (combat != null) combat.AttackStarted += _ => swings++;
            }
            for (int i = 0; i < _counters.Length; i++)
            {
                _counters[i] = ProfilerRecorder.StartNew(Counters[i].of, Counters[i].name);
            }
            stage.Phase = new Phase { Name = $"{stage.Fighters} FIGHTING, {(stage.Thinned ? "those far off worked out less" : "everyone in full")}" };
            _timed = stage;
            yield return Measure(locomotion, stage.Phase, seconds, Motion.Standing);
            _timed = null;
            for (int i = 0; i < _counters.Length; i++)
            {
                stage.Counted[i] = _counters[i].Valid ? stage.Counted[i] / Mathf.Max(1, stage.Phase.Frames.Count) : -1.0;
                _counters[i].Dispose();
            }
            (stage.Swings, stage.Blows, stage.Guards, stage.Dashes) = (swings, blows, Sum(f => f.GuardsRaised) - guards, Sum(f => f.Dashes) - dashes);
            stage.Standing = _fighters.FindAll(f => f != null && !f.IsDead).Count;
            (stage.Full, stage.Light, stage.Unseen) = (NpcDetail.CountAt(CrowdTier.Full), NpcDetail.CountAt(CrowdTier.Light), NpcDetail.CountAt(CrowdTier.Unseen));
            Summarise(stage);
            Report(details, stage.Phase, _watchdog);
            yield return MeasureExactly(details, locomotion, ArgSeconds("-bench-exact", 3.0f), Motion.Standing, megabytesASecond: mb => stage.GarbageMb = mb);

            string name = $"fights-{stage.Fighters}-{(stage.Thinned ? "less" : "full")}";
            if (pictured)
            {
                yield return SaveScreen(Path.Combine(Application.dataPath, "..", name + ".bmp"));
            }
            if (Debug.isDebugBuild)
            {
                StartCoroutine(Profile(name, FightProfileSeconds));
                yield return Stand(locomotion, FightProfileSeconds + 0.5f);
            }

            foreach (PlayerVitals fighter in _fighters)
            {
                if (fighter != null) Destroy(fighter.gameObject);
            }
            _fighters.Clear();
            yield return Stand(locomotion, 1.0f);
            yield return Resources.UnloadUnusedAssets();   // whatever meshes were made for them do not count against the next
            yield return Stand(locomotion, 1.0f);
        }

        /// <summary>Two hobos side by side to the camera, each set on the other; a last odd one goes for the one before him.</summary>
        private void SetAPairOn(GameObject[] hobos, FightGround ground, int first, int size)
        {
            for (int i = first; i < Mathf.Min(first + 2, size); i++)
            {
                Vector3 side = Vector3.Cross(Vector3.up, ground.Ahead) * (i % 2 == 0 ? -FightersApart : FightersApart);
                // HoboKinds.All has a look's weapons together; the numbers of looks and weapons share no factor, so each look comes with each weapon.
                int kind = i % HoboKinds.Looks.Length * HoboKinds.Weapons.Length + i % HoboKinds.Weapons.Length;
                GameObject hobo = Instantiate(hobos[kind % hobos.Length], ground.PairAt(i / 2) + side + Vector3.up * 0.05f, Quaternion.LookRotation(-side));
                if (hobo.TryGetComponent(out NpcPersona persona) && hobo.TryGetComponent(out RandomOutfit outfit))
                {
                    persona.Settle(FullyDressed(outfit, FightSeed + i * 1000));
                }
                var vitals = hobo.GetComponent<PlayerVitals>();
                vitals.InfiniteStamina = true;
                _fighters.Add(vitals);
            }
            for (int i = first; i < _fighters.Count && !HasFlag("-bench-fight-calm"); i++)
            {
                int other = i % 2 == 1 ? i - 1 : i + 1 < _fighters.Count ? i + 1 : Mathf.Max(0, i - 1);
                _fighters[i].GetComponent<IBenchFighter>()?.Fight(_fighters[other], FightSeed + i + 1);
            }
        }

        /// <summary>
        /// From <paramref name="first"/> on, a persona with something on in every slot (a hoodie stands in for the coat: hobos wear one or the other).
        /// </summary>
        private static int FullyDressed(RandomOutfit outfit, int first)
        {
            for (int seed = first; seed < first + 999; seed++)
            {
                string[] worn = RandomOutfit.Choose(outfit.Slots, seed);
                if (worn.Length >= outfit.Slots.Length - (Array.Exists(worn, NpcGear.IsHoodie) ? 1 : 0))
                {
                    return seed;
                }
            }
            return first;
        }

        private int Sum(Func<IBenchFighter, int> what)
        {
            int sum = 0;
            foreach (PlayerVitals fighter in _fighters)
            {
                if (fighter != null && fighter.TryGetComponent(out IBenchFighter mind)) sum += what(mind);
            }
            return sum;
        }

        private static void Summarise(FightStage stage)
        {
            var sorted = new List<float>(stage.Phase.Frames);
            if (sorted.Count == 0)
            {
                return;
            }
            sorted.Sort();
            float total = 0.0f, slowest = 0.0f;
            foreach (float ms in sorted) total += ms;
            int slow = Mathf.Max(1, sorted.Count / 100);
            for (int i = sorted.Count - slow; i < sorted.Count; i++) slowest += sorted[i];
            stage.Mean = total / sorted.Count;
            stage.Median = sorted[sorted.Count / 2];
            stage.SlowestHundredth = slowest / slow;
            stage.Worst = sorted[sorted.Count - 1];
            stage.GarbageMb = stage.Phase.AllocatedAtLeast / (1024.0 * 1024.0) / Mathf.Max(0.01f, stage.Phase.Seconds);   // (till MeasureExactly says)
        }

        private static void WriteTheTables(StringBuilder sb, List<FightStage> stages, float seconds)
        {
            sb.AppendLine($"=== {(HasFlag("-bench-fight-calm") ? "THE SAME HOBOS, CALM" : "FIGHTS")}, {seconds:0} s each (\"far ones\": NpcDetail off, then on; " +
                          "\"1% low\": the slowest hundredth of the frames; ms a frame)");
            sb.AppendLine("fighters  far ones   fps  1% low |  mean median 1% low  worst |  main render    GPU | garbage MB/s collections | spawned in: each  worst pair");
            foreach (FightStage s in stages)
            {
                sb.AppendLine($"{s.Who} {1000.0f / Mathf.Max(0.01f, s.Mean),5:0} {1000.0f / Mathf.Max(0.01f, s.SlowestHundredth),7:0} | " +
                              $"{s.Mean,5:0.0} {s.Median,6:0.0} {s.SlowestHundredth,6:0.0} {s.Worst,6:0.0} | {s.Main,5:0.0} {s.Render,6:0.0} {s.Gpu,6:0.0} | " +
                              $"{s.GarbageMb,12:0.00} {s.Phase.Collections,11} | {s.SpawnMs / Mathf.Max(1, s.Fighters),16:0.0} {s.SpawnWorstMs,11:0.0}");
            }
            sb.AppendLine("What was drawn a frame (-: this build keeps no count of it), how they fought, and how many stood at the end, at which detail:");
            sb.AppendLine("fighters  far ones   draws setpass shadows skinned  ktris memory MB | swings/s blows/s guards/s dashes/s | standing  in full/light/unseen");
            foreach (FightStage s in stages)
            {
                float over = Mathf.Max(0.01f, s.Phase.Seconds);
                sb.AppendLine($"{s.Who} {s.Count(0),7} {s.Count(1),7} {s.Count(2),7} {s.Count(3),7} {s.Count(4, 1000.0),6} {s.Count(5, 1048576.0),9} | " +
                              $"{s.Swings / over,8:0.0} {s.Blows / over,7:0.0} {s.Guards / over,8:0.0} {s.Dashes / over,8:0.0} | {s.Standing,8}  {s.Full}/{s.Light}/{s.Unseen}");
            }
            sb.AppendLine("What one of them costs a frame, ms, against the stage with none:");
            foreach (FightStage s in stages)
            {
                FightStage none = stages.Find(other => other.Fighters == 0 && other.Thinned == s.Thinned);
                if (s.Fighters > 0 && none != null)
                {
                    sb.AppendLine($"{s.Who} frame {(s.Mean - none.Mean) / s.Fighters:0.000}, main thread {(s.Main - none.Main) / s.Fighters:0.000}, " +
                                  $"render thread {(s.Render - none.Render) / s.Fighters:0.000}, GPU {(s.Gpu - none.Gpu) / s.Fighters:0.000}" +
                                  (s.Counted[0] < 0.0 ? "" : $"; draws {(s.Counted[0] - none.Counted[0]) / s.Fighters:0.0}"));
                }
            }
        }
    }
}
#endif
