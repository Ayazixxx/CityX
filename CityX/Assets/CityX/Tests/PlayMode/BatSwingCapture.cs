using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CityX.Tests
{
    /// <summary>
    /// THE BAT'S SWINGS AS FILM STRIPS, to set beside the owner's recording (docs/BAT_SWINGS.md): the real body with the real bat, a picture every
    /// twentieth of a second, from behind the shoulder (where the game's camera is) and from the right. Standing, the click held down like someone
    /// mashing it (swing, backswing, swing); and at a sprint, one click on the run. Output: CityX/Logs/CityShots/bat-film-&lt;what&gt;-&lt;n&gt;.png, and
    /// in the log how far each went, how fast, and how near the bat came to the ground.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class BatSwingCapture
    {
        private const float Dt = 1.0f / 60.0f;
        private const int EveryFrames = 3;
        private const int Columns = 12;

        /// <summary>The rows of SwordStrikeCapture.Shoot shown: behind the shoulder, and from the right.</summary>
        private static readonly int[] Rows = { 2, 0 };

        [UnityTest]
        public IEnumerator FilmTheSwingsStandingAndOnTheRun()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(directory);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0, -0.5f, 0);
            ground.transform.localScale = new Vector3(400, 1, 400);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            var cameraObject = new GameObject("Cam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.68f, 0.85f);
            camera.nearClipPlane = 0.05f;

            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), new Vector3(0, 0.05f, 0), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            var vitals = player.GetComponent<PlayerVitals>();
            vitals.InfiniteStamina = true;
            var bat = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/BaseballBat.prefab"), new Vector3(10, 1, 10), Quaternion.identity)
                .GetComponent<SwordWeapon>();
            bat.OnEquip(player, CityX.Items.ItemInstanceData.None);
            var combat = player.GetComponent<SoulsSwordCombat>();
            combat.HitStopSeconds = 0.0f;
            var idle = new LocomotionInput { SwordEquipped = true };
            var log = new StringBuilder();

            // Lines across the ground a metre apart: a foot that is down stays by its line.
            var lines = new List<GameObject>();
            for (int metre = -4; metre < 90; metre++)
            {
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(line.GetComponent<Collider>());
                line.transform.position = new Vector3(0.0f, 0.0f, metre);
                line.transform.localScale = new Vector3(6.0f, 0.01f, 0.04f);
                line.GetComponent<Renderer>().material.color = new Color(0.15f, 0.15f, 0.18f);
                lines.Add(line);
            }

            foreach ((string what, float seconds, bool moving, bool sprint, float clickUntil) in new[]
                     { ("standing", 2.4f, false, false, 1.3f), ("walk", 1.2f, true, false, 0.0f), ("walk-mashed", 2.0f, true, false, 1.3f), ("run", 1.2f, true, true, 0.0f) })
            {
                LocomotionInput keys = idle;
                keys.Move = moving ? Vector2.up : Vector2.zero;
                keys.Sprint = sprint;
                for (int i = 0; i < 90; i++)
                {
                    combat.Tick(Dt);
                    vitals.TickHitstun(Dt);
                    locomotion.Tick(keys, Dt);
                    yield return null;
                }
                Vector3 began = player.transform.position;
                float lowestTip = float.MaxValue, slowest = float.MaxValue;
                Vector3 last = began;
                int frames = Mathf.RoundToInt(seconds / Dt);
                Texture2D sheet = null;
                int column = 0, page = 0;
                string lastAttack = null;
                for (int f = 0; f < frames; f++)
                {
                    float t = f * Dt;
                    if (t <= clickUntil)
                    {
                        combat.RequestLight(player.transform.eulerAngles.y);   // the click mashed: remembered until the next swing may start
                    }
                    combat.Tick(Dt);
                    vitals.TickHitstun(Dt);
                    locomotion.Tick(combat.TakesTheBody ? idle : keys, Dt);   // (PlayerInputReader takes the keys off a body the swing has)
                    yield return null;
                    string attack = combat.CurrentAttack?.Animation;
                    if (attack != lastAttack && combat.Phase == SoulsPhase.Startup)
                    {
                        log.AppendLine($"{what} t={t:0.00}: {attack} starts, {Vector3.Distance(player.transform.position, began):0.00} m from the start");
                        lastAttack = attack;
                    }
                    if (combat.Phase == SoulsPhase.Idle)
                    {
                        lastAttack = null;
                    }
                    lowestTip = Mathf.Min(lowestTip, bat.BladeTipWorld.y - player.transform.position.y);
                    slowest = Mathf.Min(slowest, Vector3.Distance(player.transform.position, last) / Dt);
                    last = player.transform.position;
                    if (f % EveryFrames != 0)
                    {
                        continue;
                    }
                    if (sheet == null)
                    {
                        sheet = new Texture2D(SwordStrikeCapture.Cell * Columns, SwordStrikeCapture.Cell * Rows.Length, TextureFormat.RGB24, false);
                    }
                    for (int row = 0; row < Rows.Length; row++)
                    {
                        // (Shoot draws into the row it is given; the strip's rows are its own.)
                        var cell = new Texture2D(SwordStrikeCapture.Cell, SwordStrikeCapture.Cell * 3, TextureFormat.RGB24, false);
                        SwordStrikeCapture.Shoot(camera, cell, 0, player, Rows[row]);
                        sheet.SetPixels(column * SwordStrikeCapture.Cell, (Rows.Length - 1 - row) * SwordStrikeCapture.Cell, SwordStrikeCapture.Cell, SwordStrikeCapture.Cell,
                            cell.GetPixels(0, (2 - Rows[row]) * SwordStrikeCapture.Cell, SwordStrikeCapture.Cell, SwordStrikeCapture.Cell));
                        Object.Destroy(cell);
                    }
                    column++;
                    if (column == Columns || f + EveryFrames >= frames)
                    {
                        SwordStrikeCapture.Save(sheet, Path.Combine(directory, $"bat-film-{what}-{page}.png"));
                        sheet = null;
                        column = 0;
                        page++;
                    }
                }
                log.AppendLine($"{what}: went {Vector3.Distance(player.transform.position, began):0.00} m in {seconds:0.0} s, never slower than {slowest:0.00} m/s; " +
                               $"the barrel's end came down to {lowestTip:0.00} m off the ground");
                // Back to the start, standing, for the next.
                for (int i = 0; i < 120; i++)
                {
                    combat.Tick(Dt);
                    vitals.TickHitstun(Dt);
                    locomotion.Tick(idle, Dt);
                    yield return null;
                }
            }
            Debug.Log("CityX bat film:\n" + log);
            Object.Destroy(bat.gameObject);
            Object.Destroy(player);
            Object.Destroy(cameraObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
            foreach (GameObject line in lines)
            {
                Object.Destroy(line);
            }
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }

        /// <summary>
        /// THE HEAVY (the owner's recorded baseball strike) as a film strip, standing: behind the shoulder, the front and the right, a picture every
        /// twentieth of a second; and in the log how far each elbow is open on every picture (180 straight). Output: bat-film-heavy-&lt;n&gt;.png.
        /// </summary>
        [UnityTest]
        public IEnumerator FilmTheHeavy()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            string directory = BuildingShapeCapture.ShotsFolder;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0, -0.5f, 0);
            ground.transform.localScale = new Vector3(400, 1, 400);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            Camera camera = new GameObject("Cam").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.68f, 0.85f);
            camera.nearClipPlane = 0.05f;
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), new Vector3(0, 0.05f, 0), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            var vitals = player.GetComponent<PlayerVitals>();
            vitals.InfiniteStamina = true;
            var bat = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/BaseballBat.prefab"), new Vector3(10, 1, 10), Quaternion.identity)
                .GetComponent<SwordWeapon>();
            bat.OnEquip(player, CityX.Items.ItemInstanceData.None);
            var combat = player.GetComponent<SoulsSwordCombat>();
            combat.HitStopSeconds = 0.0f;
            var idle = new LocomotionInput { SwordEquipped = true };
            Animator animator = player.GetComponentInChildren<Animator>();
            for (int i = 0; i < 90; i++)
            {
                combat.Tick(Dt);
                locomotion.Tick(idle, Dt);
                yield return null;
            }
            int[] rows = { 2, 1, 0 };
            var log = new StringBuilder();
            combat.RequestHeavy(0.0f);
            Texture2D sheet = null;
            int column = 0, page = 0, frames = 150;
            for (int f = 0; f < frames; f++)
            {
                combat.Tick(Dt);
                vitals.TickHitstun(Dt);
                locomotion.Tick(idle, Dt);
                yield return null;
                if (f % EveryFrames != 0)
                {
                    continue;
                }
                log.AppendLine($"picture {column + page * Columns}: t={f * Dt:0.00} {combat.Phase}, right elbow {Opened(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand):0}, " +
                               $"left elbow {Opened(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand):0}, " +
                               $"right elbow {animator.GetBoneTransform(HumanBodyBones.RightLowerArm).position.y - animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position.y:+0.00;-0.00} m above its shoulder, right hand {animator.GetBoneTransform(HumanBodyBones.RightHand).position.y - animator.GetBoneTransform(HumanBodyBones.RightLowerArm).position.y:+0.00;-0.00} m above its elbow");
                sheet ??= new Texture2D(SwordStrikeCapture.Cell * Columns, SwordStrikeCapture.Cell * rows.Length, TextureFormat.RGB24, false);
                for (int row = 0; row < rows.Length; row++)
                {
                    var cell = new Texture2D(SwordStrikeCapture.Cell, SwordStrikeCapture.Cell * 3, TextureFormat.RGB24, false);
                    SwordStrikeCapture.Shoot(camera, cell, 0, player, rows[row]);
                    sheet.SetPixels(column * SwordStrikeCapture.Cell, (rows.Length - 1 - row) * SwordStrikeCapture.Cell, SwordStrikeCapture.Cell, SwordStrikeCapture.Cell,
                        cell.GetPixels(0, (2 - rows[row]) * SwordStrikeCapture.Cell, SwordStrikeCapture.Cell, SwordStrikeCapture.Cell));
                    Object.Destroy(cell);
                }
                column++;
                if (column == Columns || f + EveryFrames >= frames)
                {
                    SwordStrikeCapture.Save(sheet, Path.Combine(directory, $"bat-film-heavy-{page}.png"));
                    sheet = null;
                    column = 0;
                    page++;
                }
            }
            Debug.Log("CityX bat heavy elbows:\n" + log);
            Object.Destroy(bat.gameObject);
            Object.Destroy(player);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }

        /// <summary>How far open the joint at <paramref name="middle"/> is, degrees (180: straight).</summary>
        private static float Opened(Animator animator, HumanBodyBones upper, HumanBodyBones middle, HumanBodyBones end)
        {
            Vector3 joint = animator.GetBoneTransform(middle).position;
            return Vector3.Angle(animator.GetBoneTransform(upper).position - joint, animator.GetBoneTransform(end).position - joint);
        }

        /// <summary>
        /// A SWING TURNED BY THE KEYS (owner, 2026-11-28, with a clip of Saints Row's: a swing, then D held, and he comes round during it): from a camera
        /// that holds still behind, as the game's does, one click with nothing held, D held once the blow is live, and then walking on with D still
        /// held. Output: bat-turn-&lt;nn&gt;.png, a picture every twentieth of a second.
        /// </summary>
        [UnityTest]
        public IEnumerator FilmTheSwingTurnedByTheKeys()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            string directory = BuildingShapeCapture.ShotsFolder;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0, -0.5f, 0);
            ground.transform.localScale = new Vector3(400, 1, 400);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            Camera camera = new GameObject("Cam").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.68f, 0.85f);
            camera.fieldOfView = 50.0f;

            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), new Vector3(0, 0.05f, 0), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            var vitals = player.GetComponent<PlayerVitals>();
            var bat = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/BaseballBat.prefab"), new Vector3(10, 1, 10), Quaternion.identity)
                .GetComponent<SwordWeapon>();
            bat.OnEquip(player, CityX.Items.ItemInstanceData.None);
            var combat = player.GetComponent<SoulsSwordCombat>();
            combat.HitStopSeconds = 0.0f;
            var idle = new LocomotionInput { SwordEquipped = true };
            for (int i = 0; i < 60; i++)
            {
                combat.Tick(Dt);
                locomotion.Tick(idle, Dt);
                yield return null;
            }

            // The camera the game would have: behind and a little right of where the body stood, looking the way it first faced.
            Vector3 eye = player.transform.position + new Vector3(0.87f, 3.4f, -5.0f), at = player.transform.position + new Vector3(0.87f, 1.9f, 3.0f);
            combat.RequestLight(0.0f);
            bool dHeld = false;
            float steered = 90.0f;
            int shot = 0;
            for (int f = 0; f < 66; f++)
            {
                dHeld |= combat.Phase == SoulsPhase.Active;
                LocomotionInput keys = idle;
                if (dHeld)
                {
                    keys.Move = combat.IsCommitted ? SwingAim.Reframe(Vector2.right, 0.0f, combat.SwingYaw) : Vector2.right;
                    keys.YawDegrees = combat.IsCommitted ? combat.SwingYaw : 0.0f;   // (as PlayerInputReader gives them)
                    combat.SteerSwing(steered);
                }
                combat.Tick(Dt);
                vitals.TickHitstun(Dt);
                locomotion.Tick(combat.TakesTheBody ? idle : keys, Dt);
                yield return null;
                if (f % EveryFrames == 0)
                {
                    BuildingShapeCapture.Shoot(camera, directory, $"bat-turn-{shot++:00}", eye, at);
                }
            }
            Object.Destroy(bat.gameObject);
            Object.Destroy(player);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }

        /// <summary>
        /// THE HANDS ON THE HANDLE through each swing (owner, 2026-11-27: "work on the grip too make sure he is gripping it properly"): close in on the
        /// bat's handle at the carry, the coil, the blow, the follow-through and after, from the body's front right and from its front left.
        /// Output: bat-hands-swing.png, bat-hands-backswing.png.
        /// </summary>
        [UnityTest]
        public IEnumerator FilmTheHandsOnTheHandle()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(directory);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0, -0.5f, 0);
            ground.transform.localScale = new Vector3(400, 1, 400);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            var cameraObject = new GameObject("Cam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.68f, 0.85f);
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 34.0f;

            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), new Vector3(0, 0.05f, 0), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            var vitals = player.GetComponent<PlayerVitals>();
            vitals.InfiniteStamina = true;
            var bat = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/BaseballBat.prefab"), new Vector3(10, 1, 10), Quaternion.identity)
                .GetComponent<SwordWeapon>();
            bat.OnEquip(player, CityX.Items.ItemInstanceData.None);
            var combat = player.GetComponent<SoulsSwordCombat>();
            combat.HitStopSeconds = 0.0f;
            var idle = new LocomotionInput { SwordEquipped = true };
            var views = new[] { new Vector3(0.9f, 0.45f, 0.9f), new Vector3(-0.9f, 0.45f, 0.9f), new Vector3(0.5f, 0.6f, -1.1f) };

            for (int swing = 0; swing < 2; swing++)
            {
                for (int i = 0; i < 150; i++)
                {
                    combat.Tick(Dt);
                    vitals.TickHitstun(Dt);
                    locomotion.Tick(idle, Dt);
                    yield return null;
                }
                // The backswing is thrown out of a swing, as it always is.
                SwordStrikeKind kind = swing == 0 ? SwordStrikeKind.BatSwing : SwordStrikeKind.BatBackswing;
                if (swing == 1)
                {
                    combat.RequestLight(0.0f);
                    float until = combat.BatLight1.Startup + combat.BatLight1.Active + combat.BatLight1.Recovery * combat.BatLight1.ChainAt + 0.02f;
                    for (float t = 0.0f; t < until; t += Dt)
                    {
                        combat.Tick(Dt);
                        vitals.TickHitstun(Dt);
                        locomotion.Tick(idle, Dt);
                        yield return null;
                    }
                }
                SwordStrikes.StrikeTiming timing = SwordStrikes.TimingOf(kind);
                float[] moments = { -1.0f, timing.WindUp + timing.Hold, timing.Contact - 0.03f, timing.Contact, timing.Contact + timing.Follow, timing.Contact + timing.Follow + timing.Settle + 0.2f, timing.Total - 0.05f };
                var sheet = new Texture2D(SwordStrikeCapture.Cell * moments.Length, SwordStrikeCapture.Cell * views.Length, TextureFormat.RGB24, false);
                int column = 0;
                bool begun = false;
                for (float t = -2.0f * Dt; column < moments.Length; t += Dt)
                {
                    if (t >= 0.0f && !begun)
                    {
                        combat.RequestLight(0.0f);
                        begun = true;
                    }
                    combat.Tick(Dt);
                    vitals.TickHitstun(Dt);
                    locomotion.Tick(idle, Dt);
                    yield return null;
                    if (t < moments[column] - 0.0001f)
                    {
                        continue;
                    }
                    Vector3 handle = bat.transform.position - bat.transform.up * 0.2f;
                    for (int row = 0; row < views.Length; row++)
                    {
                        camera.transform.position = handle + player.transform.TransformDirection(views[row]);
                        camera.transform.rotation = Quaternion.LookRotation(handle - camera.transform.position, Vector3.up);
                        var target = new RenderTexture(SwordStrikeCapture.Cell, SwordStrikeCapture.Cell, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                        RenderTexture previous = RenderTexture.active;
                        camera.targetTexture = target;
                        camera.Render();
                        RenderTexture.active = target;
                        var image = new Texture2D(SwordStrikeCapture.Cell, SwordStrikeCapture.Cell, TextureFormat.RGB24, false);
                        image.ReadPixels(new Rect(0, 0, SwordStrikeCapture.Cell, SwordStrikeCapture.Cell), 0, 0);
                        image.Apply();
                        RenderTexture.active = previous;
                        camera.targetTexture = null;
                        target.Release();
                        Object.Destroy(target);
                        sheet.SetPixels(column * SwordStrikeCapture.Cell, (views.Length - 1 - row) * SwordStrikeCapture.Cell, SwordStrikeCapture.Cell, SwordStrikeCapture.Cell, image.GetPixels());
                        Object.Destroy(image);
                    }
                    column++;
                }
                SwordStrikeCapture.Save(sheet, Path.Combine(directory, $"bat-hands-{(swing == 0 ? "swing" : "backswing")}.png"));
            }
            Object.Destroy(bat.gameObject);
            Object.Destroy(player);
            Object.Destroy(cameraObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }
        /// <summary>
        /// EACH FIST ON THE HANDLE, VERY CLOSE, as the bat is carried: the right fist (top row) and the left (bottom row), each from its knuckles'
        /// side, from the back of the hand, from the palm's side and from along the handle. Output: bat-grip-close.png.
        /// </summary>
        [UnityTest]
        public IEnumerator RenderEachFistOnTheHandleClose()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "CityShots");
            Directory.CreateDirectory(directory);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0, -0.5f, 0);
            ground.transform.localScale = new Vector3(400, 1, 400);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            var cameraObject = new GameObject("Cam");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.68f, 0.85f);
            camera.nearClipPlane = 0.02f;
            camera.fieldOfView = 30.0f;
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), new Vector3(0, 0.05f, 0), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            var bat = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/BaseballBat.prefab"), new Vector3(10, 1, 10), Quaternion.identity)
                .GetComponent<SwordWeapon>();
            bat.OnEquip(player, CityX.Items.ItemInstanceData.None);
            for (int i = 0; i < 120; i++)
            {
                locomotion.Tick(new LocomotionInput { SwordEquipped = true }, Dt);
                yield return null;
            }
            Animator animator = player.GetComponentInChildren<Animator>();
            const int cell = 420;
            var sheet = new Texture2D(cell * 4, cell * 2, TextureFormat.RGB24, false);
            for (int row = 0; row < 2; row++)
            {
                Transform hand = animator.GetBoneTransform(row == 0 ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                Vector3 fist = bat.transform.TransformPoint(new Vector3(0.0f, row == 0 ? -SwordWeapon.DefaultPrimaryGripDown : -SwordWeapon.DefaultSupportGripDown, 0.0f));
                float along = row == 0 ? 1.0f : -1.0f;   // the left hand's fingers run the other way in its own frame
                Vector3[] from = { hand.right * along, hand.up, -hand.up, bat.transform.up + hand.up * 0.3f };
                for (int column = 0; column < from.Length; column++)
                {
                    camera.transform.position = fist + from[column].normalized * 0.62f;
                    camera.transform.rotation = Quaternion.LookRotation(fist - camera.transform.position, column == 3 ? hand.up : bat.transform.up);
                    var target = new RenderTexture(cell, cell, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                    RenderTexture previous = RenderTexture.active;
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    var image = new Texture2D(cell, cell, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, cell, cell), 0, 0);
                    image.Apply();
                    RenderTexture.active = previous;
                    camera.targetTexture = null;
                    target.Release();
                    Object.Destroy(target);
                    sheet.SetPixels(column * cell, (1 - row) * cell, cell, cell, image.GetPixels());
                    Object.Destroy(image);
                }
            }
            SwordStrikeCapture.Save(sheet, Path.Combine(directory, "bat-grip-close.png"));
            Object.Destroy(bat.gameObject);
            Object.Destroy(player);
            Object.Destroy(cameraObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }
    }
}
