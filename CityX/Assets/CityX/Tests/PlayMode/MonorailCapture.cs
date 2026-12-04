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
                V(shape.At(-StationShape.HalfLength + 3.0, StationShape.PlatformEdge + 2.6), shape.PlatformTop + 2.4), V(shape.At(20.0, -1.0), shape.PlatformTop + 0.6));
            // At the foot of a stair, looking up it.
            StationStair last = shape.Stairs[0][shape.Stairs[0].Count - 1];
            Vec2 awayFromFoot = (last.To - last.From).Normalized;
            BuildingShapeCapture.Shoot(camera, folder, "monorail-4-stair-from-its-foot", V(last.To + awayFromFoot * 5.0, plan.GroundHeight(last.To.X, last.To.Y) + 2.2),
                V(shape.Stairs[0][0].From, shape.PlatformTop - 2.0));

            // The beam on its piers down the street, from the pavement beyond the station.
            double along = station.S + 160.0 < line.Length ? 160.0 : -160.0;
            line.At(station.S + along, out Vec2 far, out Vec2 farAlong, out double farTop);
            Vector3 beside = V(far + farAlong.Perp * 9.0, plan.GroundHeight(far.X, far.Y) + 2.2);
            streamer.StreamAround(beside, int.MaxValue);
            for (int i = 0; i < 3; i++) yield return null;
            line.At(station.S + along * 0.35, out Vec2 toward, out _, out double towardTop);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-5-beam-down-the-street", beside, V(toward, towardTop - 3.0));
            // Standing on the beam.
            BuildingShapeCapture.Shoot(camera, folder, "monorail-6-on-the-beam", V(far, farTop + 2.3), V(toward, towardTop + 0.5));
            // And from high over it.
            Vector3 high = V(station.P + station.Along.Perp * 140.0 - station.Along * 60.0, station.Top + 150.0);
            BuildingShapeCapture.Shoot(camera, folder, "monorail-7-from-above", high, V(station.P, station.Top));

            Object.Destroy(camera.gameObject);
            CityScale.Active = before;
#else
            yield break;
#endif
        }
    }
}
