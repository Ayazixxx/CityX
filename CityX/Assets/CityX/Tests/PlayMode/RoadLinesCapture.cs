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
    /// Not a test (PaintLevelTests is): the road markings where an expressway passes over a street and where a ramp meets one, in the game's own city
    /// (owner, 2026-12-03: "ive noticed street decals like the white lines from the highways appearing on the street below it and vice versa"). To
    /// Logs/RoadLines: a street under a deck and the deck over it, each with its own lines only; a car park's bays under a deck, on the ground and
    /// not on the deck; the foot of a ramp that comes in along its street and of one that comes in square to it, from over it and the street, and
    /// (its ground, kerbs and parapets) up it, down it and from both sides. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class RoadLinesCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        /// <summary>A car park under a deck is looked for this near the spawn, metres.</summary>
        private const double CarParkWithin = 1200.0;

        private CityScale _scaleBefore;
        private Scene _scene;
        private CityStreamer _streamer;
        private Camera _camera;
        private string _folder;
        private PlanWorld _plan;
        private Vec2 _spawn;

        [SetUp]
        public void SetUp()
        {
            _scaleBefore = CityScale.Active;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CityScale.Active = _scaleBefore;
            if (_camera != null) Object.Destroy(_camera.gameObject);
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator RenderTheLinesWhereRoadsCrossAndMeet()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            CityScale.Active = CityScale.Default;   // the city that is played
            _folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "RoadLines");
            Directory.CreateDirectory(_folder);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _streamer = Object.FindFirstObjectByType<CityStreamer>();
            _plan = new CityWorld(_streamer.WorldSeed).Plan;
            _plan.TryFindSpawn(out double sx, out double sz);
            _spawn = new Vec2(sx, sz);
            BuildingShapeCapture.UseTheScenesAir();
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;
            cycle.TimeOfDay = SkyCycle.DaySeconds * 0.42f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            DynamicGI.UpdateEnvironment();

            _camera = new GameObject("RoadLinesCam").AddComponent<Camera>();
            _camera.fieldOfView = 60.0f;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 3000.0f;
            _camera.allowHDR = true;
            var data = _camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            _streamer.Viewer = _camera.transform;

            yield return AStreetUnderADeck();
            yield return ACarParkUnderADeck();
            yield return ARampsFoot("3-ramp-along-its-street", false);
            yield return ARampsFoot("4-ramp-square-to-its-street", true);
#else
            yield break;
#endif
        }

        /// <summary>
        /// The nearest street a main line passes well across: the street from a walker's eye and from just under the slab, the deck from over it
        /// and from a driver's eye.
        /// </summary>
        private IEnumerator AStreetUnderADeck()
        {
            ViaductPath deck = null;
            EdgeGeometry street = null;
            int sample = 0;
            double along = 0.0, nearest = double.MaxValue;
            foreach (ExpresswayRoute route in _plan.Data.Expressways.Routes)
            {
                ViaductPath path = _plan.Data.Expressways.Paths[route.Path];
                for (int i = 6; i < path.Count - 6; i++)
                {
                    Vec2 p = path.P[i];
                    if ((p - _spawn).Length >= nearest || path.Top[i] - _plan.GroundHeight(p.X, p.Y) < ExpresswayPlanner.StreetClearance) continue;
                    foreach (int id in _plan.EdgesIn(PlanWorld.ChunkOf(p.X), PlanWorld.ChunkOf(p.Y)))
                    {
                        EdgeGeometry g = _plan.Geometry.Edges[id];
                        if (g == null || g.Edge.Bridge || PedestrianStreets.Is(_plan, g.Edge) || StepStreets.Is(_plan, g.Edge)) continue;
                        double at = Vec2.Dot(p - g.A, g.Dir);
                        bool across = System.Math.Abs(Vec2.Dot(g.Dir, path.SegmentDir(i))) < 0.75;
                        if (!across || System.Math.Abs(Vec2.Dot(p - g.A, g.Dir.Perp)) > 3.5 || at < g.TrimA + 15.0 || at > g.Length - g.TrimB - 15.0) continue;
                        nearest = (p - _spawn).Length;
                        deck = path;
                        street = g;
                        sample = i;
                        along = at;
                    }
                }
            }
            Assert.IsNotNull(deck, "no main line passes across a street in this city");
            Vec2 under = street.A + street.Dir * along, lane = street.Dir.Perp * (street.HalfWidth * 0.5);
            Vector3 over = ExpresswayCapture.Point(deck, sample, 0.0);
            yield return ExpresswayCapture.Stream(_streamer, over);
            Shoot("1-street-walker", World(under - street.Dir * 26.0 + lane, 2.3), World(under + street.Dir * 8.0, 0.0));
            Vector3 underTheSlab = World(under - street.Dir * 8.0, 0.0);
            underTheSlab.y = over.y - (float)deck.Slab - 1.8f;
            Shoot("1-street-from-under-the-deck", underTheSlab, World(under + street.Dir * 4.0, 0.0));
            Shoot("1-deck-from-above", ExpresswayCapture.Point(deck, sample - 3, 0.0) + Vector3.up * 20.0f, over);
            double driving = deck.HalfLeft[sample] * 0.5;
            Shoot("1-deck-driver", ExpresswayCapture.Point(deck, sample - 5, driving) + Vector3.up * 2.4f, ExpresswayCapture.Point(deck, sample + 4, driving));
            Debug.Log($"CityX road lines capture: {street.Edge.Class} {street.Edge.Id} under route {deck.Route} at {under.X:F0},{under.Y:F0}, "
                + $"{nearest:F0} m from the spawn, the deck {over.y - World(under, 0.0).y:F1} m over it");
        }

        /// <summary>The nearest parking bay under a deck (none: nothing is drawn), from beside it, and the deck over it.</summary>
        private IEnumerator ACarParkUnderADeck()
        {
            ExpresswayNetwork roads = _plan.Data.Expressways;
            Vec2 bay = _spawn;
            ViaductPath deck = null;
            double nearest = CarParkWithin;
            for (int b = 0; b < _plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = _plan.Data.Blocks[b];
                if (block.Outer == null || (PlanMath.Centroid(block.Outer) - _spawn).Length > CarParkWithin) continue;
                foreach (GroundPatch patch in BlockGrounds.For(_plan, b))
                {
                    foreach (Vec2[] candidate in patch.Bays)
                    {
                        Vec2 middle = PlanMath.Centroid(candidate);
                        // The deck's edge well clear of the bay, so the whole bay is under it. (No deck: not a number, and not over anything.)
                        double top = roads.DeckOver(middle, -3.0, out int path);
                        if ((middle - _spawn).Length >= nearest || !(top - _plan.GroundHeight(middle.X, middle.Y) > ExpresswayPlanner.RampClearance)) continue;
                        nearest = (middle - _spawn).Length;
                        bay = middle;
                        deck = roads.Paths[path];
                    }
                }
            }
            if (deck == null)
            {
                Debug.Log($"CityX road lines capture: no parking bay under a deck within {CarParkWithin:F0} m of the spawn");
                yield break;
            }
            int sample = 3;
            for (int i = 3; i < deck.Count; i++)
            {
                if ((deck.P[i] - bay).Length < (deck.P[sample] - bay).Length) sample = i;
            }
            Vector3 ground = World(bay, 0.2);
            yield return ExpresswayCapture.Stream(_streamer, ground);
            var eyes = new List<Vector3>();
            for (int k = 0; k < 8; k++)
            {
                eyes.Add(ground + Quaternion.Euler(0.0f, k * 45.0f, 0.0f) * Vector3.forward * 12.0f + Vector3.up * 3.2f);
            }
            Shoot("2-bays-under-a-deck", ExpresswayCapture.ClearView(ground, eyes.ToArray()), ground);
            Shoot("2-deck-over-the-bays", ExpresswayCapture.Point(deck, sample - 3, 0.0) + Vector3.up * 20.0f, ExpresswayCapture.Point(deck, sample, 0.0));
            Debug.Log($"CityX road lines capture: bays under a {deck.Kind} at {bay.X:F0},{bay.Y:F0}, {nearest:F0} m from the spawn");
        }

        /// <summary>
        /// The nearest ramp's foot of a kind, one with parking stalls left out across its mouth before one with none: from over it, from the
        /// street, up it, down it and from both sides.
        /// </summary>
        private IEnumerator ARampsFoot(string name, bool square)
        {
            ViaductPath ramp = null;
            bool stalls = false;
            double nearest = double.MaxValue;
            foreach (ViaductPath path in _plan.Data.Expressways.Paths)
            {
                if (path.StreetEdge < 0 || (path.Shape == "diamond") != square) continue;
                double away = (Foot(path) - _spawn).Length;
                bool leftOut = StallsLeftOut(path);
                if (leftOut == stalls ? away >= nearest : stalls) continue;
                nearest = away;
                stalls = leftOut;
                ramp = path;
            }
            if (ramp == null)
            {
                Debug.Log($"CityX road lines capture: no {name} in this city");
                yield break;
            }
            Vec2 foot = Foot(ramp), up = (ramp.P[ramp.StreetAtEnd ? ramp.Count - 4 : 3] - foot).Normalized;
            yield return ExpresswayCapture.Stream(_streamer, World(foot, 0.0));
            Shoot($"{name}-above", World(foot + up * 14.0, 24.0), World(foot - up * 3.0, 0.0));
            Shoot($"{name}-street", World(foot - up * 20.0 + up.Perp * 3.0, 2.3), World(foot + up * 6.0, 0.3));
            // The foot itself (docs/HIGHWAYS.md, "A ramp's foot"): from over the street up the ramp, from up the ramp down to the street, and
            // from either side; nothing lies on its roadway, and its parapets begin where it leaves the carriageway, closed there.
            Shoot($"{name}-up", World(foot - up * 16.0, 14.0), World(foot + up * 16.0, 0.0));
            int high = Mathf.Clamp(ramp.StreetAtEnd ? ramp.Count - 10 : 9, 0, ramp.Count - 1);
            Vector3 overTheRamp = World(ramp.P[high], 0.0);
            overTheRamp.y = Mathf.Max(overTheRamp.y, (float)ramp.Top[high]) + 7.0f;
            Shoot($"{name}-down", overTheRamp, World(foot + up * 8.0, 0.0));
            foreach (int side in new[] { 1, -1 })
            {
                Shoot($"{name}-side{(side > 0 ? "L" : "R")}", World(foot + up * 14.0 + up.Perp * (side * 18.0), 7.0), World(foot + up * 12.0, 0.0));
            }
            Debug.Log($"CityX road lines capture: {ramp.Shape} ramp {ramp.Id} at {foot.X:F0},{foot.Y:F0}, {nearest:F0} m from the spawn, "
                + (stalls ? "parking stalls left out across its mouth" : "no stalls there"));
        }

        private static Vec2 Foot(ViaductPath ramp) => ramp.P[ramp.StreetAtEnd ? ramp.Count - 1 : 0];

        /// <summary>Whether the street has stall lines that are not marked, for the ramp, on the side the ramp comes down on.</summary>
        private bool StallsLeftOut(ViaductPath ramp)
        {
            EdgeGeometry g = _plan.Geometry.Edges[ramp.StreetEdge];
            if (g == null) return false;
            int side = System.Math.Sign(Vec2.Dot(Foot(ramp) - g.A, g.Dir.Perp));
            var lines = new List<double>();
            StreetFurniture.StallLines(_plan, g, side, lines);
            return lines.Exists(line => !CitySurfaceBuilder.StallMarked(_plan, g, side, line));
        }

        private Vector3 World(Vec2 p, double over) => new Vector3((float)p.X, (float)(_plan.GroundHeight(p.X, p.Y) + over), (float)p.Y);

        private void Shoot(string name, Vector3 eye, Vector3 at) => BuildingShapeCapture.Shoot(_camera, _folder, name, eye, at);
    }
}
