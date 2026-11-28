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
    /// A SWING LOCKS ONTO WHOEVER IS RIGHT THERE, without Tab (owner, 2026-11-28, "kind of like gta's melee combat lock on system"; MeleeLock), through
    /// the real input path: a click with someone within the bat's reach off to the side swings at them; with nobody that near it swings into the air
    /// where the camera looks ("i should still be able to swing into the air with no target"); running at someone and swinging does not carry the body on
    /// past them; and a bare-handed punch turns to someone right beside.
    /// </summary>
    public sealed class MeleeLockRealInputPlayTests : InputTestFixture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        /// <summary>The camera's yaw: down the open street the movement tests walk.</summary>
        private const float CameraYaw = 90.0f;

        private Scene _scene;
        private Keyboard _keyboard;
        private Mouse _mouse;
        private PlayerVitals _vitals;
        private SoulsSwordCombat _combat;
        private GameObject _camera;
        private readonly List<GameObject> _made = new List<GameObject>();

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
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            if (_camera != null) Object.Destroy(_camera);
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        private IEnumerator LoadScene(string itemId)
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
            if (itemId != null)
            {
                Inventory inventory = _vitals.GetComponent<Inventory>();
                inventory.AddItem(itemId, 1);
                Assert.IsTrue(inventory.RemoveFromStorage(itemId, 1, out ItemInstanceData data));
                Assert.IsTrue(inventory.EquipItemId(itemId, _vitals.gameObject, data), $"could not equip {itemId}");
                _combat = _vitals.GetComponent<SoulsSwordCombat>();
            }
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

        /// <summary>A body to swing at, <paramref name="metres"/> from the player's middle, <paramref name="degrees"/> right of where the camera looks.</summary>
        private GameObject Dummy(float metres, float degrees)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "MeleeLockDummy";
            Vector3 at = _vitals.transform.position + Quaternion.Euler(0.0f, CameraYaw + degrees, 0.0f) * Vector3.forward * metres;
            go.transform.position = at + Vector3.up * 1.0f;
            go.AddComponent<SparringDummy>().Reset();
            _made.Add(go);
            Physics.SyncTransforms();
            return go;
        }

        private float YawTo(GameObject target)
        {
            Vector3 toward = target.transform.position - _vitals.transform.position;
            return Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
        }

        private static float Off(float yaw, float wanted) => Mathf.Abs(Mathf.DeltaAngle(yaw, wanted));

        private IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SomeoneRightBesideHasTheSwing()
        {
#if UNITY_EDITOR
            yield return LoadScene(ItemRegistry.BaseballBat);
            GameObject beside = Dummy(1.9f, 80.0f);
            yield return Click();
            Assert.IsTrue(_combat.IsCommitted, "the click did not swing");
            for (int i = 0; i < 60 && _combat.Phase == SoulsPhase.Startup; i++) yield return null;
            Assert.Less(Off(_vitals.transform.eulerAngles.y, YawTo(beside)), 10.0f, "the swing did not go at the one right beside");
            Assert.AreEqual(beside.transform, _combat.LockedBody, "the swing is not held on the one right beside");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator WithNobodyThatNearItSwingsIntoTheAir()
        {
#if UNITY_EDITOR
            yield return LoadScene(ItemRegistry.BaseballBat);
            Dummy(6.0f, 80.0f);
            yield return Click();
            Assert.IsTrue(_combat.IsCommitted, "the click did not swing");
            Assert.Less(Off(_combat.SwingYaw, CameraYaw), 1.0f, "a body well out of reach took the swing");
            Assert.IsNull(_combat.LockedBody);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator RunningAtSomeoneTheSwingDoesNotCarryThePlayerPastThem()
        {
#if UNITY_EDITOR
            yield return LoadScene(ItemRegistry.BaseballBat);
            GameObject ahead = Dummy(5.0f, 0.0f);
            Vector3 way = Quaternion.Euler(0.0f, CameraYaw, 0.0f) * Vector3.forward;
            Press(_keyboard.wKey);
            for (int i = 0; i < 300 && Vector3.Dot(ahead.transform.position - _vitals.transform.position, way) > 2.5f; i++) yield return null;
            Release(_keyboard.wKey);
            yield return Click();
            Assert.IsTrue(_combat.IsCommitted, "the click did not swing");
            float least = float.MaxValue;
            for (int i = 0; i < 120 && _combat.IsCommitted; i++)
            {
                least = Mathf.Min(least, Vector3.Dot(ahead.transform.position - _vitals.transform.position, way));
                yield return null;
            }
            Assert.Greater(least, 0.6f, "the swing carried the player on past the one swung at");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ABareHandedPunchTurnsToSomeoneRightBeside()
        {
#if UNITY_EDITOR
            yield return LoadScene(null);
            GameObject beside = Dummy(1.2f, 100.0f);
            float toIt = YawTo(beside);   // (where it stood: the punch knocks it back)
            yield return Click();
            for (int i = 0; i < 20; i++) yield return null;
            Assert.Less(Off(_vitals.transform.eulerAngles.y, toIt), 15.0f, "the punch did not turn to the one right beside");
#else
            yield break;
#endif
        }
    }
}
