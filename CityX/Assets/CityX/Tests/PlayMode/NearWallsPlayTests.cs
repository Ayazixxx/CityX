using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The one question before the thirteen about walls the arms and head may be in (PlayerLocomotion.WorldNear; docs/PERFORMANCE.md, 2026-12-03): no in
    /// the open and with another body right beside, yes as soon as a wall is where an arm could reach it. That the arms still stop at the wall is
    /// BodyWallClearancePlayTests'.
    /// </summary>
    public sealed class NearWallsPlayTests
    {
        private const float Dt = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
        }

        private PlayerLocomotion Body(Vector3 at)
        {
#if UNITY_EDITOR
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), at,
                Quaternion.identity);
            _made.Add(body);
            body.GetComponent<PlayerInputReader>().enabled = false;
            return body.GetComponent<PlayerLocomotion>();
#else
            return null;
#endif
        }

        private static IEnumerator Steps(int count, params PlayerLocomotion[] bodies)
        {
            for (int i = 0; i < count; i++)
            {
                foreach (PlayerLocomotion body in bodies) body.Tick(new LocomotionInput(), Dt);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator NothingIsNearInTheOpenOrBesideABodyAndAWallInReachOfAnArmIs()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(60.0f, 1.0f, 60.0f);
            _made.Add(ground);
            PlayerLocomotion body = Body(new Vector3(0.0f, 0.05f, 0.0f));
            yield return Steps(30, body);
            Assert.IsFalse(body.WorldNear, "standing in the open, the arms and head are asked about walls every frame");

            PlayerLocomotion other = Body(new Vector3(-1.1f, 0.05f, 0.0f));
            yield return Steps(10, body, other);
            Assert.IsFalse(body.WorldNear, "another body beside him is taken for a wall");

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.localScale = new Vector3(1.0f, 6.0f, 20.0f);
            wall.transform.position = new Vector3(0.6f + 0.5f, 3.0f, 0.0f);   // its face 0.6 m from him: an arm hangs some 0.62 m out
            _made.Add(wall);
            Physics.SyncTransforms();
            yield return Steps(2, body, other);
            Assert.IsTrue(body.WorldNear, "a wall an arm can reach is not noticed");

            wall.transform.position += Vector3.right * 3.0f;
            Physics.SyncTransforms();
            yield return Steps(3, body, other);
            Assert.IsFalse(body.WorldNear, "the wall gone, it is still asked about");
        }
    }
}
