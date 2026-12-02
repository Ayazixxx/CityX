using System.Collections.Generic;
using System.IO;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Playing alone, the session is asked for every frame by a dozen components: quietly (2026-12-02). FishNet's InstanceFinder wrote a line to the log each
    /// time, over a millisecond of every frame and most of the game's garbage.
    /// </summary>
    public sealed class RunningSessionTests
    {
        [Test]
        public void AskedWithNoSessionItSaysNothing()
        {
            var logged = new List<string>();
            void Hear(string text, string stack, LogType type) => logged.Add(text);
            Application.logMessageReceived += Hear;
            try
            {
                Assert.IsTrue(RunningSession.Manager == null);
            }
            finally
            {
                Application.logMessageReceived -= Hear;
            }
            Assert.IsEmpty(logged);
        }

        [Test]
        public void NothingElseInTheGameAsksInstanceFinder()
        {
            foreach (string area in new[] { "Character", "Core", "Items", "Net", "UI", "View", "Vehicles", "Weapons", "Wearables", "World" })
            {
                foreach (string path in Directory.GetFiles(Path.Combine(Application.dataPath, "CityX", area), "*.cs", SearchOption.AllDirectories))
                {
                    if (Path.GetFileName(path) != "RunningSession.cs")
                    {
                        StringAssert.DoesNotContain("InstanceFinder.", File.ReadAllText(path), path + ": ask RunningSession.Manager");
                    }
                }
            }
        }
    }
}
