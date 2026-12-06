using System.Collections;
using System.IO;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: renders the vaults on the real rig to Logs/CityShots/vault-*.png: each of the body's own moves over the obstacle it is
    /// for, and the path-only dive through a low opening. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class VaultCapture
    {
        /// <summary>THE DIVE the path still does: a wall with a low window in it (sill 0.9, lintel 2.2, the glass gone), run at from outside: vault-dive-*.png.</summary>
        [UnityTest]
        public IEnumerator RenderThePathDive()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(directory);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0, -0.5f, 0); ground.transform.localScale = new Vector3(60, 1, 60);
            var sillWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sillWall.transform.position = new Vector3(0, 0.45f, 1.2f); sillWall.transform.localScale = new Vector3(6, 0.9f, 0.4f);
            var lintelWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lintelWall.transform.position = new Vector3(0, 2.2f + 1.5f, 1.2f); lintelWall.transform.localScale = new Vector3(6, 3.0f, 0.4f);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            Physics.SyncTransforms();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            var player = Object.Instantiate(prefab, new Vector3(0, 0.05f, 0.2f), Quaternion.identity);
            var vaulting = player.GetComponent<PlayerVaulting>() ?? player.AddComponent<PlayerVaulting>();
            yield return null; yield return null;
            Assert.IsTrue(vaulting.TryStart(true, true, true, 5.0f, 1.0f / 60.0f), "the window was not vaultable");
            Assert.IsFalse(vaulting.PlaysTheClip, "the low window is gone through with a clip: this is the picture of the path's dive");

            var cameraObject = new GameObject("Cam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = 1.8f;
            int shot = 0;
            float nextShotAt = 0.0f;
            const float dt = 1.0f / 60.0f;
            for (int i = 0; i < 300 && vaulting.IsVaulting; i++)
            {
                vaulting.Tick(dt);
                if (vaulting.Progress >= nextShotAt && shot < 8)
                {
                    Shoot(camera, directory, $"vault-dive-{shot++}", player.transform.position + new Vector3(9, 1.4f, 0.2f), player.transform.position + Vector3.up * 1.3f);
                    nextShotAt += 0.12f;
                }
                yield return null;
            }
            Object.Destroy(cameraObject);
            Object.Destroy(player); Object.Destroy(ground); Object.Destroy(sillWall); Object.Destroy(lintelWall); Object.Destroy(sun.gameObject);
#else
            yield break;
#endif
        }

        /// <summary>
        /// The vaults that are the body's own moves (VaultClip), each over the obstacle it is for: vault-NAME-side-*.png from beside it and
        /// vault-NAME-behind-*.png from where the game's camera follows, a picture every twentieth of a second, through the landing and
        /// the strides after it. NAME: speed (a fence), hurdle (a kerb), kong (between two posts), window, high (a chest-high wall),
        /// step (a deep block), drop (a fence with a metre and a half down past it).
        /// </summary>
        [UnityTest]
        public IEnumerator RenderTheClipVaults()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(directory);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            var cameraObject = new GameObject("Cam");
            Camera camera = cameraObject.AddComponent<Camera>();
            const float near = 1.4f;
            foreach (string name in new[] { "speed", "hurdle", "kong", "window", "high", "step", "drop" })
            {
                var made = new System.Collections.Generic.List<GameObject>();
                void Box(Vector3 centre, Vector3 size)
                {
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.transform.position = centre; box.transform.localScale = size;
                    made.Add(box);
                }
                float top = name == "hurdle" ? 0.55f : name == "high" ? 1.8f : 1.0f;
                float far = name == "step" ? 2.7f : name == "window" ? 1.7f : 1.6f;
                float middle = (near + far) * 0.5f, through = far - near;
                float groundEndsAt = name == "drop" ? far : 30.0f;
                Box(new Vector3(0, -0.5f, (groundEndsAt - 30.0f) * 0.5f), new Vector3(60, 1, groundEndsAt + 30.0f));
                Box(new Vector3(0, top * 0.5f, middle), new Vector3(name == "window" ? 12.0f : 6.0f, top, through));
                if (name == "kong")
                {
                    Box(new Vector3(-1.0f, 1.5f, middle), new Vector3(0.6f, 3.0f, 0.3f));
                    Box(new Vector3(1.0f, 1.5f, middle), new Vector3(0.6f, 3.0f, 0.3f));
                }
                if (name == "window")
                {
                    Box(new Vector3(-3.6f, 3.0f, middle), new Vector3(6.0f, 6.0f, through));
                    Box(new Vector3(3.6f, 3.0f, middle), new Vector3(6.0f, 6.0f, through));
                    Box(new Vector3(0.0f, 2.9f + 1.5f, middle), new Vector3(12.0f, 3.0f, through));
                }
                if (name == "drop")
                {
                    Box(new Vector3(0, -2.0f, 15.0f), new Vector3(60, 1, 30));
                }
                Physics.SyncTransforms();
                var player = Object.Instantiate(prefab, new Vector3(0, 0.05f, 0.2f), Quaternion.identity);
                made.Add(player);
                var vaulting = player.GetComponent<PlayerVaulting>() ?? player.AddComponent<PlayerVaulting>();
                yield return null; yield return null;
                Assert.IsTrue(vaulting.TryStart(true, true, true, 7.5f, 1.0f / 60.0f), $"{name}: not vaultable");
                Assert.IsTrue(vaulting.PlaysTheClip, $"{name}: not vaulted with a clip");
                float pace = vaulting.Clip.Pace, falling = VaultClip.AirFallSpeed;
                float look = name == "high" ? 1.8f : 1.3f, size = name == "high" ? 2.4f : 1.9f;
                int shot = 0;
                for (int i = 0; i < 300 && vaulting.ClipIsOn; i++)
                {
                    if (vaulting.IsVaulting)
                    {
                        vaulting.Tick(1.0f / 60.0f);
                    }
                    else
                    {
                        // The run, taking the body on; past a drop, the fall.
                        Vector3 on = Vector3.forward * (pace / 60.0f);
                        if (vaulting.ClipEndsInTheAir)
                        {
                            falling += 20.0f / 60.0f;
                            on += Vector3.down * (falling / 60.0f);
                        }
                        player.transform.position += on;
                    }
                    yield return null;   // the pose is laid in LateUpdate: the picture is of the frame just gone
                    if (i % 3 == 0)
                    {
                        Vector3 at = player.transform.position;
                        camera.orthographic = true; camera.orthographicSize = size;
                        Shoot(camera, directory, $"vault-{name}-side-{shot:00}", new Vector3(9, look, at.z), new Vector3(0, look, at.z));
                        camera.orthographic = false; camera.fieldOfView = 50.0f;
                        Shoot(camera, directory, $"vault-{name}-behind-{shot:00}", new Vector3(0.87f, look + 1.2f, at.z - 5.0f), new Vector3(0.4f, look + 0.2f, at.z));
                        shot++;
                    }
                }
                foreach (GameObject go in made) Object.Destroy(go);
                yield return null;
            }
            Object.Destroy(cameraObject);
            Object.Destroy(sun.gameObject);
#else
            yield break;
#endif
        }

        private static void Shoot(Camera camera, string directory, string name, Vector3 position, Vector3 lookAt)
        {
            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(lookAt - position, Vector3.up);
            const int w = 1024, h = 768;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, w, h), 0, 0); image.Apply();
            var conv = System.Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
            var enc = conv.GetMethod("EncodeToPNG", new[] { typeof(Texture2D) });
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), (byte[])enc.Invoke(null, new object[] { image }));
            camera.targetTexture = null; RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt); Object.Destroy(image);
        }
    }
}
