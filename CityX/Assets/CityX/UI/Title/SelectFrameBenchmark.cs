#if CITYX_BENCH
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The character select's frame rate, INSIDE A BUILT PLAYER (owner, 2026-12-01: "improve framerate on character select screen as well as
    /// ingame"): the editor's batch frames draw nothing, so only a built game says what the screen costs. Compiled only with CITYX_BENCH
    /// (PerfBuild.BuildSelectBenchPlayer) and started by -cityxbench-select: waits for the title's city, times the menu, puts the character
    /// select up, times it, writes select-bench-result.txt beside the game and quits. With the player's own saved characters on the belt.
    /// </summary>
    public sealed class SelectFrameBenchmark : MonoBehaviour
    {
        private const float SettleSeconds = 3.0f, TimedSeconds = 8.0f, MostWaitSeconds = 120.0f;

        private static readonly FrameTiming[] Timings = new FrameTiming[1];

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
            report.AppendLine($"title city in after {waited:0.0} s at {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}");
            TitleScreen screen = FindFirstObjectByType<TitleScreen>();

            Profile("menu");
            yield return Timed("menu", report);
            screen.Show(TitleScreen.Panel.CharacterSelect);
            Profile("select");
            yield return Timed("character select", report);
            Profile(null);
            report.AppendLine(Census());

            File.WriteAllText(Path.Combine(Application.dataPath, "..", "select-bench-result.txt"), report.ToString());
            Application.Quit();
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
