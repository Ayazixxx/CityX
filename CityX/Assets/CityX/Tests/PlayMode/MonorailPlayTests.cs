using System.Collections;
using System.Collections.Generic;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The monorail as it is built in the running game (CitySurfaceBuilder.Monorail; docs/LAYERED_CITY_PLAN.md): the beam is there to
    /// stand on, a station's platforms are level with a car's floor, and its stairs are solid from the platform down to the pavement.
    /// </summary>
    public sealed class MonorailPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            yield return null;
        }

        /// <summary>The height something solid is found at under a point, looking down from <paramref name="above"/> over it; NaN for nothing.</summary>
        private static float SolidUnder(Vector3 point, float above, float reach)
        {
            return Physics.Raycast(point + Vector3.up * above, Vector3.down, out RaycastHit hit, above + reach, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point.y
                : float.NaN;
        }

        [UnityTest]
        public IEnumerator AStationsBeamPlatformsAndStairsAreSolid()
        {
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = CitySeed.Default;
            streamer.RadiusChunks = 4;
            streamer.GeneratorThreads = 0;
            streamer.SpawnPreStreamBudget = 0;
            var viewer = new GameObject("Viewer");
            _made.Add(viewer);
            streamer.Viewer = viewer.transform;
            go.SetActive(true);
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            Assert.IsNotEmpty(monorail.Stations, "the test city has no monorail");

            // A station of an ordinary height (its stairs within the chunks loaded round it).
            MonorailStation station = null;
            foreach (MonorailStation candidate in monorail.Stations)
            {
                if (!candidate.End && candidate.Top - candidate.Ground < MonorailPlanner.RailHeight + 3.0)
                {
                    station = candidate;
                    break;
                }
            }
            Assert.IsNotNull(station, "no station near the street");
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            var middle = new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y);
            viewer.transform.position = middle;
            streamer.StreamAround(middle, int.MaxValue);
            yield return null;
            Physics.SyncTransforms();
            Vector3 At(Vec2 p) => new Vector3((float)p.X, 0.0f, (float)p.Y);

            // The beams, one for each way: their tops are where the line says, along the station and beyond it; between them, nothing.
            MonorailLine line = monorail.Lines[station.Line];
            foreach (double off in new[] { 0.0, 20.0, -20.0, 45.0, -45.0 })
            {
                for (int beam = -1; beam <= 1; beam += 2)
                {
                    line.BeamAt(station.S + off, beam, out Vec2 p, out _, out double top);
                    Vector3 on = At(p);
                    on.y = (float)top;
                    Assert.That(SolidUnder(on, 0.5f, 3.0f), Is.EqualTo((float)top).Within(0.06f), $"no beam {beam} to stand on {off} m along from the station's middle");
                }
            }
            line.At(station.S + StationShape.HalfLength + 12.0, out Vec2 between, out _, out double betweenTop);
            Vector3 gap = At(between);
            gap.y = (float)betweenTop;
            Assert.That(SolidUnder(gap, 0.5f, 3.0f), Is.Not.EqualTo((float)betweenTop).Within(0.5f), "the two beams are one slab");
            // Under the beam between two piers there is air: it is a beam, not a wall.
            line.BeamAt(station.S + StationShape.HalfLength + 12.0, 1, out Vec2 clear, out _, out double clearTop);
            Vector3 under = At(clear);
            under.y = (float)(clearTop - MonorailNetwork.BeamDepth - 0.4);
            float below = SolidUnder(under, 0.0f, 60.0f);
            Assert.Less(below, under.y - 3.0f, "something solid hangs right under the beam");

            // The platforms: level with a car's floor, either side.
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (double along in new[] { -20.0, 0.0, 20.0 })
                {
                    Vector3 on = At(shape.At(along, side * (shape.Edge + shape.Width * 0.5)));
                    on.y = (float)shape.PlatformTop;
                    Assert.That(SolidUnder(on, 1.0f, 2.0f), Is.EqualTo((float)shape.PlatformTop).Within(0.06f), $"no platform on side {side}, {along} m along");
                }
            }

            // The stairs: something to stand on at the middle of every flight and landing, at its own height, down to the street.
            for (int side = 0; side < 2; side++)
            {
                List<StationStair> stair = shape.Stairs[side];
                for (int k = 0; k < stair.Count; k++)
                {
                    StationStair part = stair[k];
                    Vector3 on = At((part.From + part.To) * 0.5);
                    float expected = (float)((part.FromY + part.ToY) * 0.5);
                    on.y = expected;
                    float found = SolidUnder(on, 1.2f, 3.0f);
                    Assert.That(found, Is.EqualTo(expected).Within(part.IsLanding ? 0.3f : 0.45f), $"side {side}: nothing to stand on at part {k} of the stair");
                }
                // The gangway from the platform to the stair's head.
                float sign = side == 0 ? 1.0f : -1.0f;
                double gangway = -sign * (StationShape.HalfLength - StationShape.GangwayLength * 0.5);
                double outer = shape.Outer;
                Vector3 bridge = At(shape.At(gangway, sign * (outer + shape.StairOut - StationShape.StairWidth * 0.5) * 0.5));
                bridge.y = (float)shape.PlatformTop;
                Assert.That(SolidUnder(bridge, 1.0f, 2.0f), Is.EqualTo((float)shape.PlatformTop).Within(0.06f), $"side {side}: no gangway from the platform to its stair");
            }
        }
    }
}
