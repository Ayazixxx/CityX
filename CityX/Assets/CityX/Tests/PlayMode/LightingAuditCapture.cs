using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the game's light where the owner found it wanting (2026-12-11: "it leaves a lot of darks spots where you dont want them as
    /// well as lighting passing through walls showing where it should be dark", "both indoor and outdoor lighting is flawed", "sometimes feel
    /// too bright"), one picture a case, named with CITYX_SHOT_TAG so one state of the light can be laid beside another
    /// (Logs/CityShots/audit-&lt;tag&gt;-*.png): the street in the sun and in the shade, painted bodies (plain, plastic, metal) in both, a
    /// building without power by day and by night, a lit room beside a dark one at night, and a doorway from both sides. The city is the
    /// active scene while it runs, so the sky, the fog and the reflections are the game's own. Explicit; needs -Graphics.
    /// docs/LIGHTING.md.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class LightingAuditCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const string PlayerPath = "Assets/CityX/Character/Player.prefab";
        private const float EyeHeight = 2.3f;

        private static readonly Color Pink = new Color(0.93f, 0.42f, 0.62f);

        private Camera _camera;
        private string _tag;
        private DayNightCycle _cycle;
        private StoreyDetailStreamer _storeys;

        [UnityTest]
        [Timeout(1500000)]
        public IEnumerator RenderTheLightingAudit()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            string tag = System.Environment.GetEnvironmentVariable("CITYX_SHOT_TAG");
            _tag = string.IsNullOrEmpty(tag) ? "audit" : $"audit-{tag}";
            Scene before = SceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath(ScenePath));
            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            var world = new CityWorld(streamer.WorldSeed);
            var vitals = Object.FindFirstObjectByType<PlayerVitals>();
            var locomotion = vitals.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 400 && !locomotion.IsGrounded; i++) yield return null;
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            cycle.Running = false;
            _cycle = cycle;
            // The storeys' inside walls are built where each picture is taken from, not round the player standing at the spawn.
            _storeys = streamer.GetComponent<StoreyDetailStreamer>();
            _storeys.enabled = false;
            BuildingShapeCapture.UseTheScenesAir();

            var cameraObject = new GameObject("AuditCam");
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = ThirdPersonCamera.DefaultFieldOfView;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 800.0f;
            _camera.allowHDR = true;
            var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            float noon = SkyCycle.DaySeconds * 0.5f, dusk = SkyCycle.DaySeconds * 0.92f, night = SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f;
            Transform player = vitals.transform;
            Vector3 spawn = player.position;

            // ---- The street, and painted bodies in the sun and in the shade.
            yield return SetTime(cycle, noon);
            Vector3 toSun = SunDirection();
            Vector3 eye = spawn + Vector3.up * EyeHeight;
            Shot("street-noon", eye, eye + Quaternion.Euler(8.0f, 20.0f, 0.0f) * Vector3.forward);
            if (FindWall(eye, toSun, false, out Vector3 shadedWall, out Vector3 shadedNormal))
            {
                Shot("street-noon-shaded-wall", shadedWall + shadedNormal * 9.0f + Vector3.up * 0.5f, shadedWall + Vector3.up * 2.0f);
            }

            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
            var bodies = new List<GameObject>();
            PaintFinish[] finishes = { PaintFinish.None, PaintFinish.Percent(0, 0, 0, plastic: 100), PaintFinish.Percent(100, 0, 0) };
            for (int i = 0; i < finishes.Length; i++)
            {
                GameObject twin = Object.Instantiate(prefab, spawn + Vector3.up * 50.0f + Vector3.right * (i * 3.0f), Quaternion.identity);
                if (twin.TryGetComponent(out PlayerInputReader reader)) reader.enabled = false;
                if (twin.TryGetComponent(out CharacterController controller)) controller.enabled = false;
                bodies.Add(twin);
            }
            yield return null;
            for (int i = 0; i < finishes.Length; i++)
            {
                bodies[i].GetComponent<CharacterIdentity>().WearPaint(PaintFinishCityCapture.Painted(bodies[i], Pink, finishes[i]));
            }
            for (int i = 0; i < 30; i++) yield return null;
            foreach (bool sunlit in new[] { true, false })
            {
                if (!FindGround(spawn, toSun, sunlit, out Vector3 ground))
                {
                    Debug.Log($"CityX lighting audit: no {(sunlit ? "sunlit" : "shaded")} ground near the spawn");
                    continue;
                }
                // Seen with the sun to one side, so each body shows its lit side and its shade side.
                Vector3 flatSun = Vector3.ProjectOnPlane(toSun, Vector3.up);
                flatSun = flatSun.sqrMagnitude > 1e-4f ? flatSun.normalized : Vector3.forward;
                Vector3 view = Quaternion.Euler(0.0f, 70.0f, 0.0f) * flatSun;
                Vector3 across = Vector3.Cross(Vector3.up, view);
                for (int i = 0; i < bodies.Count; i++)
                {
                    bodies[i].transform.SetPositionAndRotation(ground + across * ((i - 1) * 1.7f), Quaternion.LookRotation(view, Vector3.up));
                }
                for (int i = 0; i < 20; i++) yield return null;
                Vector3 middle = ground + Vector3.up * 1.5f;
                Shot($"bodies-noon-{(sunlit ? "sun" : "shade")}", middle + view * 5.5f + Vector3.up * 0.4f, middle);
            }
            foreach (GameObject body in bodies) body.transform.position = spawn + Vector3.up * 400.0f;

            yield return SetTime(cycle, dusk);
            Shot("street-dusk", eye, eye + Quaternion.Euler(8.0f, 20.0f, 0.0f) * Vector3.forward);
            yield return SetTime(cycle, night);
            Shot("street-night", eye, eye + Quaternion.Euler(8.0f, 20.0f, 0.0f) * Vector3.forward);
            if (FindWall(eye, Vector3.up, true, out Vector3 nightWall, out Vector3 nightNormal))
            {
                Shot("street-night-wall", nightWall + nightNormal * 8.0f + Vector3.up * 0.5f, nightWall + Vector3.up * 3.0f);
            }

            // ---- A building with no power and one with it, each with a floor plan and an upper storey.
            BuildingSite dead = default, powered = default;
            foreach (BuildingSite s in TestSites.NearSpawn(world, 24))
            {
                InteriorPlan plan = InteriorPlan.For(s);
                if (plan == null || plan.FloorCount < 3 || s.Params.Width < 14.0f || s.Params.Depth < 14.0f) continue;
                if (PowerGrid.IsOn(s) ? powered.Exists : dead.Exists) continue;
                if (PowerGrid.IsOn(s)) powered = s; else dead = s;
                if (dead.Exists && powered.Exists) break;
            }
            Debug.Log($"CityX lighting audit: dead building {(dead.Exists ? dead.Id : -1)}, powered {(powered.Exists ? powered.Id : -1)}");

            if (dead.Exists)
            {
                yield return Stream(streamer, dead);
                InteriorPlan interior = InteriorPlan.For(dead);
                foreach ((string when, float time) in new[] { ("day", noon), ("night", night) })
                {
                    yield return SetTime(cycle, time);
                    Vector3 door = Local(dead, 0.0f, dead.BaseHeight + EyeHeight, dead.FrontHalfDepth);
                    Vector3 front = CityMeshBuilder.WallNormal(dead, WindowGrid.Wall.North);
                    Shot($"dead-{when}-into-the-door", door + front * 7.0f, door - front * 4.0f);
                    Shot($"dead-{when}-out-of-the-door", door - front * 7.0f, door + front * 4.0f, true);
                    Shot($"dead-{when}-facade", door + front * 16.0f + Vector3.up * 4.0f, door + Vector3.up * 8.0f);
                    for (int floor = 0; floor < 2; floor++)
                    {
                        float floorY = dead.BaseHeight + floor * interior.Storey;
                        PlannedRoom windowed = default, inner = default;
                        foreach (PlannedRoom room in interior.Floor(floor).Rooms)
                        {
                            if (room.Type == RoomType.Stairwell || room.Type == RoomType.LiftShaft || room.Area.width < 3.0f || room.Area.height < 3.0f) continue;
                            bool outer = TouchesOuterWall(dead, room.Area);
                            if (outer && room.Area.width * room.Area.height > windowed.Area.width * windowed.Area.height) windowed = room;
                            if (!outer && room.Area.width * room.Area.height > inner.Area.width * inner.Area.height) inner = room;
                        }
                        if (windowed.Area.width > 0.0f) InRoom($"dead-{when}-floor{floor}-room-with-windows", dead, windowed.Area, floorY);
                        if (inner.Area.width > 0.0f) InRoom($"dead-{when}-floor{floor}-inner-room", dead, inner.Area, floorY);
                    }
                    RoomLightPlan stairwell = RoomLighting.PlansFor(dead).Find(p => p.Key.Room == RoomLighting.StairwellRoom && p.Key.Floor == 1);
                    if (stairwell != null) InRoom($"dead-{when}-stairwell", dead, stairwell.Area, stairwell.FloorY);
                }
            }

            if (powered.Exists)
            {
                yield return Stream(streamer, powered);
                yield return SetTime(cycle, night);
                // A lit room and a dark one that share a wall, on the first storey up.
                List<RoomLightPlan> plans = RoomLighting.PlansFor(powered, 1);
                RoomLightPlan lit = null, beside = null;
                foreach (RoomLightPlan a in plans)
                {
                    foreach (RoomLightPlan b in plans)
                    {
                        if (a == b || a.Area.width < 3.0f || a.Area.height < 3.0f || b.Area.width < 3.0f || b.Area.height < 3.0f) continue;
                        if (SharedWall(a.Area, b.Area) < 2.5f) continue;
                        if (lit == null || a.Area.width * a.Area.height > lit.Area.width * lit.Area.height)
                        {
                            lit = a;
                            beside = b;
                        }
                    }
                }
                if (lit != null)
                {
                    _storeys.BuildAround(Local(powered, lit.Area.center.x, lit.FloorY + EyeHeight, lit.Area.center.y));
                    RoomLights.Set(lit.Key, true);
                    for (int i = 0; i < 10; i++) yield return null;
                    InRoom("lit-night-the-lit-room", powered, lit.Area, lit.FloorY);
                    // From the dark room's far side, looking at the wall it shares with the lit one: any light on it came through the wall.
                    Vector2 from = beside.Area.center + (beside.Area.center - lit.Area.center).normalized * (Mathf.Min(beside.Area.width, beside.Area.height) * 0.3f);
                    Shot("lit-night-the-dark-room-beside-it", Local(powered, from.x, beside.FloorY + EyeHeight, from.y),
                        Local(powered, lit.Area.center.x, beside.FloorY + 1.6f, lit.Area.center.y), true);
                    Vector3 front = CityMeshBuilder.WallNormal(powered, WindowGrid.Wall.North);
                    Vector3 door = Local(powered, 0.0f, powered.BaseHeight + EyeHeight, powered.FrontHalfDepth);
                    Shot("lit-night-facade", door + front * 18.0f + Vector3.up * 4.0f, door + Vector3.up * 9.0f);
                    // Every other room of the storey lit as well: more lamps than can each have a shadow map, all round the dark room.
                    foreach (RoomLightPlan other in plans)
                    {
                        if (other != beside) RoomLights.Set(other.Key, true);
                    }
                    for (int i = 0; i < 10; i++) yield return null;
                    InRoom("lit-night-the-one-dark-room-of-a-lit-storey", powered, beside.Area, beside.FloorY);
                    foreach (RoomLightPlan other in plans)
                    {
                        if (other != lit) RoomLights.Set(other.Key, false);
                    }
                    yield return SetTime(cycle, noon);
                    InRoom("lit-day-the-lit-room", powered, lit.Area, lit.FloorY);
                    RoomLights.Clear();
                }
            }

            foreach (GameObject body in bodies) Object.Destroy(body);
            Object.Destroy(cameraObject);
            SceneManager.SetActiveScene(before);
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(ScenePath));
#else
            yield break;
#endif
        }

        private static IEnumerator SetTime(DayNightCycle cycle, float seconds)
        {
            cycle.TimeOfDay = seconds;
            cycle.Apply(SkyCycle.At(seconds));
            DynamicGI.UpdateEnvironment();
            for (int i = 0; i < 20; i++) yield return null;
        }

        private static IEnumerator Stream(CityStreamer streamer, BuildingSite site)
        {
            Vector3 centre = Local(site, 0.0f, site.BaseHeight, 0.0f);
            streamer.StreamAround(centre, int.MaxValue);
            streamer.Rebuild();
            streamer.StreamAround(centre, int.MaxValue);
            for (int i = 0; i < 10; i++) yield return null;
        }

        /// <summary>One picture, with the room lights the game's camera would have from there, and the eye given time to settle on the view.</summary>
        private void Shot(string name, Vector3 from, Vector3 to, bool indoors = false)
        {
            _storeys.BuildAround(from);
            CurrentSky.EyeIndoors = indoors ? 1.0f : 0.0f;
            _cycle.SettleTheEye();
            _cycle.Apply(SkyCycle.At(_cycle.TimeOfDay));
            RoomLightDirector.Direct(from);
            _camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from, Vector3.up));
            BuildingShapeCapture.Shoot(_camera, BuildingShapeCapture.ShotsFolder, $"{_tag}-{name}", from, to);
        }

        /// <summary>A room from one of its corners at eye height, looking across it at the far corner's foot.</summary>
        private void InRoom(string name, BuildingSite site, Rect area, float floorY)
        {
            Vector2 corner = new Vector2(area.xMin + 0.7f, area.yMin + 0.7f), far = new Vector2(area.xMax - 0.5f, area.yMax - 0.5f);
            Shot(name, Local(site, corner.x, floorY + EyeHeight, corner.y), Local(site, far.x, floorY + 1.2f, far.y), true);
        }

        private static Vector3 Local(BuildingSite site, float x, float y, float z)
        {
            site.LocalToWorld(x, z, out double wx, out double wz);
            return new Vector3((float)wx, y, (float)wz);
        }

        private static bool TouchesOuterWall(BuildingSite site, Rect area)
        {
            float hx = site.Params.Width * 0.5f - 0.6f, hz = site.Params.Depth * 0.5f - 0.6f;
            return area.xMin < -hx || area.xMax > hx || area.yMin < -hz || area.yMax > hz;
        }

        /// <summary>How long a wall two rooms share, metres (none: 0).</summary>
        private static float SharedWall(Rect a, Rect b)
        {
            const float gap = 0.5f;
            float alongX = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), alongZ = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            bool besideX = Mathf.Abs(a.xMax - b.xMin) < gap || Mathf.Abs(b.xMax - a.xMin) < gap;
            bool besideZ = Mathf.Abs(a.yMax - b.yMin) < gap || Mathf.Abs(b.yMax - a.yMin) < gap;
            return besideX ? Mathf.Max(0.0f, alongZ) : besideZ ? Mathf.Max(0.0f, alongX) : 0.0f;
        }

        private static Vector3 SunDirection()
        {
            Light sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (light.type == LightType.Directional && (sun == null || light.intensity > sun.intensity)) sun = light;
                }
            }
            return sun != null ? -sun.transform.forward : Vector3.up;
        }

        private static bool InTheSun(Vector3 point, Vector3 toSun) => !Physics.Raycast(point, toSun, 400.0f, ~0, QueryTriggerInteraction.Ignore);

        /// <summary>A wall near <paramref name="eye"/> that is in the sun's light or out of it (<paramref name="any"/>: whichever).</summary>
        private static bool FindWall(Vector3 eye, Vector3 toSun, bool any, out Vector3 at, out Vector3 normal)
        {
            for (int i = 0; i < 24; i++)
            {
                Vector3 direction = Quaternion.Euler(0.0f, i * 15.0f, 0.0f) * Vector3.forward;
                if (Physics.Raycast(eye, direction, out RaycastHit hit, 60.0f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.2f
                    && hit.distance > 12.0f && (any || !InTheSun(hit.point + hit.normal * 0.3f, toSun) || Vector3.Dot(hit.normal, toSun) < 0.0f))
                {
                    at = hit.point;
                    normal = hit.normal;
                    return true;
                }
            }
            at = normal = Vector3.zero;
            return false;
        }

        /// <summary>Open ground near <paramref name="around"/> in the sun or in a shadow, with room for three bodies and a camera.</summary>
        private static bool FindGround(Vector3 around, Vector3 toSun, bool sunlit, out Vector3 ground)
        {
            for (float radius = 4.0f; radius < 70.0f; radius += 3.0f)
            {
                for (int i = 0; i < 16; i++)
                {
                    Vector3 over = around + Quaternion.Euler(0.0f, i * 22.5f + radius * 7.0f, 0.0f) * Vector3.forward * radius + Vector3.up * 6.0f;
                    if (!Physics.Raycast(over, Vector3.down, out RaycastHit hit, 12.0f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.95f) continue;
                    Vector3 chest = hit.point + Vector3.up * 1.5f;
                    if (Physics.CheckSphere(chest + Vector3.up * 2.0f, 3.2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    bool lit = InTheSun(chest, toSun) && InTheSun(chest + Vector3.right * 1.7f, toSun) && InTheSun(chest - Vector3.right * 1.7f, toSun);
                    bool dark = !InTheSun(chest, toSun) && !InTheSun(chest + Vector3.right * 1.7f, toSun) && !InTheSun(chest - Vector3.right * 1.7f, toSun)
                        && !InTheSun(chest + Vector3.forward * 1.7f, toSun) && !InTheSun(chest - Vector3.forward * 1.7f, toSun);
                    if (sunlit ? lit : dark)
                    {
                        ground = hit.point;
                        return true;
                    }
                }
            }
            ground = Vector3.zero;
            return false;
        }
    }
}
