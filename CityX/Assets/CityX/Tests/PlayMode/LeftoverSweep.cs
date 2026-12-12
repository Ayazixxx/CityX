using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(CityX.Tests.LeftoverSweep))]

namespace CityX.Tests
{
    /// <summary>
    /// WHAT A TEST CLASS LEAVES STANDING IS TAKEN AWAY WHEN THE CLASS IS DONE, and the class is named. Every play mode test shares one
    /// scene, most work at the middle of its ground, and a body, a wall or a dropped thing one class forgot stood in the way of
    /// whatever came after: a shard of ice stuck in it 2 m out where its wall was 10 m off, a pistol shot never reached the player
    /// it was fired at (both in one full run, 2026-12-12, each passing alone), a Wraith hovered over it. Which class had left it was
    /// never known, so each test that tripped was moved off the middle instead.
    ///
    /// When a class starts, what stands in the scenes is noted; when it ends, anything else is put to sleep (so the next class, which
    /// starts in the same frame, meets none of it) and a frame on what of that is still there is destroyed and named: what the class's
    /// own tear-down had asked to have destroyed is gone by then, and is no leftover. Not what is kept for the whole run
    /// (DontDestroyOnLoad is not looked at) nor the hidden helpers code makes for itself (HideFlags.DontSave). Who left what is written
    /// to Logs/TestLeftovers.txt at the end of the run.
    /// </summary>
    public sealed class LeftoverSweep : ITestRunCallback
    {
        /// <summary>What one class left, asleep until a frame has gone by.</summary>
        private sealed class Left
        {
            public string By;
            public int OnFrame;
            public readonly List<GameObject> Things = new List<GameObject>();
        }

        private readonly HashSet<int> _stoodBefore = new HashSet<int>();
        private readonly List<GameObject> _roots = new List<GameObject>();
        private readonly List<Left> _asleep = new List<Left>();
        private readonly StringBuilder _report = new StringBuilder();
        private int _classes, _things;

        public void RunStarted(ITest testsToRun)
        {
            _report.Clear();
            _asleep.Clear();
            _classes = _things = 0;
        }

        public void TestStarted(ITest test)
        {
            Bury(false);
            if (!(test is TestFixture))
            {
                return;
            }
            _stoodBefore.Clear();
            foreach (GameObject root in Standing())
            {
                _stoodBefore.Add(root.GetInstanceID());
            }
        }

        public void TestFinished(ITestResult result)
        {
            Bury(false);
            if (!(result.Test is TestFixture))
            {
                return;
            }
            var left = new Left { By = result.Test.FullName, OnFrame = Time.frameCount };
            foreach (GameObject root in Standing())
            {
                if (!_stoodBefore.Contains(root.GetInstanceID()) && (root.hideFlags & HideFlags.DontSave) == 0)
                {
                    root.SetActive(false);
                    left.Things.Add(root);
                }
            }
            if (left.Things.Count > 0)
            {
                _asleep.Add(left);
            }
        }

        public void RunFinished(ITestResult testResults)
        {
            Bury(true);
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "TestLeftovers.txt"),
                $"{_classes} test classes left {_things} things standing, taken away after each:\n{_report}");
        }

        /// <summary>
        /// Destroys and names what was put to sleep a frame ago or longer and is still there (<paramref name="all"/>: whatever is
        /// asleep, at the end of the run).
        /// </summary>
        private void Bury(bool all)
        {
            for (int i = _asleep.Count - 1; i >= 0; i--)
            {
                Left left = _asleep[i];
                if (!all && Time.frameCount <= left.OnFrame)
                {
                    continue;
                }
                _asleep.RemoveAt(i);
                var counts = new Dictionary<string, int>();
                int there = 0;
                foreach (GameObject thing in left.Things)
                {
                    if (thing == null)
                    {
                        continue;
                    }
                    counts[thing.name] = counts.TryGetValue(thing.name, out int count) ? count + 1 : 1;
                    there++;
                    Object.DestroyImmediate(thing);
                }
                if (there == 0)
                {
                    continue;
                }
                _classes++;
                _things += there;
                var names = new StringBuilder();
                foreach (KeyValuePair<string, int> name in counts)
                {
                    names.Append(names.Length > 0 ? ", " : "").Append(name.Key).Append(name.Value > 1 ? $" x{name.Value}" : "");
                }
                _report.AppendLine($"{left.By} left {there}: {names}");
            }
        }

        /// <summary>Every root object of every loaded scene (not those kept for the whole run).</summary>
        private List<GameObject> Standing()
        {
            var all = new List<GameObject>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }
                scene.GetRootGameObjects(_roots);
                all.AddRange(_roots);
            }
            return all;
        }
    }
}
