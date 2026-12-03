using System.Collections;
using System.Collections.Generic;
using System.Text;
using CityX.Character;
using CityX.UI;
using CityX.View;
using CityX.Weapons;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: ten hobos let go on the pavements round a junction with lights in the game's own city for two and a half minutes, so the real poles,
    /// kerbs and steps are in their way (docs/HOBO.md, "Down the street"): pictured along a pavement, waiting and crossing, then running from a gunshot, to
    /// Logs/CityShots/hobostreet-*.png, with how each got on logged. Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HoboStreetCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const int Hobos = 10;

        private Scene _scene;
        private CityScale _scaleBefore;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CityScale.Active = _scaleBefore;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator RenderHobosInTheStreet()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            _scaleBefore = CityScale.Active;
            CityScale.Active = CityScale.Default;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            _scene = SceneManager.GetSceneByPath(ScenePath);
            SceneManager.SetActiveScene(_scene);

            var console = Object.FindFirstObjectByType<DevConsoleView>();
            PlayerInputReader reader = Object.FindFirstObjectByType<PlayerInputReader>();
            reader.enabled = false;
            GameObject player = reader.gameObject;
            player.GetComponent<PlayerVitals>().InfiniteHealth = true;
            var follow = Object.FindFirstObjectByType<ThirdPersonCamera>();
            if (follow != null) follow.enabled = false;
            Camera camera = Camera.main;
            Object.FindFirstObjectByType<MobSpawner>().SetSpawning(false);
            PlanWorld plan = CurrentWorld.Instance.Plan;
            console.Submit("/time noon");
            console.Cycle.Running = false;

            // The junction with lights nearest the start, but not at it.
            plan.TryFindSpawn(out double startX, out double startZ);
            TrafficJunction junction = null;
            double nearest = double.MaxValue;
            foreach (TrafficJunction candidate in plan.Traffic.Junctions)
            {
                if (candidate == null || candidate.Control != JunctionControl.Signal) continue;
                double away = (candidate.Node.P - new Vec2(startX, startZ)).Length;
                if (away > 150.0 && away < nearest)
                {
                    nearest = away;
                    junction = candidate;
                }
            }
            Vec2 middle = junction.Node.P;
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = new Vector3((float)middle.X, (float)plan.GroundHeight(middle.X, middle.Y) + 1.0f, (float)middle.Y);
            controller.enabled = true;
            camera.transform.position = player.transform.position + Vector3.up * 4.0f;
            for (float t = 0.0f; t < 15.0f; t += Time.deltaTime) yield return null;

            var hobos = new List<SwordsmanBrain>();
            for (int i = 0; i < Hobos; i++)
            {
                Vec2 round = middle + new Vec2(System.Math.Cos(i * 0.628), System.Math.Sin(i * 0.628)) * 30.0;
                if (!StreetCrossings.TryNearestPavement(plan, round, 30.0, 0.5, out _, out _, out Vec2 at)) continue;
                var above = new Vector3((float)at.X, (float)plan.GroundHeight(at.X, at.Y) + 4.0f, (float)at.Y);
                if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, 8.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Character/Hobos/Hobo_{i + 1}_Machete.prefab");
                hobos.Add(Object.Instantiate(prefab, hit.point + Vector3.up * 0.05f, Quaternion.identity).GetComponent<SwordsmanBrain>());
            }
            int n = hobos.Count;
            var walked = new float[n];
            var lost = new float[n];
            var waiting = new float[n];
            var inTheRoad = new float[n];
            var crossings = new int[n];
            var last = new Vector3[n];
            var stage = new StreetStroll.Stage[n];
            for (int i = 0; i < n; i++) last[i] = hobos[i].transform.position;
            Bumps calm = new Bumps("calm", n), running = new Bumps("running from the shot", n), hostile = new Bumps("hostile", n);
            var shot = new HashSet<StreetStroll.Stage>();
            for (float t = 0.0f; t < 150.0f; t += Time.deltaTime)
            {
                yield return null;
                for (int i = 0; i < n; i++)
                {
                    if (hobos[i] == null) continue;
                    Vector3 at = hobos[i].transform.position;
                    walked[i] += Vector3.Distance(at, last[i]);
                    last[i] = at;
                    StreetStroll.Stage now = hobos[i].Stroll != null ? hobos[i].Stroll.Now : StreetStroll.Stage.Lost;
                    if (now == StreetStroll.Stage.Lost) lost[i] += Time.deltaTime;
                    if (now == StreetStroll.Stage.Waiting) waiting[i] += Time.deltaTime;
                    if (now != StreetStroll.Stage.Crossing && StreetCrossings.OntoARoad(plan, new Vec2(at.x, at.z)) > 0.1) inTheRoad[i] += Time.deltaTime;
                    if (now == StreetStroll.Stage.Crossing && stage[i] != now) crossings[i]++;
                    bool halfway = now == StreetStroll.Stage.Crossing
                        && Vector2.Distance(new Vector2(at.x, at.z), hobos[i].Stroll.Goal) < (float)(hobos[i].Stroll.At.To - hobos[i].Stroll.At.From).Length * 0.6f;
                    if ((now == StreetStroll.Stage.Along && t > 5.0f || now == StreetStroll.Stage.Waiting && waiting[i] > 3.0f || halfway) && shot.Add(now))
                    {
                        Picture(camera, hobos[i].transform, $"hobostreet-{now}", fromAhead: now == StreetStroll.Stage.Waiting);
                    }
                    stage[i] = now;
                    calm.Watch(i, hobos[i], now != StreetStroll.Stage.Lost && hobos[i].Stroll.Walks);
                }
            }
            var log = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                log.AppendLine($"  hobo {i + 1}: walked {walked[i]:0} m, {crossings[i]} crossings, {waiting[i]:0} s at kerbs, {lost[i]:0} s off the street, {inTheRoad[i]:0.0} s in the road but not crossing, now {stage[i]}");
            }

            Vector3 bang = hobos[1].transform.position + Vector3.forward * 12.0f;   // (the rest may have walked out of hearing)
            StreetNews.TellShot(bang, player);
            for (float t = 0.0f; t < 4.0f; t += Time.deltaTime)
            {
                yield return null;
                for (int i = 0; i < n; i++) running.Watch(i, hobos[i], hobos[i].IsFleeing && t > HoboNerves.StartleSecondsMax);
            }
            for (int i = 0; i < n; i++)
            {
                if (hobos[i] == null) continue;
                log.AppendLine($"  after a shot, hobo {i + 1}: {(hobos[i].IsFleeing ? "running" : "calm")}, {Vector3.Distance(hobos[i].transform.position, last[i]):0.0} m in 4 s, {Vector3.Distance(last[i], bang):0} m from it");
                if (hobos[i].IsFleeing && shot.Add(StreetStroll.Stage.Lost)) Picture(camera, hobos[i].transform, "hobostreet-Running");
            }
            for (float t = 0.0f; t < 12.0f; t += Time.deltaTime)
            {
                yield return null;
                for (int i = 0; i < n; i++) running.Watch(i, hobos[i], hobos[i].IsFleeing);
            }

            // All of them after somebody who is round another corner every ten seconds.
            for (int spot = 0; spot < 8; spot++)
            {
                Vector3 near = hobos[spot].transform.position;
                for (int tries = 0; tries < 24; tries++)
                {
                    Vector3 way = Quaternion.Euler(0.0f, spot * 77.0f + tries * 15.0f, 0.0f) * Vector3.forward * 22.0f;
                    if (Physics.Raycast(near + way + Vector3.up * 1.5f, Vector3.down, out RaycastHit under, 3.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && plan.BuildingAt(under.point.x, under.point.z) < 0 && Physics.Linecast(near + Vector3.up * 1.5f, under.point + Vector3.up * 1.5f))
                    {
                        controller.enabled = false;
                        player.transform.position = under.point + Vector3.up * 0.1f;
                        controller.enabled = true;
                        break;
                    }
                }
                for (int i = 0; i < n; i++) hobos[i].Target = player.GetComponent<PlayerVitals>();
                for (float t = 0.0f; t < 10.0f; t += Time.deltaTime)
                {
                    yield return null;
                    for (int i = 0; i < n; i++)
                    {
                        float apart = Vector3.Distance(hobos[i].transform.position, player.transform.position);
                        hostile.Watch(i, hobos[i], apart > 6.0f && apart < 60.0f);
                    }
                }
                int there = 0, about = 0;
                for (int i = 0; i < n; i++)
                {
                    float apart = Vector3.Distance(hobos[i].transform.position, player.transform.position);
                    if (apart < 60.0f) about++;
                    if (apart < 6.0f) there++;
                }
                log.AppendLine($"  chase {spot + 1}: {there} of {about} reached the player in 10 s");
            }
            log.Append(calm).Append(running).Append(hostile);
            Debug.Log("CityX hobos in the street:\n" + log);
            foreach (SwordsmanBrain hobo in hobos)
            {
                if (hobo != null) Object.Destroy(hobo.gameObject);
            }
#else
            yield break;
#endif
        }

        /// <summary>How long hobos who mean to be getting on push against something, or get nowhere, and against what.</summary>
        private sealed class Bumps
        {
            private const float WindowSeconds = 0.5f, GettingNowhereMetres = 0.35f;

            private readonly string _when;
            private readonly Vector3[] _from;
            private readonly float[] _since;
            private readonly Dictionary<string, int> _against = new Dictionary<string, int>();
            private float _going, _touching, _nowhere;

            public Bumps(string when, int count)
            {
                _when = when;
                _from = new Vector3[count];
                _since = new float[count];
            }

            public void Watch(int i, SwordsmanBrain hobo, bool going)
            {
                if (!going)
                {
                    _since[i] = 0.0f;
                    return;
                }
                if (_since[i] <= 0.0f) _from[i] = hobo.transform.position;
                _going += Time.deltaTime;
                _since[i] += Time.deltaTime;
                if ((hobo.GetComponent<PlayerLocomotion>().LastMoveCollisionFlags & CollisionFlags.Sides) != 0) _touching += Time.deltaTime;
                if (_since[i] < WindowSeconds) return;
                if (Vector3.Distance(_from[i], hobo.transform.position) < GettingNowhereMetres)
                {
                    _nowhere += _since[i];
                    string what = "nothing";
                    foreach (Collider near in Physics.OverlapCapsule(hobo.transform.position + Vector3.up * 0.9f, hobo.transform.position + Vector3.up * 2.0f, 0.7f,
                                 Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (!near.transform.IsChildOf(hobo.transform)) what = near.transform.root == near.transform ? near.name : near.transform.root.name + "/" + near.name;
                    }
                    _against.TryGetValue(what, out int times);
                    _against[what] = times + 1;
                }
                _since[i] = 0.0f;
            }

            public override string ToString()
            {
                var line = new StringBuilder($"  {_when}: {_going:0} s on the move, {_touching:0.0} s of it against something, {_nowhere:0.0} s getting nowhere");
                foreach (KeyValuePair<string, int> what in _against) line.Append($"; {what.Key} x{what.Value}");
                return line.AppendLine().ToString();
            }
        }

        private static void Picture(Camera camera, Transform hobo, string name, bool fromAhead = false)
        {
            Vector3 chest = hobo.position + Vector3.up * 1.4f;
            if (fromAhead)
            {
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, chest + hobo.forward * 7.0f + hobo.right * 2.5f + Vector3.up * 1.5f, chest);
                return;
            }
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, chest - hobo.forward * 9.0f + hobo.right * 3.0f + Vector3.up * 3.5f, chest + hobo.forward * 3.0f);
        }
    }
}
