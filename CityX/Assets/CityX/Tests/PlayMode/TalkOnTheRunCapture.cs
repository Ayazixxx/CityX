using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.UI;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the player running at a hobo and pressing E on the way (owner, 2026-12-03: "the stretched hobo face when talking to him occured
    /// when I was moving fast and pressed E mid movement"), the picture of him at the conversation's left saved each time, and the screen with it.
    /// Written to Logs/CityShots/talkrun-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class TalkOnTheRunCapture : InputTestFixture
    {
        private readonly List<Object> _made = new List<Object>();
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        [TearDown]
        public void TearDownScene()
        {
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
#endif

        private static void SavePortrait(TalkWindowView view, string name)
        {
            foreach (RawImage image in view.GetComponentsInChildren<RawImage>(true))
            {
                if (image.name == "Speaker" && image.texture is RenderTexture picture)
                {
                    RenderTexture.active = picture;
                    var still = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false);
                    still.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
                    still.Apply();
                    RenderTexture.active = null;
                    BuildingShapeCapture.Save(still, BuildingShapeCapture.ShotsFolder, name);
                    Object.Destroy(still);
                }
            }
        }

        [UnityTest]
        public IEnumerator RunAtAHoboAndTalkOnTheWay()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            _made.Add(ground);
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(35.0f, 200.0f, 0.0f);
            _made.Add(sun.gameObject);

            // (run, how far ahead he stands, how far to the side, E when this near, sprint, dash, his brain on)
            var runs = new (string name, float ahead, float side, float near, bool sprint, bool dash, bool brain)[]
            {
                ("walk", 8.0f, 0.0f, 3.0f, false, false, false),
                ("sprint", 14.0f, 0.0f, 3.5f, true, false, true),
                ("dash", 9.0f, 0.0f, 3.5f, true, true, true),
                ("sprint-into", 14.0f, 0.0f, 1.2f, true, false, false),
                ("sprint-into-brain", 14.0f, 0.0f, 1.2f, true, false, true),
                ("sprint-into-side", 14.0f, 0.6f, 1.0f, true, false, true),
                ("sprint-into-late", 14.0f, 0.0f, 0.6f, true, false, true),
                ("dash-into", 9.0f, 0.0f, 1.5f, true, true, true),
                ("dash-into-late", 9.0f, 0.0f, 0.8f, true, true, false),
            };
            for (int r = 0; r < runs.Length; r++)
            {
                var run = runs[r];
                Vector3 origin = new Vector3(r * 30.0f - 100.0f, 0.05f, 0.0f);
                GameObject hobo = Object.Instantiate(Load($"Assets/CityX/Character/Hobos/Hobo_{r % 11 + 1}_Bottle.prefab"),
                    origin + new Vector3(run.side, 0.0f, run.ahead), Quaternion.LookRotation(Vector3.right));
                _made.Add(hobo);
                hobo.GetComponent<NpcPersona>().Settle(300 + r * 41);
                hobo.GetComponent<SwordsmanBrain>().enabled = run.brain;
                GameObject player = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), origin, Quaternion.identity);
                _made.Add(player);
                NpcTalker talker = player.GetComponent<NpcTalker>() ?? player.AddComponent<NpcTalker>();
                var view = new GameObject("TalkWindow").AddComponent<TalkWindowView>();
                _made.Add(view.gameObject);
                for (int i = 0; i < 20; i++) yield return null;

                Press(_keyboard.wKey);
                yield return null;
                if (run.sprint)
                {
                    Press(_keyboard.leftShiftKey);
                    yield return null;
                }
                bool dashed = false;
                float speed = 0.0f;
                Vector3 last = player.transform.position;
                for (int i = 0; i < 600; i++)
                {
                    yield return null;
                    speed = (player.transform.position - last).magnitude / Mathf.Max(1e-4f, Time.deltaTime);
                    last = player.transform.position;
                    float to = Vector3.Distance(Flat(player.transform.position), Flat(hobo.transform.position));
                    if (run.dash && !dashed && to < run.near + 4.0f)
                    {
                        // A dash on the keyboard is Shift tapped twice.
                        Release(_keyboard.leftShiftKey);
                        yield return null;
                        Press(_keyboard.leftShiftKey);
                        yield return null;
                        Release(_keyboard.leftShiftKey);
                        yield return null;
                        Press(_keyboard.leftShiftKey);
                        yield return null;
                        dashed = true;
                    }
                    if (to < run.near)
                    {
                        break;
                    }
                }
                var vitals = hobo.GetComponent<PlayerVitals>();
                Vector3 heWas = hobo.transform.position;
                for (int tries = 0; tries < 12 && talker.Showing != NpcTalker.Page.Talking; tries++)
                {
                    Press(_keyboard.eKey);
                    yield return null;
                    Release(_keyboard.eKey);
                    yield return null;
                }
                TestContext.WriteLine($"  he was pushed {Vector3.Distance(heWas, hobo.transform.position):0.00} m, stunned {vitals.IsStunned}, tilt {Vector3.Angle(hobo.transform.up, Vector3.up):0} degrees");
                TestContext.WriteLine($"{run.name}: E at {speed:0.0} m/s, {Vector3.Distance(player.transform.position, hobo.transform.position):0.0} m off, " +
                                      $"talking {talker.Showing}, portrait {view.Frame.HasPortrait}");
                SavePortrait(view, $"talkrun-{run.name}");
                Release(_keyboard.wKey);
                yield return null;
                Release(_keyboard.leftShiftKey);
                yield return null;
                talker.Close();
                for (int i = 0; i < 5; i++) yield return null;
                Object.Destroy(player);
                Object.Destroy(view.gameObject);
                Object.Destroy(hobo);
                yield return null;
            }
#else
            yield break;
#endif
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0.0f, v.z);
    }
}
