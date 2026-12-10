using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A hall of the old works lies straight under tunnels of the drains (docs/SEWERS.md), and a lamp's light has no shadow to keep it
    /// out of the rock between: the lamps overhead took the hall's few lights and lit its ceiling. Only the lamps of the level the eye
    /// is on are lit and drawn (SewerLampDirector).
    /// </summary>
    public sealed class SewerLampLevelPlayTests
    {
        [UnityTest]
        public IEnumerator OnlyTheLampsOfTheEyesLevelAreLitAndDrawn()
        {
            CityWorld was = CurrentWorld.Instance;
            var world = new CityWorld(CitySeed.Default);
            var eye = new GameObject("Eye");
            try
            {
                CurrentWorld.Instance = world;
                SewerHall hall = SewerPlan.For(world.Plan).Halls.OrderBy(h => h.QuarterX).ThenBy(h => h.QuarterY).First();
                // One lamp in the hall, over its basin; two in the rock over it, where the drains are.
                var middle = new Vector3((float)hall.Centre.X, 0.0f, (float)hall.Centre.Y);
                var lamps = new List<SewerLampSite>
                {
                    new SewerLampSite(middle + Vector3.up * (float)(hall.Floor + 4.0), Vector3.forward, Color.white, false),
                    new SewerLampSite(middle + Vector3.up * (float)(hall.Ceiling + 9.0), Vector3.forward, Color.white, false),
                    new SewerLampSite(middle + Vector3.up * (float)(hall.Ceiling + 9.0) + Vector3.right * 3.0f, Vector3.forward, Color.white, false),
                };
                SewerLampSites.Clear();
                SewerLampSites.Report(PlanWorld.ChunkOf(hall.Centre.X), PlanWorld.ChunkOf(hall.Centre.Y), lamps);

                eye.transform.position = middle + Vector3.up * (float)(hall.Floor + 2.0);
                SewerLampDirector.Direct(eye.transform);
                Assert.AreEqual(1, SewerLampDirector.Drawn, "a lamp of the drains is drawn in the hall under it");
                Assert.AreEqual(1, SewerLampDirector.Lit, "a lamp of the drains lights the hall under it");

                eye.transform.position = middle + Vector3.up * (float)(hall.Ceiling + 8.0);
                SewerLampDirector.Direct(eye.transform);
                Assert.AreEqual(2, SewerLampDirector.Drawn, "the hall's lamp is drawn in the drains over it, or one of theirs is not");
                Assert.AreEqual(2, SewerLampDirector.Lit);
            }
            finally
            {
                SewerLampSites.Clear();
                SewerLampDirector.Direct(null);
                CurrentWorld.Instance = was;
                Object.Destroy(eye);
            }
            yield return null;
        }
    }
}
