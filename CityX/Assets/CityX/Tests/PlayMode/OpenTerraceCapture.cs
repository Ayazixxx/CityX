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
    /// Not a test: open blocks cut level into their hills (World.Plan.OpenTerraces, docs/OPEN_SPACE.md section 14) in the city that is
    /// played: one sunk under its street on a single level, one in a few terraces, the one of the most terraces near the spawn; each from
    /// high over it, from the pavement at its high side looking down into it, and from its low end looking up. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class OpenTerraceCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        [UnityTest]
        public IEnumerator RenderTerracedBlocks()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            CityScale before = CityScale.Active;
            CityScale.Active = CityScale.Default;
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(directory);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            CityWorld world = CurrentWorld.Instance ?? new CityWorld(streamer.WorldSeed);
            PlanWorld plan = world.Plan;
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            BuildingShapeCapture.UseTheScenesAir();
            if (cycle != null)
            {
                cycle.Running = false;
                cycle.TimeOfDay = SkyCycle.DaySeconds * 0.42f;
                cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
                DynamicGI.UpdateEnvironment();
            }
            var skyline = Object.FindFirstObjectByType<SkylineStreamer>();
            if (skyline != null) skyline.enabled = false;

            // Near the spawn: the deepest block of one level, the nearest of three or more, and the one of the most terraces within a kilometre.
            plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            BlockTerraces sunk = null, stepped = null, steepest = null;
            double sunkDrop = 0.0, steppedAway = double.MaxValue;
            foreach (BlockTerraces block in plan.Fields.Terraces.Blocks)
            {
                Vec2 c = PlanMath.Centroid(block.Ring);
                double away = (c - spawn).Length;
                if (away > 1400.0) continue;
                double high = double.MinValue;
                foreach (Vec2 p in block.Ring) high = System.Math.Max(high, plan.Fields.StreetHeight(p.X, p.Y));
                double drop = high - block.Heights[0];
                if (block.Count == 1 && drop > sunkDrop) { sunkDrop = drop; sunk = block; }
                if (block.Count >= 3 && block.Count <= 5 && away < steppedAway) { steppedAway = away; stepped = block; }
                if (steepest == null || block.Count > steepest.Count) steepest = block;
            }

            var cameraObject = new GameObject("TerraceCam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 60.0f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 1500.0f;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            var viewer = new GameObject("TerraceViewer");
            streamer.Viewer = viewer.transform;
            streamer.RadiusChunks = 5;
            streamer.Rebuild();

            foreach ((string name, BlockTerraces block) in new[] { ("sunk", sunk), ("stepped", stepped), ("steepest", steepest) })
            {
                if (block == null) continue;
                Vec2 c = PlanMath.Centroid(block.Ring);
                double extent = System.Math.Sqrt(System.Math.Abs(PlanMath.SignedArea(block.Ring)));
                float low = (float)block.Heights[0], top = (float)block.Heights[block.Count - 1];
                var centre = new Vector3((float)c.X, (low + top) * 0.5f, (float)c.Y);
                viewer.transform.position = centre;
                streamer.StreamAround(centre, int.MaxValue);
                yield return null;
                yield return null;

                Vec2 up = block.Uphill, side = up.Perp;
                Vector3 At(Vec2 p, double y) => new Vector3((float)p.X, (float)y, (float)p.Y);
                // From high over it, from the low side looking up the hill.
                BuildingShapeCapture.Shoot(camera, directory, $"terrace-{name}-air", At(c - up * (0.75 * extent) + side * (0.25 * extent), top + 0.7 * extent + 14.0), At(c, (low + top) * 0.5));
                // Straight down.
                BuildingShapeCapture.Shoot(camera, directory, $"terrace-{name}-plan", At(c - up * 0.5, top + 1.25 * extent + 20.0), At(c, low));
                // From the pavement over its high side, looking down into it.
                Vec2 highSide = c + up * (0.5 * extent + 2.0);
                BuildingShapeCapture.Shoot(camera, directory, $"terrace-{name}-down", At(highSide, plan.Fields.StreetHeight(highSide.X, highSide.Y) + 2.6), At(c - up * (0.2 * extent), low + 1.0));
                // From the lowest terrace, a body's eye, looking up at the walls.
                Vec2 lowSide = c - up * (0.3 * extent);
                BuildingShapeCapture.Shoot(camera, directory, $"terrace-{name}-up", At(lowSide - side * (0.2 * extent), plan.GroundHeight(lowSide.X, lowSide.Y) + 2.4), At(c + up * (0.3 * extent), top + 1.0));
                // Its stairs: the first between two terraces and the first down from the street, each from the lower ground looking up it.
                List<TerraceStair> stairs = TerraceStairs.Of(block, plan.Fields.StreetHeight);
                foreach (bool fromStreet in new[] { false, true })
                {
                    TerraceStair stair = stairs.Find(s => s.FromStreet == fromStreet);
                    if (stair == null) continue;
                    // (A big block's stair can be further from its middle than the city is streamed round it.)
                    Vec2 at = stair.At(stair.Length * 0.5, stair.Width * 0.5);
                    viewer.transform.position = At(at, stair.BottomHeight);
                    streamer.StreamAround(viewer.transform.position, int.MaxValue);
                    yield return null;
                    yield return null;
                    Vec2 foot = stair.At(stair.Length + 5.0, stair.Width * 0.5 + 4.5), look = stair.At(stair.Length * 0.4, stair.Width * 0.5);
                    string kind = fromStreet ? "street" : "between";
                    BuildingShapeCapture.Shoot(camera, directory, $"terrace-{name}-stair-{kind}", At(foot, stair.BottomHeight + 2.3), At(look, (stair.TopHeight + stair.BottomHeight) * 0.5 + 0.6));
                    Vec2 above = stair.At(-3.0, stair.Width + 3.5);
                    BuildingShapeCapture.Shoot(camera, directory, $"terrace-{name}-stair-{kind}-top", At(above, stair.TopHeight + 3.2), At(stair.At(stair.Length * 0.5, stair.Width * 0.5), stair.BottomHeight + 0.5));
                }
                Debug.Log($"CityX terrace capture: {name} = block {block.Block} at ({c.X:0}, {c.Y:0}), {block.Count} terraces from {low:0.0} to {top:0.0} m, {extent:0} m across, {stairs.Count} stairs");
            }
            Object.Destroy(cameraObject);
            Object.Destroy(viewer);
            CityScale.Active = before;
#endif
            yield return null;
        }
    }
}
