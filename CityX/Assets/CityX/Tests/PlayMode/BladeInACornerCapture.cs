using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Pictures of the sword carried into the corner of a room (BladeInACornerPlayTests): looking at the wall ahead, into the corner, and at
    /// the wall beside, from behind and from over the corner. Run with -Graphics; blade-corner-*.png in the shots folder.
    /// </summary>
    [Explicit("capture")]
    public sealed class BladeInACornerCapture
    {
        [UnityTest]
        public IEnumerator ShootTheSwordInACorner()
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            var made = new List<GameObject>();
            const float Side = 1.0f;
            PlayerLocomotion locomotion = BladeInACornerPlayTests.Corner(made, Side);
            var sun = new GameObject("Sun").AddComponent<Light>();
            made.Add(sun.gameObject);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50.0f, -150.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            made.Add(camera.gameObject);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            camera.fieldOfView = 50.0f;

            yield return BladeInACornerPlayTests.Press(locomotion, 90, _ => Side * 45.0f);
            foreach ((float yaw, string name) in new[] { (45.0f, "corner"), (0.0f, "ahead"), (90.0f, "beside") })
            {
                yield return BladeInACornerPlayTests.Press(locomotion, 60, _ => Side * yaw);
                Vector3 at = locomotion.transform.position + Vector3.up * 1.2f;
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"blade-corner-{name}-behind",
                    at + new Vector3(-Side * 2.6f, 1.6f, -3.2f), at);
                BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"blade-corner-{name}-above",
                    at + new Vector3(-Side * 0.6f, 4.2f, -0.8f), at + Vector3.down * 0.4f);
            }
            foreach (GameObject go in made) Object.Destroy(go);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            Assert.Ignore("the prefabs can only be loaded by path inside the editor");
            yield break;
#endif
        }
    }
}
