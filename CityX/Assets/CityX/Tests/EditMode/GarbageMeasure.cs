using System;
using NUnit.Framework;
using UnityEngine.Profiling;

namespace CityX.Tests
{
    /// <summary>
    /// HOW OFTEN A PIECE OF CODE TAKES FROM THE COLLECTOR, for the tests that hold something run every frame to never
    /// (docs/CODE_STYLE.md, rule 8). Counted by Unity's own recorder of allocations, as its test framework's
    /// Is.Not.AllocatingGCMemory() does. GC.GetAllocatedBytesForCurrentThread, which four tests went by until 2026-12-12, always
    /// answers the same number in Unity's Mono: they could not fail. Hence the tests below: a measure that reads nothing passes
    /// everything held to it.
    /// </summary>
    public static class GarbageMeasure
    {
        private static Recorder _recorder;

        /// <summary>Starts counting what this thread takes from the collector. Run the work once before, so nothing is counted that is only made the first time.</summary>
        public static void Begin()
        {
            _recorder = Recorder.Get("GC.Alloc");
            _recorder.enabled = false;   // made counting: stopping it drops what it has counted so far
            _recorder.FilterToCurrentThread();
            _recorder.enabled = true;
        }

        /// <summary>How many times this thread has taken from the collector since <see cref="Begin"/>.</summary>
        public static int End()
        {
            _recorder.enabled = false;
            _recorder.CollectFromAllThreads();
            return _recorder.sampleBlockCount;
        }

        /// <summary>How many times <paramref name="work"/> takes from the collector.</summary>
        public static int TimesTakenBy(Action work)
        {
            Begin();
            work();
            return End();
        }
    }

    public sealed class GarbageMeasureTests
    {
        private static object _kept;

        [Test]
        public void WhatIsMadeIsSeen()
        {
            Action work = () =>
            {
                for (int i = 0; i < 100; i++)
                {
                    _kept = new byte[64];
                }
            };
            work();

            Assert.AreEqual(100, GarbageMeasure.TimesTakenBy(work), "a hundred arrays were made");
        }

        [Test]
        public void NothingMadeIsNothing()
        {
            int sum = 0;
            Action work = () =>
            {
                for (int i = 0; i < 100; i++)
                {
                    sum += i;
                }
            };
            work();

            Assert.AreEqual(0, GarbageMeasure.TimesTakenBy(work), $"adding numbers up was counted as garbage (sum {sum})");
        }
    }
}
