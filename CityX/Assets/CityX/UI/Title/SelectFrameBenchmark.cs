#if CITYX_BENCH
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CityX.Core;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The character select's frame rate, INSIDE A BUILT PLAYER (owner, 2026-12-01: "improve framerate on character select screen as well as
    /// ingame"): the editor's batch frames draw nothing, so only a built game says what the screen costs. Compiled only with CITYX_BENCH
    /// (PerfBuild.BuildSelectBenchPlayer) and started by -cityxbench-select: waits for the title's city, times the menu, puts the character
    /// select up, presses CREATE NEW as the row comes up and times every frame of the new body's ride in, times the select, presses CREATE
    /// NEW again with the row settled, plays the character played last into the world, times that, writes select-bench-result.txt beside
    /// the game and quits. With the player's own saved characters on the belt. Every frame of <see cref="StallMs"/> or more on the way is listed, with when and where it was.
    /// </summary>
    public sealed class SelectFrameBenchmark : MonoBehaviour
    {
        private const float SettleSeconds = 3.0f, TimedSeconds = 8.0f, MostWaitSeconds = 120.0f;

        /// <summary>A frame this long is a freeze that is seen, ms.</summary>
        private const float StallMs = 60.0f;

        /// <summary>CREATE NEW: how soon after the row comes up it is pressed the first time, how long the ride is watched, and the frame that is a drop in it, ms.</summary>
        private const float JustUpSeconds = 0.6f, RideSeconds = 6.0f, SlowMs = 20.0f;
        private const int FramesRecordedBeforeThePress = 20;

        private static readonly FrameTiming[] Timings = new FrameTiming[1];

        private readonly StringBuilder _stalls = new StringBuilder();
        private string _where = "title";
        private double _lastFrame = -1.0;

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double ms = (now - _lastFrame) * 1000.0;
            if (_lastFrame >= 0.0 && ms >= StallMs) _stalls.AppendLine($"  {_where}: {ms:0} ms, ended {now:0.0} s after launch");
            _lastFrame = now;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, "-cityxbench-select", StringComparison.OrdinalIgnoreCase)))
            {
                Application.runInBackground = true;
                DontDestroyOnLoad(new GameObject("SelectFrameBenchmark").AddComponent<SelectFrameBenchmark>().gameObject);
            }
        }

        private IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Profile("title");
            var report = new StringBuilder();
            float waited = 0.0f;
            TitleStage stage = null;
            while ((stage == null || !stage.Placed) && waited < MostWaitSeconds)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
                stage = FindFirstObjectByType<TitleStage>();
            }
            report.AppendLine($"title city in after {waited:0.0} s, {Time.realtimeSinceStartup:0.0} s after launch, at {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}");
            TitleScreen screen = FindFirstObjectByType<TitleScreen>();

            _where = "menu";
            Profile("menu");
            yield return Timed("menu", report);
            screen.Show(TitleScreen.Panel.CharacterSelect);
            _where = "select";
            // CREATE NEW pressed as the row comes up, its figures still being made, and again once the row has stood a while.
            yield return CreateNew("create new, the row just up", "createnew-fresh", JustUpSeconds, screen, report);
            Profile("select");
            yield return Timed("character select", report);
            Profile(null);
            report.AppendLine(Census());
            yield return CreateNew("create new, the row settled", "createnew-settled", 0.0f, screen, report);
            _where = "select";

            CharacterSave latest = null;
            CharacterSources.Current.List(characters => latest = TitleHero.MostRecent(characters));
            for (float t = 0.0f; latest == null && t < 5.0f; t += Time.unscaledDeltaTime) yield return null;
            if (latest != null)
            {
                _where = "world";
                Profile("world");
                double pressed = Time.realtimeSinceStartupAsDouble;
                FindFirstObjectByType<CharacterSelect>(FindObjectsInactive.Include).Play(latest, isNew: false);
                while (FindFirstObjectByType<CityX.Character.PlayerInputReader>() == null) yield return null;
                yield return null;
                report.AppendLine($"in the world {Time.realtimeSinceStartupAsDouble - pressed:0.0} s after play was pressed");
                yield return Timed("world", report);
                Profile(null);
            }
            report.AppendLine("frames of 60 ms or more:").Append(_stalls);
            string plan = null;   // on a thread of its own, as the title works it out
            System.Threading.ThreadPool.QueueUserWorkItem(_ => plan = PlanAgain());
            while (plan == null) yield return null;
            report.AppendLine(plan);

            File.WriteAllText(Path.Combine(Application.dataPath, "..", "select-bench-result.txt"), report.ToString());
            Application.Quit();
        }

        /// <summary>How long the city's plan alone takes this build, and the city it comes to (the same from every kind of build).</summary>
        private static string PlanAgain()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            PlanWorld plan = PlanWorld.Create(CitySeed.Default, PlanConfig.For(CityScale.Active));
            return $"the plan again, alone: {watch.ElapsedMilliseconds} ms; fingerprint {PlanFingerprint.Of(plan)}";
        }

        /// <summary>
        /// CREATE NEW pressed <paramref name="after"/> seconds from now, and every frame of the blank body's ride in timed: how many, the
        /// worst, and each of <see cref="SlowMs"/> or more with when it came. The row is put back afterwards.
        /// </summary>
        private IEnumerator CreateNew(string what, string profile, float after, TitleScreen screen, StringBuilder report)
        {
            for (float t = 0.0f; t < after; t += Time.unscaledDeltaTime) yield return null;
            CharacterSelect select = FindFirstObjectByType<CharacterSelect>(FindObjectsInactive.Include);
            _where = what;
            Profile(profile);
            // Recorded from a little before the press: a recording starts a frame or two after it is asked for, and the frames to see
            // are the first ones after the press.
            for (int i = 0; i < FramesRecordedBeforeThePress; i++) yield return null;
            double pressed = Time.realtimeSinceStartupAsDouble, last = pressed, worst = 0.0;
            select.CreateNew();
            var slow = new StringBuilder();
            int frames = 0;
            while (last - pressed < RideSeconds)
            {
                yield return null;
                double now = Time.realtimeSinceStartupAsDouble, ms = (now - last) * 1000.0;
                last = now;
                frames++;
                worst = Math.Max(worst, ms);
                if (ms >= SlowMs) slow.Append($" {ms:0}@{now - pressed:0.00}");
            }
            Profile(null);
            report.AppendLine($"{what}: {frames} frames in {RideSeconds:0} s, worst {worst:0} ms; frames of {SlowMs:0} ms or more (ms@seconds after the press):{slow}");
            screen.Show(TitleScreen.Panel.CharacterSelect);
            yield return null;
        }

        /// <summary>In a development build, each part recorded as a Unity profile (select-bench-<part>.raw beside the game, read with ProfileReport); null stops.</summary>
        private static void Profile(string part)
        {
            UnityEngine.Profiling.Profiler.enabled = false;
            UnityEngine.Profiling.Profiler.enableBinaryLog = false;
            if (part == null || !Debug.isDebugBuild)
            {
                return;
            }
            UnityEngine.Profiling.Profiler.logFile = Path.GetFullPath(Path.Combine(Application.dataPath, "..", $"select-bench-{part}.raw"));
            UnityEngine.Profiling.Profiler.enableBinaryLog = true;
            UnityEngine.Profiling.Profiler.enabled = true;
        }

        private static IEnumerator Timed(string what, StringBuilder report)
        {
            for (float t = 0.0f; t < SettleSeconds; t += Time.unscaledDeltaTime) yield return null;
            var frames = new List<float>();
            double gpu = 0.0, main = 0.0, render = 0.0;
            int timed = 0;
            for (float t = 0.0f; t < TimedSeconds; t += Time.unscaledDeltaTime)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000.0f);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, Timings) > 0)
                {
                    gpu += Timings[0].gpuFrameTime;
                    main += Timings[0].cpuMainThreadFrameTime;
                    render += Timings[0].cpuRenderThreadFrameTime;
                    timed++;
                }
            }
            frames.Sort();
            float mean = 0.0f;
            foreach (float ms in frames) mean += ms;
            mean /= Mathf.Max(1, frames.Count);
            int n = Mathf.Max(1, timed);
            report.AppendLine($"{what}: {frames.Count} frames, mean {mean:0.00} ms ({1000.0f / mean:0} fps), median {frames[frames.Count / 2]:0.00}, " +
                              $"95% {frames[(int)(frames.Count * 0.95f)]:0.00}, worst {frames[frames.Count - 1]:0.00}; gpu {gpu / n:0.00}, main {main / n:0.00}, " +
                              $"render thread {render / n:0.00} ms");
        }

        private static string Census()
        {
            int meshes = 0, visible = 0, skinned = 0, particles = 0, lights = 0, shadowLights = 0, cameras = 0;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r.isVisible) visible++;
                if (r is SkinnedMeshRenderer) skinned++;
                else if (r is ParticleSystemRenderer) particles++;
                else meshes++;
            }
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!l.isActiveAndEnabled) continue;
                lights++;
                if (l.shadows != LightShadows.None) shadowLights++;
            }
            var names = new StringBuilder();
            foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (!c.isActiveAndEnabled) continue;
                cameras++;
                names.Append(' ').Append(c.name).Append(c.targetTexture != null ? $"(to {c.targetTexture.width}x{c.targetTexture.height})" : "");
            }
            return $"  at the select: {meshes} mesh renderers, {skinned} skinned, {particles} particle systems ({visible} seen by a camera), " +
                   $"{lights} lights ({shadowLights} casting shadows), {cameras} cameras:{names}";
        }
    }
}
#endif
