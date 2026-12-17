using System.Collections;
using System.Collections.Generic;
using System.IO;
using CityX.Character;
using CityX.Items;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the brown Hooded Cloak (docs/BROWN_CLOAK.md) through everything a body does in it (owner, 2026-12-17: "make sure its functional for
    /// player animations without body clipping through"): standing, walking, sprinting, crouching, jumping, climbing, fighting and on the grapple's
    /// rope. Each moment twice, one over the other: as it looks, and with the body's skin painted magenta and the trousers green, so whatever comes
    /// through the cloth is seen at once. Written to Logs/CityShots/hooded-cloak-*.png. Explicit; needs -Graphics; run one at a time.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HoodedCloakCapture : InputTestFixture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const int Cell = 440;
        private const int Columns = 8;
        private const float Step = 1.0f / 60.0f;

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<Texture2D> _cells = new List<Texture2D>();
        private Scene _scene;
        private Mouse _mouse;
        private Camera _camera;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (GameObject made in _made) Object.Destroy(made);
            foreach (Texture2D cell in _cells) Object.Destroy(cell);
            _made.Clear();
            _cells.Clear();
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        public IEnumerator RenderTheCloakStandingAndOnTheMove()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Stage();
            GameObject player = Spawn("Player", new Vector3(0.0f, 0.05f, 0.0f));
            Dress(player, "BlueJeans", "WornBoots", "HoodedCloak");
            var locomotion = player.GetComponent<PlayerLocomotion>();
            yield return Hold(locomotion, default, 1.0f);
            foreach ((float side, float ahead) in new[] { (0.0f, 1.0f), (0.7f, 0.7f), (1.0f, 0.0f), (0.7f, -0.7f), (0.0f, -1.0f) }) Shoot(player, side, ahead);
            Shoot(player, 0.25f, 1.0f, up: 2.2f, metres: 3.2f);       // the hood's opening, close
            Shoot(player, 1.0f, 0.6f, up: 1.5f, metres: 3.0f);        // the armpit and the cuff
            Shoot(player, 0.3f, 1.0f, up: 0.5f, metres: 3.0f);        // the hem
            Save("standing");
            foreach ((string name, LocomotionInput input, float settle, int between) in new[]
            {
                ("walk", new LocomotionInput { Move = Vector2.up }, 1.0f, 8),
                ("sprint", new LocomotionInput { Move = Vector2.up, Sprint = true }, 1.5f, 5),
                ("backwards", new LocomotionInput { Move = Vector2.down }, 1.0f, 8),
                ("strafe", new LocomotionInput { Move = Vector2.right }, 1.0f, 8),
                ("crouch", new LocomotionInput { Crouch = true }, 1.0f, 2),
                ("crouch-walk", new LocomotionInput { Move = Vector2.up, Crouch = true }, 1.5f, 10),
            })
            {
                yield return Hold(locomotion, input, settle);
                for (int moment = 0; moment < Columns; moment++)
                {
                    yield return Hold(locomotion, input, between * Step);
                    Vector2 from = new[] { new Vector2(1.0f, 0.0f), new Vector2(0.3f, 1.0f), new Vector2(0.6f, -1.0f), new Vector2(-1.0f, 0.4f) }[moment % 4];
                    Shoot(player, from.x, from.y);
                }
                Save(name);
                yield return Hold(locomotion, default, 0.8f);
            }
            yield return Hold(locomotion, new LocomotionInput { Jump = true }, Step);
            for (int moment = 0; moment < Columns; moment++)
            {
                yield return Hold(locomotion, default, 6 * Step);
                Shoot(player, moment % 2 == 0 ? 1.0f : 0.3f, moment % 2 == 0 ? 0.0f : 1.0f);
            }
            Save("jump");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator RenderTheCloakClimbing()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Stage();
            GameObject wall = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.position = new Vector3(0.0f, 20.0f, 2.0f);
            wall.transform.localScale = new Vector3(20.0f, 40.0f, 2.0f);
            Physics.SyncTransforms();
            GameObject player = Spawn("Player", new Vector3(0.0f, 0.05f, 0.3f));
            Dress(player, "BlueJeans", "WornBoots", "HoodedCloak");
            var climbing = player.GetComponent<PlayerClimbing>();
            var vitals = player.GetComponent<PlayerVitals>();
            vitals.InfiniteStamina = true;
            yield return null;
            yield return null;
            Assert.IsTrue(climbing.TryStart(GrabIntent.AlreadyHeld(), true, 100.0f));
            for (int frame = 0; _cells.Count < Columns * 2; frame++)
            {
                climbing.Tick(false, true, false, vitals, Step);
                yield return null;
                if (frame > 40 && frame % 8 == 0)
                {
                    Shoot(player, frame % 16 == 0 ? 1.0f : 0.8f, frame % 16 == 0 ? 0.1f : -1.0f);
                }
            }
            Save("climb");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator RenderTheCloakOnTheRope()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Stage();
            GameObject wall = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.position = new Vector3(0.0f, 12.0f, 26.0f);
            wall.transform.localScale = new Vector3(60.0f, 24.0f, 20.0f);
            Physics.SyncTransforms();
            bool modeBefore = GrappleSwing.RagdollMode;
            GrappleSwing.RagdollMode = true;
            GameObject player = Spawn("NetworkedPlayer", new Vector3(0.0f, 0.05f, 0.0f));
            Dress(player, "BlueJeans", "WornBoots", "HoodedCloak");
            var swing = player.GetComponent<GrappleSwing>();
            swing.Bind();
            player.GetComponent<Inventory>().EquipItemId(ItemRegistry.GrapplingHook, player);
            swing.EquippedHook ??= player.GetComponentInChildren<IGrappleLauncher>();
            var ragdoll = player.GetComponent<Ragdoll>();
            var locomotion = player.GetComponent<PlayerLocomotion>();
            yield return Hold(locomotion, default, 0.5f);
            Vector3 from = player.transform.position + new Vector3(0.9f, 2.6f, -5.0f);
            Assert.IsTrue(swing.TryFire(from, (new Vector3(3.0f, 17.0f, 16.0f) - from).normalized), "the hook found nothing on the wall");
            for (int frame = 0; _cells.Count < Columns * 2; frame++)
            {
                swing.Tick(Vector2.zero, 0.0f, false, false, false, false, Step);
                ragdoll.Tick(Step);
                yield return null;
                if (frame > 12 && frame % 12 == 0)
                {
                    Vector3 torso = ragdoll.IsLimp ? ragdoll.Torso.position : player.transform.position + Vector3.up * 1.4f;
                    ShootAt(player, torso + new Vector3(frame % 24 == 0 ? 5.5f : 2.5f, 0.6f, frame % 24 == 0 ? 1.0f : -5.0f), torso);
                }
            }
            Save("rope");
            GrappleSwing.RagdollMode = modeBefore;
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator RenderTheCloakKnockedDown()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Stage();
            GameObject player = Spawn("Player", new Vector3(0.0f, 0.05f, 0.0f));
            Dress(player, "BlueJeans", "WornBoots", "HoodedCloak");
            var ragdoll = player.GetComponent<Ragdoll>();
            yield return Hold(player.GetComponent<PlayerLocomotion>(), default, 0.5f);
            ragdoll.Activate(new Vector3(2.0f, 3.0f, -5.0f));
            for (int frame = 0; _cells.Count < Columns * 2; frame++)
            {
                if (frame == 100 && ragdoll.IsLimp) ragdoll.BeginStandingUp(true);
                ragdoll.Tick(Step);
                yield return null;
                if (frame % 18 == 17)
                {
                    Vector3 torso = ragdoll.Torso.position;
                    ShootAt(player, torso + new Vector3(frame % 36 == 17 ? 5.5f : 2.0f, 1.8f, frame % 36 == 17 ? 1.0f : -5.0f), torso);
                }
            }
            Save("down");
#else
            yield break;
#endif
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RenderTheCloakFighting()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            _scene = SceneManager.GetSceneByPath(ScenePath);
            PlayerInputReader input = null;
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (input == null) input = root.GetComponentInChildren<PlayerInputReader>(true);
            }
            GameObject player = input.gameObject;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 600 && !locomotion.IsGrounded; i++) yield return null;
            ClearFloor.Under(player, _scene);
            yield return null;
            for (int i = 0; i < 120 && !locomotion.IsGrounded; i++) yield return null;
            Time.captureFramerate = 60;
            var vitals = player.GetComponent<PlayerVitals>();
            vitals.InfiniteHealth = true;
            vitals.InfiniteStamina = true;
            var inventory = player.GetComponent<Inventory>();
            foreach (string worn in new[] { ItemRegistry.BlueJeans, ItemRegistry.HoodedCloak })
            {
                Assert.IsTrue(inventory.EquipItemId(worn, player), $"the {worn} could not be put on");
            }
            MakeCamera();
            foreach (string weapon in new[] { null, ItemRegistry.CombatSword, ItemRegistry.BoStaff, ItemRegistry.Sledgehammer, ItemRegistry.Shotgun })
            {
                if (weapon != null) inventory.EquipItemId(weapon, player);
                for (int i = 0; i < 20; i++) yield return null;
                for (int frame = 0; _cells.Count < Columns * 2; frame++)
                {
                    if (frame % 22 == 0) Press(_mouse.leftButton);
                    if (frame % 22 == 1) Release(_mouse.leftButton);
                    yield return null;
                    if (frame % 5 == 4)
                    {
                        int view = _cells.Count / 2 % 3;
                        Shoot(player, view == 0 ? 1.0f : view == 1 ? 0.3f : -0.8f, view == 0 ? 0.2f : view == 1 ? 1.0f : 0.8f);
                    }
                }
                Save("fight-" + (weapon ?? "fists"));
                if (weapon != null)
                {
                    string slot = inventory.EquippedItemId(Inventory.PrimarySlot) == weapon ? Inventory.PrimarySlot : Inventory.SecondarySlot;
                    inventory.UnequipToSlot(slot, player);
                }
                for (int i = 0; i < 40; i++) yield return null;
            }
#else
            yield break;
#endif
        }

#if UNITY_EDITOR
        private void Stage()
        {
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            GameObject ground = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(2000.0f, 1.0f, 2000.0f);
            Light sun = Made(new GameObject("Sun")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            MakeCamera();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            Physics.SyncTransforms();
        }

        private void MakeCamera()
        {
            _camera = Made(new GameObject("Cam")).AddComponent<Camera>();
            _camera.fieldOfView = 30.0f;
            _camera.nearClipPlane = 0.05f;
            _camera.enabled = false;
        }

        private GameObject Made(GameObject made)
        {
            _made.Add(made);
            return made;
        }

        private GameObject Spawn(string prefab, Vector3 at)
        {
            GameObject player = Made(Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Character/{prefab}.prefab"), at, Quaternion.identity));
            player.GetComponent<PlayerInputReader>().enabled = false;
            return player;
        }

        private void Dress(GameObject player, params string[] wearables)
        {
            foreach (string name in wearables)
            {
                GameObject worn = Made(Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Wearables/{name}.prefab"), new Vector3(900.0f, 0.5f, 900.0f), Quaternion.identity));
                worn.GetComponent<IEquippableItem>().OnEquip(player, ItemInstanceData.None);
            }
        }

        private static IEnumerator Hold(PlayerLocomotion locomotion, LocomotionInput input, float seconds)
        {
            for (float t = 0.0f; t < seconds - Step * 0.5f; t += Step)
            {
                locomotion.Tick(input, Step);
                yield return null;
            }
        }

        /// <summary>The player from this way round them (to their right, ahead of them), looking at <paramref name="up"/> metres over their feet.</summary>
        private void Shoot(GameObject player, float side, float ahead, float up = 1.35f, float metres = 6.6f)
        {
            Vector3 at = player.transform.position + Vector3.up * up;
            Vector3 way = (player.transform.right * side + player.transform.forward * ahead).normalized;
            ShootAt(player, at + way * metres + Vector3.up * 0.4f, at);
        }

        private void ShootAt(GameObject player, Vector3 from, Vector3 at)
        {
            _camera.transform.position = from;
            _camera.transform.rotation = Quaternion.LookRotation(at - from, Vector3.up);
            _cells.Add(Render());
            SkinnedMeshRenderer skin = BodySurface.Skin(player.transform);
            var clothes = CityX.Core.TransformSearch.FindDeep(player.transform, "CombinedGarmentSkin").GetComponent<SkinnedMeshRenderer>();
            Paint(skin, 0, Color.magenta);
            for (int i = 0; i < clothes.sharedMaterials.Length; i++)
            {
                if (clothes.sharedMaterials[i].name.Contains("Jeans")) Paint(clothes, i, Color.green);
            }
            _cells.Add(Render());
            skin.SetPropertyBlock(null, 0);
            for (int i = 0; i < clothes.sharedMaterials.Length; i++) clothes.SetPropertyBlock(null, i);
        }

        private static void Paint(Renderer renderer, int material, Color colour)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColour, colour);
            block.SetTexture(BaseMap, Texture2D.whiteTexture);
            renderer.SetPropertyBlock(block, material);
        }

        private Texture2D Render()
        {
            RenderTexture target = RenderTexture.GetTemporary(Cell, Cell, 24, RenderTextureFormat.ARGB32);
            _camera.targetTexture = target;
            _camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Cell, Cell, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Cell, Cell), 0, 0);
            _camera.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            return image;
        }

        /// <summary>What was shot since the last one, as one sheet: each moment's two pictures one over the other.</summary>
        private void Save(string name)
        {
            int moments = _cells.Count / 2, rows = (moments + Columns - 1) / Columns;
            var sheet = new Texture2D(Cell * Mathf.Min(moments, Columns), Cell * rows * 2, TextureFormat.RGB24, false);
            for (int i = 0; i < _cells.Count; i++)
            {
                int moment = i / 2, row = moment / Columns * 2 + i % 2;
                sheet.SetPixels(moment % Columns * Cell, (rows * 2 - 1 - row) * Cell, Cell, Cell, _cells[i].GetPixels());
                Object.Destroy(_cells[i]);
            }
            _cells.Clear();
            sheet.Apply();
            CapturePng.Write(sheet, Path.Combine(BuildingShapeCapture.ShotsFolder, $"hooded-cloak-{name}.png"));
            Object.Destroy(sheet);
        }
#endif
    }
}
