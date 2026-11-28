using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE BODY TURNS AND WALKS WHERE THE KEYS POINT (owner, 2026-11-28), through the real input path: S held turns it to face the camera and walk
    /// toward it, and the camera looking round does not change that; W held walks where the camera looks and turns with it, and W and A held ahead and
    /// to the left of it. (Locked on it strafes and backs up as before: LockOnRealInputPlayTests.)
    /// </summary>
    public sealed class MoveHeadingRealInputPlayTests : InputTestFixture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const float CameraYaw = 20.0f;

        /// <summary>The camera's yaw when S is held: walking toward it then goes down the open street the W test walks (yaw 90), clear of walls.</summary>
        private const float BackCameraYaw = 270.0f;

        private Scene _scene;
        private Keyboard _keyboard;
        private PlayerVitals _vitals;
        private GameObject _camera;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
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

        private IEnumerator LoadScene(float cameraYaw = CameraYaw)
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
            _camera = new GameObject("Yaw");
            Look(cameraYaw);
            _vitals.GetComponent<PlayerInputReader>().YawSource = _camera.transform;
            Time.captureFramerate = 60;
            for (int i = 0; i < 30; i++) yield return null;
            _vitals.transform.rotation = Quaternion.Euler(0.0f, cameraYaw, 0.0f);
            yield return null;
#else
            yield break;
#endif
        }

        private void Look(float yaw) => _camera.transform.rotation = Quaternion.Euler(0.0f, yaw, 0.0f);

        private float Facing => _vitals.transform.eulerAngles.y;

        private static float Off(float yaw, float wanted) => Mathf.Abs(Mathf.DeltaAngle(yaw, wanted));

        /// <summary>Holds on for <paramref name="frames"/> frames and gives the way the body went over them, degrees.</summary>
        private IEnumerator Walk(int frames, System.Action<float> went)
        {
            Vector3 from = _vitals.transform.position;
            for (int i = 0; i < frames; i++) yield return null;
            Vector3 moved = _vitals.transform.position - from;
            moved.y = 0.0f;
            Assert.Greater(moved.magnitude, 0.3f, "the body hardly moved");
            went(Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg);
        }

        [UnityTest]
        public IEnumerator SHeldTurnsTheBodyToTheCameraAndKeepsThatWayWhileItLooksRound()
        {
#if UNITY_EDITOR
            yield return LoadScene(BackCameraYaw);
            Press(_keyboard.sKey);
            for (int i = 0; i < 40; i++) yield return null;
            float went = 0.0f;
            yield return Walk(30, w => went = w);
            Assert.Less(Off(Facing, BackCameraYaw + 180.0f), 10.0f, "S held, the body does not face the camera");
            Assert.Less(Off(went, BackCameraYaw + 180.0f), 15.0f, "S held, the body does not walk toward the camera");
            Look(BackCameraYaw + 70.0f);   // the mouse looks round
            for (int i = 0; i < 20; i++) yield return null;
            yield return Walk(30, w => went = w);
            Assert.Less(Off(Facing, BackCameraYaw + 180.0f), 10.0f, "the camera looked round and the body turned with it");
            Assert.Less(Off(went, BackCameraYaw + 180.0f), 15.0f, "the camera looked round and the walk went another way");
            Release(_keyboard.sKey);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator WHeldWalksWhereTheCameraLooksAndTurnsWithIt()
        {
#if UNITY_EDITOR
            yield return LoadScene();
            Press(_keyboard.wKey);
            for (int i = 0; i < 30; i++) yield return null;
            Look(CameraYaw + 70.0f);
            for (int i = 0; i < 40; i++) yield return null;
            float went = 0.0f;
            yield return Walk(30, w => went = w);
            Assert.Less(Off(Facing, CameraYaw + 70.0f), 10.0f, "W held, the body did not turn with the camera");
            Assert.Less(Off(went, CameraYaw + 70.0f), 15.0f, "W held, the body does not walk where the camera looks");
            Release(_keyboard.wKey);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator WAndAHeldWalkAheadLeftOfTheCameraAndTurnWithIt()
        {
#if UNITY_EDITOR
            yield return LoadScene();
            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.aKey);
            for (int i = 0; i < 30; i++) yield return null;
            Look(CameraYaw + 70.0f);
            for (int i = 0; i < 30; i++) yield return null;
            float went = 0.0f;
            yield return Walk(30, w => went = w);
            Assert.Less(Off(Facing, CameraYaw + 70.0f - 45.0f), 10.0f, "W and A held, the body did not turn with the camera");
            Assert.Less(Off(went, CameraYaw + 70.0f - 45.0f), 15.0f, "W and A held, the walk did not go with the camera");
            Release(_keyboard.wKey);
            yield return null;
            Release(_keyboard.aKey);
#else
            yield break;
#endif
        }
    }
}
