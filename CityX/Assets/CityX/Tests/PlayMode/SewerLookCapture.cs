using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// Not a test: what hangs in the sewers' tunnels (docs/SEWERS.md "What is in a tunnel"; owner, 2026-12-09: "make it look more like
    /// these images"), as it is played, with the sky's light gone and nothing carried (Logs/CityShots/sewer-look-*.png): a tunnel of each
    /// style in a quarter whose lamps burn, by its own lamps; a room under a junction by its lamp; a body on a walkway seen as the game's
    /// camera sees it; and a tunnel in a quarter without power, by a lamp carried with the camera, to see its dead fittings by. Explicit;
    /// needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class SewerLookCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        private CityStreamer _streamer;
        private GameObject _viewer;
        private SewerWaterSurface _water;
        private Camera _camera;

        private IEnumerator StandAt(Vector3 where)
        {
            _viewer.transform.position = where;
            _camera.transform.position = where;   // the water is laid round its eye, and laid again when the eye has moved
            _streamer.Rebuild();
            _streamer.StreamAround(where, int.MaxValue);
            if (_water != null && CurrentWorld.Instance != null)
            {
                _water.Rebuild(CurrentWorld.Instance, new Vector2(where.x, where.z));
            }
            yield return new WaitForSecondsRealtime(2.0f);
        }

        /// <summary>A shot as it is played: the sky's light gone, the lamps stood for this camera.</summary>
        private static void Shoot(Camera camera, DayNightCycle cycle, string name, Vector3 eye, Vector3 look)
        {
            camera.transform.position = eye;
            camera.transform.LookAt(look);
            DayNightCycle.Underground = 1.0f;
            cycle.Apply(SkyCycle.At(cycle.TimeOfDay));
            SewerLampDirector.Direct(camera.transform);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, eye, look);
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderWhatHangsInTheTunnels()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            yield return OpenTheCity();
            PlanWorld plan = _plan;
            SewerPlan sewers = SewerPlan.For(plan);
            DayNightCycle cycle = _cycle;
            Camera camera = _camera;
            GameObject cameraObject = camera.gameObject;
            Vec2 spawn = _spawn;
            var tunnels = new List<(double Distance, SewerTube Tube)>();
            foreach (RoadEdge edge in plan.Data.Edges)
            {
                SewerTube tube = sewers.Tube(edge.Id);
                if (tube == null || tube.End - tube.Start < 50.0) continue;
                tunnels.Add(((tube.At((tube.Start + tube.End) * 0.5) - spawn).Length, tube));
            }
            tunnels.Sort((a, b) => a.Distance.CompareTo(b.Distance));

            // A tunnel of each style whose lamps burn, with pipes and a railing where one has them: from a walkway, along it.
            var seen = new HashSet<SewerStyle>();
            SewerTube played = null;
            foreach ((double _, SewerTube tube) in tunnels)
            {
                SewerFittings fittings = tube.Fittings;
                if (fittings.Lamps.Count(l => l.Lit) < 2 || fittings.Pipes.Length == 0 || seen.Contains(tube.Section.Style)) continue;
                if (seen.Count == 0 && fittings.Rails.Length == 0) continue;   // the first of them with everything
                seen.Add(tube.Section.Style);
                played ??= tube;
                yield return StandAt(Eye(tube, tube.Start + 5.0, 0.5, 2.9f));
                string name = $"sewer-look-{tube.Section.Kind}-{tube.Section.Style}".ToLowerInvariant();
                Shoot(camera, cycle, name, Eye(tube, tube.Start + 5.0, 0.5, 2.9f), Eye(tube, tube.Start + 30.0, 0.0, 2.2f));
                Shoot(camera, cycle, name + "-back", Eye(tube, tube.End - 5.0, -0.5, 2.9f), Eye(tube, tube.End - 30.0, 0.0, 2.2f));
                if (seen.Count >= 4) break;
            }
            Assert.IsNotNull(played, "no tunnel near the spawn has burning lamps, pipes and a railing");

            // As the game's camera has it: a body on the walkway, the eye five metres behind and over its shoulder.
            {
                double along = played.Start + 16.0;
                double walkway = played.Fittings.Side * (played.Section.ChannelHalfWidth + played.Section.FloorHalfWidth) * 0.5;
                Vector3 feet = Eye(played, along, 0.0, 0.05f) + Across(played) * (float)walkway;
                yield return StandAt(feet);
                GameObject body = FlashlightCapture.Body(feet);
                body.transform.rotation = Quaternion.LookRotation(new Vector3((float)played.Dir.X, 0.0f, (float)played.Dir.Y));
                for (int i = 0; i < 30; i++) yield return null;
                Vector3 behind = feet - new Vector3((float)played.Dir.X, 0.0f, (float)played.Dir.Y) * 5.0f + Vector3.up * 2.9f - Across(played) * (float)(walkway * 0.6);
                Shoot(camera, cycle, "sewer-look-as-played", behind, feet + Vector3.up * 2.2f + new Vector3((float)played.Dir.X, 0.0f, (float)played.Dir.Y) * 6.0f);
                Object.Destroy(body);
            }

            // A room under a junction whose lamp burns.
            SewerRoom room = sewers.Rooms.Where(r => r.LampLit && r.Shaft != null).OrderBy(r => (r.Node.P - spawn).Length).FirstOrDefault();
            if (room != null)
            {
                var floor = new Vector3((float)room.Node.P.X, (float)room.CentreFloor, (float)room.Node.P.Y);
                yield return StandAt(floor);
                Vector3 corner = new Vector3((float)room.Plate[room.Plate.Length / 2].X, 0.0f, (float)room.Plate[room.Plate.Length / 2].Y) - new Vector3(floor.x, 0.0f, floor.z);
                Shoot(camera, cycle, "sewer-look-room", floor + corner * 0.7f + Vector3.up * 2.6f, floor + Vector3.up * 3.0f);
            }

            // A quarter without power: dead lamps, pipes and ribs by a lamp carried with the camera.
            SewerTube dead = tunnels.Select(t => t.Tube).FirstOrDefault(t => t.Fittings.Lamps.Length > 1 && t.Fittings.Lamps.All(l => !l.Lit) && t.Fittings.Pipes.Length > 0);
            if (dead != null)
            {
                Light carried = new GameObject("CarriedLamp").AddComponent<Light>();
                carried.transform.SetParent(cameraObject.transform, false);
                carried.type = LightType.Point;
                carried.range = 40.0f;
                carried.intensity = 60.0f;
                carried.color = new Color(1.0f, 0.92f, 0.78f);
                yield return StandAt(Eye(dead, dead.Start + 5.0, 0.5, 2.9f));
                Shoot(camera, cycle, "sewer-look-no-power-by-a-carried-lamp", Eye(dead, dead.Start + 5.0, 0.5, 2.9f), Eye(dead, dead.Start + 30.0, 0.0, 2.2f));
                carried.enabled = false;
                Shoot(camera, cycle, "sewer-look-no-power", Eye(dead, dead.Start + 5.0, 0.5, 2.9f), Eye(dead, dead.Start + 30.0, 0.0, 2.2f));
            }

            DayNightCycle.Underground = 0.0f;
            Object.Destroy(cameraObject);
            Object.Destroy(_viewer);
#endif
            yield return null;
        }

#if UNITY_EDITOR
        private PlanWorld _plan;
        private DayNightCycle _cycle;
        private Vec2 _spawn;

        /// <summary>The game's scene with a camera of the capture's own, the city laid round wherever it stands (StandAt).</summary>
        private IEnumerator OpenTheCity()
        {
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            _streamer = Object.FindFirstObjectByType<CityStreamer>();
            _plan = new CityWorld(_streamer.WorldSeed).Plan;
            _cycle = Object.FindFirstObjectByType<DayNightCycle>();
            BuildingShapeCapture.UseTheScenesAir();
            _cycle.Running = false;
            _cycle.TimeOfDay = SkyCycle.DaySeconds * 0.42f;
            _cycle.Apply(SkyCycle.At(_cycle.TimeOfDay));

            var cameraObject = new GameObject("SewerLookCam");
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = 50.0f;   // the game's own
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 600.0f;
            _camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            _viewer = new GameObject("SewerLookViewer");
            _streamer.Viewer = _viewer.transform;
            _water = Object.FindFirstObjectByType<SewerWaterSurface>();
            if (_water != null) _water.Eye = _camera;
            _plan.TryFindSpawn(out double sx, out double sz);
            _spawn = new Vec2(sx, sz);
        }

        private static Vector3 At(Vec2 p, double height) => new Vector3((float)p.X, (float)height, (float)p.Y);
#endif

        /// <summary>
        /// The old works (docs/SEWERS.md): the lit hall nearest the spawn from its floor and from across its basin, the way down seen
        /// from below and from the room above, an old tunnel from its mouth, and a hall without power by a carried lamp.
        /// </summary>
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderTheOldWorks()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            yield return OpenTheCity();
            SewerPlan sewers = SewerPlan.For(_plan);
            List<SewerHall> halls = sewers.Halls.OrderBy(h => (h.Centre - _spawn).Length).ToList();
            SewerHall hall = halls.FirstOrDefault(h => h.Lit && h.Links.Any(l => l != null)) ?? halls.First();
            Vec2 toDrop = (hall.Drop.Centre - hall.Centre).Normalized;
            Vec2 landing = hall.Drop.Centre;
            yield return StandAt(At(hall.Centre + toDrop * hall.PillarRing, hall.Floor + 2.6));

            // From the dry floor by the wall, across the basin; and from the far side, back at the way down.
            Vec2 far = hall.Centre - toDrop * (hall.Radius - 2.0);
            Shoot(_camera, _cycle, "sewer-hall-from-the-wall", At(hall.Centre + toDrop.Perp * (hall.Radius - 1.5), hall.Floor + 2.9), At(hall.Centre, hall.Floor + 2.0));
            Shoot(_camera, _cycle, "sewer-hall-to-the-way-down", At(far, hall.Floor + 2.9), At(landing, hall.Floor + 4.5));
            Shoot(_camera, _cycle, "sewer-hall-up-the-way-down", At(landing - toDrop * 4.0, hall.Floor + 2.4), At(landing, hall.Ceiling));
            int doorSide = System.Array.FindIndex(hall.Door, door => door);
            if (doorSide >= 0)
            {
                Vec2 door = (hall.Plate[doorSide] + hall.Plate[(doorSide + 1) % hall.Plate.Length]) * 0.5;
                Shoot(_camera, _cycle, "sewer-hall-door", At(door + (hall.Centre - door).Normalized * 5.5, hall.Floor + 2.6), At(door, hall.Floor + 1.8));
            }

            // As it is played: a body on the dry floor, the eye five metres behind it.
            {
                Vector3 feet = At(hall.Centre + toDrop.Perp * ((hall.PillarRing + hall.Radius) * 0.5), hall.Floor + 0.05);
                GameObject body = FlashlightCapture.Body(feet);
                Vector3 ahead = At(toDrop, 0.0);
                body.transform.rotation = Quaternion.LookRotation(ahead);
                for (int i = 0; i < 30; i++) yield return null;
                Shoot(_camera, _cycle, "sewer-hall-as-played", feet - ahead * 5.0f + Vector3.up * 2.9f, feet + ahead * 6.0f + Vector3.up * 2.2f);
                Object.Destroy(body);
            }

            // The room above, at the hole in its floor.
            SewerRoom room = hall.Above;
            yield return StandAt(At(room.Node.P, room.CentreFloor + 2.0));
            Vec2 back = hall.Drop.Centre + (room.Node.P - hall.Drop.Centre).Normalized * 3.2 + hall.Drop.Normal.Perp * 1.5;
            Shoot(_camera, _cycle, "sewer-way-down-from-the-room", At(back, hall.Drop.Top + 2.7), At(hall.Drop.Centre, hall.Drop.Top));

            // An old tunnel, from the hall's mouth.
            SewerTube tube = hall.Links.FirstOrDefault(l => l != null);
            if (tube != null)
            {
                double from = hall.Links[0] == tube || hall.Links[1] == tube ? tube.Start + 4.0 : tube.End - 4.0;
                double to = from < (tube.Start + tube.End) * 0.5 ? from + 30.0 : from - 30.0;
                yield return StandAt(Eye(tube, from, 0.5, 2.9f));
                Shoot(_camera, _cycle, "sewer-old-tunnel", Eye(tube, from, 0.5, 2.9f), Eye(tube, to, 0.0, 2.2f));
            }

            // A hall without power, by a lamp carried with the camera.
            SewerHall dark = halls.FirstOrDefault(h => !h.Lit);
            if (dark != null)
            {
                Vec2 dir = (dark.Drop.Centre - dark.Centre).Normalized;
                yield return StandAt(At(dark.Centre + dir * dark.PillarRing, dark.Floor + 2.6));
                Light carried = new GameObject("CarriedLamp").AddComponent<Light>();
                carried.transform.SetParent(_camera.transform, false);
                carried.type = LightType.Point;
                carried.range = 45.0f;
                carried.intensity = 70.0f;
                carried.color = new Color(1.0f, 0.92f, 0.78f);
                Shoot(_camera, _cycle, "sewer-hall-no-power-by-a-carried-lamp", At(dark.Centre + dir.Perp * (dark.Radius - 1.5), dark.Floor + 2.9), At(dark.Centre, dark.Floor + 2.0));
            }

            DayNightCycle.Underground = 0.0f;
            Object.Destroy(_camera.gameObject);
            Object.Destroy(_viewer);
#endif
            yield return null;
        }

        private static Vector3 Across(SewerTube tube) => new Vector3((float)tube.Dir.Y, 0.0f, (float)-tube.Dir.X);

        /// <summary>A point in a tunnel: so far along it, so far across its floor (1: the walkway's outer edge on the lamps' side), so high over its walkways.</summary>
        private static Vector3 Eye(SewerTube tube, double along, double across, float height)
        {
            Vec2 at = tube.At(along);
            return new Vector3((float)at.X, (float)tube.FloorAt(along) + height, (float)at.Y)
                   + Across(tube) * (float)(across * tube.Fittings.Side * tube.Section.FloorHalfWidth);
        }
    }
}
