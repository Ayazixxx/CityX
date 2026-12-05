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

        /// <summary>The first station on the way (not an end) no higher over its street than <paramref name="most"/>.</summary>
        private static MonorailStation StationNearTheStreet(MonorailNetwork monorail, double most)
        {
            foreach (MonorailStation candidate in monorail.Stations)
            {
                // (An ordinary one: open platforms under canopies, not a district centre's hall.)
                if (!candidate.End && candidate.Centre < 0 && candidate.Top - candidate.Ground < most)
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
                foreach (double along in new[] { -26.5, 0.0, 26.5 })
                {
                    Vector3 on = At(shape.At(along, side * (shape.Outer - 0.6)));
                    on.y = (float)shape.PlatformTop;
                    Assert.That(SolidUnder(on, 1.0f, 2.0f), Is.EqualTo((float)shape.PlatformTop).Within(0.06f), $"no platform on side {side}, {along} m along");
                }
            }

            // The stair towers: something to stand on at the middle of every flight and landing, at its own height, down to the street.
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
                // The platform runs on onto its stair's head, in the lane by the cars: nothing shuts its end there, and the rest of
                // that end is railed.
                float sign = side == 0 ? 1.0f : -1.0f;
                int end = shape.StairEnd(side);
                Vector3 onto = At(shape.At(end * StationShape.HalfLength, sign * (shape.Edge + StationShape.StairWidth * 0.5)));
                onto.y = (float)shape.PlatformTop;
                Assert.IsFalse(Physics.CheckCapsule(onto + Vector3.up * 0.6f, onto + Vector3.up * 2.2f, 0.4f, ~0, QueryTriggerInteraction.Ignore),
                    $"side {side}: something shuts the way from the platform onto its stair");
                if (shape.Outer - shape.LaneEdge(side) > 0.3)
                {
                    Vector3 railed = At(shape.At(end * StationShape.HalfLength, sign * (shape.LaneEdge(side) + shape.Outer) * 0.5));
                    railed.y = (float)shape.PlatformTop + 0.6f;
                    Assert.IsTrue(Physics.CheckSphere(railed, 0.3f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: the platform's end is open beside its stair, over the drop");
                }
                if (!shape.HasLift[side])
                {
                    Vector3 shut = At(shape.At(-end * StationShape.HalfLength, sign * (shape.Edge + shape.Outer) * 0.5));
                    shut.y = (float)shape.PlatformTop + 0.6f;
                    Assert.IsTrue(Physics.CheckSphere(shut, 0.3f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: the platform's other end is open over the drop");
                    continue;
                }
                // The other end runs on over a gangway to its lift (StationShape.PlaceLift): as wide as the shaft, railed either side,
                // the shaft's front across its end; what is left of the platform's end either side of it is railed.
                double liftEnd = -end, column = shape.ColumnOut[side], reach = StationShape.LiftOuterHalf;
                double gangway = liftEnd * (StationShape.HalfLength + StationShape.LiftGangway * 0.5);
                Vector3 over = At(shape.At(gangway, sign * column));
                over.y = (float)shape.PlatformTop;
                Assert.That(SolidUnder(over, 1.0f, 2.0f), Is.EqualTo((float)shape.PlatformTop).Within(0.06f), $"side {side}: no gangway from the platform's end to its lift");
                Assert.IsFalse(Physics.CheckCapsule(over + Vector3.up * 0.6f, over + Vector3.up * 2.2f, 0.4f, ~0, QueryTriggerInteraction.Ignore),
                    $"side {side}: something stands in the gangway to the lift");
                foreach (double edge in new[] { column - reach, column + reach })
                {
                    Vector3 rail = At(shape.At(gangway, sign * edge));
                    rail.y = (float)shape.PlatformTop + 0.6f;
                    Assert.IsTrue(Physics.CheckSphere(rail, 0.15f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: the gangway to the lift is open over the drop, {edge - shape.Edge:F1} m from the cars");
                }
                foreach (double beside in new[] { (shape.Edge + column - reach) * 0.5, (column + reach + shape.Outer) * 0.5 })
                {
                    Vector3 shut = At(shape.At(liftEnd * StationShape.HalfLength, sign * beside));
                    shut.y = (float)shape.PlatformTop + 0.6f;
                    Assert.IsTrue(Physics.CheckSphere(shut, 0.15f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: the platform's end is open over the drop beside its lift's gangway");
                }
                Vector3 front = At(shape.At(liftEnd * (StationShape.HalfLength + StationShape.LiftGangway + StationShape.LiftWall * 0.5), sign * (column + StationShape.LiftDoor * 0.5 + 0.35)));
                front.y = (float)shape.PlatformTop + 1.0f;
                Assert.IsTrue(Physics.CheckSphere(front, 0.15f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: the lift's shaft does not close the gangway's end");
            }

            // The pavement of its street is clear all along it: the station stands behind it, on ground of its own.
            double besideIt = station.Off >= 0.0 ? 1.0 : -1.0, pavement = plan.Data.Config.SidewalkWidth;
            for (double along = -StationShape.HalfLength - MonorailPlanner.StationStairs; along <= StationShape.HalfLength + MonorailPlanner.StationStairs; along += 4.0)
            {
                Vec2 p = shape.At(along, -station.Off + besideIt * (station.RoadHalf + pavement * 0.5));
                if (MonorailPlanner.OnACarriageway(plan, p, 0.5))
                {
                    continue;   // (a side street's mouth)
                }
                Vector3 feet = At(p);
                feet.y = (float)plan.GroundHeight(p.X, p.Y);
                Assert.IsFalse(Physics.CheckCapsule(feet + Vector3.up * 1.0f, feet + Vector3.up * 2.2f, 0.4f, ~0, QueryTriggerInteraction.Ignore),
                    $"something of the station stands on its street's pavement {along:F0} m along it");
            }

            // Its frames stand under its platforms, and the carriageway beside it is clear from kerb to kerb.
            foreach (double along in shape.Columns)
            {
                foreach (double left in new[] { shape.ColumnOut[0], -shape.ColumnOut[1] })
                {
                    Vec2 foot = shape.At(along, left);
                    Vector3 column = At(foot);
                    column.y = (float)plan.GroundHeight(foot.X, foot.Y) + 3.0f;
                    // (A column is a shell: the ball is big enough to touch its faces from inside.)
                    Assert.IsTrue(Physics.CheckSphere(column, (float)MonorailPlanner.ColumnSize * 0.5f + 0.1f, ~0, QueryTriggerInteraction.Ignore), $"no column of the frame {along:F0} m along, {left:F1} m to the left");
                }
                for (double across = -station.RoadHalf + 0.6; across <= station.RoadHalf - 0.6; across += 0.8)
                {
                    Vec2 p = shape.At(along, across - station.Off);
                    Vector3 road = At(p);
                    road.y = (float)plan.GroundHeight(p.X, p.Y) + 2.5f;
                    Assert.IsFalse(Physics.CheckSphere(road, 0.4f, ~0, QueryTriggerInteraction.Ignore), $"something of the station stands in the carriageway, {along:F0} m along, {across:F1} m from its middle");
                }
            }
        }

        [UnityTest]
        public IEnumerator ADistrictCentresStationIsAHallWithLongWindowsARoofAndAPortalAtEitherEnd()
        {
            CityStreamer streamer = Streamer(4, out Transform viewer);
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            MonorailStation station = null;
            int halls = 0, open = 0;
            foreach (MonorailStation candidate in monorail.Stations)
            {
                bool hall = monorail.ShapeOf(plan, candidate.Id).Hall;
                Assert.AreEqual(candidate.Centre >= 0, hall, $"station {candidate.Id}: a hall that serves no centre, or a centre's station left open");
                halls += hall ? 1 : 0;
                open += hall ? 0 : 1;
                if (hall && (station == null || station.End && !candidate.End))
                {
                    station = candidate;
                }
            }
            Assert.Greater(halls, 0, "no station of the line is a hall");
            Assert.Greater(open, 0, "every station of the line is a hall: they are not all alike");
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            var middle = new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y);
            viewer.position = middle;
            streamer.StreamAround(middle, int.MaxValue);
            yield return null;
            Physics.SyncTransforms();
            Vector3 At(Vec2 p, double y) => new Vector3((float)p.X, (float)y, (float)p.Y);
            float top = (float)shape.PlatformTop;

            for (int side = -1; side <= 1; side += 2)
            {
                // A roof over the platform, a hall's height up.
                Vector3 standing = At(shape.At(4.0, side * (shape.Edge + shape.Width * 0.5)), top + 0.2);
                Assert.IsTrue(Physics.Raycast(standing, Vector3.up, out RaycastHit roof, 12.0f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: no roof over the platform");
                Assert.AreEqual(top + (float)StationShape.HallHeight, roof.point.y, 0.1f, $"side {side}: the roof is not a hall's height over the platform");
                // The wall beside it: a sill and a head, and between them, in the middle of a panel, the open window.
                double wall = side * (shape.Outer + StationShape.HallWall * 0.5);
                // (In the middle of the station, which is the middle of a panel: a pier stands where two panels meet.)
                // (A wall of the mesh is a shell: the ball is big enough to touch its faces from its middle.)
                Assert.IsTrue(Physics.CheckSphere(At(shape.At(0.0, wall), top + 0.6), 0.15f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: no sill to the hall's wall");
                Assert.IsTrue(Physics.CheckSphere(At(shape.At(0.0, wall), top + StationShape.HallHead + 0.6), 0.15f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: no head over the hall's window");
                Assert.IsFalse(Physics.CheckSphere(At(shape.At(0.0, wall), top + 2.3), 0.15f, ~0, QueryTriggerInteraction.Ignore), $"side {side}: the hall's window is walled up");
            }
            // The roof is over the beams too, and the trains come in under a head at either end: a car's roof (3.9 m over the platforms) clears it.
            Assert.IsTrue(Physics.Raycast(At(shape.At(0.0, 0.0), station.Top + 0.5), Vector3.up, out RaycastHit over, 12.0f, ~0, QueryTriggerInteraction.Ignore), "no roof over the beams");
            Assert.AreEqual(top + (float)StationShape.HallHeight, over.point.y, 0.1f, "the roof over the beams is not the platforms' roof");
            for (int end = -1; end <= 1; end += 2)
            {
                double at = end * (StationShape.HalfLength + StationShape.HallWall * 0.5);
                for (int beam = -1; beam <= 1; beam += 2)
                {
                    Vector3 car = At(shape.At(at, beam * station.BeamOut), top + 2.0);
                    // (A train may be coming through the portal at this moment: a car is not something in a car's way.)
                    string inTheWay = null;
                    foreach (Collider found in Physics.OverlapBox(car, new Vector3(1.7f, 1.85f, 0.05f), Quaternion.LookRotation(At(station.Along, 0.0)), ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (found.GetComponentInParent<MonorailTrains>() == null && found.transform.root.name != "Monorail trains")
                        {
                            inTheWay = found.name;
                        }
                    }
                    Assert.IsNull(inTheWay, $"end {end}: something of the hall stands in a car's way on beam {beam}");
                }
                Assert.IsTrue(Physics.CheckSphere(At(shape.At(at, 0.0), top + (StationShape.HallPortal + StationShape.HallHeight) * 0.5), 0.15f, ~0, QueryTriggerInteraction.Ignore),
                    $"end {end}: no head over the portal");
            }

            // Under its roof it is lit by day too.
            var lamps = streamer.GetComponent<MonorailStationLamps>();
            Assert.IsNotNull(lamps, "the city's stations have no lamps");
            lamps.enabled = false;
            lamps.Look(middle, 1.0f);
            IReadOnlyList<Light> lit = lamps.LampsOf(station.Id);
            Assert.IsNotNull(lit, "a hall beside the viewer has no lamps");
            foreach (Light lamp in lit)
            {
                Assert.IsTrue(lamp.isActiveAndEnabled, "a hall's lamp is out by day");
                Assert.That(lamp.transform.position.y, Is.InRange(top + 3.5f, top + (float)StationShape.HallHeight), "a hall's lamp is not under its roof");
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
    }
}
