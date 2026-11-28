using System.Collections;
using System.Collections.Generic;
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
    /// THE BAT SWINGS WHERE THE KEYS POINT (owner, 2026-11-28, "like saints row", with a clip of a swing turning as D is held), through the real input
    /// path: a click with D held swings to the right of the camera; with W and A, ahead and to the left; a click with nothing held swings where the
    /// camera looks, and D held after it turns the swing (and the body) to the right before it is over. A sword's swings still go where the camera looks.
    /// </summary>
    public sealed class BatKeyAimRealInputPlayTests : InputTestFixture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        /// <summary>The camera's yaw in these tests: the keys are read from it.</summary>
        private const float CameraYaw = 20.0f;

        private Scene _scene;
        private Keyboard _keyboard;
        private Mouse _mouse;
        private PlayerVitals _vitals;
        private SoulsSwordCombat _combat;
        private GameObject _camera;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            if (_camera != null) Object.Destroy(_camera);
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        private IEnumerator LoadSceneHolding(string itemId)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;   // the real scene's camera cannot render under -nographics
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _vitals = Object.FindFirstObjectByType<PlayerVitals>();
            Assert.IsNotNull(_vitals, "no PlayerVitals in the real scene");
            _vitals.InfiniteHealth = true;
            Inventory inventory = _vitals.GetComponent<Inventory>();
            inventory.AddItem(itemId, 1);
            Assert.IsTrue(inventory.RemoveFromStorage(itemId, 1, out ItemInstanceData data));
            Assert.IsTrue(inventory.EquipItemId(itemId, _vitals.gameObject, data), $"could not equip {itemId}");
            _combat = _vitals.GetComponent<SoulsSwordCombat>();
            Assert.IsNotNull(_combat);
            // A camera that holds still: the keys are read from where it looks.
            _camera = new GameObject("Yaw");
            _camera.transform.rotation = Quaternion.Euler(0.0f, CameraYaw, 0.0f);
            _vitals.GetComponent<PlayerInputReader>().YawSource = _camera.transform;
            Time.captureFramerate = 60;
            for (int i = 0; i < 30; i++) yield return null;
            _vitals.transform.rotation = Quaternion.Euler(0.0f, CameraYaw, 0.0f);
            yield return null;
#else
            yield break;
#endif
        }

        private float Yaw => _vitals.transform.eulerAngles.y;

        private static float Off(float yaw, float wanted) => Mathf.Abs(Mathf.DeltaAngle(yaw, wanted));

        private IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        /// <summary>Plays the swing out, and gives the body's yaw on its last frame.</summary>
        private IEnumerator PlayOut(List<float> yaws)
        {
            for (int i = 0; i < 180 && _combat.IsCommitted; i++)
            {
                yaws.Add(Yaw);
                yield return null;
            }
            Assert.IsFalse(_combat.IsCommitted, "the swing never ended");
        }

        [UnityTest]
        public IEnumerator DHeldAsTheClickComesSwingsToTheRight()
        {
#if UNITY_EDITOR
            yield return LoadSceneHolding(ItemRegistry.BaseballBat);
            Press(_keyboard.dKey);
            Press(_mouse.leftButton);   // pressed together
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(_combat.IsCommitted, "the click did not swing");
            Assert.Less(Off(_combat.SwingYaw, CameraYaw + 90.0f), 1.0f, "the swing is not aimed to the right of the camera");
            for (int i = 0; i < 60 && _combat.Phase == SoulsPhase.Startup; i++) yield return null;
            Assert.Less(Off(Yaw, CameraYaw + 90.0f), 3.0f, "the blow went live facing somewhere other than the right");
            var yaws = new List<float>();
            yield return PlayOut(yaws);
            Assert.Less(Off(yaws[yaws.Count - 1], CameraYaw + 90.0f), 5.0f, "the body was turned back to the camera before the swing was over");
            Release(_keyboard.dKey);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator WAndAHeldSwingAheadAndToTheLeft()
        {
#if UNITY_EDITOR
            yield return LoadSceneHolding(ItemRegistry.BaseballBat);
            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.aKey);
            yield return null;
            yield return Click();
            Assert.IsTrue(_combat.IsCommitted, "the click did not swing");
            Assert.Less(Off(_combat.SwingYaw, CameraYaw - 45.0f), 1.0f, "W and A do not aim the swing ahead and to the left");
            Release(_keyboard.wKey);
            yield return null;
            Release(_keyboard.aKey);
#else
            yield break;
#endif
        }

        /// <summary>The owner's clip: a swing, then D held, and he comes round during it.</summary>
        [UnityTest]
        public IEnumerator DHeldAfterTheClickTurnsTheSwingToTheRight()
        {
#if UNITY_EDITOR
            yield return LoadSceneHolding(ItemRegistry.BaseballBat);
            yield return Click();
            Assert.IsTrue(_combat.IsCommitted, "the click did not swing");
            Assert.Less(Off(_combat.SwingYaw, CameraYaw), 1.0f, "with nothing held the swing is not aimed where the camera looks");
            for (int i = 0; i < 60 && _combat.Phase == SoulsPhase.Startup; i++) yield return null;
            Assert.Less(Off(Yaw, CameraYaw), 3.0f, "with nothing held the blow did not go where the camera looks");
            Press(_keyboard.dKey);
            yield return null;
            var yaws = new List<float>();
            yield return PlayOut(yaws);
            Assert.Less(Off(yaws[yaws.Count - 1], CameraYaw + 90.0f), 5.0f, "D held after the click did not bring the swing round to the right");
            float firstStep = Off(yaws[0], CameraYaw);
            Assert.Less(firstStep, 30.0f, "the body snapped round instead of turning");
            Release(_keyboard.dKey);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ASwordStillSwingsWhereTheCameraLooks()
        {
#if UNITY_EDITOR
            yield return LoadSceneHolding(ItemRegistry.SpikeSword);
            Press(_keyboard.dKey);
            yield return null;
            yield return Click();
            Assert.IsTrue(_combat.IsCommitted, "the click did not swing");
            Assert.Less(Off(_combat.SwingYaw, CameraYaw), 1.0f, "the keys aimed a sword's swing: only the bat's are (for now)");
            Release(_keyboard.dKey);
#else
            yield break;
#endif
        }
    }
}
