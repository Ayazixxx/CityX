using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>A robot standing still turns to the crosshair while its eyes burn, through the real input path: only a walking one did, and the beams stopped where the neck does.</summary>
    public sealed class LaserEyesFacingPlayTests : InputTestFixture
    {
        private const float CameraYaw = 120.0f;

        private GameObject _ground, _robot, _camera;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        public override void TearDown()
        {
            foreach (GameObject go in new[] { _ground, _robot, _camera })
            {
                if (go != null) Object.Destroy(go);
            }
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator StandingItTurnsToWhereTheCameraLooks()
        {
#if UNITY_EDITOR
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _robot = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            _camera = new GameObject("Yaw");
            _camera.transform.rotation = Quaternion.Euler(0.0f, CameraYaw, 0.0f);
            _robot.GetComponent<PlayerInputReader>().YawSource = _camera.transform;
            _robot.GetComponent<CharacterIdentity>().ApplyLook(new CharacterSave { Name = "Robot", Species = Species.Robot });
            if (!_robot.TryGetComponent(out LaserEyes eyes))
            {
                eyes = _robot.AddComponent<LaserEyes>();
            }
            for (float t = 0.0f; t < 0.5f; t += Time.deltaTime) yield return null;
            float standing = _robot.transform.eulerAngles.y;
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(standing, CameraYaw)), 60.0f, "setup: it faces the crosshair already");
            Assert.IsTrue(eyes.TryCast());
            for (float t = 0.0f; t < 1.2f; t += Time.deltaTime) yield return null;
            Assert.IsTrue(eyes.IsActive, "setup: it is over");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(_robot.transform.eulerAngles.y, CameraYaw)), 15.0f, "it stands with its back to what it burns");
#else
            yield break;
#endif
        }
    }
}
