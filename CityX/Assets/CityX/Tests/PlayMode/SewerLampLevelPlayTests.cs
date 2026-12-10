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
                // One lamp in the hall, over its basin; two in the room of the drains its way down comes from.
                var middle = new Vector3((float)hall.Centre.X, 0.0f, (float)hall.Centre.Y);
                SewerRoom room = hall.Above;
                var inTheRoom = new Vector3((float)room.Node.P.X, (float)(room.CentreFloor + 2.0), (float)room.Node.P.Y);
                var lamps = new List<SewerLampSite>
                {
                    new SewerLampSite(middle + Vector3.up * (float)(hall.Floor + 4.0), Vector3.forward, Color.white, false),
                    new SewerLampSite(inTheRoom + Vector3.up, Vector3.forward, Color.white, false),
                    new SewerLampSite(inTheRoom + Vector3.up + Vector3.right, Vector3.forward, Color.white, false),
                };
                SewerLampSites.Clear();
                SewerLampSites.Report(PlanWorld.ChunkOf(hall.Centre.X), PlanWorld.ChunkOf(hall.Centre.Y), lamps);

                eye.transform.position = middle + Vector3.up * (float)(hall.Floor + 2.0);
                SewerLampDirector.Direct(eye.transform);
                Assert.AreEqual(1, SewerLampDirector.Drawn, "a lamp of the drains is drawn in the hall under it");
                Assert.AreEqual(1, SewerLampDirector.Lit, "a lamp of the drains lights the hall under it");

                eye.transform.position = inTheRoom;
                SewerLampDirector.Direct(eye.transform);
                Assert.AreEqual(2, SewerLampDirector.Drawn, "the hall's lamp is drawn in the drains over it, or one of theirs is not");
                Assert.AreEqual(2, SewerLampDirector.Lit);

                // From the street over them no lamp is lit at all: their light reaches nothing over the ground.
                eye.transform.position = new Vector3(inTheRoom.x, (float)world.Plan.GroundHeight(inTheRoom.x, inTheRoom.z) + 2.0f, inTheRoom.z);
                SewerLampDirector.Direct(eye.transform);
                Assert.AreEqual(0, SewerLampDirector.Lit, "the sewers' lamps are lit for an eye in the street");
                Assert.AreEqual(2, SewerLampDirector.Drawn, "the drains' glows are not drawn for an eye in the street (one shows down an open manhole)");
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
