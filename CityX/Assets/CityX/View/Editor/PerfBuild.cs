using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CityX.ViewEditor
{
    /// <summary>
    /// Builds the game as a real Windows player for measuring performance. The editor's frame times include
    /// its own overhead, so how fast the game really runs has to be measured in a build.
    ///
    ///   Unity.exe -batchmode -quit -projectPath CityX -executeMethod CityX.ViewEditor.PerfBuild.BuildBenchmarkPlayer
    ///   CityX/Builds/Bench/CityX.exe -cityxbench -screen-width 2560 -screen-height 1600 -screen-fullscreen 0
    ///
    /// The result is written to CityX/Builds/Bench/bench-result.txt. The benchmark code (PlayerFrameBenchmark) is
    /// compiled in only through the CITYX_BENCH define this build sets; the city scene alone is included, and the
    /// build is a release build (no profiler), with Frame Timing Stats on for the GPU/CPU split.
    ///
    /// The character select (UI.SelectFrameBenchmark) has its own build, the game's own scenes from the title on:
    ///   Unity.exe -batchmode -quit -projectPath CityX -executeMethod CityX.ViewEditor.PerfBuild.BuildSelectBenchPlayer
    ///   CityX/Builds/BenchSelect/CityX.exe -cityxbench-select -screen-width 2560 -screen-height 1600 -screen-fullscreen 0
    /// writing select-bench-result.txt beside it.
    /// </summary>
    public static class PerfBuild
    {
        public const string OutputFolder = "Builds/Bench";
        public const string SelectOutputFolder = "Builds/BenchSelect";

        [MenuItem("CityX/Build Benchmark Player")]
        public static void BuildBenchmarkPlayer() => Build(new[] { "Assets/CityX/Scenes/CityMassing.unity" }, OutputFolder);

        [MenuItem("CityX/Build Character Select Benchmark Player")]
        public static void BuildSelectBenchPlayer() => Build(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), SelectOutputFolder);

        /// <summary>The same as a development build, which records a Unity profile of each part (select-bench-*.raw) for ProfileReport.</summary>
        public static void BuildSelectBenchPlayerProfiled() =>
            Build(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), SelectOutputFolder + "Profiled", BuildOptions.Development);

        private static void Build(string[] scenes, string outputFolder, BuildOptions extra = BuildOptions.None)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string folder = Path.Combine(projectRoot, outputFolder);
            Directory.CreateDirectory(folder);

            bool timingWas = PlayerSettings.enableFrameTimingStats;
            PlayerSettings.enableFrameTimingStats = true;
            try
            {
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Path.Combine(folder, "CityX.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    options = extra,
                    extraScriptingDefines = new[] { "CITYX_BENCH" },
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                Debug.Log($"CityX: benchmark build {report.summary.result} in {report.summary.totalTime.TotalSeconds:0}s, {report.summary.totalSize / (1024 * 1024)} MB -> {options.locationPathName}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
                }
            }
            finally
            {
                PlayerSettings.enableFrameTimingStats = timingWas;
            }
        }
    }
}
