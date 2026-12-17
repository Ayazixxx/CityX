using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace CityX.World.Plan
{
    /// <summary>
    /// How long each stage of a plan takes, said by the plan itself so that no stage is left out of a measurement. Only in a build with
    /// CITYX_PLAN_TIMES (tools/cityplan, tools/plan_time_mono.ps1): everywhere else the compiler leaves every <see cref="Mark"/> out.
    /// </summary>
    public static class PlanClock
    {
        private static readonly List<(string Stage, double Ms)> Stages = new List<(string, double)>();
        private static readonly Stopwatch Watch = new Stopwatch();

        [Conditional("CITYX_PLAN_TIMES")]
        public static void Start()
        {
            Stages.Clear();
            Watch.Restart();
        }

        /// <summary>What ran since the last mark was <paramref name="stage"/>.</summary>
        [Conditional("CITYX_PLAN_TIMES")]
        public static void Mark(string stage)
        {
            Stages.Add((stage, Watch.Elapsed.TotalMilliseconds));
            Watch.Restart();
        }

        public static string Report()
        {
            var text = new StringBuilder();
            foreach ((string stage, double ms) in Stages)
            {
                text.Append($"{stage} {ms:0}  ");
            }
            return text.ToString();
        }
    }
}
