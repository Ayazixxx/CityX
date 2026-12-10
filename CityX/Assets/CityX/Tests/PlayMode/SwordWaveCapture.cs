using System.Collections;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: throws the sword's wave for real and renders it to Logs/CityShots/sword-wave-*.png with the game's own grade (its bloom) --
    /// from behind the one who threw it (where the game's camera is) as it leaves the blade and in flight, from the side, cutting through a
    /// body, bursting on a wall, the cut it leaves on the ground, and by night. Explicit; run by name with -Graphics:
    /// ./tools/unity_tests.ps1 -Platform PlayMode -Graphics -Filter CityX.Tests.SwordWaveCapture
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class SwordWaveCapture
    {
        private const float Step = 1.0f / 60.0f;

        [UnityTest]
        public IEnumerator RenderTheSwordWave()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            Color ambientBefore = RenderSettings.ambientLight;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(2000.0f, 1.0f, 2000.0f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0.0f, 4.0f, 30.0f);
            wall.transform.localScale = new Vector3(14.0f, 8.0f, 0.5f);
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 50.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            camera.allowHDR = true;
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            var grade = new GameObject("Grade").AddComponent<UnityEngine.Rendering.Volume>();
            grade.isGlobal = true;
            grade.sharedProfile = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/CityX/View/Materials/CityGrade.asset");
            Physics.SyncTransforms();

            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab");
            GameObject caster = Object.Instantiate(prefab, new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            caster.GetComponent<PlayerInputReader>().enabled = false;
            caster.GetComponent<Inventory>().EquipItemId(ItemRegistry.CombatSword, caster);
            GameObject victim = Object.Instantiate(prefab, new Vector3(0.0f, 0.05f, 9.0f), Quaternion.Euler(0.0f, 180.0f, 0.0f));
            victim.GetComponent<PlayerInputReader>().enabled = false;
            for (int i = 0; i < 40; i++) yield return null;

            // Where the game's camera stands: five metres back, a little to the right, the head's top at the middle (docs/CAMERA.md).
            Vector3 behind = new Vector3(0.87f, 2.9f, -5.0f), ahead = new Vector3(0.87f, 2.4f, 10.0f);
            Vector3 beside = new Vector3(9.0f, 2.2f, 5.0f);

            // By day: leaving the blade, in flight, through a body, and on to the wall.
            yield return Throw(caster);
            yield return Shoot(camera, "sword-wave-behind-release", behind, ahead);
            yield return Until(4.0f);
            yield return Shoot(camera, "sword-wave-side", beside, WaveAt() + Vector3.back * 1.0f);
            yield return Shoot(camera, "sword-wave-behind-flight", behind, ahead);
            yield return Until(9.0f);
            yield return Shoot(camera, "sword-wave-through-a-body", new Vector3(6.0f, 2.0f, 5.0f), victim.transform.position + Vector3.up * 1.4f);
            yield return Until(14.0f);
            yield return Shoot(camera, "sword-wave-quarter", WaveAt() + new Vector3(4.0f, 1.2f, 4.5f), WaveAt());
            yield return Shoot(camera, "sword-wave-ground-cut", new Vector3(4.0f, 2.6f, 3.0f), new Vector3(0.0f, 0.0f, 10.0f));
            while (Object.FindAnyObjectByType<SwordWaveProjectile>() != null) yield return null;
            yield return Shoot(camera, "sword-wave-burst", new Vector3(7.0f, 3.0f, 21.0f), new Vector3(0.0f, 1.8f, 30.0f));
            yield return Wait(90);

            // By night: what it lights.
            sun.intensity = 0.05f;
            RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.07f);
            camera.backgroundColor = new Color(0.01f, 0.01f, 0.02f);
            yield return Throw(caster);
            yield return Until(4.0f);
            yield return Shoot(camera, "sword-wave-night-behind", behind, ahead);
            yield return Shoot(camera, "sword-wave-night-side", beside, WaveAt() + Vector3.back * 1.0f);
            while (Object.FindAnyObjectByType<SwordWaveProjectile>() != null) yield return null;
            yield return Shoot(camera, "sword-wave-night-burst", new Vector3(7.0f, 3.0f, 21.0f), new Vector3(0.0f, 1.8f, 30.0f));

            RenderSettings.ambientLight = ambientBefore;
            Object.Destroy(caster);
            Object.Destroy(victim);
            Object.Destroy(camera.gameObject);
            Object.Destroy(grade.gameObject);
            Object.Destroy(ground);
            Object.Destroy(wall);
            Object.Destroy(sunObject);
#else
            yield break;
#endif
        }

        /// <summary>The body throws its wave straight ahead; returns the frame the wave is in the world.</summary>
        private static IEnumerator Throw(GameObject caster)
        {
            var wave = caster.GetComponent<SwordWaveCaster>();
            Assert.IsNotNull(wave, "the body has no sword wave");
            for (int i = 0; i < 120 && !wave.CanCast; i++)
            {
                wave.Tick(Step);
                yield return null;
            }
            Assert.IsTrue(wave.TryCast(1.7f, caster.transform.forward, caster.GetComponentsInChildren<Collider>()), "the wave could not be thrown");
            while (Object.FindAnyObjectByType<SwordWaveProjectile>() == null)
            {
                wave.Tick(Step);
                yield return null;
            }
        }

        private static Vector3 WaveAt()
        {
            SwordWaveProjectile wave = Object.FindAnyObjectByType<SwordWaveProjectile>();
            return wave != null ? wave.transform.position : Vector3.zero;
        }

        /// <summary>Waits for the wave to have flown <paramref name="z"/> metres ahead (or to be gone).</summary>
        private static IEnumerator Until(float z)
        {
            while (Object.FindAnyObjectByType<SwordWaveProjectile>() != null && WaveAt().z < z)
            {
                yield return null;
            }
        }

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
        }

        /// <summary>A picture without a frame of the game going by (the wave is where it was when the picture was asked for).</summary>
        private static IEnumerator Shoot(Camera camera, string name, Vector3 position, Vector3 lookAt)
        {
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position, Vector3.up));
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, position, lookAt);
            yield break;
        }
    }
}
