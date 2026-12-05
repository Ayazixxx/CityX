using System.Collections;
using CityX.Character;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE GAME'S OWN PLAYER IN THE GAME'S OWN SCENE, driven by the keyboard: for tests of what a player meets in the city at large (a
    /// train to ride, a station's stairs to run), where a body made for the test on a floor made for the test would prove little.
    /// The scene is loaded beside the test's, its player found and made unkillable, and frames run at a steady sixtieth of a second.
    /// </summary>
    public abstract class ScenePlayerFixture : InputTestFixture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        protected const float Frame = 1.0f / 60.0f;

        private Scene _scene;
        protected Keyboard Keys;
        protected GameObject Player;
        protected PlayerLocomotion Locomotion;
        protected CharacterController Controller;
        protected Ragdoll Limbs;
        protected ThirdPersonCamera Follow;
        protected CityStreamer City;

        public override void Setup()
        {
            base.Setup();
            Keys = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator UnloadTheScene()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            AfterTheScene();
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        /// <summary>What a test set for the scene (a clock of its own) is put back.</summary>
        protected virtual void AfterTheScene()
        {
        }

        /// <summary>A frame has gone by (a test that keeps a clock of its own moves it on).</summary>
        protected virtual void OnFrame()
        {
        }

#if UNITY_EDITOR
        /// <summary>Loads the game's scene and waits for its player to stand on the ground.</summary>
        protected IEnumerator LoadThePlayersScene()
        {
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
            Assert.IsNotNull(input, "the scene has no player");
            Player = input.gameObject;
            Locomotion = Player.GetComponent<PlayerLocomotion>();
            Controller = Player.GetComponent<CharacterController>();
            Limbs = Player.GetComponent<Ragdoll>();
            var vitals = Player.GetComponent<PlayerVitals>();
            vitals.InfiniteHealth = true;
            vitals.InfiniteStamina = true;
            for (int i = 0; i < 600 && !Locomotion.IsGrounded; i++) yield return null;
            Time.captureFramerate = 60;
            City = Object.FindFirstObjectByType<CityStreamer>();
            Follow = Object.FindFirstObjectByType<ThirdPersonCamera>();
        }
#endif

        /// <summary>Sets the player down at a place, as a respawn would.</summary>
        protected void Put(Vector3 at)
        {
            Controller.enabled = false;
            Player.transform.position = at;
            Controller.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>W is forward for the camera: turns the camera to look along a way, so W goes that way.</summary>
        protected void LookAlong(Vector3 way)
        {
            if (Follow != null && new Vector2(way.x, way.z).sqrMagnitude > 1e-6f)
            {
                Follow.Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            }
        }

        protected IEnumerator Frames(int frames, System.Action each = null)
        {
            for (int f = 0; f < frames; f++)
            {
                OnFrame();
                yield return null;
                each?.Invoke();
            }
        }

        protected bool IsLimp => Limbs != null && Limbs.IsLimp;
    }
}
