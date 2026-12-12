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
    /// Not a test: renders the lava staff (docs/STAFFS.md) to Logs/CityShots/lava-staff-*.png with the game's own grade (its bloom) -- carried;
    /// pouring on a body six metres off, from the side, from behind the caster's shoulder and close on the landing; poured on the ground and
    /// on a wall; the pools as they cool after it stops; and the same pour by night. Explicit; run by name with -Graphics:
    /// ./tools/unity_tests.ps1 -Platform PlayMode -Graphics -Filter CityX.Tests.LavaStaffCapture
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class LavaStaffCapture
    {
        private const float Step = 1.0f / 60.0f;

        [UnityTest]
        public IEnumerator RenderTheLavaStaff()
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
            wall.transform.position = new Vector3(-12.0f, 3.0f, 6.0f);
            wall.transform.localScale = new Vector3(8.0f, 6.0f, 0.5f);
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 40.0f;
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
            GameObject victim = Object.Instantiate(prefab, new Vector3(0.0f, 0.05f, 6.0f), Quaternion.Euler(0.0f, 180.0f, 0.0f));
            victim.GetComponent<PlayerInputReader>().enabled = false;
            caster.GetComponent<Inventory>().EquipItemId(ItemRegistry.LavaStaff, caster);
            var staff = caster.GetComponentInChildren<StaffItem>();
            Assert.IsNotNull(staff, "no lava staff in hand -- rebuild the scene");

            yield return Hold(caster, staff, false, 0.6f);
            CrouchCapture.Views(camera, caster, "lava-staff-carried");

            // On a body.
            Vector3 chest = victim.transform.position + Vector3.up * 1.3f;
            Vector3 middle = caster.transform.position + Vector3.up * 1.6f;
            yield return Hold(caster, staff, true, 0.8f, chest);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-side", middle + new Vector3(9.0f, 1.0f, 3.0f), middle + Vector3.forward * 3.0f);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-shoulder", middle + new Vector3(1.2f, 1.2f, -4.0f), middle + Vector3.forward * 4.0f);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-impact", middle + new Vector3(3.5f, 0.3f, 3.0f), middle + Vector3.forward * 6.0f + Vector3.down * 0.6f);
            yield return Hold(caster, staff, false, 0.5f);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-burning-on", middle + new Vector3(4.0f, 0.6f, 2.0f), victim.transform.position + Vector3.up * 1.4f);
            victim.SetActive(false);
            FireScene.Clear();

            // On the ground: the pour, then its pools cooling.
            Vector3 floor = new Vector3(0.0f, 0.0f, 7.0f);
            for (float t = 0.0f; t < 1.6f; t += Step)
            {
                Vector3 swept = floor + Vector3.right * Mathf.Sin(t * 2.0f) * 1.5f;
                yield return Hold(caster, staff, true, Step, swept);
            }
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-ground", middle + new Vector3(6.0f, 2.5f, 1.0f), floor);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-ground-close", floor + new Vector3(2.5f, 1.2f, -2.0f), floor);
            foreach (float after in new[] { 1.0f, 2.5f, 4.0f })
            {
                yield return Hold(caster, staff, false, after == 1.0f ? 1.0f : 1.5f);
                yield return ArcaneOrbCapture.ShootFacing(camera, $"lava-staff-pools-{after:0.0}s", floor + new Vector3(2.5f, 2.2f, -2.5f), floor);
            }
            yield return Hold(caster, staff, false, 4.0f);

            // On a wall.
            caster.transform.SetPositionAndRotation(new Vector3(-12.0f, 0.05f, 0.0f), Quaternion.identity);
            Physics.SyncTransforms();
            Vector3 onWall = new Vector3(-12.0f, 2.2f, 5.75f);
            yield return Hold(caster, staff, true, 1.2f, onWall);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-wall", new Vector3(-7.0f, 2.5f, 1.5f), onWall);
            yield return Hold(caster, staff, false, 6.0f);

            // By night: what it lights.
            caster.transform.SetPositionAndRotation(new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            victim.SetActive(true);
            Physics.SyncTransforms();
            sun.intensity = 0.05f;
            RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.07f);
            camera.backgroundColor = new Color(0.01f, 0.01f, 0.02f);
            yield return Hold(caster, staff, true, 0.8f, chest);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-night-side", middle + new Vector3(9.0f, 1.0f, 3.0f), middle + Vector3.forward * 3.0f);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-night-shoulder", middle + new Vector3(1.2f, 1.2f, -4.0f), middle + Vector3.forward * 4.0f);
            victim.SetActive(false);
            for (float t = 0.0f; t < 1.2f; t += Step)
            {
                yield return Hold(caster, staff, true, Step, floor + Vector3.right * Mathf.Sin(t * 2.0f) * 1.5f);
            }
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-night-ground", floor + new Vector3(2.5f, 1.6f, -3.0f), floor);
            yield return Hold(caster, staff, false, 2.5f);
            yield return ArcaneOrbCapture.ShootFacing(camera, "lava-staff-night-pools", floor + new Vector3(2.5f, 2.2f, -2.5f), floor);

            staff.CancelCharge(caster);
            RenderSettings.ambientLight = ambientBefore;
            FireScene.Clear();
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

        /// <summary>The pour from the side, aimed level, up a little and up steeply: the arc it is thrown in, and how it breaks up on the way.</summary>
        [UnityTest]
        public IEnumerator RenderTheArc()
        {
            yield return RenderArc(ItemRegistry.LavaStaff, "lava-arc");
        }

        /// <summary>
        /// A staff that sprays a liquid, held with <paramref name="itemId"/> in hand and aimed level, 20, 45 and 70 degrees up: each from
        /// the side and from behind the shoulder, and the level one close at the staff, to Logs/CityShots/<paramref name="prefix"/>-*.png.
        /// </summary>
        public static IEnumerator RenderArc(string itemId, string prefix)
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(2000.0f, 1.0f, 2000.0f);
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 40.0f;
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
            caster.GetComponent<Inventory>().EquipItemId(itemId, caster);
            var staff = caster.GetComponentInChildren<StaffItem>();
            Assert.IsNotNull(staff, $"no {itemId} in hand -- rebuild the scene");
            var vitals = caster.GetComponent<PlayerVitals>();
            yield return Hold(caster, staff, false, 0.6f);

            Vector3 shoulder = caster.transform.position + Vector3.up * 2.0f;
            foreach ((string name, float upDegrees) in new[] { ("level", 0.0f), ("up20", 20.0f), ("up45", 45.0f), ("up70", 70.0f) })
            {
                Vector3 aim = shoulder + Quaternion.AngleAxis(-upDegrees, Vector3.right) * Vector3.forward * 300.0f;
                vitals.TickMana(600.0f);   // a full bar for every throw: five of them empty any staff's
                yield return Hold(caster, staff, true, 3.4f, aim);
                // From the side, the whole throw in the picture (further back for a liquid thrown further); then from behind the caster's
                // shoulder, as the player sees it.
                float reach = itemId == ItemRegistry.LavaStaff ? 8.0f : 15.0f;
                yield return ArcaneOrbCapture.ShootFacing(camera, $"{prefix}-{name}-side", new Vector3(reach * 3.25f, 4.0f, reach), new Vector3(0.0f, reach * 0.4f, reach));
                yield return ArcaneOrbCapture.ShootFacing(camera, $"{prefix}-{name}-shoulder", shoulder + new Vector3(1.4f, 1.0f, -4.5f), shoulder + new Vector3(0.0f, 1.5f, 8.0f));
                yield return Hold(caster, staff, false, 0.4f);
            }
            {
                Vector3 aim = shoulder + Vector3.forward * 300.0f;
                vitals.TickMana(600.0f);
                yield return Hold(caster, staff, true, 1.2f, aim);
                yield return ArcaneOrbCapture.ShootFacing(camera, $"{prefix}-level-close", new Vector3(5.0f, 2.2f, 3.5f), new Vector3(0.0f, 1.4f, 3.5f));
                yield return Hold(caster, staff, false, 0.3f);
            }

            staff.CancelCharge(caster);
            FireScene.Clear();
            Object.Destroy(caster);
            Object.Destroy(camera.gameObject);
            Object.Destroy(grade.gameObject);
            Object.Destroy(ground);
            Object.Destroy(sunObject);
#else
            yield break;
#endif
        }

        private static IEnumerator Hold(GameObject player, IEquippableStaff staff, bool held, float seconds, Vector3? at = null)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds; t += Step)
            {
                Vector3 eye = player.transform.position + Vector3.up * 2.4f - player.transform.forward * 4.0f;
                Vector3 look = at.HasValue ? (at.Value - eye).normalized : player.transform.forward;
                staff.Tick(held, eye, look, player, Step);
                locomotion.Tick(new LocomotionInput { YawDegrees = player.transform.eulerAngles.y }, Step);
                yield return null;
            }
        }
    }
}
