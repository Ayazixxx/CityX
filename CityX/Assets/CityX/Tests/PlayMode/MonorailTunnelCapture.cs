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
    /// Not a test: the monorail through the buildings of the game's city (World.MonorailTunnels, docs/LAYERED_CITY_PLAN.md; the owner's
    /// photos of Chongqing's Liziba): for the first buildings the line goes through, the mouth it goes in by from the street and from
    /// over the street, a train in the mouth, and the tunnel from inside. Written to Logs/CityShots/tunnel-*.png.
    /// Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class MonorailTunnelCapture
    {
        private const int Buildings = 3;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderTheLineThroughTheBuildings()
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
            var camera = new GameObject("TunnelCam").AddComponent<Camera>();
            camera.fieldOfView = 65.0f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 3000.0f;
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            PlanWorld plan = world.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            MonorailLine line = monorail.Lines[0];
            Assert.IsNotNull(line.Inside, "the game's line goes through no building");
            MonorailTrains trains = MonorailTrains.Of(streamer);
            trains.enabled = false;   // the capture sets the clock itself
            MonorailTimetable timetable = MonorailTimetable.For(monorail, line.Id);
            Vector3 V(Vec2 p, double y) => new Vector3((float)p.X, (float)y, (float)p.Y);

            int shown = 0, lastSite = -1;
            for (double s = 0.0; s < line.Length && shown < Buildings; s += 2.0)
            {
                if (!line.IsInside(s))
                {
                    continue;
                }
                line.At(s, out Vec2 at, out Vec2 along, out double top);
                int id = plan.BuildingAtHeight(at.X, top + 2.0, at.Y);
                if (id < 0 || id == lastSite)
                {
                    continue;
                }
                lastSite = id;
                BuildingSite site = plan.Buildings[id];
                BuildingTunnel tunnel = MonorailTunnels.Of(site);
                if (tunnel == null)
                {
                    Debug.Log($"tunnel capture: building {id} at {s:F0} m along stands on the line with no tunnel through it");
                    continue;
                }
                shown++;
                // Where the line goes into it: the first place along the line that is in the building.
                double mouth = s;
                line.StreetAt(mouth, out double off, out double roadHalf);
                Vec2 toStreet = along.Perp * (off >= 0.0 ? -1.0 : 1.0);
                double ground = plan.GroundHeight(at.X, at.Y), carriageway = System.Math.Abs(off);
                Debug.Log($"tunnel capture {shown}: building {id} ({site.Params.Width:F0} x {site.Params.Depth:F0} x {site.Params.Height:F0} m), its mouth {mouth:F0} m along, "
                    + $"tunnel storeys {tunnel.FirstStorey}..{tunnel.LastStorey}, {tunnel.To - tunnel.From:F1} m wide, the beams' top {top - site.BaseHeight:F1} m over its floor");

                Vector3 middle = V(at, top);
                player.transform.position = V(at - along * 60.0 + toStreet * carriageway, ground + 0.3);
                streamer.StreamAround(middle, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(middle, int.MaxValue);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();

                // A train with its nose in the mouth, if one comes this way.
                double clock = -1.0;
                for (double t = 0.0; t < timetable.Cycle && clock < 0.0; t += 0.25)
                {
                    TrainState state = timetable.At(0, t);
                    if (state.Stop < 0 && state.Direction > 0 && System.Math.Abs(state.S - (mouth + 4.0)) < 2.5)
                    {
                        clock = t;
                    }
                }
                if (clock >= 0.0)
                {
                    trains.Run(middle, clock);
                }
                for (int i = 0; i < 2; i++) yield return null;

                string name = $"tunnel-{shown}";
                // From the pavement across the carriageway, back along the line: the end wall and the line going into it.
                Vec2 fromTheStreet = at - along * 42.0 + toStreet * (carriageway + roadHalf * 0.6);
                BuildingShapeCapture.Shoot(camera, folder, name + "-a-mouth-from-the-street", V(fromTheStreet, plan.GroundHeight(fromTheStreet.X, fromTheStreet.Y) + 2.2), V(at + along * 4.0, top + 2.0));
                // From over the street, further back and higher: the block, the street and the line (the owner's first photo).
                Vec2 fromAbove = at - along * 70.0 + toStreet * carriageway;
                BuildingShapeCapture.Shoot(camera, folder, name + "-b-from-over-the-street", V(fromAbove, ground + 44.0), V(at + along * 12.0, top + 4.0));
                // Square on to the mouth, from the beams outside it.
                BuildingShapeCapture.Shoot(camera, folder, name + "-c-into-the-mouth", V(at - along * 26.0, top + 3.4), V(at + along * 10.0, top + 2.4));
                // Inside the tunnel, looking on along it.
                BuildingShapeCapture.Shoot(camera, folder, name + "-d-in-the-tunnel", V(at + along * 8.0 - toStreet * 1.2, top + 3.0), V(at + along * 40.0, top + 1.5));
                // And the street front of the building, with the tunnel behind its windows.
                Vec2 beforeIt = at + along * System.Math.Min(30.0, site.Params.Width * 0.4) + toStreet * (carriageway + roadHalf * 0.5);
                BuildingShapeCapture.Shoot(camera, folder, name + "-e-its-street-front", V(beforeIt, plan.GroundHeight(beforeIt.X, beforeIt.Y) + 2.2), V(at + along * 30.0, top + 1.0));
            }
            Assert.Greater(shown, 0, "no building of the game's city has the line through it");

            // And a building the line goes OVER: one kept under the beams (too shallow for a tunnel, or too low).
            for (double s = 0.0; s < line.Length; s += 2.0)
            {
                if (!line.IsInside(s))
                {
                    continue;
                }
                line.At(s, out Vec2 at, out Vec2 along, out double top);
                int id = plan.BuildingAt(at.X, at.Y);
                if (id < 0 || plan.Buildings[id].Tunnel.Has || plan.Buildings[id].Top > top - MonorailNetwork.BeamDepth)
                {
                    continue;
                }
                BuildingSite low = plan.Buildings[id];
                line.StreetAt(s, out double off, out double roadHalf);
                Vec2 toStreet = along.Perp * (off >= 0.0 ? -1.0 : 1.0);
                double carriageway = System.Math.Abs(off);
                Vec2 over = at + along * System.Math.Min(20.0, low.Params.Width * 0.3);
                Debug.Log($"tunnel capture: building {id} ({low.Params.Width:F0} x {low.Params.Depth:F0} x {low.Params.Height:F0} m) is under the line {s:F0} m along, its roof {top - MonorailNetwork.BeamDepth - low.Top:F1} m under the beams");
                Vector3 middle = V(over, top);
                player.transform.position = V(over - along * 50.0 + toStreet * carriageway, plan.GroundHeight(over.X, over.Y) + 0.3);
                streamer.StreamAround(middle, int.MaxValue);
                streamer.Rebuild();
                streamer.StreamAround(middle, int.MaxValue);
                Physics.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
                CityHaze.Clear();
                Vec2 fromTheStreet = over - along * 38.0 + toStreet * (carriageway + roadHalf * 0.6);
                BuildingShapeCapture.Shoot(camera, folder, "tunnel-over-a-from-the-street", V(fromTheStreet, plan.GroundHeight(fromTheStreet.X, fromTheStreet.Y) + 2.2), V(over, top - 2.0));
                Vec2 fromAbove = over - along * 55.0 + toStreet * carriageway;
                BuildingShapeCapture.Shoot(camera, folder, "tunnel-over-b-from-over-the-street", V(fromAbove, plan.GroundHeight(over.X, over.Y) + 34.0), V(over + along * 10.0, top));
                break;
            }

            Object.Destroy(camera.gameObject);
            CityScale.Active = before;
#else
            yield break;
#endif
        }
    }
}
