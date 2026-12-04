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
                if (!candidate.End && candidate.BlockStoreys == 0 && candidate.Top - candidate.Ground < MonorailPlanner.RailHeight + 2.0)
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

            Vector3 middle = V(station.P, station.Top);
            player.transform.position = V(shape.At(0.0, shape.StairOut + 2.5), ground + 0.3);
            streamer.StreamAround(middle, int.MaxValue);
            streamer.Rebuild();
            streamer.StreamAround(middle, int.MaxValue);
            Physics.SyncTransforms();
            for (int i = 0; i < 3; i++) yield return null;
            CityHaze.Clear();

            // From the far pavement, a little down the street: the whole station on its columns.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-1-station-from-the-street", V(shape.At(-52.0, -(shape.StairOut + 2.0)), ground + 2.2), V(shape.At(0.0, 2.0), station.Top - 2.0));
            // From under it, along the carriageway.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-2-under-the-station", V(shape.At(-44.0, 4.0), ground + 2.2), V(shape.At(10.0, 0.0), station.Top - 4.0));
            // On a platform, looking along it and across the beam.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-3-on-the-platform",
                V(shape.At(-StationShape.HalfLength + 3.0, shape.Edge + shape.Width * 0.7), shape.PlatformTop + 2.4), V(shape.At(20.0, -1.0), shape.PlatformTop + 0.6));
            // At the foot of a stair, looking up it.
            StationStair last = shape.Stairs[0][shape.Stairs[0].Count - 1];
            Vec2 awayFromFoot = (last.To - last.From).Normalized;
            BuildingShapeCapture.Shoot(camera, folder, "monorail-4-stair-from-its-foot", V(last.To + awayFromFoot * 5.0, plan.GroundHeight(last.To.X, last.To.Y) + 2.2),
                V(shape.Stairs[0][0].From, shape.PlatformTop - 2.0));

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
                V(shape.At(-StationShape.HalfLength + 3.0, shape.Edge + shape.Width * 0.7), shape.PlatformTop + 2.4), V(shape.At(20.0, -1.0), shape.PlatformTop + 0.9));
            MonorailStationSigns.Of(streamer).Look(middle, standing + 95.0);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-17-next-train-sign",
                V(shape.At(-6.0, shape.Edge + shape.Width * 0.8), shape.PlatformTop + 2.3), V(shape.At(0.0, shape.Edge + 0.3), shape.PlatformTop + MonorailStationSigns.BoardHeight));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-9-a-door-from-the-platform",
                cars[1].TransformPoint(4.6f, MonorailCarKit.Floor + 2.1f, MonorailCarKit.DoorAt - 2.2f), cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 1.3f, MonorailCarKit.DoorAt));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-10-train-from-the-street", V(shape.At(-52.0, -(shape.StairOut + 2.0)), ground + 2.2), V(shape.At(0.0, 2.0), station.Top - 2.0));
            float fieldOfView = camera.fieldOfView;
            camera.fieldOfView = 80.0f;
            BuildingShapeCapture.Shoot(camera, folder, "monorail-11-inside-a-car",
                cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 2.0f, -MonorailCarKit.HalfLength + 0.5f), cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 1.3f, 3.0f));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-12-inside-across-the-car",
                cars[1].TransformPoint(-1.1f, MonorailCarKit.Floor + 2.0f, 0.6f), cars[1].TransformPoint(1.4f, MonorailCarKit.Floor + 1.2f, 2.6f));
            camera.fieldOfView = fieldOfView;

            // The beam on its piers down the street, from the pavement beyond the station.
            line.BeamAt(station.S + along, 1, out Vec2 far, out Vec2 farAlong, out double farTop);
            Vector3 beside = V(far + farAlong.Perp * 9.0, plan.GroundHeight(far.X, far.Y) + 2.2);
            streamer.StreamAround(beside, int.MaxValue);
            for (int i = 0; i < 3; i++) yield return null;
            line.At(station.S + along * 0.35, out Vec2 toward, out _, out double towardTop);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-5-beam-down-the-street", beside, V(toward, towardTop - 3.0));
            // Standing on the beam.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-6-on-the-beam", V(far, farTop + 2.3), V(toward, towardTop + 0.5));
            // A train on its way down the street, from the same pavement; and by night at the station.
            if (running >= 0.0)
            {
                trains.Run(beside, running);
                for (int i = 0; i < 2; i++) yield return null;
                BuildingShapeCapture.Shoot(camera, folder, "monorail-13-train-down-the-street", beside, V(toward, towardTop - 1.0));
            }
            // And from high over it.
            Vector3 high = V(station.P + station.Along.Perp * 140.0 - station.Along * 60.0, station.Top + 150.0);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-7-from-above", high, V(station.P, station.Top));

            cycle.TimeOfDay = SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();
            streamer.StreamAround(middle, int.MaxValue);
            trains.Run(middle, standing);
            MonorailStationLamps.Of(streamer).Look(middle, DayNightCycle.Daylight);
            for (int i = 0; i < 3; i++) yield return null;
            cars = trains.CarsOf(station.Line, 0);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-14-train-at-the-platform-by-night",
                V(shape.At(-StationShape.HalfLength + 3.0, shape.Edge + shape.Width * 0.7), shape.PlatformTop + 2.4), V(shape.At(20.0, -1.0), shape.PlatformTop + 0.9));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-15-inside-a-car-by-night",
                cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 2.0f, -MonorailCarKit.HalfLength + 0.5f), cars[1].TransformPoint(0.0f, MonorailCarKit.Floor + 1.3f, 3.0f));
            BuildingShapeCapture.Shoot(camera, folder, "monorail-16-station-from-the-street-by-night", V(shape.At(-52.0, -(shape.StairOut + 2.0)), ground + 2.2), V(shape.At(0.0, 2.0), station.Top - 2.0));


            // A station with a block over it: from down the street, from the pavement beside it, inside its hall, and from above.
            MonorailStation blocked = monorail.Stations.Find(s => s.BlockStoreys > 0);
            if (blocked != null)
            {
                StationShape block = monorail.ShapeOf(plan, blocked.Id);
                Vector3 blockMiddle = V(blocked.P, blocked.Top);
                cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
                DynamicGI.UpdateEnvironment();
                player.transform.position = V(block.At(0.0, block.StairOut + 2.5), blocked.Ground + 0.3);
                streamer.StreamAround(blockMiddle, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(blockMiddle, int.MaxValue);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                double blockGround = blocked.Ground, roadHalf = StationShape.RoadHalfAt(plan, blocked.P);
                // A train standing in it, if one ever does at a time the capture can find.
                MonorailTimetable times = MonorailTimetable.For(monorail, blocked.Line);
                int blockStop = monorail.Lines[blocked.Line].Stations.IndexOf(blocked.Id);
                for (double t = 0.0; t < times.Cycle; t += 0.25)
                {
                    TrainState at = times.At(0, t);
                    if (at.Stop == blockStop && at.Doors > 0.999)
                    {
                        trains.Run(blockMiddle, t);
                        break;
                    }
                }
                for (int i = 0; i < 2; i++) yield return null;
                BuildingShapeCapture.Shoot(camera, folder, "monorail-20-block-down-the-street", V(block.At(-95.0, -(roadHalf - 1.5)), blockGround + 2.2), V(block.At(0.0, 0.0), blocked.Top + 12.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-21-block-from-the-pavement", V(block.At(-50.0, roadHalf + 1.5), blockGround + 2.2), V(block.At(-10.0, 0.0), blocked.Top + 8.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-22-block-end-with-the-trains-doorway", V(block.At(-70.0, 3.0), blocked.Top + 6.0), V(block.At(-20.0, 0.0), blocked.Top + 3.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-23-block-hall-from-the-platform",
                    V(block.At(-StationShape.HalfLength + 3.0, block.Edge + block.Width * 0.7), block.PlatformTop + 2.4), V(block.At(20.0, -1.0), block.PlatformTop + 1.2));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-24-block-from-above", V(block.At(-110.0, 70.0), block.BlockTop + 45.0), V(block.At(0.0, 0.0), blocked.Top + 10.0));
            }


            // A gate block between two stations, a train running through it: from down the street and from beside it.
            if (monorail.Gates.Count > 0)
            {
                MonorailGate gate = monorail.Gates[0];
                foreach (MonorailGate candidate in monorail.Gates)
                {
                    if (candidate.Storeys > gate.Storeys) gate = candidate;
                }
                Vector3 gateMiddle = V(gate.P, gate.Top);
                player.transform.position = V(gate.At(0.0, MonorailGate.HalfWidth + 6.0), gate.Ground + 0.3);
                streamer.StreamAround(gateMiddle, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(gateMiddle, int.MaxValue);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                MonorailTimetable times = MonorailTimetable.For(monorail, gate.Line);
                for (double t = 0.0; t < times.Cycle; t += 0.1)
                {
                    TrainState at = times.At(0, t);
                    if (at.Direction > 0 && System.Math.Abs(at.S - (gate.S - gate.HalfLength - 8.0)) < 1.0)
                    {
                        trains.Run(gateMiddle, t);
                        break;
                    }
                }
                for (int i = 0; i < 2; i++) yield return null;
                double gateRoad = StationShape.RoadHalfAt(plan, gate.P);
                BuildingShapeCapture.Shoot(camera, folder, "monorail-30-gate-down-the-street", V(gate.At(-70.0, gateRoad - 1.5), gate.Ground + 2.2), V(gate.At(0.0, 0.0), gate.Top + 8.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-31-gate-from-the-pavement", V(gate.At(-28.0, -(gateRoad + 1.5)), gate.Ground + 2.2), V(gate.At(-4.0, 0.0), gate.Top + 6.0));
                BuildingShapeCapture.Shoot(camera, folder, "monorail-32-gate-from-the-beam", V(gate.At(-gate.HalfLength - 40.0, MonorailNetwork.BeamOut), gate.Top + 2.4), V(gate.At(0.0, 0.0), gate.Top + 5.0));
            }

            Object.Destroy(camera.gameObject);
            CityScale.Active = before;
#else
            yield break;
#endif
        }
    }
}
