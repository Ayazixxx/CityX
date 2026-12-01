using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    /// Not a test: the inside of the blocks and the graded hills, in the game's own city (owner, 2026-11-30: "there is still a lot of empty
    /// space in between buildings this where alleyways or pedestrians zones or parking lots should be, start incorporating fences as well. also
    /// the hills are cool but they are glitchy with highway entrances/exits and streets that dont line up"). Round the spawn: the blocks from
    /// above, the nearest alleys from their mouths and from over them, a court of each use, a fenced yard of each use, the steepest junction,
    /// the nearest ramp's foot and the nearest step street's ends, to Logs/CityShots/grounds-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class BlockGroundsCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        private CityScale _scaleBefore;
        private CityStreamer _streamer;
        private Transform _viewer;
        private Camera _camera;
        private string _directory;
        private PlanWorld _plan;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CityScale.Active = _scaleBefore;
            yield break;
        }

        private float Ground(Vec2 p) => (float)_plan.GroundHeight(p.X, p.Y);

        private Vector3 World(Vec2 p, double over) => new Vector3((float)p.X, Ground(p) + (float)over, (float)p.Y);

        private IEnumerator Go(Vec2 where)
        {
            _viewer.position = World(where, 0.0);
            _streamer.Rebuild();
            _streamer.StreamAround(_viewer.position, int.MaxValue);
            yield return new WaitForSecondsRealtime(2.0f);
        }

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator RenderTheBlocksInsidesAndTheGradedHills()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            _scaleBefore = CityScale.Active;
            CityScale.Active = CityScale.Default;
            Time.captureFramerate = 60;
            _directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(_directory);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            _streamer = Object.FindFirstObjectByType<CityStreamer>();
            var world = new CityWorld(_streamer.WorldSeed);
            _plan = world.Plan;
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            BuildingShapeCapture.UseTheScenesAir();
            if (cycle != null)
            {
                cycle.Running = false;
                cycle.TimeOfDay = SkyCycle.DaySeconds * 0.45f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            }
            RenderSettings.fog = false;
            var cameraObject = new GameObject("GroundsCam");
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = 62.0f;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 2500.0f;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            _viewer = new GameObject("GroundsViewer").transform;
            _streamer.Viewer = _viewer;
            _plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);

            // The blocks round the spawn from above.
            yield return Go(spawn);
            BuildingShapeCapture.Shoot(_camera, _directory, "grounds-above-spawn", World(spawn, 230.0), World(spawn + new Vec2(40.0, 60.0), 0.0));
            BuildingShapeCapture.Shoot(_camera, _directory, "grounds-above-spawn-low", World(spawn + new Vec2(-60.0, -80.0), 90.0), World(spawn + new Vec2(30.0, 40.0), 0.0));

            // The alleys nearest the spawn: from the street at its mouth, at a body's eye, and from over it.
            var alleys = new List<BlockAlley>();
            var patches = new List<GroundPatch>();
            for (int b = 0; b < _plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = _plan.Data.Blocks[b];
                if (block.Outer == null || (PlanMath.Centroid(block.Outer) - spawn).Length > 900.0) continue;
                if (block.Alleys != null) alleys.AddRange(block.Alleys);
                patches.AddRange(BlockGrounds.For(_plan, b));
            }
            alleys.Sort((p, q) => (((p.A + p.B) * 0.5) - spawn).Length.CompareTo((((q.A + q.B) * 0.5) - spawn).Length));
            int shot = 0;
            foreach (BlockAlley alley in alleys)
            {
                if (shot >= 4) break;
                if (!alley.OpenA || alley.Length < 25.0) continue;
                yield return Go((alley.A + alley.B) * 0.5);
                Vec2 dir = alley.Dir;
                BuildingShapeCapture.Shoot(_camera, _directory, $"grounds-alley{shot}-mouth", World(alley.A - dir * 7.0, 2.4), World(alley.A + dir * 20.0, 1.6));
                BuildingShapeCapture.Shoot(_camera, _directory, $"grounds-alley{shot}-inside", World(alley.A + dir * 6.0, 2.4), World(alley.B, 1.6));
                BuildingShapeCapture.Shoot(_camera, _directory, $"grounds-alley{shot}-above", World(alley.A - dir * 12.0, 38.0), World((alley.A + alley.B) * 0.5, 0.0));
                Debug.Log($"CityX grounds capture: alley {shot}, {alley.Length:F0} m long, {alley.Width:F1} m wide, open at {(alley.OpenB ? "both ends" : "one end")}");
                shot++;
            }

            // One patch of each use, the nearest big enough to see: from over a corner of it, and from the ground at its edge.
            foreach (GroundUse use in System.Enum.GetValues(typeof(GroundUse)))
            {
                if (use == GroundUse.Alley) continue;
                GroundPatch best = null;
                double nearest = double.MaxValue;
                foreach (GroundPatch patch in patches)
                {
                    if (patch.Use != use || PlanMath.SignedArea(patch.Poly) < (use == GroundUse.Passage ? 60.0 : 220.0)) continue;
                    double d = (PlanMath.Centroid(patch.Poly) - spawn).Length;
                    if (d < nearest)
                    {
                        nearest = d;
                        best = patch;
                    }
                }
                if (best == null)
                {
                    Debug.Log($"CityX grounds capture: no {use} within 900 m of the spawn");
                    continue;
                }
                Vec2 middle = PlanMath.Centroid(best.Poly);
                yield return Go(middle);
                Vec2 corner = best.Poly[0], out_ = (corner - middle).Normalized;
                BuildingShapeCapture.Shoot(_camera, _directory, $"grounds-{use}-above", World(corner + out_ * 14.0, 30.0), World(middle, 0.0));
                BuildingShapeCapture.Shoot(_camera, _directory, $"grounds-{use}-eye", World(corner - out_ * 2.0, 2.4), World(middle, 1.2));
                Debug.Log($"CityX grounds capture: {use} of {PlanMath.SignedArea(best.Poly):F0} m2, {best.Fences.Count} fence runs, {best.Pieces.Count} things, {nearest:F0} m from the spawn");
            }

            // The steepest junction near the spawn: a plane, its roads meeting it.
            JunctionGeometry steepest = null;
            double range = 0.0;
            foreach (JunctionGeometry j in _plan.Geometry.Junctions)
            {
                if (j?.Plate == null || j.Node.Edges.Count < 3 || (j.Node.P - spawn).Length > 900.0) continue;
                double lo = double.MaxValue, hi = double.MinValue;
                foreach (Vec2 p in j.Plate)
                {
                    lo = System.Math.Min(lo, _plan.GroundHeight(p.X, p.Y));
                    hi = System.Math.Max(hi, _plan.GroundHeight(p.X, p.Y));
                }
                if (hi - lo > range)
                {
                    range = hi - lo;
                    steepest = j;
                }
            }
            if (steepest != null)
            {
                Vec2 at = steepest.Node.P;
                yield return Go(at);
                for (int k = 0; k < 3 && k < steepest.Node.Edges.Count; k++)
                {
                    Vec2 toward = (steepest.Node.Edges[k].Other(steepest.Node).P - at).Normalized;
                    BuildingShapeCapture.Shoot(_camera, _directory, $"grounds-junction-{k}", World(at + toward * 26.0 + toward.Perp * 3.0, 3.0), World(at, 0.5));
                }
                BuildingShapeCapture.Shoot(_camera, _directory, "grounds-junction-above", World(at + new Vec2(18.0, 18.0), 34.0), World(at, 0.0));
                Debug.Log($"CityX grounds capture: junction {steepest.Node.Id}, {range:F1} m from its plate's lowest corner to its highest");
            }

            // The nearest ramp's foot on its street, from the street either way and from over it.
            ViaductPath ramp = null;
            double rampBest = double.MaxValue;
            foreach (ViaductPath path in _plan.Data.Expressways.Paths)
            {
                if (path.StreetEdge < 0) continue;
                Vec2 foot = path.P[path.StreetAtEnd ? path.Count - 1 : 0];
                if ((foot - spawn).Length < rampBest)
                {
                    rampBest = (foot - spawn).Length;
                    ramp = path;
                }
            }
            if (ramp != null)
            {
                int end = ramp.StreetAtEnd ? ramp.Count - 1 : 0;
                Vec2 foot = ramp.P[end], along = ramp.N[end], up = (ramp.P[ramp.StreetAtEnd ? end - 3 : 3] - foot).Normalized;
                yield return Go(foot);
                BuildingShapeCapture.Shoot(_camera, _directory, "grounds-ramp-foot-a", World(foot + along * 14.0 - up * 6.0, 2.6), World(foot + up * 4.0, 0.5));
                BuildingShapeCapture.Shoot(_camera, _directory, "grounds-ramp-foot-b", World(foot - along * 14.0 - up * 6.0, 2.6), World(foot + up * 4.0, 0.5));
                BuildingShapeCapture.Shoot(_camera, _directory, "grounds-ramp-foot-above", World(foot - up * 16.0, 24.0), World(foot + up * 6.0, 0.0));
                Debug.Log($"CityX grounds capture: ramp {ramp.Id}'s foot {rampBest:F0} m from the spawn, tilting {(ramp.Tilt == null ? 0.0 : ramp.Tilt[end]):P1} across");
            }

            // The nearest step street's two ends, where its pads meet their junctions.
            EdgeGeometry steps = null;
            double stepBest = double.MaxValue;
            foreach (EdgeGeometry g in _plan.Geometry.Edges)
            {
                if (g == null || !StepStreets.Is(_plan, g.Edge)) continue;
                double d = ((g.A + g.B) * 0.5 - spawn).Length;
                if (d < stepBest)
                {
                    stepBest = d;
                    steps = g;
                }
            }
            if (steps != null)
            {
                yield return Go((steps.A + steps.B) * 0.5);
                Vec2 a = steps.A + steps.Dir * steps.TrimA, b = steps.B - steps.Dir * steps.TrimB;
                BuildingShapeCapture.Shoot(_camera, _directory, "grounds-steps-end-a", World(a - steps.Dir * 9.0 + steps.Dir.Perp * 5.0, 3.2), World(a + steps.Dir * 3.0, 0.3));
                BuildingShapeCapture.Shoot(_camera, _directory, "grounds-steps-end-b", World(b + steps.Dir * 9.0 + steps.Dir.Perp * 5.0, 3.2), World(b - steps.Dir * 3.0, 0.3));
                BuildingShapeCapture.Shoot(_camera, _directory, "grounds-steps-side", World((a + b) * 0.5 + steps.Dir.Perp * 26.0, 14.0), World((a + b) * 0.5, 0.0));
                Debug.Log($"CityX grounds capture: step street {steps.Edge.Id}, {stepBest:F0} m from the spawn");
            }
            Object.Destroy(cameraObject);
            Object.Destroy(_viewer.gameObject);
#else
            yield break;
#endif
        }
    }
}
