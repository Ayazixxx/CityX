using System.Collections;
using CityX.Character;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the monorail in the game's city (docs/LAYERED_CITY_PLAN.md): a station from the street, from its platform and from the
    /// foot of its stair, the beam on its piers down a boulevard, and the line from above. Written to Logs/CityShots/monorail-*.png.
    /// Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class MonorailCapture
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderAStationAndTheLine()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            CityScale before = CityScale.Active;
            CityScale.Active = CityScale.Default;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/CityX/Scenes/CityMassing.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            string folder = BuildingShapeCapture.ShotsFolder;
            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            CityWorld world = CurrentWorld.Instance ?? new CityWorld(streamer.WorldSeed);
            BuildingShapeCapture.UseTheScenesAir();
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;
            cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();
            GameObject player = LocalPlayerBody.Find();
            player.GetComponent<PlayerInputReader>().enabled = false;
            var camera = new GameObject("MonorailCam").AddComponent<Camera>();
            camera.fieldOfView = 65.0f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 3000.0f;
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            PlanWorld plan = world.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            Assert.IsNotEmpty(monorail.Stations, "the game's city has no monorail");
            MonorailStation station = null;
            foreach (MonorailStation candidate in monorail.Stations)
            {
                if (!candidate.End && candidate.Top - candidate.Ground < MonorailPlanner.RailHeight + 2.0)
                {
                    station = candidate;
                    break;
                }
            }
            Assert.IsNotNull(station, "no station near the street");
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            MonorailLine line = monorail.Lines[station.Line];
            Debug.Log($"monorail capture: station {station.Id} at ({station.P.X:F0}, {station.P.Y:F0}), {station.Top - station.Ground:F1} m over the street; "
                + $"line {line.Length / 1000.0:F1} km, {monorail.Stations.Count} stations, {monorail.Piers.Count} piers");
            Vector3 V(Vec2 p, double y) => new Vector3((float)p.X, (float)y, (float)p.Y);
            double ground = station.Ground;

            // The line runs along one side of the street: that side's platform is over the pavement, the far pavement looks across at it.
            int near = station.Off >= 0.0 ? 0 : 1, farSide = 1 - near;
            double nearSign = near == 0 ? 1.0 : -1.0;
            double farPavement = -nearSign * (station.RoadHalf + System.Math.Abs(station.Off) + 2.0), streetMiddle = -station.Off;
            Vector3 middle = V(station.P, station.Top);
            player.transform.position = V(shape.At(0.0, farPavement), ground + 0.3);
            streamer.StreamAround(middle, int.MaxValue);
            streamer.Rebuild();
            streamer.StreamAround(middle, int.MaxValue);
            Physics.SyncTransforms();
            for (int i = 0; i < 3; i++) yield return null;
            CityHaze.Clear();

            // From the far pavement, a little down the street: the whole station on its frames.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-1-station-from-the-street", V(shape.At(-58.0, farPavement), ground + 2.2), V(shape.At(0.0, 2.0), station.Top - 2.0));
            // From under it, along the carriageway.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-2-under-the-station", V(shape.At(-50.0, streetMiddle), ground + 2.2), V(shape.At(10.0, 0.0), station.Top - 4.0));
            // On the platform over the pavement, looking along it and across the beams.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-3-on-the-platform",
                V(shape.At(-StationShape.HalfLength + 3.0, nearSign * (shape.Edge + shape.Width * 0.7)), shape.PlatformTop + 2.4), V(shape.At(20.0, -nearSign), shape.PlatformTop + 0.6));
            // That platform's stair, beyond the platform's end on the station's own ground: from the ground past its foot, and from the road.
            double way = shape.Way[near], towerEnd = way > 0.0 ? shape.TowerTo[near] : shape.TowerFrom[near], towerOut = nearSign * shape.StairOut[near];
            double towerMiddle = (shape.TowerFrom[near] + shape.TowerTo[near]) * 0.5;
            BuildingShapeCapture.Shoot(camera, folder, "monorail-4-stair-from-past-its-foot",
                V(shape.At(towerEnd + way * 11.0, towerOut + nearSign * 0.6), ground + 2.2), V(shape.At(towerEnd - way * 8.0, towerOut), ground + 7.0));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-18-stair-from-the-road",
                V(shape.At(towerMiddle + way * 6.0, streetMiddle), ground + 2.2), V(shape.At(towerMiddle - way * 2.0, towerOut), ground + 8.0));
            // On the platform: its end, running on onto the stair's head.
            double platformEnd = shape.StairEnd(near) * StationShape.HalfLength, lane = nearSign * (shape.Edge + StationShape.StairWidth * 0.5);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-25-platform-onto-the-stair",
                V(shape.At(platformEnd - way * 7.0, lane + nearSign * 0.8), shape.PlatformTop + 2.4), V(shape.At(platformEnd + way * 7.0, lane), shape.PlatformTop - 2.0));
            // Down the first flight from its head, and up it from the first turn.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-19-down-the-first-flight",
                V(shape.At(platformEnd + way * 1.2, lane), shape.PlatformTop + 2.4), V(shape.At(platformEnd + way * 10.0, lane), shape.PlatformTop - 4.0));
            // That platform's lift, beyond its other end: its doorway at the street under the platform, its front at the platform's end,
            // the whole shaft from the strip beyond it, and the cabin called up with its doors open.
            LiftPlan lift = LiftPlan.ForStation(plan, station.Id, near);
            if (lift != null)
            {
                LiftView.Of(streamer).LookForStations(middle);
                yield return null;
                Vector3 L(float x, float z, float y)
                {
                    lift.LocalToWorld(x, z, out double wx, out double wz);
                    return new Vector3((float)wx, y, (float)wz);
                }
                float street = lift.FloorY(0), liftTop = lift.FloorY(1), front = -(float)StationShape.LiftOuterHalfLong;
                BuildingShapeCapture.Shoot(camera, folder, "monorail-37-lift-at-the-street", L(2.6f, front - 6.5f, street + 2.2f), L(0.0f, front, street + 1.7f));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-38-lift-at-the-platforms-end", L(-0.9f, front - 7.0f, liftTop + 2.3f), L(0.0f, front, liftTop + 1.6f));
                // (From the strip beyond it, under the beams: across the street the other platform's stair stands before it.)
                BuildingShapeCapture.Shoot(camera, folder, "monorail-39-lift-shaft-from-the-strip-beyond",
                    V(shape.At(shape.LiftAlong[near] + shape.LiftEnd(near) * 17.0, nearSign * (shape.ColumnOut[near] - 4.5)), street + 2.2), L(0.0f, 0.0f, (street + liftTop) * 0.5f + 1.5f));
                Lifts.Shared.Do(lift, 1, LiftAsk.Call, Time.time);
                for (int i = 0; i < 300 && Lifts.Shared.DoorOpen(lift, 1, Time.time) < 0.999f; i++) yield return null;
                yield return null;
                BuildingShapeCapture.Shoot(camera, folder, "monorail-40-lift-open-on-the-platform", L(0.4f, front - 3.4f, liftTop + 2.2f), L(0.0f, 0.0f, liftTop + 1.5f));
                Lifts.Shared.Clear();
            }

            // From over the street: the station on its strip behind the pavement, the fronts cut back to it.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-20-station-on-its-strip-from-above",
                V(shape.At(-75.0, streetMiddle - nearSign * 6.0), ground + 42.0), V(shape.At(8.0, 0.0), ground + 6.0));
            // Along the pavement beside the line's strip, away from the station: the columns in the strip's middle, the fronts behind it.
            double pavementMiddle = streetMiddle + nearSign * (station.RoadHalf + plan.Data.Config.SidewalkWidth * 0.5);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-32-strip-beside-the-pavement",
                V(shape.At(-StationShape.HalfLength - 150.0, pavementMiddle), ground + 2.2), V(shape.At(-StationShape.HalfLength - 70.0, 0.0), ground + 9.0));

            // A train standing at the station, its doors open: from the platform, from the street, and inside a car.
            MonorailTrains trains = MonorailTrains.Of(streamer);
            trains.enabled = false;   // the capture sets the clock itself
            MonorailTimetable timetable = MonorailTimetable.For(monorail, station.Line);
            int stop = line.Stations.IndexOf(station.Id);
            double standing = -1.0, running = -1.0;
            double along = station.S + 160.0 < line.Length ? 160.0 : -160.0;
            for (double t = 0.0; t < timetable.Cycle; t += 0.25)
            {
                TrainState at = timetable.At(0, t);
                if (standing < 0.0 && at.Stop == stop && at.Doors > 0.999)
                {
                    standing = t;
                }
                if (running < 0.0 && at.Stop < 0 && System.Math.Abs(at.S - (station.S + along * 0.45)) < 3.0)
                {
                    running = t;
                }
            }
            Assert.GreaterOrEqual(standing, 0.0, "no train ever stands at the station");
            trains.Run(middle, standing);
            Transform[] cars = trains.CarsOf(station.Line, 0);
            Assert.IsNotNull(cars, "the train is not at the station");
            for (int i = 0; i < 2; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "monorail-8-train-at-the-platform",
                V(shape.At(-StationShape.HalfLength + 3.0, nearSign * (shape.Edge + shape.Width * 0.7)), shape.PlatformTop + 2.4), V(shape.At(20.0, -nearSign), shape.PlatformTop + 0.9));
            MonorailStationSigns.Of(streamer).Look(middle, standing + 95.0);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-17-next-train-sign",
                V(shape.At(-6.0, nearSign * (shape.Edge + shape.Width * 0.8)), shape.PlatformTop + 2.3), V(shape.At(0.0, nearSign * (shape.Edge + 0.3)), shape.PlatformTop + MonorailStationSigns.BoardHeight));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-9-a-door-from-the-platform",
                cars[1].TransformPoint(4.6f, MonorailCarKit.Floor + 2.1f, MonorailCarKit.DoorAt - 2.2f), cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 1.3f, MonorailCarKit.DoorAt));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-10-train-from-the-street", V(shape.At(-58.0, farPavement), ground + 2.2), V(shape.At(0.0, 2.0), station.Top - 2.0));
            float fieldOfView = camera.fieldOfView;
            camera.fieldOfView = 80.0f;
            BuildingShapeCapture.Shoot(camera, folder, "monorail-11-inside-a-car",
                cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 2.0f, -MonorailCarKit.HalfLength + 0.5f), cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 1.3f, 3.0f));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-12-inside-across-the-car",
                cars[1].TransformPoint(-1.1f, MonorailCarKit.Floor + 2.0f, 0.6f), cars[1].TransformPoint(1.4f, MonorailCarKit.Floor + 1.2f, 2.6f));
            camera.fieldOfView = fieldOfView;

            // The beams on their piers down the street, from the pavement across the road from them.
            line.At(station.S + along, out Vec2 far, out Vec2 farAlong, out double farTop);
            line.StreetAt(station.S + along, out double farOff, out double farHalf);
            double across = -farOff - (farOff >= 0.0 ? 1.0 : -1.0) * (farHalf + 1.6);
            Vector3 beside = V(far + farAlong.Perp * across, plan.GroundHeight(far.X, far.Y) + 2.2);
            streamer.StreamAround(beside, int.MaxValue);
            for (int i = 0; i < 3; i++) yield return null;
            line.At(station.S + along * 0.35, out Vec2 toward, out _, out double towardTop);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-5-beam-down-the-street", beside, V(toward, towardTop - 3.0));
            // From the middle of the road: the columns are on the pavement, the carriageway is clear.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-21-down-the-carriageway", V(far - farAlong.Perp * farOff, plan.GroundHeight(far.X, far.Y) + 2.2), V(toward - farAlong.Perp * farOff * 0.5, towardTop - 6.0));
            // On the pavement under the line, beside a column.
            MonorailPier beside1 = null;
            foreach (MonorailPier pier in monorail.Piers)
            {
                if (!pier.IsFrame && (pier.P - far).Length < 40.0 && (beside1 == null || (pier.P - far).Length < (beside1.P - far).Length))
                {
                    beside1 = pier;
                }
            }
            if (beside1 != null)
            {
                Vec2 foot = beside1.Foot(0);
                // (From out in the road, a little along from it.)
                Vec2 back = foot - beside1.Along * 8.0 - beside1.Along.Perp * (beside1.Feet[0] >= 0.0 ? 7.0 : -7.0);
                BuildingShapeCapture.Shoot(camera, folder, "monorail-22-a-column-on-the-pavement", V(back, plan.GroundHeight(back.X, back.Y) + 2.2), V((beside1.P + foot) * 0.5, beside1.Underside - 5.0));
            }
            // Standing on a beam.
            line.BeamAt(station.S + along, 1, out Vec2 onBeam, out _, out double onBeamTop);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-6-on-the-beam", V(onBeam, onBeamTop + 2.3), V(toward, towardTop + 0.5));
            // A train on its way down the street, from the same pavement; and by night at the station.
            if (running >= 0.0)
            {
                trains.Run(beside, running);
                for (int i = 0; i < 2; i++) yield return null;
                BuildingShapeCapture.Shoot(camera, folder, "monorail-13-train-down-the-street", beside, V(toward, towardTop - 1.0));
                // Its doors opened from inside on the move (MonorailDoors): from inside the car, looking out of the open doorway.
                MonorailDoors.Shared.Do(station.Line, 0, 1, 1, running - 3.0, running - 3.0);
                trains.Run(beside, running);
                for (int i = 0; i < 2; i++) yield return null;
                Transform[] moving = trains.CarsOf(station.Line, 0);
                if (moving != null)
                {
                    float wide = camera.fieldOfView;
                    camera.fieldOfView = 80.0f;
                    BuildingShapeCapture.Shoot(camera, folder, "monorail-31-doors-opened-on-the-move",
                        moving[1].TransformPoint(-1.3f, MonorailCarKit.Floor + 2.1f, MonorailCarKit.DoorAt - 2.6f), moving[1].TransformPoint(1.8f, MonorailCarKit.Floor + 1.2f, MonorailCarKit.DoorAt + 0.4f));
                    camera.fieldOfView = wide;
                }
                MonorailDoors.Shared.Clear();
            }
            // And from high over it.
            Vector3 high = V(shape.At(-80.0, streetMiddle), station.Top + 95.0);
            streamer.StreamAround(middle, int.MaxValue);
            for (int i = 0; i < 3; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "monorail-7-from-above", high, V(station.P, station.Top));

            // Where the line crosses its street from one side to the other: a frame astride the road. And a corner, from above.
            MonorailPier frame = null;
            foreach (MonorailPier pier in monorail.Piers)
            {
                if (pier.IsFrame && (frame == null || (pier.P - station.P).Length < (frame.P - station.P).Length))
                {
                    frame = pier;
                }
            }
            if (frame != null)
            {
                Vector3 at = V(frame.P - frame.Along * 34.0 + frame.Along.Perp * (frame.Feet[0] + 2.5), frame.Ground + 2.2);
                player.transform.position = at + Vector3.up * 400.0f;   // out of the picture
                streamer.StreamAround(at, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(at, int.MaxValue);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                BuildingShapeCapture.Shoot(camera, folder, "monorail-23-a-frame-astride-the-street", at, V(frame.P, frame.Underside - 3.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-24-the-crossing-from-above", V(frame.P - frame.Along * 60.0, frame.Underside + 70.0), V(frame.P + frame.Along * 10.0, frame.Underside));
            }

            // A corner the line takes through the block inside it: where it leaves its street, along its strip between the
            // buildings, and from above.
            foreach ((double cornerS, double cornerReach, bool inside) in line.Corners)
            {
                if (!inside)
                {
                    continue;
                }
                line.At(cornerS, out Vec2 apex, out Vec2 apexAlong, out double apexTop);
                line.At(cornerS - cornerReach * 0.75, out Vec2 approach, out Vec2 approachAlong, out double approachTop);
                line.At(cornerS - cornerReach - 45.0, out Vec2 leaving, out Vec2 leavingAlong, out _);
                line.StreetAt(cornerS - cornerReach - 45.0, out double leavingOff, out double leavingHalf);
                Vector3 onStrip = V(approach + approachAlong.Perp * 1.5, plan.GroundHeight(approach.X, approach.Y) + 2.2);
                player.transform.position = onStrip + Vector3.up * 400.0f;   // out of the picture
                streamer.StreamAround(onStrip, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(onStrip, int.MaxValue);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                BuildingShapeCapture.Shoot(camera, folder, "monorail-27-along-the-strip-through-a-block", onStrip, V(apex, apexTop - 6.0));
                Vec2 kerb = leaving - leavingAlong.Perp * (leavingOff + (leavingOff >= 0.0 ? -1.0 : 1.0) * (leavingHalf - 2.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-28-leaving-the-street-for-the-block", V(kerb, plan.GroundHeight(kerb.X, kerb.Y) + 2.2), V(approach, approachTop - 4.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-29-the-curve-from-above", V(apex - apexAlong * 40.0, apexTop + 150.0), V(apex, apexTop));
                Vector3 under = V(apex - apexAlong * 14.0 + apexAlong.Perp * 3.0, plan.GroundHeight(apex.X, apex.Y) + 2.2);
                BuildingShapeCapture.Shoot(camera, folder, "monorail-30-under-the-curve", under, V(apex + apexAlong * 30.0, apexTop - 3.0));
                break;
            }

            // A stretch built in steel: a girder head on its column, braced.
            MonorailPier steel = null;
            foreach (MonorailPier pier in monorail.Piers)
            {
                if (pier.Steel && !pier.IsFrame && (steel == null || (pier.P - station.P).Length < (steel.P - station.P).Length))
                {
                    steel = pier;
                }
            }
            if (steel != null)
            {
                Vec2 foot = steel.Foot(0);
                Vec2 from = foot - steel.Along * 10.0 - steel.Along.Perp * (steel.Feet[0] >= 0.0 ? 8.0 : -8.0);
                Vector3 at = V(from, plan.GroundHeight(from.X, from.Y) + 2.2);
                player.transform.position = at + Vector3.up * 400.0f;   // out of the picture
                streamer.StreamAround(at, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(at, int.MaxValue);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                BuildingShapeCapture.Shoot(camera, folder, "monorail-26-a-steel-pier", at, V((steel.P + foot) * 0.5, steel.Underside - 4.0));
            }

            cycle.TimeOfDay = SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();
            streamer.StreamAround(middle, int.MaxValue);
            trains.Run(middle, standing);
            MonorailStationLamps.Of(streamer).Look(middle, DayNightCycle.Daylight);
            for (int i = 0; i < 3; i++) yield return null;
            cars = trains.CarsOf(station.Line, 0);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-14-train-at-the-platform-by-night",
                V(shape.At(-StationShape.HalfLength + 3.0, nearSign * (shape.Edge + shape.Width * 0.7)), shape.PlatformTop + 2.4), V(shape.At(20.0, -nearSign), shape.PlatformTop + 0.9));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-15-inside-a-car-by-night",
                cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 2.0f, -MonorailCarKit.HalfLength + 0.5f), cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 1.3f, 3.0f));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-16-station-from-the-street-by-night", V(shape.At(-58.0, farPavement), ground + 2.2), V(shape.At(0.0, 2.0), station.Top - 2.0));

            // A district centre's station, by day again: a hall, its platforms and beams under one roof.
            MonorailStation centre = null;
            foreach (MonorailStation candidate in monorail.Stations)
            {
                if (candidate.Centre >= 0 && (centre == null || centre.End && !candidate.End))
                {
                    centre = candidate;
                }
            }
            if (centre != null)
            {
                StationShape hall = monorail.ShapeOf(plan, centre.Id);
                cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
                DynamicGI.UpdateEnvironment();
                Vector3 hallMiddle = V(centre.P, centre.Top);
                double hallSign = centre.Off >= 0.0 ? 1.0 : -1.0, hallGround = centre.Ground;
                double acrossTheStreet = -centre.Off - hallSign * (centre.RoadHalf + 2.0);
                player.transform.position = V(hall.At(0.0, acrossTheStreet), hallGround + 0.3);
                streamer.StreamAround(hallMiddle, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(hallMiddle, int.MaxValue);
                trains.Run(hallMiddle, running);
                MonorailStationLamps.Of(streamer).Look(hallMiddle, DayNightCycle.Daylight);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                // (A body's eyes over the ground where it stands: across the street the ground may be a bank higher.)
                Vec2 fromTheStreet = hall.At(-62.0, acrossTheStreet);
                BuildingShapeCapture.Shoot(camera, folder, "monorail-33-hall-from-the-street", V(fromTheStreet, plan.GroundHeight(fromTheStreet.X, fromTheStreet.Y) + 2.2), V(hall.At(0.0, 0.0), centre.Top + 2.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-34-hall-from-above", V(hall.At(-70.0, acrossTheStreet + hallSign * 4.0), hallGround + 40.0), V(hall.At(6.0, 0.0), centre.Top));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-35-in-the-hall",
                    V(hall.At(-StationShape.HalfLength + 4.0, hallSign * (hall.Edge + hall.Width * 0.6)), hall.PlatformTop + 2.4), V(hall.At(22.0, -hallSign * 1.0), hall.PlatformTop + 1.2));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-36-hall-portal-from-the-beam",
                    V(hall.At(-StationShape.HalfLength - 26.0, 0.0), centre.Top + 3.2), V(hall.At(0.0, 0.0), centre.Top + 2.4));
                // A hall's lift: the shaft's front in the opening of the hall's end wall, from the platform; and the hall's end from outside.
                for (int hallSide = 0; hallSide < 2; hallSide++)
                {
                    LiftPlan hallLift = LiftPlan.ForStation(plan, centre.Id, hallSide);
                    if (hallLift == null)
                    {
                        continue;
                    }
                    LiftView.Of(streamer).LookForStations(hallMiddle);
                    yield return null;
                    double liftSign = hallSide == 0 ? 1.0 : -1.0, liftEnd = hall.LiftEnd(hallSide);
                    BuildingShapeCapture.Shoot(camera, folder, "monorail-41-hall-lift-from-the-platform",
                        V(hall.At(liftEnd * (StationShape.HalfLength - 8.0), liftSign * (hall.Edge + 0.9)), hall.PlatformTop + 2.3),
                        V(hall.At(liftEnd * StationShape.HalfLength, liftSign * hall.ColumnOut[hallSide]), hall.PlatformTop + 1.7));
                    BuildingShapeCapture.Shoot(camera, folder, "monorail-42-hall-lift-from-outside",
                        V(hall.At(liftEnd * (StationShape.HalfLength + 20.0), liftSign * (hall.Outer + 9.0)), hallGround + 2.2),
                        V(hall.At(liftEnd * (StationShape.HalfLength + 1.5), liftSign * hall.ColumnOut[hallSide]), (hallGround + hall.PlatformTop) * 0.5 + 2.0));
                    break;
                }
            }

            // A station joined to the building beside it (StationJoins): the platform's outside opened onto the join's landing, the
            // flight along the wall to the building's doorway; from the platform, from the door's landing, and from the strip below.
            StationJoin join = null;
            foreach (StationJoin candidate in StationJoins.All(plan))
            {
                if (candidate.Risers > 0 && (join == null || candidate.Station < join.Station))
                {
                    join = candidate;
                }
            }
            if (join != null)
            {
                StationShape joined = monorail.ShapeOf(plan, join.Station);
                MonorailStation at = joined.Station;
                double joinSign = join.Platform == 0 ? 1.0 : -1.0, joinLane = joinSign * (join.Inner + join.Outer) * 0.5;
                double platformMiddle = (join.PlatformFrom + join.PlatformTo) * 0.5, doorMiddle = (join.DoorFrom + join.DoorTo) * 0.5, toDoor = doorMiddle > platformMiddle ? 1.0 : -1.0;
                cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
                DynamicGI.UpdateEnvironment();
                Vector3 joinMiddle = V(joined.At((join.From + join.To) * 0.5, joinLane), join.PlatformY);
                player.transform.position = V(joined.At(0.0, -joinSign * (joined.Outer + 30.0)), at.Ground + 0.3);
                streamer.StreamAround(joinMiddle, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(joinMiddle, int.MaxValue);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                Debug.Log($"monorail capture: join of station {join.Station}, platform {join.Platform} to building {join.Site}: {join.Risers} steps, floor {join.FloorY - join.PlatformY:+0.0;-0.0} m from the platform, "
                    + $"{join.Outer - join.Inner:F1} m wide");
                BuildingShapeCapture.Shoot(camera, folder, "monorail-43-join-from-the-platform",
                    V(joined.At(platformMiddle - toDoor * 5.0, joinSign * (joined.Outer - 2.4)), join.PlatformY + 2.4), V(joined.At(doorMiddle, joinLane), (join.PlatformY + join.FloorY) * 0.5 + 1.2));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-44-join-from-its-platform-landing",
                    V(joined.At(platformMiddle - toDoor * 0.6, joinLane), join.PlatformY + 2.3), V(joined.At(doorMiddle, joinLane + joinSign * 0.3), join.FloorY + 1.4));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-45-join-from-the-doors-landing",
                    V(joined.At(doorMiddle + toDoor * 0.9, joinSign * (join.Inner + 0.5)), join.FloorY + 2.3), V(joined.At(platformMiddle, joinLane), join.PlatformY + 1.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-46-join-from-the-strip-below",
                    V(joined.At((join.From + join.To) * 0.5 - toDoor * 14.0, joinLane - joinSign * 1.0), at.Ground + 2.2), V(joined.At((join.From + join.To) * 0.5, joinLane), (join.PlatformY + join.FloorY) * 0.5));
            }

            Object.Destroy(camera.gameObject);
            CityScale.Active = before;
#else
            yield break;
#endif
        }
    }
}
