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
    /// stand on, a station's platforms are level with a car's floor, its stairs are solid from the platform down to the pavement, and
    /// its platforms are lit by night.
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

        /// <summary>A city streaming round a viewer the test moves itself.</summary>
        private CityStreamer Streamer(int radiusChunks, out Transform viewer)
        {
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = CitySeed.Default;
            streamer.RadiusChunks = radiusChunks;
            streamer.GeneratorThreads = 0;
            streamer.SpawnPreStreamBudget = 0;
            var viewerObject = new GameObject("Viewer");
            _made.Add(viewerObject);
            viewer = viewerObject.transform;
            streamer.Viewer = viewer;
            go.SetActive(true);
            return streamer;
        }

        /// <summary>The first open station on the way (not an end, no block over it) no higher over its street than <paramref name="most"/>.</summary>
        private static MonorailStation StationNearTheStreet(MonorailNetwork monorail, double most)
        {
            foreach (MonorailStation candidate in monorail.Stations)
            {
                if (!candidate.End && candidate.BlockStoreys == 0 && candidate.Top - candidate.Ground < most)
                {
                    return candidate;
                }
            }
            Assert.Fail("no station near the street");
            return null;
        }

        [UnityTest]
        public IEnumerator AStationsBeamPlatformsAndStairsAreSolid()
        {
            CityStreamer streamer = Streamer(4, out Transform viewer);
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            Assert.IsNotEmpty(monorail.Stations, "the test city has no monorail");

            // A station of an ordinary height (its stairs within the chunks loaded round it).
            MonorailStation station = StationNearTheStreet(monorail, MonorailPlanner.RailHeight + 3.0);
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            var middle = new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y);
            viewer.position = middle;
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

        [UnityTest]
        public IEnumerator AStationsPlatformsAreLitFromDuskToDawn()
        {
            CityStreamer streamer = Streamer(1, out Transform viewer);
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            MonorailStation station = StationNearTheStreet(monorail, MonorailPlanner.RailHeight + 3.0);
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            var lamps = streamer.GetComponent<MonorailStationLamps>();
            Assert.IsNotNull(lamps, "the city's stations have no lamps");
            lamps.enabled = false;   // the test says where the viewer is and what time it is
            var middle = new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y);
            viewer.position = middle;
            streamer.StreamAround(middle, int.MaxValue);
            yield return null;
            Physics.SyncTransforms();

            // By night: a row of lamps under each canopy, over its platform, shining down.
            lamps.Look(middle, 0.0f);
            Assert.IsTrue(lamps.IsLit);
            IReadOnlyList<Light> lit = lamps.LampsOf(station.Id);
            Assert.IsNotNull(lit, "a station beside the viewer has no lamps");
            int each = Mathf.RoundToInt((float)MonorailPlanner.StationLength / MonorailStationLamps.LampSpacing);
            Assert.AreEqual(2 * each, lit.Count);
            int left = 0;
            foreach (Light lamp in lit)
            {
                Assert.IsTrue(lamp.isActiveAndEnabled, "a lamp is not lit by night");
                Vector3 p = lamp.transform.position;
                var from = new Vec2(p.x - station.P.X, p.z - station.P.Y);
                double along = from.X * station.Along.X + from.Y * station.Along.Y, across = from.X * station.Along.Perp.X + from.Y * station.Along.Perp.Y;
                Assert.Less(System.Math.Abs(along), StationShape.HalfLength, "a lamp beyond the platform's end");
                Assert.That(System.Math.Abs(across), Is.InRange(shape.Edge, shape.Outer), "a lamp not over a platform");
                Assert.That(p.y, Is.InRange((float)(shape.PlatformTop + 3.0), (float)(shape.PlatformTop + StationShape.CanopyHeight)), "a lamp not under the canopy");
                Assert.Greater(Vector3.Dot(lamp.transform.forward, Vector3.down), 0.99f, "a lamp not shining down");
                Assert.IsTrue(Physics.Raycast(p, Vector3.down, out RaycastHit floor, 6.0f, ~0, QueryTriggerInteraction.Ignore), "nothing under a lamp");
                Assert.AreEqual((float)shape.PlatformTop, floor.point.y, 0.06f, "a lamp is not over its platform's floor");
                left += across > 0.0 ? 1 : 0;
            }
            Assert.AreEqual(each, left, "the lamps are not shared between the two platforms");

            // By day they are out; and a station left behind loses them.
            lamps.Look(middle, 1.0f);
            Assert.IsFalse(lamps.IsLit);
            foreach (Light lamp in lit)
            {
                Assert.IsFalse(lamp.isActiveAndEnabled, "a lamp is lit by day");
            }
            lamps.Look(middle + Vector3.up * (2.0f * MonorailStationLamps.DropBeyond), 0.0f);
            Assert.IsNull(lamps.LampsOf(station.Id), "a station far behind keeps its lamps");
        }

        [UnityTest]
        public IEnumerator AStationsSignsCountDownToTheNextTrainOfEachPlatform()
        {
            CityStreamer streamer = Streamer(1, out Transform viewer);
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            MonorailStation station = StationNearTheStreet(monorail, MonorailPlanner.RailHeight + 3.0);
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            MonorailLine line = monorail.Lines[station.Line];
            MonorailTimetable timetable = MonorailTimetable.For(monorail, station.Line);
            int stop = line.Stations.IndexOf(station.Id);
            var signs = streamer.GetComponent<MonorailStationSigns>();
            Assert.IsNotNull(signs, "the city's stations have no signs");
            signs.enabled = false;   // the test says where the viewer is and what time it is
            var middle = new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y);
            viewer.position = middle;
            yield return null;

            int different = 0;
            foreach (double clock in new[] { 3.0, 41.5, 77.0, 120.25, 333.0 })
            {
                signs.Look(middle, clock);
                for (int side = 0; side < 2; side++)
                {
                    // The left platform's trains go back along the line, the right one's on.
                    double wait = timetable.NextTrain(stop, side == 0 ? -1 : 1, clock);
                    string wanted = SevenStrokes.Wait(wait);
                    Assert.AreEqual(wanted, signs.ShownAt(station.Id, side), $"at {clock} s the sign of platform {side} shows another wait than its trains'");
                    int strokes = 0;
                    foreach (char c in wanted)
                    {
                        if (c != ':')
                        {
                            int lit = SevenStrokes.Of(c >= '0' && c <= '9' ? c - '0' : -1);
                            for (int bit = 0; bit < SevenStrokes.Count; bit++) strokes += (lit >> bit) & 1;
                        }
                    }
                    Assert.AreEqual(strokes, signs.LitStrokesAt(station.Id, side), $"at {clock} s platform {side}'s sign has other strokes lit than \"{wanted}\" has");
                }
                different += signs.ShownAt(station.Id, 0) != signs.ShownAt(station.Id, 1) ? 1 : 0;
            }
            Assert.Greater(different, 0, "the two platforms' signs always show the same wait: they are not each their own way's");

            // Each board hangs over its platform's edge, under the canopy, a platform apart.
            for (int side = 0; side < 2; side++)
            {
                Vector3 board = signs.BoardAt(station.Id, side).Value;
                var from = new Vec2(board.x - station.P.X, board.z - station.P.Y);
                double across = from.X * station.Along.Perp.X + from.Y * station.Along.Perp.Y;
                Assert.AreEqual(side == 0 ? shape.Edge + MonorailStationSigns.BoardIn : -(shape.Edge + MonorailStationSigns.BoardIn), across, 0.02, $"platform {side}'s sign is not over its edge");
                Assert.That(board.y, Is.InRange((float)shape.PlatformTop + 3.0f, (float)(shape.PlatformTop + StationShape.CanopyHeight) - 0.3f), "a sign not under the canopy, or at head height");
            }
            Assert.AreEqual("1:05", SevenStrokes.Wait(64.2));
            Assert.AreEqual("0:00", SevenStrokes.Wait(0.0));
            Assert.AreEqual("-:--", SevenStrokes.Wait(double.PositiveInfinity));
            Assert.AreEqual("9:59", SevenStrokes.Wait(5000.0));

            signs.Look(middle + Vector3.up * (2.0f * MonorailStationSigns.DropBeyond), 0.0);
            Assert.IsNull(signs.ShownAt(station.Id, 0), "a station far behind keeps its signs");
        }

        [UnityTest]
        public IEnumerator ABlockOverAStationIsSolidAndTheTrainsWayThroughItIsOpen()
        {
            CityStreamer streamer = Streamer(3, out Transform viewer);
            streamer.GetComponent<MonorailTrains>().enabled = false;   // no train stands in the way of what is measured
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            MonorailStation station = monorail.Stations.Find(s => s.BlockStoreys > 0);
            Assert.IsNotNull(station, "no station of the test city has a block over it");
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            var middle = new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y);
            viewer.position = middle;
            streamer.StreamAround(middle, int.MaxValue);
            yield return null;
            Physics.SyncTransforms();
            Vector3 At(double along, double left, double y)
            {
                Vec2 p = shape.At(along, left);
                return new Vector3((float)p.X, (float)y, (float)p.Y);
            }
            float Reach(Vector3 from, Vector3 to)
            {
                return Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : float.PositiveInfinity;
            }
            double half = StationShape.HalfLength, blockHalf = shape.BlockHalf;
            double platform = shape.Edge + shape.Width * 0.5, storeys = shape.HallCeiling + StationShape.BlockFloor;

            for (int side = -1; side <= 1; side += 2)
            {
                // From outside: the hall's sill and every storey's wall are there, at the block's side.
                Assert.AreEqual(2.0f, Reach(At(3.0, side * (blockHalf + 2.0), shape.PlatformTop + 0.5), At(3.0, 0.0, shape.PlatformTop + 0.5)), 0.1f, $"side {side}: no sill to the hall");
                for (int storey = 0; storey < station.BlockStoreys; storey++)
                {
                    foreach (double up in new[] { 0.5, 1.8, 2.9 })
                    {
                        double y = storeys + storey * StationShape.BlockStorey + up;
                        Assert.That(Reach(At(3.0, side * (blockHalf + 2.0), y), At(3.0, 0.0, y)), Is.InRange(1.9f, 2.3f), $"side {side}: no wall on storey {storey}, {up} m up it");
                    }
                }
                // From a platform: the ceiling over it, the wall under the sill beside it, and the gangway's doorway open.
                Assert.AreEqual((float)(shape.HallCeiling - shape.PlatformTop - 1.0), Reach(At(3.0, side * platform, shape.PlatformTop + 1.0), At(3.0, side * platform, shape.BlockTop)), 0.1f,
                    $"side {side}: no ceiling over the hall");
                double gangway = -side * (half - StationShape.GangwayLength * 0.5);
                Assert.IsTrue(float.IsInfinity(Reach(At(gangway, side * platform, shape.PlatformTop + 1.5), At(gangway, side * (shape.StairOut - 0.2), shape.PlatformTop + 1.5))),
                    $"side {side}: the gangway's doorway is walled up");
                // The ends: closed across the platforms, open where each beam's trains come and go.
                foreach (int end in new[] { -1, 1 })
                {
                    Assert.Less(Reach(At(end * (half + 4.0), side * platform, shape.PlatformTop + 1.5), At(0.0, side * platform, shape.PlatformTop + 1.5)), 4.2f,
                        $"side {side}, end {end}: the hall's end is open across the platform");
                }
                foreach (double up in new[] { 0.6, MonorailCarKit.RoofTop + 0.1 })
                {
                    foreach (double out_ in new[] { station.BeamOut, station.BeamOut + MonorailNetwork.CarHalfWidth - 0.1 })
                    {
                        Assert.IsTrue(float.IsInfinity(Reach(At(-half - 6.0, side * out_, station.Top + up), At(half + 6.0, side * out_, station.Top + up))),
                            $"side {side}: something stands in the trains' way through the block, {up:F1} m over the beam and {out_:F1} m out");
                    }
                }
            }
            // The roof, and nothing of the open station left under it.
            Assert.That(SolidUnder(At(0.0, 0.0, shape.BlockTop), 2.0f, 3.0f), Is.EqualTo((float)shape.BlockTop).Within(0.06f), "the block has no roof");
            Assert.That(SolidUnder(At(half + 8.0, 0.0, shape.BlockTop), 2.0f, 3.0f), Is.Not.EqualTo((float)shape.BlockTop).Within(1.0f), "the block goes on past the station's end");
        }

        [UnityTest]
        public IEnumerator AGateBlockIsSolidAndTheTrainsWayThroughItIsOpen()
        {
            CityStreamer streamer = Streamer(2, out Transform viewer);
            streamer.GetComponent<MonorailTrains>().enabled = false;   // no train stands in the way of what is measured
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            Assert.IsNotEmpty(monorail.Gates, "the test city has no gate block");
            MonorailGate gate = monorail.Gates[0];
            Assert.AreEqual(MonorailCarKit.RoofTop, (float)MonorailNetwork.CarHeight, 1e-4f, "the plan and the car disagree on how high a car is");
            var middle = new Vector3((float)gate.P.X, (float)gate.Top, (float)gate.P.Y);
            viewer.position = middle;
            streamer.StreamAround(middle, int.MaxValue);
            yield return null;
            Physics.SyncTransforms();
            Vector3 At(double along, double left, double y)
            {
                Vec2 p = gate.At(along, left);
                return new Vector3((float)p.X, (float)y, (float)p.Y);
            }
            float Reach(Vector3 from, Vector3 to)
            {
                return Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : float.PositiveInfinity;
            }
            double half = gate.HalfLength, blockHalf = MonorailGate.HalfWidth, storeys = gate.Ceiling + StationShape.BlockFloor;
            for (int side = -1; side <= 1; side += 2)
            {
                // Each storey's wall from outside, and the sill beside the trains; the arcade over the sill is open.
                for (int storey = 0; storey < gate.Storeys; storey++)
                {
                    double y = storeys + storey * StationShape.BlockStorey + 1.8;
                    Assert.That(Reach(At(1.5, side * (blockHalf + 2.0), y), At(1.5, 0.0, y)), Is.InRange(1.9f, 2.3f), $"side {side}: no wall on storey {storey}");
                }
                Assert.AreEqual(2.0f, Reach(At(1.5, side * (blockHalf + 2.0), gate.Top + 0.5), At(1.5, 0.0, gate.Top + 0.5)), 0.1f, $"side {side}: no sill beside the trains");
                // The trains' way through, at the beams' top and at a car's roof, by each beam and out at a car's side.
                foreach (double up in new[] { 0.6, MonorailNetwork.CarHeight + 0.1 })
                {
                    foreach (double out_ in new[] { MonorailNetwork.BeamOut, MonorailNetwork.BeamOut + MonorailNetwork.CarHalfWidth - 0.1 })
                    {
                        Assert.IsTrue(float.IsInfinity(Reach(At(-half - 6.0, side * out_, gate.Top + up), At(half + 6.0, side * out_, gate.Top + up))),
                            $"side {side}: something stands in the trains' way through the gate, {up:F1} m over the beam and {out_:F1} m out");
                    }
                }
            }
            // A deck under the beams, a roof, and the street open under it.
            Assert.That(SolidUnder(At(0.0, 0.0, gate.BlockTop), 2.0f, 3.0f), Is.EqualTo((float)gate.BlockTop).Within(0.06f), "the gate has no roof");
            float deck = (float)(gate.Top - MonorailNetwork.BeamDepth);
            Assert.That(SolidUnder(At(2.0, 0.0, gate.Top + 0.3), 0.0f, 4.0f), Is.EqualTo(deck).Within(0.06f), "no deck under the beams");
            Assert.Less(SolidUnder(At(half * 0.5, MonorailGate.HalfWidth - 1.0, gate.Under - 0.3), 0.0f, 60.0f), (float)gate.Ground + 1.0f, "the gate is not open to the street under it");
        }
    }
}
